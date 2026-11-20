namespace Hanse.Engine;

public class Lagerposten
{
    public string Stadt = "";
    public string Ware = "";
    public int Eingang;
    public int Menge;
}

public partial class GameEngine
{
    // Alte Bestände starten frisch. Warenkennungen und Reiseaufträge bleiben erhalten.
    private static void InitialisiereLagerposten(Spielstand s, Stammdaten d)
    {
        if (s.KontorBestand == null || s.Runde < 1)
            throw new InvalidDataException("Ungültiges Lager.");
        s.Lagerposten = new();
        foreach (var (stadt, lager) in s.KontorBestand)
        {
            if (lager == null) throw new InvalidDataException("Lager fehlt.");
            foreach (var (ware, menge) in lager)
                if (d.Waren.TryGetValue(ware, out var w) && w.Verderblich && menge > 0)
                    s.Lagerposten.Add(new() { Stadt = stadt, Ware = ware, Eingang = s.Runde, Menge = menge });
        }
    }

    private static void PruefeLagerposten(Spielstand s, Stammdaten d)
    {
        if (s.Lagerposten == null || s.Lagerposten.Any(x => x == null || string.IsNullOrEmpty(x.Stadt) || string.IsNullOrEmpty(x.Ware) ||
            !s.KontorBestand.ContainsKey(x.Stadt) || !d.Waren.TryGetValue(x.Ware, out var w) || !w.Verderblich ||
            x.Menge <= 0 || x.Eingang < 1 || x.Eingang > s.Runde) ||
            s.Lagerposten.Select(x => (x.Stadt, x.Ware, x.Eingang)).Distinct().Count() != s.Lagerposten.Count)
            throw new InvalidDataException("Ungültige Lageralter.");
        foreach (var (stadt, lager) in s.KontorBestand)
            foreach (var ware in d.Waren.Values.Where(x => x.Verderblich))
                if (s.Lagerposten.Where(x => x.Stadt == stadt && x.Ware == ware.Id).Sum(x => (long)x.Menge) != lager.GetValueOrDefault(ware.Id))
                    throw new InvalidDataException("Lageralter und Warenbestand stimmen nicht überein.");
    }

    private void Einlagern(string stadt, string ware, int menge)
    {
        if (menge <= 0) return;
        var lager = Stand.KontorBestand[stadt];
        lager[ware] = checked(lager.GetValueOrDefault(ware) + menge);
        if (!Daten.Waren[ware].Verderblich) return;
        var posten = Stand.Lagerposten.SingleOrDefault(x => x.Stadt == stadt && x.Ware == ware && x.Eingang == Stand.Runde);
        if (posten == null) Stand.Lagerposten.Add(new() { Stadt = stadt, Ware = ware, Eingang = Stand.Runde, Menge = menge });
        else posten.Menge = checked(posten.Menge + menge);
    }

    private void LagerEntnehmen(string stadt, string ware, int menge)
    {
        var lager = Stand.KontorBestand[stadt];
        lager[ware] -= menge;
        if (lager[ware] == 0) lager.Remove(ware);
        foreach (var p in Stand.Lagerposten.Where(x => x.Stadt == stadt && x.Ware == ware).OrderBy(x => x.Eingang))
        {
            int teil = Math.Min(menge, p.Menge);
            p.Menge -= teil; menge -= teil;
            if (menge == 0) break;
        }
        Stand.Lagerposten.RemoveAll(x => x.Menge == 0);
    }

    private void LagerVerderben(List<string> log)
    {
        foreach (var gruppe in Stand.Lagerposten.GroupBy(x => (x.Stadt, x.Ware)))
        {
            var w = Daten.Waren[gruppe.Key.Ware];
            int verlust = 0;
            foreach (var p in gruppe)
            {
                if (Stand.Runde - p.Eingang < w.FrischeMonate) continue;
                int teil = (int)Math.Ceiling(p.Menge * w.VerderbAnteil);
                p.Menge -= teil; verlust += teil;
            }
            if (verlust == 0) continue;
            var lager = Stand.KontorBestand[gruppe.Key.Stadt];
            lager[w.Id] -= verlust;
            if (lager[w.Id] == 0) lager.Remove(w.Id);
            log.Add($"{NameStadt(gruppe.Key.Stadt)}: {verlust} {w.Name} im Lager verdorben.");
        }
        Stand.Lagerposten.RemoveAll(x => x.Menge == 0);
    }

    public string LagerHinweis(string ware, string stadt = "luebeck")
    {
        var w = Daten.Waren[ware];
        if (!w.Verderblich) return "Haltbar";
        int? eingang = Stand.Lagerposten.Where(x => x.Stadt == stadt && x.Ware == ware).Min(x => (int?)x.Eingang);
        return eingang.HasValue && Stand.Runde - eingang.Value >= w.FrischeMonate
            ? "Bald verkaufen" : "Frisch";
    }
    public string MarktHinweis(string ware) => Jahreszeit().Preisfaktoren.GetValueOrDefault(ware, 1m) > 1
        ? "Hohe Nachfrage" : "Übliche Nachfrage";
}
