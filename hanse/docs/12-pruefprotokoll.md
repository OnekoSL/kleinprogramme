# Prüfprotokoll – Jahreszeiten und Lagerhaltung

> Historischer Prüfbericht aus der Entwicklung.

Stand: 10.09.2026. .NET SDK 10.0.303 unter Windows.

## Aktuelle Ergebnisse

| Prüfung | Ergebnis | Nachweis |
|---|---|---|
| Vollständiger Build aller vier Projekte, separate Ausgabe | 0 Warnungen, 0 Fehler | – |
| Vollständiger Build, reguläre Ausgabe | 0 Warnungen, 0 Fehler | – |
| Engine-Testläufer | 83 Szenarien bestanden, 0 fehlgeschlagen | – |
| WinForms-Start | Smoke OK | Im abschließenden Prüflauf ausgeführt |
| Automatisierter Oberflächendurchlauf | Manufaktur, beide Verwalter, automatische Lieferung und Verkauf bis August 1401, Spielmonat 18 | – |
| Lageransicht und Bericht bei 1024 × 700 | „Bald verkaufen“ und verdorbene Warenmenge bestätigt; Lageransicht visuell kontrolliert | [Lager](images/lagerwarnung-1024.png), [Bericht](images/verderb-1024.png) |

Beide Ausgaben enthalten denselben aktuellen Quell- und Datenstand. Keine laufende Partie wurde beendet. Konsolenprüfung und Oberflächentest verwenden isolierte Prüfstände; produktive Autosaves wurden nicht überschrieben.

## Neue Warenregeln

Die 14 zusätzlichen Szenarien prüfen:

- Angebots- und Preissaisons aller 14 Waren, Bezeichnung Felle und die fünf verderblichen Waren.
- Unabhängige Saisons der Grund- und Manufakturwaren, kleinere Salzladungen und Kapazitätsgrenze.
- Identische Erlöse für geteilte und gemeinsame Verkäufe in allen Jahreszeiten.
- Frischefrist für Fisch, drei Monate bei langsam verderblichen Waren und haltbare Fertigwaren.
- Ältere Ware zuerst, getrenntes Alter aufeinanderfolgender Lieferungen und Zusammenfassung gleichzeitiger Lieferungen.
- Verkauf durch bezahltes Personal vor dem Verderb, Mindestpreis und Restbestand als Verkaufsgrenze.
- Sofortpleite durch Verderb und durch saisonalen Wertverlust beim Monatswechsel.
- Migration von Version 4: alte Ware frisch, Warenkennungen und laufende Reisen erhalten.
- Version 5: Lageralter und Zufallszustand bleiben auch bei wiederholtem Laden erhalten.
- Fehlende, doppelte, widersprüchliche und zukünftige Lagerposten: keine Übernahme; fehlgeschlagenes Autosave verändert auch das Alter nicht.
- Ungültige saisonale Preisfaktoren und Haltbarkeitswerte werden abgewiesen.

Die bestehenden 69 Szenarien bleiben erfolgreich. Preisabhängige Erwartungen berücksichtigen jetzt die saisonalen Preise. Die früher geerbte Pelzmantel-Saison wurde durch die eigene Angebotssaison ersetzt. Der Manufakturtest verlangt keinen jederzeit höheren Erlös als für Grundware, weil verschiedene Nachfrage- und Angebotszeiten diese Wahl nun bewusst verändern.

## Bestehende Regressionen

Weiterhin geprüft sind gemeinsame Fahrtvorschauen, vollständige Sammelbuchungen, frische Lagerüberschüsse, Marktsättigung, Gehälter, Reserve, Prioritäten, Verkaufsregeln, Entlassung, Schiffstypen, Sturm- und Piratenverluste, Restwerte, Monatsberichte, Autosavefehler und deterministische Speicherung.

Die Schuldengrenze wird nach vollständigen Aktionen einschließlich neu erworbener Anlagen, nach Warenwertverlust und beim Monatsabschluss geprüft. Ohne Personal läuft keine Automatik. Manuell ausgesandte Schiffe werden nicht doppelt disponiert. Grund- und Manufakturwaren haben getrennte Märkte. Unversionierte Spielstände und Versionen 1–4 werden übernommen; laufende historische Reisen behalten ihre damals gespeicherten Werte.

Die grobe Fahrtvorschau bleibt zustandslos und bewertet die gesamte Auswahl einschließlich Sättigung und möglicher Reiseverluste zum heutigen Markt. Das Handelsbuch bündelt gelieferte Warenmengen je Herkunft, Verwalterdienste und Ereignisse. Wichtige Hinweise bleiben erhalten. Kalender, Jahreswechsel und von der Saison unabhängige Piratenwahrscheinlichkeit sind ebenfalls geprüft.

## Spielverlauf und Prüfgrenzen

Der Engine-Durchlauf mit regulärem Startgeld erreicht beide Verwalter im April 1402, Spielmonat 26. Der Oberflächendurchlauf baut zusätzlich die Bergener Manufaktur aus und erreicht beide Verwalter samt automatischem Verkauf im August 1401, Spielmonat 18. Beide verwenden zur Reproduzierbarkeit keine Reiseverluste; separate Engine-Tests erzwingen Sturm und Piraterie.

Diese automatisierten Durchläufe belegen Erreichbarkeit und Zusammenspiel. Sie ersetzen keinen freien manuellen Spieltest und keine Langzeitprüfung der Balance. Andere Windows-Versionen und hohe DPI-Skalierungen wurden nicht gesondert geprüft. Die Konsolenprüfung lädt einen vorbereiteten isolierten Lagerbestand und führt keinen Monatswechsel aus.

## Reproduzieren und frühere Nachweise

Kommandos: [BUILD.md](../BUILD.md). Regeln: [Waren und Lagerhaltung](15-waren-saison-lager.md). Der UI-Test erzeugt zusätzliche PNGs im Temp-Ordner `Hanse-Waren-Check`.


Vor dieser Umsetzung wurden Quellen, Daten und Dokumentation im lokalen Temp-Ordner `Hanse-vor-Warenregeln-20260910-165646` gesichert. Das Projekt besitzt kein eigenes Git-Verzeichnis; es wurde kein Commit angelegt.

## Kartenaktualisierung vom 11.09.2026

Die Seekarte wurde ersetzt; Wirtschaftsregeln bleiben unverändert. Beide Builds, Smoke-Test und der erweiterte Oberflächendurchlauf einschließlich aller Hafen-Klickziele bestehen. [Details und Bildvorschauen](16-seekarte.md).
