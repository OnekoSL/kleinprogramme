> Historischer Designstand vom Juli 2026. Aktuelle Regeln und umgesetzter Umfang: [Hanse – Spielanleitung](11-handelshaus.md).

# 08 – Offene Fragen & Entscheidungen

Diese Punkte legen wir vor dem Bau des Prototyps fest. Jeweils mit
**Vorschlag** für einen schlanken MVP.

> **Getroffene Entscheidungen (2026-07-06):**
> - **A – Technologie:** C# / .NET ✅
> - **B – Umfang:** Schlanker MVP ✅
> - **C – Zeit:** Monat ✅
> - **D – Wirtschaft:** nicht verderblich, Spanne ~10 %, Fahrtkosten ∝ Distanz ✅
> - **E – Ereignisse:** im MVP, mit Geld (z. B. Geschütze) reduzierbar ✅
> - **F – Wege:** Rundenversand ab Lübeck, Rückkehr nächste Runde ✅
> - **G – Ziel:** Sandbox mit Rangaufstieg, Bankrott = Niederlage ✅
> - **I – Handelsmodell:** Salz-Tausch gegen lokale Ware; Kontore als
>   Handelsvoraussetzung ✅
> - **J – Kapazitäten:** Schiff 100, Kontor 1000/Ware, Überschuss verfällt ✅
> - **K – Start:** 1 Kontor (Lübeck), 3 Schiffe, Geld für Salz + 1 Kontor ✅
> - **L – Lübecker Börse:** hier kauft/verkauft man Salz, Kontore, Schiffe,
>   Schiffsupgrades; hier wird Importware zu Geld gemacht ✅
> - **M – Bankrott:** Minus erlaubt, aber am Ende der 3. Minus-Runde muss der
>   Spieler wieder im Plus sein, sonst Bankrott ✅

## A – Technologie ✅ ENTSCHIEDEN: C# / .NET
- Native Windows-App auf .NET.
- **Noch offen (Unterentscheidung):** UI-Rahmen – Konsole, WinForms oder WPF?
  Vorschlag für schlanken MVP: **Konsolen-App** (Engine sauber trennen),
  optional WinForms später.
- → Details: [07 – Technik](07-technik.md)

## B – Umfang des MVP ✅ ENTSCHIEDEN: Schlank
- **Städte:** 6–8 (Lübeck, Hamburg, Brügge, Bergen, Danzig, Riga, Novgorod).
- **Waren:** 6–8 (Getreide, Salz, Fisch, Tuch, Pelze, Bier, Wachs, Holz).
- **3 Schiffe** (je 100 Einheiten) zum Start, Flotte erweiterbar.
- Kern: Salz-Tausch, Kontore, Verkauf in Lübeck + Preismodell + Speichern/Laden.

## C – Zeit ✅ ENTSCHIEDEN: Monat
- Zeiteinheit = **1 Monat pro Runde.**
- Jahreszeiten mit Preiseffekt: **später** (erst Grundhandel, dann Saison).

## D – Wirtschaft ✅ ENTSCHIEDEN
- Waren **nicht verderblich** (keine Lagerkosten durch Verderb).
- **Handelsspanne** (Stadt-Marge): **grob 10 %**, im Balancing feinjustieren.
- **Fahrtkosten pro Schiff: proportional zur Entfernung** des Ziels.
- **Versicherung** im MVP: nein (später). Stattdessen Schutz über **Geschütze**
  (siehe E).

## E – Risiko & Ereignisse ✅ ENTSCHIEDEN: im MVP, mit Geld reduzierbar
- Ereignisse sind **wichtig → im MVP dabei** (Sturm, Piraten, Marktereignisse).
- **Entfernung erhöht das Risiko** schlechter Ereignisse (fernere Ziele = mehr
  Gefahr, aber bessere Waren).
- Schlechte Ereignisse lassen sich mit **Geld reduzieren** – der Spieler rüstet
  ein Schiff aus (z. B. **Geschütze** gegen Piraten, bessere Ausrüstung gegen
  Sturm). Höhere Ausrüstung = geringeres Risiko/geringerer Schaden.
- **Härte der Verluste:** meist Teilverluste, Totalverlust selten.

## F – Karte & Wege ✅ ENTSCHIEDEN: Rundenversand ab Lübeck
- **Startpunkt ist immer Lübeck.** Der Spieler schickt in einer Runde seine
  Schiffe zu Zielstädten aus; **am Anfang der nächsten Runde kehren sie nach
  Lübeck zurück** (Rundenreise = genau 1 Runde, unabhängig von der Distanz).
- Die **Entfernung** des Ziels beeinflusst dagegen:
  1. **Menge** der zurückgebrachten Ware (weiter = tendenziell weniger/riskanter),
  2. **Wahrscheinlichkeit schlechter Ereignisse** (weiter = gefährlicher),
  3. **Fahrtkosten** (weiter = teurer).
- **Belohnung:** Die **wertvolleren Waren liegen weiter weg** – Distanz ist der
  zentrale Risiko-/Ertrags-Regler.
- Distanzmatrix ab Lübeck speist diese Formeln (nicht mehr die Reisezeit).

## G – Ziel des Spiels ✅ ENTSCHIEDEN: Sandbox + Rang
- **Sandbox mit Rangaufstieg** (Krämer → Bürgermeister). Kein Zeitlimit,
  kein Zielvermögen als Zwang. **Bankrott = einzige Niederlage** (siehe M).

