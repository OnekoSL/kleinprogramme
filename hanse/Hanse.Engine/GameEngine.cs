using System.Text.Json;

namespace Hanse.Engine;

/// <summary>Alle Wirtschaftsregeln liegen hier; UI und Konsole verwenden dieselben Vorschauen.</summary>
public partial class GameEngine
{
    public Stammdaten Daten { get; }
    public Spielstand Stand { get; private set; }
    private readonly Func<double>? _testRandom;
    private readonly Action<Spielstand> _autosave;
    public static string AutosavePfad => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Hanse", "Saves", "autosave.sav.json");
    internal static readonly JsonSerializerOptions JsonOpt = new()
    {
        IncludeFields = true, WriteIndented = true, PropertyNameCaseInsensitive = true,
        IgnoreReadOnlyProperties = true
    };

    public GameEngine(Stammdaten daten, Spielstand stand, Func<double>? rng = null, Action<Spielstand>? autosave = null)
    {
        Daten = daten;
        PruefeStand(stand, daten);
        Stand = stand;
        PruefeSofortBankrott();
        _testRandom = rng;
        _autosave = autosave ?? (s => SchreibeAtomar(AutosavePfad, s));
    }

    public static GameEngine NeuesSpiel(Stammdaten daten, Func<double>? rng = null, Action<Spielstand>? autosave = null)
    {
        var options = new JsonSerializerOptions(JsonOpt) { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };
        var s = JsonSerializer.Deserialize<Spielstand>(daten.StartJson, options)
            ?? throw new InvalidDataException("Startvorlage ist leer.");
        s.Version = 5;
        s.Startjahr = daten.Kalender.Startjahr; s.Startmonat = daten.Kalender.Startmonat;
        s.Zufallszustand = (uint)Random.Shared.NextInt64(1, uint.MaxValue);
        s.KontorStufen = s.Spieler.Kontore.ToDictionary(x => x, _ => 1);
        s.Saettigung = daten.Waren.Keys.ToDictionary(x => x, _ => 0);
        s.Geldreserve = daten.Ausbau.Geldreserve;
        InitialisiereLagerposten(s, daten);
        return new GameEngine(daten, s, rng, autosave);
    }

    public int Stufe(string stadt = "luebeck") => Stand.KontorStufen.GetValueOrDefault(stadt);
    public int Kapazitaet(string stadt = "luebeck") => Daten.Ausbau.Lager[Math.Max(1, Stufe(stadt)) - 1];
    public Schiffstyp Typ(string id) => Daten.Ausbau.Schiffe.Single(x => x.Id == id);
    public long Gehaelter => (Stand.Flottenverwalter ? Daten.Ausbau.Flotte.Gehalt : 0) + (Stand.Kontorverwalter ? Daten.Ausbau.Kontor.Gehalt : 0);
    public string NameWare(string id) => Daten.Waren[id].Name;
    public string NameStadt(string id) => Daten.Staedte[id].Name;
    public static long Runden(decimal x) => checked((long)Math.Round(x, MidpointRounding.AwayFromZero));
    private void Aktiv() { if (Stand.Bankrott) throw new InvalidOperationException("Dein Handelshaus ist bankrott. Lade einen Spielstand oder beginne neu."); }
    private Schiff Schiff(string id) => Stand.Schiffe.SingleOrDefault(x => x.Id == id) ?? throw new InvalidOperationException("Unbekanntes Schiff.");
    private Schiff HafenSchiff(string id)
    {
        var s = Schiff(id);
        if (s.Status != "luebeck" || s.Auftrag != null) throw new InvalidOperationException("Das Schiff ist noch auf See.");
        return s;
    }
    private (bool ok, string msg) Aktion(Func<string> action)
    {
        if (Stand.Bankrott) return (false, "Dein Handelshaus ist bankrott.");
        if (PruefeSofortBankrott()) return (false, BankrottMeldung);
        try
        {
            string meldung = action();
            // Erst den vollständigen Geschäftsvorgang bewerten, einschließlich neu gekaufter Anlagen.
            if (PruefeSofortBankrott()) meldung += " " + BankrottMeldung;
            return (true, meldung);
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException or OverflowException)
        { return (false, ex.Message); }
    }
    private void Buchen(long betrag, string kategorie, string text)
    {
        var neu = checked(Stand.Spieler.Geld + betrag);
        Stand.Spieler.Geld = neu;
        Stand.Buchungen.Add(new() { Betrag = betrag, Kategorie = kategorie, Text = text });
    }

