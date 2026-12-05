# Abnahme – Kaiser III

## Sieben Gebäude – Version 5 vom 5. Dezember 2026

Version 5 ergänzt Dorf, Palast und Kirche mit jeweils drei Stufen. Die C64-UI
zeigt alle sieben Gebäude auf zwei Menüseiten, in der Länderübersicht und bei
Verkäufen. Vorschau und Jahresbericht nennen normalen Kornbedarf sowie
tatsächliche Dorf-, Kirchen- und Palastbeiträge. Neubauten wirken ab dem
Folgejahr, freiwillige Verkäufe sofort. Spielstände haben nun 257 Bytes;
ältere Versionen bleiben lesbar und erhalten die drei neuen Gebäude auf Stufe null.

- Native C-Referenz und sim65 bestehen jeweils **20.015 Prüfungen**, darunter
  200 KI- und 120 Vergleichspartien mit jeweils 60 Jahren.
- Höchster sim65-Messwert für drei KI-Entscheidungen und eine Jahresauswertung:
  **4.346.192 CPU-Zyklen**, rechnerisch etwa **4,41 Sekunden PAL**. Die bisherige
  Grenze von 4,5 Millionen Zyklen bleibt unverändert. Die KI prüft höchstens
  drei ausgewählte Baukandidaten zusätzlich zu Geldreserve und möglichem Landkauf.
- Die beiden Referenzpartien stimmen zwischen nativem C, WASM und 6502 überein;
  SHA-256 der Ausgabe mit LF-Zeilenenden:
  `89dfe0640385bfda1f9020ace4815d977297df2d31211d16ad5cbd4c39069443`.
- Der finale C64-Build mit cc65 V2.19, Git `0264732`, und `-Ors` umfasst
  **45.154 Bytes PRG**, 174.848 Bytes D64, 178 Programmblöcke und 486 freie
  Diskettenblöcke. Statisches Speicherende ist **`$BF83`**, der Abstand zu
  `$D000` beträgt **4.221 Bytes**. Oberhalb des vorgeschriebenen 4-KB-Abstands
  verbleiben damit nur **125 Bytes** zusätzliche Reserve.
- Zwei Builds sind bytegleich; die aus dem D64 extrahierte PRG stimmt mit der
  separat gelieferten Datei überein. Aktuelle Hashes stehen in
  [dist/SHA256SUMS](../dist/SHA256SUMS).
- Die vollständige VICE-Partie besteht mit beiden Wahlen, gespeicherter
  Erstwahl samt identischem Ergebnis nach dem Laden, Dynastiesumme, vier
  menschlichen Spielern und einer zusätzlichen Beobachterpartie bis Jahr 31.
  Alle drei Slots, 257-Byte-CRC-Dateien, Finanzaktionen, Schreibschutz und volle
  Diskette einschließlich weiterhin lesbarer letzter Sicherung sind geprüft.
- Die Jahresauswertung bei normalem PAL-Tempo benötigt **4,156 Sekunden**
  einschließlich Monitor und Anzeige. Weitere UI-Regressionsjahre laufen mit
  `Speed=1000`. Die abschließende Beschriftungskürzung ist zusätzlich am
  finalen Programm geprüft; Regeln und KI entsprechen dem vollständigen Lauf.
- Der gezielte VICE-Gebäudetest ist bestanden: sieben Auswahltasten, Seitenwechsel,
  Bau aller drei Erweiterungen, verzögerte Wirkung, tatsächliche Jahresbeiträge,
  Speichern/Laden und Verkauf zu 60 Prozent mit sofortigem Wirkungsverlust.
- Echte ältere Oberflächen erzeugen v1-, v3- und v4-Spielstände mit 210, 237
  beziehungsweise 245 Bytes. Nach Austausch allein des Programms bleiben
  Besitz, Historie, Wahlstand und RNG erhalten. Die drei neuen Gebäude starten
  bei null; v4-Anlagen und Kredite bleiben erhalten. Alle drei Fälle bestehen
  einschließlich Speichern mit 257 Bytes und erneutem Laden.

Nachweise: `build/tests.txt`, `build/parity-6502.txt`, `build/vice/v5-ui-tests.txt`,
`build/vice/v5-buildings-ui.txt`, `build/vice/v5-final-buildings-ui.txt` und
`build/vice/v5-legacy-ui.txt`.
Echte C64-Hardware wurde nicht geprüft. Die folgenden Messwerte gehören
ausdrücklich zu früheren Versionen.

