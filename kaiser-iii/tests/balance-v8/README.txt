Kaiser III v8 — eingefrorene unabhängige Aktionsstudie

Dieses kleine Paket enthält beide untersuchten Cores, Seeds, Studiencode,
Analyse und den vollständigen deutschen Bericht BALANCEPRUEFUNG.txt. Es
verwendet keine aktuellen Produktquellen. Alte v7-Dateien bleiben unverändert.
Große Rohdaten, Programme und Bilder werden ausschließlich unter build erzeugt.

product-source-check.json dokumentiert den späteren Produktabgleich: Nur drei
register-Speicherhinweise in ai.c unterscheiden den Produktstand vom Snapshot.
Ohne diese Hinweise sind die vorverarbeiteten nativen Tokens identisch; keine
Regel- oder Policyänderung. Die eingefrorenen Studienquellen bleiben unverändert.

Lokale Voraussetzungen: Zig0.14.1; Python mit numpy, pandas und Pillow.
Die PNG-Erzeugung nutzt Windows Segoe UI. Keine Installation oder Netzaufrufe.

PowerShell-Aufruf aus dem Kaiser-III-Repository:
python -X utf8 tests/balance-v8/reproduce.py --zig 'C:\Users\nukun\AppData\Local\KaiserIII-Toolchain\zig-x86_64-windows-0.14.1\zig.exe'

--check-only prüft zuerst alle Voraussetzungen und eingefrorenen Hashes.
--output erlaubt einen neuen Ausgabeordner. Bereits vorhandene Ordner werden
nicht überschrieben. Standard: build/actions-v8-reproduction.

Parameterfreeze: mixed-policy,40Taler Gebühr/80maximaler Schaden, private
Aktionszufallsquelle, Vorrangrotation je Ziel unter seinen drei Rivalen.
Die Budget-/Food-/Schuldengates bleiben bestehen. Die neue Studie wurde erst
nach Freigabe auf300 neuen Seeds begonnen; keine Nachjustierung nach Ergebnissen.

seeds.txt: Python Random(2026120808),300 einzigartige Werte aus1..2^32−1,
unter Zurückweisung sämtlicher4.050 früherer Werte und Duplikate.
training-seeds.txt enthält50 davon getrennte Trainingsseeds; excluded-seeds.txt
die vollständige Vorliste. Beide vorherigen Trainingsläufe waren ausschließlich
explorativ und wurden nicht als unabhängige Bestätigung behandelt.

Je Seed laufen57Aufstellungen:36gemischte mit allen drei Personatypen,
18Zweiertyp-Aufstellungen mit jeweils2+2Häusern und3homogene Aufstellungen.
Im gemischten Turnier:48Starts je Typ/Seed,12je Sitz. 17.100Partien je Version
und Modus (v7,v8ohneAktionen,v8normal), zusätzlich43.200 fokale Pass-Gegenproben.
Immervolle60Jahre. Zusammen94.500Partien. Geteilte Kronen zählen anteilig.

Die fokale Gegenprobe setzt ausschließlich die Taktik eines Hauses nach dessen
normaler Wirtschaftsplanung auf Nichtstun. Die übrigen Häuser behalten ihre
KI und reagieren später auf veränderte Zustände. Richtung PASS minus normal.
Wahldelta jeHausstart, ohne4/3-Skalierung; Kronenanteile der Typen multiplizieren
dagegen die mittlere Kronengutschrift mit4/3. Zweiertypvergleiche kombinieren die
beiden Häuser eines Typs und verwenden Faktor2/Referenz50%.

Die v7-Kontrolle vergleicht jeden wirtschaftlichen Savezustand nach jedem Jahr:
je258.552.000Bytes, ausgenommen Versions-/Längenbytes, neue Historie/privateQuelle
und CRC. Auch die bisherigen57Spieler-CSV-Spalten und sämtliche Gebäudedaten
müssen exaktgleich sein. Reproduktion prüft zusätzlich die SHA256 aller9CSVs.

analyze.py bootstrapt10.000 vollständige300Seedblöcke (NumPy2026120809).
Gemeinsame Gewichte erhalten Paarungen und Abhängigkeiten. Simultane Intervalle
gelten je3Typen- oder3Passkontrasten proMetrik sowie je6Sitzkontrasten proWahl
und Studie. Ein Null enthaltendes Intervall beweist keine Gleichwertigkeit.

Aktionskosten/-schäden stammen aus ausgeführten Jahresberichten. Finanzierung
nach realen Ereignissen ist von Vorschau-Gateverletzungen getrennt. Die Studie
prüft die konkrete KI, keine optimale menschliche Strategie. Details und Grenzen
stehen im vollständigen Bericht; write-report.py erzeugt außerdem zwei PNG/SVGs.
