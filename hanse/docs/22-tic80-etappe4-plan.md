# Hanse TIC-80 Etappe 4: Firmenausbau und 32 Schiffe

Stand: 07.10.2026. Umgesetzter, freigegebener Umfang. [Bedienung](../Hanse.TIC80/README.md), [Prüfbericht](23-tic80-etappe4-pruefung.md).

## Umfang und Regeln

Das eigenständige Lua-Cartridge erweitert den Grundhandel um drei Schiffstypen, Geschütze, Heimat- und Auslandskontorausbau, sieben Manufakturen, Anlagenverkauf und Firma mit Vermögensrang. Höchstens 32 Schiffe; Schiffskauf einzeln, Ausrüstung und Schiffsverkauf auch gesammelt. Kein Verwalter, Verderb oder automatischer Handel. Windows-Fassung und vorhandene Spielstände bleiben unverändert.

| Ausbau | Regel |
|---|---|
| Heimatkontor | Stufe 2: 4.000 Mark; Stufe 3: weitere 10.000 Mark |
| Lager | Je Ware 1.000 / 1.500 / 2.000 Einheiten |
| Auslandskontor | Stufe 2: 50 % der Baukosten; Stufe 3: weitere 100 % |
| Fahrtkostenrabatt | 5 % / 10 % bei Auslandstufe 2 / 3 |
| Handelsschiff | 4.000 Mark, 100 Ladung; Heimatstufe 1 |
| Frachtschiff | 10.000 Mark, 200 Ladung, Fahrtkosten × 1,6; Heimatstufe 2 |
| Fernhandelsschiff | 8.000 Mark, 120 Ladung, Fahrtkosten × 1,2, halber Sturmverlust; Heimatstufe 3 |
| Geschütze | Höchstens drei Stufen, je 1.500 Mark; Piratenverlustfaktor 0,333 je Stufe |
| Verkauf | Schiff samt Geschützen bzw. Auslandskontor: halber investierter Betrag; einzelne Geschützstufe: 750 Mark |

Ausrüstung und Schiffsverkauf benötigen Heimathafenstatus. Das letzte Schiff ist verkäuflich. Auslandskontore mit laufenden Fahrten sowie Lübeck sind unverkäuflich. Ein ungültiger Teilnehmer verhindert eine gesamte Sammelaktion. Der 33. Kauf und erschöpfte Kennungen werden vor Buchung abgewiesen. Kennungen werden nach Verkauf nicht wiederverwendet.

Auslandstufe 3 erlaubt die Manufakturware. Saison, Ausbeute und Kapazität bestimmen die Rückladung. Rückware, Rückmenge und Abfahrtssaison laufender Aufträge werden durch späteren Ausbau nicht verändert. Investitionen wenden dieselben Schulden- und Bankrottregeln an; gültige Investitionen dürfen die Firma bankrott machen, die Vorschau warnt davor.

`ECON.investQuote(state, operation, args)` prüft eine Vorschau ohne Mutation. `ECON.invest(...)` liefert den vollständig berechneten und validierten Folgezustand. Operationen: `upgrade`, `officeSell`, `buy`, `gunsBuy`, `gunsSell`, `shipSell`. Bestehende Fahrt- und Verkaufsschnittstellen bleiben erhalten; Fahrtvorschau und Versand erhalten eine Manufakturwahl. Rundung, Ganzzahlprüfung und xorshift32 entsprechen der C#-Referenz. Bewusste Abweichung: C# verwendet verkaufte Schiffskennungen erneut; TIC-80 nicht.

## Bedienung

Die drei Reiter, vergrößerte Karte und Links-rechts-Aufteilung bleiben bestehen. Firma ist über Menü und Lübecker Hafen erreichbar. Firma zeigt Bargeld, Besitzwert, Nettovermögen, Rang, Kontorstufe und Schiffszahl n/32. Schiffskauf zeigt Preis, Kapazität, Eigenschaften und Freischaltung. Gesperrte Typen werden kenntlich gemacht und abgewiesen.

Flotte → Tun bietet Fahrt, Geschützkauf, Geschützverkauf und Schiffsverkauf. Markierungen verwenden stabile Kennungen; Verkäufe entfernen nur betroffene Markierungen und begrenzen den Cursor auf die nächstgelegene vorhandene Zeile. Leere Flotten bleiben bedienbar. Auslandshafen → Kontor bietet Ausbau und Verkauf mit Bestätigung.

