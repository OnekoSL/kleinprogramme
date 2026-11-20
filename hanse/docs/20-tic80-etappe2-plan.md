# Hanse TIC-80 Etappe 2: spielbarer Grundhandel

Stand: 07.10.2026. Umgesetzt und geprüft; [Prüfbericht](21-tic80-etappe2-pruefung.md), [Start und Bedienung](../Hanse.TIC80/README.md).

## Ziel und Umfang

Der technische Prototyp wird zum spielbaren Grundhandel: Kontor errichten, Salzfahrt vorbereiten, Schiffe aussenden, Monat abschließen und Rückwaren verkaufen. Eine neue Partie beginnt im März 1400 mit 10.000 Mark, drei Handelsschiffen und Lübecker Kontor. Tastatur und Maus verwenden dieselben Aktionen. Die vergrößerte Karte und Links-rechts-Aufteilung bleiben erhalten.

Enthalten sind sieben Auslandshäfen, Grundwarenhandel, Saisonpreise, Wetterrisiken, Lagergrenzen und Bankrott. Schiffskauf, Geschützkauf, Kontorausbau, Manufakturhandel und Ränge folgen später. Alle 14 Waren bleiben im Lager sichtbar. Verwalter, Handelsautomatik, Gehälter, Verderb, Frische und Lageralter entfallen. Windows-Quellen und Windows-Spielstände werden nicht verändert.

## Regeln und Transaktionen

Das eigenständige Lua-Modul `ECON` bietet Kontorbau, Fahrt- und Verkaufsvorschauen, Aussenden, Verkaufen, Monatsabschluss, Besitzwert und Bankrottprüfung. `build`, `dispatch`, `sell` und `month` liefern einen neuen Zustand; der aufrufende UI-Code übernimmt ihn erst nach erfolgreicher Prüfung. Vorschauen verändern weder Zustand noch Zufallsfolge. Fehlerhafte Sammelaufträge und Überläufe führen zu keiner Teilbuchung.

- Auslandsfahrten benötigen ein vorhandenes Kontor. Neue Kontore erhalten Stufe 1. Baukosten, Salzpreis und Fahrtkosten stammen aus den vorhandenen JSON-Daten.
- Gemeinsame Salzmenge je ausgewähltem Schiff; bei Abfahrt werden Rückware, Rückmenge und Saison festgelegt. Fahrtkosten werden einmal einschließlich Salz gebucht. Rückkehr beim nächsten Monatswechsel.
- Verkaufserlös ist die Summe gerundeter Einzelpreise bei wachsender Marktsättigung. Unmittelbare Teilverkäufe erzielen denselben Erlös wie ein Gesamtverkauf.
- Geld und Mengenerträge verwenden geprüfte Ganzzahlarithmetik mit exakten Faktoren und Rundung von null weg. Nicht exakt darstellbare Faktoren werden abgewiesen.
- xorshift32 und Reihenfolge der Risikoprüfungen entsprechen der C#-Engine. Wetter wird aus der Abfahrtssaison rekonstruiert. Sturm und Piraten vermindern Ladung; Schiffe werden nicht zerstört.
- Besitzwert enthält Waren zum aktuellen Preis sowie Restwerte von Schiffen, Geschützen und Kontoren. Schulden mindestens in Höhe dieses Werts führen sofort zum Bankrott; ebenso der dritte negative Monatsabschluss in Folge.

Der Monatsabschluss berechnet einen vollständig geprüften Folgezustand auf einer Kopie: zunächst vorhandene Lagerüberschüsse entfernen und Minus-Zähler/Bankrott prüfen; nur bei aktiver Firma Monat erhöhen, Marktsättigung erholen, Fahrten zurückführen und erneut Bankrott prüfen. Rücklieferungen oberhalb der Kapazität bleiben bis zum nächsten Abschluss verkaufbar. Vor der Übernahme des Folgezustands wird der Ausgangszustand gespeichert. Bei Speicherfehler bleibt die laufende Partie einschließlich Zufallsfolge unverändert.

## Bedienung und Speicher

