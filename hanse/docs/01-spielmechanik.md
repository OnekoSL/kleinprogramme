> Historischer Designstand vom Juli 2026. Aktuelle Regeln und umgesetzter Umfang: [Hanse – Spielanleitung](11-handelshaus.md).

# 01 – Spielmechanik

## Zeit & Runden

Das Spiel läuft in **Runden**. Eine Runde entspricht **einem Monat**. Eine
Seereise dauert immer **genau eine Runde**: In der Runde ausgesandte Schiffe
kehren am Anfang der nächsten Runde nach Lübeck zurück – unabhängig von der
Distanz. Die Entfernung wirkt stattdessen auf **Kosten, Risiko und
Warenmenge** (siehe unten).

- **Kalender:** Jahr → 12 Monate. Jahreszeit (später) beeinflusst Preise
  (z. B. Getreide nach der Ernte billig) und Seerisiken (Winter gefährlicher).
- **Kein Zeitlimit** – der Spieler spielt offen (Sandbox), Bankrott ist die
  einzige Niederlage (siehe [06 – Fortschritt](06-fortschritt.md)).

## Der Spieler

Start-Ausstattung (Beträge im Balancing zu justieren):

| Wert | Start |
|------|-------|
| Kontore | **1 Kontor in Lübeck** |
| Schiffe | **3 Schiffe** (je 100 Einheiten Ladung) |
| Startkapital | genug für **Salz + 1 weiteres Kontor** (+ Puffer) |
| Rang/Titel | Krämer (unterster Rang) |

Zentrale Ressource ist **Geld** (Einheit: *Mark* / *Lübische Mark*).

**Kapazitäten:**
- Ein **Schiff** fasst **100 Einheiten** Ladung.
- Ein **Kontor** fasst **1000 Einheiten pro Ware**. Bringt eine Lieferung eine
  Ware über 1000, **verfällt der Überschuss am Ende der Runde** – er kann in
  derselben Runde aber noch verkauft werden.

## Ablauf einer Runde

Eine Runde besteht aus zwei Phasen:

### Phase 1 – Rückkehr & Abrechnung (Anfang der Runde)
Ausgesandte Schiffe laufen in Lübeck ein. Das Spiel löst pro Schiff auf:
- **Ereignisse** der Reise (Sturm/Piraten) – Wahrscheinlichkeit steigt mit der
  Entfernung, sinkt mit der Ausrüstung (Geschütze etc.).
- **Tausch:** Das gelieferte **Salz** wurde in der Zielstadt gegen deren lokale
  **Ware** getauscht; die erhaltene Menge (gemindert durch Distanz/Ereignisse)
  wird ins **Lübecker Kontor** eingelagert.
- **Überschuss-Regel:** Übersteigt eine Ware dadurch 1000 Einheiten, ist der
  Überschuss zunächst vorhanden und **verkaufbar**, verfällt aber am Rundenende
  (siehe Kapazitäten oben).
- Die eingelagerten Waren stehen nun zum **Verkauf** bereit.

### Phase 2 – Planen & Aussenden (im Kontor zu Lübeck)
Der Spieler handelt in beliebiger Reihenfolge, bis er die Runde beendet:

1. **Markt ansehen** – Lübecker Verkaufspreise; Tauschangebote der Zielstädte.
2. **Verkaufen** – eingelagerte Waren in Lübeck zu Geld machen.
3. **Salz kaufen** – Nachschub für die nächsten Tauschfahrten beschaffen.
4. **Auftrag erteilen** – je Schiff: Zielstadt (mit eigenem Kontor) + Salzmenge
   wählen; das Spiel zeigt geschätzte **Fahrtkosten** (∝ Entfernung), **Risiko**
   und den erwarteten **Tausch-Ertrag**.
5. **Schiff ausrüsten** – Upgrades (z. B. **Geschütze**) kaufen/verkaufen, um
   schlechte Ereignisse zu reduzieren.
6. **Kontor bauen/verkaufen** – in einer neuen Stadt ein Kontor errichten
   (erschließt fernere, wertvollere Märkte) oder ein bestehendes auflösen.
7. **Schiff kaufen/verkaufen** – die Flotte vergrößern oder verkleinern.
8. **Runde beenden** – alle beauftragten Schiffe laufen aus, ein Monat vergeht.

> **Die Lübecker Börse:** Alle Geldgeschäfte laufen ausschließlich über Lübeck.
> Nur hier lassen sich **Salz, Kontore, Schiffe und Schiffsupgrades** kaufen
> **und verkaufen**, und nur hier wird **Importware** zu Geld gemacht.

## Handel, Verkauf & Distanz

- **Tauschhandel:** Der Spieler beschafft **Salz** in Lübeck und schickt es zu
  einer Stadt, **in der er ein Kontor besitzt**. Dort wird Salz gegen die lokale
  Ware getauscht (Pelze, Fisch, Tuch …). Ohne Kontor kein Handel in der Stadt.
- **Verkauf gegen Geld** findet in **Lübeck** statt: die zurückgebrachten Waren
  werden zum Lübecker Preis verkauft. Große Mengen drücken den Verkaufspreis
  (Preismodell in [02 – Wirtschaft](02-wirtschaft.md)).
- **Die Entfernung ist der zentrale Regler:**
  - fernere Ziele → höhere **Fahrtkosten**
  - fernere Ziele → höheres **Ereignisrisiko**
  - fernere Ziele → tendenziell **geringere angekommene Menge**
  - **aber**: fernere Ziele liefern die **wertvolleren Waren** → mehr Ertrag
- Mengengrenzen: **Kapital** (Salz + Kosten), **Ladekapazität** je Schiff
  (100 Einheiten), **Kontor-Kapazität** in Lübeck (1000/Ware).

## Rundenende & Marktentwicklung

Wenn die Runde endet (ein Monat vergeht), aktualisiert das Spiel:

1. **Kontor-Überschuss verfällt:** Bestände über 1000/Ware werden gekappt.
2. **Preise** aller Städte driften Richtung ihres Normalniveaus zurück
   (Regeneration nach Käufen/Verkäufen des Spielers).
3. **Angebot/Nachfrage** ändert sich leicht (Zufallsschwankung; später Saison).
4. **Ereignisse** werden ausgewürfelt (Marktereignisse, Weltgeschehen).
5. **Überziehungs-Prüfung:** Ist das Geld < 0, zählt der Minus-Zähler hoch,
   sonst wird er auf 0 gesetzt. **Bei 3 Minus-Runden in Folge → Bankrott**
   (siehe [06 – Fortschritt](06-fortschritt.md)).

So bleibt der Markt „lebendig“: Preise, die der Spieler durch Großhandel
verzerrt hat, normalisieren sich über einige Runden wieder.

## Speichern & Laden

- Spielstand jederzeit speicherbar (eine Datei pro Spielstand).
- Format: einfach und menschenlesbar (JSON) – siehe [07 – Technik](07-technik.md).