    public bool ManufakturVerfuegbar(string ziel) => Daten.Staedte.TryGetValue(ziel, out var stadt) && stadt.Manufaktur != null && Stufe(ziel) >= 3;
    public string Handelsware(string ziel, bool manufaktur = false)
    {
        if (!Daten.Staedte.TryGetValue(ziel, out var stadt) || stadt.Heimatmarkt)
            throw new InvalidOperationException("Bitte einen Auslandshafen wählen.");
        if (manufaktur && !ManufakturVerfuegbar(ziel))
            throw new InvalidOperationException($"{stadt.Manufaktur?.Name ?? "Manufaktur"} benötigt Kontor Stufe 3 in {stadt.Name}.");
        return manufaktur ? stadt.Manufaktur!.Ware : stadt.Tauschware!;
    }
    public string KontorVorteil(string stadt)
    {
        if (stadt == "luebeck") return $"{Kapazitaet(stadt):N0} Lager/Ware; Verwalter ab Stufe 2/3";
        var m = Daten.Staedte[stadt].Manufaktur!;
        return $"{Daten.Ausbau.HafenRabatt[Math.Max(1, Stufe(stadt))-1]:P0} weniger Fahrtkosten; " +
            (ManufakturVerfuegbar(stadt) ? $"{m.Name}: {NameWare(m.Ware)} verfügbar" : $"{m.Name} ab Stufe 3: {NameWare(m.Ware)}");
    }
    public FahrtAngebot FahrtVorschau(FahrtWunsch w)
    {
        Aktiv();
        var s = HafenSchiff(w.SchiffId);
        if (!Daten.Staedte.TryGetValue(w.Ziel, out var ziel) || ziel.Heimatmarkt)
            throw new InvalidOperationException("Bitte einen Auslandshafen wählen.");
        if (!Stand.Spieler.Kontore.Contains(w.Ziel)) throw new InvalidOperationException("Errichte zuerst ein Kontor im Zielhafen.");
        if (w.SalzMenge < 1 || w.SalzMenge > s.LadungMax) throw new InvalidOperationException($"Ladung: 1 bis {s.LadungMax} Salz.");
        long salz = (long)w.SalzMenge * Daten.Konstanten.SalzKaufpreis;
        long fahrt = Runden(ziel.Fahrtkosten * Typ(s.Typ).Fahrtfaktor * (1 - Daten.Ausbau.HafenRabatt[Stufe(w.Ziel) - 1]));
        string ware = Handelsware(w.Ziel, w.Manufaktur);
        int ausbeute = w.Manufaktur ? ziel.Manufaktur!.AusbeutePro100Salz : ziel.AusbeutePro100Salz;
        int menge = (int)Math.Min(s.LadungMax, Runden(ausbeute * w.SalzMenge * Saisonfaktor(w.Ziel, w.Manufaktur) / 100m));
        if (menge < 1) throw new InvalidOperationException("Für diese Saison ist die Salzmenge zu klein.");
        var wetter = Wetter(w.Ziel);
        return new(w, salz, fahrt, menge, ware, VerkaufVorschau(ware, menge).Erloes, wetter.Risiko, wetter.Sturmanteil);
    }

    public List<FahrtAngebot> FahrtenVorschau(IEnumerable<FahrtWunsch> wuensche)
    {
        var w = wuensche.ToList();
        if (w.Count == 0 || w.Select(x => x.SchiffId).Distinct().Count() != w.Count)
            throw new InvalidOperationException("Mindestens ein Schiff wählen; jedes Schiff nur einmal.");
        return w.Select(FahrtVorschau).ToList();
    }
    public (bool ok, string msg) SchiffAussenden(string id, string ziel, int salz, bool manufaktur = false) => SchiffeAussenden([new(id, ziel, salz, manufaktur)]);
    public (bool ok, string msg) SchiffeAussenden(IEnumerable<FahrtWunsch> wuensche) => Aktion(() =>
    {
        var angebote = FahrtenVorschau(wuensche);
        var kosten = angebote.Sum(x => x.Kosten);
        Buchen(-kosten, "Fahrt", $"{angebote.Count} Schiff(e): Salz und Fahrtkosten");
        foreach (var a in angebote)
        {
            var s = Schiff(a.Wunsch.SchiffId);
            s.Auftrag = new() { Ziel = a.Wunsch.Ziel, SalzMenge = a.Wunsch.SalzMenge, Ware = a.Ware, Warenmenge = a.Warenmenge, Risiko = a.Risiko, Sturmanteil = a.Sturmanteil };
            s.Ladung = new() { ["salz"] = a.Wunsch.SalzMenge };
            s.Status = "reise";
        }
        return $"{angebote.Count} Schiff(e) gehen auf Fahrt. Salz und Fahrt bezahlt: {kosten:N0} Mark.";
    });

    public int Preis(string ware, int? saettigung = null) => FirmenBewertung.Preis(Stand, Daten, ware, saettigung);
    public VerkaufAngebot VerkaufVorschau(string ware, int menge)
    {
        if (menge < 0) throw new InvalidOperationException("Negative Verkaufsmenge.");
        int s = Stand.Saettigung.GetValueOrDefault(ware);
        int bisBoden = Math.Min(menge, Daten.Ausbau.SaettigungMax - s);
        long erloes = 0;
        for (int i = 0; i < bisBoden; i++) erloes += Preis(ware, s + i);
        erloes += (long)(menge - bisBoden) * Preis(ware, Daten.Ausbau.SaettigungMax);
        return new(ware, menge, erloes);
    }
    public List<VerkaufAngebot> VerkaeufeVorschau(IReadOnlyDictionary<string, int> mengen)
    {
        Aktiv();
        if (mengen.Count == 0) throw new InvalidOperationException("Keine Waren ausgewählt.");
        return mengen.Select(x =>
        {
            if (x.Value < 1 || x.Value > Stand.KontorBestand["luebeck"].GetValueOrDefault(x.Key))
                throw new InvalidOperationException("Verkaufsmenge übersteigt den Bestand oder ist null.");
            return VerkaufVorschau(x.Key, x.Value);
        }).ToList();
    }
    public (bool ok, string msg) WareVerkaufen(string ware, int menge) => WarenVerkaufen(new Dictionary<string, int> { [ware] = menge });
    public (bool ok, string msg) WarenVerkaufen(IReadOnlyDictionary<string, int> mengen) => Aktion(() =>
    {
        var angebote = VerkaeufeVorschau(mengen);
        long erloes = angebote.Sum(x => x.Erloes);
        Buchen(erloes, "Warenverkauf", string.Join(", ", angebote.Select(x => $"{x.Menge} {NameWare(x.Ware)}")));
        foreach (var a in angebote)
        {
            LagerEntnehmen("luebeck", a.Ware, a.Menge);
            Stand.Saettigung[a.Ware] = (int)Math.Min(Daten.Ausbau.SaettigungMax, (long)Stand.Saettigung.GetValueOrDefault(a.Ware) + a.Menge);
        }
        return $"Die Ware ist verhandelt: {erloes:N0} Mark Erlös für deine Kasse.";
    });

