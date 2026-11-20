# Hanse TIC-80 Prüfung der Etappe 1

> Historischer Prüfbericht aus der Entwicklung. Die Angaben zu Größe und SHA-256 beziehen sich auf die damaligen Cartridges.

Stand: 07.10.2026. Etappe 1 ist als technischer Bedien- und Speicherprototyp umgesetzt. [Start und Anleitung](../Hanse.TIC80/README.md), [Cartridge](../Hanse.TIC80/dist/hanse-prototyp.tic).

Historischer Bericht: Das Etappe-1-Cartridge bleibt erhalten. Gemeinsame Testprotokolle und Bildschirmbilder werden inzwischen mit Etappe 4 erzeugt; aktuelle Ergebnisse und Bedienung stehen im [Etappe-4-Prüfbericht](23-tic80-etappe4-pruefung.md). Die nachfolgenden Etappe-1-Zahlen beschreiben den damaligen Abnahmestand.

## Ergebnis

- Freie portable TIC-80-Laufzeit **1.3.1 (62c24e5)**; Codeimport und `.tic`-Packen erfolgreich.
- Links eine dauerhaft sichtbare Karte mit acht auswählbaren Häfen; rechts direkt angezeigte Hafendetails, Flotte und Lager mit je sechs sichtbaren Listeneinträgen sowie Menü und Hilfe. Reiter wechseln den rechten Bereich.
- Gemeinsame Aktionen für Tastatur und Maus; Mehrfachmarkierungen bleiben bei Scrollen und Seitenwechsel erhalten.
- Speichern und Laden von Zuständen mit höchstens 16 Schiffen, 14 Waren, laufenden Fahrten, Kontoren, Marktsättigung, Bargeld und Zufallszustand.
- Keine Verwalter, Gehälter oder Handelsautomatik; kein Verderb, keine Frische und kein Lageralter.
- Handelsaktionen zeigen ausschließlich „Ab Etappe 2 verfügbar“. Keine echten Käufe, Verkäufe oder Monatsabrechnungen.

Die vorhandene C#-Anwendung und ihre Spielstände wurden nicht geändert. Ein .NET-Build gehört nicht zu dieser Prüfung.

Der ausgelieferte Code umfasst **26.953 Byte**, das Cartridge **27.708 Byte**. Der Packvorgang prüft, dass die einzige Codebank bytegenau mit der zusammengeführten Quelle übereinstimmt. Cartridge-SHA256: `0fe187b9739793531c7395b14a15c19148298a9530b4325c007b2561758c3ecd`.

## Speicherformat und Budget

Die tatsächliche feste Formatgröße beträgt **368 Byte je Sicherung**. Die Zahl 468 im Umsetzungsplan war ein Rechenfehler: `16 + 32 + 8 + 28 + 28 + 256 = 368`. Zwei 512-Byte-Bereiche nutzen zusammen 736 Byte für gültige Daten; insgesamt bleiben 288 Byte Reserve, je Bereich 144.

Das Format enthält vollständige 16-Byte-Schiffseinträge, ganzzahliges 64-Bit-Bargeld, 16-Bit-Warenmengen und einen Stammdatenfingerabdruck. Reservierte Bytes werden geprüft beziehungsweise beim Schreiben gelöscht. Version, Länge, Generation und Nutzdaten sind durch CRC32 geschützt. Der neueste gültige Speicherbereich wird mit einem Vergleich ausgewählt, der auch den Überlauf der Generationsnummer berücksichtigt.

Da keine Lagerposten mehr existieren, wächst das Format nicht mit der Zahl vergangener Lieferungen. Der Speicherbedarf ist für sämtliche vom Prototyp zugelassenen Zustände fest. Ein allgemeines Flottenlimit für das fertige Spiel ist damit noch nicht beschlossen.

## Durchgeführte Prüfungen

