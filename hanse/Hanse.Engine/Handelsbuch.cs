using System.Text.RegularExpressions;

namespace Hanse.Engine;

public partial class GameEngine
{
    // Auch frühere Spielstände behalten ihre unveränderten Meldungen. Nur die Anzeige
    // fasst bekannte Formulierungen zusammen; unbekannte Hinweise werden weiter gezeigt.
    private static readonly Regex HeimkehrText = new(
        @"^\S+ (?:kehrt aus (?<ort>.+?) heim: (?<menge>\d+) (?<ware>.+?) liegen im Lager, bereit zum Verkauf\.|aus (?<ort>.+?): (?<menge>\d+) (?<ware>.+?) eingelagert(?: – jetzt verkaufbar\.)?)$",
        RegexOptions.CultureInvariant);

    public string BerichtText(Monatsbericht b)
    {
        string kasse = b.Geldfluss > 0 ? $"{b.Geldfluss:N0} Mark mehr in der Kasse."
            : b.Geldfluss < 0 ? $"{-(decimal)b.Geldfluss:N0} Mark weniger in der Kasse."
            : "Deine Kasse ist unverändert.";
        var zeilen = new List<string> { Datum(b.Monat).ToString(), "", kasse };
        if (b.Investitionen > 0) zeilen.Add("Du hast in dein Handelshaus investiert.");
        var lieferungen = new Dictionary<(string ort, string ware), long>();
        var hinweise = new List<string>();
        var gesehen = new HashSet<string>(StringComparer.Ordinal);
        int dauerfahrten = 0, ruhendeVerkaeufe = 0;
        bool verkauft = false;
        void Hinweis(string text) { if (gesehen.Add(text)) hinweise.Add(text); }
        foreach (string text in b.Meldungen)
        {
            var heim = HeimkehrText.Match(text);
            if (heim.Success && long.TryParse(heim.Groups["menge"].Value, out long menge))
            {
                var key = (heim.Groups["ort"].Value, heim.Groups["ware"].Value);
                lieferungen[key] = checked(lieferungen.GetValueOrDefault(key) + menge);
            }
            else if (text.StartsWith("Flottenverwalter ", StringComparison.Ordinal) &&
                     (text.Contains("Schiff(e) gehen auf Fahrt.") || text.Contains("Schiff(e) ausgesandt;"))) dauerfahrten++;
            else if (text.StartsWith("Kontorverwalter:", StringComparison.Ordinal) &&
                     (text.Contains("Die Ware ist verhandelt:") || text.Contains("Verkauft:"))) verkauft = true;
            else if (text.StartsWith("Kontorverwalter:", StringComparison.Ordinal) && text.Contains("pausiert (Mindestpreis/Restbestand)")) ruhendeVerkaeufe++;
            else if (text.StartsWith("Dauerauftrag ", StringComparison.Ordinal) &&
                     (text.Contains("bereits auf See, kein zweiter Auftrag") || text.Contains("bereits unterwegs, übersprungen"))) { }
            else if (text.StartsWith("Dauerauftrag ", StringComparison.Ordinal) && text.Contains("pausiert: Geldreserve"))
                Hinweis("Dauerfahrten ruhen: Die Geldreserve reicht nicht.");
            else if (text.EndsWith("Mark Lohn ausgezahlt; der Dienst beginnt.", StringComparison.Ordinal) ||
                     text.EndsWith("Mark Gehalt bezahlt.", StringComparison.Ordinal)) { }
            else if (Regex.IsMatch(text, @"^\S+: Sturm(?: auf See!|,)"))
                Hinweis(Regex.IsMatch(text, @"(?:See!|,) 0 ") ? "Ein Sturm blieb ohne Warenverlust." : "Sturm auf See: Ladung ging verloren.");
            else if (Regex.IsMatch(text, @"^\S+: (?:Seeräuber entern das Schiff und rauben|Piraten,)"))
                Hinweis(Regex.IsMatch(text, @"(?:rauben|Piraten,) 0 ") ? "Ein Überfall blieb ohne Warenverlust." : "Seeräuber haben Ladung geraubt.");
            else if (text.EndsWith(": Die Geschütze schlagen die Seeräuber in die Flucht. Die Ladung bleibt sicher.", StringComparison.Ordinal) ||
                     text.EndsWith(": Piraten abgewehrt.", StringComparison.Ordinal)) Hinweis("Deine Geschütze haben Seeräuber abgewehrt.");
            else if ((text.StartsWith("Flottenverwalter pausiert:", StringComparison.Ordinal) || text.StartsWith("Kontorverwalter pausiert:", StringComparison.Ordinal)) &&
                     (text.Contains("Lohn") || text.Contains("Gehalt")))
                Hinweis(text.Split(':')[0] + ": Für den Lohn reicht die Kasse nicht.");
            else Hinweis(text);
        }
        if (lieferungen.Count > 0) zeilen.Add("");
        foreach (var (key, menge) in lieferungen)
            zeilen.Add(menge > 0
                ? $"{menge:N0} {key.ware} aus {key.ort} eingetroffen."
                : $"Keine Ware aus {key.ort} eingetroffen ({key.ware}).");
        if (dauerfahrten > 0) zeilen.Add("Dein Flottenverwalter hat neue Fahrten veranlasst.");
        if (verkauft) zeilen.Add("Dein Kontorverwalter hat Waren verkauft.");
        if (ruhendeVerkaeufe > 0) Hinweis("Verkäufe ruhen: Mindestpreis oder Restbestand erreicht.");
        if (hinweise.Count > 0) { zeilen.Add(""); zeilen.AddRange(hinweise); }
        return string.Join("\n", zeilen);
    }
}