    public long KontorAusbauKosten(string stadt)
    {
        int stufe = Stufe(stadt);
        if (stufe < 1 || stufe >= 3) throw new InvalidOperationException("Kontor nicht vorhanden oder bereits vollständig ausgebaut.");
        return stadt == "luebeck" ? Daten.Ausbau.HeimatKosten[stufe] : Runden(Daten.Staedte[stadt].KontorBaukosten * Daten.Ausbau.AuslandKosten[stufe]);
    }
    public long KontorRestwert(string stadt) => FirmenBewertung.KontorRestwert(Stand, Daten, stadt);
    public (bool ok, string msg) KontorBauen(string ziel) => Aktion(() =>
    {
        if (!Daten.Staedte.TryGetValue(ziel, out var stadt) || Stufe(ziel) != 0 || stadt.Heimatmarkt)
            throw new InvalidOperationException("Hier kann kein neues Kontor gebaut werden.");
        Buchen(-stadt.KontorBaukosten, "Investition", "Kontor " + stadt.Name);
        Stand.Spieler.Kontore.Add(ziel);
        Stand.KontorStufen[ziel] = 1;
        Stand.KontorBestand[ziel] = new();
        return "Dein Kontor in " + stadt.Name + " öffnet seine Türen.";
    });
    public (bool ok, string msg) KontorAusbauen(string ziel) => Aktion(() =>
    {
        long kosten = KontorAusbauKosten(ziel);
        Buchen(-kosten, "Investition", "Ausbau " + NameStadt(ziel));
        Stand.KontorStufen[ziel]++;
        return $"{NameStadt(ziel)}: Dein Kontor ist gewachsen – Stufe {Stufe(ziel)}. " + KontorVorteil(ziel);
    });
    public (bool ok, string msg) KontorVerkaufen(string ziel) => Aktion(() =>
    {
        if (ziel == "luebeck" || Stufe(ziel) == 0) throw new InvalidOperationException("Dieses Kontor kann nicht verkauft werden.");
        if (Stand.Schiffe.Any(x => x.Auftrag?.Ziel == ziel)) throw new InvalidOperationException("Es laufen noch Fahrten zu diesem Kontor.");
        if (Stand.KontorBestand[ziel].Values.Any(x => x > 0)) throw new InvalidOperationException("Das Kontor enthält noch Waren.");
        Buchen(KontorRestwert(ziel), "Anlagenverkauf", "Kontor " + NameStadt(ziel));
        Stand.Spieler.Kontore.Remove(ziel);
        Stand.KontorStufen.Remove(ziel);
        Stand.KontorBestand.Remove(ziel);
        Stand.Lagerposten.RemoveAll(x => x.Stadt == ziel);
        foreach (var a in Stand.Dauerauftraege.Where(x => x.Ziel == ziel)) a.Aktiv = false;
        return "Das Kontor hat einen neuen Herrn; zugehörige Daueraufträge ruhen.";
    });
    public bool SchiffFreigeschaltet(string typ) => Stufe() >= Typ(typ).Stufe;
    public (bool ok, string msg) SchiffKaufen(string typ = "handel") => Aktion(() =>
    {
        var t = Daten.Ausbau.Schiffe.SingleOrDefault(x => x.Id == typ) ?? throw new InvalidOperationException("Unbekannter Schiffstyp.");
        if (!SchiffFreigeschaltet(typ)) throw new InvalidOperationException($"Stammkontor Stufe {t.Stufe} erforderlich.");
        int nummer = 1;
        while (Stand.Schiffe.Any(x => x.Id == "s" + nummer)) nummer++;
        Buchen(-t.Kaufpreis, "Investition", t.Name);
        Stand.Schiffe.Add(new() { Id = "s" + nummer, Typ = typ, LadungMax = t.Ladung });
        return t.Name + " erworben – deine Flotte wächst.";
    });
    public long SchiffRestwert(string id) => FirmenBewertung.SchiffRestwert(Stand, Daten, id);
    public (bool ok, string msg) SchiffVerkaufen(string id) => Aktion(() =>
    {
        var s = HafenSchiff(id);
        Buchen(SchiffRestwert(id), "Anlagenverkauf", "Schiff " + id + " einschließlich Geschützen");
        Stand.Schiffe.Remove(s);
        Stand.Dauerauftraege.RemoveAll(x => x.SchiffId == id);
        return "Schiff und Ausrüstung sind verhandelt. Der Erlös liegt in deiner Kasse.";
    });
    public (bool ok, string msg) SchiffAusruesten(string id) => Aktion(() =>
    {
        var s = HafenSchiff(id);
        if (s.Geschuetze >= Daten.Ausruestung.MaxStufe) throw new InvalidOperationException("Maximale Geschützstufe erreicht.");
        Buchen(-Daten.Ausruestung.KostenProStufe, "Investition", "Geschütze " + id);
        s.Geschuetze++;
        return "Neue Geschütze stehen an Deck. Geschützstufe erhöht.";
    });
    public (bool ok, string msg) GeschuetzVerkaufen(string id) => Aktion(() =>
    {
        var s = HafenSchiff(id);
        if (s.Geschuetze < 1) throw new InvalidOperationException("Keine Geschütze vorhanden.");
        Buchen(Daten.Ausruestung.KostenProStufe / 2, "Anlagenverkauf", "Geschütze " + id);
        s.Geschuetze--;
        return "Eine Geschützstufe verkauft.";
    });

