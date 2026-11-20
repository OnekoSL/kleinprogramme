> Historischer Designstand vom Juli 2026. Aktuelle Regeln und umgesetzter Umfang: [Hanse – Spielanleitung](11-handelshaus.md).

# 05 – Ereignisse

Ereignisse bringen Spannung und verhindern, dass optimale Routen zur reinen
Rechenaufgabe werden. Zwei Arten: **Reise-Ereignisse** (dem Schiff auf See)
und **Welt-/Marktereignisse** (betreffen Städte/Preise).

## Reise-Ereignisse (auf See)

Werden je ausgesandtem Schiff bei der Rückkehr (Anfang der nächsten Runde)
aufgelöst. Die **Grundwahrscheinlichkeit steigt mit der Entfernung** des Ziels
und **sinkt mit der Ausrüstung** des Schiffs.

| Ereignis | Wirkung | Einflussfaktoren |
|----------|---------|------------------|
| **Sturm** | Teil der Ladung verloren | Distanz, Jahreszeit (später), Ausrüstung |
| **Piraten** | Kampf/Flucht; bei Niederlage Ladung (und selten Schiff) verloren | Wehrhaftigkeit + **Geschütze**, Distanz/Seegebiet |
| **Schlechter Handel** | am Ziel weniger/teurer eingekauft als geplant | Distanz, Marktlage |
| **Günstige Fahrt** | volle oder sogar erhöhte Menge kommt an (positiv) | Glück |
| **Reiche Beute** | abgewehrte Piraten → Extra-Ertrag (positiv) | hohe Wehrhaftigkeit |

**Piraten-Auflösung (Vorschlag):**
Chance abzuwehren ∝ `wehrhaftigkeit + ausruestung` (Geschütze). Erfolg →
Weiterfahrt, evtl. sogar Beute. Misserfolg → Ladung ganz/teilweise geplündert,
im Extremfall (selten) Schiffsverlust.

## Risiko mit Geld reduzieren

Der Spieler kann schlechte Ereignisse **gezielt abmildern, indem er investiert**:

- **Geschütze** kaufen → höhere Wehrhaftigkeit → Piraten seltener/schwächer.
- (Später: verstärkter Rumpf gegen Sturm, mehr Mannschaft, erfahrener Kapitän.)

Das macht ferne, wertvolle Ziele erst beherrschbar: Ohne Schutz ist die weite
Fahrt ein Vabanquespiel, mit Geschützen eine kalkulierte Investition. Details
zur Ausrüstung: [04 – Schiffe](04-schiffe.md).

## Welt- & Marktereignisse (Städte)

Werden pro Runde global ausgewürfelt und verändern Angebot/Nachfrage einzelner
Städte für eine begrenzte Zeit. Sie sind die **Chance-Quelle** für großen
Gewinn – wer die Nachricht hat, kann reagieren.

| Ereignis | Wirkung |
|----------|---------|
| **Missernte** | Getreidepreis in Region stark hoch (Verkaufschance) |
| **Reiche Ernte** | Getreide billig (Kaufchance) |
| **Gute Heringssaison** | Fisch billig in Bergen/Schonen |
| **Pest / Seuche** | Stadt kauft weniger, Bedarf sinkt, Handel gestört |
| **Krieg / Blockade** | Route/Stadt zeitweise gesperrt oder riskanter, Preise verzerrt |
| **Fest / Krönung** | Bedarf an Luxus (Wein, Tuch, Pelze) steigt kurzfristig |
| **Zollerhöhung** | Hafengebühr einer Stadt steigt vorübergehend |
| **Handelsprivileg** | Spieler erhält Rabatt/Vorteil in einer Stadt |

## Nachrichten / Kontor-Meldungen

Damit der Spieler reagieren kann, braucht es einen **Nachrichten-Kanal**:
kurze Meldungen zu Beginn jedes Zuges („In Danzig herrscht Missernte – Getreide
ist knapp!“). Das ist zugleich das Salz in der Suppe des Spielgefühls.

- MVP: einfache Textmeldungen im „Kontor“.
- Später: Gerüchte (unsicher/verzögert), die Informationsvorsprung zum
  Spielelement machen.

## Steuerung der Häufigkeit

- Ereignisse sollen **selten genug** sein, dass sie besonders bleiben, aber
  **häufig genug**, dass jede längere Reise ein Risiko trägt.
- Alle Wahrscheinlichkeiten zentral konfigurierbar (siehe Datenmodell in
  [07 – Technik](07-technik.md)) → leicht balancierbar.

**Offene Frage:** Wie „hart“ sollen Verluste sein? Voller Ladungsverlust ist
frustrierend – Vorschlag: meist Teilverluste, Totalverlust selten. (→ [08](08-offene-fragen.md))

