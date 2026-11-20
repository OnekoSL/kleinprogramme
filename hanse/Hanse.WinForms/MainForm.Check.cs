using Hanse.Engine;
using System.Drawing.Imaging;
namespace Hanse.WinForms;

public partial class MainForm
{
    // Optionaler Entwicklungscheck: echte Form-Controls, verdecktes Fenster, lokale PNGs.
    internal void OberflaechePruefen(string verzeichnis)
    {
        Directory.CreateDirectory(verzeichnis);
        ShowInTaskbar = false; Opacity = 0; Show(); Application.DoEvents();
        void Bild(string name)
        {
            PerformLayout(); Application.DoEvents();
            using var bitmap = new Bitmap(Width, Height);
            DrawToBitmap(bitmap, new Rectangle(0, 0, Width, Height));
            bitmap.Save(Path.Combine(verzeichnis, name + ".png"), ImageFormat.Png);
        }
        void Pruefe(bool b, string text) { if (!b) throw new InvalidOperationException("UI-Prüfung: " + text); }
        IEnumerable<Control> Alle(Control root)
        {
            foreach (Control child in root.Controls) { yield return child; foreach (var sub in Alle(child)) yield return sub; }
        }
        void Klick(string text)
        {
            var b = Alle(this).OfType<Button>().Single(x => x.Text == text);
            b.PerformClick(); Application.DoEvents();
            Pruefe(!_meldung.Text.StartsWith("Aktion nicht abgeschlossen:"), _meldung.Text);
        }
        _engine = GameEngine.NeuesSpiel(_daten, () => 0.99, _ => { });
        void KartePruefen()
        {
            foreach (string id in _daten.Staedte.Keys)
            {
                var punkt = Point.Round(_karte.HafenPosition(id));
                Pruefe(_karte.ClientRectangle.Contains(punkt), "Hafen sichtbar: " + id);
                Pruefe(_karte.HafenTreffer(punkt) == id, "Hafen eindeutig anklickbar: " + id);
                typeof(HanseMap).GetMethod("OnMouseClick", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
                    .Invoke(_karte, [new MouseEventArgs(MouseButtons.Left, 1, punkt.X, punkt.Y, 0)]);
                Pruefe(_stadt == id && _karte.Auswahl == id, "Kartenauswahl übernommen: " + id);
            }
            StadtWaehlen("hamburg");
        }
        Aktualisieren(); KartePruefen(); Bild("01-start-gross");
        Size = new(1024, 700); KartePruefen(); Bild("02-start-1024");
        Console.WriteLine("UI-Prüfung OK: alle acht Kartenhäfen bei großer Ansicht und 1024 × 700 sichtbar und anklickbar.");
        Size = new(1320, 880);
        StadtWaehlen("bergen"); Klick("Kontor errichten");
        Pruefe(_engine.Stufe("bergen") == 1, "Kontorbau");
        _flotte.SelectAll(); Klick("Gewählte Schiffe auf Fahrt schicken");
        Pruefe(_engine.Stand.Schiffe.All(x => x.Status == "reise"), "Sammelaussenden");
        Bild("03-fahrten");
        _monat.PerformClick(); Pruefe(_engine.Stand.Runde == 2, "Monatswechsel");
        Pruefe(_bericht.Text.Contains("255 Fisch aus Bergen eingetroffen.") && !_bericht.Text.Contains("Geldfluss"), "Kurzer Monatsbericht");
        Pruefe(_bericht.SelectionLength == 0, "Bericht ohne automatische Vollmarkierung");
        Bild("04-monatsbericht");
        Size = new(1024, 700); Bild("12-handelsbuch-1024"); Size = new(1320, 880);
        int monate = 1;
        while (monate++ < 100 && !_engine.Stand.Kontorverwalter)
        {
            _tabs.SelectedIndex = 1; Application.DoEvents(); _lager.SelectAll(); Klick("Auswahl verkaufen");
            if (_engine.Stufe("bergen") < 3 && _engine.Stand.Spieler.Geld > _engine.KontorAusbauKosten("bergen") + 7000)
            { StadtWaehlen("bergen"); Klick("Kontor ausbauen"); }
            if (_engine.Stufe() < 3 && _engine.Stand.Spieler.Geld > _engine.KontorAusbauKosten("luebeck") + 7000)
            { StadtWaehlen("luebeck"); Klick("Kontor ausbauen"); }
            var personalTabs = _tabs.TabPages[3].Controls.OfType<TabControl>().Single();
            if (_engine.PersonalFreigeschaltet(true) && !_engine.Stand.Flottenverwalter && _engine.Stand.Spieler.Geld > 8000)
            {
                _tabs.SelectedIndex = 3; personalTabs.SelectedIndex = 0; Application.DoEvents(); Klick("Flottenverwalter anstellen");
                Pruefe(_engine.Stand.Flottenverwalter, "Anstellung Flotte");
                personalTabs.SelectedIndex = 1; Application.DoEvents();
                foreach (var s in _engine.Stand.Schiffe.ToArray())
                {
                    Waehle(_dauerSchiff, s.Id); Waehle(_dauerZiel, "bergen"); _dauerSalz.Value = s.LadungMax; _dauerAktiv.Checked = true;
                    Waehle(_dauerProdukt, _engine.ManufakturVerfuegbar("bergen") ? "manufaktur" : "grund");
                    Klick("Dauerauftrag speichern");
                }
                Pruefe(_engine.Stand.Dauerauftraege.Count == 3, "Daueraufträge gespeichert");
            }
            if (_engine.Stand.Flottenverwalter && _engine.ManufakturVerfuegbar("bergen") && _engine.Stand.Dauerauftraege.Any(x => !x.Manufaktur))
            {
                _tabs.SelectedIndex = 3; personalTabs.SelectedIndex = 1; Application.DoEvents();
                foreach (var s in _engine.Stand.Schiffe.ToArray())
                { Waehle(_dauerSchiff, s.Id); Waehle(_dauerProdukt, "manufaktur"); Klick("Dauerauftrag speichern"); }
            }
            if (_engine.PersonalFreigeschaltet(false) && _engine.Stand.Spieler.Geld > 9000)
            {
                _tabs.SelectedIndex = 3; personalTabs.SelectedIndex = 0; Application.DoEvents(); Klick("Kontorverwalter anstellen");
                Pruefe(_engine.Stand.Kontorverwalter, "Anstellung Kontor");
                personalTabs.SelectedIndex = 2; Application.DoEvents(); Waehle(_regelWare, _engine.Handelsware("bergen", _engine.ManufakturVerfuegbar("bergen"))); _minPreis.Value = 0; _rest.Value = 0; _regelAktiv.Checked = true;
                Klick("Verkaufsregel speichern");
            }
            if (!_engine.Stand.Flottenverwalter)
            {
                _tabs.SelectedIndex = 0; Application.DoEvents(); StadtWaehlen("bergen"); _flotte.SelectAll(); Waehle(_produkt, _engine.ManufakturVerfuegbar("bergen") ? "manufaktur" : "grund"); Klick("Gewählte Schiffe auf Fahrt schicken");
            }
            _monat.PerformClick(); Pruefe(!_engine.Stand.Bankrott, "Unerwarteter Bankrott");
        }
        Pruefe(_engine.Stand.Flottenverwalter && _engine.Stand.Kontorverwalter, "Beide Verwalter erreicht");
        _monat.PerformClick(); Pruefe(_engine.Stand.Berichte.Last().Buchungen.Any(x => x.Kategorie == "Warenverkauf"), "Automatischer Verkauf ausgeführt");
        for (int i = 0; i < _tabs.TabPages.Count; i++)
        {
            _tabs.SelectedIndex = i; Application.DoEvents(); Bild($"05-firma-{i}");
        }
        _tabs.SelectedIndex = 3;
        var subs = _tabs.TabPages[3].Controls.OfType<TabControl>().Single();
        for (int i = 0; i < subs.TabPages.Count; i++) { subs.SelectedIndex = i; Application.DoEvents(); Bild($"06-personal-{i}"); }
        Size = new(1024, 700);
        for (int i = 0; i < subs.TabPages.Count; i++) { subs.SelectedIndex = i; Application.DoEvents(); Bild($"07-personal-1024-{i}"); }
        Console.WriteLine($"UI-Prüfung OK: beide Verwalter, Dauerfahrten und Verkauf in Monat {_engine.Stand.Runde}; PNGs: {verzeichnis}");
        Pruefe(_engine.ManufakturVerfuegbar("bergen") && _engine.Stand.Dauerauftraege.All(x => x.Manufaktur), "Manufaktur und Dauerwahl erreicht");
        Pruefe(_engine.Stand.KontorBestand["luebeck"].GetValueOrDefault("fisch") > 0, "Manufakturware geliefert");
        _tabs.SelectedIndex = 0; StadtWaehlen("bergen"); Waehle(_produkt, "manufaktur"); _flotte.SelectAll(); Application.DoEvents();
        Pruefe(_fahrtInfo.Text.Contains("Stockfisch"), "Vorschau benennt Manufakturware");
        Bild("09-manufaktur-1024");
        Console.WriteLine("UI-Prüfung OK: Manufaktur ausgebaut, Warenwahl bedient, Vorschau und automatische Stockfischlieferung geprüft.");
        _engine = GameEngine.NeuesSpiel(_daten, () => 0.99, _ => { });
        _engine.KontorBauen("danzig"); Aktualisieren(); StadtWaehlen("danzig");
        Waehle(_produkt, "grund"); _voll.Checked = true; _flotte.SelectAll(); FahrtInfo();
        Pruefe(_fahrtInfo.Text.Contains("Geringes Risiko") && !_fahrtInfo.Text.Contains('%') && !_fahrtInfo.Text.Contains("Erlös"), "Grobe Fahrtvorschau");
        ((ScrollableControl)_fahrtInfo.Parent!).ScrollControlIntoView(_fahrtInfo); Bild("10-fahrtaussicht-1024");
        _voll.Checked = false; _salz.Value = 1; FahrtInfo();
        Pruefe(_fahrtInfo.Text.Contains("Verluste") && _fahrtInfo.ForeColor == Color.Firebrick, "Deutlicher Verlusthinweis");
        Bild("11-verlusthinweis-1024"); _voll.Checked = true;
        Console.WriteLine("UI-Prüfung OK: grobe Risiko- und Gewinnaussicht, klare Ausgaben und roter Verlusthinweis.");
        _engine = GameEngine.NeuesSpiel(_daten, () => 0.99, _ => { });
        _engine.KontorBauen("bergen"); _engine.Stand.Runde = 9;
        Aktualisieren(); StadtWaehlen("bergen"); _flotte.ClearSelection(); _flotte.Rows[0].Selected = true;
        Klick("Gewählte Schiffe auf Fahrt schicken"); _monat.PerformClick();
        Pruefe(_status.Text.Contains("Dezember 1400") && _status.Text.Contains("Winter"), "Winterkalender");
        Pruefe(_bericht.Text.StartsWith("November 1400"), "Handelsbuch zeigt den abgeschlossenen Kalendermonat");
        _tabs.SelectedIndex = 0; StadtWaehlen("bergen"); FahrtInfo();
        Pruefe(_fahrtInfo.Text.Contains("Reichliches Angebot"), "Saisonale Angebotsaussicht");
        ((ScrollableControl)_fahrtInfo.Parent!).ScrollControlIntoView(_fahrtInfo); Bild("13-winter-1024");
        _monat.PerformClick(); Pruefe(_status.Text.Contains("Januar 1401"), "Jahreswechsel");
        Bild("14-jahreswechsel-1024");
        Console.WriteLine("UI-Prüfung OK: Monatsnamen, Winterangebot, datiertes Handelsbuch und Jahreswechsel.");
        _tabs.SelectedIndex = 1; Aktualisieren(); Bild("15-lagerwarnung-1024");
        Pruefe(_lager.Rows.Cast<DataGridViewRow>().Any(x => x.Cells[4].Value?.ToString() == "Bald verkaufen"), "Lagerwarnung vor Verderb");
        _monat.PerformClick();
        Pruefe(_bericht.Text.Contains("Fisch im Lager verdorben."), "Verderb im Handelsbuch");
        Bild("16-verderb-1024");
        Console.WriteLine("UI-Prüfung OK: Lagerwarnung und knapper Verderbbericht bei 1024 × 700.");

        _engine = GameEngine.NeuesSpiel(_daten, () => 0.99, _ => { });
        _engine.Stand.Spieler.Geld = -4000;
        _tabs.SelectedIndex = 0; Aktualisieren();
        Waehle(_typ, "handel"); Klick("Schiff kaufen");
        Pruefe(_engine.Stand.Bankrott && _engine.Stand.Runde == 1, "Sofortpleite ohne Monatswechsel");
        Pruefe(!_monat.Enabled && _spielButtons.All(x => !x.Enabled), "Spielaktionen nach Pleite gesperrt");
        Pruefe(_meldung.Text.Contains("BANKROTT") && _meldung.Text.Contains("Besitzwert"), "Pleitegrund angezeigt");
        Bild("08-sofortpleite-1024");
        Console.WriteLine("UI-Prüfung OK: sofortige Pleite beim Schiffskauf, klare Meldung und gesperrte Spielaktionen.");
        Hide();
    }
}

