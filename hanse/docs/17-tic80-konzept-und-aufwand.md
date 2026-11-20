# Hanse auf TIC-80 Konzept und Aufwand

Stand: 07.10.2026. Etappen 1, 2 und 4 sind umgesetzt: [aktueller Prüfbericht](23-tic80-etappe4-pruefung.md).

Hanse erhält eine rundenbasierte TIC-80-Fassung in Lua. Die manuellen Handelsregeln können weitgehend übernommen werden; Oberfläche, Grafik und Speicherung werden neu umgesetzt. Das separate Projekt `Hanse.TIC80` enthält bereits den technischen Prototyp mit Karte, Tastatur- und Mausbedienung und geprüfter Speicherung. Etappe 2 ergänzt den Grundhandel; Etappe 4 ergänzt Firmenausbau, Anlagenverkauf, Manufakturen, Ränge und 32 Schiffe.

Für die gesamte Retro-Fassung sind **108–167 menschliche Arbeitsstunden einschließlich 25 % Reserve** ab Projektstart angesetzt. Dies ist keine gemessene Bearbeitungszeit. Die beschlossene Flottengrenze beträgt 32 Schiffe; Berichtshistorie bleibt gesonderter Zusatzumfang. Alte Windows-Spielstände werden nicht übernommen.

## Festgelegter Umfang ohne Verwalter

Die TIC-80-Fassung erhält auf Wunsch des Nutzers keine Flotten- oder Kontorverwalter. Damit entfallen Anstellung, Entlassung, Gehälter, automatische Dauerfahrten, deren Prioritäten, die automatische Geldreserve sowie Verkaufsregeln mit Mindestpreis und Restbestand. Jede Fahrt und jeder Verkauf wird vom Spieler ausgelöst. Mehrere Schiffe gemeinsam aussenden und mehrere Waren gemeinsam verkaufen bleiben als manuelle Sammelaktionen erhalten.

Der Kontorausbau behält seine wirtschaftlichen Vorteile: Das Heimatkontor erweitert das Lager und schaltet größere Schiffstypen frei; Auslandskontore senken Fahrtkosten und eröffnen auf Stufe 3 die Manufaktur. Personal wird auf keiner Stufe freigeschaltet. Die bestehenden Ausbaupreise bleiben zunächst Ausgangswerte; ihr Nutzen ohne Personal wird im Spieltest erneut beurteilt.

Das Speichern vor dem Monatsabschluss bleibt vorgesehen. Es ist eine technische Sicherung und keine Handelsautomatik. Diese Entscheidung betrifft ausschließlich das TIC-80-Konzept; die vorhandene Windows-Fassung behält ihre Verwalter.

## Festgelegter Umfang ohne Verderb

Auf Wunsch des Nutzers entfallen Verderb, Frische, Lagerwarnungen zum Alter und Lieferposten mit Eingangsmonaten vollständig. Gespeichert wird nur die Menge je Ware. Die Lagergrenzen je Kontorstufe bleiben vorgesehen: 1.000, 1.500 und 2.000 Einheiten je Ware. Überschüsse werden erst beim Monatsabschluss der späteren Handelsfassung begrenzt. Manufakturen bleiben durch Warenmenge, Verkaufspreis und eigenen Markt interessant.

## Ausgangspunkt im vorhandenen Projekt

Maßgeblich sind die [aktuelle Spielanleitung](11-handelshaus.md), die [Manufakturen](13-manufakturen.md), [Kalenderregeln](14-kalender-und-jahreszeiten.md) und [Lagerregeln](15-waren-saison-lager.md). Die Entwürfe 00–09 enthalten ältere Regeln und dienen nicht als Portierungsvorgabe.