Im Startmenü stehen Fortsetzen, Neues Spiel und Hilfe. Fortsetzen ist ohne gültige Sicherung ausgegraut; eine Auswahl erklärt den Fehler und ersetzt keine Partie. Neue Spiele erhalten einen neuen, von null verschiedenen Seed aus Laufzeitzeitwerten und einem Zähler. Prüfungen verwenden feste Seeds.

Im Hafen erscheint je nach Zustand Kontor bauen, Fahrt oder in Lübeck Lager. Die Flotte verwendet markierte Schiffe oder ohne Markierung das ausgewählte Schiff. Der Fahrtvorschlag startet mit der kleinsten vollen Kapazität der Auswahl. Schiffe auf See machen den gesamten Auftrag ungültig. Die Vorschau zeigt Ziel, Schiffszahl, Salzmenge, Gesamtkosten, Rückware/-menge, Risiko und Erlös am heutigen Markt; letzterer ist keine Zusage für die Rückkehr.

Ohne Warenmarkierungen lässt sich eine Teilmenge verkaufen. Bei Markierungen wird jeder ausgewählte positive Bestand vollständig verkauft; Nullbestände entfallen. Die Vorschau zeigt Mengen und Gesamterlös. Links/rechts ändern Mengen um 1, oben/unten um 10; Mausknöpfe bieten dieselben Schritte und Max. Z bestätigt, X bricht ab. Sammelvorschauen und Monatsberichte sind mit Pfeilen oder Mausrad blätterbar.

Im Hauptbildschirm öffnet X den Monatswechsel, während X in anderen Ansichten zurückführt und Dialoge abbricht. Monatswechsel benötigt eine Bestätigung. Der letzte Bericht bleibt bis zum nächsten Abschluss verfügbar und enthält Rückkehr, Verluste, Lagerüberschüsse, Kasse und Bankrott. Bericht, Auswahl und Markierungen sind flüchtig. Bankrott sperrt Handelsbuchungen und Monatswechsel; Laden, Neues Spiel und Hilfe bleiben nutzbar.

Etappe 2 verwendet `hanse-etappe2-v1` und einen Fingerabdruck der vollständigen Wirtschaftsparameter. Etappe-1-Beispiele bleiben in ihrem eigenen Speicher und werden nicht importiert. Das Grundformat bleibt bei 368 Byte; zwei Bereiche zu je 512 Byte ermöglichen Rückfall auf die vorherige gültige Sicherung. Manuelles Speichern und Autosave verwenden dieselbe Folge. Laden kann deshalb den zuletzt abgeschlossenen Monat rückgängig machen. Stromausfallsicherheit wird nicht zugesichert.

## Prüfung und Lieferung

Ein separates C#-Referenzprogramm kompiliert die vorhandenen Engine-Quellen in seinem eigenen Projekt. Es deaktiviert Verderb in seinen eigenen Datenobjekten und verwendet einen leeren Autosave-Callback; Windows-Quellen, JSON-Dateien und Benutzer-Spielstände bleiben unverändert. Vergleichsfälle umfassen Preise, Fahrten, Verkäufe, Monate und Ereigniszweige.

Abnahme umfasst vollständigen Handel über beide Eingabemethoden, Rundung, Jahres-/Saisonwechsel, Teil- und Sammelaktionen, Bankrott, Speicherausfall, Neustart während einer Reise, gleiche Zufallsfortsetzung, beschädigte Sicherungen sowie native TIC-80-Darstellung und Software-Renderer. Zehn Jahre simulierten Handels ergänzen die Einzelfälle. Menschliche Bedien- und Balanceprüfung bleibt von automatisierten Tests zu unterscheiden.

Geliefert sind `dist/hanse.tic`, Lua-Quellen, Datenerzeugung, Pack-/Startskripte, Vergleichsfälle, Anleitung und Prüfbericht. Das Etappe-1-Cartridge bleibt separat erhalten. BAT und PowerShell starten die spielbare Fassung mit `--soft`.

Planungsrahmen: **30–45 Arbeitsstunden**, mit Reserve **38–56 Stunden**. Enthalten sind Handelsregeln, Grundoberfläche, Lagerbegrenzung und Speicheranbindung; diese Pakete werden nicht erneut als spätere Grundarbeiten angesetzt. Die Zahlen sind menschliche Schätzungen, keine gemessene Bearbeitungszeit.
