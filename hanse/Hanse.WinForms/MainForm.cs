using Hanse.Engine;
namespace Hanse.WinForms;

/// <summary>UI-Interaktion; Wirtschaftsregeln kommen ausschließlich aus der Engine.</summary>
public partial class MainForm : Form
{
    private readonly Stammdaten _daten;
    private GameEngine _engine;
    private bool _refresh;
    private string _stadt = "hamburg";
    private readonly Label _status = new(), _stadtInfo = new(), _fahrtInfo = new(), _verkaufInfo = new(), _meldung = new();
    private readonly Label _stellenInfo = new(), _dauerInfo = new(), _regelInfo = new(), _typInfo = new();
    private readonly HanseMap _karte = new() { Dock = DockStyle.Fill };
    private readonly TabControl _tabs = new() { Dock = DockStyle.Fill };
    private readonly DataGridView _flotte = Grid("Schiff", "Typ", "Status", "Ladung", "Geschütze");
    private readonly DataGridView _lager = Grid("Ware", "Bestand", "Preis jetzt", "Erlös gesamt", "Lagerzustand");
    private readonly DataGridView _kontore = Grid("Stadt", "Stufe", "Vorteil", "Restwert");
    private readonly DataGridView _auftraege = Grid("Prio", "Schiff", "Ziel", "Salz", "Rückware", "Aktiv");
    private readonly ComboBox _produkt = Combo(), _dauerProdukt = Combo();
    private readonly ComboBox _ziel = Combo(), _typ = Combo(), _dauerSchiff = Combo(), _dauerZiel = Combo(), _regelWare = Combo(), _berichte = Combo();
    private readonly NumericUpDown _salz = Zahl(1, 100, 100), _menge = Zahl(1, 1, 1), _reserve = Zahl(0, 1000000000000, 1000);
    private readonly NumericUpDown _dauerSalz = Zahl(1, 1000000, 100), _minPreis = Zahl(0, int.MaxValue, 0), _rest = Zahl(0, int.MaxValue, 0);
    private readonly CheckBox _voll = new() { Text = "Volle Ladung je Schiff", Checked = true, AutoSize = true };
    private readonly CheckBox _dauerAktiv = new() { Text = "Dauerauftrag aktiv", AutoSize = true }, _regelAktiv = new() { Text = "Verkaufsregel aktiv", AutoSize = true };
    private readonly TextBox _bericht = new() { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill, Font = new Font("Segoe UI", 10), TabStop = false };
    private readonly List<Button> _spielButtons = new();
    private readonly Button _monat = new();
    private sealed record Auswahl(string Id, string Text) { public override string ToString() => Text; }

