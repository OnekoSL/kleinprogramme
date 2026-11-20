using System.Text.Json.Serialization;

namespace Hanse.Engine;

// ─────────────────────────────────────────────────────────────────────────
//  Stammdaten (aus data/*.json geladen)
// ─────────────────────────────────────────────────────────────────────────

/// <summary>Globale Spielkonstanten aus konstanten.json.</summary>
public class Konstanten
{
    [JsonPropertyName("waehrung")] public string Waehrung = "Mark";
    [JsonPropertyName("salz_kaufpreis")] public int SalzKaufpreis = 10;
    [JsonPropertyName("minus_toleranz")] public int MinusToleranz = 2;
    [JsonPropertyName("ereignis")] public EreignisParam Ereignis = new();
}

public class EreignisParam
{
    [JsonPropertyName("anteil_sturm")] public double AnteilSturm = 0.6;
    [JsonPropertyName("verlust_sturm")] public double VerlustSturm = 0.30;
    [JsonPropertyName("verlust_piraten")] public double VerlustPiraten = 0.60;
}

/// <summary>Eine Handelsware mit ihrem Lübecker Verkaufs-Basispreis.</summary>
public class Ware
{
    [JsonPropertyName("id")] public string Id = "";
    [JsonPropertyName("name")] public string Name = "";
    [JsonPropertyName("vk_luebeck_basis")] public int VkLuebeckBasis;
    [JsonPropertyName("verderblich")] public bool Verderblich;
    [JsonPropertyName("frische_monate")] public int FrischeMonate;
    [JsonPropertyName("verderb_anteil")] public decimal VerderbAnteil;
}

/// <summary>Eine Stadt: Distanz ab Lübeck regelt Ausbeute, Kosten und Risiko.</summary>
public class Stadt
{
    [JsonPropertyName("id")] public string Id = "";
    [JsonPropertyName("name")] public string Name = "";
    [JsonPropertyName("region")] public string Region = "";
    [JsonPropertyName("distanz")] public int Distanz;
    [JsonPropertyName("tauschware")] public string? Tauschware;
    [JsonPropertyName("ausbeute_pro_100_salz")] public int AusbeutePro100Salz;
    [JsonPropertyName("fahrtkosten")] public int Fahrtkosten;
    [JsonPropertyName("kontor_baukosten")] public int KontorBaukosten;
    [JsonPropertyName("ereignisrisiko")] public double Ereignisrisiko;
    [JsonPropertyName("heimatmarkt")] public bool Heimatmarkt;
    [JsonPropertyName("manufaktur")] public ManufakturDaten? Manufaktur;
}

/// <summary>Ausrüstung (Geschütze) aus ausruestung.json.</summary>
public class Ausruestung
{
    [JsonPropertyName("name")] public string Name = "Geschütze";
    [JsonPropertyName("max_stufe")] public int MaxStufe = 3;
    [JsonPropertyName("kosten_pro_stufe")] public int KostenProStufe = 1500;
    [JsonPropertyName("piraten_reduktion_pro_stufe")] public double PiratenReduktionProStufe = 0.333;
}

public class AusruestungDatei
{
    [JsonPropertyName("geschuetze")] public Ausruestung Geschuetze = new();
}

// ─────────────────────────────────────────────────────────────────────────
//  Spielzustand (Savegame)
// ─────────────────────────────────────────────────────────────────────────

public class ManufakturDaten
{
    [JsonPropertyName("name")] public string Name = "";
    [JsonPropertyName("ware")] public string Ware = "";
    [JsonPropertyName("ausbeute_pro_100_salz")] public int AusbeutePro100Salz;
}

public class Auftrag
{
    public string Ziel = "";
    public int SalzMenge;
    // Bei Abfahrt festgelegt; späterer Ausbau ändert laufende Reisen nicht.
    public string Ware = "";
    public int Warenmenge;
    public double Risiko;
    public double Sturmanteil;
}

/// <summary>Ein Schiff. Status ist "luebeck" (verfügbar) oder "reise" (unterwegs).</summary>
public class Schiff
{
    public string Typ = "handel";
    public string Id = "";
    public int LadungMax = 100;
    public string Status = "luebeck";
    public int Geschuetze;
    public Dictionary<string, int> Ladung = new();
    public Auftrag? Auftrag;
}

public class Spieler
{
    public long Geld;
    public string Rang = "kraemer";
    public int RundenImMinus;
    public List<string> Kontore = new();
}

/// <summary>Der vollständige Spielstand – serialisierbar für Speichern/Laden.</summary>
public class Spielstand
{
    public int Version = 5;
    public List<Lagerposten> Lagerposten = new();
    public int Startjahr;
    public int Startmonat;
    public uint Zufallszustand = 2463534242;
    public Dictionary<string, int> KontorStufen = new();
    public Dictionary<string, int> Saettigung = new();
    public bool Flottenverwalter;
    public bool Kontorverwalter;
    public long Geldreserve = 1000;
    public List<Dauerauftrag> Dauerauftraege = new();
    public Dictionary<string, Verkaufsregel> Verkaufsregeln = new();
    public List<Geldbewegung> Buchungen = new();
    public List<Monatsbericht> Berichte = new();
    public int Runde = 1;
    public Spieler Spieler = new();
    public List<Schiff> Schiffe = new();
    // Lager je Kontor-Stadt: WareId -> Menge. Verkauft wird nur in Lübeck.
    public Dictionary<string, Dictionary<string, int>> KontorBestand = new();
    public bool Bankrott;
}