## Historische Finanzregeln und C64-Build v4 vom 5. Dezember 2026

Die Finanzregeln dieser Fassung vereinigen Kredit und Rückstände, ergänzen Geldanlagen mit
5 Prozent Zinsen, behält 10 Prozent Kreditzins bei und erlaubt den Verkauf
der obersten Gebäudestufe zu 60 Prozent ihres Baupreises. Kreditüberschreitungen
werden aus Kasse, Anlage, Gebäuden, Korn und freiem Land getilgt; unbefriedigte
Restschulden bleiben bestehen. Die 60-Jahre-Kampagne mit beiden Wahlen bleibt erhalten.

- 15 WASM-Engine-Tests bestanden. Native C-Referenz und sim65 bestehen jeweils
  **19.994 Prüfungen**, einschließlich 200 KI- und 120 Vergleichspartien mit
  je 60 Jahren. Die bisherigen Zeit- und Balancegrenzen bleiben unverändert.
- Höchster sim65-Messwert für drei KI-Entscheidungen und eine Jahresauswertung:
  **3.941.175 CPU-Zyklen**, rechnerisch etwa **4,00 Sekunden PAL**.
- C64 und Simulator verwenden cc65 V2.19, Git `0264732`, mit **`-Ors`**.
  Bereits geprüfte KI-Aufträge werden für die zwei Ernteschätzungen nicht
  erneut normalisiert. Die vollständigen Referenzpartien bleiben unverändert.
- 43.123 Bytes PRG mit Ladeadresse `$0801`, 174.848 Bytes D64;
  170 Programmblöcke und 494 freie Diskettenblöcke.
- Statisches Speicherende `$B71A`, **6.374 Bytes** Abstand zur Stackobergrenze
  `$D000`; der geforderte 4-KB-Abstand bleibt erhalten.
- Zwei aufeinanderfolgende Builds sind bytegleich. Die PRG-Datei aus dem D64
  entspricht bytegenau der separat gelieferten PRG. Die Prüfsummen der jeweils
  aktuellen Ausgabe stehen in [dist/SHA256SUMS](../dist/SHA256SUMS).
- Die beiden 6502-Referenzpartien stimmen vollständig mit WASM/native überein:
  1.084 Zeilen, 164.680 Bytes mit LF-Zeilenenden, SHA-256
  `11e9e2c76c4544e524ad17abd4cfdb521f17cf9ad29f2193f631b82a53ddd8c5`.

GTK3VICE 3.10 mit echter 1541-Emulation prüft die Oberfläche über normale
Tastatureingaben im emulierten C64; Spielvariablen werden nicht verändert:

- Vollständige 60-Jahre-Partie, beide Wahlen, gespeicherte erste Wahl mit
  unverändertem Ergebnis nach dem Laden, Dynastiesumme und vier menschliche Spieler.
- Einzahlen, Abheben, beide Zinssätze, Kreditaufnahme und manuelle Tilgung;
  freiwilliger Speicherverkauf für 108 Taler und dessen sofortige Wirkung.
- Automatische Bankentnahme und erzwungener Gebäudeverkauf. Die zugehörigen
  Viermenschenfälle bleiben innerhalb der garantierten Mindestangebote des
  Marktes, damit die Zuteilung ohne Eingriff in Spielzustand oder RNG eindeutig ist.
- Alle drei Slots, wechselnde Dateigenerationen, 245-Byte-v4-Dateien mit CRC,
  Schreibschutz und volle Diskette mit weiterhin lesbarer letzter Sicherung.
- Echte ältere Oberflächen erzeugen einen v1-Spielstand mit 210 Bytes und
  einen v3-Spielstand mit 237 Bytes und 200 Talern Kredit. Nach Austausch allein
  des Programms lädt v4 diese Dateien, erhält Besitz, Historie und RNG,
  schreibt 245 Bytes und lädt die neuen Sicherungen erneut. Die Codec-Tests
  prüfen außerdem das verlustfreie Zusammenlegen hoher alter Rückstände/Kredite.