    public PersonalDaten PersonalInfo(bool flotte) => flotte ? Daten.Ausbau.Flotte : Daten.Ausbau.Kontor;
    public bool PersonalAngestellt(bool flotte) => flotte ? Stand.Flottenverwalter : Stand.Kontorverwalter;
    public bool PersonalFreigeschaltet(bool flotte) => Stufe() >= PersonalInfo(flotte).Stufe;
    public (bool ok, string msg) PersonalAnstellen(bool flotte) => Aktion(() =>
    {
        var p = PersonalInfo(flotte);
        if (PersonalAngestellt(flotte)) throw new InvalidOperationException("Bereits angestellt.");
        if (!PersonalFreigeschaltet(flotte)) throw new InvalidOperationException($"Stammkontor Stufe {p.Stufe} erforderlich.");
        Buchen(-p.Anstellung, "Personal", "Anstellung " + p.Name);
        if (flotte) Stand.Flottenverwalter = true; else Stand.Kontorverwalter = true;
        return p.Name + " steht in deinen Diensten. Der erste Lohn wird zum Monatsabschluss fällig.";
    });
    public (bool ok, string msg) PersonalEntlassen(bool flotte) => Aktion(() =>
    {
        if (flotte) Stand.Flottenverwalter = false; else Stand.Kontorverwalter = false;
        return "Der Verwalter ist aus deinen Diensten entlassen. Deine Vorgaben bleiben erhalten.";
    });
    public (bool ok, string msg) ReserveSetzen(long reserve) => Aktion(() =>
    {
        if (reserve < 0 || reserve > 1000000000000L) throw new InvalidOperationException("Reserve muss zwischen 0 und 1.000.000.000.000 Mark liegen.");
        Stand.Geldreserve = reserve;
        return "Die Rücklage für deine Fahrten ist festgelegt.";
    });
    public (bool ok, string msg) DauerauftragSetzen(string id, string ziel, int salz, bool aktiv, bool manufaktur = false) => Aktion(() =>
    {
        var s = Schiff(id);
        if (!Daten.Staedte.TryGetValue(ziel, out var stadt) || stadt.Heimatmarkt ||
            salz < 1 || salz > s.LadungMax || (aktiv && Stufe(ziel) == 0))
            throw new InvalidOperationException("Zielkontor oder Salzmenge ungültig.");
        if (manufaktur) Handelsware(ziel, true);
        var index = Stand.Dauerauftraege.FindIndex(x => x.SchiffId == id);
        var a = new Dauerauftrag { SchiffId = id, Ziel = ziel, SalzMenge = salz, Aktiv = aktiv, Manufaktur = manufaktur };
        if (index < 0) Stand.Dauerauftraege.Add(a); else Stand.Dauerauftraege[index] = a;
        return "Dauerauftrag im Kontorbuch vermerkt. Nur ein bezahlter Flottenverwalter führt ihn aus.";
    });
    public (bool ok, string msg) DauerauftragVerschieben(string id, int richtung) => Aktion(() =>
    {
        int i = Stand.Dauerauftraege.FindIndex(x => x.SchiffId == id), j = i + Math.Sign(richtung);
        if (i < 0 || j < 0 || j >= Stand.Dauerauftraege.Count) throw new InvalidOperationException("Keine weitere Position.");
        (Stand.Dauerauftraege[i], Stand.Dauerauftraege[j]) = (Stand.Dauerauftraege[j], Stand.Dauerauftraege[i]);
        return "Die Reihenfolge deiner Fahrten ist neu festgelegt.";
    });
    public (bool ok, string msg) VerkaufsregelSetzen(string ware, int preis, int rest, bool aktiv) => Aktion(() =>
    {
        if (!Daten.Waren.ContainsKey(ware) || preis < 0 || rest < 0) throw new InvalidOperationException("Ungültige Verkaufsregel.");
        Stand.Verkaufsregeln[ware] = new() { Mindestpreis = preis, Restbestand = rest, Aktiv = aktiv };
        return "Verkaufsregel im Kontorbuch vermerkt. Nur ein bezahlter Kontorverwalter führt sie aus.";
    });

