# Entwicklung und reproduzierbarer Build

## Werkzeugbasis

- Lege [cc65](https://cc65.github.io/) unter `tools/cc65` ab, sodass `tools/cc65/bin/cl65.exe` und `tools/cc65/bin/sim65.exe` vorhanden sind. `KAISER_CC65_DIR` kann auf eine vorhandene Installation zeigen.
- Entpacke [GTK3VICE 3.10 für Windows](https://github.com/VICE-Team/svn-mirror/releases/download/3.10.0/GTK3VICE-3.10-win64.zip) nach `tools/vice`, sodass `tools/vice/bin/c1541.exe` und `tools/vice/bin/x64sc.exe` vorhanden sind. `KAISER_VICE_DIR` kann auf eine vorhandene Installation zeigen.
- Die optionalen UI-Tests benötigen Python 3 und verwenden dessen Standardbibliothek.

Der C64-Build v4 vom 05.12.2026 verwendet cc65 **V2.19 – Git 0264732** und
VICE 3.10. Der auf der cc65-Seite verlinkte Windows-Snapshot wird laufend ersetzt;
die [Toolchain-Metadaten](../tools/toolchain.json) halten deshalb die SHA-256-Werte
beider verwendeten Archive fest. Zwei aufeinanderfolgende Builds lieferten
bytegleiche PRG- und D64-Dateien. Die [cc65-Lizenz](../tools/cc65-LICENSE.txt)
liegt bei. Die Angaben zum ursprünglichen Compilerstand `a6530f4` bleiben in den
Metadaten unter `previousBuild` erhalten.

## Bauen

Führe im Projektordner den Build, den Build mit Regeltests oder den optionalen VICE-Oberflächentest aus.

```powershell
.\build.ps1
.\build.ps1 -Test
python .\tests\vice_ui.py
```

Bei Bedarf kann PowerShell pro Prozess mit `-ExecutionPolicy Bypass -File`
aufgerufen werden; eine systemweite Änderung ist nicht erforderlich.

Das Skript kompiliert mit `cl65 -t c64 -Ors`, reserviert
4 KB Software-Stack und prüft den tatsächlichen Abstand zum statischen Speicher.
Das Programm und seine D64-Ausgabe entstehen unter `dist`. `c1541` formatiert
das Image neu und schreibt `KAISER III` als erste PRG-Datei. Datum und Uhrzeit
fließen nicht in diese Artefakte ein. Die Produktiv-Arbeitsdiskette wird dabei
nicht angefasst. Die optionale OpenCBM-DLL wird für reine Imagearbeit nicht benötigt.

Nach Änderungen am Quelltext oder Compiler erneut bauen. Das Buildskript übernimmt alle Module in einem Aufruf.

### Regelversion 4 im Browser prüfen

Mit Zig 0.14.1 und Node.js lassen sich Browserkern und eine unabhängige native
C-Referenz bauen. Die folgenden Befehle laufen im Projektordner; `build/` muss
vorher existieren.

```text
node web/build-engine.mjs
zig cc -std=c99 -O2 -I src src/rules.c src/ai.c src/save.c web/engine-parity.c -o build/engine-parity.exe
zig cc -std=c99 -O2 -I src src/rules.c src/ai.c src/save.c tests/test.c -o build/rules-tests.exe
build/rules-tests.exe 200
node --test web/engine.test.js
```

Die SHA-256-Prüfsumme der C-Referenzausgabe mit LF-Zeilenenden steht im
Engine-Test. Am 05.12.2026 stimmen die zwei vollständigen Referenzpartien mit
der WASM-Ausgabe überein; 15 Engine-Tests und 19.994 native C-Prüfungen
einschließlich 200 KI- und 120 Vergleichspartien zu jeweils 60 Jahren bestehen.
Die native Prüfung misst keine C64-Zyklen. Aktuelle Simulator- und
VICE-Messwerte stehen in [Abnahme](ABNAHME.md).

Auch `web/engine-parity.c` wird mit `-t sim6502` und denselben Optimierungsflags
wie der C64-Regelkern geprüft. Die Ausgabe der beiden Finanz-Referenzpartien
hat 1.084 Zeilen und 164.680 Bytes mit LF-Zeilenenden, SHA-256
`11e9e2c76c4544e524ad17abd4cfdb521f17cf9ad29f2193f631b82a53ddd8c5`.
Windows-Ausgaben von sim65 werden für diesen Vergleich von CRLF auf LF
normalisiert; alle Berichtswerte und Speicherbytes bleiben dabei unverändert.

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
Handelsmengen, signierte Kredit- und Anlageaktionen sowie einen optionalen Bau
oder Verkauf der obersten Gebäudestufe. `deposit` ist positiv für Einzahlen,
negativ für Entnehmen; `sell` ist 0 ohne Verkauf oder 1–4 für die vier Gebäude.
`normalize_order` begrenzt alle Aktionen vor einer Zustandsänderung.
`preview` verwendet dieselben Teilfunktionen wie `settle_year`.
`settle_year` normalisiert erst alle Aufträge, bevor es ein Land verändert.
Die KI normalisiert jeden Kandidaten einmal und verwendet für beide
Ernteschätzungen `preview_normalized`. Diese interne Variante setzt einen
bereits geprüften Auftrag voraus. Die öffentliche Vorschau normalisiert weiter
selbst; Kandidaten, Ergebnisse und Regeln ändern sich durch die vermiedene
Mehrfachprüfung nicht.

Keine Rekursion oder Heap-Allokation im Regelkern. Zwischenergebnisse mit großen
Produkten verwenden 32 Bit. Alle dauerhaften Wirtschaftswerte haben explizite
Grenzen. Der Regelkern ist wegen fester Arbeitsfelder bewusst nicht reentrant;
es gibt keine parallelen oder interruptgesteuerten Spielaufrufe.

## Speichern

Ein Spielstand besteht aus **245 Bytes**: Kennung `K3SV`, Formatversion 4,
Länge, 32-Bit-Generationsnummer, vollständig explizit in Little Endian codierter
Spielzustand und CRC16-CCITT. Keine Struct-Padding-Abhängigkeit, Pointer oder
plattformabhängige `int`-Größen werden gespeichert. Nach dem Decodieren werden
Wertebereiche, Kampagnenlänge, gespeicherte Wahl und zulässige Marktintervalle
geprüft. Der 28-Byte-Kopf bleibt erhalten. Jeder Spieler belegt nun 47 statt
45 Bytes: Kredit hat 32 Bit, der bisherige Rückstandsplatz enthält eine
16-Bit-Geldanlage. Ab Offset 216 folgen Kampagnenlänge und letztes Ereignisjahr
(je ein Byte), die erste Wahl (17 Bytes), die vier damaligen Gesamtpunkte
(je zwei Bytes) und die CRC16-Prüfsumme.
Formatversionen 1 und 2 mit 210 Bytes sowie Version 3 mit 237 Bytes bleiben lesbar;
beim nächsten Speichern wird Version 4 geschrieben. Die Migration addiert alte
Kredite und Rückstände verlustfrei und startet die Anlage bei null. Alte Werte
über den damaligen Einzelgrenzen bleiben ungültig. Aktive Altpartien werden auf 60 Jahre erweitert;
abgeschlossene Altpartien in Jahr 31 bleiben bei 30 Jahren und beendet. Die
Migration verändert den Zufallszustand nicht. Gebäudefläche, Generation und
amtierende Kaiser werden aus gespeicherten Werten abgeleitet.

Die WASM-Brücke packt Spieler weiterhin in 22 Ganzzahlen, Jahresberichte in
42. Spieler und Bericht einer Vorschau füllen gemeinsam den Puffer mit
64 Ganzzahlen. Kredit, Kreditkosten und Pflichtkosten verwenden ausreichend
breite 32-Bit-Werte, auch für hohe migrierte Schulden. Der Wrapper akzeptiert nur
passende Header und exakt 210, 237 beziehungsweise 245 Byte lange Spielstände und
leert den Puffer vor jedem Ladevorgang. Der C64-Speicheradapter versucht bei
abweichender Dateilänge zusätzlich die alten 237- und 210-Byte-Formate; dieser Pfad wird
mit dem Dateisystem-Mock geprüft. Die zusätzliche VICE-Prüfung arbeitet mit
echten SEQ-Dateien auf privaten Testdisketten; echte Hardware wurde nicht geprüft.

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
Spielvariablen, um Jahresrunden oder Menüs zu überspringen. Für den zusätzlichen
Migrationstest kann `KAISER_LEGACY_IMAGE` auf eine gesicherte ursprüngliche
v1-Diskette zeigen; `KAISER_LEGACY_V3_IMAGE` auf die frühere v3-Diskette.
Ohne diese Dateien werden nur die jeweiligen Zusatztests ausgelassen.

Die Tests prüfen Start, Eingaben, Bauauswahl, Vorschau, echte SEQ-Dateien auf
der 1541, alle drei Slots, eine vollständige 60-Jahre-Einzelspielerpartie,
beide Wahlen, Fortsetzen nach der ersten Wahl, Hofberichte, vier menschliche
Spieler und Fehlerfälle. Der Finanztest verwendet echte Eingaben für Anlage,
Entnahme, beide Zinssätze, Kreditaufnahme und Tilgung, freiwilligen Verkauf
und automatische Bank-/Gebäudeverwertung. Vier menschliche Spieler sichern
dabei eindeutige Marktzuteilungen innerhalb der kleinsten Außenmarktangebote.
`--finance-only` führt diese Fälle gezielt aus, `--legacy-only` beide Migrationen.
Der Programmstart verwendet Autostart-Warp. Die erste
Jahresauswertung zur Zeitmessung läuft anschließend bei normalem PAL-Tempo;
die weiteren Regressionen verwenden die dokumentierte VICE-Ressource
`Speed=1000` zur Beschleunigung. VICE 3.10 bietet die frühere Ressource
`WarpMode` nicht mehr an.

Testergebnisse, Linkerkarte, Labeldatei, Artefakthashes und Screenshots liegen
unter `build`. [Abnahme](ABNAHME.md) beschreibt den Stand und die Grenzen.
