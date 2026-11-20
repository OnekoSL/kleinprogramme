namespace Hanse.Engine;

/// <summary>Grobe Aussicht statt scheinbar sicherer zukünftiger Erlöse.</summary>
public record FahrtEinschaetzung(int Schiffe, string Waren, long Kosten, string Risiko,
    string Gewinn, bool VerlustErwartet, string Warnung, string Saison = "")
{
    public string Text => $"{Schiffe} {(Schiffe == 1 ? "Schiff" : "Schiffe")} · {Waren} · {Kosten:N0} Mark Ausgaben\n" +
        $"{Risiko}. {Gewinn}" + (Saison.Length == 0 ? "" : "\n" + Saison) + (Warnung.Length == 0 ? "" : "\n" + Warnung);
}

public partial class GameEngine
{
    public static string RisikoText(double risiko) => risiko switch
    {
        < 0.10 => "Geringes Risiko",
        < 0.16 => "Mäßiges Risiko",
        _ => "Hohes Risiko"
    };

    public FahrtEinschaetzung FahrtenEinschaetzen(IEnumerable<FahrtWunsch> wuensche)
    {
        var fahrten = FahrtenVorschau(wuensche);
        long kosten = fahrten.Sum(x => x.Kosten);
        var ereignis = Daten.Konstanten.Ereignis;
        decimal ErwarteteMenge(FahrtAngebot f)
        {
            var schiff = Schiff(f.Wunsch.SchiffId);
            decimal sturm = (decimal)f.Sturmanteil;
            decimal abwehr = Math.Min(1m, schiff.Geschuetze * (decimal)Daten.Ausruestung.PiratenReduktionProStufe);
            long sturmverlust = Runden(f.Warenmenge * (decimal)ereignis.VerlustSturm * Typ(schiff.Typ).Sturmfaktor);
            long raubverlust = Runden(f.Warenmenge * (decimal)ereignis.VerlustPiraten);
            return f.Warenmenge - (decimal)f.Risiko * (sturm * sturmverlust + (1 - sturm) * (1 - abwehr) * raubverlust);
        }
        // Näherung: mittlere Rückmenge zum heutigen Markt. Sättigung der gesamten Auswahl
        // gemeinsam berechnen; weder Zufall verbrauchen noch eine Monatsentwicklung vorhersagen.
        long erloes = fahrten.GroupBy(x => x.Ware).Sum(g =>
            VerkaufVorschau(g.Key, checked((int)Runden(g.Sum(ErwarteteMenge)))).Erloes);
        decimal rendite = kosten == 0 ? 0 : (erloes - (decimal)kosten) / kosten;
        string gewinn = rendite switch
        {
            < 0 => "Verluste zu erwarten!",
            < 0.10m => "Kaum Gewinn erwartet.",
            < 0.35m => "Solide Gewinne erwartet.",
            < 0.75m => "Gute Gewinne erwartet.",
            _ => "Sehr gute Gewinne erwartet."
        };
        decimal kasse = Stand.Spieler.Geld - (decimal)kosten;
        string warnung = kasse < 0 && -kasse >= Besitzwert() ? "Diese Fahrt führt zum Bankrott!"
            : kasse < 0 ? (Stand.Spieler.Geld < 0 ? "Die Schulden steigen weiter." : "Die Kasse gerät ins Minus.") : "";
        return new(fahrten.Count, string.Join(", ", fahrten.Select(x => NameWare(x.Ware)).Distinct()),
            kosten, RisikoText(fahrten.Max(x => x.Risiko)), gewinn, rendite < 0, warnung,
            string.Join(" ", fahrten.Select(x => SaisonHinweis(x.Wunsch.Ziel, x.Wunsch.Manufaktur)).Where(x => x.Length > 0).Distinct()));
    }
}