| Prüfung | Ergebnis |
|---|---|---|
| Lua 5.3, Modul- und Eingabeprüfungen | 508 Checks bestanden |
| Dieselben Fälle in TIC-80 | 508 Checks bestanden |
| Unveränderter Hauptcallback mit nativen Eingabe- und Zeichenfunktionen | Drei Frames ohne Skriptfehler |
| Startzustand nach vollständigem Prozessneustart | Fachlich identisch |
| Ausgebauter Zustand mit 16 Schiffen nach Neustart | Fachlich identisch |
| Unvollständig geschriebener Bereich | Vorherige Sicherung geladen |
| Erzwungenes Beenden des eigenen TIC-Prozesses nach beobachtetem teilweisem Schreiben | Vorheriger vollständiger Ausbauzustand geladen |
| Speichergröße und Laufzeitübersicht | Budget eingehalten |

Die Tests decken Kodierung und Dekodierung, beide gültigen Bereiche, Prüfsummenfehler, leeren Speicher, unbekannte Version, abweichende Stammdaten, Zahlenobergrenzen, negatives Bargeld einschließlich des kleinsten 64-Bit-Werts, doppelte Kennungen und ungültige Fahrtzustände ab. Bei fehlerhaftem Zustand bleibt der Speicher unverändert.

Zusätzlich werden alle **129 Schreibpositionen** eines Speichervorgangs untersucht: Ein simuliertes Abbrechen vor jedem einzelnen Schreibschritt muss die vorherige Sicherung erhalten. Der vollständig beendete Schreibvorgang erhält eine neue Generation. Der echte Prozessabbruch ergänzt diese Modulprüfung; er ist kein Stromausfalltest.

Bei der Oberfläche erreichen automatisierte Eingabeereignisse jeden Hafen, alle 16 Flotteneinträge und alle 14 Waren mit Tastatur- beziehungsweise Mausaktionen. Mausrad, Checkboxen, Seitenwechsel, Dialoge und Ladefehler werden geprüft. Ein gehaltenes Mausbutton-Signal löst keine wiederholte Markierung aus. Für die Richtungstasten ist Wiederholung aktiviert, für Bestätigung und Markieren nicht. Das fehlgeschlagene Laden ersetzt den laufenden Zustand nicht.

## Visuelle Prüfung

Die folgenden PNGs werden aus VRAM und Palette der echten TIC-80-Laufzeit rekonstruiert; sie zeigen die native Auflösung 240 × 136. Die Aufteilung verwendet links 140 Pixel für die Karte und rechts 100 Pixel für Details und Bedienung. Hafenpunkte bleiben auch aus Listen heraus anklickbar; bei benachbarten Punkten wählt die Trefferprüfung den nächstgelegenen Hafen. Reiter und dieses Auswahlverhalten sind automatisiert geprüft. Die großen alten Kartengrafiken sind im Cartridge nicht eingebunden.

Die überarbeitete Karte verwendet Natural-Earth-Landpolygone einschließlich größerer Inseln, verkleinert auf 139 × 112 Pixel. Sie nutzt nun die volle linke Inhaltshöhe zwischen Kopf- und Fußzeile; die Kartenüberschrift und der doppelte Hafenname unten entfallen. Der südliche Rand des geografischen Ausschnitts wurde geringfügig erweitert, damit Brügge samt Auswahlring sichtbar bleibt. Auch die Klickprüfung umfasst die neue volle Höhe. Die geografische Grundlage, Archivprüfsumme und reproduzierbare Erzeugung stehen in der [Quellennotiz](../Hanse.TIC80/assets/map/README.md). Gefüllte Landflächen und helle Küstenränder machen Dänemark, Südskandinavien und die Ostsee erkennbar. Ungefähre Stadtkoordinaten bestimmen die Hafenpunkte. Gerade Beispielverbindungen entfallen, weil sie keine ausgearbeiteten Seewege darstellten.

