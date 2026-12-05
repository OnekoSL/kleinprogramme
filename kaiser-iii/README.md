# Kaiser III (2026)

In diesem eigenständig entwickelten Wirtschaftsspiel regieren vier
Fürsten über zwei Generationen 60 Jahre, handeln mit Getreide und Land und konkurrieren um die Stimmen
von fünf Kurfürsten. Bis zu vier Menschen wechseln sich am selben Gerät ab.
Die übrigen Fürsten übernimmt der Computer mit drei verschiedenen Strategien.

## Im Browser spielen

Öffne [web/index.html](web/index.html) in einem aktuellen Browser. Die Partie
läuft offline und verwendet den gemeinsamen C-Regelquelltext in der aktuellen
Version 3 mit 60 Jahren. Die mitgelieferte C64-Diskette verwendet dieselben
Regeln und wurde am 5. Dezember 2026 neu gebaut.

Wähle im Startmenü die Anzahl der Mitspielenden oder beobachte vier
Computerfürsten. Im Jahresplan stehen positive Handelsmengen für Käufe und
negative für Verkäufe.

Unter **Spielstände** stehen drei lokale Speicherplätze bereit. Speichern ist
am Jahresanfang möglich. Die Speicherplätze gehören zum verwendeten Browser und
Profil. Bei direkt geöffneten Dateien kann auch der Dateipfad eine Rolle spielen.

## Auf dem C64 oder in VICE spielen

Die mitgelieferte **C64-Fassung v3 mit 60 Jahren** enthält beide Wahlen,
Gebäudeflächen, wechselnde Märkte, Landesereignisse und das Kaiseramt mit Hofstaat.
[D64-Diskette](dist/KaiserIII.d64), [einzelne PRG-Datei](dist/kaiser3.prg) und
[SHA-256-Prüfsummen](dist/SHA256SUMS) stehen im Repository bereit.