    /// <summary>Sichert zuerst; der Abschluss erfolgt auf einer Kopie und wird nur vollständig übernommen.</summary>
    public List<string> RundeBeenden()
    {
        Aktiv();
        var kopie = JsonSerializer.Deserialize<Spielstand>(JsonSerializer.Serialize(Stand, JsonOpt), JsonOpt)!;
        var naechste = new GameEngine(Daten, kopie, _testRandom, _autosave);
        _autosave(Stand);
        var meldungen = naechste.Abschliessen();
        Stand = naechste.Stand;
        return meldungen;
    }
    private List<string> Abschliessen()
    {
        var log = new List<string>();
        int monat = Stand.Runde;
        bool flotte = GehaltZahlen(true, log), kontor = GehaltZahlen(false, log);
        if (kontor)
            foreach (var (ware, regel) in Stand.Verkaufsregeln.OrderBy(x => x.Key, StringComparer.Ordinal))
            {
                if (!regel.Aktiv) continue;
                int verfuegbar = Math.Max(0, Stand.KontorBestand["luebeck"].GetValueOrDefault(ware) - regel.Restbestand);
                int menge = 0, s = Stand.Saettigung.GetValueOrDefault(ware);
                while (menge < verfuegbar && s + menge < Daten.Ausbau.SaettigungMax && Preis(ware, s + menge) >= regel.Mindestpreis) menge++;
                if (menge < verfuegbar && s + menge >= Daten.Ausbau.SaettigungMax && Preis(ware, Daten.Ausbau.SaettigungMax) >= regel.Mindestpreis) menge = verfuegbar;
                log.Add(menge > 0 ? $"Kontorverwalter: {NameWare(ware)} – {WareVerkaufen(ware, menge).msg}"
                    : $"Kontorverwalter: {NameWare(ware)} pausiert (Mindestpreis/Restbestand)." );
            }
        if (flotte)
            foreach (var a in Stand.Dauerauftraege.Where(x => x.Aktiv))
            {
                if (Schiff(a.SchiffId).Status != "luebeck") { log.Add($"Dauerauftrag {a.SchiffId}: bereits auf See, kein zweiter Auftrag."); continue; }
                try
                {
                    var p = FahrtVorschau(new(a.SchiffId, a.Ziel, a.SalzMenge, a.Manufaktur));
                    if (Stand.Spieler.Geld < Stand.Geldreserve || p.Kosten > Stand.Spieler.Geld - Stand.Geldreserve)
                    { log.Add($"Dauerauftrag {a.SchiffId} pausiert: Geldreserve {Stand.Geldreserve:N0} Mark."); continue; }
                    log.Add($"Flottenverwalter {a.SchiffId}: " + SchiffAussenden(a.SchiffId, a.Ziel, a.SalzMenge, a.Manufaktur).msg);
                }
                catch (InvalidOperationException ex) { log.Add($"Dauerauftrag {a.SchiffId} pausiert: {ex.Message}"); }
            }
        LagerVerderben(log);
        foreach (var (stadt, lager) in Stand.KontorBestand)
            foreach (var ware in lager.Keys.ToArray())
                if (lager[ware] > Kapazitaet(stadt))
                {
                    log.Add($"{NameStadt(stadt)}: {lager[ware] - Kapazitaet(stadt)} {NameWare(ware)} über Lagerkapazität verfallen.");
                    LagerEntnehmen(stadt, ware, lager[ware] - Kapazitaet(stadt));
                }
        Stand.Spieler.RundenImMinus = Stand.Spieler.Geld < 0 ? Stand.Spieler.RundenImMinus + 1 : 0;
        if (Stand.Spieler.RundenImMinus > 0)
            log.Add($"Minus-Monat {Stand.Spieler.RundenImMinus} von {Daten.Konstanten.MinusToleranz + 1}.");
        Stand.Bankrott = PruefeSofortBankrott() || Stand.Bankrott || Stand.Spieler.RundenImMinus > Daten.Konstanten.MinusToleranz;
        if (Stand.Bankrott) log.Add(BankrottMeldung + " Keine neue Runde begonnen.");
        else
        {
            Stand.Runde++;
            foreach (var ware in Daten.Waren.Keys) Stand.Saettigung[ware] = Math.Max(0, Stand.Saettigung.GetValueOrDefault(ware) - Daten.Ausbau.Erholung);
            foreach (var s in Stand.Schiffe.Where(x => x.Status == "reise")) Rueckkehr(s, log);
            if (PruefeSofortBankrott()) log.Add(BankrottMeldung);
        }
        string rang = RangFuer(Vermoegen());
        if (rang != Stand.Spieler.Rang && !Stand.Bankrott) log.Add("Dein Ansehen in der Hanse: " + RangName(rang));
        Stand.Spieler.Rang = rang;
        Stand.Berichte.Add(new() { Monat = monat, Endgeld = Stand.Spieler.Geld, Buchungen = Stand.Buchungen, Meldungen = log.ToList() });
        Stand.Buchungen = new();
        if (Stand.Berichte.Count > 120) Stand.Berichte.RemoveAt(0);
        return log;
    }
    private bool GehaltZahlen(bool flotte, List<string> log)
    {
        if (!PersonalAngestellt(flotte)) return false;
        var p = PersonalInfo(flotte);
        if (Stand.Spieler.Geld < p.Gehalt) { log.Add(p.Name + " pausiert: Die Kasse reicht nicht für den Lohn. Es entstehen keine Lohnschulden."); return false; }
        Buchen(-p.Gehalt, "Gehalt", p.Name);
        log.Add($"{p.Name}: {p.Gehalt} Mark Lohn ausgezahlt; der Dienst beginnt.");
        return true;
    }
    private double Zufall()
    {
        if (_testRandom != null) return _testRandom();
        // xorshift32: vollständiger Zustand ist Teil des Spielstands.
        uint x = Stand.Zufallszustand;
        x ^= x << 13; x ^= x >> 17; x ^= x << 5;
        Stand.Zufallszustand = x;
        return x / 4294967296.0;
    }
    private void Rueckkehr(Schiff schiff, List<string> log)
    {
        var a = schiff.Auftrag!;
        var stadt = Daten.Staedte[a.Ziel];
        string ware = a.Ware;
        int menge = a.Warenmenge;
        if (Zufall() < a.Risiko)
        {
            int verlust = 0;
            if (Zufall() < a.Sturmanteil)
            {
                verlust = (int)Runden(menge * (decimal)Daten.Konstanten.Ereignis.VerlustSturm * Typ(schiff.Typ).Sturmfaktor);
                log.Add($"{schiff.Id}: Sturm auf See! {verlust} {NameWare(ware)} gehen über Bord.");
            }
            else if (Zufall() >= Math.Min(1, schiff.Geschuetze * Daten.Ausruestung.PiratenReduktionProStufe))
            {
                verlust = (int)Runden(menge * (decimal)Daten.Konstanten.Ereignis.VerlustPiraten);
                log.Add($"{schiff.Id}: Seeräuber entern das Schiff und rauben {verlust} {NameWare(ware)}.");
            }
            else log.Add($"{schiff.Id}: Die Geschütze schlagen die Seeräuber in die Flucht. Die Ladung bleibt sicher.");
            menge = Math.Max(0, menge - verlust);
        }
        Einlagern("luebeck", ware, menge);
        log.Add($"{schiff.Id} kehrt aus {stadt.Name} heim: {menge} {NameWare(ware)} liegen im Lager, bereit zum Verkauf.");
        schiff.Auftrag = null; schiff.Status = "luebeck"; schiff.Ladung.Clear();
    }
    public long Warenwert() => FirmenBewertung.Warenwert(Stand, Daten);
    public long Besitzwert() => FirmenBewertung.Besitzwert(Stand, Daten);
    public long Vermoegen() => Stand.Spieler.Geld + Besitzwert();
    public string BankrottMeldung => FirmenBewertung.SofortPleite(Stand, Daten)
        ? $"BANKROTT: Schulden ({-Stand.Spieler.Geld:N0} Mark) erreichen oder übersteigen den Besitzwert ({Besitzwert():N0} Mark)."
        : Stand.Spieler.RundenImMinus > Daten.Konstanten.MinusToleranz
            ? $"BANKROTT: {Daten.Konstanten.MinusToleranz + 1} Monate in Folge im Minus."
            : "BANKROTT: Dieses Handelshaus hat seine Geschäfte bereits eingestellt.";

