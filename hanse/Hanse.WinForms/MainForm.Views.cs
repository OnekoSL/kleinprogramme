using Hanse.Engine;
namespace Hanse.WinForms;
public partial class MainForm
{
    private void BauFlotte()
    {
        var f = Fluss(); Hinweis(f, "Mehrere Schiffe wählen: Strg/Umschalt.");
        Feld(f, "Zielhafen", _ziel); Feld(f, "Rückware – Grundware oder Manufakturware", _produkt); f.Controls.Add(Zeile(_voll, _salz)); LabelIn(f, _fahrtInfo);

        Feld(f, "Schiff erwerben – Auswahl nach Ausbau des Stammkontors", _typ); LabelIn(f, _typInfo);
        _typ.SelectedIndexChanged += (_, _) => { if (!_refresh) TypInfo(); };
        var schiffsAktionen = ButtonRaster(2,
            Knopf("Schiff kaufen", () => Tun(_engine.SchiffKaufen(Id(_typ)))),
            Knopf("Geschütze +1", () => Tun(_engine.SchiffAusruesten(EinSchiff()))),
            Knopf("Schiff verkaufen", () =>
            {
                string id = EinSchiff();
                if (Bestaetigen($"{id} samt Ausrüstung für {_engine.SchiffRestwert(id):N0} Mark verkaufen?")) Tun(_engine.SchiffVerkaufen(id));
            }),
            Knopf("Geschütze −1 verkaufen", () => Tun(_engine.GeschuetzVerkaufen(EinSchiff()))));
        var festeAktionen = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = Padding.Empty };
        festeAktionen.RowStyles.Add(new(SizeType.Percent, 100f / 3));
        festeAktionen.RowStyles.Add(new(SizeType.Percent, 200f / 3));
        festeAktionen.Controls.Add(ButtonRaster(1, Knopf("Gewählte Schiffe auf Fahrt schicken", () => Tun(_engine.SchiffeAussenden(FahrtAuswahl())))), 0, 0);
        festeAktionen.Controls.Add(schiffsAktionen, 0, 1);
        TabMitGrid("Flotte", _flotte, f, 305, festeAktionen);
        _flotte.SelectionChanged += (_, _) => { if (!_refresh) FahrtInfo(); };
        _ziel.SelectedIndexChanged += (_, _) => { if (!_refresh && Id(_ziel) != "") StadtWaehlen(Id(_ziel)); };
        _produkt.SelectedIndexChanged += (_, _) => { if (!_refresh) FahrtInfo(); };
        _voll.CheckedChanged += (_, _) => FahrtInfo(); _salz.ValueChanged += (_, _) => { if (!_refresh) FahrtInfo(); };
    }
    private void BauLager()
    {
        var f = Fluss(); Hinweis(f, "Mehrere Waren auswählen: vollständige Bestände gemeinsam verkaufen. Bei einer Ware ist die Menge wählbar.");
        Feld(f, "Verkaufsmenge bei einzelner Ware", _menge); LabelIn(f, _verkaufInfo);
        f.Controls.Add(Zeile(Knopf("Auswahl verkaufen", () => Tun(_engine.WarenVerkaufen(VerkaufAuswahl()))), Knopf("Alle Waren auswählen", () => _lager.SelectAll())));
        Hinweis(f, "Jahreszeit und Nachfrage bestimmen den Preis. Ältere Ware wird zuerst verkauft. Frische Lagerüberschüsse bleiben bis zum Monatsabschluss verkaufbar.");
        TabMitGrid("Lager", _lager, f, 245);
        _lager.SelectionChanged += (_, _) => { if (!_refresh) { MengeAktualisieren(); VerkaufInfo(); } };
        _menge.ValueChanged += (_, _) => { if (!_refresh) VerkaufInfo(); };
    }
    private void BauKontore()
    {
        _kontore.MultiSelect = false;
        _kontore.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
        _kontore.Columns[1].FillWeight = 40; _kontore.Columns[2].FillWeight = 220;
        _kontore.Columns[3].FillWeight = 65;
        var f = Fluss(); Hinweis(f, "Wähle dein Kontor oder eine Stadt auf der Karte. Mit dem Stammkontor wachsen die Auswahl an Schiffen und die Zahl deiner Verwalterstellen.");
        f.Controls.Add(Zeile(Knopf("Gewähltes Kontor ausbauen", () => Tun(_engine.KontorAusbauen(_stadt))), Knopf("Auslandskontor verkaufen", () =>
        {
            if (Bestaetigen($"Kontor {_engine.NameStadt(_stadt)} für {_engine.KontorRestwert(_stadt):N0} Mark verkaufen?")) Tun(_engine.KontorVerkaufen(_stadt));
        })));
        Hinweis(f, "Ausland Stufe 2: 5 % weniger Fahrtkosten. Stufe 3: 10 % und eine Manufaktur. Wähle je Fahrt Grundware oder Erzeugnis. Kontorverkauf erst nach Heimkehr aller Schiffe; Daueraufträge ruhen danach.");
        TabMitGrid("Kontore", _kontore, f, 190);
        _kontore.SelectionChanged += (_, _) => { if (!_refresh && AuswahlIds(_kontore).FirstOrDefault() is { } id) StadtWaehlen(id); };
    }
    private void BauPersonal()
    {
        var tab = new TabPage("Verwalter"); var sub = new TabControl { Dock = DockStyle.Fill }; tab.Controls.Add(sub); _tabs.TabPages.Add(tab);
        var stellen = Fluss(); LabelIn(stellen, _stellenInfo);
        stellen.Controls.Add(Zeile(Knopf("Flottenverwalter anstellen", () => Tun(_engine.PersonalAnstellen(true))), Knopf("Flottenverwalter entlassen", () => Tun(_engine.PersonalEntlassen(true)))));
        stellen.Controls.Add(Zeile(Knopf("Kontorverwalter anstellen", () => Tun(_engine.PersonalAnstellen(false))), Knopf("Kontorverwalter entlassen", () => Tun(_engine.PersonalEntlassen(false)))));
        Feld(stellen, "Geldreserve für automatische Fahrten", _reserve);
        stellen.Controls.Add(Knopf("Reserve speichern", () => Tun(_engine.ReserveSetzen((long)_reserve.Value))));
        Hinweis(stellen, "Zuerst wird der Lohn gezahlt: Flotte vor Kontor. Ohne Lohn ruht der Dienst für diesen Monat; Lohnschulden entstehen nicht. Dann folgen Verkauf und Dauerfahrten. Bei Entlassung bleiben deine Vorgaben erhalten.");
        var st = new TabPage("Stellen") { BackColor = BackColor }; st.Controls.Add(stellen); sub.TabPages.Add(st);
        var f = Fluss(); Feld(f, "Schiff", _dauerSchiff); Feld(f, "Zielkontor", _dauerZiel); Feld(f, "Rückware", _dauerProdukt); Feld(f, "Salzmenge", _dauerSalz); f.Controls.Add(_dauerAktiv);
        f.Controls.Add(Knopf("Dauerauftrag speichern", () => Tun(_engine.DauerauftragSetzen(Id(_dauerSchiff), Id(_dauerZiel), (int)_dauerSalz.Value, _dauerAktiv.Checked, Id(_dauerProdukt) == "manufaktur"))));
        f.Controls.Add(Zeile(Knopf("Priorität ↑", () => Tun(_engine.DauerauftragVerschieben(Id(_dauerSchiff), -1))), Knopf("Priorität ↓", () => Tun(_engine.DauerauftragVerschieben(Id(_dauerSchiff), 1)))));
        LabelIn(f, _dauerInfo);
        _auftraege.MultiSelect = false;
        _auftraege.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
        var routeTab = new TabPage("Dauerfahrten") { BackColor = BackColor };
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1 };
        layout.RowStyles.Add(new(SizeType.Percent, 35)); layout.RowStyles.Add(new(SizeType.Percent, 65));
        layout.Controls.Add(_auftraege, 0, 0); layout.Controls.Add(f, 0, 1); routeTab.Controls.Add(layout); sub.TabPages.Add(routeTab);
        _dauerZiel.SelectedIndexChanged += (_, _) => { if (!_refresh) ProduktFuellen(_dauerProdukt, Id(_dauerZiel)); };
        _dauerSchiff.SelectedIndexChanged += (_, _) => { if (!_refresh) DauerEditor(); };
        _auftraege.SelectionChanged += (_, _) => { if (!_refresh && AuswahlIds(_auftraege).FirstOrDefault() is { } id) { Waehle(_dauerSchiff, id); DauerEditor(); } };
        var regeln = Fluss(); Feld(regeln, "Ware", _regelWare); Feld(regeln, "Mindestpreis je Einheit (Mark)", _minPreis); Feld(regeln, "Mindestens im Lager behalten", _rest);
        regeln.Controls.Add(_regelAktiv); regeln.Controls.Add(Knopf("Verkaufsregel speichern", () => Tun(_engine.VerkaufsregelSetzen(Id(_regelWare), (int)_minPreis.Value, (int)_rest.Value, _regelAktiv.Checked))));
        LabelIn(regeln, _regelInfo); Hinweis(regeln, "Dein Verwalter verkauft keine weitere Einheit unter deinem Mindestpreis. Nur ein bezahlter Kontorverwalter führt die Regeln aus.");
        var regelTab = new TabPage("Verkaufsregeln") { BackColor = BackColor }; regelTab.Controls.Add(regeln); sub.TabPages.Add(regelTab);
        _regelWare.SelectedIndexChanged += (_, _) => { if (!_refresh) RegelEditor(); };
    }
    private void BauBericht()
    {
        var tab = new TabPage("Handelsbuch"); _berichte.Dock = DockStyle.Top; tab.Controls.Add(_bericht); tab.Controls.Add(_berichte); _tabs.TabPages.Add(tab);
        _berichte.SelectedIndexChanged += (_, _) => BerichtAnzeigen();
    }
}



