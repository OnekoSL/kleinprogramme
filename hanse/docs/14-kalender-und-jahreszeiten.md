# Kalender und Jahreszeiten

Stand: 10.09.2026. Die Erweiterung ist implementiert; Mengen- und Wetterwerte sind erste Balancingwerte.

## Ein Handelsjahr

Neue Firmen beginnen im **März 1400**. Jeder Monatsabschluss führt in den nächsten Kalendermonat; nach Dezember folgt Januar des nächsten Jahres. Die Kopfzeile zeigt beispielsweise „Dezember 1400 · Winter“. Das Handelsbuch trägt das Datum des abgeschlossenen Monats: Im Januar steht dort zuletzt Dezember.

| Jahreszeit | Monate | Sturmgefahr |
|---|---|---|
| Frühling | März–Mai | Üblich |
| Sommer | Juni–August | Geringer |
| Herbst | September–November | Am höchsten |
| Winter | Dezember–Februar | Erhöht |

Angebot, Nachfrage und Haltbarkeit sind je Ware festgelegt: [vollständige Warenübersicht](15-waren-saison-lager.md). Piraten erhalten keinen saisonalen Zuschlag. Die Jahreszeiten sind vereinfachte Spielregeln.

## Handel und Vorschau

Die Jahreszeit verändert die Rückmenge für dieselbe Salzladung. Grund- und Manufakturwaren verwenden jeweils ihren eigenen saisonalen Faktor. Deine Kosten bleiben gleich; eine Rücklieferung kann die Schiffskapazität nicht überschreiten. Für eine zu kleine Salzmenge ohne ganze Rückwareneinheit wird keine Fahrt gebucht.

Die Vorschau berücksichtigt Angebot und Sturmgefahr gemeinsam mit Schiffsschutz und Marktsättigung. Sie bleibt bei groben Einschätzungen und nennt bei Bedarf „Reichliches Angebot“ oder „Knappes Angebot“. Preise und Wahrscheinlichkeiten werden dadurch nicht als sichere Zukunftswerte angezeigt.

Für eine Fahrt gelten die Bedingungen **beim Aussenden**. Rückmenge, Ereignisrisiko und Sturmanteil werden dann gespeichert. Ein Wechsel der Jahreszeit während der Reise ändert die Fahrt nicht nachträglich. Ein Dauerauftrag verwendet bei jeder erneuten Abfahrt die dann geltenden Bedingungen. Nach den Verwalteraufträgen werden Verderb und Lagerüberschüsse geprüft. Frische Rücklieferungen werden danach eingelagert.

![Winterangebot](images/winter-1024.png)

## Speichern und alte Firmen

Neue Spielstände verwenden **Version 5**. Version 4 wird unter Erhalt ihres Kalenders übernommen; bisherige Lagerware startet einmalig frisch. Kalenderbeginn, Fortschritt und Lageralter sind gespeichert; spätere Änderungen des Startdatums in der Konfiguration verschieben bestehende Firmen nicht. Der gespeicherte Zufallszustand bleibt erhalten.

Spielstände der Versionen 1–3 und unversionierte Stände bekommen beim Übernehmen einen Kalenderbeginn aus der Startkonfiguration. Ihr bisheriger Fortschritt wird darauf abgebildet: Runde 1 entspricht standardmäßig März 1400, Runde 10 Dezember 1400. Alte Handelsberichte erhalten entsprechend Monatsnamen.

Bereits laufende alte Reisen behalten ihre gespeicherte Rückware und Menge sowie die bisherige, nicht saisonale Ereignisverteilung. Erst neu ausgesandte Fahrten nutzen die Jahreszeiten. Eine ältere Programmfassung kann einen neu gespeicherten Version-5-Spielstand nicht laden.

## Konfiguration und Prüfgrenze

[Kalenderdaten](../data/kalender.json) enthalten Startjahr, Startmonat sowie vier Jahreszeiten mit Monaten, Sturmfaktor sowie Mengen- und Preisfaktoren je Ware. Kalenderfelder, Monatszuordnung und Faktoren werden beim Laden geprüft. Technische Zahlen stehen in [data/README.md](../data/README.md).

Kalenderwechsel, Warenangebot, Manufakturen, Sturmanteil, Dauerfahrten, Schiffskapazität, alte Reisen und reproduzierbare Speicherung sind geprüft. Die neue Balance ist damit funktional geprüft, nicht abschließend spielerisch erprobt. [Prüfprotokoll](12-pruefprotokoll.md).
