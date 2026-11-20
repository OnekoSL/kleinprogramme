# Waren, Jahreszeiten und Lagerhaltung

Stand: 10.09.2026. Implementiert; die Faktoren und Verlustmengen sind erste Balancingwerte.

## Handelsjahr je Ware

| Ware | Reichlich verfügbar | Besonders teuer | Haltbarkeit im Spiel |
|---|---|---|---|
| Malz | Herbst | Frühling | Langsam verderblich |
| Bier | Herbst | Sommer | Haltbar |
| Getreide | Herbst | – | Langsam verderblich |
| Mehl | Herbst | Winter | Langsam verderblich |
| Eisen | Sommer | Winter | Haltbar |
| Werkzeuge | Sommer | Winter | Haltbar |
| Fisch | Winter | Frühling | Schnell verderblich |
| Stockfisch | Winter | Frühling | Haltbar |
| Tuch | Frühling | Sommer | Haltbar |
| Gewänder | Sommer | Herbst | Haltbar |
| Wachs | Sommer | – | Haltbar |
| Kerzen | Sommer | Winter | Haltbar |
| Felle | Winter | Frühling | Langsam verderblich |
| Pelzmäntel | Frühling | Winter | Haltbar |

Felle ersetzen die sichtbare Bezeichnung Pelze. Die gespeicherte Kennung `pelze` bleibt erhalten; vorhandene Lagerbestände und Regeln gelten weiter. `fisch` bezeichnet weiterhin Stockfisch, `rohfisch` den frischen Fisch.

Grundware und Manufakturware haben eigene Jahreszeiten. Im Winter sind beispielsweise Felle reichlicher verfügbar, Pelzmäntel dagegen im Frühling. Es gibt keine zusätzliche Verarbeitung im Lübecker Lager.

## Angebot und Nachfrage

Reichliches Angebot erhöht die Rückmenge bei gleicher Salzladung grundsätzlich um 25 %. Fisch und Stockfisch behalten ihren Winterzuschlag von 15 %. Im Sommer gibt es 25 % weniger Felle und 15 % weniger Fisch und Stockfisch. Ohne Eintrag gilt die gewöhnliche Menge. Die gesamte Rückmenge wird einmal gerundet und bleibt auf die Schiffskapazität begrenzt; kleinere Salzladungen können ein reichliches Angebot deshalb besser nutzen.

In der teuren Jahreszeit beträgt der Preisaufschlag 25 %. Andere Jahreszeiten haben keinen Preisaufschlag. Jede Einheit wird aus Basispreis × Saisonfaktor × Sättigungsfaktor berechnet und erst danach auf ganze Mark gerundet. Der Gesamterlös summiert diese Einzelpreise. Geteilte Verkäufe und Sammelverkäufe erzielen denselben Erlös, solange dazwischen kein Monatswechsel oder anderer Verkauf stattfindet.

Die Saisonpreise gelten für manuelle Verkäufe, Verkaufsregeln und Waren-/Unternehmenswert gleichermaßen. Beim Jahreszeitenwechsel wird die Schuldengrenze nach den Rücklieferungen erneut geprüft. Die Fahrtvorschau bleibt eine grobe Einschätzung anhand des heutigen Markts und möglicher Reiseverluste. Ein späterer Verkauf kann anders ausfallen.

## Frische und Verderb

Fisch bleibt zunächst einen vollen Lagermonat ohne Verderb; Malz, Getreide, Mehl und Felle drei. Danach gehen bei jedem Monatsabschluss 25 % des verbliebenen alten Fischs beziehungsweise 10 % der langsam verderblichen Bestände verloren, auf ganze Einheiten aufgerundet. Alle anderen Waren bleiben dauerhaft lagerfähig.

Beispiel: Fisch trifft im April ein. Am Aprilabschluss verdirbt nichts. Im Mai zeigt das Lager **„Bald verkaufen“**; erst am Maiabschluss geht ein Teil verloren. Im April eingetroffene Felle bleiben bis einschließlich Juniabschluss unbeschädigt und erhalten im Juli die Warnung.

- Lieferungen speichern ihren Eingangsmonat. Neue Ware verjüngt ältere Bestände nicht.
- Lieferungen derselben Ware aus demselben Monat bilden einen gemeinsamen Lagerposten, unabhängig von der Zahl der Schiffe.
- Manuelle und automatische Verkäufe entnehmen zuerst die älteste Ware.
- Ein bezahlter Kontorverwalter verkauft vor dem Verderb. Sein Restbestand ist eine Verkaufsgrenze und verhindert keine Lagerverluste.
- Anschließend verderben alte Bestände, verbleibende Überschüsse werden begrenzt und die Bankrottregel wird geprüft. Neue Rücklieferungen kommen erst danach ins Lager und bleiben bis zum nächsten Monatsabschluss verkaufbar.
- Im Handelsbuch steht beispielsweise **„Lübeck: 22 Fisch im Lager verdorben.“** Die Lageransicht zeigt **„Frisch“**, **„Bald verkaufen“** oder **„Haltbar“**.

![Lagerwarnung bei 1024 × 700](images/lagerwarnung-1024.png)

## Spielstände und Konfiguration

Spielstände verwenden **Version 5**. Sie speichern Lagerposten samt Eingangsmonat und Menge. Laden setzt das Alter nicht zurück; Zufallszustand und laufende Reisen bleiben erhalten. Versionen 1–4 werden übernommen. Vorhandene verderbliche Ware beginnt bei dieser einmaligen Übernahme frisch, weil frühere Spielstände kein Lageralter enthielten. Fehlerhafte Mengen, fehlende oder doppelte Lagerposten und Eingänge aus der Zukunft werden abgewiesen, ohne die laufende Partie zu ersetzen.

[Kalenderdaten](../data/kalender.json) enthalten `Warenfaktoren` und `Preisfaktoren` je Jahreszeit und Ware. [Warendaten](../data/waren.json) enthalten `verderblich`, `frische_monate` und `verderb_anteil`. UI und Konsole verwenden gemeinsame Engine-Regeln. [Prüfprotokoll](12-pruefprotokoll.md).
