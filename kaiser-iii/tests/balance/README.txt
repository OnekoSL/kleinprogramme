Kaiser III: reproduzierbare lokale Balanceprüfung von Version 6

Die Untersuchung verwendet 300 vorab festgelegte neue Seeds und 300 ursprüngliche
v5-Seeds. Alle 36 gemischten, 18 echten Zwei-gegen-zwei- und 3 homogenen
Anordnungen laufen vollständig über 60 Jahre. Auf den alten Seeds kommen
129.600 fokale Gegenproben ohne Dorf, Palast oder Kirche hinzu.

Voraussetzungen: Python mit numpy, pandas und Pillow, Zig als nativer C-Compiler,
Git mit dem bereits lokal vorhandenen v5-Commit
b95d32a790421664d6c75b61d84d4a1837945470. Die PNG-Darstellung nutzt unter Windows
die installierte Schrift Segoe UI. Es werden keine Pakete installiert und keine
Netzverbindungen aufgebaut.

Aus dem Verzeichnis kaiser-iii:
python tests/balance/reproduce.py --zig "Pfad/zu/zig.exe" --check-only
python tests/balance/reproduce.py --zig "Pfad/zu/zig.exe"

Optional: --output "build/eigener-frischer-ausgabeordner"
Ein vorhandener Ausgabeordner wird abgelehnt. Standard ist
build/balance-reproduction-v6. Produktquellen und vorhandene Rohdaten bleiben
unverändert. Große CSVs, Binärdateien und Grafiken entstehen nur dort.

Der historische v5-Kern wird aus dem lokalen Git-Objekt gelesen; v5 players.csv
und buildings.csv müssen exakt die ursprünglichen SHA256-Hashes reproduzieren.
Die v5-Gebäudegegenproben sind kein Eingang dieser v6-Auswertung und werden
nicht erneut erzeugt. Der v6-Kern stammt aus den beiliegenden eingefrorenen
Dateien in tests/balance-v7/sources-v6 und wird gegen method-v6.json geprüft.
Beide Verzeichnisse müssen deshalb gemeinsam vorliegen. Aktuelle Produktquellen
unter src werden weder gelesen noch verändert; spätere Spielversionen beeinflussen
diese Reproduktion nicht. Änderungen an den eingefrorenen Quellen führen zum
Abbruch. Für den Lauf kopiert das Skript die geprüften Quellen in den Ausgabeordner.

Die maskierte v6-KI unterscheidet sich ausschließlich durch einen Filter vor
der Gebäudebewertung. Alle 5.184.000 normalisierten Baseline-Aufträge werden
feldweise mit der Variante ohne Sperre verglichen.

analyze.py berechnet 95%-Intervalle mit 10.000 Bootstrapziehungen vollständiger
Seedblöcke. Vorher-/Nachherdifferenzen sind gepaart. Haupt-Typenvergleiche und
Gebäudegegenproben enthalten zusätzliche simultane Intervalle. Die zwei
Kronen-Bezugsgrößen und tatsächlichen Zwei-gegen-zwei-Gruppen bleiben getrennt.

ERGEBNIS.txt fasst den Befund zusammen. Der erzeugte BALANCEPRUEFUNG.txt enthält
die verständliche Interpretation; summary.json sämtliche Kennzahlen und CIs.
50 Trainingsseeds, 300 ursprüngliche Seeds, 3.000 frühere Sitzkontroll-Seeds und
300 neue Auswertungsseeds sind in getrennten Dateien dokumentiert.

Es gab vor Ergebnisfreigabe zwei verworfene Entwürfe. Unabhängige Szenariotests
führten zu Korrekturen bei Palastplanung, Saatgutbeschaffung und unmittelbarem
Ackerlandverlust. FinalSnapshot3 ist maßgeblich; kein Tuning anhand seiner
Holdout-Ergebnisse. method-v6.json dokumentiert auch die spätere reine
BOM-/Zeilenenden-/EOF-Bereinigung der ansonsten identischen AI-Quelldatei.
