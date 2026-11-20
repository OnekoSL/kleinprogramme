namespace Hanse.Engine;

public class KalenderDaten
{
    public int Startjahr;
    public int Startmonat;
    public List<JahreszeitDaten> Jahreszeiten = new();
}
public class JahreszeitDaten
{
    public string Name = "";
    public int[] Monate = [];
    public double Sturmfaktor = 1;
    public Dictionary<string, decimal> Warenfaktoren = new();
    public Dictionary<string, decimal> Preisfaktoren = new();
}
public record Handelsdatum(long Jahr, int Monat)
{
    private static readonly string[] Namen = ["Januar", "Februar", "März", "April", "Mai", "Juni", "Juli", "August", "September", "Oktober", "November", "Dezember"];
    public override string ToString() => $"{Namen[Monat - 1]} {Jahr}";
}
public record Reisewetter(double Risiko, double Sturmanteil);

public partial class GameEngine
{
    public Handelsdatum Datum(int? runde = null)
    {
        int r = runde ?? Stand.Runde;
        if (r < 1) throw new ArgumentOutOfRangeException(nameof(runde));
        long vergangen = (long)Stand.Startmonat - 1 + r - 1;
        return new(Stand.Startjahr + vergangen / 12, (int)(vergangen % 12) + 1);
    }
    public JahreszeitDaten Jahreszeit(int? runde = null) => Daten.Kalender.Jahreszeiten.Single(x => x.Monate.Contains(Datum(runde).Monat));
    public decimal Saisonfaktor(string ziel, bool manufaktur = false) => Jahreszeit().Warenfaktoren.GetValueOrDefault(manufaktur ? Daten.Staedte[ziel].Manufaktur!.Ware : Daten.Staedte[ziel].Tauschware ?? "", 1m);
    public string SaisonHinweis(string ziel, bool manufaktur = false)
    {
        decimal faktor = Saisonfaktor(ziel, manufaktur);
        if (faktor == 1) return "";
        string ware = NameWare(manufaktur ? Daten.Staedte[ziel].Manufaktur!.Ware : Daten.Staedte[ziel].Tauschware!);
        return faktor > 1 ? $"Reichliches Angebot: {ware}." : $"Knappes Angebot: {ware}.";
    }
    public Reisewetter Wetter(string ziel)
    {
        double basis = Daten.Staedte[ziel].Ereignisrisiko, anteil = Daten.Konstanten.Ereignis.AnteilSturm;
        double faktor = Jahreszeit().Sturmfaktor;
        if (faktor == 1) return new(basis, anteil);
        // Nur Sturmgefahr ändern; Piraten bleiben von der Jahreszeit unabhängig.
        double piraten = basis * (1 - anteil);
        double sturm = Math.Min(1 - piraten, basis * anteil * faktor);
        double risiko = sturm + piraten;
        return new(risiko, risiko > 0 ? sturm / risiko : 0);
    }
}