## H – Ton & Präsentation
- Rein sachlich/tabellarisch oder mit etwas **Atmosphäre** (Meldungen im
  Kontor, Flavour-Texte)? Vorschlag: **schlichte UI + kurze Flavour-Meldungen**.
- Sprache der Oberfläche: **Deutsch** (passend zum Thema).

## I – Handelsmodell ✅ ENTSCHIEDEN: Salz-Tausch + Kontore
- Der Spieler **liefert Salz** (das klassische Lübecker/Lüneburger Exportgut)
  in eine Stadt und **erhält dafür die dort verfügbare lokale Ware** (z. B.
  Pelze in Novgorod, Fisch in Bergen). Salz ist das universelle Tauschgut.
- **Handel nur mit eigenem Kontor:** In einer Stadt kann nur getauscht werden,
  wenn der Spieler dort ein **Kontor** besitzt. Kontore müssen **gebaut/gekauft**
  werden – das erschließt neue (fernere, wertvollere) Märkte.
- Die zurückgebrachten Waren werden **in Lübeck** zu **Geld** gemacht (siehe L).

## J – Kapazitäten ✅ ENTSCHIEDEN
- **Schiff:** fasst **100 Einheiten** Ladung.
- **Kontor:** fasst **1000 Einheiten pro Ware**.
- **Überschuss verfällt:** Bringt eine Lieferung eine Ware über 1000 Einheiten,
  **verfällt der Überschuss am Ende der Runde**. Innerhalb derselben Runde kann
  er aber noch **verkauft** werden (also: erst Rückkehr/Einlagerung, dann
  Verkaufsmöglichkeit, dann am Rundenende Verfall des Rests über 1000).

## K – Start-Ausstattung ✅ ENTSCHIEDEN
- **1 Kontor in Lübeck**
- **3 Schiffe**
- **Startkapital**: genug, um **Salz** zu kaufen **und ein weiteres Kontor**
  (in einer anderen Stadt) zu errichten. (Konkrete Zahl im Balancing.)

## L – Lübecker Börse ✅ ENTSCHIEDEN
Lübeck ist der **zentrale Markt**. Nur hier kann der Spieler:
- **Salz** kaufen und verkaufen,
- **Kontore** kaufen (bauen) und verkaufen (auflösen),
- **Schiffe** kaufen und verkaufen,
- **Schiffsupgrades** (z. B. Geschütze) kaufen und verkaufen,
- **Importware** (die eingetauschten lokalen Waren) verkaufen.

## M – Bankrott / Überziehung ✅ ENTSCHIEDEN
- Der Spieler **darf ins Minus geraten** (Überziehung/Schulden) – nützlich, um
  Gelegenheiten zu nutzen, bevor Ware verkauft ist.
- **Toleranz: bis zu 2 Runden hintereinander im Minus.** Am Ende der **3. Runde
  in Folge** muss das Geld wieder **≥ 0** sein.
- Ist es am Ende der 3. Minus-Runde weiterhin negativ → **Bankrott (Spielende).**
- Sobald das Geld ≥ 0 ist, wird der Minus-Zähler zurückgesetzt.

---

## Zusammengefasster MVP (Stand der Entscheidungen)

> **C#/.NET-Konsolen-App, Deutsch. Sitz in Lübeck, 6–8 Zielstädte, 6–8 Waren.
> Zeit in Monaten. Start: 1 Kontor (Lübeck), 3 Schiffe (je 100 Einheiten),
> Startkapital für Salz + 1 weiteres Kontor.**
>
> **Kernschleife:** In Lübeck Salz kaufen → Schiffe mit Salz zu Städten mit
> eigenem Kontor senden → nächste Runde tauscht das Salz dort gegen die lokale
> Ware, Schiff kehrt mit Ware nach Lübeck zurück → Ware in Lübeck verkaufen →
> Gewinn in mehr Salz, Schiffe und **neue Kontore** (fernere, wertvollere
> Märkte) reinvestieren.
>
> **Lübeck = zentrale Börse:** nur hier Salz/Kontore/Schiffe/Upgrades kaufen &
> verkaufen und Importware zu Geld machen. **Kontor** fasst 1000/Ware
> (Überschuss verfällt am Rundenende, vorher noch verkaufbar). Entfernung regelt
> Warenmenge, Ereignisrisiko und Fahrtkosten; wertvolle Waren liegen weiter weg.
> Handelsspanne ~10 %, Waren nicht verderblich. Ereignisse per Geld/Geschützen
> reduzierbar. Sandbox mit Rangaufstieg; **Überziehung bis 2 Runden erlaubt,
> 3. Minus-Runde in Folge = Bankrott.** Speichern/Laden per JSON.

## Balancing – Erster Entwurf liegt vor ✅

Konkrete Startzahlen sind ausgearbeitet: siehe [09 – Startdaten](09-startdaten.md)
(Tabellen + durchgerechnete Beispielrunde) und die JSON-Stammdaten unter
[`../data/`](../data/). Damit sind Salzpreis, Tauschverhältnisse, Kontor-Baukosten,
Distanzen, Ausrüstung, Startkapital (10.000) und die Ertragskurve festgelegt.

**Noch zu tun (nach erstem Spieltest feinjustieren):**
- Preis-Sättigung in Lübeck (wie stark drücken große Verkaufsmengen den Preis?).
- Regenerationsgeschwindigkeit der Preise über Runden.
- Feintuning der Ereignis-Häufigkeit/-Härte (macht es sich „fair" an?).