27 zusätzliche Prüfungen sichern die Kartenhöhe, die Nutzung der vollen Inhaltshöhe, Land- und Wasserpunkte in Jütland, Schweden, Deutschland, Nordsee, Ostsee, Skagerrak und Finnischem Meerbusen sowie Lage, Eindeutigkeit und Erreichbarkeit aller Hafenpunkte. Kartendaten gehören nicht zum Spielstandsformat; dessen Stammdatenfingerabdruck bleibt `2582231171`. Die Wiederherstellungstests wurden mit der neuen Oberfläche erneut bestanden. Die Karte stellt heutige, auf Pixelauflösung vereinfachte Küsten dar; historische Wasserwege nach Brügge und Nowgorod sind noch nicht eingezeichnet.

![Seekarte](images/tic80/screen-map.png)

![Flotte mit letztem markiertem Schiff](images/tic80/screen-fleet.png)

![Lager mit letzter markierter Ware](images/tic80/screen-stock.png)

Weitere geprüfte Ansichten: [Hafendetails](images/tic80/screen-port.png), [Menü](images/tic80/screen-menu.png), [Hilfe](images/tic80/screen-help.png) und [extrem negativer Geldbetrag](images/tic80/screen-money.png).

Kontrast, ausgewählte Zeile, Markierungen, sichtbarer Listenstand und Bedienknöpfe wurden visuell geprüft. Die Gewässerbeschriftungen Nordsee und Ostsee wurden auf Wunsch entfernt; das Cartridge wurde anschließend erneut gepackt und die Bildschirmbilder in TIC-80 erzeugt. Lange Zahlen werden in der Kopfzeile gekürzt; ein Klick auf den Geldbereich zeigt den vollständigen Betrag. Die angezeigten Preise sind Beispiele aus Saison- und Marktdaten, keine geprüfte Handelsabrechnung.

## Grenzen und Übergang zu Etappe 2

### Korrektur des Windows Grafikstarts

Der zuerst ausgelieferte Startweg stuerzte in der vorhandenen VirtualBox-Grafikumgebung mit `0xc0000005` beziehungsweise `-1073741819` ab. Der Fehler wurde auch ohne Hanse-Cartridge reproduziert; stderr enthielt `glDeleteFramebuffersNOOP: Unsupported operation`. Die vorherigen nativen Laufzeittests hatten `SDL_VIDEODRIVER=dummy` verwendet und diesen realen Grafikstart deshalb nicht abgedeckt.

BAT- und PowerShell-Start verwenden jetzt `--soft`. Der Vergleichstest endet mit dem normalen Renderer im Absturz und mit Software-Rendering fehlerfrei. Anschliessend wurde der Prototyp-Hauptcallback ueber drei Frames mit dem echten Software-Grafikbackend ohne SDL-Dummy-Treiber ausgefuehrt: Exit-Code 0, keine stderr-Meldung. . Die [offizielle Startoption](https://tic80.com/learn) bezeichnet `--soft` als Software-Rendering.

Automatisierte Ereignisse prüfen die tatsächlichen UI-Aktionswege und Trefferflächen. Ein freier menschlicher Spieltest mit physischer Tastatur und Maus, unterschiedliche DPI-Einstellungen und Gamepad-Hardware wurden nicht durchgeführt. Der nativen Laufzeitprüfung wird kein Hardwaretest gleichgesetzt.

Die Laufzeit persistiert den gesamten `pmem`-Bereich selbst. Die zwei Sicherungen schützen gegen die getesteten unvollständigen Bereiche; sie garantieren keine atomare Dateisicherung bei Stromausfall oder Dateisystemfehler. Speichern und Lesen in RAM allein können einen späteren Datenträgerfehler nicht erkennen.

Kein Import alter Windows-Spielstände, kein langfristiges Handelsbuch, keine endgültige Pixelgrafik und kein Handelsbalancing. Der nächste Schritt ist die Portierung der manuellen Handelsregeln einschließlich Kontorbau, Fahrtvorschau, Salzversand, Rückkehr, Verkauf, Lagerbegrenzung und Bankrottprüfung. Verderb und Personal bleiben dabei ausgeschlossen.

Die Schätzung für Etappe 1 von **8–12 Stunden ohne Reserve, 10–15 Stunden mit Reserve** bleibt eine menschliche Planungsschätzung. Sie ist kein gemessener Zeitaufwand dieser automatisierten Umsetzung.
