# Lichter

Ein kurzes Lichterrätsel für Maus, Touch und Tastatur. Unter Windows `Start Lichter.cmd` doppelklicken oder `index.html` direkt im Browser öffnen. Das Spiel läuft vollständig lokal und offline: kein Internet, kein Build, keine Installation und kein Server erforderlich. Es verwendet die auf dem Computer vorhandenen Schriftarten.

- [PICO-8-Version](pico8/README.md) mit eigenständiger Cartridge.
- [TIC-80-Version](tic80/README.md) mit Maussteuerung, 160 Rätseln und bis zu vier verbundenen Ebenen.

Zum Kopieren auf einen anderen Computer diese fünf Dateien zusammen in einem Ordner lassen: `Start Lichter.cmd`, `index.html`, `style.css`, `puzzle.js` und `app.js`.

Der Fortschritt gehört zum jeweiligen Browser und Speicherort. Ein bisheriger Spielstand unter `http://127.0.0.1:5173/` wird beim direkten Öffnen der Datei nicht automatisch übernommen. Zum Fortsetzen der lokalen Partie denselben Browser und Dateipfad verwenden; falls der Browser lokale Speicherung blockiert, funktioniert das Spiel weiterhin ohne gespeicherten Fortschritt.

Ein Feld schaltet sich selbst und seine direkten Nachbarn um. Auf mehreren Ebenen schaltet es zusätzlich dasselbe Feld auf den direkt benachbarten Ebenen um. Erst wenn alle Ebenen dunkel sind, führt der Pfeil zum nächsten Rätsel. Farben, Ebenennummern, Vorschau und gemeinsame Schaltanimation vermitteln die Verbindung ohne Anleitung im Spiel.

| Ab Runde | Spielfeld | Ebenen |
| --- | --- | --- |
| 1 | 3 × 3 | 1 |
| 4 | 4 × 4 | 1 |
| 25 | 3 × 3 | 2 |
| 35 | 4 × 4 | 2 |
| 50 | 3 × 3 | 3 |
| 65 | 4 × 4 | 3 |
| 85 | 3 × 3 | 4 |
| 105 | 4 × 4 | 4 |

Jede neue Stufe beginnt mit einer kürzeren Aufgabe. Innerhalb der Stufe steigt die erforderliche Zugzahl. Ab Runde 137 bleibt sie bei bis zu 24 optimalen Zügen; es werden weitere Muster erzeugt, keine zusätzlichen Ebenen.

Jedes Rätsel entsteht aus legalen Zügen und ist lösbar. Die exakte Mindestzugzahl wird auf einer Ebene über Breitensuche und auf mehreren Ebenen über binäre lineare Algebra einschließlich aller Nullraumkombinationen bestimmt. Die Darstellung verwendet bis zu 64 Zustandsbits ohne Abschneiden hoher Felder.

Zurücknehmen und Neustart gelten für die gesamte aktuelle Aufgabe. Der Fortschritt wird, soweit verfügbar, lokal im Browser gespeichert. Alte Spielstände werden übernommen: Eine bereits begonnene klassische Runde bleibt erhalten, die nächste Runde verwendet die neue Staffelung. Die alte Speicherung bleibt als Rückfall erhalten.

Zum sofortigen Ausprobieren `index.html?runde=25`, `?runde=50` oder `?runde=85` öffnen, beziehungsweise diese Parameter an die Serveradresse anhängen. Solche Proberunden verändern den regulären Spielstand nicht. Beim Neuladen beginnt die gewählte Proberunde erneut.

Tab bewegt den Fokus zwischen Bedienelementen, Pfeiltasten zwischen Feldern; Enter oder Leertaste schalten ein Feld. Animationen berücksichtigen die Systemeinstellung für reduzierte Bewegung.

Logik prüfen: `node --test puzzle.test.js`

Die Tests prüfen unter anderem die Mindestzugzahl gegen eine unabhängige Breitensuche für alle 8.192 erreichbaren Zustände des 3 × 3 × 2-Feldes, Ebenengrenzen, die Schwierigkeit bis Runde 145, alte Spielstände und die Speicherung von 64 Feldern. Browserprüfungen decken Schalten über Ebenengrenzen, Rückgängig, Neustart, Abschluss, Rundenwechsel und eine schmale Ansicht ab.
