> Historischer Designstand vom Juli 2026. Aktuelle Regeln und umgesetzter Umfang: [Hanse – Spielanleitung](11-handelshaus.md).

# 04 – Schiffe & Reisen

## Reisemodell: Rundenversand ab Lübeck

Alle Schiffe liegen zwischen den Reisen in **Lübeck**. Der Spieler sendet sie
mit einem Auftrag zu einer Zielstadt aus; **am Anfang der nächsten Runde** sind
sie zurück in Lübeck. Eine Reise dauert also immer **genau eine Runde** – die
**Entfernung** wirkt nicht auf die Zeit, sondern auf **Kosten, Risiko und
zurückgebrachte Menge**.

## Schiffstypen (Vorschlag)

Zeittypische Hanse-Schiffe mit klaren Trade-offs zwischen Ladung, Preis und
Wehrhaftigkeit (gegen Piraten). Statt „Geschwindigkeit = Reisezeit“ steht die
**Seetüchtigkeit** – wie gut ein Schiff Kosten und Risiko ferner Ziele verträgt.

| Schiff | Ladung | Seetüchtigkeit | Preis | Wehrhaftigkeit | Charakter |
|--------|--------|----------------|-------|----------------|-----------|
| **Schnigge** | klein | gut | günstig | gering | Einsteiger, günstig für nahe Ziele |
| **Kogge** | mittel | mittel | mittel | mittel | Arbeitspferd der Hanse (Startschiff) |
| **Holk** | groß | mittel | teuer | mittel | Massengut, lohnt bei viel Ladung |
| **Kraweel** (spät) | sehr groß | hoch | sehr teuer | hoch | Endgame, meistert ferne Ziele |

Werte sind Platzhalter fürs Balancing.

Alle Schiffe fassen im MVP einheitlich **100 Einheiten** Ladung. Größere
Schiffstypen mit mehr Ladung sind eine spätere Erweiterung.

### Schiffs-Eigenschaften (Datenfelder)

- `ladung_max` – Laderaum (**MVP: 100 Einheiten**) – deckelt die Salz-/Auftragsmenge
- `seetuechtigkeit` – mindert distanzabhängige Kosten/Mengenverluste
- `wehrhaftigkeit` – Basis-Chance, einen Piratenangriff abzuwehren
- `ausruestung` – zugekaufter Schutz (z. B. Geschütze), erhöht Wehrhaftigkeit
- `preis_kauf` / `preis_verkauf`
- aktueller `status` – *in Lübeck* oder *auf Reise nach X* (kehrt nächste Runde zurück)
- aktueller `auftrag` – Zielstadt, Ware, Menge

## Flotte

Der Spieler kann mehrere Schiffe besitzen und **je Runde unabhängig** aussenden.
Jedes Schiff bearbeitet einen eigenen Auftrag (Salz → Zielstadt mit Kontor).

- **Start:** **3 Schiffe** (je 100 Einheiten). Weitere Schiffe in Lübeck
  kaufbar. (→ [08 – Offene Fragen](08-offene-fragen.md))

## Ablauf einer Reise

1. In Lübeck: Spieler wählt **Schiff**, **Zielstadt**, **Ware + Menge** und
   optional **Ausrüstung** (Geschütze o. ä.).
2. Bei Auftrag werden **Einkauf am Ziel + Fahrtkosten** sofort vom Kapital
   abgebucht; das Schiff läuft aus.
3. **Nächste Runde:** Ereignis wird aufgelöst (siehe [05](05-ereignisse.md)),
   die tatsächlich angekommene **Warenmenge** steht fest.
4. Schiff liegt wieder in Lübeck, Waren stehen zum **Verkauf** bereit.

## Kosten & Distanz-Formeln (Skizze)

Konkrete Kurven kommen im Balancing; das Prinzip:

- **Fahrtkosten** ∝ `distanz(luebeck, ziel)`, gemildert durch `seetuechtigkeit`.
- **Ereignisrisiko** steigt mit `distanz`, sinkt mit `wehrhaftigkeit + ausruestung`.
- **Angekommene Menge** = Auftragsmenge × Faktor(distanz, Ereignisse); ferne
  Ziele bringen tendenziell etwas weniger sicher an – dafür wertvollere Ware.

> **Leitidee:** Entfernung = Risiko/Ertrag-Regler. Nahe Ziele = sicher & billig,
> aber geringe Marge. Ferne Ziele = teuer & riskant, aber die großen Gewinne.

## Ausrüstung gegen Risiko

Statt Versicherung im MVP: Der Spieler **investiert Geld in Schutz**.

- **Geschütze** – erhöhen die Wehrhaftigkeit → Piratenangriffe werden
  wahrscheinlicher abgewehrt / verursachen weniger Schaden.
- (Später denkbar: verstärkter Rumpf gegen Sturm, mehr Mannschaft usw.)

Ausrüstung kostet Geld und ggf. Laderaum – eine echte Abwägung: mehr Schutz für
ferne, wertvolle Fahrten vs. mehr Ladung für sichere Nahfahrten.

*Versicherung* bleibt als spätere Alternative notiert (nicht im MVP).

## Risiken auf See

Kurzüberblick (Details in [05 – Ereignisse](05-ereignisse.md)):

- **Sturm:** Teil der Ladung geht verloren.
- **Piraten:** Angriff; Ausgang hängt von Wehrhaftigkeit + Ausrüstung ab.
- **Marktereignisse** am Ziel können den Einkauf/die Menge beeinflussen.

Risiko steigt mit **Entfernung** (und später Jahreszeit) und sinkt mit
**Ausrüstung**.

