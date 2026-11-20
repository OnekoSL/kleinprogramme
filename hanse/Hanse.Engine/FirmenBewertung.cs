namespace Hanse.Engine;

/// <summary>Gemeinsame Bewertung für Anzeige, Transaktionen und Spielstandsprüfung.</summary>
internal static class FirmenBewertung
{
    internal static int Preis(Spielstand stand, Stammdaten daten, string ware, int? saettigung = null)
    {
        if (!daten.Waren.TryGetValue(ware, out var w)) throw new InvalidOperationException("Unbekannte Ware.");
        int s = Math.Clamp(saettigung ?? stand.Saettigung.GetValueOrDefault(ware), 0, daten.Ausbau.SaettigungMax);
        int monat = (int)(((long)stand.Startmonat - 1 + stand.Runde - 1) % 12) + 1;
        decimal saison = daten.Kalender.Jahreszeiten.Single(x => x.Monate.Contains(monat)).Preisfaktoren.GetValueOrDefault(ware, 1m);
        return (int)GameEngine.Runden(w.VkLuebeckBasis * saison * Math.Max(daten.Ausbau.PreisMinimum, 1 - s * daten.Ausbau.PreisSchritt));
    }
    internal static long KontorRestwert(Spielstand stand, Stammdaten daten, string stadt)
    {
        int stufe = stand.KontorStufen.GetValueOrDefault(stadt);
        if (stufe == 0) return 0;
        long kosten = daten.Staedte[stadt].KontorBaukosten;
        for (int i = 1; i < stufe; i++)
            kosten += stadt == "luebeck" ? daten.Ausbau.HeimatKosten[i] : GameEngine.Runden(daten.Staedte[stadt].KontorBaukosten * daten.Ausbau.AuslandKosten[i]);
        return kosten / 2;
    }
    internal static long SchiffRestwert(Spielstand stand, Stammdaten daten, string id)
    {
        var s = stand.Schiffe.SingleOrDefault(x => x.Id == id) ?? throw new InvalidOperationException("Unbekanntes Schiff.");
        var typ = daten.Ausbau.Schiffe.Single(x => x.Id == s.Typ);
        return typ.Kaufpreis / 2 + (long)s.Geschuetze * (daten.Ausruestung.KostenProStufe / 2);
    }
    internal static long Warenwert(Spielstand stand, Stammdaten daten) =>
        stand.KontorBestand.Values.Sum(l => l.Sum(x => (long)x.Value * Preis(stand, daten, x.Key)));
    internal static long Besitzwert(Spielstand stand, Stammdaten daten) =>
        Warenwert(stand, daten) + stand.Schiffe.Sum(x => SchiffRestwert(stand, daten, x.Id)) +
        stand.Spieler.Kontore.Sum(x => KontorRestwert(stand, daten, x));
    internal static bool SofortPleite(Spielstand stand, Stammdaten daten) =>
        stand.Spieler.Geld < 0 && -stand.Spieler.Geld >= Besitzwert(stand, daten);
}
