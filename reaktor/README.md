# Reaktor: Läuft doch! — Hebelversion

Ein TIC-80-Endlosspiel mit drei dauerhaften Hebelstellungen: Brennstäbe, Kühlung und Turbinendampf. Jeder Hebel hat **klein, mittel und viel**. Halte Temperatur und Druck unter Kontrolle und liefere die geforderte elektrische Leistung.

Die fiktive Bastelmaschine verwendet ein bewusst abstraktes Spielmodell: **Brennstäbe → Temperatur → Druck → Turbine → Leistung**. „Klein“ am Brennstabhebel bedeutet ausgefahren, „viel“ bedeutet eingefahren. Eingefahrene Stäbe erzeugen mehr Wärme; ausgefahrene bremsen den Reaktor. Das ist die vereinbarte Spielmechanik, keine physikalische Reaktorsimulation.

## Start und Bedienung

[TIC-80 1.3.1](https://github.com/nesbox/TIC-80/releases/tag/v1.3.1) herunterladen und die fertige Cartridge [reaktor.tic](carts/reaktor.tic) in das TIC-80-Fenster ziehen. An der TIC-80-Konsole `run` eingeben. Die kostenlose Version reicht aus.

Unter Windows alternativ [Start Reaktor TIC-80.cmd](Start%20Reaktor%20TIC-80.cmd) doppelklicken. Der Starter findet `tic80.exe` über `PATH` oder über den vollständigen Pfad in der Umgebungsvariable `TIC80_EXE`.

| Eingabe | Wirkung |
| --- | --- |
| Enter / Startschalter | Neue Partie; nach dem Ausfall erneut spielen |
| 1 | Brennstäbe: mittel → viel → klein → mittel |
| 2 | Kühlung: dieselbe Folge |
| 3 | Turbine: dieselbe Folge |
| Maus | Gewünschte Stellung direkt unten am jeweiligen Hebel anklicken |
| Maus über Hebel | Wirkung anzeigen |
| P / Pause oben rechts | Pause und Fortsetzen |
| M | Ton umschalten; Einstellung bleibt gespeichert |
| Esc / F11 | TIC-80-Menü / Vollbild |

Alle Hebel beginnen auf mittel und bleiben bis zum nächsten Eingriff in ihrer Stellung. Es gibt keine Wartezeiten. Gehaltene Tasten schalten nicht weiter; gehaltene Maustasten erzeugen keine weiteren Eingriffe. Während der Pause bleiben Zeit, Wärme, Druck, Stromanforderung und Störungen stehen; Hebel können dann nicht geändert werden. Start und Neustart lösen keine Hebeländerung aus.

## Spielregeln

- **Brennstäbe:** Mehr Einfahren erhöht die Wärmeerzeugung verzögert. Auch die Temperatur reagiert träge. Wer eine hohe Stromanforderung erst beim Eintreffen bemerkt, muss die Verzögerung überbrücken.
- **Kühlung:** Mehr Kühlung senkt die Temperatur. Zu starkes Kühlen verringert die Dampfproduktion und damit die verfügbare Leistung.
- **Turbine:** Weiter öffnen erhöht die Leistung sofort, verbraucht aber schneller Druck. Viel Strom lässt sich nur halten, wenn genug Wärme neuen Druck erzeugt.
- **Leistung / Soll:** Energie ist kein unabhängig auffüllbarer Vorrat. Die Leistung entsteht aus Temperatur und dem durch die Turbine strömenden Dampf. Die weiße Markierung im Leistungsbalken zeigt das Soll.

Temperatur und Druck beginnen bei 50 und bleiben zwischen 0 und 100. Grün ist 25–75, rot bei höchstens 10 oder mindestens 90. Vier durchgehende Sekunden im roten Bereich sind erlaubt; danach verliert die Maschine 25 Integritätspunkte pro Sekunde. Beim Verlassen des roten Bereichs startet die Schonzeit neu. Integrität wird nicht repariert; bei null endet die Partie.

Die erste Stromanforderung beträgt 24 Leistungspunkte. Alle 30 Sekunden wird sie auf 20, 28, 36 oder 42 geändert, ohne direkte Wiederholung derselben Anforderung. Das nächste Soll wird zehn Sekunden vorher angezeigt. Das aktuelle Soll läuft mit einem Punkt pro Sekunde zum neuen Wert: Der Verbraucher springt nicht schlagartig um. Eine Unterversorgung von höchstens drei Punkten wird toleriert. Fehlen länger als acht Sekunden mehr als drei Punkte, entstehen 12,5 Integritätspunkte Schaden pro Sekunde. Temperatur-/Druckschaden und Versorgungsschaden werden nicht addiert; es gilt der höhere Satz. Wieder ausreichende Leistung setzt den Versorgungstimer zurück. Eine kommende Anforderung bleibt auch bei aktueller Unterversorgung sichtbar.

Alle 25 Sekunden beginnt eine sechssekündige Störung, angekündigt fünf Sekunden vorher. Möglich sind Temperatur +1/s, Druck +1/s, Turbinenleistung −30 % oder halbierte Kühlung. Dieselbe Störung kommt nicht direkt erneut. Eine zusätzliche Grundwärme steigt alle 30 Sekunden leicht und erreicht nach fünf Minuten ihr Maximum. So müssen dauerhafte Einstellungen nachgeführt werden.

Die Betriebszeit ist der Rekord. Die Hebelversion verwendet **`sludzuweit-reaktor-tic80-v2`**: Die frühere Maßnahmenversion hat andere Regeln, deshalb beginnt diese Version mit einem eigenen Rekord und eigener Tonpräferenz. Laufende Partien werden nicht gespeichert. Lichter bleibt unabhängig.

## Modell und Entwicklung

[game.lua](game.lua) ist die bearbeitbare Quelle. `R.new(seed)`, `R.setLever(state, index, level)` und `R.step(state)` trennen die Simulation von Eingaben und Darstellung. Die Zustände verwenden zwei Messwerte `v` (Temperatur, Druck), die träge Wärme `heat`, drei Hebel `levers`, die abgeleitete `power` und die aktuelle/geplante Anforderung. Ein Schritt entspricht 1/60 Sekunde. Gleicher Seed und gleiche Eingriffe ergeben dieselben Störungen und Anforderungen.

Die Modellparameter in Spielpunkten:

| Hebel | Klein | Mittel | Viel |
| --- | ---: | ---: | ---: |
| Zielwert der Wärmeerzeugung | 30 | 65 | 100 |
| Kühlwirkung pro Sekunde | 0,4 | 1,6 | 2,2 |
| Turbinenöffnung | 0,18 | 0,45 | 0,85 |

Wärmeerzeugung nähert sich mit einer Zeitkonstante von acht Sekunden dem Brennstab-Zielwert. Die Temperaturänderung pro Sekunde ist `(heat − Temperatur) / 12 + 0,8 × Faktor − Kühlung`. Der Faktor steigt von 1 bis maximal 2. Dampfstrom ist `Druck × Turbinenöffnung`; Druckänderung ist `max(0, Temperatur − 25) × 0,09 − Dampfstrom × 0,08 − 0,15`. Leistung ist `Dampfstrom × (0,7 + 0,006 × Temperatur)`, gegebenenfalls reduziert durch die Turbinenstörung. Die endgültigen Messwerte werden auf 0–100 begrenzt.

Die Befehle laufen im Ordner `reaktor`.

```powershell
node build.js
node test.js
python -m pip install Pillow
python render-preview.py
```

Der Build erzeugt aus `game.lua` die Cartridge einschließlich Dreieckwelle und zwei Soundeffekten. Für die Tests muss TIC-80 in `PATH` stehen oder als vollständiger Programmpfad in `TIC80_EXE` gesetzt sein. Der Vorschaukonverter liest die Ausgabe der Tests und benötigt Python mit Pillow.

## Prüfung

Am **07.10.2026** im echten TIC-80-Lua-Interpreter geprüft:

- Dauerhafte Hebelstellungen, Brennstabträgheit, Kühlwirkung, sofortige Leistungsänderung und Druckverbrauch.
- Temperatur-/Druckgrenzen, viersekündige Schonzeit, achtsekündige Versorgungsschonzeit, nicht addierter Schaden und Erholung der Timer.
- Reproduzierbare Störungen und Stromanforderungen, zeitliche Grenzen sowie begrenzte Änderung des Sollwerts.
- Alle neun Maus-Trefferflächen mit nachgebildeten Eingaben, Tastaturfolge, gehaltene Eingaben, gesperrte Hebel während der Pause und tatsächliche Produktions-Spielschleife.
- Neustart, Rekord und Tonumschaltung, einschließlich Wiederherstellung in einem zweiten TIC-80-Prozess mit eigener Test-Speicherkennung.
- Sounddaten sowie native Bilder von Start, Normalbetrieb, Vorwarnung, Pause, Gefahr und Ergebnis.

**Balance:** Eine vorausschauende Teststrategie überlebt Seeds 1–10 jeweils zehn Minuten mit 100 % Integrität. Sie berücksichtigt das angekündigte Soll, steuert die Wärme über Temperaturfeedback und wählt die kleinste Turbinenöffnung, die die aktuelle Anforderung mit Reserve deckt; bei hohem Druck öffnet sie stärker. Dauerhaft alle Hebel auf „viel“ führt bei Seed 1 nach **2:16 Minuten** zum Ausfall. Diese Prüfungen belegen Spielbarkeit, nicht das subjektive Schwierigkeitsgefühl.

[preview-native.png](preview-native.png) zeigt sechs direkt aus dem TIC-80-Framebuffer gelesene Bildschirmzustände. Die Darstellung wurde visuell geprüft. Echte Maus-/Tastaturbedienung und hörbare Ausgabe bleiben manuell zu prüfen: Bei der ursprünglichen Fensterprüfung lieferte Computer Use nach zwei Versuchen Aufnahme-Timeouts. Die aktuellen Eingabetests verwenden simulierte Eingaben im echten Lua-Interpreter.

Zum manuellen Abschluss: Jeden Hebel per Maus und Taste ändern, Pause und Ton testen, die nächste Stromanforderung vorbereiten, eine Störung abwarten und nach einem Ausfall neu starten. Danach das Spiel schließen und neu öffnen, um Rekord und Tonpräferenz zu prüfen.