| Bereich | Vorhandener Umfang | Umsetzung für TIC-80 |
|---|---|---|
| Wirtschaft | Salzhandel, Einzelpreise, Marktsättigung, Vorschauen | Reine Lua-Funktionen, gleiche Rundungsregeln |
| Handelsnetz | Lübeck und sieben Auslandshäfen, 14 Rückwaren | Alle Häfen und Waren übernehmen |
| Flotte | Drei Schiffstypen, Geschütze, Teil- und Sammelladung | Blätterbare Liste mit Mehrfachmarkierung |
| Kontore | Drei Stufen, Hafenrabatte, sieben Manufakturen | Hafenbezogene Detailseite |
| Kalender | Start März 1400, Mengen-, Preis- und Wettersaisons | Monatswechsel weiterhin nur durch Spieleraktion |
| Lager | Eingangsmonate, ältere Ware zuerst, Verderb und Überlauf | Nur Mengen; Lagergrenzen bleiben, Alter und Verderb entfallen |
| Personal | Zwei Verwalter, Gehälter, Reserve, priorisierte Dauerfahrten, Verkaufsregeln | Entfällt vollständig; Fahrten und Verkäufe werden manuell ausgelöst |
| Fortschritt | Vermögensränge, sofortiger Bankrott, dritte Minusabrechnung | Regelgleiche Bewertung und Sperre bei Bankrott |
| Handelsbuch | Geldbuchungen und bis zu 120 Monatsberichte | Aktueller Bericht; Historienumfang gesondert festlegen |
| Speicherung | Versioniertes JSON, Migration, Autosave mit Sicherung | Eigenes Format; Übernahme alter Stände als Zusatzprojekt |
| Grafik | Große Pergamentkarte und WinForms-Bedienelemente | Neue Pixelkarte und kompakte Menüs |

Die neun Quelldateien der Engine umfassen zusammen rund 1.210 Zeilen C#. Der vorhandene Testläufer umfasst rund 900 Zeilen. Das erleichtert die fachliche Prüfung, ersetzt aber keine Übersetzung der Regeln und Tests. Die WinForms-Oberfläche lässt sich nicht direkt in TIC-80 weiterverwenden.

Quellen im Projekt: [Engine](../Hanse.Engine/GameEngine.cs), [Zustandsmodell](../Hanse.Engine/Models.cs), [Bewertung](../Hanse.Engine/FirmenBewertung.cs), [Lagerhaltung](../Hanse.Engine/Lagerhaltung.cs), [Tests](../Hanse.Tests/Program.cs) und [Spieldaten](../data/README.md).

## Technischer Rahmen

