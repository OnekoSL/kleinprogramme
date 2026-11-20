# Hanse TIC-80: Handel und Firmenausbau

Etappe 4: manueller Handel und Firmenausbau mit drei Schiffstypen, bis zu 32 Schiffen, Geschützen, Kontorstufen, sieben Manufakturen und Vermögensrängen. Sieben Auslandshäfen, 14 Waren, Tastatur und Maus. **Kein Verwalter, kein Verderb, keine Handelsautomatik.**

## Windows-Start

Öffne [dist/hanse.tic](dist/hanse.tic) in einer installierten [TIC-80-Laufzeit](https://github.com/nesbox/TIC-80/releases/tag/v1.3.1). Für die Windows-Starter richte die portable **TIC-80-Version 1.3.1 (62c24e5)** einmalig mit Python ein. Führe im Hanse-Ordner aus:

```powershell
python .\Hanse.TIC80\tools\setup.py
```

Danach kannst du [Hanse-start.bat](../Hanse-start.bat) oder [start.bat](start.bat) doppelklicken.

Die Startdateien verwenden `--soft`, weil der normale Renderer in der vorhandenen VirtualBox-Umgebung mit `0xc0000005` abstürzt. Software-Rendering wurde ohne SDL-Dummy geprüft. Zitierte Pfade und `pushd` unterstützen auch den Netzwerkordner. Fehlermeldungen bleiben im BAT-Fenster sichtbar.

```powershell
.\Hanse-start.bat
powershell -ExecutionPolicy Bypass -File .\Hanse.TIC80\start.ps1
```

Beim Start stehen **Fortsetzen**, **Neues Spiel** und **Hilfe** bereit. Ohne gültige Sicherung ist Fortsetzen ausgegraut. Neues Spiel startet im März 1400 mit 10.000 Mark, drei Handelsschiffen und dem Lübecker Kontor. Neue Partien erhalten neue Zufallsstartwerte. Neues Spiel überschreibt keine Sicherung, bis gespeichert oder ein Monat abgeschlossen wird.

## Erster Handelsablauf

1. Hamburg auf der Karte auswählen und **Kontor bauen** bestätigen: 2.000 Mark.
2. **Fahrt** öffnet die Flotte. Schiff auswählen; für mehrere Schiffe deren Kästchen markieren.
3. **Tun** oder Z öffnet die Aktionsauswahl; **Fahrt vorbereiten** öffnet die Fahrtvorschau. Standard sind 100 Salz je Handelsschiff. Kosten für ein Schiff nach Hamburg: 1.000 Mark Salz plus 100 Mark Fahrt.
4. Menge gegebenenfalls ändern und bestätigen. Das Schiff trägt jetzt den Status **S** für See.
5. Im Hauptbildschirm **X Monat** drücken und mit Z bestätigen; alternativ im Menü **Monatswechsel** wählen. Der Ausgangszustand wird automatisch gespeichert; anschließend kommen die Schiffe zurück. Der Bericht nennt Rückwaren und mögliche Verluste.
6. Im **Lager** die Ware auswählen, **Tun** drücken, Verkaufsmenge prüfen und bestätigen. Die Vorschau berücksichtigt die Sättigung des Markts.

Die Fahrtvorschau zeigt einen Erlös **am heutigen Markt**. Saisonwechsel, Marktsättigung und Verluste können den späteren Erlös verändern. Eine Fahrt dauert immer bis zum nächsten Monatsabschluss, unabhängig von der Entfernung.

## Bedienung

| Eingabe | Wirkung |
|---|---|
| Pfeiltasten | Hafen, Zeile oder Menüeintrag auswählen |
| Z / Gamepad A | Aktion öffnen bzw. bestätigen; Meldung schließen |
| X / Gamepad B | Dialog abbrechen; zum Hafen zurück; im Hauptbildschirm Monatswechsel anfragen |
| A / Gamepad X | Schiff oder Ware markieren; im Hafen/Fahrtdialog Grund- und Manufakturware wechseln |
| S / Gamepad Y | Menü öffnen |
| Linksklick | Hafen, Zeile, Kästchen oder Schaltfläche bedienen |
| Mausrad | Liste oder längere Vorschau/Bericht bewegen |
| Links/rechts im Mengenfenster | Menge -1 / +1 |
| Oben/unten im Mengenfenster | Menge +10 / -10 |
| -10, -1, +1, +10, Max | Gleiche Mengeneingabe per Maus |
| Klick auf Bargeld | Vollständigen Betrag anzeigen |

Die Tasten entsprechen der Standardbelegung der mitgelieferten Laufzeit. Geänderte TIC-80-Eingabeeinstellungen können sie ändern. Bestätigen und Markieren reagieren einmal je Tastendruck/Klick; Richtungen dürfen wiederholen.

Links nutzt die Karte die volle Höhe von 112 Pixeln. Rechts wechseln Hafen, Flotte und Lager über Reiter. Ein Hafenklick zeigt direkt dessen Details; Listenauswahl und Markierungen bleiben beim Seitenwechsel erhalten. Die Kartenüberschrift, Gewässernamen und der doppelte Hafenname entfallen. [Kartengrundlage und Erzeugung](assets/map/README.md).

Die Flotte verwendet alle markierten Schiffe; ohne Markierungen das ausgewählte Schiff. Ein Schiff auf See oder ein Ziel ohne Kontor verhindert den gesamten Auftrag. Die gemeinsame Salzmenge ist auf die kleinste Schiffskapazität begrenzt. **H/S** bedeutet Hafen/See. Das Ziel wird über die Karte gewählt und unter der Flottenliste angezeigt.

Im Lager gilt ohne Markierung eine frei wählbare Teilmenge der ausgewählten Ware. Bei Markierungen werden sämtliche positiven Bestände dieser Waren verkauft; Nullbestände entfallen. Lange Sammelvorschauen und Berichte sind mit Pfeilen/Mausrad blätterbar. Warenmarkierungen werden nach erfolgreichem Verkauf gelöscht. Flottenmarkierungen bleiben über stabile Schiffskennungen erhalten; ein Schiffsverkauf entfernt nur die betroffenen Markierungen. Markierungen werden nicht gespeichert.

Das Menü bietet Karte, Flotte, Lager, Monatswechsel, Monatsbericht, Speichern, Laden, Neues Spiel, Hilfe und Firma. Der letzte Monatsbericht bleibt bis zum nächsten Monatsabschluss im Arbeitsspeicher; Laden oder Neustart entfernt ihn.

## Firma, Ausrüstung und Manufakturen

**Firma** ist im Menü und im Lübecker Hafen erreichbar. Sie zeigt Bargeld, Besitzwert, Nettovermögen, Rang, Heimatkontorstufe und Schiffszahl. Mit oben/unten zwischen Schiffskauf und Heimatkontorausbau wählen, mit Z öffnen; beide Aktionen haben eigene Mausknöpfe. Ein Klick auf die Firmenwerte öffnet vollständige Beträge. Nicht darstellbare Zahlen werden ausdrücklich gemeldet.

| Schiff | Preis | Ladung | Freischaltung / Eigenschaft |
|---|---:|---:|---|
| Handelsschiff | 4.000 Mark | 100 | Lübeck Stufe 1 |
| Frachtschiff | 10.000 Mark | 200 | Lübeck Stufe 2; Fahrtkosten × 1,6 |
| Fernhandelsschiff | 8.000 Mark | 120 | Lübeck Stufe 3; Fahrtkosten × 1,2; halber Sturmverlust |

Lübeck Stufe 2 kostet 4.000 Mark, Stufe 3 weitere 10.000 Mark. Auslandsausbau kostet auf Stufe 2 die Hälfte, auf Stufe 3 nochmals die ursprünglichen Baukosten. Fahrtkostenrabatte betragen 5 % / 10 %. **Kontor** im Ausland öffnet Ausbau und Verkauf. Lübeck kann nicht verkauft werden; ein Auslandskontor mit laufender Fahrt ebenfalls nicht.

**Tun** in der Flotte bietet Fahrt, Geschützkauf, Geschützverkauf und Schiffsverkauf. Markierte Schiffe werden gemeinsam behandelt; ohne Markierung gilt das ausgewählte Schiff. Ausrüstung und Verkauf benötigen Schiffe im Heimathafen. Ein ungültiges Schiff verhindert die gesamte Buchung. Jede Geschützstufe kostet 1.500 Mark, höchstens drei Stufen; Verkauf einer Stufe bringt 750 Mark. Drei Stufen lassen ein kleines Piratenrisiko bestehen. Schiff und Geschütze bzw. Auslandskontor werden zum halben investierten Betrag verkauft. Auch das letzte Schiff darf verkauft werden; neue Schiffe bleiben über Firma kaufbar.

Auf Auslandskontorstufe 3 wechselt **A** oder der Warenknopf zwischen Grund- und Manufakturware, auch in der Fahrtvorschau. Beim Hafenwechsel wird Grundware voreingestellt. Die Bestätigung nennt die Rückware ausdrücklich. Laufende Aufträge behalten Rückware, Menge und Abfahrtssaison bei späterem Ausbau.

Der Rang folgt dem aktuellen Nettovermögen: Krämer unter 20.000, Kaufmann ab 20.000, Fernhändler ab 75.000, Patrizier ab 200.000, Ratsherr ab 500.000, Bürgermeister ab 1.000.000 Mark. Rangänderungen beim Monatsabschluss stehen im Bericht. Der Rang schaltet keine Aktionen frei. Vorschauen warnen vor einem Bankrott durch eine Investition; gültige Investitionen dürfen trotzdem bestätigt werden.

X führt aus Firma und Kontorverwaltung zurück; erst im Hauptbildschirm öffnet X die Monatsbestätigung.

## Schulden, Lager und Bankrott

Schulden sind erlaubt. Erreichen sie den Besitzwert von Waren, Schiffen und Kontoren, endet die Partie sofort. Der dritte Monatsabschluss in Folge mit negativem Bargeld beendet sie ebenfalls. Verkäufe können eine Firma vor dem nächsten Abschluss wieder ins Plus bringen. Bei Bankrott sind Handel und Monatswechsel gesperrt; Laden, Neues Spiel und Hilfe bleiben möglich.

Das Lübecker Lager fasst je Kontorstufe 1.000 / 1.500 / 2.000 Einheiten je Ware. Überschüsse werden zu Beginn des nächsten Monatsabschlusses entfernt. Neue Rücklieferungen oberhalb dieser Grenze können bis dahin verkauft werden. Es gibt keinen Verderb und keine Frischefristen. Auslandskontore auf Stufe 3 erlauben Fahrten für die jeweilige Manufakturware.

## Speichern und Laden

Das eigene `saveid` **`hanse-etappe4-v1`** und Formatversion **2** trennen die neue Fassung von früheren Partien. Kein Import alter TIC-80- oder Windows-Spielstände. [Etappe 2](dist/hanse-etappe2.tic) und [Etappe 1](dist/hanse-prototyp.tic) bleiben als separate Cartridges erhalten. Etappe-2-Spielstände werden nicht überschrieben; zum Fortsetzen muss das archivierte Etappe-2-Cartridge verwendet werden.

Manuelles Speichern und automatische Sicherung vor jedem Monatsabschluss verwenden **dieselbe Sicherungsfolge**. Laden nach dem Abschluss stellt daher normalerweise den Zustand vor dem Abschluss her. Wer danach manuell speichert, lädt diesen neueren Zustand. Bei einem Speicherfehler findet kein Monatswechsel statt.

Ein vollständiger Zustand belegt **432 Byte**: 16 Header, 32 globale Werte, 8 Kontorstufen, 28 Marktsättigungen, 28 Warenmengen und 320 für bis zu 32 Schiffe. Zwei Bereiche mit je 512 Byte enthalten abwechselnd vollständige Sicherungen; je Bereich bleiben 80 Byte Reserve.

Gespeichert werden Bargeld (vorzeichenbehaftete 64 Bit), Kalender, Minus-Zähler, Bankrott, RNG, Kontore, Warenmengen, Markt und vollständige laufende Fahrten. Jahreszeit und Stammdaten rekonstruieren das Wetter. Formatversion, Länge, Generation und Daten sind durch CRC32 geschützt; ein Fingerabdruck bindet den Zustand an die Wirtschaftsparameter. Falsche Werte und Überläufe werden abgewiesen, niemals abgeschnitten.

Der ältere Bereich wird zunächst ungültig markiert und zuletzt gültig gesetzt. Laden verwendet die neueste gültige Sicherung, bei Beschädigung die vorherige. Ohne gültige Sicherung bleibt die laufende Partie erhalten. Das 32-Bit-Generationsüberlaufen ist geprüft. Die Laufzeit speichert unter `runtime/user`; Tests verwenden getrennte Ordner. Wiederherstellung nach Prozessabbruch ist geprüft, Stromausfallsicherheit wird nicht zugesichert.

Die Flottengrenze beträgt 32 Schiffe. Ein 33. Kauf wird ohne Buchung abgewiesen. Kennungen verkaufter Schiffe werden nicht wiederverwendet.

## Build und Prüfungen

Python wird für Build und Tests benötigt. Für die unabhängigen C#-Vergleichsfälle kommt das .NET 10 SDK hinzu. Das Setup lädt die portable TIC-80-Ausgabe und die Lua-Testbibliothek in den lokalen Ordner `runtime/`.

```powershell
python .\Hanse.TIC80\tools\setup.py --test-deps
powershell -ExecutionPolicy Bypass -File .\Hanse.TIC80\build.ps1
powershell -ExecutionPolicy Bypass -File .\Hanse.TIC80\test.ps1 -Native
```

`setup.py` lädt die offizielle freie Windows-Ausgabe, prüft das Archiv und installiert Testabhängigkeiten ausschließlich projektlokal. PRO ist nicht erforderlich. Archiv-SHA256: `33c8d0bc1076b0a9f52d80bc5929d596e5693390ac88f3ef4e87ea4c65c8a0f1`.

Der Build erzeugt Daten aus den ursprünglichen JSON-Dateien, die Karte aus dem mitgelieferten geprüften Natural-Earth-Archiv und importiert die vereinigten Quellen in ein neues Cartridge. Die gepackte Codebank wird bytegenau verglichen und muss kleiner als 64 KiB bleiben. `tools/map.py` benötigt keine Zusatzpakete und keinen Netzwerkzugriff.

Der separate Referenztest kompiliert Engine-Quellen in seinem eigenen Projekt. Verderb wird nur in Testobjekten deaktiviert, Benutzer-Spielstände werden nicht geschrieben. `test.ps1` vergleicht Regeln und prüft Speichern/Eingaben; `-Native` führt dieselben Fälle in TIC-80 aus, prüft getrennte Prozesse und erstellt Bilder aus dem echten Bildspeicher. Testordner liegen unter `artifacts/runtime-tests`. Diagnose-Code bleibt außerhalb des ausgelieferten Cartridge.

[Etappe-4-Plan](../docs/22-tic80-etappe4-plan.md), [Prüfbericht mit Bildern](../docs/23-tic80-etappe4-pruefung.md). Der [Etappe-1-Bericht](../docs/19-tic80-etappe1-pruefung.md) beschreibt die vorherige Entwicklungsstufe.
