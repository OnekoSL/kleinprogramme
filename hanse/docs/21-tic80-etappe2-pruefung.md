# Hanse TIC-80 Prüfung der Etappe 2

> Historischer Prüfbericht aus der Entwicklung. Die Angaben zu Größe und SHA-256 beziehen sich auf die damaligen Cartridges.

Stand: 07.10.2026. [Umsetzungsplan](20-tic80-etappe2-plan.md), [Bedienung](../Hanse.TIC80/README.md), [spielbares Cartridge](../Hanse.TIC80/dist/hanse-etappe2.tic).

Historischer Bericht: Das Etappe-2-Cartridge ist separat archiviert. Gemeinsame Testprotokolle und Bilder werden inzwischen für Etappe 4 erzeugt; aktuelle Ergebnisse stehen im [Etappe-4-Prüfbericht](23-tic80-etappe4-pruefung.md). Die folgenden Messwerte beschreiben die damalige Abnahme.

## Ergebnis

Der Grundhandel ist spielbar: Kontorbau, Salzfahrten, Rückkehr, Teil- und Sammelverkauf, Monatswechsel, Markt, Lagergrenzen und Bankrott. Tastatur und Maus bedienen dieselben Aktionen; Karte und Aufteilung bleiben erhalten. Die neue Partie besitzt drei Handelsschiffe, 10.000 Mark und das Lübecker Kontor. Beispiele sind aus dem Spielmenü entfernt. Firmenausbau, Verwalter und Verderb sind nicht enthalten.

Der ausgelieferte Lua-Code umfasst **41.594 Byte**, das Cartridge **42.349 Byte**. Die 64-KiB-Codebank wird eingehalten. Der Build überprüft die einzige Codebank bytegenau gegen die zusammengeführte Quelle. SHA256 des Cartridge: `04e30b5de7616bc8297eac58cd2f5a8101c400bcb2c179cfd1291c8611286df7`.

Speicherung: **368 Byte** je Sicherung, zwei Bereiche zu je 512 Byte, je 144 Byte Reserve. Formatversion 1, eigenes `saveid` **`hanse-etappe2-v1`**, Wirtschafts-Fingerabdruck **`1591254363`**. Die Etappe-1-Kennung wird nicht verwendet. Das Etappe-1-Cartridge bleibt unter seinem bisherigen Namen erhalten; BAT/PowerShell starten jetzt `hanse.tic`.

## Vergleichs- und Laufzeitnachweise

| Prüfung | Ergebnis |
|---|---|---|
| Lua 5.3: Speicher, Karte, Eingaben und Wirtschaft | 1.314 Checks bestanden |
| Dieselben Prüfungen in TIC-80 1.3.1 | 1.314 Checks bestanden |
| Original-Hauptcallback mit nativen Zeichen-/Eingabefunktionen | Drei Frames ohne Skriptfehler |
| Start und Ausbauzustand nach Prozessneustart | Zustände identisch |
| Echte ausgesandte Schiffe nach Neustart weiterführen | Ergebnis einschließlich RNG identisch |
| Unterbrochenes Schreiben und erzwungenes Prozessende | Vorherige vollständige Sicherung wiederhergestellt |
| Übersicht | Fünf Neustartprüfungen, elf native Bildschirmbilder |
| Hauptcallback mit echtem Software-Grafikbackend | Exit 0, kein stderr, ohne SDL-Dummy |

Das separate Referenzprogramm kompiliert Engine-Quellen in seinem eigenen Projekt. Verderb wird ausschließlich in den eingelesenen Testobjekten deaktiviert; Personal bleibt unangestellt und der Autosave-Callback schreibt keine Dateien. Weder Windows-Quellen noch ursprüngliche JSON-Daten oder Benutzer-Spielstände werden geändert.

- **280 Preisfälle:** alle 14 Waren, vier Jahreszeiten und fünf Sättigungen einschließlich Preisboden.
- **84 Fahrtfälle:** sieben Ziele, vier Jahreszeiten und drei Salzladungen; Kosten, Ware, Menge, heutiger Verkaufserlös und Risiko stimmen überein.
- **56 Verkaufsfälle:** sämtliche Waren und Jahreszeiten; Erlös entspricht C#, fünf Teilverkäufe entsprechen einem Gesamtverkauf.
- **20 Monatsfälle:** vier Jahreszeiten und fünf feste Seeds, drei laufende Reisen, Lagerüberschuss; Geld, Runde, RNG, Bestand, Besitzwert und Bankrott stimmen überein.
- **Drei erzwungene Ereigniszweige:** Sturm, Piraten und ereignislose Rückkehr; Rückmenge und Zahl der Zufallsziehungen stimmen überein.
- **120 aufeinanderfolgende Monate:** manuelle Fahrt und Verkauf, jährliche Speicher-Rundreisen, keine hängenden Aufträge oder unerwarteten Spielabbrüche.