TIC-80 bietet 240 × 136 Pixel, 16 Farben, Tastatur, Maus und Gamepads. Die veröffentlichte Spezifikation nennt 64 KB Code; dieses Konzept plant konservativ mit einer Codebank und ohne notwendige PRO-Funktionen. Die genauen Möglichkeiten der später gewählten Version werden im Prototyp geprüft. [Offizielle Spezifikation und API](https://tic80.com/learn).

Lua ist die vorgeschlagene Sprache. Die Simulation wird ausschließlich bei Spielaktionen geändert. `TIC()` zeichnet die Oberfläche und liest Eingaben; die 60 Aufrufe pro Sekunde lassen keine Spielmonate automatisch verstreichen. [TIC-80 API](https://tic80.com/learn).

Die vorhandenen JSON-Dateien bleiben die Quelle für Balancing. Ein kleiner Erzeugungsschritt übersetzt sie vor dem Packen in Lua-Tabellen. Dadurch bleiben Preise, Saisonfaktoren und Warenkennungen an einer Stelle gepflegt. Ein JSON-Parser im Cartridge ist für das normale Spiel nicht erforderlich.

Vorgeschlagene Struktur:

```text
Hanse.TIC80/
  src/
    main.lua          Start und Eingaben
    state.lua         Initialisierung und Stammdatenzugriff
    economy.lua       Aktionen, Monatsabschluss, Preise und Bewertung
    expansion-ui.lua  Firmen- und Anlagenaktionen
    save.lua          Kodierung und Ladeprüfung
    ui.lua            Seiten und Dialoge
    data.lua          Aus JSON erzeugte Tabellen
  assets/             Karte, Schrift, Symbole und Ton
  tests/              Regeln und Vergleichsfälle
  tools/              Datenübernahme und Cartridge-Erstellung
  dist/hanse.tic       Spielbares Cartridge
  README.md           Start und Bedienung
```

Die Module werden beim Packen zu einem Cartridge zusammengeführt. Das Spiel erhält damit sämtliche notwendigen Daten und Grafiken. Für die freie Ausgabe wird der Import von Code und das Speichern als `.tic` vorgesehen; das Speichern textbasierter Projekte ist laut Dokumentation eine PRO-Funktion. [Konsolenbefehle](https://tic80.com/learn).

## Oberfläche und Bedienung

Die Karte bleibt der Einstieg. Eine feste Kopfzeile zeigt Datum und Bargeld; Vermögen und Rang stehen auf der Firmenübersicht. Eine Fußzeile zeigt passende Tastenhinweise. Im 112 Pixel hohen Inhaltsbereich bleibt links eine 140 Pixel breite Karte sichtbar. Rechts wechseln auf 100 Pixeln Hafendetails und Listen mit sechs Einträgen; Reiter öffnen Hafen, Flotte und Lager. Ein Hafenklick zeigt unmittelbar die Details. Alle Spielaktionen sind mit Tastatur und Maus erreichbar.

| Seite | Inhalt und Aktionen |
|---|---|
| Seekarte | Acht Hafenpunkte, ausgewählter Hafenname, eigene Kontore und aktive Fahrten; Auswahl öffnet Hafendetails |
| Hafen | Grund- und Manufakturware, Kontorstufe, Bauen, Ausbau und Verkauf |
| Flotte | Schiff wählen oder mehrere markieren; Ziel, Ladung, Warenwahl und gemeinsame Kostenvorschau |
| Lager | Ware, Menge, Preis, Verkaufsmenge, Vorschau und Sammelverkauf |
| Firma | Vermögen, Rang, Heimatkontor, Schiffskauf und Ausrüstung |
| Handelsbuch | Kassenänderung, Rücklieferungen und Ereignisse mit Seitenwechsel |
| Spielmenü | Speichern, Laden, neues Spiel und Hilfe |

Grundbedienung über Gamepad-Aktionen: Richtungstasten bewegen die Auswahl; A bestätigt, B geht zurück, X markiert und Y öffnet das Menü. Die Standard-Tastaturbelegung ist Z, X, A und S. Mausklicks bedienen Punkte, Zeilen und Schaltflächen; das Mausrad bewegt Listen. Beide Eingabearten nutzen dieselben Aktionen. Mengenänderung und „Max“ sind umgesetzt; A wechselt in geeigneten Hafen- und Fahrtdialogen die Rückware.

Der Monatsabschluss erhält eine Bestätigung mit ausgesandten und verfügbaren Schiffen sowie verbleibenden Lagerüberschüssen. Er erteilt keine neuen Fahrt- oder Verkaufsaufträge. Danach öffnet sich das Handelsbuch. Teure Käufe und Verkäufe zeigen vorab Betrag und Wirkung. Vorschauen verändern den Spielzustand nicht.

Die bisherige große Kartengrafik eignet sich als geografische Vorlage. Für die kleine Auflösung wird eine vereinfachte Pixelkarte mit wenigen Farbtönen neu gezeichnet. Nur der ausgewählte Hafen benötigt einen vollständigen Namen auf der Karte; eine Hafenliste verhindert Probleme bei eng beieinanderliegenden Punkten. Deutsche Umlaute benötigen eine passende Schrift oder eine festgelegte Umschrift.

Der überarbeitete Prototyp leitet Landflächen und Küsten aus Natural-Earth-Geometrie ab. Hafenpositionen werden aus ungefähren geografischen Stadtkoordinaten auf denselben Ausschnitt projiziert. Dänemark und die skandinavische Halbinsel bilden damit eine nachvollziehbare Ostseeform. Die [Kartengrundlage und Erzeugung](../Hanse.TIC80/assets/map/README.md) sind im Projekt dokumentiert; die Platzaufteilung bleibt erhalten.

## Regeln die bei der Portierung erhalten bleiben sollen

1. Start mit 10.000 Mark, drei Handelsschiffen und dem Lübecker Kontor; erste Runde März 1400.
2. Eine Fahrt benötigt einen Monatswechsel. Salz und Fahrtkosten werden bei Abfahrt gemeinsam bezahlt.
3. Saisonmenge, Rückware und Wetter werden bei Abfahrt festgelegt. Späterer Ausbau verändert die laufende Fahrt nicht.
4. Verkaufserlöse summieren die gerundeten Einzelpreise. Sofort aufeinanderfolgende Teilverkäufe und ein Gesamtverkauf erzielen denselben Erlös.
5. Saisonmenge wird auf die Schiffskapazität begrenzt. Rabatte und Schiffsfaktoren werden vor der abschließenden Rundung angewendet.
6. Ware wird als Gesamtmenge geführt. Verderb, Frische und Lageralter entfallen; Lagerüberschüsse bleiben bis zum folgenden Monatsabschluss verkaufbar.
7. Schulden ab dem Besitzwert führen sofort zum Bankrott; zusätzlich endet die dritte negative Monatsabrechnung das Spiel.

Die Reihenfolge des Monatsabschlusses wird aus der bestehenden [Implementierung](../Hanse.Engine/GameEngine.cs) ohne Personal und Verderb übernommen: Sicherung des Ausgangszustands, Lagerbegrenzung und Bankrottprüfung einschließlich Minus-Zähler; danach neuer Monat, Markterholung, Rückkehr und erneute Bankrottprüfung. Bei einem Bankrott vor dem Monatswechsel beginnen weder ein neuer Monat noch Rücklieferungen. Manuelle Verkäufe und Fahrten sind vor dem Abschluss möglich. Diese Regeln sind in Etappe 2 umgesetzt und gegen die C#-Referenz geprüft.

Für Geldberechnungen werden ganze Mark und ganzzahlige Faktoren mit dokumentierter Rundung verwendet. C# verwendet bei Halbwerten Rundung von null weg. Lua-Gleitkommazahlen und Ganzzahloperationen dürfen hier keine abweichenden Einzelpreise erzeugen. Negative Geldwerte, Überläufe und die xorshift32-Zufallsfolge werden ausdrücklich geprüft.

## Speicherung als wichtigste Vorentscheidung

`pmem` enthält 256 vorzeichenlose 32-Bit-Werte, insgesamt 1.024 Byte. Ein festes `saveid` hält die Zuordnung der Speicherung auch bei geändertem Cartridge-Code stabil. Es macht ein geändertes Datenformat allerdings nicht automatisch kompatibel. [Offizielles pmem-Wiki](https://github.com/nesbox/TIC-80/wiki/pmem).

Das aktuelle Windows-Spiel kann seine Flotte erweitern und speichert einzelne Lagerposten sowie umfangreiche Berichte. Dieser Zustand passt nicht allgemein in 1.024 Byte. Auch zwei vollständige Sicherungen müssen innerhalb des verfügbaren Budgets Platz finden, wenn sie ausschließlich `pmem` verwenden sollen.

| Variante | Vorteil | Einschränkung und Aufwand |
|---|---|---|
| Kompakte Fassung mit `pmem` | Eigenständiges Cartridge mit geprüfter Speicherung | Umgesetzt für 32 Schiffe ohne Lageralter; persistente Berichtshistorie benötigt zusätzlichen Platznachweis |
| Größere Speicherung mit zusätzlicher Host-Anbindung | Mehr Raum für Zustände und Historie | Zusätzliche Umgebung; Speicherung für Windows und Browser getrennt entwickeln und prüfen |
| Übernahme vorhandener JSON-Spielstände | Vorhandene Firmen können weitergespielt werden | Externes Konvertierungswerkzeug und Prüfung jedes übernommenen Zustands; nicht Teil der ersten Fassung |

Etappe 1/2 verwendeten 16 Schiffe und 368 Byte. Etappe 4 verwendet **32 Schiffe und 432 Byte je Sicherung**, zwei Bereiche zu je 512 Byte und je 80 Byte Reserve. Schiffseinträge sind auf zehn Byte verdichtet; laufende Fahrten bleiben vollständig erhalten. Neues `saveid` **hanse-etappe4-v1**, Formatversion 2; frühere Stände werden nicht importiert. [Format und Nachweis](23-tic80-etappe4-pruefung.md).

Personalzustände, Gehälter, Geldreserve, Daueraufträge, Prioritäten und Verkaufsregeln werden nicht gespeichert. Lagerposten entfallen ebenfalls. Der Platznachweis gilt für die vom Prototyp zugelassenen festen Zustände, einschließlich 32 Schiffen und der numerischen Kodierungsgrenzen. Monatsberichte werden zunächst nicht gespeichert. Ein späterer Windows-Konverter müsste Personalzustände und Lageralter ausdrücklich verwerfen und laufende Fahrten gesondert prüfen.

Die eigenständige Cartridge-Fassung hat Vorrang vor einer Host-Anbindung. Die ausdrücklich beschlossene Regelvereinfachung ist das vollständige Streichen von Verderb und Lageralter. Bei Überschreitung numerischer Grenzen wird ein Zustand abgewiesen und nicht abgeschnitten. Größere Flotten und eine persistente Berichtshistorie benötigen vor ihrer Einführung einen neuen Budgetnachweis.

Das Format enthält Kennung, Version, Länge, Generation, CRC32, festgelegte Zahlenbereiche, Stammdatenfingerabdruck und Zufallszustand. Laden ersetzt den laufenden Zustand erst nach erfolgreicher Prüfung. Wiederherstellung nach unterbrochenem Schreiben und Prozessabbruch ist getestet. Die Sicherung vor Monatsabschluss ist angebunden; bei Fehler findet kein Monatswechsel statt. Atomare Dateisicherung bei Stromausfall oder Datenträgerfehler ist nicht zugesichert.

## Etappen und geschätzter Aufwand

Die folgenden Werte sind eigene Planungsschätzungen für eine mit Lua und TIC-80 vertraute Person. Sie umfassen Entwicklung, grundlegende Grafik und technische Prüfung. Sie sind keine gemessenen Bearbeitungszeiten und keine Laufzeitprognose für einen KI-Agenten.

| Etappe | Ergebnis und Abnahmepunkt | Aufwand ohne Reserve |
|---|---|---:|
| 1 Technischer Prototyp | Cartridge, Tastatur und Maus, zwei Sicherungen und Laufzeitprüfung; umgesetzt | 8–12 h |
| 2 Spielbarer Grundhandel | Regeln, Grundoberfläche, Lagergrenzen und Speicheranbindung; umgesetzt | 30–45 h |
| 4 Firmenausbau | Drei Schiffstypen, Geschütze, Kontorstufen, Manufakturen, Anlagenverkauf, Ränge und 32 Schiffe; umgesetzt | 24–36 h |
| 7 Vergleich und Spieltest | Vertiefte Langzeitläufe, menschliche Bedien-/Balanceprüfung und Fehlerkorrekturen | 12–20 h |
| 8 Auslieferung | Pixelgrafik abschließen, dezente Töne, Hilfe und reproduzierbar gepacktes Cartridge | 12–20 h |
| **Summe** | Angepasste Retro-Fassung ohne Verwalter und Verderb | **86–133 h** |
| **Mit 25 % Reserve** | Planungsrahmen ab Projektstart | **108–167 h** |

Die ursprünglichen Etappen 3 (Grundoberfläche), 5 (Lagerbegrenzung) und 6 (Grundspeicherung) sind mit Etappe 1/2 abgedeckt und werden nicht erneut addiert. Weiterer Ausbau der Oberfläche oder Speicherung wird erst bei konkreten zusätzlichen Anforderungen angesetzt. Die Etappenkennungen 4, 7 und 8 bleiben für den weiteren ursprünglichen Umfang erhalten.

Bei acht Arbeitsstunden pro Tag ergeben sich rund **14–21 Arbeitstage** für den gesamten Planungsrahmen einschließlich Reserve. Kalenderdauer hängt von verfügbarer Zeit und Rückmeldungen ab. Alle Werte sind menschliche Planungsschätzungen und keine Messung der automatisierten Bearbeitungszeit. [Etappe-2-Plan](20-tic80-etappe2-plan.md), [Prüfbericht](21-tic80-etappe2-pruefung.md).

Zwischenziel erreicht: **manueller Handel mit Firmenausbau und 32 Schiffen**. Etappe 4 ist mit **24–36 Stunden ohne Reserve bzw. 30–45 Stunden mit Reserve** als menschlicher Planungsrahmen angesetzt. Die Verdichtung des Speicherformats und Sammelaktionen sind darin enthalten und werden später nicht erneut addiert. [Etappe-4-Plan](22-tic80-etappe4-plan.md), [Prüfbericht](23-tic80-etappe4-pruefung.md).

Host-Speicherung, Import alter Spielstände, persistente Berichtshistorie, aufwendige Musik und neue Spielregeln bleiben Zusatzumfang.

## Prüfung und Risiken

Die bestehende C#-Engine dient mit deaktivierten Verwaltern und unter Beachtung des entfallenden Verderbs als Referenz für die spätere Handelswirtschaft. Verglichen werden Geld, Waren, Sättigung, Kontorstufen, Fahrten und Zufallsfolge. Personal-, Automatik- und Verderbtests gehören nicht zum Zielumfang. Der Datengenerator übernimmt die sieben Warenpaare und Saisonfaktoren; Personal- und Verderbdaten werden ausgeschlossen.

Besonders wichtig sind Sammelaktionen ohne Teilbuchung bei ungültigem Auftrag, Kapazitätsgrenzen bei saisonalem Mehrangebot, Teilverkauf gegen Gesamtverkauf, Rundungsgrenzen, beide Bankrottursachen sowie Speichern mitten in einer Reise. Der Monatsabschluss darf keine zusätzlichen Fahrten oder Verkäufe auslösen. Langzeitläufe prüfen Listen, Zahlenbereiche und Speichergrenzen.

Im gewählten TIC-80 werden alle Seiten mit Tastatur und gegebenenfalls Maus gespielt. Ein freier Spieltest muss außerdem Lesbarkeit, Anzahl der Bedienschritte und Langzeitbalance beurteilen. Erfolgreiche Regeltests allein belegen diese Punkte nicht.

| Risiko | Konsequenz | Maßnahme |
|---|---|---|
| Speicher reicht nicht | Vollständiges Fortsetzen ist unmöglich | Budget zuerst nachweisen; Umfang oder Speicherweg festlegen |
| Oberfläche wird zu dicht | Wichtige Mengen und Voraussetzungen sind schwer lesbar | Früher Prototyp mit realen Waren- und Hafennamen |
| Rundung oder Zufall weicht ab | Wirtschaft und Reiseereignisse unterscheiden sich | Deterministische Vergleichsfälle gegen die C#-Engine |
| Code überschreitet Budget | Cartridge lässt sich im geplanten Rahmen nicht packen | Codegröße je Etappe prüfen; Daten und UI kompakt halten |
| Unbegrenzte Listen | Speicherverbrauch und Bedienaufwand wachsen | Grenzwerte und Verhalten vor ihrer Einführung festlegen |

## Nächste Etappen

Etappen 1, 2 und 4 sind umgesetzt. Als nächste Schritte bleiben die vertieften menschlichen Spiel- und Balanceprüfungen aus Etappe 7 sowie Grafik, Ton und abschließende Auslieferung aus Etappe 8. Die derzeitige Fassung ist eigenständig spielbar; Verwalter, Handelsautomatik und Verderb bleiben ausgeschlossen.

Die portable TIC-80-Laufzeit 1.3.1 ist festgelegt. C#-Spielquellen und vorhandene Windows-Spielstände bleiben unverändert. Der Prüfbericht trennt automatisierte Softwareprüfungen und visuelle Kontrolle von einem freien menschlichen Spieltest.
