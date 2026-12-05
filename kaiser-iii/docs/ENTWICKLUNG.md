# Entwicklung und reproduzierbarer Build

Version 8 wurde am 5. Dezember 2026 veröffentlicht. Der veröffentlichte
Quellstand ist `4777357c5fa125995770d72fd0bffbb3e2dc4e83`; Build- und
Veröffentlichungsnachweise stehen in [Abnahme](ABNAHME.md).

## Werkzeugbasis

- Lege [cc65](https://cc65.github.io/) unter `tools/cc65` ab, sodass `tools/cc65/bin/cl65.exe` und `tools/cc65/bin/sim65.exe` vorhanden sind. `KAISER_CC65_DIR` kann auf eine vorhandene Installation zeigen.
- Entpacke [GTK3VICE 3.10 für Windows](https://github.com/VICE-Team/svn-mirror/releases/download/3.10.0/GTK3VICE-3.10-win64.zip) nach `tools/vice`, sodass `tools/vice/bin/c1541.exe` und `tools/vice/bin/x64sc.exe` vorhanden sind. `KAISER_VICE_DIR` kann auf eine vorhandene Installation zeigen.
- Node.js wird auch für die verlustfreie C64-Textkompression benötigt; es sind keine zusätzlichen Pakete nötig.
- Die optionalen UI-Tests benötigen Python 3 und verwenden dessen Standardbibliothek.

Der C64-Build verwendet cc65 **V2.19 – Git 0264732** und
VICE 3.10. Der auf der cc65-Seite verlinkte Windows-Snapshot wird laufend ersetzt;
die [Toolchain-Metadaten](../tools/toolchain.json) halten deshalb die SHA-256-Werte
beider verwendeten Archive fest. Build- und Testnachweise pro Version stehen in
[Abnahme](ABNAHME.md). Die [cc65-Lizenz](../tools/cc65-LICENSE.txt)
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

### Regelversion 8 im Browser prüfen

Mit Zig 0.14.1 und Node.js lassen sich Browserkern und eine unabhängige native
C-Referenz bauen. Die folgenden Befehle laufen im Projektordner; `build/` muss
vorher existieren.

```text
node web/build-engine.mjs
zig cc -std=c99 -O2 -I src src/rules.c src/ai.c src/save.c web/engine-parity.c -o build/engine-parity.exe
zig cc -std=c99 -O2 -I src src/rules.c src/ai.c src/save.c tests/test.c -o build/rules-tests.exe
zig cc -std=c99 -O2 -I src src/rules.c src/ai.c tests/test_ai.c -o build/ai-tests.exe
build/rules-tests.exe 200
build/ai-tests.exe
node --test web/engine.test.js
```

Die SHA-256-Prüfsumme der C-Referenzausgabe mit LF-Zeilenenden steht im
Engine-Test. Die Referenz umfasst zwei vollständige Partien mit allen
Jahresberichten, Aufträgen, Wahlwerten und Speicherbytes. Die native Prüfung
enthält außerdem 200 KI- und 120 Vergleichspartien zu jeweils 60 Jahren.
Die native Prüfung misst keine C64-Zyklen. Aktuelle Simulator- und
VICE-Messwerte stehen in [Abnahme](ABNAHME.md).

Auch `web/engine-parity.c` wird mit `-t sim6502` und denselben Optimierungsflags
wie der C64-Regelkern geprüft. Für den geprüften v8-Stand stimmen beide kompletten
Referenzpartien mit 1.084 Zeilen auf nativem C, WASM und 6502 überein; SHA-256
mit LF-Zeilenenden:
`37d9c9b87a53e262fbf5b57cdeefb2639466d7c901f66d3e7e5cc9c641135ed0`.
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

`World` enthält die Wirtschaftsdaten, öffentliche letzte Taktiken und seit v8
einen separaten privaten 32-Bit-Taktikzufallszustand. `Game` ergänzt den
internen 32-Bit-Xorshift-Zustand für Wetter, Ereignisse und Markt. Öffentliche
Ranglisten-Snapshots maskieren die privaten Zufallsquellen. `Order` enthält Steuern, Ration, zwei signierte
Handelsmengen, signierte Kredit- und Anlageaktionen sowie einen optionalen Bau
oder Verkauf der obersten Gebäudestufe. `deposit` ist positiv für Einzahlen,
negativ für Entnehmen; `sell` ist 0 ohne Verkauf oder 1–7 für die sieben Gebäude.
`Order` ergänzt zwei Bytes `tactic` (0–3) und `target` (0–3 oder 255).
Die alten Gebäudeindizes 0–3 bleiben erhalten; Dorf, Palast und Kirche folgen
an 4–6. `NO_BUILD` ist 7. Drei Ausbaustufen gelten für alle Gebäude.
Berichte ergänzen `normal_need`, `village_food`, `village_people`,
`church_happy` und `palace_points`; die letzten vier Werte sind tatsächliche,
nach Ressourcen- und Bewertungsgrenzen verbleibende Beiträge. Die sieben
zusätzlichen Aktionsfelder sind `tactic`, `target`, `action_result`,
`action_cost`, `action_damage`, `action_loss` und `action_attacker`.
Einsatz und eingehender Schaden sind bereits in `cost` enthalten.
`normalize_order` begrenzt alle Aktionen vor einer Zustandsänderung.
`preview` verwendet dieselben Teilfunktionen wie `settle_year`.
`settle_year` normalisiert erst alle Aufträge, bevor es ein Land verändert.
Die KI plant Steuern unter Berücksichtigung der Kirchenstufe, Nahrung samt
Saatgutminimum, Liquidität und eine Reserve für Unterhalt. Eine vollständige
Vorschau mit 70-Prozent-Ernte prüft die Versorgung und Verschuldung. Anschließend
konkurrieren Land und alle sieben Gebäude über ihren geschätzten mehrjährigen
Ertrag, Flächenverlust, zusätzlichen Unterhalt und Wahlwert. Ein Ausbau darf
auch durch seinen Flächenverlust keine ungedeckte Nahrungslücke erzeugen.
Dorfwachstum verlangt zusätzliche Produktionsreserve; der Palast berücksichtigt
das verbleibende Wahlfenster und den 100-Punkte-Deckel. Kleine Vorlieben nach
Persönlichkeit gelten innerhalb derselben Versorgungs- und Finanzgrenzen.
Seit v7 beträgt der Speicherzuschlag des Verwalters nur einen internen
Bewertungspunkt; Kaufmann und Reformer behalten ihre Zuschläge von fünf.
Das Dorf spart acht Prozent Korn und bringt 0,5 Prozentpunkte gesundes Wachstum
je wirksamer Stufe; Kosten, Unterhalt, Land und Berichtsstruktur sind unverändert.
Die Wirtschaftsplanung verwendet eine volle Vorschau; in jedem dritten Jahr
folgt eine weitere Prüfung vor einer möglichen Aktion. Die übrigen Vergleiche
verwenden begrenzte Rechenformeln und öffentliche Wirtschaftsdaten. Die
Aktionswahl mischt bewusst aktive Taktiken und nichts tun. Keine Vorschau
simuliert Aktionen oder gegnerische Aufträge.
`preview_normalized` setzt bereits geprüfte Aufträge voraus, während die
öffentliche Vorschau weiterhin selbst normalisiert.

Auf dem C64 überlagert `src/scratch.h` die getrennten Phasen Speichern,
KI-Planung und UI-Vorschau/Jahresberichte/Wahl. Der Speicherarm hält Dateipuffer
und geladenes Spiel gleichzeitig. Der aktuelle Spielzustand und die Aufträge
bleiben außerhalb der Arena. Während der Berichtsanzeige finden weder Speichern
noch KI-Planung statt. Die statischen Handels- und Abrechnungspuffer bleiben
getrennt, weil sie während der Berichtserzeugung noch benötigt werden.

`src/main.c` bleibt lesbarer Klartext. `tools/pack-c64-text.mjs` erzeugt nur
`build/main-packed.c`: eine verlustfreie Worttabelle mit 95 Einbytezeichen aus
unbenutzten PETSCII-Bereichen. Wörter dürfen nur auf frühere Wörter verweisen;
der Generator begrenzt die Tiefe auf acht, der geprüfte Stand benötigt zwei.
Jedes Literal wird vor dem Build exakt zurückgewandelt. Der daraus erzeugte
C-Test wird mit dem echten C64-Zeichensatz kompiliert und auf sim65 ausgeführt.
Er prüft zusätzlich die kleine UI-Formatierung gegen die Standardbibliothek
mit allen verwendeten Formaten und vorzeichenbehafteten sowie vollen 32-Bit-
Grenzwerten. Der Decoderpuffer ist exakt am längsten Literal bemessen.

Die UI-Formatierung unterstützt ausschließlich die verwendeten `%s`, `%d`, `%u`,
`%lu`, `%%`, Vorzeichen und Feldbreiten. Der Diskettenadapter benötigt dafür
keine allgemeine Formatbibliothek: seine festen Dateinamen entstehen durch
Stringkopien. Die Zahleneingabe verarbeitet höchstens sechs Zeichen in einem
32-Bit-Akkumulator und prüft anschließend den erlaubten Bereich. Die vier
Hilfeseiten und festen Textspalten bleiben erhalten. Die Ereignisfolgen aus
`event_cash`, `event_grain`, `event_people` und `event_happy` erscheinen neben
dem Ereignisnamen; diese Werte erläutern bereits enthaltene Gesamtsummen.

Keine Rekursion oder Heap-Allokation im Regelkern. Zwischenergebnisse mit großen
Produkten verwenden 32 Bit. Alle dauerhaften Wirtschaftswerte haben explizite
Grenzen. Der Regelkern ist wegen fester Arbeitsfelder bewusst nicht reentrant;
es gibt keine parallelen oder interruptgesteuerten Spielaufrufe.

## Speichern

Ein Spielstand besteht aus **265 Bytes**: Kennung `K3SV`, Formatversion 8,
Länge, 32-Bit-Generationsnummer, vollständig explizit in Little Endian codierter
Spielzustand und CRC16-CCITT. Keine Struct-Padding-Abhängigkeit, Pointer oder
plattformabhängige `int`-Größen werden gespeichert. Nach dem Decodieren werden
Wertebereiche, Kampagnenlänge, gespeicherte Wahl und zulässige Marktintervalle
geprüft. Der 28-Byte-Kopf bleibt erhalten. Jeder Spieler belegt wie seit
Version 5 unverändert 50 Bytes mit allen sieben Gebäudestufen.
Kredit und Geldanlage behalten ihre 32 beziehungsweise 16 Bit. Ab Offset 228
folgen Kampagnenlänge und letztes Ereignisjahr
(je ein Byte), die erste Wahl (17 Bytes), die vier damaligen Gesamtpunkte
(je zwei Bytes). Ab Offset 255 folgen vier letzte Taktiken und ab Offset 259
der private 32-Bit-Taktikzufallszustand; die CRC liegt bei 263–264.
Formatversionen 1 und 2 mit 210 Bytes, Version 3 mit 237 Bytes sowie Version 4
mit 245 Bytes sowie Versionen 5 bis 7 mit 257 Bytes bleiben lesbar; beim nächsten
Speichern wird Version 8 geschrieben. Die Datenfelder von Version 5 bleiben
unverändert. Dorf, Palast und Kirche starten nur bei Versionen 1–4 mit Stufe null. Für Versionen
1–3 addiert die Migration Kredite und Rückstände verlustfrei und startet die
Anlage bei null; Version 4 behält Kredit und Geldanlage unverändert. Alte Werte
über den damaligen Einzelgrenzen bleiben ungültig. Aktive Altpartien werden auf 60 Jahre erweitert;
abgeschlossene Altpartien in Jahr 31 bleiben bei 30 Jahren und beendet. Die
Migration verändert den Zufallszustand nicht. Gebäudefläche, Generation und
amtierende Kaiser werden aus gespeicherten Werten abgeleitet.

Die WASM-Brücke packt Spieler in 25 Ganzzahlen und Jahresberichte in 57.
Spieler und Bericht einer Vorschau belegen gemeinsam 82 Ganzzahlen im
96 Werte großen Puffer. Kredit, Kreditkosten und Pflichtkosten verwenden ausreichend
breite 32-Bit-Werte, auch für hohe migrierte Schulden. Der Wrapper akzeptiert nur
passende Header und exakt 210, 237, 245, 257 beziehungsweise 265 Byte lange Spielstände und
leert den Puffer vor jedem Ladevorgang. Der C64-Speicheradapter versucht bei
abweichender Dateilänge zusätzlich die alten 257-, 245-, 237- und 210-Byte-Formate; dieser Pfad wird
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

`tests/test_ai.c` ist eine separate kleine Regression für drei gezielte
Szenariogruppen: wirtschaftlicher Ausbau/Wahlfenster, Erhaltung des Saatguts
und Nahrungssicherheit trotz neuer Gebäudefläche. Der lokale v8-Stand besteht
45 Prüfungen sowohl nativ als auch auf dem 6502, einschließlich der Dorfwerte
und Verwalterpräferenz. Der Test wird getrennt vom
großen Regeltest gebaut und ausgeführt und ist Bestandteil von `build.ps1 -Test`.
Dazu kommen `tests/test_actions.c` mit 3.361 Prüfungen aller Taktikkombinationen,
Kosten-, Zielprioritäts- und KI-Fälle. Beide kleinen Tests laufen auch separat
auf sim65 und schreiben eigene Protokolle.

```text
cl65 -t sim6502 -Ors -I src -o build/ai-tests.prg src/rules.c src/ai.c tests/test_ai.c
sim65 build/ai-tests.prg
```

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
v1-Diskette zeigen; `KAISER_LEGACY_V3_IMAGE`, `KAISER_LEGACY_V4_IMAGE` und
`KAISER_LEGACY_V5_IMAGE`, `KAISER_LEGACY_V6_IMAGE` und `KAISER_LEGACY_V7_IMAGE`
auf die früheren v3-, v4-, v5-, v6- und v7-Disketten.
Ohne diese Dateien werden nur die jeweiligen Zusatztests ausgelassen.

Die Tests prüfen Start, Eingaben, Bauauswahl, Vorschau, echte SEQ-Dateien auf
der 1541, alle drei Slots, eine vollständige 60-Jahre-Einzelspielerpartie,
beide Wahlen, Fortsetzen nach der ersten Wahl, Hofberichte, vier menschliche
Spieler und Fehlerfälle. Der Finanztest verwendet echte Eingaben für Anlage,
Entnahme, beide Zinssätze, Kreditaufnahme und Tilgung, freiwilligen Verkauf
und automatische Bank-/Gebäudeverwertung. Vier menschliche Spieler sichern
dabei eindeutige Marktzuteilungen innerhalb der kleinsten Außenmarktangebote.
`--finance-only` führt diese Fälle gezielt aus, `--legacy-only` alle sechs Migrationen.
`--legacy-v5-only`, `--legacy-v6-only` und `--legacy-v7-only` prüfen gezielt echte Altspielstände mit Dorf,
Palast und Kirche. Nach Austausch allein des Programms müssen alle Zustandsbytes
des alten Formats außer Versionskopf, Speichergeneration und CRC identisch
bleiben. Die neuen Aktionsfelder werden separat geprüft.
`--buildings-only` bedient alle sieben Bauauswahlen und beide Menüseiten. Dorf,
Palast und Kirche werden jeweils regulär gebaut, erst im Folgejahr wirksam,
gespeichert, geladen und für 60 Prozent verkauft. Vorschau, Jahresbericht,
Länderübersicht und die tatsächlichen 265-Byte-Dateien werden dabei geprüft.
Zusätzlich wird eine vollständig lieferbare 120-Prozent-Ration bei einem nicht
durch fünf teilbaren Normalbedarf eingegeben: aufgerundeter Kornbedarf und
voller Zufriedenheitsbonus müssen in der Vorschau übereinstimmen.
Der vollständige Lauf prüft auch alle vier Hilfeseiten. Natürlich auftretende
Ereignisse werden mit ihren vier Zahlenwerten geprüft; beobachtete neue
Gebäudeereignisse erhalten Screenshots und werden in `v8-observed-events.json`
festgehalten. Der Test erzwingt keine Ereignisse durch veränderte Spielvariablen;
welche seltenen Ereignisse ein Lauf tatsächlich erreicht, steht im Protokoll.
`--campaign-only` wiederholt nach reinen KI-Änderungen die komplette
60-Jahre-Partie samt Hilfe, Slots, Erstwahl-Reload und Viermenschenrunde sowie
die Beobachterpartie bis Jahr 31. Finanz-, Rations- und Migrationsprüfungen
bleiben im vollständigen Standardlauf enthalten. Alle neuen Bilder erhalten
v8-Dateinamen; die bisherigen Bilder bleiben erhalten.
`--actions-only` bedient neun echte Viermenschen-Jahre mit allen vier Taktiken,
geheimen Übergaben, Erfolg, Abwehr, Erstattung und rotierendem Zielvorrang.
Es prüft auch Speichern/Laden der veröffentlichten Vorjahrestaktiken.
Der Berichthelfer wartet nach Return auf einen tatsächlich veränderten
Bildschirm, damit langsame Ausgabe keine doppelten Tastendrücke auslöst.
`--smoke-only` wiederholt nur die 60-Jahre-Partie; `--after-smoke` setzt die
übrigen Blöcke mit der bereits erzeugten Testdiskette fort.
Der Programmstart verwendet Autostart-Warp. Die erste
Jahresauswertung zur Zeitmessung läuft anschließend bei normalem PAL-Tempo;
die weiteren Regressionen verwenden die dokumentierte VICE-Ressource
`Speed=1000` zur Beschleunigung. VICE 3.10 bietet die frühere Ressource
`WarpMode` nicht mehr an.

Testergebnisse, Linkerkarte, Labeldatei, Artefakthashes und Screenshots liegen
unter `build`. [Abnahme](ABNAHME.md) beschreibt den Stand und die Grenzen.
