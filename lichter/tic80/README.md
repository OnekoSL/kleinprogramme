# Lichter für TIC-80

[TIC-80 1.3.1](https://github.com/nesbox/TIC-80/releases/tag/v1.3.1) herunterladen und die fertige Cartridge [lichter.tic](carts/lichter.tic) in das TIC-80-Fenster ziehen. An der TIC-80-Konsole `run` eingeben. Die kostenlose Version reicht aus.

Unter Windows alternativ [Start Lichter TIC-80.cmd](../Start%20Lichter%20TIC-80.cmd) doppelklicken. Der Starter findet `tic80.exe` über `PATH` oder über den vollständigen Pfad in der Umgebungsvariable `TIC80_EXE`.

Ein Feld schaltet sich selbst, seine direkten Nachbarn und das entsprechende Feld jeder direkt benachbarten Ebene um. Alle Ebenen müssen gleichzeitig dunkel sein. Kreuz und Ring zeigen die betroffenen Felder vor dem Schalten; Farben unterscheiden die Ebenen.

| Eingabe | Wirkung |
| --- | --- |
| Maus | Feld auswählen und mit Linksklick schalten |
| Pfeiltasten | Feld auswählen; links/rechts über den Rand zur Nachbarebene wechseln |
| Z, Leertaste oder Enter | Schalten; nach dem Erfolg nächste Runde |
| X | Letzten Zug zurücknehmen |
| R | Aktuelle Runde neu beginnen |
| 1 / 2 / 3 / 4 | Proberunde mit einer / zwei / drei / vier Ebenen |
| 0 | Regulären Spielstand fortsetzen |
| Esc | TIC-80-Spielmenü |
| F11 | Vollbild |

Nach dem Erfolg führt auch ein neuer Mausklick zur nächsten Runde. Ein Stern kennzeichnet eine Lösung mit der Mindestzugzahl. Ein gehaltenes Z beziehungsweise eine gehaltene Maustaste überspringt keine Runden.

160 vorberechnete Rätsel übernehmen die Staffelung der vorhandenen Lichter-Version: zwei Ebenen ab Runde 25, drei ab 50 und vier ab 85. Danach folgen gedrehte und gespiegelte Varianten der letzten 24 Rätsel. Der Spielstand und bis zu 96 rückgängig machbare Züge werden automatisch lokal gespeichert. Proberunden verändern den regulären Spielstand nicht. Browser, PICO-8 und TIC-80 haben getrennte Spielstände.

## Entwicklung

[game.lua](game.lua) enthält die Spiellogik, TIC-80-Darstellung und Eingaben. [build.js](build.js) ergänzt die Rätseldaten aus `../pico8/puzzles.json`, schreibt den vollständigen Lua-Code nach `carts/lichter.lua` und erzeugt die `.tic`-Cartridge.

```powershell
node tic80/build.js
node tic80/test.js
python -m pip install Pillow
python tic80/render-preview.py
```

Die Befehle laufen im Ordner `lichter`. Der Build verwendet Node.js. Für die anschließenden Tests muss TIC-80 in `PATH` stehen oder als vollständiger Programmpfad in `TIC80_EXE` gesetzt sein. Der Vorschaukonverter liest die Ausgabe der Tests und benötigt Python mit Pillow.

Änderungen in `game.lua` pflegen. Der Build überschreibt `carts/lichter.lua` und `carts/lichter.tic`. Die feste `saveid` erhält den Spielstand bei Änderungen am Code.

## Prüfung

Am 06.10.2026 im echten Lua-Interpreter der Windows-Laufzeit TIC-80 1.3.1 geprüft:

- Alle 160 vorberechneten Lösungen und vollständiges Zurücknehmen.
- Nachbarschaften jedes Feldes bei allen acht Kombinationen aus Brettgröße und Ebenenzahl, Navigation und Maus-Trefferflächen.
- Alle 16 geometrischen Varianten eines späten Rätsels.
- Speicherwiederherstellung einschließlich Feld 64, 96-Züge-Puffer, Neustart, isolierte Proberunden und Erkennung beschädigter Spielstände.
- Einzelne und gehaltene Tastatur-/Mauseingaben, Rundenwechsel und Proberunden-Tasten mit nachgebildeten Eingaben.
- Tatsächliche `pmem`-Speicherung auf Datenträger und Wiederherstellung in einem zweiten TIC-80-Prozess, mit anschließendem Zurücknehmen.

[preview-native.png](preview-native.png) zeigt Runde 1, 25, 50 und 105. Die Bilder stammen direkt aus dem TIC-80-Framebuffer mit nativen Zeichenfunktionen und Originalschrift; sie sind keine nachgebildete Browserdarstellung. Die manuelle Bedienung mit echter Maus und Tastatur bleibt separat auszuprobieren.

Der Windows-Starter verwendet den Software-Renderer (`--soft`).
