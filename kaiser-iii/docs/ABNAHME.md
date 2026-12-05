# Abnahme – Kaiser III

## Browser und Quellstand v3 vom 5. Dezember 2026

Die aktuelle Browserfassung umfasst zwei Generationen und 60 Jahre, Wahlen
nach Jahr 30 und 60 mit dauerhaft gespeicherter erster Wahl, Kaiseramt mit Hofstaat und Ereignissen, Gebäudeflächen
und variable Märkte. **Elf Engine-Tests und 19.979 native C-Prüfungen** bestanden,
einschließlich 200 KI- und 120 Vergleichspartien mit jeweils 60 Jahren. Zwei
vollständige Partien stimmen zwischen WebAssembly und einer unabhängig
kompilierten nativen C-Referenz überein. Details stehen in
[Entwicklung und Tests](ENTWICKLUNG.md#regelversion-3-im-browser-prüfen).

Die mitgelieferte C64-Diskette und PRG-Datei sind weiterhin die historische
**Fassung v1 mit 30 Jahren**. Für v3 wurden keine C64-Binärdateien erzeugt und
keine VICE-, Hardware- oder C64-Zyklusprüfung durchgeführt. Die nachfolgenden
Abnahmeergebnisse gelten ausschließlich für die damalige C64-Fassung v1.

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
