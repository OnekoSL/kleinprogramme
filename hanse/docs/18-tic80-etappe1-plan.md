# Hanse TIC-80 Umsetzungsplan für Etappe 1

Stand: 07.10.2026. Etappe 1 ist umgesetzt. Dieser Plan hält den vereinbarten Umfang fest; Ergebnisse und Prüfgrenzen stehen im [Prüfbericht](19-tic80-etappe1-pruefung.md). [Gesamtkonzept](17-tic80-konzept-und-aufwand.md), [Startanleitung](../Hanse.TIC80/README.md).

## Ziel und festgelegter Umfang

Ein eigenständiges Cartridge demonstriert Karte, Tastatur- und Mausbedienung sowie Speicherung von Beispielzuständen. Acht Häfen, 14 Waren und höchstens 16 Schiffe sind enthalten. Die 16 Schiffe sind die Kapazität des Prototyps, kein bereits festgelegtes Flottenlimit für das fertige Spiel.

Festgelegt sind die freie portable TIC-80-Version 1.3.1, Lua und ein separates Projekt `Hanse.TIC80`. Verwalter, Gehälter, Handelsautomatik, Verderb, Frische und Lageralter entfallen vollständig. Warenmengen und Lagergrenzen bleiben Bestandteil des Zielspiels. Die vorhandene Windows-Fassung und ihre Spielstände werden nicht verändert.

Der Prototyp verwendet feste Start- und Ausbauzustände. Echte Käufe, Verkäufe und Monatsabrechnungen folgen in Etappe 2. Die Karte ist schematisch, sichtbare Texte verwenden zunächst Umschriften wie `Luebeck`. Endgültige Pixelgrafik, Musik, Browser-Auslieferung, Gamepad-Hardwareprüfung und Übernahme alter Windows-Spielstände gehören nicht zur Etappe.

Die Kartenüberarbeitung verwendet geografische Landpolygone aus Natural Earth mit gefüllten Landflächen und Küstenrändern. Hafenpunkte folgen derselben Projektion. Der Ausschnitt umfasst Nord- und Ostsee einschließlich aller acht Städte; die Quelle wird projektlokal mitgeliefert. [Kartengrundlage](../Hanse.TIC80/assets/map/README.md). Historische Küsten und ausgearbeitete Seewege gehören weiterhin nicht zum Prototyp.

## Arbeitspakete und Aufwand

| Paket | Ergebnis | Planung ohne Reserve |
|---|---|---:|
| Umgebung und Packweg | Portable Zielversion, JSON-Übernahme, reproduzierbarer Codeimport und Cartridge | 1,5–2,5 h |
| Oberfläche | Acht Häfen, Hafendetails, Flotte, Lager, Menü, Hilfe; gemeinsame Maus- und Tastaturaktionen | 2–3 h |
| Speicherung | Fester Zustand, zwei Bereiche, Prüfsummen, Zahlenbereiche und Fehlerbehandlung | 2,5–3,5 h |
| Prüfung und Dokumentation | Native Laufzeit, Neustarts, Abbruch, Screenshots, Anleitung und Prüfbericht | 2–3 h |
| **Summe** | Technischer Prototyp | **8–12 h** |

Mit Reserve sind **10–15 Stunden** angesetzt. Dies ersetzt den ursprünglichen Rahmen von 6–10 Stunden, weil Mausbedienung und zwei Sicherungen zum Umfang hinzugekommen sind. Die Werte sind menschliche Planungsschätzungen, keine Messung der automatisierten Bearbeitungszeit.

## Oberfläche und Bedienung

Kopfzeile und Fußzeile belegen jeweils zwölf Pixel. Der Inhalt liegt bei y = 12–123. Links bleiben 140 Pixel Seekarte sichtbar; rechts wechseln auf 100 Pixeln Hafendetails, Flotte, Lager, Menü und Hilfe. Die Reiter Hafen, Flotte und Lager wechseln den rechten Bereich. Listen zeigen sechs Zeilen, eine eindeutig hervorgehobene Auswahl und davon getrennte Markierungen; die Einzelheiten zur Auswahl stehen darunter.

| Ansicht | Verhalten |
|---|---|
| Seekarte | Acht anklickbare Hafenpunkte, feste Auswahlreihenfolge mit Pfeiltasten, ausgewählter Name; Auswahl zeigt rechts unmittelbar die Hafendetails |
| Hafen | Grund- und Manufakturware, Kontorstufe und Beispielkosten; Heimatlager zeigt Kapazität |
| Flotte | Blätterbare Liste mit Status und Mehrfachmarkierung; bis zu 16 Schiffe |
| Lager | Alle 14 Waren über mehrere Listenausschnitte, Menge und Beispielpreis; keine Frischeangaben |
| Menü | Ansicht wechseln, Start- oder Ausbaubeispiel, Speichern, Laden und Hilfe |

Die logischen Gamepad-Aktionen A, B, X und Y entsprechen bei Standardbelegung Z, X, A und S auf der Tastatur: bestätigen, zurück, markieren und Menü. Richtungstasten dürfen kontrolliert wiederholen; Bestätigung und Markieren reagieren nur auf den Beginn eines Tastendrucks.

Ein Mausklick wählt Hafenpunkte und Zeilen. Checkboxen ändern Markierungen. Sichtbare Schaltflächen öffnen Seiten, gehen zurück, markieren und blättern. Das Mausrad bewegt Listen. Tastatur und Maus benutzen dieselben Aktionen und denselben Auswahlzustand. Ein gehaltener Mausbutton erzeugt keine mehrfachen Bestätigungen.

