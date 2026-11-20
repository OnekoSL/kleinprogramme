# Lichter für PICO-8

`lichter.p8` ist eine eigenständige PICO-8-Cartridge. Zum Spielen wird nur diese Datei und eine installierte PICO-8-Laufzeit benötigt. Internet, Browser, Node.js, Python und die Dateien der Webversion werden beim Spielen nicht benötigt.

## Start

1. `lichter.p8` in das PICO-8-Fenster ziehen.
2. In der PICO-8-Konsole `run` eingeben.

Alternativ unter Windows `Start Lichter PICO-8.cmd` doppelklicken. Der Starter sucht PICO-8 im PATH, neben der Startdatei und in den üblichen Programmordnern. Bei einer anderen Installation die `pico8.exe` auf die Startdatei ziehen. PICO-8 wird mit `-run` und dem vollständigen Pfad zur Cartridge gestartet.

Die Ladeverfahren und Standardtasten sind im [offiziellen PICO-8-Handbuch](https://www.lexaloffle.com/dl/docs/pico-8_manual.html) beschrieben.

## Bedienung

| Eingabe | Wirkung |
| --- | --- |
| Pfeiltasten / Steuerkreuz | Feld auswählen; am linken/rechten Rand zur vorherigen/nächsten Ebene wechseln |
| Z / O-Taste des Controllers | Schalten; nach dem Erfolg zur nächsten Runde |
| X / X-Taste des Controllers | Letzten Zug zurücknehmen |
| Enter / P | Pausenmenü: Runde neu, Ebenen ausprobieren, regulären Spielstand fortsetzen |

Im Spielfeld stehen nur Runde, Zugzahl, Ebenennummern und Symbole. Das ausgewählte Feld zeigt die betroffenen Nachbarn als kleines Kreuz und die betroffenen Felder anderer Ebenen als Ring. Ein Klick schaltet das Kreuz der eigenen Ebene und das entsprechende Feld auf jeder direkt benachbarten Ebene. Alle Ebenen müssen gleichzeitig dunkel sein. Es gibt keine Maussteuerung.

## Umfang und Fortschritt

- Gleiche Staffelung wie im Browserspiel: zwei Ebenen ab Runde 25, drei ab 50 und vier ab 85; größere 4 × 4-Bretter ab 35, 65 und 105.
- 160 fest vorbereitete Rätsel mit exakt geprüfter Mindestzugzahl. Ein Stern am Rundenende kennzeichnet die optimale Lösung.
- Nach Runde 160 entstehen Varianten aus den letzten 24 Rätseln durch Drehen, Spiegeln und Umkehren der Ebenenfolge. Ihre Mindestzugzahl bleibt 24. Die Rundennummer ist aus Rücksicht auf den PICO-8-Zahlenbereich bei 32.000 begrenzt.
- Der Spielstand wird automatisch über `cartdata` gespeichert, einschließlich des aktuellen Bretts und der letzten 96 rückgängig machbaren Züge. Der Zähler erlaubt maximal 32.760 Züge pro Runde; danach bleibt Zurücknehmen oder Neustarten möglich.
- Proberunden aus dem Pausenmenü verändern den regulären Spielstand nicht. Mit „fortsetzen“ geht es zum gespeicherten Spiel zurück.
- PICO-8 und Browser haben getrennte Spielstände; eine automatische Übernahme findet nicht statt.

## Entwicklung und Prüfung

`game.lua` ist der Spielcode. `build.js` verwendet die vorhandene JavaScript-Rätsellogik und schreibt die eigenständige `lichter.p8` sowie das Prüfmanifest `puzzles.json`:

```powershell
node pico8/build.js
python pico8/validate.py
```

Für den Python-Prüfer `python -m pip install lupa Pillow` in der verwendeten Python-Umgebung ausführen.

Geprüft am 06.10.2026:

- Der tatsächliche Lua-Code der erzeugten Cartridge läuft im Lua-Prüfadapter.
- Alle 160 vorberechneten Lösungen, Rückgängig, Ebenengrenzen und Steuerkreuzrichtungen sind geprüft.
- Alle 16 geometrischen Varianten erhalten die Lösbarkeit.
- Speicherwiederherstellung, das höchste der 64 Felder, der 96-Züge-Puffer und der Rundenneustart sind geprüft.
- Proberunden lassen den Spielstand unverändert; beschädigte Speicherdaten werden erkannt.
- Die Quelltextgröße beträgt rund 11.000 Zeichen; eine konservative lexikalische Obergrenze liegt unter 3.000 Tokens und damit unter dem 8.192-Token-Limit.

**PICO-8 war nicht installiert.** Der native Cartridge-Ladevorgang, PICO-8-Festkommaarithmetik, Laufzeitbudget und die originale Schriftdarstellung wurden deshalb noch nicht in der echten Laufzeit geprüft. Die Rechenwerte des Codes bleiben bewusst klein; der Testadapter prüft außerdem die Grenzen aller persistent gespeicherten Werte.

`preview-simulated.png` ist eine mit dem Lua-Prüfadapter erzeugte Ansicht der Runden 1, 25, 50 und 105 mit nachgebildeter Schrift. Sie ist kein Screenshot aus PICO-8.
