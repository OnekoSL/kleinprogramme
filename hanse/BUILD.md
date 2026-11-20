# Bauen, Spielen und Prüfen

Die Solution verwendet **.NET 10**, für die Oberfläche **net10.0-windows / WinForms**. Engine und Testläufer benötigen keine zusätzlichen NuGet-Testpakete.

## Windows-Oberfläche

Im Projektordner:

```powershell
dotnet build Hanse.sln
dotnet run --project Hanse.WinForms --no-build
```

Alternativ die gebaute `Hanse.WinForms/bin/Debug/net10.0-windows/Hanse.WinForms.exe` starten. Das ist eine frameworkabhängige Anwendung: Die .NET-10-Windows-Desktop-Runtime und die benachbarten DLL-/Datendateien werden benötigt. Nicht nur die EXE allein kopieren.

## Getrennte Ausgabe bei geöffnetem Spiel

Wenn eine laufende Spielinstanz den normalen Ausgabeordner sperrt, lässt sich eine getrennte Ausgabe erstellen.

```powershell
dotnet build Hanse.sln --artifacts-path artifacts/manufakturen
dotnet artifacts/manufakturen/bin/Hanse.Tests/debug/Hanse.Tests.dll
dotnet artifacts/manufakturen/bin/Hanse.WinForms/debug/Hanse.WinForms.dll --smoke
dotnet artifacts/manufakturen/bin/Hanse.WinForms/debug/Hanse.WinForms.dll --ui-check "$env:TEMP/Hanse-Manufaktur-Check"
```

Die gesamte Ausgabe einschließlich DLLs und `data` gehört zusammen. Neue gespeicherte Spielstände sind Version 5; die vorige Anwendung kann sie nicht laden.

## Prüfungen

```powershell
dotnet run --project Hanse.Tests
dotnet run --project Hanse.WinForms -- --smoke
dotnet run --project Hanse.WinForms -- --ui-check "$env:TEMP\Hanse-UI-Check"
```

- **Engine-Tests:** Regeln, Datenquellen, Migration, atomare Aktionen, Personal, Zufall und Spielverlauf. Testdateien werden in einem jeweils neuen Temp-Unterordner abgelegt.
- **Smoke:** Formular ohne sichtbares Spielfenster aufbauen, dann beenden.
- **UI-Check:** Fenster verdeckt aufbauen, echte Bedienelemente für einen deterministischen Spielverlauf bis zu beiden Verwaltern betätigen und PNGs bei 1320 × 880 sowie 1024 × 700 erzeugen. Der Check verwendet eine eigene Firma und deaktiviert deren Autosave; produktive Spielstände werden dadurch nicht überschrieben.
- Exit-Code 0 bedeutet erfolgreich, 1 einen Fehler.

Der UI-Check ist automatisiert. Die erzeugten Bilder erlauben eine Sichtkontrolle; ein freier menschlicher Spieltest bleibt davon getrennt.

## Spielstände

Standard-Autosave: `%LOCALAPPDATA%\Hanse\Saves\autosave.sav.json`.

Eine zusätzliche `.bak` enthält die vorherige Sicherung. Der Autosave wird **vor** dem Monatsabschluss geschrieben. Lade ihn über den Laden-Dialog, um den Zustand vor dem letzten Abschluss wiederherzustellen. Bei Schreibfehlern bleibt der Abschluss aus. Alte, unversionierte Spielstände werden beim Laden migriert; anschließend gespeicherte Stände verwenden Version 5 und sind nicht für den ursprünglichen Prototyp vorgesehen.
