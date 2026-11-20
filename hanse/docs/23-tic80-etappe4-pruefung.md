# Hanse TIC-80 Prüfung der Etappe 4

> Historischer Prüfbericht aus der Entwicklung. Die Angaben zu Größe und SHA-256 beziehen sich auf die damaligen Cartridges.

Stand: 07.10.2026. Etappe 4 ist umgesetzt und technisch geprüft. [Plan](22-tic80-etappe4-plan.md), [Start und Bedienung](../Hanse.TIC80/README.md), [Cartridge](../Hanse.TIC80/dist/hanse.tic), [vereinigter Lua-Code](../Hanse.TIC80/dist/hanse.lua).

## Auslieferung

| Messung | Ergebnis |
|---|---|
| Laufzeit | Freie TIC-80 1.3.1 (62c24e5), Lua |
| Codebank | **51.710 Byte**, unter 65.536 Byte; 13.826 Byte frei |
| Cartridge | **52.465 Byte** |
| SHA256 Cartridge | `286cc59fa061cad8f48a92cea4a98f119042f8be79ec21d69da6dfa8af002311` |
| Speicherung | Version 2, **432 Byte**, zweimal 512 Byte, je **80 Byte Reserve** |
| saveid | **hanse-etappe4-v1** |
| Wirtschafts-Fingerabdruck | **1591254363** |
| Flottengrenze | **32**, stabile Kennungen ohne Wiederverwendung |

[Etappe-2-Cartridge](../Hanse.TIC80/dist/hanse-etappe2.tic) und [damalige Lua-Quelle](../Hanse.TIC80/dist/hanse-etappe2.lua) wurden vor dem Wechsel archiviert. SHA256 des Etappe-2-Cartridge: `04e30b5de7616bc8297eac58cd2f5a8101c400bcb2c179cfd1291c8611286df7`. Das [Etappe-1-Cartridge](../Hanse.TIC80/dist/hanse-prototyp.tic) bleibt ebenfalls erhalten. Neue Startdateien öffnen die Etappe-4-Fassung. Getrennte Kennungen verhindern die Übernahme und Überschreibung alter Partien.

Der Datenimport verwendet die vorhandenen JSON-Wirtschaftswerte. Personal und Verderb werden ausgeschlossen. Die Windows-Engine, Windows-Oberfläche und Benutzer-Spielstände wurden für diese Umsetzung nicht verändert. Das separate Referenzprojekt kompiliert Engine-Quellen in sein eigenes Ausgabeziel und deaktiviert Personal/Verderb nur in Testzuständen mit eigenem Speicher-Callback.

## Automatisierte Ergebnisse

**1.889 Prüfungen bestanden** in Lua 5.3 und nochmals **1.889 in der nativen TIC-80-Laufzeit**. Die native Diagnose verteilt sich auf acht Vergleichs-Cartridges innerhalb der Codegrenze. Diagnosecode ist kein Bestandteil der ausgelieferten Fassung. Außerdem: **sechs Prüfungen über getrennte Prozesse**, darunter erzwungener Prozessabbruch, und **16 native Bildschirmbilder**.

| Vergleichsgruppe gegen C# | Fälle |
|---|---:|
| Einzelpreise | 280 |
| Grundfahrten | 84 |
| Monatsabschlüsse | 20 |
| Verkäufe | 56 |
| Grundereignisse | 3 |
| Kontorausbau | 24 |
| Schiffskauf und Freischaltungen | 9 |
| Restwerte und Anlagenaktionen | 12 |
| Erweiterte Fahrten: Typen, Stufen, Saison, Manufaktur | 336 |
| Erweiterte Wetter-/Piratenereignisse | 24 |
| Ranggrenzen | 11 |

Verglichen werden Kosten, Rückmengen, Marktpreise, Sättigung, Geld, Besitzwert und Zufallsfolge. Bewusste Kennungsabweichung wird berücksichtigt: C# vergibt verkaufte Schiffskennungen erneut, TIC-80 erhöht `nextId` dauerhaft.

## Abgedeckte Fälle

