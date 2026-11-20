namespace Hanse.Engine;

public class AusbauDaten
{
    public int[] HeimatKosten = [0, 4000, 10000];
    public int[] Lager = [1000, 1500, 2000];
    public decimal[] AuslandKosten = [0, 0.5m, 1m];
    public decimal[] HafenRabatt = [0, 0.05m, 0.10m];
    public PersonalDaten Flotte = new() { Name = "Flottenverwalter", Stufe = 2, Anstellung = 1000, Gehalt = 150 };
    public PersonalDaten Kontor = new() { Name = "Kontorverwalter", Stufe = 3, Anstellung = 1500, Gehalt = 200 };
    public long Geldreserve = 1000;
    public int SaettigungMax = 600;
    public int Erholung = 150;
    public decimal PreisMinimum = 0.70m;
    public decimal PreisSchritt = 0.0005m;
    public List<Schiffstyp> Schiffe = new();
}
public class PersonalDaten
{
    public string Name = "";
    public int Stufe, Anstellung, Gehalt;
}
public class Schiffstyp
{
    public string Id = "";
    public string Name = "";
    public int Kaufpreis, Ladung, Stufe;
    public decimal Fahrtfaktor = 1;
    public decimal Sturmfaktor = 1;
}
public class Dauerauftrag
{
    public bool Manufaktur;
    public string SchiffId = "";
    public string Ziel = "";
    public int SalzMenge;
    public bool Aktiv;
}
public class Verkaufsregel
{
    public int Mindestpreis;
    public int Restbestand;
    public bool Aktiv;
}
public class Geldbewegung
{
    public string Kategorie = "";
    public string Text = "";
    public long Betrag;
}
public class Monatsbericht
{
    public int Monat;
    public long Endgeld;
    public List<Geldbewegung> Buchungen = new();
    public List<string> Meldungen = new();
    public long Geldfluss => Buchungen.Sum(x => x.Betrag);
    public long Investitionen => -Buchungen.Where(x => x.Kategorie == "Investition").Sum(x => x.Betrag);
}
public record FahrtWunsch(string SchiffId, string Ziel, int SalzMenge, bool Manufaktur = false);
public record FahrtAngebot(FahrtWunsch Wunsch, long SalzKosten, long FahrtKosten, int Warenmenge,
    string Ware, long ErloesHeute, double Risiko, double Sturmanteil = 0.6)
{
    public long Kosten => SalzKosten + FahrtKosten;
}
public record VerkaufAngebot(string Ware, int Menge, long Erloes);
