Kaiser III — reproduzierbare lokale v7-Balanceprüfung

Das Paket friert ausschließlich den untersuchten Stand ein. Die Quellen in
sources-v6 und sources-v7 dienen der Studie; produktive src-Dateien werden
weder gelesen noch verändert. Große CSVs, Programme und Bilder bleiben unter
build. Die historische v6-Studie in tests/balance wird nicht verändert.

Voraussetzungen: lokales Python mit numpy, pandas, Pillow; lokales Zig 0.14.1.
Keine Installation, Netzwerkverbindung, Git-Abfrage oder Veröffentlichung.
Die PNG-Erzeugung verwendet die lokal vorhandenen Windows-Schriften Segoe UI.

Aufruf vom Kaiser-III-Repository (PowerShell):
python tests/balance-v7/reproduce.py --zig 'C:\Users\nukun\AppData\Local\KaiserIII-Toolchain\zig-x86_64-windows-0.14.1\zig.exe'

--check-only prüft zuerst alle Voraussetzungen und eingefrorenen Quellen.
--output kann einen neuen Ausgabeordner wählen. Vorhandene Ordner werden
nicht überschrieben. Standard: build/balance-reproduction-v7.

Die Reproduktion kompiliert v6 und v7 aus den beiliegenden Source-Snapshots.
Zuerst werden die 17.100 früheren v6-Partien neu gerechnet und gegen die
Original-CSV-Prüfsummen geprüft. Es folgen 17.100 gepaarte v7-Partien auf den
gleichen Seeds und 17.100 v7-Partien auf 300 neuen, disjunkten Prüfsamen.
Für die neuen Seeds kommen 43.200 fokale Dorf-Gegenproben hinzu. Alle acht
maßgeblichen CSV-Dateien müssen exakt die ursprünglichen Prüfsummen haben.

Die 50 in seeds-training-v7.txt aufgeführten Seeds waren nur Training.
excluded-seeds.txt enthält sämtliche 3.700 vor der neuen Prüfung verwendeten
v5/v6- und v7-Trainingsseeds. seeds-holdout-v7.txt ist dazu disjunkt; erzeugt
mit Python Random(2026120707), Zurückweisung früherer Werte und Duplikate.
Nach Sichtung der unabhängigen Resultate wurden keine Parameter verändert.

Je Seed: alle 36 gemischten Anordnungen mit jedem Personatyp mindestens
einmal, alle 18 Zweiertyp-Anordnungen (2+2) und drei homogene Anordnungen.
Jeder Typ hat im gemischten Turnier 48 Starts pro Seed, zwölf je Sitzplatz.
Ganze Seedblöcke werden 10.000-mal gebootstrapt (NumPy-Seed2026120708).
Gemeinsame Bootstrapgewichte erhalten Paarungen und Abhängigkeiten.

Kronenanteil = anteilige Kronengutschrift pro Hausstart × 4/3; geteilte
Kronen zählen anteilig. Die drei Typanteile summieren sich je Wahl auf100%.
Die Dorf-Gegenprobe ist OHNE minus MIT: nur die fokale KI darf kein Dorf
wählen und bewertet ihre übrigen Möglichkeiten neu. Deren Wahldelta ist
die anteilige Kronengutschrift je Hausstart; es wird nicht ×4/3 skaliert.
Es handelt sich um den Effekt dieser KI-Verfügbarkeit samt Folgeereignissen,
nicht um einen von Entscheidungen/Ereignissen isolierten Gebäudewert.

analyze.py erzeugt summary.json mit punktweisen und simultanen Intervallen
(je drei Typen-/Gegenprobenvergleiche; je sechs Sitzpaare), gepaarten
v6-Änderungen, korrekten 2-gegen-2-Vergleichen, Hunger, Verwertung und
Gebäudenutzung. write_report.py erstellt den deutschen TXT-Bericht sowie
zwei geprüfte lokale PNG/SVG-Grafiken. ERGEBNIS.txt enthält die Kurzfassung.