- Heimat- und Auslandsausbau, Lagerkapazitäten, Rabatte, alle Schiffstypen und Freischaltungen, Geschützstufen, Restwerte und sieben Manufakturen; saisonale Ausbeute, Kapazität und Rundung gegen C#.
- Einzel- und Sammelaktionen für Geschütze und Schiffsverkauf; fehlerhafte Auswahl, unterwegs befindliches Schiff, doppelte oder unbekannte Kennung, Grenzmenge und Überlauf ohne Teilmutation. Vorschauen ändern weder Zustand noch RNG.
- Kauf bis 32 Schiffe; 33. Kauf und erschöpfte Kennungen ohne Buchung. Verkauf des letzten Schiffs, leere Ansicht und erneuter Kauf; stabile Markierungen nach Löschung einer früheren Zeile und Cursorbegrenzung.
- Kontorverkauf mit laufender Fahrt gesperrt, Lübeck unverkäuflich. Rückware und Abfahrtssaison bleiben beim Kontorausbau erhalten. Halber Sturmverlust des Fernhandelsschiffs sowie Piratenabwehr auf allen Geschützstufen; gezielter Zufallsfall belegt das verbleibende Risiko auf Stufe 3.
- Firma, Rangschwellen und Rangmeldung im Monatsbericht. Große Beträge werden vollständig angezeigt; geprüfter Nettovermögensüberlauf wird ausdrücklich gemeldet. Investitionsvorschau warnt vor Bankrott; gültige Investition mit anschließendem Bankrott wird gebucht.
- Bestehender Grundhandel: Teil-/Gesamtverkauf, Sammelfahrten, Monats-/Jahreswechsel, Saison während einer Fahrt, Lagerüberschuss bis zum nächsten Abschluss, beide Bankrottursachen und ausbleibender Monatswechsel bei vorherigem Bankrott. Langzeit-Regressionslauf über 120 Monate.
- Eingabeadapter: alle 32 Flotten- und 14 Lagerzeilen, Markieren und Scrollen, gedrückt gehaltene Bestätigung, Mauszeilen/-knöpfe und Rad; Fahrt, Verkauf, Firmenkauf/-ausbau, Verwaltung und Warenwahl über gemeinsame UI-Aktionen. Warenwechsel per A und Maus im Fahrtdialog; Firma per Pfeilen/Z und Maus. X aus Firma zurück, erst im Hauptbildschirm Monatsbestätigung.
- Speichervalidierung: Typ-/Saison-/Statusfelder, reservierte Bits, Hafenschiffe mit widersprüchlichen Fahrtdaten, ungenutzte Einträge, Kennungen, Version, CRC und Wertebereiche. Fehler werden auch mit neu berechneter CRC erkannt.
- Jede der **129 Schreibpositionen** wird als Unterbrechung simuliert; die vorherige vollständige Sicherung bleibt ladbar. Generationsüberlauf, zwei beschädigte Sicherungen und fehlgeschlagener Autosave verhindern unerlaubten Zustandswechsel.

## Neustart und Renderer

Startzustand und gemischter 32-Schiffs-Testzustand werden in getrennten TIC-80-Prozessen gespeichert und bytegleich geladen. Zusätzlich wird eine Flotte **über echte Käufe, Kontorausbau und Ausrüstung** auf 32 Schiffe aufgebaut und mit Grund- und Manufakturaufträgen ausgesandt. Nach Prozessneustart stimmen gespeicherter Zustand, nächste Rückkehr, Ereignisse und Zufallsfolge mit der ununterbrochenen Fortsetzung überein. Erzwungener Prozessabbruch nach Sicherung und beschädigte/unterbrochene Sicherungen sind ebenfalls geprüft. Die Testordner sind vom Benutzerordner getrennt.

Der aktuelle Hauptspielcode wurde mit **`--soft` ohne SDL-Dummy** gestartet: Exitcode 0, `HANSE_OK:main-TIC`, keine Fehlerausgabe. `Hanse-start.bat --check` bestätigt die mitgelieferte Version. Die BAT-/PowerShell-Startdateien zeigen auf das neue `dist/hanse.tic`; Software-Rendering bleibt wegen des zuvor beobachteten Renderer-Absturzes die Vorgabe.

Prozessabbruchwiederherstellung ist belegt; Stromausfallsicherheit ist nicht zugesichert. Native Bildprüfungen und Eingabeprüfungen sind automatisiert; ein freier menschlicher Langzeit-/Balance-Spieltest bleibt Teil der späteren Etappe 7.

## Native Ansichten

Die Bilder stammen aus dem TIC-80-Bildspeicher und wurden auf Lesbarkeit und Platzaufteilung kontrolliert. Karte und drei Reiter bleiben erhalten; Dialoge dürfen die Karte überdecken.

![Firmenübersicht](images/tic80/screen-company.png)

![Schiffskauf](images/tic80/screen-purchase.png)

![Kontorausbau](images/tic80/screen-upgrade.png)

![Manufakturhafen](images/tic80/screen-manufacture.png)

![Ausrüstungsbestätigung](images/tic80/screen-equipment.png)

Weitere Ansichten: [32-Schiffs-Flotte](images/tic80/screen-fleet.png), [Fahrt](images/tic80/screen-trip.png), [Lager](images/tic80/screen-stock.png), [Monatsbericht](images/tic80/screen-report.png), [Start](images/tic80/screen-start.png), [Hilfe](images/tic80/screen-help.png).

## Reproduktion und Aufwand

```powershell
python .\Hanse.TIC80\tests\run.py
python .\Hanse.TIC80\tests\runtime.py
python .\Hanse.TIC80\tools\build.py
.\Hanse-start.bat --check
```

[Setup und Voraussetzungen](../Hanse.TIC80/README.md#build-und-prüfungen). Diagnosesuiten werden beim nativen Prüflauf neu erzeugt und nach Codegröße verteilt. Das ausgelieferte Cartridge enthält ausschließlich Spielcode und Stammdaten.

**24–36 Stunden**, mit Reserve **30–45 Stunden**, bleibt der menschliche Planungsrahmen der Etappe 4; keine Messung der automatisierten Bearbeitungszeit. Kompakteres Speicherformat, 32 Schiffe, Anlagenverkauf und Sammelbedienung sind darin enthalten.
