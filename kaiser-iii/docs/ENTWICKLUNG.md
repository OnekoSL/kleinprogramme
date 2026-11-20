# Entwicklung und reproduzierbarer Build

## Werkzeugbasis

- Lege [cc65](https://cc65.github.io/) unter `tools/cc65` ab, sodass `tools/cc65/bin/cl65.exe` und `tools/cc65/bin/sim65.exe` vorhanden sind. `KAISER_CC65_DIR` kann auf eine vorhandene Installation zeigen.
- Entpacke [GTK3VICE 3.10 für Windows](https://github.com/VICE-Team/svn-mirror/releases/download/3.10.0/GTK3VICE-3.10-win64.zip) nach `tools/vice`, sodass `tools/vice/bin/c1541.exe` und `tools/vice/bin/x64sc.exe` vorhanden sind. `KAISER_VICE_DIR` kann auf eine vorhandene Installation zeigen.
- Die optionalen UI-Tests benötigen Python 3 und verwenden dessen Standardbibliothek.

Der ursprüngliche Build verwendet cc65 **V2.19** aus [Git-Stand a6530f4](https://github.com/cc65/cc65/tree/a6530f46914232c085c281c4bf84e87bd136596f). Der auf der cc65-Seite verlinkte Windows-Snapshot wird laufend ersetzt. Für einen bytegenauen Nachbau lässt sich cc65 aus dem angegebenen Git-Stand bauen. [Toolchain-Metadaten](../tools/toolchain.json) enthalten die SHA-256-Prüfsumme des damaligen Snapshots. Die [cc65-Lizenz](../tools/cc65-LICENSE.txt) stammt aus demselben Git-Stand.

## Bauen

Führe im Projektordner den Build, den Build mit Regeltests oder den optionalen VICE-Oberflächentest aus.

```powershell
.\build.ps1
.\build.ps1 -Test
python .\tests\vice_ui.py
```

Bei Bedarf kann PowerShell pro Prozess mit `-ExecutionPolicy Bypass -File`
aufgerufen werden; eine systemweite Änderung ist nicht erforderlich.

Das Skript kompiliert mit `cl65 -t c64 -Oirs`, reserviert
4 KB Software-Stack und prüft den tatsächlichen Abstand zum statischen Speicher.
Das Programm und seine D64-Ausgabe entstehen unter `dist`. `c1541` formatiert
das Image neu und schreibt `KAISER III` als erste PRG-Datei. Datum und Uhrzeit
fließen nicht in diese Artefakte ein. Die Produktiv-Arbeitsdiskette wird dabei
nicht angefasst. Die optionale OpenCBM-DLL wird für reine Imagearbeit nicht benötigt.

Nach Änderungen am Quelltext oder Compiler erneut bauen. Das Buildskript übernimmt alle Module in einem Aufruf.

## Module und Schnittstellen

| Modul | Verantwortung |
|---|---|
| `src/game.h` | Feste Datentypen und Schnittstellen für Zustand, Aufträge, Berichte und Wahl |
| `src/rules.c` | Validierung, Wirtschaft, Markt, Vorschau, Ereignisse und Wahl |
| `src/ai.c` | Begrenzte Kandidatensuche über die öffentliche Weltsicht |
| `src/main.c` | C64-Textoberfläche und Zustandswechsel |
| `src/save.c` | Plattformunabhängiges Dateiformat und zwei Generationen je Slot |
| `src/disk.c` | KERNAL-Zugriffe auf Laufwerk 8 und DOS-Fehlerbehandlung |

`World` enthält nur öffentlich bekannte Zustände. `Game` ergänzt den internen
32-Bit-Xorshift-Zustand. `Order` enthält Steuern, Ration, zwei signierte
Handelsmengen, signierte Kreditaktion und genau einen optionalen Bau.
`normalize_order` begrenzt alle Aktionen vor einer Zustandsänderung.
`preview` verwendet dieselben Teilfunktionen wie `settle_year`.
`settle_year` normalisiert erst alle Aufträge, bevor es ein Land verändert.

Keine Rekursion oder Heap-Allokation im Regelkern. Zwischenergebnisse mit großen
Produkten verwenden 32 Bit. Alle dauerhaften Wirtschaftswerte haben explizite
Grenzen. Der Regelkern ist wegen fester Arbeitsfelder bewusst nicht reentrant;
es gibt keine parallelen oder interruptgesteuerten Spielaufrufe.

## Speichern

Ein Spielstand besteht aus **210 Bytes**: Kennung `K3SV`, Formatversion 1,
Länge, 32-Bit-Generationsnummer, vollständig explizit in Little Endian codierter
Spielzustand und CRC16-CCITT. Keine Struct-Padding-Abhängigkeit, Pointer oder
plattformabhängige `int`-Größen werden gespeichert. Nach dem Decodieren werden
Wertebereiche und feste Marktparameter geprüft.

Slot 1 verwendet `K3-1-A` und `K3-1-B`; entsprechend für Slots 2 und 3.
Beim Laden gewinnt die höchste gültige Generation. Beim Speichern wird nur
die ältere/ungültige Hälfte ersetzt. Nach dem Schreiben werden DOS-Status,
Zurücklesen, Prüfsumme, Generation und vollständiger Zustand geprüft.
Eine fehlgeschlagene neue Hälfte ersetzt die bisher gültige nicht. Ladefehler
ändern den laufenden Zustand nicht.

Der DOS-Statuskanal bleibt während des Datenzugriffs offen: Das vorzeitige
Schließen von Kanal 15 würde auf der 1541 andere geöffnete Dateien schließen.
Schreibfehler werden sowohl vor als auch nach dem schließenden Flush geprüft.

## Tests

`tests/test.c` baut mit `-t sim6502`. Es verwendet denselben Regelkern und Codec
wie das C64-Programm. Der Dateiadapter im Test bildet vorhandene, unterbrochene,
volle und schreibgeschützte Speichermedien nach. Die Simulationszyklen werden
über den offiziellen sim65-Zähler gemessen.

Standardmäßig laufen 200 komplette KI-Partien und 120 Vergleichspartien:
40 mit maximalen Steuern, 40 ohne Neubauten und Landkäufe, 40 mit zyklischem
Ausbauwunsch. Die Baselines behalten die grundlegende Versorgungslogik und sind
damit ernsthafter als vollständig untätige Gegner. Sitzplätze und doppelt
vorkommende Persönlichkeiten rotieren. Gewinnanteile zählen geteilte Siege mit.

`tests/vice_ui.py` steuert die tatsächliche Oberfläche ausschließlich über die
[dokumentierte VICE-Monitorschnittstelle](https://vice-emu.sourceforge.io/vice_13.html).
Der Monitor bindet nur an `127.0.0.1:6513`. Jeder Lauf verwendet private
Testdisketten unter `build/vice`; der gestartete Testprozess wird am Ende beendet.
Texte werden aus dem emulierten Bildschirmspeicher gelesen, Screenshots aus dem
VIC-II-Bild und der aktuellen VICE-Palette gewonnen. Der Test verändert keine
Spielvariablen, um Jahresrunden oder Menüs zu überspringen.

Die Tests prüfen Start, Eingaben, Bauauswahl, Vorschau, echte SEQ-Dateien auf
der 1541, alle drei Slots, eine vollständige Einzelspielerpartie, die Wahl,
vier menschliche Spieler und Fehlerfälle. Der Programmstart verwendet
Autostart-Warp; danach laufen Jahresauswertung und Zeitmessung ohne Warp.

Testergebnisse, Linkerkarte, Labeldatei, Artefakthashes und Screenshots liegen
unter `build`. [Abnahme](ABNAHME.md) beschreibt den Stand und die Grenzen.