Zusätzlich geprüft sind doppelte Schiffe, Ziel ohne Kontor, Überladung, Schiff auf See in einer Sammelauswahl, ungültiger Sammelverkauf und Geldüberlauf ohne Teilmutation. Ein Speicherfehler verhindert den Monatswechsel. Beide Bankrottursachen, Rückkehrstopp, Erholung des Minus-Zählers, Jahreswechsel und saisonal unveränderliche Aufträge werden geprüft. UI-Fälle buchen Bau, Fahrt, Monat und Verkauf über Tastatur- und Mausaktionen; Mengenknöpfe, Nullbestände, Berichtsblättern, Ladefehler und neue Seeds sind enthalten.

Die bestehenden Speicherprüfungen decken weiterhin 129 mögliche Schreibunterbrechungen, Generationenüberlauf, CRC-Fehler, unbekannte Versionen, Fingerabdruckfehler, 64-Bit-Grenzen und 16 Schiffe ab. Fortsetzen mit fehlender Sicherung ersetzt keine Partie. Abweichende Datenfingerabdrücke werden zurückgewiesen.

## Visuelle Abnahme

Die Bilder stammen aus VRAM und Palette der tatsächlichen TIC-80-Laufzeit. Start, Fahrt, Verkauf und Bericht zeigen normale Grundhandelzustände. Die bestehenden Flotten-/Lagerbilder verwenden zusätzlich den ausdrücklich diagnostischen 16-Schiffe-Ausbauzustand, der nicht über das Spielmenü erreichbar ist.

![Startmenü](images/tic80/screen-start.png)

![Fahrtvorschau](images/tic80/screen-trip.png)

![Verkauf](images/tic80/screen-sale.png)

![Monatsbericht](images/tic80/screen-report.png)

Weitere Ansichten: [Karte](images/tic80/screen-map.png), [Flotte](images/tic80/screen-fleet.png), [Lager](images/tic80/screen-stock.png), [Hafen](images/tic80/screen-port.png), [Menü](images/tic80/screen-menu.png), [Hilfe](images/tic80/screen-help.png), [64-Bit-Geldgrenze](images/tic80/screen-money.png). Dialogtexte, Mengenknöpfe, Kostenvorschau und Bestätigungen wurden visuell kontrolliert.

Im Hauptbildschirm fragt X jetzt den Monatswechsel an; in Listen führt X zurück und in Dialogen bricht X ab. Die Fußzeile zeigt dort **X Monat**. Sieben zusätzliche Prüfungen sichern Tastatur und Maus, Bestätigung, Abbruch, Berichtsschließen und die Bankrottsperre.

## Grenzen

Automatisierte Ereignisse prüfen die echten UI-Aktionswege; ein freier menschlicher Spieltest mit physischer Tastatur/Maus, Gamepad oder verschiedenen DPI-Einstellungen wurde nicht durchgeführt. Zehn Jahre Simulation und Vergleichsfälle ersetzen keine Beurteilung von Spielspaß oder Balance.

Manuelles Speichern und Autosave verwenden dieselbe Sicherungsfolge. Laden nach Monatsabschluss stellt den Zustand vor dem Abschluss her, sofern danach nicht manuell gespeichert wurde. Die zwei Bereiche schützen gegen die geprüften Unterbrechungen; eine atomare Datei bei Stromausfall oder Datenträgerfehler ist nicht zugesichert.

Der Monatsbericht bleibt im RAM und wird beim Laden/Neustart verworfen. Es gibt noch keine dauerhafte Buchungshistorie, keinen Import alter Spielstände und keinen Firmenausbau. Die drei Startschiffe können nicht durch Käufe erweitert werden; 16 ist weiterhin die geprüfte technische Kapazität, keine endgültige Flottengrenze. Wetter und Preise beruhen auf den bestehenden Daten und werden nicht neu balanciert.

Der vereinbarte Rahmen von **30–45 Stunden**, mit Reserve **38–56 Stunden**, ist eine menschliche Planungsschätzung und keine Laufzeitmessung dieser Umsetzung.