Markierungen bleiben beim Scrollen und Seitenwechsel erhalten, sind aber nicht Teil des Spielstands. Ein geladenes oder neues Beispiel setzt den Oberflächenzustand zurück. Handelsaktionen zeigen ausschließlich „Ab Etappe 2 verfügbar“. Große Bargeldwerte werden in der Kopfzeile gekürzt; ein Klick zeigt den vollständigen Wert im Dialog.

## Zustand und Speicherformat

Gespeichert werden Bargeld, Kalender, Minus-Zähler, Bankrottstatus, Zufallszustand, nächste Schiffskennung, Kontorstufen, Warenmengen, Marktsättigung und vollständige Schiffseinträge einschließlich Fahrten. Oberflächenauswahl, Markierungen und Monatsberichte werden nicht persistiert.

Die internen Schnittstellen sind `SAVE.encode(state, generation)`, `SAVE.decode(bytes)`, `SAVE.save(state)` und `SAVE.load()`. Formatprüfung erfolgt vor dem Schreiben und erneut beim Dekodieren. Ein fehlgeschlagenes Laden ersetzt den laufenden Zustand nicht.

| Bestandteil je Sicherung | Byte |
|---|---:|
| Kennung, Version, Länge, Generation und CRC32 | 16 |
| Globale Zustandswerte und Stammdatenfingerabdruck | 32 |
| Acht Kontorstufen | 8 |
| 14 Marktsättigungen | 28 |
| 14 Warenmengen | 28 |
| 16 Schiffseinträge mit je 16 Byte | 256 |
| **Formatgröße** | **368** |
| **Reserve im 512-Byte-Bereich** | **144** |

Die ursprüngliche Summenangabe von 468 Byte war ein Rechenfehler und wurde bei der Implementierung korrigiert. Der feste Bedarf ohne Lagerposten gilt auch für lange Spielzeiten innerhalb der zulässigen Zahlenbereiche. Das Format verwendet Little Endian und Version 1; Geld ist vorzeichenbehaftet mit 64 Bit, Mengen und Sättigungen verwenden 16 Bit.

Schiffe behalten stabile Kennungen, Typ, Geschütze, Status, Ziel, Salzmenge, Rückware, Rückmenge und Abfahrtsjahreszeit. Wetter wird aus der gespeicherten Jahreszeit und den zum Speicherformat gehörenden Daten rekonstruiert. Ein Datenfingerabdruck verhindert, dass geänderte Stammdaten einen alten Zustand unbemerkt verändern.

Zwei Bereiche mit jeweils 512 Byte werden abwechselnd beschrieben. Vor dem Schreiben wird der ältere Bereich ungültig markiert; die gültige Kennung wird erst nach den Daten gesetzt. Laden prüft beide Bereiche und wählt die neueste gültige Generation, einschließlich Generationsüberlauf. Bei beschädigter neuer Sicherung wird die vorherige verwendet. Ungültige Werte und überschrittene Kapazität werden vor jeder Mutation abgewiesen.

Das eigene `saveid` ist `hanse-etappe1-v1`. Start und Tests verwenden getrennte TIC-Dateisystemordner. Speicherstände des Prototyps werden nicht mit Windows-Hanse oder einem späteren finalen Format vermischt. Die ursprünglichen JSON-Dateien liefern Hafen-, Waren-, Saison-, Schiffs- und Lagerdaten; Personaldaten und Verderbeinstellungen werden nicht übernommen.

## Abnahmekriterien

- Das freie TIC-80-Cartridge lässt sich reproduzierbar packen und startet ohne Skriptfehler.
- Alle acht Häfen, 16 Schiffseinträge und 14 Waren sind mit Tastatur und Maus erreichbar.
- Auswahl, Markierungen, Mausrad und einmalige Bestätigungen funktionieren; Seitenwechsel verlieren keine Markierungen.
- Karte, Details, Listen, Menü und Hilfe sind bei 240 × 136 Pixeln lesbar; Text und große Zahlen überlappen keine Bedienelemente.
- Start- und Ausbauzustand lassen sich speichern und nach vollständig beendetem Prozess identisch wiederherstellen.
- Negatives Bargeld, laufende Fahrten, Zahlenobergrenzen und Zufallszustand überstehen Kodierung und Dekodierung.
- Unbekannte Version, falsche Prüfsumme, andere Stammdaten und ungültige Kennungen werden abgewiesen, ohne den laufenden Zustand zu ersetzen.
- Jeder mögliche unterbrochene Schreibschritt wird simuliert; zusätzlich wird ein eigener TIC-Prozess nach teilweisem Schreiben erzwungen beendet und anschließend die vorige gültige Sicherung geladen.
- Formatgröße, Codegröße, tatsächliche Laufzeit, Screenshots und Grenzen werden im Prüfbericht festgehalten.

Die Wiederherstellung nach Prozessabbruch wird getestet; Stromausfall- und Datenträgersicherheit werden nicht zugesichert. Ein freier menschlicher Spieltest und Hardwarebedienung sind von automatisierten Eingabeereignissen zu unterscheiden.

## Lieferung und Übergang

Geliefert werden Lua-Quellen, Datengenerator, Pack- und Startskript, das Cartridge `Hanse.TIC80/dist/hanse-prototyp.tic`, Prüffälle und der [Prüfbericht](19-tic80-etappe1-pruefung.md) mit Bildschirmbildern. Diagnose-Cartridges sind getrennt von der Startanwendung.

Etappe 2 portiert anschließend die manuelle Handelswirtschaft. Die hier dokumentierten Regeln ohne Verwalter und Verderb bleiben deren Grundlage. Eine größere Flotte oder persistente Berichtshistorie erfordern vor ihrer Einführung einen neuen Budgetnachweis.
