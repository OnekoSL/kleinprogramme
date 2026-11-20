using System.Text.Json;

namespace Hanse.Engine;

/// <summary>Lädt alle Stammdaten (Balancing) aus den JSON-Dateien im data/-Verzeichnis.</summary>
public class Stammdaten
{
    public AusbauDaten Ausbau { get; private set; } = new();
    public KalenderDaten Kalender { get; private set; } = new();
    public string StartJson { get; private set; } = string.Empty;
    public Konstanten Konstanten { get; private set; } = new();
    public Dictionary<string, Ware> Waren { get; private set; } = new();
    public Dictionary<string, Stadt> Staedte { get; private set; } = new();
    public Ausruestung Ausruestung { get; private set; } = new();

    private static readonly JsonSerializerOptions Opt = new()
    {
        IncludeFields = true,
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    public static Stammdaten Laden(string datenVerzeichnis)
    {
        var sd = new Stammdaten
        {
            Konstanten = Load<Konstanten>(datenVerzeichnis, "konstanten.json")
        };

        foreach (var w in Load<List<Ware>>(datenVerzeichnis, "waren.json"))
            sd.Waren.Add(w.Id, w);

        foreach (var s in Load<List<Stadt>>(datenVerzeichnis, "staedte.json"))
            sd.Staedte.Add(s.Id, s);

        sd.Ausruestung = Load<AusruestungDatei>(datenVerzeichnis, "ausruestung.json").Geschuetze;

        sd.Ausbau = Load<AusbauDaten>(datenVerzeichnis, "ausbau.json");
        sd.Kalender = Load<KalenderDaten>(datenVerzeichnis, "kalender.json");
        sd.StartJson = File.ReadAllText(Path.Combine(datenVerzeichnis, "spielstart.json"));
        sd.Pruefen();
        return sd;
    }

    /// <summary>Sucht das data/-Verzeichnis ausgehend von Ausgabeordner und Arbeitsverzeichnis.</summary>
    public static string FindeDatenVerzeichnis()
    {
        var kandidaten = new List<string> { Path.Combine(AppContext.BaseDirectory, "data") };
        foreach (var basis in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
        {
            var dir = new DirectoryInfo(basis);
            while (dir != null)
            {
                kandidaten.Add(Path.Combine(dir.FullName, "data"));
                dir = dir.Parent;
            }
        }
        foreach (var c in kandidaten)
            if (File.Exists(Path.Combine(c, "konstanten.json")))
                return c;
        throw new FileNotFoundException("data-Verzeichnis mit konstanten.json nicht gefunden.");
    }

    private void Pruefen()
    {
        if (Kalender.Startjahr < 1 || Kalender.Startjahr > 9999 || Kalender.Startmonat < 1 || Kalender.Startmonat > 12 ||
            Kalender.Jahreszeiten == null || Kalender.Jahreszeiten.Count != 4 ||
            Kalender.Jahreszeiten.Any(x => x == null || string.IsNullOrWhiteSpace(x.Name) || x.Monate == null || x.Monate.Length != 3 || x.Warenfaktoren == null || x.Preisfaktoren == null ||
                x.Preisfaktoren.Any(w => !Waren.ContainsKey(w.Key) || w.Value <= 0 || w.Value > 2) ||
                !double.IsFinite(x.Sturmfaktor) || x.Sturmfaktor < 0 || x.Sturmfaktor > 3 ||
                x.Warenfaktoren.Any(w => !Waren.ContainsKey(w.Key) || w.Value <= 0 || w.Value > 2)) ||
            !Kalender.Jahreszeiten.SelectMany(x => x.Monate).Order().SequenceEqual(Enumerable.Range(1, 12)))
            throw new InvalidDataException("Ungültige Kalender- oder Jahreszeitdaten.");
        var a = Ausbau;
        var ereignis = Konstanten.Ereignis;
        bool Quote(double x) => double.IsFinite(x) && x >= 0 && x <= 1;
        if (ereignis == null || !Quote(ereignis.AnteilSturm) || !Quote(ereignis.VerlustSturm) || !Quote(ereignis.VerlustPiraten) ||
            Ausruestung.MaxStufe < 0 || Ausruestung.KostenProStufe < 0 || !Quote(Ausruestung.PiratenReduktionProStufe))
            throw new InvalidDataException("Ungültige Ereignis- oder Ausrüstungsparameter.");
        if (!Staedte.TryGetValue("luebeck", out var heimat) || !heimat.Heimatmarkt ||
            Staedte.Values.Count(s => s.Heimatmarkt) != 1 || Waren.Count == 0 ||
            Konstanten.SalzKaufpreis <= 0 || Konstanten.MinusToleranz < 0 ||
            a.HeimatKosten.Length != 3 || a.Lager.Length != 3 || a.AuslandKosten.Length != 3 || a.HafenRabatt.Length != 3 ||
            a.HeimatKosten.Any(x => x < 0) || a.Lager.Any(x => x <= 0) || a.AuslandKosten.Any(x => x < 0) ||
            a.HafenRabatt.Any(x => x < 0 || x >= 1) || a.Geldreserve < 0 ||
            a.SaettigungMax <= 0 || a.Erholung <= 0 || a.PreisMinimum <= 0 || a.PreisMinimum > 1 || a.PreisSchritt <= 0 ||
            a.Schiffe.Count == 0 || a.Schiffe.Select(x => x.Id).Distinct().Count() != a.Schiffe.Count ||
            !a.Schiffe.Any(x => x.Id == "handel"))
            throw new InvalidDataException("Ungültige globale Spiel-/Ausbaudaten.");
        foreach (var p in new[] { a.Flotte, a.Kontor })
            if (p.Stufe < 1 || p.Stufe > 3 || p.Anstellung < 0 || p.Gehalt < 0)
                throw new InvalidDataException("Ungültige Personaldaten.");
        foreach (var t in a.Schiffe)
            if (string.IsNullOrWhiteSpace(t.Id) || t.Kaufpreis <= 0 || t.Ladung <= 0 || t.Ladung > 1000000 ||
                t.Stufe < 1 || t.Stufe > 3 || t.Fahrtfaktor <= 0 || t.Sturmfaktor < 0 || t.Sturmfaktor > 1)
                throw new InvalidDataException("Ungültiger Schiffstyp.");
        foreach (var w in Waren.Values)
            if (string.IsNullOrWhiteSpace(w.Id) || w.VkLuebeckBasis <= 0 || w.VkLuebeckBasis > 1000000 ||
                (w.Verderblich ? w.FrischeMonate < 1 || w.FrischeMonate > 120 || w.VerderbAnteil <= 0 || w.VerderbAnteil > 1 : w.FrischeMonate != 0 || w.VerderbAnteil != 0))
                throw new InvalidDataException("Ungültige Ware.");
        foreach (var s in Staedte.Values)
            if (s.Fahrtkosten < 0 || s.KontorBaukosten < 0 || !Quote(s.Ereignisrisiko) ||
                (!s.Heimatmarkt && (s.Tauschware == null || !Waren.ContainsKey(s.Tauschware) ||
                  s.AusbeutePro100Salz <= 0 || s.AusbeutePro100Salz > 100 ||
                  s.Manufaktur == null || string.IsNullOrWhiteSpace(s.Manufaktur.Name) ||
                  !Waren.ContainsKey(s.Manufaktur.Ware) || s.Manufaktur.Ware == s.Tauschware ||
                  s.Manufaktur.AusbeutePro100Salz <= 0 || s.Manufaktur.AusbeutePro100Salz > 100)))
                throw new InvalidDataException("Ungültige Stadt: " + s.Id);
    }

    private static T Load<T>(string verzeichnis, string datei)
    {
        var pfad = Path.Combine(verzeichnis, datei);
        var json = File.ReadAllText(pfad);
        var wert = JsonSerializer.Deserialize<T>(json, Opt);
        if (wert == null)
            throw new InvalidDataException($"Konnte {datei} nicht lesen.");
        return wert;
    }
}



