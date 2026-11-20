# Hanse – Dein Handelshaus

Ein lokales, rundenbasiertes Handels-Tycoon für Windows: vom eigenen Salzhandel zu einer Firma mit Flotte, ausgebauten Kontoren und bezahlten Verwaltern.

## Spielen

Alte Spielstände lassen sich über „Laden“ übernehmen. Starte die Windows-Version aus diesem Ordner:

```powershell
dotnet run --project Hanse.WinForms
```

Benötigt das .NET 10 SDK unter Windows. Die gebaute Anwendung liegt unter `Hanse.WinForms/bin/Debug/net10.0-windows/Hanse.WinForms.exe`. Der danebenliegende `data`-Ordner gehört dazu.

**Einstieg:** Hafen auf der Karte wählen → Kontor errichten → ein oder mehrere Schiffe markieren → aussenden. Salz wird dabei automatisch gekauft und geladen. Nach dem Monatswechsel die eingetauschte Ware im Lager verkaufen.

## Enthalten

- Kalender ab März 1400 mit Jahreszeiten, saisonalen Warenangeboten und Preisen und wechselnder Sturmgefahr.
- [Seekarte im Pergamentstil](docs/16-seekarte.md) nach der lokalen Vorlage, mit acht anklickbaren Häfen und dünnen Handelswegen.
- Sammelversand, Teil- oder Vollladung und gemeinsame Kostenvorschau.
- Sieben Grundwaren und sieben Manufakturwaren mit eigenen Angebots- und Preissaisons, Marktsättigung und exakter Verkaufsvorschau.
- Haltbarkeit, ältere Ware zuerst und kurze Lagerwarnungen: [Waren und Lagerhaltung](docs/15-waren-saison-lager.md).
- Drei Schiffstypen, Geschütze sowie Kauf und Verkauf von Anlagen.
- Stammkontor und Auslandskontore mit jeweils drei Ausbaustufen; Ausland Stufe 3 eröffnet eine Manufaktur mit Warenwahl je Fahrt.
- Flottenverwalter ab Stammkontor Stufe 2, Kontorverwalter ab Stufe 3; ausdrückliche Anstellung und monatliche Gehälter.
- Daueraufträge mit Prioritäten und Geldreserve; Verkaufsregeln mit Mindestpreis und Restbestand.
- Monatsberichte mit Geldbewegungen, Investitionen, Personalaktionen und Ereignissen.
- Sofortiger Bankrott, wenn Schulden den gesamten Besitzwert erreichen; zusätzlich höchstens zwei aufeinanderfolgende Minus-Monatsabschlüsse.
- Versionierte Spielstände, Übernahme alter Spielstände, reproduzierbarer Zufall und Autosave vor jedem Monatsabschluss.

Automatisierung entsteht durch Personal. Ohne angestellte und bezahlte Verwalter werden keine Dauerfahrten oder Verkaufsregeln ausgeführt.

![Hansekarte und Sammelversand](docs/images/handelshaus.png)

## TIC-80 Handel und Firmenausbau

Das eigenständige TIC-80-Spiel enthält manuellen Handel und Firmenausbau mit drei Schiffstypen, bis zu 32 Schiffen, Manufakturen und Firmenrängen. [Installation und Spielanleitung](Hanse.TIC80/README.md)

```powershell
.\Hanse-start.bat
```

Alternativ [Hanse-start.bat](Hanse-start.bat) im Explorer doppelklicken.

[Prüfbericht mit Bildschirmbildern](docs/23-tic80-etappe4-pruefung.md).

## Unterlagen

- [TIC-80 Umsetzungskonzept und Aufwand](docs/17-tic80-konzept-und-aufwand.md) – Gesamtkonzept; Etappen 1, 2 und 4 umgesetzt.
- [TIC-80 Etappe 1](docs/18-tic80-etappe1-plan.md) – Umsetzungsplan und Abnahmekriterien.
- [TIC-80 Prüfung der Etappe 1](docs/19-tic80-etappe1-pruefung.md) – Ergebnisse und Grenzen.
- [TIC-80 Etappe 2](docs/20-tic80-etappe2-plan.md) – spielbarer Grundhandel und Schnittstellen.
- [TIC-80 Prüfung der Etappe 2](docs/21-tic80-etappe2-pruefung.md) – C#-Vergleiche, Neustarts und native Bildschirmbilder.
- [TIC-80 Etappe 4](docs/22-tic80-etappe4-plan.md) – Firmenausbau und 32 Schiffe.
- [TIC-80 Prüfung der Etappe 4](docs/23-tic80-etappe4-pruefung.md) – Vergleichsfälle, kompaktes Speicherformat und Neustarts.
- [Aktuelle Spielanleitung und Regeln](docs/11-handelshaus.md)
- [Manufakturen, Warenpaare und Spielstandübernahme](docs/13-manufakturen.md)
- [Kalender und Jahreszeiten](docs/14-kalender-und-jahreszeiten.md)
- [Build, Start und Prüfungen](BUILD.md)
- [Prüfprotokoll des Ausbaus](docs/12-pruefprotokoll.md)
- [Spieldaten und Balancing](data/README.md)
- [Vier ursprüngliche Ausbauvorschläge](docs/10-ausbauvorschlaege.md)

Die Dokumente `docs/00` bis `docs/09` halten die ursprünglichen Entwürfe fest. Für den aktuellen Spielablauf ist die neue Spielanleitung maßgeblich.

## Projekte

| Projekt | Aufgabe |
|---|---|
| Hanse.Engine | Regeln, gemeinsame Vorschauen, Personal, Monatsabschluss und Speicherung |
| Hanse.WinForms | Windows-Oberfläche und lokal gezeichnete Karte |
| Hanse.Tests | Abhängigkeitsfreier Testläufer für Regeln und Regressionen |
| Hanse.TIC80 | Separater TIC-80-Handel mit Firmenausbau in Lua, ohne Personal und Verderb |

Die Balancingwerte sind ein Ausgangspunkt. Ein automatisierter Durchlauf ersetzt keine Beurteilung von Spielspaß und Langzeitbalance durch Spieler.

