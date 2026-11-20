using Hanse.Engine;
using System.Text.Json;

var daten = Stammdaten.Laden(Stammdaten.FindeDatenVerzeichnis());
var jsonOpt = new JsonSerializerOptions { IncludeFields = true, IgnoreReadOnlyProperties = true };
int pass = 0, fail = 0;
string temp = Path.Combine(Path.GetTempPath(), "Hanse-Tests-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(temp);
GameEngine Neu(Func<double>? rng = null) => GameEngine.NeuesSpiel(daten, rng ?? (() => 0.99), _ => { });
void Bestand(GameEngine e, string ware, int menge)
{
    e.Stand.KontorBestand["luebeck"][ware] = menge;
    e.Stand.Lagerposten.RemoveAll(x => x.Stadt == "luebeck" && x.Ware == ware);
    if (daten.Waren[ware].Verderblich && menge > 0)
        e.Stand.Lagerposten.Add(new() { Stadt = "luebeck", Ware = ware, Menge = menge, Eingang = e.Stand.Runde });
}
string Zustand(GameEngine e) => JsonSerializer.Serialize(e.Stand, jsonOpt);
void Muss(bool b, string text = "Bedingung nicht erfüllt") { if (!b) throw new Exception(text); }
void Ok((bool ok, string msg) result) => Muss(result.ok, result.msg);
void Fehler(Action action)
{
    bool fehler = false;
    try { action(); } catch (Exception) { fehler = true; }
    Muss(fehler, "Erwarteter Fehler blieb aus");
}
void Test(string name, Action action)
{
    try { action(); pass++; Console.WriteLine("PASS " + name); }
    catch (Exception ex) { fail++; Console.WriteLine("FAIL " + name + ": " + ex.Message); }
}
void Firma(GameEngine e)
{
    e.Stand.Spieler.Geld = 100000;
    Ok(e.KontorBauen("bergen")); Ok(e.KontorBauen("hamburg"));
    Ok(e.KontorAusbauen("luebeck")); Ok(e.KontorAusbauen("luebeck"));
}

Test("Startvorlage: 10000 Mark, drei Schiffe, Lübeck, keine Automatik", () =>
{
    var e = Neu();
    Muss(e.Stand.Spieler.Geld == 10000 && e.Stand.Schiffe.Count == 3 && e.Stufe() == 1);
    Muss(e.Stand.Spieler.Kontore.SequenceEqual(["luebeck"]) && !e.Stand.Flottenverwalter && !e.Stand.Kontorverwalter);
});
Test("Aussenden: Vorschau ohne Mutation, Salz/Fahrt genau einmal", () =>
{
    var e = Neu(); Ok(e.KontorBauen("bergen")); string vorher = Zustand(e);
    var p = e.FahrtVorschau(new("s1", "bergen", 100));
    Muss(Zustand(e) == vorher && p.SalzKosten == 1000 && p.FahrtKosten == 300 && p.Warenmenge == 85);
    Ok(e.SchiffAussenden("s1", "bergen", 100)); Muss(e.Stand.Spieler.Geld == 4200 && e.Stand.Schiffe[0].Ladung["salz"] == 100);
    vorher = Zustand(e); Muss(!e.SchiffAussenden("s1", "bergen", 100).ok && Zustand(e) == vorher);
});
Test("Ungültige und doppelte Sammelfahrten sind atomar", () =>
{
    var e = Neu(); Ok(e.KontorBauen("bergen")); string vorher = Zustand(e);
    Muss(!e.SchiffeAussenden([new("s1", "bergen", 100), new("s2", "riga", 100)]).ok && Zustand(e) == vorher);
    Muss(!e.SchiffeAussenden([new("s1", "bergen", 100), new("s1", "bergen", 100)]).ok && Zustand(e) == vorher);
    Ok(e.SchiffeAussenden([new("s1", "bergen", 100), new("s2", "bergen", 50)]));
    Muss(e.Stand.Spieler.Geld == 3400);
});
Test("Frische Rücklieferung über 1000 bleibt verkaufbar", () =>
{
    var e = Neu(); Ok(e.KontorBauen("bergen")); Bestand(e, "rohfisch", 950);
    Ok(e.SchiffAussenden("s1", "bergen", 100)); e.RundeBeenden();
    Muss(e.Stand.KontorBestand["luebeck"]["rohfisch"] == 1035);
    Ok(e.WareVerkaufen("rohfisch", 35)); Muss(e.Stand.KontorBestand["luebeck"]["rohfisch"] == 1000);
});
Test("Alte Überschüsse verfallen, Ausbau vergrößert Lager", () =>
{
    var e = Neu(); Bestand(e, "rohfisch", 1200); e.RundeBeenden();
    Muss(e.Stand.KontorBestand["luebeck"]["rohfisch"] == 1000);
    Ok(e.KontorAusbauen("luebeck")); Bestand(e, "rohfisch", 1600); e.RundeBeenden();
    Muss(e.Stand.KontorBestand["luebeck"]["rohfisch"] == 1500);
});
Test("Markt: exakte 85-Fisch-Vorschau, geteilte Verkäufe identisch", () =>
{
    var a = Neu(); var b = Neu();
    Bestand(a, "rohfisch", 850); Bestand(b, "rohfisch", 850);
    Muss(a.VerkaufVorschau("rohfisch", 85).Erloes == 2499);
    long p = a.VerkaufVorschau("rohfisch", 850).Erloes;
    Ok(a.WareVerkaufen("rohfisch", 850));
    foreach (int menge in new[] { 1, 49, 100, 500, 200 }) Ok(b.WareVerkaufen("rohfisch", menge));
    Muss(a.Stand.Spieler.Geld == b.Stand.Spieler.Geld && a.Stand.Spieler.Geld == 10000 + p);
    Muss(a.Stand.Saettigung["rohfisch"] == 600);
    a.RundeBeenden(); Muss(a.Stand.Saettigung["rohfisch"] == 450);
});
Test("Sammelverkauf prüft alle Mengen vor Buchung", () =>
{
    var e = Neu(); Bestand(e, "rohfisch", 10);
    string vorher = Zustand(e);
    Muss(!e.WarenVerkaufen(new Dictionary<string, int> { ["rohfisch"] = 10, ["tuch"] = 1 }).ok && Zustand(e) == vorher);
});
Test("Kontorfreischaltung stellt Personal nicht automatisch an", () =>
{
    var e = Neu(); Muss(!e.PersonalAnstellen(true).ok && !e.SchiffKaufen("fracht").ok);
    Ok(e.KontorAusbauen("luebeck")); Muss(!e.Stand.Flottenverwalter && e.PersonalFreigeschaltet(true) && !e.PersonalFreigeschaltet(false));
    Ok(e.PersonalAnstellen(true)); Muss(!e.PersonalAnstellen(true).ok);
});
Test("Ohne Personal bleiben konfigurierte Regeln wirkungslos", () =>
{
    var e = Neu(); Ok(e.KontorBauen("bergen")); Ok(e.DauerauftragSetzen("s1", "bergen", 100, true));
    Bestand(e, "rohfisch", 100); Ok(e.VerkaufsregelSetzen("rohfisch", 0, 0, true));
    long geld = e.Stand.Spieler.Geld; e.RundeBeenden();
    Muss(e.Stand.Spieler.Geld == geld && e.Stand.KontorBestand["luebeck"]["rohfisch"] == 100);
});
Test("Personal bezahlt, Dauerfahrt kehrt zurück und wiederholt sich", () =>
{
    var e = Neu(); Firma(e); Ok(e.PersonalAnstellen(true)); Ok(e.DauerauftragSetzen("s1", "bergen", 100, true));
    long geld = e.Stand.Spieler.Geld; e.RundeBeenden();
    Muss(e.Stand.Spieler.Geld == geld - 1450 && e.Stand.KontorBestand["luebeck"]["rohfisch"] == 85);
    e.RundeBeenden(); Muss(e.Stand.KontorBestand["luebeck"]["rohfisch"] == 170);
});
Test("Manuelle Abfahrt wird nicht doppelt gebucht", () =>
{
    var e = Neu(); Firma(e); Ok(e.PersonalAnstellen(true)); Ok(e.DauerauftragSetzen("s1", "bergen", 100, true));
    Ok(e.SchiffAussenden("s1", "bergen", 100)); long geld = e.Stand.Spieler.Geld; e.RundeBeenden();
    Muss(e.Stand.Spieler.Geld == geld - 150 && e.Stand.KontorBestand["luebeck"]["rohfisch"] == 85);
});
Test("Reserve und veränderbare Reihenfolge steuern knappe Mittel", () =>
{
    var e = Neu(); Firma(e); Ok(e.PersonalAnstellen(true));
    Ok(e.DauerauftragSetzen("s1", "bergen", 100, true)); Ok(e.DauerauftragSetzen("s2", "hamburg", 100, true));
    Ok(e.DauerauftragVerschieben("s2", -1)); e.Stand.Spieler.Geld = 2250;
    e.RundeBeenden(); Muss(e.Stand.Spieler.Geld == 1000);
    Muss(e.Stand.KontorBestand["luebeck"].GetValueOrDefault("malz") == 100 && !e.Stand.KontorBestand["luebeck"].ContainsKey("rohfisch"));
});
Test("Unbezahltes Personal pausiert ohne Schulden; Flotte hat Vorrang", () =>
{
    var e = Neu(); Firma(e); Ok(e.PersonalAnstellen(true)); Ok(e.PersonalAnstellen(false));
    Ok(e.VerkaufsregelSetzen("rohfisch", 0, 0, true)); Bestand(e, "rohfisch", 100);
    e.Stand.Spieler.Geld = 300; var log = e.RundeBeenden();
    Muss(e.Stand.Spieler.Geld == 150 && e.Stand.KontorBestand["luebeck"]["rohfisch"] == 100);
    Muss(log.Any(x => x.Contains("Kontorverwalter pausiert")));
});
Test("Verkaufsregel berücksichtigt jede Einheit und Restbestand", () =>
{
    var e = Neu(); Firma(e); Ok(e.PersonalAnstellen(false));
    Bestand(e, "fisch", 200); Ok(e.VerkaufsregelSetzen("fisch", 45, 0, true));
    e.RundeBeenden(); Muss(e.Stand.KontorBestand["luebeck"]["fisch"] == 177);
    Ok(e.VerkaufsregelSetzen("fisch", 0, 150, true)); e.RundeBeenden();
    Muss(e.Stand.KontorBestand["luebeck"]["fisch"] == 150);
});
Test("Verkauf finanziert Dauerfahrt im selben Abschluss", () =>
{
    var e = Neu(); Firma(e); Ok(e.PersonalAnstellen(true)); Ok(e.PersonalAnstellen(false));
    e.Stand.Spieler.Geld = 350; Bestand(e, "pelze", 100);
    Ok(e.VerkaufsregelSetzen("pelze", 0, 0, true)); Ok(e.DauerauftragSetzen("s1", "bergen", 100, true));
    e.RundeBeenden(); Muss(e.Stand.KontorBestand["luebeck"].GetValueOrDefault("rohfisch") == 85);
});
Test("Entlassung bewahrt Einstellungen, führt sie aber nicht aus", () =>
{
    var e = Neu(); Firma(e); Ok(e.PersonalAnstellen(true)); Ok(e.DauerauftragSetzen("s1", "bergen", 100, true));
    Ok(e.PersonalEntlassen(true)); long geld = e.Stand.Spieler.Geld; e.RundeBeenden();
    Muss(e.Stand.Dauerauftraege.Single().Aktiv && e.Stand.Spieler.Geld == geld);
});
Test("Schiffstypen, Hafenrabatt und Rundung", () =>
{
    var e = Neu(); Firma(e); Ok(e.SchiffKaufen("fracht")); Ok(e.SchiffKaufen("fern"));
    Ok(e.KontorAusbauen("bergen")); Ok(e.KontorAusbauen("bergen"));
    var p = e.FahrtVorschau(new("s4", "bergen", 200));
    Muss(p.FahrtKosten == 432 && p.SalzKosten == 2000 && p.Warenmenge == 170);
    Muss(e.Stand.Schiffe.Single(x => x.Id == "s5").LadungMax == 120);
});
Test("Fernhandelsschiff halbiert Sturmverlust", () =>
{
    var e = Neu(() => 0); Firma(e); Ok(e.SchiffKaufen("fern"));
    Ok(e.SchiffeAussenden([new("s1", "hamburg", 100), new("s4", "hamburg", 100)]));
    e.RundeBeenden(); Muss(e.Stand.KontorBestand["luebeck"]["malz"] == 70 + 85);
});
Test("Piratenabwehr und Teilverlust deterministisch", () =>
{
    var werte = new Queue<double>([0, 0.9, 0.9, 0, 0.9, 0.1]);
    var e = Neu(() => werte.Dequeue()); Firma(e); Ok(e.SchiffAusruesten("s2"));
    Ok(e.SchiffeAussenden([new("s1", "hamburg", 100), new("s2", "hamburg", 100)]));
    e.RundeBeenden(); Muss(e.Stand.KontorBestand["luebeck"]["malz"] == 140);
});
Test("Verkäufe von Schiff, Geschützen und Kontor samt Ausbau", () =>
{
    var e = Neu(); Firma(e); Ok(e.SchiffAusruesten("s1")); Muss(e.SchiffRestwert("s1") == 2750);
    long geld = e.Stand.Spieler.Geld; Ok(e.GeschuetzVerkaufen("s1")); Muss(e.Stand.Spieler.Geld == geld + 750);
    Ok(e.KontorAusbauen("bergen")); Muss(e.KontorRestwert("bergen") == 3375);
    Ok(e.DauerauftragSetzen("s1", "bergen", 100, true)); Ok(e.SchiffAussenden("s2", "bergen", 100));
    Muss(!e.KontorVerkaufen("bergen").ok && !e.SchiffVerkaufen("s2").ok);
    e.RundeBeenden(); Ok(e.KontorVerkaufen("bergen")); Muss(!e.Stand.Dauerauftraege.Single().Aktiv);
    Ok(e.SchiffVerkaufen("s1")); Muss(e.Stand.Dauerauftraege.Count == 0);
});
Test("Bankrott stoppt Monat und Rücklieferung; Erholung setzt Zähler zurück", () =>
{
    var e = Neu(); e.Stand.Spieler.Geld = -1; e.RundeBeenden(); e.RundeBeenden(); int monat = e.Stand.Runde;
    e.RundeBeenden(); Muss(e.Stand.Bankrott && e.Stand.Runde == monat && !e.SchiffKaufen().ok);
    Fehler(() => e.RundeBeenden());
    var f = Neu(); f.Stand.Spieler.Geld = -1; f.RundeBeenden(); f.Stand.Spieler.Geld = 0; f.RundeBeenden(); Muss(f.Stand.Spieler.RundenImMinus == 0);
});
Test("Unternehmenswert und Monatsbuchungen trennen Investitionen", () =>
{
    var e = Neu(); Muss(e.Vermoegen() == 16000); Ok(e.KontorBauen("hamburg"));
    Muss(e.Vermoegen() == 15000); e.RundeBeenden();
    var b = e.Stand.Berichte.Last(); Muss(b.Geldfluss == -2000 && b.Investitionen == 2000 && b.Endgeld == 8000);
});
Test("Fehlendes Autosave lässt den gesamten Zustand unverändert", () =>
{
    var e = GameEngine.NeuesSpiel(daten, () => 0, _ => throw new IOException("Test: kein Platz"));
    Ok(e.KontorBauen("bergen")); Ok(e.SchiffAussenden("s1", "bergen", 100));
    string vorher = Zustand(e); Fehler(() => e.RundeBeenden()); Muss(Zustand(e) == vorher);
});
Test("Versionierte Speicherung, Rückfallkopie und reproduzierbarer Zufall", () =>
{
    var e = GameEngine.NeuesSpiel(daten, autosave: _ => { }); Firma(e);
    Ok(e.SchiffAussenden("s1", "bergen", 100)); string pfad = Path.Combine(temp, "rng.sav.json");
    e.Speichern(pfad); e.Speichern(pfad); Muss(File.Exists(pfad + ".bak"));
    var a = new GameEngine(daten, GameEngine.StandLaden(pfad, daten), autosave: _ => { });
    var b = new GameEngine(daten, GameEngine.StandLaden(pfad, daten), autosave: _ => { });
    a.RundeBeenden(); b.RundeBeenden(); Muss(Zustand(a) == Zustand(b));
});
Test("Alte Spielstände übernehmen Kapazität, setzen neue Funktionen zurück", () =>
{
    string alt = """
    { "Runde": 7, "Spieler": { "Geld": 1000, "Rang": "kraemer", "Kontore": ["luebeck"] },
      "Schiffe": [{ "Id": "s1", "LadungMax": 137, "Status": "luebeck", "Ladung": {} }],
      "KontorBestand": { "luebeck": {}, "bergen": {} } }
    """;
    var s = GameEngine.AusJson(alt, daten);
    Muss(s.Version == 5 && s.Runde == 7 && s.Schiffe[0].LadungMax == 137 && s.KontorStufen["luebeck"] == 1);
    Muss(!s.Flottenverwalter && !s.Kontorverwalter && s.Saettigung.Values.All(x => x == 0) && s.KontorBestand.Count == 1);
});
Test("Startvorlage mit Unterstrichen wird vollständig gelesen", () =>
{
    var s = GameEngine.AusJson(daten.StartJson, daten);
    Muss(s.Schiffe.Count == 3 && s.KontorBestand.ContainsKey("luebeck") && s.Spieler.Geld == 10000);
});
Test("Ungültige Spielstände werden vor Übernahme abgewiesen", () =>
{
    var e = Neu(); string vorher = Zustand(e), pfad = Path.Combine(temp, "defekt.json");
    foreach (var falsch in new[] { "{}", "null", "{\"Version\":99}", vorher.Replace("\"Schiffe\":[", "\"Schiffe\":null,\"Alt\":["), vorher.Replace("\"handel\"", "\"unbekannt\"") })
    {
        File.WriteAllText(pfad, falsch); Fehler(() => e.Laden(pfad)); Muss(Zustand(e) == vorher);
    }
});
Test("Spielverlauf: ohne Geld-Cheat bis zu beiden Verwaltern", () =>
{
    var e = Neu(); Ok(e.KontorBauen("bergen"));
    int monate = 0;
    while (monate++ < 100 && !e.Stand.Kontorverwalter)
    {
        var lager = e.Stand.KontorBestand["luebeck"].Where(x => x.Value > 0).ToDictionary(x => x.Key, x => x.Value);
        if (lager.Count > 0) Ok(e.WarenVerkaufen(lager));
        if (e.Stufe() < 3 && e.Stand.Spieler.Geld > e.KontorAusbauKosten("luebeck") + 7000) Ok(e.KontorAusbauen("luebeck"));
        if (e.PersonalFreigeschaltet(true) && !e.Stand.Flottenverwalter && e.Stand.Spieler.Geld > 8000)
        {
            Ok(e.PersonalAnstellen(true));
            foreach (var s in e.Stand.Schiffe) Ok(e.DauerauftragSetzen(s.Id, "bergen", s.LadungMax, true));
        }
        if (e.PersonalFreigeschaltet(false) && e.Stand.Spieler.Geld > 9000)
        { Ok(e.PersonalAnstellen(false)); Ok(e.VerkaufsregelSetzen("rohfisch", 0, 0, true)); }
        if (!e.Stand.Flottenverwalter) Ok(e.SchiffeAussenden(e.Stand.Schiffe.Select(s => new FahrtWunsch(s.Id, "bergen", s.LadungMax))));
        e.RundeBeenden(); Muss(!e.Stand.Bankrott);
    }
    Muss(e.Stand.Flottenverwalter && e.Stand.Kontorverwalter && monate < 100);
    Console.WriteLine($"     Beide Verwalter in Monat {e.Stand.Runde}; Geld {e.Stand.Spieler.Geld:N0} Mark.");
});
Test("Speichern übernimmt Personal, Regeln, Prioritäten und Berichte vollständig", () =>
{
    var e = Neu(); Firma(e); Ok(e.PersonalAnstellen(true)); Ok(e.PersonalAnstellen(false));
    Ok(e.DauerauftragSetzen("s1", "bergen", 50, true)); Ok(e.DauerauftragSetzen("s2", "hamburg", 75, false));
    Ok(e.DauerauftragVerschieben("s2", -1)); Ok(e.VerkaufsregelSetzen("rohfisch", 24, 35, true));
    Ok(e.ReserveSetzen(2500)); e.RundeBeenden(); string pfad = Path.Combine(temp, "firma.json");
    string vorher = Zustand(e); e.Speichern(pfad);
    var neu = new GameEngine(daten, GameEngine.StandLaden(pfad, daten), autosave: _ => { });
    Muss(Zustand(neu) == vorher);
    Ok(e.ReserveSetzen(3000)); e.Speichern(pfad);
    var rueckfall = new GameEngine(daten, GameEngine.StandLaden(pfad + ".bak", daten), autosave: _ => { });
    Muss(Zustand(rueckfall) == vorher && GameEngine.StandLaden(pfad, daten).Geldreserve == 3000);
});
Test("Ausbaudaten und Startvorlage sind tatsächliche Datenquellen", () =>
{
    string dir = Path.Combine(temp, "daten"); Directory.CreateDirectory(dir);
    foreach (var p in Directory.GetFiles(Stammdaten.FindeDatenVerzeichnis(), "*.json")) File.Copy(p, Path.Combine(dir, Path.GetFileName(p)));
    string start = Path.Combine(dir, "spielstart.json");
    File.WriteAllText(start, File.ReadAllText(start).Replace("10000", "12345").Replace("\"ladung_max\": 100", "\"ladung_max\": 137"));
    var angepasst = Stammdaten.Laden(dir); var e = GameEngine.NeuesSpiel(angepasst, autosave: _ => { });
    Muss(e.Stand.Spieler.Geld == 12345 && e.Stand.Schiffe.All(x => x.LadungMax == 137));
    string config = Path.Combine(dir, "ausbau.json");
    File.WriteAllText(config, File.ReadAllText(config).Replace("\"Fahrtfaktor\": 1.0", "\"Fahrtfaktor\": -1.0"));
    Fehler(() => Stammdaten.Laden(dir));
});
Test("Bankrotter Abschluss löst Reisen nicht mehr auf", () =>
{
    var e = Neu(); Ok(e.KontorBauen("bergen")); Ok(e.SchiffAussenden("s1", "bergen", 100));
    e.Stand.Spieler.Geld = -100; e.Stand.Spieler.RundenImMinus = 2;
    e.RundeBeenden(); Muss(e.Stand.Bankrott && e.Stand.Runde == 1 && e.Stand.Schiffe[0].Status == "reise");
    Muss(e.Stand.KontorBestand["luebeck"].Count == 0);
});
Test("Sofortpleite: knapp unter, genau an und über der Schuldengrenze", () =>
{
    foreach (long vorher in new[] { -3999L, -4000L, -4001L })
    {
        var e = Neu(); e.Stand.Spieler.Geld = vorher;
        Ok(e.SchiffKaufen()); // Besitz steigt von 6000 auf 8000, Geld sinkt um 4000.
        Muss(e.Besitzwert() == 8000 && e.Stand.Spieler.Geld == vorher - 4000);
        Muss(e.Stand.Bankrott == (vorher <= -4000), "Grenzwert falsch");
        Muss(e.Stand.Runde == 1 && e.Stand.Spieler.RundenImMinus == 0, "Sofortpleite benötigt keinen Monatswechsel");
    }
});
Test("Neu gekaufte Anlagen werden vor der Bankrottprüfung mitbewertet", () =>
{
    var e = Neu(); e.Stand.Spieler.Geld = -2000;
    Ok(e.SchiffKaufen());
    Muss(e.Stand.Spieler.Geld == -6000 && e.Besitzwert() == 8000 && !e.Stand.Bankrott);
    Muss(e.Vermoegen() == 2000, "Schulden dürfen den angezeigten Nettowert übersteigen, solange der Besitz sie deckt");
});
Test("Sofortpleite zählt Waren, Ausbauten, Schiffe und Geschütze", () =>
{
    var e = Neu(); Firma(e); Ok(e.SchiffAusruesten("s1")); Bestand(e, "rohfisch", 10);
    long besitz = 6000 + 750 + 7000 + 2250 + 1000 + 300;
    Muss(e.Besitzwert() == besitz);
    e.Stand.Spieler.Geld = -besitz + 1;
    Ok(e.ReserveSetzen(0)); Muss(!e.Stand.Bankrott && e.Vermoegen() == 1);
    e.Stand.Spieler.Geld = -besitz;
    var geladen = new GameEngine(daten, GameEngine.AusJson(Zustand(e), daten), autosave: _ => { });
    Muss(geladen.Stand.Bankrott && geladen.Vermoegen() == 0);
});
Test("Auslösende Sammelfahrt wird vollständig gebucht und danach gesperrt", () =>
{
    var e = Neu(); Ok(e.KontorBauen("hamburg")); e.Stand.Spieler.Geld = -3700;
    Ok(e.SchiffeAussenden([new("s1", "hamburg", 100), new("s2", "hamburg", 100), new("s3", "hamburg", 100)]));
    Muss(e.Stand.Spieler.Geld == -7000 && e.Besitzwert() == 7000 && e.Stand.Bankrott);
    Muss(e.Stand.Schiffe.All(x => x.Status == "reise"));
    string vorher = Zustand(e);
    Muss(!e.KontorAusbauen("luebeck").ok && !e.SchiffKaufen().ok && !e.PersonalEntlassen(true).ok);
    Fehler(() => e.RundeBeenden()); Muss(Zustand(e) == vorher);
    Muss(e.BankrottMeldung.Contains("Schulden") && e.BankrottMeldung.Contains("Besitzwert"));
});
Test("Wertverlust durch Marktsättigung kann sofort pleite machen", () =>
{
    var e = Neu(); Bestand(e, "rohfisch", 8000);
    e.Stand.Spieler.Geld = -242000; Muss(e.Vermoegen() == 4000);
    Ok(e.WareVerkaufen("rohfisch", 1000));
    Muss(e.Stand.Bankrott && e.Vermoegen() < 0 && e.Stand.Runde == 1);
});
Test("Lagerverfall löst sofortige Pleite vor Rücklieferungen aus", () =>
{
    var e = Neu(); Ok(e.KontorBauen("bergen")); Ok(e.SchiffAussenden("s1", "bergen", 100));
    Bestand(e, "rohfisch", 2000); e.Stand.Spieler.Geld = -45000;
    Muss(e.Vermoegen() > 0); uint zufall = e.Stand.Zufallszustand;
    var log = e.RundeBeenden();
    Muss(e.Stand.Bankrott && e.Stand.Runde == 1 && e.Stand.Spieler.RundenImMinus == 1);
    Muss(e.Stand.Schiffe[0].Status == "reise" && e.Stand.Zufallszustand == zufall);
    Muss(log.Any(x => x.Contains("Schulden")));
});
Test("Sofortpleite bleibt beim Speichern und Laden erhalten", () =>
{
    var e = Neu(); e.Stand.Spieler.Geld = -4000; Ok(e.SchiffKaufen());
    string pfad = Path.Combine(temp, "sofort-pleite.json"); e.Speichern(pfad);
    var geladen = new GameEngine(daten, GameEngine.StandLaden(pfad, daten), autosave: _ => { });
    Muss(geladen.Stand.Bankrott && geladen.Stand.Spieler.RundenImMinus == 0 && Zustand(geladen) == Zustand(e));
    var alt = Neu(); alt.Stand.Spieler.Geld = -6000;
    string frueher = Zustand(alt); // Altes Version-2-Spiel konnte hier noch weiterlaufen.
    Muss(GameEngine.AusJson(frueher, daten).Bankrott);
    var unversioniert = System.Text.Json.Nodes.JsonNode.Parse(frueher)!;
    unversioniert.AsObject().Remove("Version");
    Muss(GameEngine.AusJson(unversioniert.ToJsonString(), daten).Bankrott);
});
Test("Null Bargeld und Null Besitz gelten noch nicht als Minus", () =>
{
    var e = Neu(); e.Stand.Schiffe.Clear(); e.Stand.Spieler.Geld = 0;
    Ok(e.ReserveSetzen(0)); Muss(!e.Stand.Bankrott && e.Vermoegen() == 0);
});

Test("Alle sieben Manufakturen: Freischaltung, Saisonmengen und Rabatt", () =>
{
    var erwartet = new[] {
        ("hamburg", "malz", "bier", 80), ("danzig", "getreide", "mehl", 76),
        ("stockholm", "eisen", "werkzeuge", 72), ("bergen", "rohfisch", "fisch", 68),
        ("bruegge", "tuch", "gewaender", 64), ("riga", "wachs", "kerzen", 60),
        ("nowgorod", "pelze", "pelzmaentel", 70)
    };
    Muss(daten.Waren.Count == 14);
    foreach (var (hafen, roh, fertig, menge) in erwartet)
    {
        var e = Neu(); e.Stand.Spieler.Geld = 100000; Ok(e.KontorBauen(hafen));
        Muss(e.FahrtVorschau(new("s1", hafen, 100)).Ware == roh);
        Fehler(() => e.FahrtVorschau(new("s1", hafen, 100, true)));
        Ok(e.KontorAusbauen(hafen)); string vorher = Zustand(e);
        Muss(!e.SchiffeAussenden([new("s1", hafen, 100), new("s2", hafen, 100, true)]).ok && Zustand(e) == vorher);
        Muss(!e.DauerauftragSetzen("s1", hafen, 100, true, true).ok && Zustand(e) == vorher);
        Ok(e.KontorAusbauen(hafen));
        var grund = e.FahrtVorschau(new("s1", hafen, 100));
        var manufaktur = e.FahrtVorschau(new("s2", hafen, 100, true));
        Muss(manufaktur.Ware == fertig && manufaktur.Warenmenge == menge && manufaktur.ErloesHeute > 0);
        Muss(manufaktur.Kosten == grund.Kosten && manufaktur.SalzKosten == 1000);
        Muss(manufaktur.FahrtKosten == GameEngine.Runden(daten.Staedte[hafen].Fahrtkosten * 0.9m));
        long geld = e.Stand.Spieler.Geld;
        Ok(e.SchiffeAussenden([grund.Wunsch, manufaktur.Wunsch]));
        Muss(e.Stand.Spieler.Geld == geld - grund.Kosten - manufaktur.Kosten);
        e.RundeBeenden();
        Muss(e.Stand.KontorBestand["luebeck"][roh] == grund.Warenmenge && e.Stand.KontorBestand["luebeck"][fertig] == menge);
    }
});
Test("Laufende Grundwarenfahrt bleibt beim Ausbau unverändert", () =>
{
    var e = Neu(); Firma(e); Ok(e.SchiffAussenden("s1", "bergen", 100));
    Ok(e.KontorAusbauen("bergen")); Ok(e.KontorAusbauen("bergen"));
    Ok(e.SchiffAussenden("s2", "bergen", 100, true)); e.RundeBeenden();
    Muss(e.Stand.KontorBestand["luebeck"]["rohfisch"] == 85 && e.Stand.KontorBestand["luebeck"]["fisch"] == 68);
});
Test("Manufaktur: Teilmengen und verschiedene Schiffskapazitäten", () =>
{
    var e = Neu(); Firma(e); Ok(e.KontorAusbauen("bergen")); Ok(e.KontorAusbauen("bergen"));
    Ok(e.SchiffKaufen("fracht"));
    Muss(e.FahrtVorschau(new("s1", "bergen", 1, true)).Warenmenge == 1);
    Muss(e.FahrtVorschau(new("s1", "bergen", 50, true)).Warenmenge == 34);
    var p = e.FahrtVorschau(new("s4", "bergen", 200, true));
    Muss(p.Warenmenge == 136 && p.FahrtKosten == 432 && p.SalzKosten == 2000);
});
Test("Sturmverlust trifft Manufakturware, robustes Schiff halbiert Verlust", () =>
{
    var e = Neu(() => 0); Firma(e); Ok(e.KontorAusbauen("bergen")); Ok(e.KontorAusbauen("bergen")); Ok(e.SchiffKaufen("fern"));
    Ok(e.SchiffeAussenden([new("s1", "bergen", 100, true), new("s4", "bergen", 100, true)]));
    e.RundeBeenden(); Muss(e.Stand.KontorBestand["luebeck"]["fisch"] == 48 + 58);
});
Test("Dauerauftrag merkt Manufakturwahl, wartet ohne Personal und respektiert Reserve", () =>
{
    var e = Neu(); Firma(e); Ok(e.KontorAusbauen("bergen")); Ok(e.KontorAusbauen("bergen"));
    Ok(e.DauerauftragSetzen("s1", "bergen", 100, true, true)); e.RundeBeenden();
    Muss(e.Stand.KontorBestand["luebeck"].Count == 0);
    Ok(e.PersonalAnstellen(true)); e.Stand.Spieler.Geld = 2400; e.RundeBeenden();
    Muss(e.Stand.KontorBestand["luebeck"].Count == 0 && e.Stand.Dauerauftraege.Single().Manufaktur);
    e.Stand.Spieler.Geld = 10000; e.RundeBeenden();
    Muss(e.Stand.KontorBestand["luebeck"]["fisch"] == 68);
    Ok(e.SchiffAussenden("s1", "bergen", 100, true)); e.RundeBeenden();
    Muss(e.Stand.KontorBestand["luebeck"]["fisch"] == 68 + 58);
});
Test("Kontorverkauf erhält inaktiven Manufakturauftrag; Wiederaufbau braucht Stufe 3", () =>
{
    var e = Neu(); Firma(e); Ok(e.KontorAusbauen("bergen")); Ok(e.KontorAusbauen("bergen"));
    Ok(e.DauerauftragSetzen("s1", "bergen", 100, true, true)); Ok(e.KontorVerkaufen("bergen"));
    Muss(!e.Stand.Dauerauftraege.Single().Aktiv && e.Stand.Dauerauftraege.Single().Manufaktur);
    var geladen = new GameEngine(daten, GameEngine.AusJson(Zustand(e), daten), autosave: _ => { });
    Ok(geladen.KontorBauen("bergen"));
    Muss(!geladen.DauerauftragSetzen("s1", "bergen", 100, true, true).ok);
});
Test("Grund- und Manufakturware haben getrennte Märkte und Verkaufsregeln", () =>
{
    var e = Neu(); Firma(e); Ok(e.PersonalAnstellen(false));
    Bestand(e, "wachs", 100);
    Bestand(e, "kerzen", 200);
    Ok(e.VerkaufsregelSetzen("kerzen", 64, 100, true)); e.RundeBeenden();
    Muss(e.Stand.KontorBestand["luebeck"]["wachs"] == 100 && e.Stand.KontorBestand["luebeck"]["kerzen"] == 184);
    long voll = e.VerkaufVorschau("kerzen", 184).Erloes, geld = e.Stand.Spieler.Geld;
    Ok(e.WareVerkaufen("kerzen", 34)); Ok(e.WareVerkaufen("kerzen", 150));
    Muss(e.Stand.Spieler.Geld == geld + voll && e.Stand.Saettigung["wachs"] == 0 && e.Stand.Saettigung["kerzen"] == 184);
});
Test("Version 3 erhält Rückware, Dauerwahl, Regeln, Sättigung und Zufallsfolge", () =>
{
    var e = GameEngine.NeuesSpiel(daten, autosave: _ => { }); Firma(e);
    Ok(e.KontorAusbauen("bergen")); Ok(e.KontorAusbauen("bergen"));
    Ok(e.DauerauftragSetzen("s2", "bergen", 50, true, true)); Ok(e.VerkaufsregelSetzen("fisch", 28, 30, true));
    e.Stand.Saettigung["fisch"] = 120;
    Ok(e.SchiffAussenden("s1", "bergen", 100, true));
    var a = new GameEngine(daten, GameEngine.AusJson(Zustand(e), daten), autosave: _ => { });
    Muss(a.Stand.Version == 5 && Zustand(a) == Zustand(e));
    e.RundeBeenden(); a.RundeBeenden(); Muss(Zustand(a) == Zustand(e));
});
Test("Version 2 erhält altes Bier und Stockfisch sowie laufende Rücklieferungen", () =>
{
    var e = Neu(); Firma(e);
    Bestand(e, "bier", 10); Bestand(e, "fisch", 20);
    e.Stand.Saettigung["bier"] = 200; Ok(e.VerkaufsregelSetzen("fisch", 25, 10, true));
    Ok(e.DauerauftragSetzen("s3", "bergen", 50, true));
    Ok(e.SchiffAussenden("s1", "hamburg", 100)); Ok(e.SchiffAussenden("s2", "bergen", 100));
    var old = System.Text.Json.Nodes.JsonNode.Parse(Zustand(e))!; old["Version"] = 2;
    foreach (var ship in old["Schiffe"]!.AsArray())
        if (ship!["Auftrag"] is { } trip) { trip.AsObject().Remove("Ware"); trip.AsObject().Remove("Warenmenge"); }
    foreach (var a in old["Dauerauftraege"]!.AsArray()) a!.AsObject().Remove("Manufaktur");
    var stand = GameEngine.AusJson(old.ToJsonString(), daten);
    Muss(stand.Version == 5 && stand.Zufallszustand == e.Stand.Zufallszustand && stand.Saettigung["bier"] == 200);
    Muss(stand.Verkaufsregeln["fisch"].Mindestpreis == 25 && !stand.Dauerauftraege.Single().Manufaktur);
    var geladen = new GameEngine(daten, stand, () => 0.99, _ => { }); geladen.RundeBeenden();
    Muss(geladen.Stand.KontorBestand["luebeck"]["bier"] == 110 && geladen.Stand.KontorBestand["luebeck"]["fisch"] == 105);
    Muss(!geladen.Stand.KontorBestand["luebeck"].ContainsKey("rohfisch"));
});
Test("Unversionierte Reise behält den ursprünglichen Stockfisch", () =>
{
    string json = """
    {"Spieler":{"Geld":1000,"Kontore":["luebeck","bergen"]},
    "Schiffe":[{"Id":"s1","LadungMax":100,"Status":"reise","Ladung":{"salz":100},"Auftrag":{"Ziel":"bergen","SalzMenge":100}}],
    "KontorBestand":{"luebeck":{},"bergen":{}}}
    """;
    var e = new GameEngine(daten, GameEngine.AusJson(json, daten), () => 0.99, _ => { });
    e.RundeBeenden(); Muss(e.Stand.KontorBestand["luebeck"]["fisch"] == 85);
});
Test("Ungültige Rückwaren und unzulässige aktive Manufakturaufträge ersetzen das Spiel nicht", () =>
{
    var e = Neu(); Firma(e); Ok(e.SchiffAussenden("s1", "bergen", 100));
    string vorher = Zustand(e), pfad = Path.Combine(temp, "manufaktur-defekt.json");
    var bad = System.Text.Json.Nodes.JsonNode.Parse(vorher)!;
    bad["Schiffe"]![0]!["Auftrag"]!["Ware"] = "kerzen";
    File.WriteAllText(pfad, bad.ToJsonString()); Fehler(() => e.Laden(pfad)); Muss(Zustand(e) == vorher);
    bad = System.Text.Json.Nodes.JsonNode.Parse(vorher)!; bad["Schiffe"]![0]!["Auftrag"]!["Warenmenge"] = 101;
    File.WriteAllText(pfad, bad.ToJsonString()); Fehler(() => e.Laden(pfad)); Muss(Zustand(e) == vorher);
    Ok(e.DauerauftragSetzen("s2", "bergen", 100, true)); vorher = Zustand(e);
    bad = System.Text.Json.Nodes.JsonNode.Parse(vorher)!; bad["Dauerauftraege"]![0]!["Manufaktur"] = true;
    File.WriteAllText(pfad, bad.ToJsonString()); Fehler(() => e.Laden(pfad)); Muss(Zustand(e) == vorher);
});
Test("Alte Pleite bleibt trotz höherem Stockfischwert beendet", () =>
{
    var e = Neu(); Bestand(e, "fisch", 20);
    e.Stand.Spieler.Geld = -6530; e.Stand.Bankrott = true;
    var old = System.Text.Json.Nodes.JsonNode.Parse(Zustand(e))!; old["Version"] = 2;
    var geladen = new GameEngine(daten, GameEngine.AusJson(old.ToJsonString(), daten), autosave: _ => { });
    Muss(geladen.Vermoegen() > 0 && geladen.Stand.Bankrott && !geladen.SchiffKaufen().ok);
});


Test("Grobe Risikostufen ohne sichere Fahrt zu versprechen", () =>
{
    Muss(GameEngine.RisikoText(0.07) == "Geringes Risiko");
    Muss(GameEngine.RisikoText(0.099) == "Geringes Risiko" && GameEngine.RisikoText(0.10) == "Mäßiges Risiko");
    Muss(GameEngine.RisikoText(0.159) == "Mäßiges Risiko" && GameEngine.RisikoText(0.16) == "Hohes Risiko");
});
Test("Fahrteinschätzung bleibt zustandslos und bewertet die ganze Sammellieferung", () =>
{
    var e = Neu(); Ok(e.KontorBauen("hamburg")); string vorher = Zustand(e);
    var einzeln = e.FahrtenEinschaetzen([new("s1", "hamburg", 100)]);
    var gemeinsam = e.FahrtenEinschaetzen(e.Stand.Schiffe.Select(s => new FahrtWunsch(s.Id, "hamburg", 100)));
    Muss(einzeln.Gewinn == "Gute Gewinne erwartet." && gemeinsam.Gewinn == "Solide Gewinne erwartet.");
    Muss(gemeinsam.Kosten == 3300 && gemeinsam.Waren == "Malz" && !gemeinsam.Text.Contains('%'));
    Muss(!gemeinsam.Text.Contains("Erlös") && !gemeinsam.Text.Contains("Rückladung") && Zustand(e) == vorher);
    Muss(e.FahrtenEinschaetzen([new("s1", "hamburg", 100)]) == einzeln && Zustand(e) == vorher);
});
Test("Gesättigter Markt und zu kleine Ladung lösen Verlusthinweise aus", () =>
{
    var e = Neu(); Ok(e.KontorBauen("hamburg"));
    Muss(e.FahrtenEinschaetzen([new("s1", "hamburg", 1)]).VerlustErwartet);
    e.Stand.Saettigung["malz"] = 600;
    var p = e.FahrtenEinschaetzen([new("s1", "hamburg", 100)]);
    Muss(p.VerlustErwartet && p.Gewinn == "Verluste zu erwarten!");
});
Test("Einschätzung berücksichtigt Sturmfestigkeit und Geschütze", () =>
{
    double vorher = daten.Staedte["bergen"].Ereignisrisiko;
    try
    {
        daten.Staedte["bergen"].Ereignisrisiko = 0.9;
        var e = Neu(); Firma(e); e.Stand.Runde = 7; Ok(e.SchiffKaufen("fern"));
        Muss(e.FahrtenEinschaetzen([new("s1", "bergen", 100)]).VerlustErwartet);
        Muss(!e.FahrtenEinschaetzen([new("s4", "bergen", 100)]).VerlustErwartet);
        Ok(e.SchiffAusruesten("s1")); Ok(e.SchiffAusruesten("s1")); Ok(e.SchiffAusruesten("s1"));
        Muss(!e.FahrtenEinschaetzen([new("s1", "bergen", 100)]).VerlustErwartet);
    }
    finally { daten.Staedte["bergen"].Ereignisrisiko = vorher; }
});
Test("Fahrtvorschau warnt vor Minus und der exakten Bankrottgrenze", () =>
{
    var e = Neu(); Ok(e.KontorBauen("hamburg")); e.Stand.Spieler.Geld = 1000;
    Muss(e.FahrtenEinschaetzen([new("s1", "hamburg", 100)]).Warnung == "Die Kasse gerät ins Minus.");
    e.Stand.Spieler.Geld = -5899;
    Muss(e.FahrtenEinschaetzen([new("s1", "hamburg", 100)]).Warnung == "Die Schulden steigen weiter.");
    e.Stand.Spieler.Geld = -5900; string vorher = Zustand(e);
    Muss(e.FahrtenEinschaetzen([new("s1", "hamburg", 100)]).Warnung.Contains("Bankrott") && Zustand(e) == vorher);
});


Test("Handelsbuch bündelt Heimkehrer und zeigt Kassenänderung statt Buchungszeilen", () =>
{
    var e = Neu(); var b = new Monatsbericht { Monat = 2, Endgeld = 4843,
        Buchungen = [new() { Kategorie = "Warenverkauf", Betrag = 5043, Text = "270 Eisen" }, new() { Kategorie = "Fahrt", Betrag = -3600, Text = "Salz und Fahrtkosten" }],
        Meldungen = Enumerable.Range(1, 3).Select(i => $"s{i} kehrt aus Stockholm heim: 90 Eisen liegen im Lager, bereit zum Verkauf.").ToList() };
    string vorher = JsonSerializer.Serialize(b, jsonOpt), text = e.BerichtText(b);
    Muss(text.Contains("270 Eisen aus Stockholm eingetroffen.") && text.Contains($"{1443:N0} Mark mehr in der Kasse."));
    Muss(!text.Contains("Geldfluss") && !text.Contains("Warenverkauf") && !text.Contains("s1") && !text.Contains("90 Eisen"));
    Muss(JsonSerializer.Serialize(b, jsonOpt) == vorher && text.Split('\n').Length <= 6);
});
Test("Kurzer Monatsbericht erhält alte Lieferungen, Investitionen und wichtige Hinweise", () =>
{
    var e = Neu(); var b = new Monatsbericht { Monat = 5,
        Buchungen = [new() { Kategorie = "Investition", Betrag = -2000, Text = "Kontor" }],
        Meldungen = ["s1 aus Bergen: 85 Stockfisch eingelagert – jetzt verkaufbar.", "s2 aus Bergen: 85 Stockfisch eingelagert – jetzt verkaufbar.",
            "BANKROTT: Beispielgrund.", "Lübeck: 25 Eisen über Lagerkapazität verfallen.", "Ein unbekannter zukünftiger Hinweis."] };
    string text = e.BerichtText(b);
    Muss(text.Contains("170 Stockfisch aus Bergen eingetroffen.") && text.Contains("investiert"));
    Muss(text.Contains("BANKROTT: Beispielgrund.") && text.Contains("25 Eisen") && text.Contains("unbekannter zukünftiger Hinweis"));
    Muss(!text.Contains("Gewinn") && text.Contains($"{2000:N0} Mark weniger in der Kasse."));
});
Test("Kurzer Bericht bündelt Verwalterdienste und bewahrt Auftragspausen", () =>
{
    var e = Neu(); var b = new Monatsbericht { Monat = 1, Meldungen = [
        "Flottenverwalter: 150 Mark Lohn ausgezahlt; der Dienst beginnt.",
        "Flottenverwalter s1: 1 Schiff(e) gehen auf Fahrt. Salz und Fahrt bezahlt: 1.000 Mark.",
        "Flottenverwalter s2: 1 Schiff(e) gehen auf Fahrt. Salz und Fahrt bezahlt: 1.000 Mark.",
        "Kontorverwalter: Eisen – Die Ware ist verhandelt: 1.000 Mark Erlös für deine Kasse.",
        "Dauerauftrag s3 pausiert: Geldreserve 1.000 Mark.", "Dauerauftrag s4 pausiert: Geldreserve 1.000 Mark.",
        "Kontorverwalter: Wachs pausiert (Mindestpreis/Restbestand).",
        "Kontorverwalter pausiert: Die Kasse reicht nicht für den Lohn. Es entstehen keine Lohnschulden." ] };
    string text = e.BerichtText(b);
    Muss(text.Contains("neue Fahrten veranlasst") && text.Contains("hat Waren verkauft"));
    Muss(text.Split("Dauerfahrten ruhen").Length == 2 && text.Contains("Mindestpreis oder Restbestand"));
    Muss(text.Contains("Für den Lohn reicht die Kasse nicht.") && !text.Contains("s1:") && !text.Contains("150 Mark"));
});
Test("Kurzer Ereignisbericht unterscheidet Verluste, Abwehr und leere Heimkehr", () =>
{
    var e = Neu(); var b = new Monatsbericht { Monat = 1, Meldungen = [
        "s1: Sturm auf See! 20 Eisen gehen über Bord.", "s2: Sturm, 10 Eisen verloren.",
        "s3: Sturm auf See! 0 Eisen gehen über Bord.", "s4: Piraten abgewehrt.",
        "s5: Seeräuber entern das Schiff und rauben 20 Eisen.",
        "s6 kehrt aus Stockholm heim: 0 Eisen liegen im Lager, bereit zum Verkauf."] };
    string text = e.BerichtText(b);
    Muss(text.Split("Sturm auf See: Ladung ging verloren.").Length == 2 && text.Contains("Sturm blieb ohne Warenverlust"));
    Muss(text.Contains("Geschütze haben Seeräuber abgewehrt") && text.Contains("Seeräuber haben Ladung geraubt"));
    Muss(text.Contains("Keine Ware aus Stockholm eingetroffen (Eisen).") && !text.Contains("Schiff"));
});


Test("Kalender startet im März 1400 und wechselt korrekt über Dezember", () =>
{
    var e = Neu(); Muss(e.Datum().ToString() == "März 1400" && e.Jahreszeit().Name == "Frühling");
    for (int i = 0; i < 9; i++) e.RundeBeenden();
    Muss(e.Datum().ToString() == "Dezember 1400" && e.Jahreszeit().Name == "Winter");
    e.RundeBeenden(); Muss(e.Datum().ToString() == "Januar 1401");
    Muss(e.BerichtText(e.Stand.Berichte.Last()).StartsWith("Dezember 1400"));
    e.RundeBeenden(); e.RundeBeenden(); Muss(e.Datum().ToString() == "März 1401");
});
Test("Winterangebot für Felle und Fisch; Pelzmäntel haben eigene Saison", () =>
{
    var e = Neu(); Firma(e); Ok(e.KontorBauen("nowgorod"));
    foreach (string city in new[] { "bergen", "nowgorod" }) { Ok(e.KontorAusbauen(city)); Ok(e.KontorAusbauen(city)); }
    e.Stand.Runde = 10;
    Muss(e.FahrtVorschau(new("s1", "bergen", 100)).Warenmenge == 98);
    Muss(e.FahrtVorschau(new("s1", "bergen", 100, true)).Warenmenge == 78);
    Muss(e.FahrtVorschau(new("s1", "nowgorod", 100)).Warenmenge == 88);
    Muss(e.FahrtVorschau(new("s1", "nowgorod", 100, true)).Warenmenge == 56);
    Muss(e.FahrtenEinschaetzen([new("s1", "bergen", 100)]).Text.Contains("Reichliches Angebot: Fisch"));
    e.Stand.Runde = 4;
    Muss(e.FahrtVorschau(new("s1", "bergen", 100)).Warenmenge == 72);
    Muss(e.FahrtVorschau(new("s1", "bergen", 100, true)).Warenmenge == 58);
    Muss(e.FahrtVorschau(new("s1", "nowgorod", 100)).Warenmenge == 53);
    Muss(e.FahrtVorschau(new("s1", "nowgorod", 100, true)).Warenmenge == 56);
    Muss(e.SaisonHinweis("nowgorod").Contains("Knappes Angebot"));
});
Test("Jahreszeit ändert nur Sturmgefahr, nicht Piratenwahrscheinlichkeit", () =>
{
    var e = Neu(); var fruehling = e.Wetter("bergen");
    e.Stand.Runde = 4; var sommer = e.Wetter("bergen");
    e.Stand.Runde = 7; var herbst = e.Wetter("bergen");
    e.Stand.Runde = 10; var winter = e.Wetter("bergen");
    Muss(sommer.Risiko < fruehling.Risiko && winter.Risiko > fruehling.Risiko && herbst.Risiko > winter.Risiko);
    foreach (var w in new[] { fruehling, sommer, herbst, winter })
        Muss(Math.Abs(w.Risiko * (1 - w.Sturmanteil) - 0.11 * 0.4) < 0.000000001);
});
Test("Herbstfahrt behält Angebot und Sturmgefahr bei Ankunft im Winter", () =>
{
    var zahlen = new Queue<double>([0.15, 0]);
    var e = Neu(() => zahlen.Dequeue()); Ok(e.KontorBauen("bergen")); e.Stand.Runde = 9;
    var angebot = e.FahrtVorschau(new("s1", "bergen", 100));
    Ok(e.SchiffAussenden("s1", "bergen", 100));
    Muss(e.Stand.Schiffe[0].Auftrag!.Risiko == angebot.Risiko && angebot.Warenmenge == 85);
    e.RundeBeenden();
    Muss(e.Datum().ToString() == "Dezember 1400" && e.Stand.KontorBestand["luebeck"]["rohfisch"] == 59);
    Muss(zahlen.Count == 0 && e.FahrtVorschau(new("s1", "bergen", 100)).Warenmenge == 98);
});
Test("Dauerfahrten übernehmen die Saison bei jeder neuen Abfahrt", () =>
{
    var e = Neu(); Firma(e); Ok(e.PersonalAnstellen(true)); Ok(e.DauerauftragSetzen("s1", "bergen", 100, true));
    e.Stand.Runde = 9; e.RundeBeenden(); Muss(e.Stand.KontorBestand["luebeck"]["rohfisch"] == 85);
    e.RundeBeenden(); Muss(e.Stand.KontorBestand["luebeck"]["rohfisch"] == 85 + 98 && e.Datum().ToString() == "Januar 1401");
});
Test("Saisonale Rückladung respektiert Kapazität und bleibt speicherbar", () =>
{
    var e = Neu(); Firma(e); e.Stand.Runde = 10;
    var winter = e.Jahreszeit(); decimal alt = winter.Warenfaktoren["rohfisch"];
    try
    {
        winter.Warenfaktoren["rohfisch"] = 2;
        Muss(e.FahrtVorschau(new("s1", "bergen", 100)).Warenmenge == 100);
        Ok(e.SchiffAussenden("s1", "bergen", 50));
        Muss(e.Stand.Schiffe[0].Auftrag!.Warenmenge == 85);
        var geladen = GameEngine.AusJson(Zustand(e), daten);
        Muss(geladen.Schiffe[0].Auftrag!.Warenmenge == 85);
    }
    finally { winter.Warenfaktoren["rohfisch"] = alt; }
});
Test("Version 3 behält alte Reisemenge und Risiko trotz neuem Winterkalender", () =>
{
    var e = Neu(); Firma(e); Ok(e.SchiffAussenden("s1", "bergen", 100));
    var old = System.Text.Json.Nodes.JsonNode.Parse(Zustand(e))!; old["Version"] = 3; old["Runde"] = 10;
    old.AsObject().Remove("Startjahr"); old.AsObject().Remove("Startmonat");
    var trip = old["Schiffe"]![0]!["Auftrag"]!.AsObject(); trip.Remove("Risiko"); trip.Remove("Sturmanteil");
    var stand = GameEngine.AusJson(old.ToJsonString(), daten);
    Muss(stand.Version == 5 && stand.Zufallszustand == e.Stand.Zufallszustand);
    Muss(stand.Schiffe[0].Auftrag!.Warenmenge == 85 && stand.Schiffe[0].Auftrag!.Risiko == 0.11);
    var geladen = new GameEngine(daten, stand, () => 0.12, _ => { });
    Muss(geladen.Datum().ToString() == "Dezember 1400"); geladen.RundeBeenden();
    Muss(geladen.Stand.KontorBestand["luebeck"]["rohfisch"] == 85);
});
Test("Version 4 speichert Kalender und Winterereignisse reproduzierbar", () =>
{
    var e = GameEngine.NeuesSpiel(daten, autosave: _ => { }); Firma(e); e.Stand.Runde = 10;
    Ok(e.SchiffAussenden("s1", "bergen", 100));
    string json = Zustand(e); var stand = GameEngine.AusJson(json, daten);
    var f = new GameEngine(daten, stand, autosave: _ => { }); Muss(Zustand(f) == json);
    e.RundeBeenden(); f.RundeBeenden(); Muss(Zustand(e) == Zustand(f) && f.Datum().ToString() == "Januar 1401");
    int alt = daten.Kalender.Startjahr;
    try { daten.Kalender.Startjahr = 1500; Muss(new GameEngine(daten, GameEngine.AusJson(json, daten), autosave: _ => { }).Datum().ToString() == "Dezember 1400"); }
    finally { daten.Kalender.Startjahr = alt; }
});
Test("Ungültige Kalenderdaten und Spielstände werden vor Übernahme abgewiesen", () =>
{
    string dir = Path.Combine(temp, "kalenderdaten"); Directory.CreateDirectory(dir);
    foreach (var p in Directory.GetFiles(Stammdaten.FindeDatenVerzeichnis(), "*.json")) File.Copy(p, Path.Combine(dir, Path.GetFileName(p)));
    string pfad = Path.Combine(dir, "kalender.json"), original = File.ReadAllText(pfad);
    foreach (string feld in new[] { "Startmonat", "Startjahr" })
    {
        var bad = System.Text.Json.Nodes.JsonNode.Parse(original)!; bad[feld] = 0;
        File.WriteAllText(pfad, bad.ToJsonString()); Fehler(() => Stammdaten.Laden(dir));
    }
    var doppelt = System.Text.Json.Nodes.JsonNode.Parse(original)!; doppelt["Jahreszeiten"]![0]!["Monate"]![0] = 4;
    File.WriteAllText(pfad, doppelt.ToJsonString()); Fehler(() => Stammdaten.Laden(dir));
    var angepasst = System.Text.Json.Nodes.JsonNode.Parse(original)!; angepasst["Startjahr"] = 1280; angepasst["Startmonat"] = 12;
    File.WriteAllText(pfad, angepasst.ToJsonString()); var neu = GameEngine.NeuesSpiel(Stammdaten.Laden(dir), autosave: _ => { });
    Muss(neu.Datum().ToString() == "Dezember 1280"); neu.RundeBeenden(); Muss(neu.Datum().ToString() == "Januar 1281");
    var e = Neu(); string vorher = Zustand(e); var invalid = System.Text.Json.Nodes.JsonNode.Parse(vorher)!; invalid["Startmonat"] = 13;
    pfad = Path.Combine(temp, "kalender-defekt.json"); File.WriteAllText(pfad, invalid.ToJsonString());
    Fehler(() => e.Laden(pfad)); Muss(Zustand(e) == vorher);
});

Test("Alle Waren haben eigene Angebots- und Preissaisons", () =>
{
    var e = Neu();
    var saisonen = new[] {
        (1, new[] { "tuch", "pelzmaentel" }, new[] { "malz", "rohfisch", "fisch", "pelze" }),
        (4, new[] { "eisen", "werkzeuge", "gewaender", "wachs", "kerzen" }, new[] { "bier", "tuch" }),
        (7, new[] { "malz", "getreide", "bier", "mehl" }, new[] { "gewaender" }),
        (10, new[] { "pelze", "rohfisch", "fisch" }, new[] { "mehl", "eisen", "werkzeuge", "kerzen", "pelzmaentel" }) };
    foreach (var (runde, reichlich, teuer) in saisonen)
    {
        e.Stand.Runde = runde;
        foreach (var w in daten.Waren.Values)
        {
            Muss((e.Jahreszeit().Warenfaktoren.GetValueOrDefault(w.Id, 1m) > 1) == reichlich.Contains(w.Id), w.Id);
            int erwartet = (int)GameEngine.Runden(w.VkLuebeckBasis * (teuer.Contains(w.Id) ? 1.25m : 1m));
            Muss(e.Preis(w.Id) == erwartet && e.MarktHinweis(w.Id).Contains(teuer.Contains(w.Id) ? "Hohe" : "Übliche"), w.Id);
        }
    }
    Muss(e.NameWare("pelze") == "Felle");
    Muss(daten.Waren.Values.Where(x => x.Verderblich).Select(x => x.Id).Order().SequenceEqual(new[] { "rohfisch", "malz", "getreide", "mehl", "pelze" }.Order()));
});
Test("Manufakturangebot folgt dem Erzeugnis statt der Grundware", () =>
{
    var e = Neu(); e.Stand.Spieler.Geld = 100000;
    foreach (string stadt in new[] { "nowgorod", "bruegge", "hamburg" })
    { Ok(e.KontorBauen(stadt)); Ok(e.KontorAusbauen(stadt)); Ok(e.KontorAusbauen(stadt)); }
    Muss(e.FahrtVorschau(new("s1", "nowgorod", 100, true)).Warenmenge == 70);
    Muss(e.FahrtVorschau(new("s1", "nowgorod", 100)).Warenmenge == 70);
    Muss(e.FahrtVorschau(new("s1", "bruegge", 100)).Warenmenge == 100);
    Muss(e.FahrtVorschau(new("s1", "bruegge", 100, true)).Warenmenge == 64);
    e.Stand.Runde = 4;
    Muss(e.FahrtVorschau(new("s1", "bruegge", 100, true)).Warenmenge == 80);
    Muss(e.FahrtVorschau(new("s1", "nowgorod", 100, true)).Warenmenge == 56);
    e.Stand.Runde = 7;
    Muss(e.FahrtVorschau(new("s1", "hamburg", 40)).Warenmenge == 50);
    Muss(e.FahrtVorschau(new("s1", "hamburg", 100)).Warenmenge == 100);
    Muss(e.FahrtVorschau(new("s1", "hamburg", 100, true)).Warenmenge == 100);
});
Test("Saisonpreise und Sättigung ergeben bei Teilverkäufen gleiche Erlöse", () =>
{
    foreach (int runde in new[] { 1, 4, 7, 10 })
    {
        var a = Neu(); var b = Neu(); a.Stand.Runde = b.Stand.Runde = runde;
        Bestand(a, "rohfisch", 650); Bestand(b, "rohfisch", 650);
        long preis = a.VerkaufVorschau("rohfisch", 650).Erloes;
        Ok(a.WareVerkaufen("rohfisch", 650));
        foreach (int m in new[] { 1, 199, 450 }) Ok(b.WareVerkaufen("rohfisch", m));
        Muss(a.Stand.Spieler.Geld == b.Stand.Spieler.Geld && a.Stand.Spieler.Geld == 10000 + preis);
        Muss(a.Stand.Lagerposten.Count == 0 && b.Stand.Lagerposten.Count == 0);
    }
});
Test("Fisch bleibt zunächst frisch und verdirbt danach nur teilweise", () =>
{
    var e = Neu(); Ok(e.KontorBauen("bergen")); Ok(e.SchiffAussenden("s1", "bergen", 100)); e.RundeBeenden();
    Muss(e.Stand.Lagerposten.Single().Eingang == 2 && e.LagerHinweis("rohfisch") == "Frisch");
    e.RundeBeenden(); Muss(e.Stand.KontorBestand["luebeck"]["rohfisch"] == 85 && e.LagerHinweis("rohfisch") == "Bald verkaufen");
    var log = e.RundeBeenden(); Muss(e.Stand.KontorBestand["luebeck"]["rohfisch"] == 63);
    Muss(log.Contains("Lübeck: 22 Fisch im Lager verdorben.") && e.BerichtText(e.Stand.Berichte.Last()).Contains("22 Fisch im Lager verdorben."));
    GameEngine.PruefeStand(e.Stand, daten);
});
Test("Langsamer Verderb lässt drei Monate Zeit; Fertigwaren bleiben haltbar", () =>
{
    foreach (string ware in new[] { "malz", "getreide", "mehl", "pelze" })
    {
        var e = Neu(); Bestand(e, ware, 100); Bestand(e, "fisch", 100); Bestand(e, "pelzmaentel", 100);
        for (int i = 0; i < 3; i++) e.RundeBeenden();
        Muss(e.Stand.KontorBestand["luebeck"][ware] == 100 && e.LagerHinweis(ware) == "Bald verkaufen");
        e.RundeBeenden(); Muss(e.Stand.KontorBestand["luebeck"][ware] == 90);
        Muss(e.Stand.KontorBestand["luebeck"]["fisch"] == 100 && e.Stand.KontorBestand["luebeck"]["pelzmaentel"] == 100);
        Muss(e.LagerHinweis("fisch") == "Haltbar"); GameEngine.PruefeStand(e.Stand, daten);
    }
});
Test("Ältere Ware wird zuerst verkauft; neue Lieferungen verjüngen sie nicht", () =>
{
    var e = Neu(); Ok(e.KontorBauen("bergen"));
    Ok(e.SchiffAussenden("s1", "bergen", 100)); e.RundeBeenden();
    Ok(e.SchiffAussenden("s1", "bergen", 100)); e.RundeBeenden();
    Muss(e.Stand.Lagerposten.Count == 2);
    Ok(e.WareVerkaufen("rohfisch", 60));
    Muss(e.Stand.Lagerposten.Single(x => x.Eingang == 2).Menge == 25);
    e.RundeBeenden(); Muss(e.Stand.KontorBestand["luebeck"]["rohfisch"] == 103);
    Muss(e.Stand.Lagerposten.Single(x => x.Eingang == 3).Menge == 85);
    GameEngine.PruefeStand(e.Stand, daten);
});
Test("Gleichzeitige Lieferungen teilen ein Lageralter und runden Verderb einmal", () =>
{
    var e = Neu(); Ok(e.KontorBauen("bergen"));
    Ok(e.SchiffeAussenden([new("s1", "bergen", 10), new("s2", "bergen", 10)])); e.RundeBeenden();
    Muss(e.Stand.Lagerposten.Single().Menge == 18);
    e.RundeBeenden(); e.RundeBeenden(); Muss(e.Stand.KontorBestand["luebeck"]["rohfisch"] == 13);
});
Test("Bezahlter Verwalter verkauft vor Verderb und hält saisonale Mindestpreise ein", () =>
{
    var e = Neu(); Firma(e); Ok(e.PersonalAnstellen(false)); Bestand(e, "rohfisch", 200);
    e.Stand.Runde = 2; Ok(e.VerkaufsregelSetzen("rohfisch", 30, 160, true));
    e.RundeBeenden();
    Muss(e.Stand.Berichte.Last().Buchungen.Any(x => x.Kategorie == "Warenverkauf" && x.Text == "34 Fisch"));
    Muss(e.Stand.KontorBestand["luebeck"]["rohfisch"] == 124); // 166 verbleiben, davon 42 verdorben.
    var f = Neu(); Firma(f); Ok(f.PersonalAnstellen(false)); Bestand(f, "rohfisch", 85);
    f.Stand.Runde = 2; Ok(f.VerkaufsregelSetzen("rohfisch", 0, 0, true));
    Muss(!f.RundeBeenden().Any(x => x.Contains("verdorben")) && f.Stand.Lagerposten.Count == 0);
});
Test("Verderb kann vor der nächsten Runde sofortige Pleite auslösen", () =>
{
    var e = Neu(); Bestand(e, "rohfisch", 100); e.Stand.Runde = 2; e.Stand.Spieler.Geld = -8500;
    Muss(e.Vermoegen() == 500); var log = e.RundeBeenden();
    Muss(e.Stand.Bankrott && e.Stand.Runde == 2 && log.Any(x => x.Contains("BANKROTT")));
});
Test("Saisonaler Wertverlust prüft die Schuldengrenze beim Monatswechsel", () =>
{
    var e = Neu(); Bestand(e, "fisch", 100); e.Stand.Runde = 3; e.Stand.Spieler.Geld = -10000;
    Muss(e.Vermoegen() == 500); e.RundeBeenden();
    Muss(e.Stand.Bankrott && e.Stand.Runde == 4 && e.Vermoegen() == -400);
});
Test("Version 4 migriert Felle und Lager frisch ohne Reise- oder Zufallsänderung", () =>
{
    var e = Neu(); Ok(e.KontorBauen("bergen")); Bestand(e, "pelze", 100);
    Ok(e.SchiffAussenden("s1", "bergen", 100));
    var alt = System.Text.Json.Nodes.JsonNode.Parse(Zustand(e))!;
    alt["Version"] = 4; alt.AsObject().Remove("Lagerposten");
    var s = GameEngine.AusJson(alt.ToJsonString(), daten);
    Muss(s.Version == 5 && s.Lagerposten.Single().Ware == "pelze" && s.Lagerposten.Single().Eingang == s.Runde);
    Muss(s.Zufallszustand == e.Stand.Zufallszustand && s.Schiffe[0].Auftrag!.Warenmenge == 85);
});
Test("Version 5 bewahrt Lageralter und Zufall auch nach wiederholtem Laden", () =>
{
    var e = GameEngine.NeuesSpiel(daten, autosave: _ => { }); Bestand(e, "rohfisch", 85); e.RundeBeenden();
    string json = Zustand(e); var f = new GameEngine(daten, GameEngine.AusJson(json, daten), autosave: _ => { });
    Muss(Zustand(f) == json); e.RundeBeenden(); f.RundeBeenden(); Muss(Zustand(e) == Zustand(f));
    var g = new GameEngine(daten, GameEngine.AusJson(json, daten), autosave: _ => { });
    g.RundeBeenden(); Muss(Zustand(g) == Zustand(e));
});
Test("Defekte Lageralter werden vollständig abgewiesen und Autosavefehler altern nichts", () =>
{
    var e = Neu(); Bestand(e, "rohfisch", 85); string vorher = Zustand(e);
    string pfad = Path.Combine(temp, "lager-defekt.json");
    foreach (string feld in new[] { "Menge", "Eingang", "Ware", "Stadt", "Fehlt", "Doppelt" })
    {
        var bad = System.Text.Json.Nodes.JsonNode.Parse(vorher)!;
        var p = bad["Lagerposten"]![0]!;
        if (feld == "Menge") p[feld] = 84;
        if (feld == "Eingang") p[feld] = 2;
        if (feld == "Ware") p[feld] = "fisch";
        if (feld == "Stadt") p[feld] = "unbekannt";
        if (feld == "Fehlt") bad.AsObject().Remove("Lagerposten");
        if (feld == "Doppelt") bad["Lagerposten"]!.AsArray().Add(p.DeepClone());
        File.WriteAllText(pfad, bad.ToJsonString()); Fehler(() => e.Laden(pfad)); Muss(Zustand(e) == vorher);
    }
    var f = new GameEngine(daten, GameEngine.AusJson(vorher, daten), autosave: _ => throw new IOException("Test"));
    Fehler(() => f.RundeBeenden()); Muss(Zustand(f) == vorher);
});
Test("Unzulässige Preisfaktoren und Haltbarkeiten werden beim Datenladen abgewiesen", () =>
{
    string dir = Path.Combine(temp, "warendaten"); Directory.CreateDirectory(dir);
    foreach (var p in Directory.GetFiles(Stammdaten.FindeDatenVerzeichnis(), "*.json")) File.Copy(p, Path.Combine(dir, Path.GetFileName(p)));
    string kalender = Path.Combine(dir, "kalender.json"), original = File.ReadAllText(kalender);
    foreach (string ware in new[] { "unbekannt", "malz" })
    {
        var bad = System.Text.Json.Nodes.JsonNode.Parse(original)!;
        bad["Jahreszeiten"]![0]!["Preisfaktoren"]![ware] = ware == "malz" ? 0 : 1;
        File.WriteAllText(kalender, bad.ToJsonString()); Fehler(() => Stammdaten.Laden(dir));
    }
    File.WriteAllText(kalender, original);
    string waren = Path.Combine(dir, "waren.json"); var ws = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(waren))!;
    var malz = ws.AsArray().Single(x => x!["id"]!.GetValue<string>() == "malz")!;
    malz["frische_monate"] = 0; File.WriteAllText(waren, ws.ToJsonString()); Fehler(() => Stammdaten.Laden(dir));
});

Console.WriteLine($"\n{pass} bestanden, {fail} fehlgeschlagen. Testdateien: {temp}");
return fail == 0 ? 0 : 1;