    public MainForm()
    {
        _daten = Stammdaten.Laden(Stammdaten.FindeDatenVerzeichnis());
        _engine = GameEngine.NeuesSpiel(_daten);
        Text = "Hanse – Dein Handelshaus"; Size = new(1320, 880); MinimumSize = new(1024, 700);
        StartPosition = FormStartPosition.CenterScreen; Font = new("Segoe UI", 9); BackColor = Color.FromArgb(246, 244, 238);
        AutoScaleMode = AutoScaleMode.Dpi;
        Aufbau(); Aktualisieren();
        _meldung.Text = "Sei willkommen in Lübeck! Wähle einen Hafen und gründe dort dein erstes Kontor.";
    }
    private static ComboBox Combo() => new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 300, DropDownWidth = 500 };
    private static NumericUpDown Zahl(decimal min, decimal max, decimal wert) => new() { Minimum = min, Maximum = max, Value = wert, Width = 115, ThousandsSeparator = true };
    private static DataGridView Grid(params string[] spalten)
    {
        var g = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
            RowHeadersVisible = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            BackgroundColor = Color.White, BorderStyle = BorderStyle.None, MultiSelect = true, AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells,
            EnableHeadersVisualStyles = false };
        g.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(230, 236, 233);
        g.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(29, 58, 62);
        g.DefaultCellStyle.SelectionBackColor = Color.FromArgb(208, 228, 222);
        g.DefaultCellStyle.SelectionForeColor = Color.Black;
        g.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 249, 246);
        foreach (var s in spalten) g.Columns.Add(s, s);
        return g;
    }
    private static FlowLayoutPanel Fluss() => new() { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new(12) };
    private static void Hinweis(FlowLayoutPanel f, string text) => f.Controls.Add(new Label { Text = text, AutoSize = true, MaximumSize = new(380, 0), Margin = new(3, 8, 3, 5) });
    private static void Feld(FlowLayoutPanel f, string text, Control control) { Hinweis(f, text); f.Controls.Add(control); }
    private Button Knopf(string text, Action action, bool spiel = true)
    {
        var b = new Button { Text = text, AutoSize = true, MinimumSize = new(130, 32), Padding = new(6, 2, 6, 2), FlatStyle = FlatStyle.Flat, BackColor = Color.White, Margin = new(3, 4, 3, 4) };
        b.Click += (_, _) => Sicher(action);
        if (spiel) _spielButtons.Add(b);
        return b;
    }
    private static FlowLayoutPanel Zeile(params Control[] controls)
    {
        var f = new FlowLayoutPanel { AutoSize = true, WrapContents = true, MaximumSize = new(410, 0), Margin = new(0) };
        f.Controls.AddRange(controls); return f;
    }
    private void LabelIn(FlowLayoutPanel f, Label l) { l.AutoSize = true; l.MaximumSize = new(380, 0); l.Margin = new(3, 9, 3, 9); f.Controls.Add(l); }
    private static TableLayoutPanel ButtonRaster(int spalten, params Button[] buttons)
    {
        int zeilen = (buttons.Length + spalten - 1) / spalten;
        var raster = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = spalten, RowCount = zeilen,
            Margin = Padding.Empty, Padding = new Padding(4)
        };
        for (int i = 0; i < spalten; i++) raster.ColumnStyles.Add(new(SizeType.Percent, 100f / spalten));
        for (int i = 0; i < zeilen; i++) raster.RowStyles.Add(new(SizeType.Percent, 100f / zeilen));
        for (int i = 0; i < buttons.Length; i++)
        {
            var b = buttons[i];
            b.AutoSize = false; b.MinimumSize = Size.Empty; b.Dock = DockStyle.Fill;
            b.Margin = new Padding(4); b.Padding = new Padding(4, 2, 4, 2);
            raster.Controls.Add(b, i % spalten, i / spalten);
        }
        return raster;
    }
    private void TabMitGrid(string titel, Control grid, FlowLayoutPanel aktionen, int hoehe, Control? festeAktionen = null)
    {
        var tab = new TabPage(titel) { BackColor = BackColor };
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = festeAktionen == null ? 2 : 3 };
        if (festeAktionen == null)
        {
            layout.RowStyles.Add(new(SizeType.Percent, 100));
            layout.RowStyles.Add(new(SizeType.Absolute, hoehe));
        }
        else
        {
            layout.RowStyles.Add(new(SizeType.Percent, 35));
            layout.RowStyles.Add(new(SizeType.Percent, 65));
            layout.RowStyles.Add(new(SizeType.Absolute, 144));
            layout.Controls.Add(festeAktionen, 0, 2);
        }
        layout.Controls.Add(grid, 0, 0); layout.Controls.Add(aktionen, 0, 1); tab.Controls.Add(layout); _tabs.TabPages.Add(tab);
    }
    private void Aufbau()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new(12) };
        root.RowStyles.Add(new(SizeType.Absolute, 88)); root.RowStyles.Add(new(SizeType.Percent, 100)); root.RowStyles.Add(new(SizeType.Absolute, 90));
        _status.Dock = DockStyle.Fill; _status.BackColor = Color.FromArgb(25, 53, 62); _status.ForeColor = Color.White;
        _status.Font = new("Segoe UI", 11); _status.Padding = new(14, 9, 8, 4); root.Controls.Add(_status, 0, 0);
        var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new(0, 12, 0, 6) };
        body.ColumnStyles.Add(new(SizeType.Percent, 50)); body.ColumnStyles.Add(new(SizeType.Percent, 50));
        var left = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = new(0, 0, 12, 0) };
        left.RowStyles.Add(new(SizeType.Percent, 100)); left.RowStyles.Add(new(SizeType.Absolute, 174));
        left.Controls.Add(_karte, 0, 0); _karte.StadtGewaehlt += id => StadtWaehlen(id);
        var city = Fluss(); city.BackColor = Color.FromArgb(235, 233, 221); LabelIn(city, _stadtInfo);
        city.Controls.Add(Zeile(Knopf("Kontor errichten", () => Tun(_engine.KontorBauen(_stadt))), Knopf("Kontor ausbauen", () => Tun(_engine.KontorAusbauen(_stadt)))));
        left.Controls.Add(city, 0, 1); body.Controls.Add(left, 0, 0); body.Controls.Add(_tabs, 1, 0); root.Controls.Add(body, 0, 1);
        var foot = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = Padding.Empty };
        foot.RowStyles.Add(new(SizeType.Absolute, 30)); foot.RowStyles.Add(new(SizeType.Percent, 100));
        _meldung.Dock = DockStyle.Fill; _meldung.Padding = new(8, 4, 8, 0); _meldung.AutoEllipsis = true;
        _meldung.ForeColor = Color.FromArgb(34, 87, 75); foot.Controls.Add(_meldung, 0, 0);
        _monat.Text = "Monat abschließen →"; _monat.BackColor = Color.FromArgb(26, 104, 109);
        _monat.ForeColor = Color.White; _monat.FlatStyle = FlatStyle.Flat;
        _monat.Click += (_, _) => Sicher(Monat);
        var nav = ButtonRaster(4, Knopf("Neues Spiel", Neu, false), Knopf("Laden", Laden, false), Knopf("Speichern", Speichern, false), _monat);
        foot.Controls.Add(nav, 0, 1); root.Controls.Add(foot, 0, 2); Controls.Add(root);
        BauFlotte(); BauLager(); BauKontore(); BauPersonal(); BauBericht();
    }
    private void Tun((bool ok, string msg) r) { _meldung.Text = r.msg; _meldung.ForeColor = r.ok && !_engine.Stand.Bankrott ? Color.FromArgb(34, 87, 75) : Color.Firebrick; Aktualisieren(); }
    private void Sicher(Action action)
    {
        try { action(); }
        catch (Exception ex) { _meldung.Text = "Aktion nicht abgeschlossen: " + ex.Message; _meldung.ForeColor = Color.Firebrick; }
    }
    private bool Bestaetigen(string text) => MessageBox.Show(this, text, "Hanse", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
    private void Monat()
    {
        _engine.RundeBeenden(); Aktualisieren();
        if (_berichte.Items.Count > 0) _berichte.SelectedIndex = 0;
        _meldung.Text = _engine.Stand.Bankrott ? _engine.BankrottMeldung : "Ein neuer Monat bricht an. Die heimgebrachte Ware liegt im Lager. Näheres im Handelsbuch.";
        _tabs.SelectedIndex = _tabs.TabPages.Count - 1;
    }
    private void Speichern()
    {
        using var d = new SaveFileDialog { Filter = "Hanse-Spielstand|*.sav.json", FileName = "handelshaus.sav.json" };
        if (d.ShowDialog(this) == DialogResult.OK) { _engine.Speichern(d.FileName); _meldung.Text = "Deine Geschäfte sind festgehalten. Spielstand gespeichert."; }
    }
    private void Laden()
    {
        using var d = new OpenFileDialog { Filter = "Hanse-Spielstand / Sicherung|*.json;*.bak|Alle Dateien|*.*", InitialDirectory = Path.GetDirectoryName(GameEngine.AutosavePfad) };
        if (d.ShowDialog(this) != DialogResult.OK) return;
        _engine.Laden(d.FileName); Aktualisieren(); _meldung.Text = _engine.Stand.Bankrott ? _engine.BankrottMeldung : "Die Kontorbücher liegen bereit. Spielstand geladen; prüfe Flotte, Verwalter und Handelsbuch.";
    }
    private void Neu()
    {
        if (!Bestaetigen("Neues Spiel beginnen? Nicht gespeicherter Fortschritt wird verworfen.")) return;
        _engine = GameEngine.NeuesSpiel(_daten); _stadt = "hamburg"; Aktualisieren(); _meldung.Text = "Dein Handelshaus ist gegründet. Mögen Wind und Handel dir gewogen sein!";
    }
}




