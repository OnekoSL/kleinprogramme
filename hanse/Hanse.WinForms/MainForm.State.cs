using Hanse.Engine;
namespace Hanse.WinForms;
public partial class MainForm
{
    private static string Id(ComboBox c) => (c.SelectedItem as Auswahl)?.Id ?? "";
    private static void Waehle(ComboBox c, string id)
    {
        for (int i = 0; i < c.Items.Count; i++) if (c.Items[i] is Auswahl a && a.Id == id) { c.SelectedIndex = i; return; }
    }
    private static void Fuellen(ComboBox c, IEnumerable<Auswahl> items)
    {
        string vorher = Id(c); c.BeginUpdate(); c.Items.Clear(); foreach (var x in items) c.Items.Add(x);
        if (c.Items.Count > 0) { c.SelectedIndex = 0; Waehle(c, vorher); } c.EndUpdate();
    }
    private static List<string> AuswahlIds(DataGridView g) => g.SelectedRows.Cast<DataGridViewRow>().OrderBy(x => x.Index).Select(x => (string)x.Tag!).ToList();
    private static void Tabelle(DataGridView g, IEnumerable<(string id, object[] werte)> daten)
    {
        var vorher = AuswahlIds(g); g.Rows.Clear();
        foreach (var (id, werte) in daten) { int i = g.Rows.Add(werte); g.Rows[i].Tag = id; }
        g.ClearSelection();
        foreach (DataGridViewRow row in g.Rows) row.Selected = vorher.Contains((string)row.Tag!);
        if (g.SelectedRows.Count == 0 && g.Rows.Count > 0) g.Rows[0].Selected = true;
    }
    private void Aktualisieren()
    {
        _refresh = true;
        try
        {
            var s = _engine.Stand;
            _status.Text = $"H A N S E   /   DEIN HANDELSHAUS                 {_engine.Datum()} · {_engine.Jahreszeit().Name}\n" +
                $"{s.Spieler.Geld:N0} Mark Bargeld     ·     {_engine.Vermoegen():N0} Mark Unternehmenswert     ·     {GameEngine.RangName(s.Spieler.Rang)}\n" +
                $"Nächste Löhne: {_engine.Gehaelter:N0} Mark    ·    Reserve: {s.Geldreserve:N0}    ·    " +
                (s.Bankrott ? "BANKROTT – Laden oder neues Spiel" : $"Minus-Monate: {s.Spieler.RundenImMinus}/{_daten.Konstanten.MinusToleranz + 1}");
            _karte.Engine = _engine; _karte.Auswahl = _stadt; _karte.Invalidate();
            Tabelle(_flotte, s.Schiffe.Select(x => (x.Id, new object[] { x.Id, _engine.Typ(x.Typ).Name, x.Auftrag is { } a ? "→ " + _engine.NameStadt(a.Ziel) : "Lübeck", x.Auftrag is { } b ? $"{b.SalzMenge}/{x.LadungMax}" : $"0/{x.LadungMax}", x.Geschuetze })));
            Tabelle(_lager, s.KontorBestand["luebeck"].Where(x => x.Value > 0).Select(x => (x.Key, new object[] { _engine.NameWare(x.Key), x.Value, _engine.Preis(x.Key), _engine.VerkaufVorschau(x.Key, x.Value).Erloes, _engine.LagerHinweis(x.Key) })));
            Tabelle(_kontore, s.Spieler.Kontore.Select(id => (id, new object[] { _engine.NameStadt(id), _engine.Stufe(id), _engine.KontorVorteil(id), _engine.KontorRestwert(id) })));
            Tabelle(_auftraege, s.Dauerauftraege.Select((a, i) => (a.SchiffId, new object[] { i + 1, a.SchiffId, _engine.NameStadt(a.Ziel), a.SalzMenge, _engine.NameWare(a.Manufaktur ? _daten.Staedte[a.Ziel].Manufaktur!.Ware : _daten.Staedte[a.Ziel].Tauschware!), a.Aktiv ? "Ja" : "Nein" })));
            Fuellen(_ziel, _daten.Staedte.Values.Where(x => !x.Heimatmarkt).Select(x => new Auswahl(x.Id, x.Name + (_engine.Stufe(x.Id) > 0 ? " · eigenes Kontor" : " · Kontor fehlt"))));
            if (_stadt != "luebeck") Waehle(_ziel, _stadt);
            ProduktFuellen(_produkt, Id(_ziel));
            Fuellen(_typ, _daten.Ausbau.Schiffe.Select(t => new Auswahl(t.Id, $"{t.Name} · {t.Kaufpreis:N0} Mark" + (_engine.SchiffFreigeschaltet(t.Id) ? "" : $" · Stufe {t.Stufe} nötig"))));
            Fuellen(_dauerSchiff, s.Schiffe.Select(x => new Auswahl(x.Id, $"{x.Id} · {_engine.Typ(x.Typ).Name}")));
            Fuellen(_dauerZiel, _daten.Staedte.Values.Where(x => !x.Heimatmarkt).Select(x => new Auswahl(x.Id, x.Name + (_engine.Stufe(x.Id) > 0 ? "" : " · Kontor fehlt"))));
            Fuellen(_regelWare, _daten.Waren.Values.Select(x => new Auswahl(x.Id, x.Name)));
            _reserve.Value = Math.Clamp(s.Geldreserve, 0, _reserve.Maximum);
            _stellenInfo.Text = string.Join("\n\n", new[] { true, false }.Select(f =>
            {
                var p = _engine.PersonalInfo(f);
                return $"{p.Name}: {(_engine.PersonalAngestellt(f) ? "in deinen Diensten" : _engine.PersonalFreigeschaltet(f) ? "zur Anstellung bereit" : $"Stammkontor Stufe {p.Stufe} erforderlich")}\nAnstellung {p.Anstellung:N0} · Lohn {p.Gehalt:N0} Mark/Monat";
            }));
            Fuellen(_berichte, s.Berichte.AsEnumerable().Reverse().Select(x => new Auswahl(x.Monat.ToString(), _engine.Datum(x.Monat).ToString())));
            foreach (var b in _spielButtons) b.Enabled = !s.Bankrott;
            _monat.Enabled = !s.Bankrott;
            StadtInfo(); TypInfo(); MengeAktualisieren(); DauerEditor(); RegelEditor(); BerichtAnzeigen();
        }
        finally { _refresh = false; }
        FahrtInfo(); VerkaufInfo();
    }
    private void StadtWaehlen(string id)
    {
        _stadt = id; _karte.Auswahl = id; _karte.Invalidate();
        bool alt = _refresh; _refresh = true; if (id != "luebeck") Waehle(_ziel, id); _refresh = alt;
        ProduktFuellen(_produkt, Id(_ziel)); StadtInfo(); FahrtInfo();
    }
    private void ProduktFuellen(ComboBox combo, string ziel)
    {
        if (!_daten.Staedte.TryGetValue(ziel, out var stadt) || stadt.Heimatmarkt) return;
        bool alt = _refresh; _refresh = true;
        try
        {
            var m = stadt.Manufaktur!;
            Fuellen(combo, new[]
            {
                new Auswahl("grund", "Grundware: " + _engine.NameWare(stadt.Tauschware!)),
                new Auswahl("manufaktur", m.Name + ": " + _engine.NameWare(m.Ware) +
                    (_engine.ManufakturVerfuegbar(ziel) ? "" : " · Kontor Stufe 3 nötig"))
            });
        }
        finally { _refresh = alt; }
    }
    private void TypInfo()
    {
        if (Id(_typ) == "") return;
        var t = _engine.Typ(Id(_typ));
        _typInfo.Text = $"{t.Name}: {t.Ladung} Ladung, Fahrtkosten ×{t.Fahrtfaktor}, Sturmverlust ×{t.Sturmfaktor}. " +
            (_engine.SchiffFreigeschaltet(t.Id) ? "Zum Kauf bereit." : $"Stammkontor Stufe {t.Stufe} erforderlich.");
    }
    private void StadtInfo()
    {
        var st = _daten.Staedte[_stadt]; int level = _engine.Stufe(_stadt);
        string ausbau = level is 1 or 2 ? $"Nächster Ausbau: {_engine.KontorAusbauKosten(_stadt):N0} Mark." : level == 0 ? $"Kontor errichten: {st.KontorBaukosten:N0} Mark." : "Das Kontor steht in voller Größe.";
        _stadtInfo.Text = $"{st.Name.ToUpperInvariant()}   ·   {(level == 0 ? "Noch kein Kontor" : "Kontor Stufe " + level)}\n" +
            (st.Heimatmarkt ? $"Lager: {_engine.Kapazitaet():N0} je Ware. Verwalter ab Stufe 2/3.\n" : $"{_engine.NameWare(st.Tauschware!)} · {GameEngine.RisikoText(_engine.Wetter(_stadt).Risiko)} · 1 Monat\n") + ausbau + (st.Heimatmarkt ? "" : "\n" + _engine.KontorVorteil(_stadt) + (_engine.SaisonHinweis(_stadt).Length == 0 ? "" : "\n" + _engine.SaisonHinweis(_stadt)));
    }
    private string EinSchiff()
    {
        var ids = AuswahlIds(_flotte); if (ids.Count != 1) throw new InvalidOperationException("Bitte genau ein Schiff auswählen."); return ids[0];
    }
    private List<FahrtWunsch> FahrtAuswahl() => AuswahlIds(_flotte).Select(id => new FahrtWunsch(id, Id(_ziel), _voll.Checked ? _engine.Stand.Schiffe.Single(x => x.Id == id).LadungMax : (int)_salz.Value, Id(_produkt) == "manufaktur")).ToList();
    private void FahrtInfo()
    {
        if (_refresh) return;
        _salz.Enabled = !_voll.Checked;
        var ids = AuswahlIds(_flotte); int max = ids.Count == 0 ? 1 : _engine.Stand.Schiffe.Where(x => ids.Contains(x.Id)).Min(x => x.LadungMax);
        _refresh = true; _salz.Maximum = max; _refresh = false;
        _fahrtInfo.ForeColor = Color.Black;
        try
        {
            if (ids.Count > 0 && _engine.Stand.Schiffe.Where(x => ids.Contains(x.Id)).All(x => x.Auftrag != null))
            {
                _fahrtInfo.Text = string.Join("\n", _engine.Stand.Schiffe.Where(x => ids.Contains(x.Id)).Select(x =>
                    $"{x.Id} auf See: {_engine.NameWare(x.Auftrag!.Ware)} aus {_engine.NameStadt(x.Auftrag.Ziel)} erwartet."));
                return;
            }
            var p = _engine.FahrtenEinschaetzen(FahrtAuswahl());
            _fahrtInfo.Text = p.Text;
            _fahrtInfo.ForeColor = p.VerlustErwartet || p.Warnung.Length > 0 ? Color.Firebrick : Color.Black;
        }
        catch (InvalidOperationException ex) { _fahrtInfo.Text = ex.Message; }
    }
    private void MengeAktualisieren()
    {
        var ids = AuswahlIds(_lager); int max = ids.Count == 1 ? Math.Max(1, _engine.Stand.KontorBestand["luebeck"].GetValueOrDefault(ids[0])) : 1;
        bool alt = _refresh; _refresh = true; _menge.Maximum = max; _menge.Value = max; _menge.Enabled = ids.Count == 1; _refresh = alt;
    }
    private Dictionary<string, int> VerkaufAuswahl()
    {
        var ids = AuswahlIds(_lager);
        return ids.ToDictionary(x => x, x => ids.Count == 1 ? (int)_menge.Value : _engine.Stand.KontorBestand["luebeck"][x]);
    }
    private void VerkaufInfo()
    {
        if (_refresh) return;
        try { var p = _engine.VerkaeufeVorschau(VerkaufAuswahl()); _verkaufInfo.Text = $"Vorschau: {p.Sum(x => x.Menge):N0} Einheiten → {p.Sum(x => x.Erloes):N0} Mark Gesamterlös."; }
        catch (InvalidOperationException ex) { _verkaufInfo.Text = ex.Message; }
    }
    private void DauerEditor()
    {
        var id = Id(_dauerSchiff); var s = _engine.Stand.Schiffe.FirstOrDefault(x => x.Id == id); if (s == null) return;
        var a = _engine.Stand.Dauerauftraege.FirstOrDefault(x => x.SchiffId == id);
        _dauerSalz.Maximum = s.LadungMax; _dauerSalz.Value = a?.SalzMenge ?? s.LadungMax; _dauerAktiv.Checked = a?.Aktiv ?? false;
        Waehle(_dauerZiel, a?.Ziel ?? (_stadt == "luebeck" ? "hamburg" : _stadt));
        ProduktFuellen(_dauerProdukt, Id(_dauerZiel)); Waehle(_dauerProdukt, a?.Manufaktur == true ? "manufaktur" : "grund");
        _dauerInfo.Text = "Bei knapper Kasse gilt deine Reihenfolge. Schiffe auf See erhalten keinen zweiten Auftrag. Nur ein bezahlter Flottenverwalter schickt sie wieder auf Fahrt.";
    }
    private void RegelEditor()
    {
        string id = Id(_regelWare); if (id == "") return;
        var r = _engine.Stand.Verkaufsregeln.GetValueOrDefault(id);
        _minPreis.Value = r?.Mindestpreis ?? _daten.Waren[id].VkLuebeckBasis; _rest.Value = r?.Restbestand ?? 0; _regelAktiv.Checked = r?.Aktiv ?? false;
        _regelInfo.Text = $"Aktueller Preis: {_engine.Preis(id)} Mark. Aktive Regeln: {_engine.Stand.Verkaufsregeln.Count(x => x.Value.Aktiv)}.";
    }
    private void BerichtAnzeigen()
    {
        if (int.TryParse(Id(_berichte), out int monat) && _engine.Stand.Berichte.FirstOrDefault(x => x.Monat == monat) is { } b) _bericht.Text = _engine.BerichtText(b).Replace("\n", Environment.NewLine);
        else _bericht.Text = "Hier erfährst du nach jedem Monat, wie deine Geschäfte liefen und was deine Schiffe heimgebracht haben.";
        _bericht.Select(0, 0);
    }
}