- Eine Jahresauswertung im C64 lief bei normalem PAL-Tempo in **4,391 Sekunden**,
  einschließlich Monitor- und Anzeigeaufwand. Die weiteren langen UI-Fälle
  verwenden `Speed=1000`.

Die lokalen Nachweise liegen in `build/tests.txt`,
`build/engine-parity-v4-6502.txt` und `build/vice/v4-ui-tests.txt`.
Die gezielten Finanz- und Migrationsläufe stehen zusätzlich in
`v4-finance-ui.txt` und `v4-legacy-ui.txt`. Echte C64-Hardware wurde nicht geprüft.

Die folgenden Abschnitte dokumentieren ausschließlich die früheren Fassungen.

## Historischer Browser- und Quellstand v3 vom 5. Dezember 2026

Die damalige Browserfassung umfasst zwei Generationen und 60 Jahre, Wahlen
nach Jahr 30 und 60 mit dauerhaft gespeicherter erster Wahl, Kaiseramt mit Hofstaat und Ereignissen, Gebäudeflächen
und variable Märkte. **Elf Engine-Tests und 19.979 native C-Prüfungen** bestanden,
einschließlich 200 KI- und 120 Vergleichspartien mit jeweils 60 Jahren. Zwei
vollständige Partien stimmen zwischen WebAssembly und einer unabhängig
kompilierten nativen C-Referenz überein. Details stehen in
[Entwicklung und Tests](ENTWICKLUNG.md#regelversion-5-im-browser-prüfen).

## Historischer C64-Build v3 vom 5. Dezember 2026

Die damalige Diskette und PRG-Datei wurden auf **Version 3 mit 60 Jahren**
aktualisiert. Gebaut wurde mit cc65 V2.19, Git `0264732`, und c1541 aus VICE 3.10.
Die verwendeten Downloadarchive sind in [toolchain.json](../tools/toolchain.json)
mit SHA-256-Werten dokumentiert. Zwei aufeinanderfolgende Builds lieferten
bytegleiche Dateien; die aus dem D64 zurückgelesene PRG-Datei stimmt ebenfalls
bytegenau mit dem Build überein.

- 43.833 Bytes PRG mit Ladeadresse `$0801`, 174.848 Bytes D64.
- 173 Programmblöcke, 491 freie Diskettenblöcke.
- Statisches Speicherende `$B8BD`, 5.955 Bytes Abstand zur Stackobergrenze
  `$D000`; der Build verlangt mindestens 4.096 Bytes.
- **19.979 Prüfungen bestanden im sim65-6502-Simulator**, einschließlich
  200 KI- und 120 Vergleichspartien mit jeweils 60 Jahren.
- Höchster Messwert für drei KI-Entscheidungen und eine Jahresauswertung:
  **4.411.845 CPU-Zyklen**, rechnerisch etwa **4,48 Sekunden PAL**.
  Der Simulator berücksichtigt keine VIC-II-Busbelegung.
- Die beiden Referenzpartien von `web/engine-parity.c` stimmen auf dem 6502
  vollständig mit WASM und der nativen C-Referenz überein. Das umfasst Aufträge,
  alle Jahresberichte, Spielstandbytes und Wahlergebnisse.
- Hofberichte und erste Wahl zeigen das abgeschlossene Regierungsjahr.
  Nach der Schlusswahl erscheinen die Summe beider Wahlpunktzahlen und die
  Titelverteidigung beziehungsweise der Wechsel des Kaiserhauses.

Diese v3-Artefakte gehören zum Git-Stand `c93474af`; die heute unter `dist/`
gelieferten Dateien sind Version 5.

Die tatsächliche C64-Oberfläche wurde anschließend in GTK3VICE 3.10 mit
1541-Laufwerksemulation geprüft:

- Start, Vorschau, Aufträge und vollständige Einzelspielerpartie über 60 Jahre.
- Erste Wahl nach Jahr 30, Speichern/Laden in Jahr 31 mit unverändertem
  Wahlergebnis, Schlusswahl nach Jahr 60 und Dynastiesumme.
- Vier menschliche Spieler mit jeweils eigener Übergabe und Entscheidung.
- Alle drei Speicherplätze mit echten 237-Byte-SEQ-Dateien und gültiger CRC;
  wechselnde Dateigenerationen und gespeicherte erste Wahl.
- Schreibschutz und volle Diskette: Fehlermeldung, vorheriger Spielstand bleibt
  anschließend ladbar.
- Beobachterpartie bis Jahr 31: Jedes gewählte Kaiserhaus erhält die Zulage
  und den Hofbericht mit korrektem Jahr; Jahr 32 bleibt erreichbar.
- Echter aktiver v1-Spielstand: von der alten C64-Fassung über deren Oberfläche
  gespeichert (210 Bytes), danach nur das Programm auf der Testdiskette ersetzt.
  v3 lädt Besitz und Zufallszustand unverändert, speichert 237 Bytes und lädt
  diese neue Sicherung erneut erfolgreich. Der abgeschlossene Altpartie-Fall
  bleibt durch Codec- und Regeltests abgedeckt, da die alte Oberfläche am
  Spielende keinen neuen Speicherstand mehr anlegen kann.
- Eine Jahresauswertung mit drei KI-Spielern dauerte bei normalem PAL-Tempo
  **4,266 Sekunden**, einschließlich Monitor- und Anzeigeaufwand. Die übrigen
  langen UI-Regressionen wurden anschließend mit `Speed=1000` beschleunigt.

Die damaligen Protokolle stehen lokal unter `build/vice/`, insbesondere
`v3-ui-tests.txt` für die vollständige Kampagne und `v3-ui-tests-tail.txt` für
die anschließend geprüften Disketten-, Beobachter- und Migrationsfälle.
Der Testadapter wurde für den längeren GTK-Start, die VICE-3.10-Ressource
`Speed` und den ausdrücklichen SEQ-Dateityp beim Auslesen mit c1541 angepasst.
Die bestandene Kampagne wurde dabei unverändert für die folgenden Dateiprüfungen
weiterverwendet; Spielvariablen wurden nicht manipuliert.

Echte C64-Hardware wurde weiterhin nicht geprüft. Die nachfolgenden historischen
Messwerte gehören ausschließlich zur früheren Fassung v1.

## Historische C64-Abnahme v1

Grundabnahme: **14. Oktober 2026**. Zielsystem: PAL-C64, 64 KB RAM, 1541 auf Laufwerk 8.

## Korrektur vom 15. Oktober 2026: genaue Steuereingabe

Steuern lassen sich jetzt in einzelnen Prozentpunkten einstellen. Die Eingabe
18 bleibt auch nach der Auftragsprüfung 18; die frühere Abrundung auf 15 entfällt.
Die Speicherdateiversion bleibt unverändert.

- Regressionstest für jeden ganzzahligen Satz von 0 bis 40: Normalisierung
  erhält den Wert, die Vorschau berechnet den entsprechenden Steuerbetrag.
- Jahresauswertung mit 1.000 Einwohnern und 18 Prozent: 180 Taler Steuern.
- Tatsächlicher VICE-Eingabeablauf: 18 eingeben, Anzeige 18 %, Vorschau mit
  180 Talern, bestätigen und Jahresauswertung abschließen.
- Neuer Build: 36.425 Bytes PRG, statisches Speicherende $9AE9,
  13.591 Bytes Abstand zur Stackobergrenze. Weiterhin 520 freie Diskettenblöcke.
- Erneuter sim65-Lauf: **10.155 Prüfungen bestanden**, 200 vollständige
  KI-Partien und 120 Vergleichspartien. Die Siegverteilungen blieben gleich.
  Höchster Messwert für drei KI-Entscheidungen und Jahresauswertung:
  3.684.432 CPU-Zyklen (rechnerisch 3,74 Sekunden PAL).

Die folgenden Ergebnisse der vollständigen Oberflächenabnahme stammen vom
14. Oktober; der gezielte Steuereingabetest prüft die oben genannte Korrektur.

## Automatisierte Regeltests

Bei der Grundabnahme bestanden **10.072 Prüfungen**. `build.ps1 -Test` erzeugt das Protokoll weiterer Läufe unter `build/tests.txt`.

- 200 vollständige KI-Partien mit rotierenden Sitzplätzen und Persönlichkeiten.
- 120 zusätzliche Vergleichspartien gegen vereinfachte Strategien.
- Zusätzlich eine komplette Grenzwertpartie mit maximalen Beständen,
  Rückständen und zufälligen, absichtlich ungültigen Aufträgen.
- Geprüft: Budgetierung, Aussaat, Hunger, Kredit und Rückstände, verzögerte
  Gebäudewirkung, proportionale Marktverteilung, Gebühren, deterministische
  Wiederholung, Wahlausgänge, Rundungsfälle und Wertgrenzen.
- Codec und Speicherung: Prüfsumme, Formatversion, vollständige Fortsetzung,
  unveränderter Zustand nach Ladefehlern, unterbrochene Schreibvorgänge sowie
  voller und schreibgeschützter Speichermedium-Adapter.

| Vergleichsstrategie | Siege in 40 Partien |
|---|---:|
| Dauerhaft maximale Steuern | 6 |
| Keine Gebäude und keine Landkäufe | 0 |
| Zyklischer Gebäudeausbau | 13 |

Die Baselines verwenden weiterhin die grundlegende KI-Versorgungslogik.
Geteilte Siege zählen als Siege. Die Sitzplätze erzielten in den 200
Standardpartien 53 / 41 / 51 / 57 Siege einschließlich geteilter Siege.
Alle drei Persönlichkeiten konnten gewinnen; Gleichstärke ist damit nicht
abschließend nachgewiesen. Insbesondere die Reformer gewannen in dieser
Stichprobe häufiger als die anderen Profile.

## Tatsächliche C64-Oberfläche und Diskette

Die VICE-Tests der Grundabnahme deckten folgende Schritte ab. Weitere Läufe erzeugen Bilder und Protokolle unter `build/vice/`.

- Start des D64, Hauptmenü und Spielereinrichtung.
- Zahleneingabe, Gebäudeauswahl, Vorschau, Jahresauswertung und Kurfürstenansicht.
- Eine vollständige Einzelspielerpartie über die echte Oberfläche bis zur Wahl.
- Übergabe und Entscheidungen aller vier menschlichen Spieler samt Berichten.
- Speichern und Zurücklesen echter SEQ-Dateien mit 1541-Laufwerksemulation,
  alle drei Speicherplätze und wechselnde Dateigenerationen.
- Schreibschutz und vollständig belegte Testdiskette: verständliche Fehlermeldung;
  vorhandene Spielstände bleiben ladbar.

Die UI-Tests geben Tasten über VICE ein und lesen den emulierten Bildschirm.
Sie verändern keine Wirtschaftswerte oder Jahreszahlen, um den Ablauf abzukürzen.
Die Testpartie bestätigt die vollständige Bedienbarkeit, nicht die Stärke einer
menschlichen Strategie oder die gewünschte Spieldauer.

## Laufzeit und Ressourcen

- Schlechtester gemessener sim65-Wert der Kampagnen: **3.734.667 CPU-Zyklen**
  für drei KI-Entscheidungen plus Jahresauswertung, rechnerisch etwa **3,79 s**
  bei PAL-Takt. Der Simulator bildet dabei keine VIC-II-Busbelegung nach.
- Gesonderte Messung im tatsächlichen PAL-VICE **ohne Warp**:
  **3,575 s**, einschließlich Monitor- und Berichtsanzeige-Aufwand.
  Das ist eine konkrete gemessene
  Jahresrunde; die umfassendere Stichprobe stammt aus sim65.
- Statisches Speicherende: **$9AFF**. Abstand zur Stackobergrenze $D000:
  **13.569 Bytes**; mindestens 4 KB werden vom Build verlangt.
- Das Programm belegt **144 Diskettenblöcke**. Das Auslieferungsimage besitzt
  **520 freie Blöcke**; sechs Spielstandhälften benötigen jeweils einen Datenblock.
- D64-Größe: **174.848 Bytes**.

## Auslieferungsstand und Grenzen

- [D64](../dist/KaiserIII.d64), [Startdatei](../Kaiser%20III%20starten.cmd), [Anleitung](../README.md).
- Der Build erzeugt die PRG-Datei unter `dist/kaiser3.prg` und protokolliert die Prüfsummen unter `build/artifacts.txt`.
- Keine Flash-, Hardware- oder Messarbeiten an einem realen C64 durchgeführt.
- Die Zielspieldauer von 45–60 Minuten und langfristiger Spielspaß bleiben
  Gegenstand menschlicher Spieltests. Es handelt sich um eine spielbare erste
  Vollversion mit automatisiert geprüfter Anfangsbalance.