Bei Hafenwechsel ist Grundware voreingestellt. A bzw. ein Mausknopf wechseln ab Stufe 3 zur Manufakturware, auch im Fahrtdialog. Bestätigungen nennen Ware, betroffene Schiffe, Betrag und Wirkung. Lange Vorschauen und Berichte sind blätterbar. Große Firmenwerte erscheinen vollständig im Detaildialog; Überläufe werden gemeldet.

X führt aus Firma und Verwaltungsansichten zurück. Erst im Hauptbildschirm öffnet X die Monatsbestätigung. Bestätigungen reagieren einmal je Tastendruck/Klick. Beide Eingabemethoden verwenden dieselben Aktionen.

| Nettovermögen ab | Rang |
|---:|---|
| darunter | Krämer |
| 20.000 | Kaufmann |
| 75.000 | Fernhändler |
| 200.000 | Patrizier |
| 500.000 | Ratsherr |
| 1.000.000 | Bürgermeister |

Rang hat keine Freischaltungswirkung, wird berechnet und nicht gespeichert. Rangänderungen durch Monatsabschluss erscheinen im Bericht.

## Format und Trennung

Neues `saveid`: **hanse-etappe4-v1**, Version **2**. Etappe-2-Cartridge und Lua-Quelle werden separat archiviert, keine Spielstandübernahme. Startdateien öffnen die neue Fassung mit `--soft`.

| Bestandteil je Sicherung | Byte |
|---|---:|
| Header mit Generation und CRC32 | 16 |
| Globale Werte | 32 |
| Kontore, Markt und Warenmengen | 64 |
| 32 Schiffseinträge × 10 | 320 |
| Belegt / Reserve im 512-Byte-Bereich | **432 / 80** |

Schiffseintrag: 4 Byte Kennung, 1 Byte Typ/Geschütze/Status/Saison, 1 Byte Ziel/Ware, je 2 Byte Salz- und Rückmenge. Typ Bits 0–1, Geschütze 2–3, Status 4, Saison 5–6; Bit 7 null. Zweites Byte: Ziel 0–2, Ware 3–6; Bit 7 null. Typ und Saison ab null, Reiseziel als Hafenindex minus eins. Hafenschiffe haben keine Fahrtdaten; ungenutzte Einträge sind vollständig null.

Decoder weist reservierte Bits, ungültige Typen, Kennungen und widersprüchliche Fahrtdaten ab. Grenzen werden aus der Formatgröße abgeleitet. CRC32, Datenfingerabdruck, wechselnde Sicherungen, Generationsüberlauf und Autosave vor dem Monat bleiben erhalten. Fehlgeschlagene Sicherung verhindert den Monatswechsel. Cursor, Markierungen und Bericht bleiben flüchtig.

## Lieferung und Abnahme

Cartridge, Quellen, erweiterte unabhängige C#-Vergleichsfälle, Anleitung und Prüfbericht. Prüfungen umfassen sämtliche Ausbau-/Restwerte, Schiffstypen, Geschützstufen, Manufakturen und Ranggrenzen, atomare Sammelaktionen, leere und volle Flotte, 33. Kauf, laufende Aufträge und reproduzierbare Zufallsfortsetzung. Die neue Bitkodierung, CRC, unbekannte Versionen und jede unterbrochene Schreibposition werden geprüft. Gemischte 32-Schiffs-Flotte mit Grund- und Manufakturfahrten wird über getrennte Prozesse gespeichert und identisch fortgesetzt.

Native TIC-80-Prüfungen und Bildschirmbilder, Software-Renderer, Regression des Grundhandels, Autosave, Bankrott und X Monat. Ausgelieferter Code unter 64 KiB; Diagnosefälle dürfen mehrere Cartridges verwenden. Freie menschliche Langzeit- und Balanceprüfung bleibt Etappe 7.

Planungsrahmen: **24–36 menschliche Arbeitsstunden**, mit Reserve **30–45 Stunden**. Kompakteres Speicherformat, 32 Schiffe, Anlagenverkauf und Sammelbedienung sind enthalten; keine erneute Anrechnung in späteren Etappen.
