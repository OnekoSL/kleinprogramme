# Abnahme – Kaiser III

## Browser und Quellstand v3 vom 5. Dezember 2026

Die aktuelle Browserfassung umfasst zwei Generationen und 60 Jahre, Wahlen
nach Jahr 30 und 60 mit dauerhaft gespeicherter erster Wahl, Kaiseramt mit Hofstaat und Ereignissen, Gebäudeflächen
und variable Märkte. **Elf Engine-Tests und 19.979 native C-Prüfungen** bestanden,
einschließlich 200 KI- und 120 Vergleichspartien mit jeweils 60 Jahren. Zwei
vollständige Partien stimmen zwischen WebAssembly und einer unabhängig
kompilierten nativen C-Referenz überein. Details stehen in
[Entwicklung und Tests](ENTWICKLUNG.md#regelversion-3-im-browser-prüfen).

## C64-Build v3 vom 5. Dezember 2026

Die mitgelieferte Diskette und PRG-Datei sind auf **Version 3 mit 60 Jahren**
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

Aktuelle Artefakthashes stehen in [dist/SHA256SUMS](../dist/SHA256SUMS).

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

Screenshots und Protokolle stehen lokal unter `build/vice/`, insbesondere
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
