# Kaiser III (2026)

In diesem eigenständig entwickelten Wirtschaftsspiel regieren vier
Fürsten über zwei Generationen 60 Jahre, handeln mit Getreide und Land und konkurrieren um die Stimmen
von fünf Kurfürsten. Bis zu vier Menschen wechseln sich am selben Gerät ab.
Die übrigen Fürsten übernimmt der Computer mit drei verschiedenen Strategien.

**Version 8 – veröffentlicht am 5. Dezember 2026:** Alle drei Jahre kannst du eine geheime
Intrige, einen Geleitschutz oder einen Boykott gegen ein anderes Land planen
oder ausdrücklich nichts tun. Die drei aktiven Taktiken schlagen einander
im Kreis; tatsächlicher Einsatz, Schaden und Erstattungen stehen im Bericht.
Der geprüfte Buildstand und die lokalen Testnachweise stehen in
[Abnahme](docs/ABNAHME.md). Die folgenden Regeln beschreiben den veröffentlichten Stand.

## Im Browser spielen

Starte [Kaiser III online](https://onekoswork.com/spiele/kaiser-iii/).

Für die Offline-Fassung öffne [web/index.html](web/index.html) in einem aktuellen Browser. Die Partie
läuft offline und verwendet den gemeinsamen C-Regelquelltext mit 60 Jahren,
Bankanlagen und sieben Gebäuden. Für neue Regeln muss auch die zugehörige
WASM-Datei neu gebaut sein. Die C64-Artefakte und ihre jeweiligen Prüfungen sind
in der Abnahme getrennt nach Version dokumentiert.

Wähle im Startmenü die Anzahl der Mitspielenden oder beobachte vier
Computerfürsten. Im Jahresplan stehen positive Handelsmengen für Käufe und
negative für Verkäufe.

Unter **Spielstände** stehen drei lokale Speicherplätze bereit. Speichern ist
am Jahresanfang möglich. Die Speicherplätze gehören zum verwendeten Browser und
Profil. Bei direkt geöffneten Dateien kann auch der Dateipfad eine Rolle spielen.

## Auf dem C64 oder in VICE spielen

Die **lokal geprüfte C64-Fassung v8 mit 60 Jahren** enthält beide Wahlen,
Gebäudeflächen, wechselnde Märkte, Landesereignisse, das Kaiseramt mit Hofstaat
und Finanzregeln mit Geldanlage und Gebäudeverkauf. Dorf, Palast und Kirche
ergänzen die vier bisherigen Gebäude.
[D64-Diskette](dist/KaiserIII.d64), [einzelne PRG-Datei](dist/kaiser3.prg) und
[SHA-256-Prüfsummen](dist/SHA256SUMS) stehen im Repository bereit.
Die [Vorstellungsseite mit C64-Downloads](https://onekoswork.com/spiele/kaiser-iii/vorstellung.html#c64-downloads)
bietet außerdem das Paket mit Anleitung und Bilder aus dem Spiel.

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
| A | In jedem dritten Jahr Taktik und Gegner wählen; 0 bedeutet nichts tun |
| 3 | Getreidehandel: positive Zahl kaufen, negative verkaufen |
| 4 | Landhandel: positive Zahl kaufen, negative verkaufen |
| 5 | Bau/Verkauf öffnen; N blättert, V wechselt die Aktion, 1–7 wählen das Gebäude, 0 löscht den Auftrag |
| 6 | Finanzmenü: 1 für Kredit/Tilgung, 2 für Anlage/Entnahme |
| 7 | Vorschau unter durchschnittlichen Bedingungen |
| 8 / 9 / 0 | Markt / eigenes Land / Kurfürsten |
| RETURN | Aufträge prüfen und nach Rückfrage abgeben |

**Z** bricht Zahleneingaben und Untermenüs ab; Löschen korrigiert die letzte
Ziffer. Ganze Steuersätze wie 18 Prozent werden unverändert übernommen.
Im Finanzmenü bedeuten positive Zahlen Kreditaufnahme beziehungsweise Einzahlung,
negative Zahlen Tilgung beziehungsweise Entnahme. Jede Finanzaktion ist auf
4.000 Taler pro Jahr begrenzt; insgesamt können bis zu 60.000 Taler angelegt werden.
Zu große Handels- oder Finanzaufträge werden vor der Bestätigung angepasst und
erneut angezeigt. Eine bereits abgegebene Jahresentscheidung kann nicht mehr
geändert werden. Speichern ist nur am Jahresanfang möglich.

## Die ersten Jahre

Beginne mit 20 Prozent Steuern und normaler Versorgung. Sieh dir vor einem Bau
die Vorräte und die Vorschau an. Eine Mühle verbessert die nächste Ernte;
ein Speicher hilft gegen Verderb. Halte Geld für eine schlechte Ernte zurück.
Das Land benötigt Arbeitskräfte und Saatgut, nicht nur eine große Fläche.
Alle sieben Gebäude haben drei Ausbaustufen. Baupreis und jährlicher Unterhalt
sind jeweils der Tabellenwert mal Stufe zum Quadrat; Land wird je Stufe belegt.

| Gebäude | Baupreis-Basis | Unterhalt-Basis | Land je Stufe |
|---|---:|---:|---:|
| Kornspeicher | 180 | 3 | 10 |
| Mühle | 220 | 5 | 20 |
| Markthalle | 260 | 6 | 15 |
| Hospital | 180 | 4 | 10 |
| Dorf | 300 | 6 | 25 |
| Palast | 600 | 20 | 30 |
| Kirche | 240 | 5 | 15 |

Diese Fläche fehlt sofort beim Kornanbau. Prüfe deshalb vor dem Ausbau die
verbleibende Ackerfläche. Korn- und Landangebote schwanken
von Jahr zu Jahr; der Markt zeigt die für dieses Jahr verfügbaren Mengen.

Die Vorschau ist **keine Zusage**: Sie unterstellt eine durchschnittliche Ernte,
vollständige Handelsausführung und kein Zufallsereignis. Die Außenmarktmenge ist
begrenzt. Neubauten wirken erst im Folgejahr. Beim Verkauf entfällt die oberste
Gebäudestufe sofort; sie bringt 60 Prozent ihres Baupreises zurück und gibt
ihre Fläche frei. Im selben Jahr sind freiwilliger Bau und Verkauf ausgeschlossen.

Ein Dorf senkt den normalen Kornbedarf je Stufe um acht Prozent der Einwohnerzahl;
erst danach wird die gewählte Ration berechnet. Bei gesunder Versorgung erhöht
es positives Bevölkerungswachstum um einen halben Prozentpunkt je Stufe. Kredit- und
Kapazitätsgrenzen gelten weiterhin. Ein Palast bringt je Stufe fünf zusätzliche
Punkte im Jahreswert des Reichsverwalters, hat aber hohen Unterhalt. Eine Kirche
erhöht die Zufriedenheit jährlich um einen Punkt je Stufe. Zufriedenheit und
Kurfürstenwerte bleiben auf 100 begrenzt. Vorschau und Jahresbericht nennen die
tatsächlich wirksamen Beiträge; Neubauten beginnen damit erst im Folgejahr.

Gebäude bringen auch seltene Risiken: Rattenplage im Speicher, Mühlenbrand,
Marktkrise, ein überlastetes Hospital, Pest im Dorf, soziale Unruhen am Palast
und Hexenverfolgung im Umfeld der Kirche. Sie ersetzen ein gewöhnliches
Ereignis in den bestehenden Ereignisjahren; zusätzliche Ereignisrunden entstehen
nicht. Höhere Gebäudestufen erhöhen die Wahrscheinlichkeit, Gebäude werden
dabei nicht zerstört. Der Bericht weist die tatsächlichen Folgen aus.

Geldanlagen erhalten jährlich 5 Prozent Zinsen, die auf dem Anlagekonto bleiben.
Kredite kosten 10 Prozent. Unbezahlte Pflichtkosten erhöhen den Kredit;
einen getrennten Rückstand gibt es nicht mehr. Übersteigt der Kredit am Jahresende
40 Prozent der Einwohnerzahl, wird die Überschreitung automatisch getilgt:
zuerst aus der Kasse, dann aus der Anlage, anschließend durch den Verkauf von
Gebäudestufen, Korn und freiem Land. Mindestens 50 Land und bebaute Flächen
bleiben geschützt. Reicht der gesamte verkaufbare Besitz nicht aus, bleibt die
Restschuld bestehen. Der Finanzbericht zeigt Zinsen, Verkäufe und Tilgung getrennt.

Unzufriedenheit unter 40 senkt die landwirtschaftliche Produktivität. Dauerhaft
hohe Steuern können deshalb sowohl Wachstum als auch Erträge zerstören.
80 Prozent Versorgung verursachen auch dann Unterversorgung, wenn die geplante
Ration vollständig verteilt wurde. Niemand scheidet vorzeitig aus. Eine
Kreditüberschreitung belastet die Zufriedenheit und hält positives Wachstum auf.
Die 120-Prozent-Ration wird auf ganze Kornmengen aufgerundet. Bei ausreichendem
Vorrat erreicht sie deshalb auch bei einem ungeraden Normalbedarf den vollen
Zufriedenheitsbonus von drei Punkten.

## Geheime Aktionen

In den Jahren 3, 6, 9 bis einschließlich 60 darf jedes Land eine Taktik und ein
anderes Land als Ziel wählen. **Nichts tun** kostet nichts. Intrige schlägt
Geleitschutz, Geleitschutz schlägt Boykott und Boykott schlägt Intrige.
Gleiche Taktiken wehren einander ab; jede aktive Taktik schlägt nichts tun.
Deine finanzierte Taktik verteidigt dich auch gegen andere Angreifer.

Ein aktiver Versuch kostet 40 Taler aus der nach allen Jahrespflichten
verbleibenden Kasse. Reicht sie nicht, entfällt der Versuch samt Abwehrwirkung.
Ein Erfolg vernichtet höchstens 80 Taler der Zielkasse; du erhältst dieses
Geld nicht. Jedes Ziel erleidet höchstens einen Treffer je Aktionsphase.
Bei mehreren überlegenen Angreifern wechselt die Priorität unter den drei
Gegnern dieses Ziels; weitere überlegene Angreifer erhalten ihren Einsatz zurück.
Abgewehrte Versuche kosten weiterhin 40 Taler.

Die vorherigen Taktiken sind öffentlich. Aktuelle Aufträge bleiben bis zum
Jahresabschluss geheim. **Die Vorschau enthält keine Aktionen.** Der gesonderte
Bericht zeigt das Ergebnis, deinen tatsächlichen Einsatz, verursachten und
erlittenen Schaden. Eigener Einsatz und eingehender Schaden sind bereits in
den Jahreskosten enthalten. Auf dem C64 öffnet **A** die Auswahl; der Jahresplan
zeigt danach deine Taktik und dein Ziel. Zwischen Aktionsphasen ist A ohne Wirkung.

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
Version 8 lädt die alten 210-, 237-, 245- und 257-Byte-Dateien und speichert
265 Bytes mit Versionskennung 8. Bei Versionen 1–3 werden Kredite und Rückstände
verlustfrei zusammengefasst und die Geldanlage beginnt bei null. Version 4
behält vorhandene Anlagen und Kredite. Dorf, Palast und Kirche starten bei
Spielständen bis Version 4 mit Stufe null. Versionen 5 bis 7 behalten alle sieben
Gebäudestufen unverändert. Die gesicherte Originaldiskette behalten.

Die Formatgeschichte: Versionen 1/2 verwenden 210 Bytes, Version 3 ergänzt die
zweite Generation in 237 Bytes, Version 4 die Finanzregeln in 245 Bytes und
Version 5 die drei zusätzlichen Gebäude in 257 Bytes. Version 6 behält diese
Datenstruktur bei und kennzeichnet die neuen Ereignis-, Rations- und KI-Regeln.
Version 7 verwendet weiterhin 257 Bytes und kennzeichnet die geänderten
Dorfwerte sowie die geringere Speichervorliebe des Verwalters. Geladene
Altpartien folgen ab der nächsten Planung den neuen Regeln; gespeicherte
Bestände, Wahlwerte und Ereignis-Zufallszustand bleiben beim Laden erhalten.
Version 8 ergänzt vier vorherige Taktiken und einen getrennten privaten
Taktik-Zufallszustand auf 265 Bytes. Altstände beginnen mit viermal nichts tun;
die neue Zufallsquelle wird deterministisch aus dem erhaltenen Zustand abgeleitet.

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

Der Quellstand verwendet Regelversion 8. Neu gebaute Browser-Spielstände werden
als Version 8 gespeichert; Versionen 1 bis 7 lassen sich weiter laden. Alte aktive Partien
werden auf 60 Jahre erweitert; bereits abgeschlossene 30-Jahre-Partien bleiben
abgeschlossen. Der Stand der C64-Binärdateien unter `dist/` ist in der Abnahme
dokumentiert. Vorhandene Arbeitsdisketten unter `spielstand/` werden beim Build
nicht verändert; sie können noch das ältere Programm enthalten.