1. Lade [GTK3VICE 3.10 für Windows](https://github.com/VICE-Team/svn-mirror/releases/download/3.10.0/GTK3VICE-3.10-win64.zip) herunter und entpacke es nach `tools/vice`, sodass `tools/vice/bin/x64sc.exe` vorhanden ist. Für eine vorhandene Installation kann `KAISER_VICE_DIR` auf ihren Hauptordner zeigen.
2. Öffne [Kaiser III starten.cmd](Kaiser%20III%20starten.cmd). VICE startet einen PAL-C64 mit einer 1541. Die erste Ladephase läuft beschleunigt und danach gilt normale Geschwindigkeit.

Die Startdatei kopiert [dist/KaiserIII.d64](dist/KaiserIII.d64) beim ersten Start nach `spielstand/KaiserIII.d64`. Weitere Starts verwenden diese Arbeitsdiskette mit den gespeicherten Partien.

Auf einem C64 oder in einem anderen Emulator die Diskette in Laufwerk 8 einlegen und das Programm laden.

```basic
LOAD"*",8,1
RUN
```

### C64-Steuerung

- **1 Neues Spiel:** Anzahl menschlicher Spieler eingeben, mit RETURN bestätigen.
  RETURN ohne Eingabe übernimmt den angezeigten Wert. Die übrigen Plätze sind KI.
- **2 Spiel laden:** Einen der drei Speicherplätze auswählen.
- **3 So wird gespielt:** Die integrierte Kurzanleitung lesen.
- **4 Computer beobachten:** Vier Computerfürsten regieren; Jahresberichte werden
  mit RETURN weitergeschaltet.

Am Jahresanfang zeigen **1–4** die Länder, **5** den Markt und **6** die
Kurfürsten. **S** speichert, **L** lädt, **H** öffnet die Hilfe, **M** kehrt nach
Rückfrage zum Hauptmenü zurück. **RETURN** beginnt die Planung.

Menschliche Spieler übernehmen nacheinander die Tastatur. Während der Planung:

| Taste | Entscheidung |
|---|---|
| 1 | Steuern zwischen 0 und 40 Prozent, in einzelnen Prozentpunkten |
| 2 | Versorgung wechseln: 80, 100 oder 120 Prozent |
| 3 | Getreidehandel: positive Zahl kaufen, negative verkaufen |
| 4 | Landhandel: positive Zahl kaufen, negative verkaufen |
| 5 | Ein Gebäude ausbauen oder mit 0 keinen Bau wählen |
| 6 | Kredit aufnehmen (+) oder Schulden tilgen (-) |
| 7 | Vorschau unter durchschnittlichen Bedingungen |
| 8 / 9 / 0 | Markt / eigenes Land / Kurfürsten |
| RETURN | Aufträge prüfen und nach Rückfrage abgeben |

**Z** bricht Zahleneingaben und Untermenüs ab; Löschen korrigiert die letzte
Ziffer. Ganze Steuersätze wie 18 Prozent werden unverändert übernommen.
Zu große Handels- oder Kreditaufträge werden vor der Bestätigung angepasst und
erneut angezeigt. Eine bereits abgegebene Jahresentscheidung kann nicht mehr
geändert werden. Speichern ist nur am Jahresanfang möglich.

## Die ersten Jahre

Beginne mit 20 Prozent Steuern und normaler Versorgung. Sieh dir vor einem Bau
die Vorräte und die Vorschau an. Eine Mühle verbessert die nächste Ernte;
ein Speicher hilft gegen Verderb. Halte Geld für eine schlechte Ernte zurück.
Das Land benötigt Arbeitskräfte und Saatgut, nicht nur eine große Fläche.
Gebäude belegen je Stufe 10 Land (Kornspeicher), 20 (Mühle), 15 (Markthalle)
oder 10 (Hospital). Diese Fläche fehlt sofort beim Kornanbau. Prüfe deshalb
vor dem Ausbau die verbleibende Ackerfläche. Korn- und Landangebote schwanken
von Jahr zu Jahr; der Markt zeigt die für dieses Jahr verfügbaren Mengen.

Die Vorschau ist **keine Zusage**: Sie unterstellt eine durchschnittliche Ernte,
vollständige Handelsausführung und kein Zufallsereignis. Die Außenmarktmenge ist
begrenzt. Gebäudewirkungen beginnen erst im Folgejahr.

Unzufriedenheit unter 40 senkt die landwirtschaftliche Produktivität. Dauerhaft
hohe Steuern können deshalb sowohl Wachstum als auch Erträge zerstören.
80 Prozent Versorgung verursachen auch dann Unterversorgung, wenn die geplante
Ration vollständig verteilt wurde. Niemand scheidet vorzeitig aus; Schulden und
Rückstände bleiben jedoch bestehen.

## Gewinnen

Nach dem 30. Jahresbericht folgt die erste Kaiserwahl. Der Erbe übernimmt die
bisherigen Güter und Verpflichtungen; nach Jahr 60 folgt die Nachfolgewahl.
Der Kaiser erhält in der zweiten Generation jährlich 180 Taler, muss aber
einen Hofstaat mit 120 Talern zuzüglich Einwohnern / 25 unterhalten. Eigene
Hofereignisse reichen von Reichstribut bis zum Grenzkrieg. Gewöhnliche und
kaiserliche Ereignisse treten in unregelmäßigen Abständen von zwei oder drei
Jahren auf.

Die Kurfürsten vergleichen bei jeder Wahl die
letzten fünf Jahre: Finanzen, Versorgung, Zufriedenheit, Ausbau und Bevölkerung.
Drei Stimmen reichen zum Sieg. Ohne Mehrheit folgt eine Stichwahl; bei
Stimmengleichheit entscheidet der Gesamtwert, bei völliger Gleichwertigkeit
wird die Kaiserwürde geteilt. Die Zwischentabelle und aktuelle Unterstützung
sind jederzeit einsehbar.

Adelstitel werden ab einem Jahresdurchschnitt von 45 / 60 / 75 Punkten verliehen:
Graf, Fürst, Herzog. Sie bleiben erhalten, geben keine Boni und sperren niemanden
von der abschließenden Wahl aus.

## C64-Spielstände und Updates

Jeder Speicherplatz verwendet zwei kleine SEQ-Dateien. Das Spiel schreibt in die
ältere Hälfte und liest sie zur Kontrolle zurück; die zuletzt gültige Hälfte
bleibt erhalten. Bei einer beschädigten neuen Hälfte wird beim Laden die ältere
gültige Fassung verwendet. Eine solche Rückkehr kann entsprechend ein älteres
Spieljahr laden. Fehler bei Schreibschutz, voller Diskette oder falscher
Dateiversion werden angezeigt.

Zum Sichern VICE schließen und die Arbeitsdiskette kopieren. Nicht zwei
Emulatoren gleichzeitig auf dieselbe Arbeitsdiskette schreiben lassen.
Ein Neubau ersetzt nur `dist/KaiserIII.d64`, nicht die Arbeitskopie. Für eine neue
Programmversion die bisherige Arbeitsdiskette zuerst sichern und umbenennen;
beim nächsten Start entsteht eine frische Arbeitskopie. Alte Spielstände bleiben
auf der gesicherten Diskette.

Zum Übernehmen alter Spielstände die SEQ-Dateien `K3-1-A`/`K3-1-B` bis
`K3-3-A`/`K3-3-B` mit einem Disketteneditor auf die neue Arbeitsdiskette kopieren.
Das neue Programm lädt die alten 210-Byte-Dateien und speichert danach im
237-Byte-Format. Die gesicherte Originaldiskette behalten.

## Entwicklung und Nachweise

- [Vollständiges Regelwerk und Zahlen](docs/REGELN.md)
- [Build, Architektur und Tests](docs/ENTWICKLUNG.md)
- [Abnahme und bekannte Grenzen](docs/ABNAHME.md)
- [Quelltext](src/)

Die Spieldauer der neuen 60-Jahre-Partie ist noch durch menschliche Spieltests
zu bestimmen. Automatisierte Partien prüfen Funktionsfähigkeit und erste Balance,
ersetzen aber keinen solchen Spieltest. Echte C64-Hardware wurde nicht geprüft.

### Browser-Regelkern neu bauen

Der Browser verwendet WebAssembly aus den C-Quellen in `src/`. Mit Node.js und
Zig 0.14.1 im `PATH` lässt sich `web/engine-data.js` neu erzeugen. Führe den
Befehl im Projektordner `kaiser-iii` aus.

```text
node web/build-engine.mjs
```

`node --test web/engine.test.js` prüft Spielstände, Auftragsgrenzen und zwei
vollständige Partien gegen eine separat kompilierte C-Referenz sowie
Gebäudeflächen, variable Märkte und das Weiterladen älterer Spielstände.

Der Quellstand verwendet Regelversion 3. Browser-Spielstände werden als Version
3 gespeichert; Versionen 1 und 2 lassen sich weiter laden. Alte aktive Partien
werden auf 60 Jahre erweitert; bereits abgeschlossene 30-Jahre-Partien bleiben
abgeschlossen. Die C64-Binärdateien unter `dist/` sind ebenfalls auf Version 3
aktualisiert. Vorhandene Arbeitsdisketten unter `spielstand/` werden beim Build
nicht verändert; sie können noch das ältere Programm enthalten.