    private bool PruefeSofortBankrott()
    {
        bool pleite = FirmenBewertung.SofortPleite(Stand, Daten);
        if (pleite) Stand.Bankrott = true;
        return pleite;
    }
    public string RangFuer(long wert) => wert switch
    {
        >= 1000000 => "buergermeister", >= 500000 => "ratsherr", >= 200000 => "patrizier",
        >= 75000 => "fernhaendler", >= 20000 => "kaufmann", _ => "kraemer"
    };
    public static string RangName(string id) => id switch
    {
        "buergermeister" => "Bürgermeister", "ratsherr" => "Ratsherr", "patrizier" => "Patrizier",
        "fernhaendler" => "Fernhändler", "kaufmann" => "Kaufmann", _ => "Krämer"
    };

    public void Speichern(string pfad) { PruefeStand(Stand, Daten); PruefeSofortBankrott(); SchreibeAtomar(pfad, Stand); }
    public void Laden(string pfad) { var s = StandLaden(pfad, Daten); Stand = s; }
    private static void SchreibeAtomar(string pfad, Spielstand stand)
    {
        string ziel = Path.GetFullPath(pfad), temp = ziel + "." + Guid.NewGuid().ToString("N") + ".tmp";
        Directory.CreateDirectory(Path.GetDirectoryName(ziel)!);
        try
        {
            File.WriteAllText(temp, JsonSerializer.Serialize(stand, JsonOpt));
            if (File.Exists(ziel)) File.Replace(temp, ziel, ziel + ".bak");
            else File.Move(temp, ziel);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }
    public static Spielstand StandLaden(string pfad, Stammdaten? daten = null)
    {
        daten ??= Stammdaten.Laden(Stammdaten.FindeDatenVerzeichnis());
        return AusJson(File.ReadAllText(pfad), daten);
    }
    public static Spielstand AusJson(string json, Stammdaten daten)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object) throw new InvalidDataException("Spielstand muss ein JSON-Objekt sein.");
            bool hatVersion = doc.RootElement.EnumerateObject().Any(x => x.Name.Equals("Version", StringComparison.OrdinalIgnoreCase));
            bool snake = doc.RootElement.TryGetProperty("kontor_bestand", out _);
            var opt = snake ? new JsonSerializerOptions(JsonOpt) { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower } : JsonOpt;
            var s = JsonSerializer.Deserialize<Spielstand>(json, opt) ?? throw new InvalidDataException("Leerer Spielstand.");
            if (!hatVersion) s.Version = 1;
            if (s.Version == 1)
            {
                if (s.Spieler?.Kontore == null || s.Schiffe == null || s.KontorBestand == null) throw new InvalidDataException("Unvollständiger alter Spielstand.");
                s.Version = 2; s.Zufallszustand = 2463534242;
                s.KontorStufen = s.Spieler.Kontore.Distinct().ToDictionary(x => x, _ => 1);
                s.Saettigung = daten.Waren.Keys.ToDictionary(x => x, _ => 0);
                s.Flottenverwalter = s.Kontorverwalter = false;
                s.Dauerauftraege = new(); s.Verkaufsregeln = new(); s.Buchungen = new(); s.Berichte = new(); s.Geldreserve = daten.Ausbau.Geldreserve;
                foreach (var schiff in s.Schiffe) { if (schiff != null) schiff.Typ = "handel"; }
                foreach (var city in s.KontorBestand.Keys.Where(x => !s.Spieler.Kontore.Contains(x)).ToArray())
                {
                    if (s.KontorBestand[city]?.Values.Any(x => x != 0) != false) throw new InvalidDataException("Verwaistes Kontor enthält Waren.");
                    s.KontorBestand.Remove(city);
                }
                foreach (var city in s.Spieler.Kontore) s.KontorBestand.TryAdd(city, new());
            }
            if (s.Version == 2)
            {
                if (s.Schiffe == null || s.Dauerauftraege == null) throw new InvalidDataException("Unvollständiger Spielstand.");
                foreach (var schiff in s.Schiffe)
                    if (schiff?.Auftrag is { } a)
                    {
                        if (!daten.Staedte.TryGetValue(a.Ziel, out var stadt) || stadt.Heimatmarkt || a.SalzMenge < 1 || a.SalzMenge > schiff.LadungMax)
                            throw new InvalidDataException("Ungültiger alter Reiseauftrag.");
                        // Vor Manufakturen lieferten Hamburg Bier und Bergen Stockfisch.
                        a.Ware = a.Ziel switch { "hamburg" => "bier", "bergen" => "fisch", _ => stadt.Tauschware! };
                        a.Warenmenge = checked((int)Runden(stadt.AusbeutePro100Salz * (decimal)a.SalzMenge / 100m));
                    }
                foreach (var a in s.Dauerauftraege) { if (a != null) a.Manufaktur = false; }
                s.Version = 3;
            }
            if (s.Version == 3)
            {
                if (s.Schiffe == null) throw new InvalidDataException("Unvollständiger Spielstand.");
                s.Startjahr = daten.Kalender.Startjahr; s.Startmonat = daten.Kalender.Startmonat;
                foreach (var schiff in s.Schiffe)
                    if (schiff?.Auftrag is { } a)
                    {
                        if (!daten.Staedte.TryGetValue(a.Ziel, out var stadt)) throw new InvalidDataException("Ungültiger alter Reiseauftrag.");
                        a.Risiko = stadt.Ereignisrisiko;
                        a.Sturmanteil = daten.Konstanten.Ereignis.AnteilSturm;
                    }
                s.Version = 4;
            }
            if (s.Version == 4)
            {
                InitialisiereLagerposten(s, daten);
                s.Version = 5;
            }
            PruefeStand(s, daten);
            s.Bankrott |= FirmenBewertung.SofortPleite(s, daten);
            return s;
        }
        catch (JsonException ex) { throw new InvalidDataException("Spielstand ist kein gültiges Hanse-JSON: " + ex.Message, ex); }
    }
    public static void PruefeStand(Spielstand s, Stammdaten d)
    {
        static void Muss([System.Diagnostics.CodeAnalysis.DoesNotReturnIf(false)] bool b, string text) { if (!b) throw new InvalidDataException("Ungültiger Spielstand: " + text); }
        Muss(s != null, "leer");
        Muss(s!.Version == 5, "unbekannte Version");
        Muss(s.Startjahr >= 1 && s.Startjahr <= 9999 && s.Startmonat >= 1 && s.Startmonat <= 12, "Kalenderbeginn");
        Muss(s.Runde >= 1 && s.Runde < int.MaxValue && s.Zufallszustand != 0 && s.Geldreserve >= 0 && s.Geldreserve <= 1000000000000L, "Monat, Zufall oder Reserve");
        Muss(s.Spieler != null && s.Schiffe != null && s.KontorStufen != null && s.KontorBestand != null && s.Saettigung != null &&
            s.Dauerauftraege != null && s.Verkaufsregeln != null && s.Buchungen != null && s.Berichte != null, "fehlende Zustandsbereiche");
        var p = s.Spieler!;
        Muss(p.Kontore != null && p.Kontore.Contains("luebeck") && p.Kontore.Distinct().Count() == p.Kontore.Count &&
            p.RundenImMinus >= 0 && p.Geld >= -1000000000000L && p.Geld <= 1000000000000L, "Spieler");

        Muss(p.Rang is "kraemer" or "kaufmann" or "fernhaendler" or "patrizier" or "ratsherr" or "buergermeister", "Rang");
        Muss(s.KontorStufen!.Count == p.Kontore!.Count && s.KontorBestand!.Count == p.Kontore.Count, "Kontorzuordnung");
        foreach (var city in p.Kontore)
        {
            Muss(d.Staedte.ContainsKey(city) && s.KontorStufen.TryGetValue(city, out int stufe) && stufe >= 1 && stufe <= 3, "Kontorstufe");
            Muss(s.KontorBestand!.TryGetValue(city, out var lager) && lager != null, "Lager fehlt");
            foreach (var (ware, menge) in s.KontorBestand[city]) Muss(d.Waren.ContainsKey(ware) && menge >= 0, "Lagerware");
        }
        PruefeLagerposten(s, d);
        Muss(!s.Flottenverwalter || s.KontorStufen["luebeck"] >= d.Ausbau.Flotte.Stufe, "Flottenverwalter nicht freigeschaltet");
        Muss(!s.Kontorverwalter || s.KontorStufen["luebeck"] >= d.Ausbau.Kontor.Stufe, "Kontorverwalter nicht freigeschaltet");
        Muss(s.Schiffe!.All(x => x != null && !string.IsNullOrWhiteSpace(x.Id)) && s.Schiffe.Select(x => x.Id).Distinct().Count() == s.Schiffe.Count, "Schiffskennungen");
        foreach (var schiff in s.Schiffe)
        {
            Muss(d.Ausbau.Schiffe.Any(x => x.Id == schiff.Typ) && schiff.LadungMax >= 1 && schiff.LadungMax <= 1000000 &&
                schiff.Geschuetze >= 0 && schiff.Geschuetze <= d.Ausruestung.MaxStufe && schiff.Ladung != null, "Schiffsdaten");
            Muss((schiff.Status == "reise" && schiff.Auftrag != null) || (schiff.Status == "luebeck" && schiff.Auftrag == null), "Schiffsstatus");
            Muss(schiff.Ladung!.Values.Sum(x => (long)x) <= schiff.LadungMax, "Gesamtladung");
            foreach (var (ware, menge) in schiff.Ladung!) Muss((ware == "salz" || d.Waren.ContainsKey(ware)) && menge >= 0 && menge <= schiff.LadungMax, "Schiffsladung");
            if (schiff.Auftrag is { } a)
                Muss(d.Staedte.TryGetValue(a.Ziel, out var ziel) && !ziel.Heimatmarkt && p.Kontore.Contains(a.Ziel) && a.SalzMenge > 0 && a.SalzMenge <= schiff.LadungMax &&
                    (a.Ware == ziel.Tauschware || a.Ware == ziel.Manufaktur?.Ware) &&
                    a.Warenmenge > 0 && a.Warenmenge <= schiff.LadungMax &&
                    double.IsFinite(a.Risiko) && a.Risiko >= 0 && a.Risiko <= 1 &&
                    double.IsFinite(a.Sturmanteil) && a.Sturmanteil >= 0 && a.Sturmanteil <= 1, "Reiseziel oder Ladung");
        }
        foreach (var (ware, wert) in s.Saettigung!) Muss(d.Waren.ContainsKey(ware) && wert >= 0 && wert <= d.Ausbau.SaettigungMax, "Marktsättigung");
        Muss(s.Dauerauftraege!.All(x => x != null) && s.Dauerauftraege.Select(x => x.SchiffId).Distinct().Count() == s.Dauerauftraege.Count, "Daueraufträge doppelt/leer");
        foreach (var a in s.Dauerauftraege)
            Muss(s.Schiffe.Any(x => x.Id == a.SchiffId && a.SalzMenge > 0 && a.SalzMenge <= x.LadungMax) &&
                d.Staedte.TryGetValue(a.Ziel, out var ziel) && !ziel.Heimatmarkt && (!a.Aktiv || (p.Kontore.Contains(a.Ziel) && (!a.Manufaktur || s.KontorStufen[a.Ziel] >= 3))), "Dauerauftrag");
        foreach (var (ware, r) in s.Verkaufsregeln!) Muss(d.Waren.ContainsKey(ware) && r != null && r.Mindestpreis >= 0 && r.Restbestand >= 0, "Verkaufsregel");
        void BuchungenPruefen(List<Geldbewegung> buchungen) { Muss(buchungen != null && buchungen.All(x => x != null && x.Text != null && x.Kategorie != null && x.Betrag >= -1000000000000L && x.Betrag <= 1000000000000L), "Buchungen"); }
        BuchungenPruefen(s.Buchungen!);
        // Alte Spielstände dürfen die neue Grenze bereits überschreiten und werden beim Laden beendet.
        bool minusMonate = p.RundenImMinus > d.Konstanten.MinusToleranz;
        Muss(!minusMonate || s.Bankrott, "Bankrottstatus");
        // Eine beendete Firma bleibt beendet, auch wenn neue Balancingpreise ihren Besitzwert erhöhen.
        foreach (var b in s.Berichte!)
        {
            Muss(b != null && b.Monat > 0 && b.Meldungen != null && b.Meldungen.All(x => x != null), "Monatsbericht");
            BuchungenPruefen(b!.Buchungen);
        }
    }
}




