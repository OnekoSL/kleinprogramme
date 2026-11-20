# Auslandskontore und Manufakturen

Stand: 10.09.2026. Diese Erweiterung ist implementiert. Die Werte sind erste Balancingwerte.

## Sieben Handelszweige

| Hafen | Warenpaar | Manufaktur ab Stufe 3 | Rückmenge pro 100 Salz | Basispreis je Einheit, Mark | Gesamterlös der Rückladung, Mark |
|---|---|---|---:|---:|---:|
| Hamburg | Malz → Bier | Brauerei | 100 → 80 | 13 → 20 | 1.277 → 1.571 |
| Danzig | Getreide → Mehl | Mühle | 95 → 76 | 18 → 28 | 1.671 → 2.088 |
| Stockholm | Eisen → Werkzeuge | Schmiede | 90 → 72 | 20 → 32 | 1.761 → 2.264 |
| Bergen | Fisch → Stockfisch | Fischtrocknerei | 85 → 68 | 24 → 36 | 1.997 → 2.408 |
| Brügge | Tuch → Gewänder | Schneiderwerkstatt | 80 → 64 | 30 → 48 | 2.354 → 3.028 |
| Riga | Wachs → Kerzen | Kerzenzieherei | 75 → 60 | 40 → 64 | 2.951 → 3.783 |
| Nowgorod | Felle → Pelzmäntel | Kürschnerei | 70 → 56 | 58 → 92 | 3.990 → 5.083 |

Die Tabelle zeigt Basiswerte **ohne saisonale Mengen- oder Preisfaktoren**, ohne Reiseverluste und bei zuvor ungesättigtem Markt. Die Erlöse enthalten die Sättigung während des Verkaufs; Salz und Fahrtkosten sind noch abzuziehen. Saisonale Werte stehen in der [Warenübersicht](15-waren-saison-lager.md). Grundware und Manufakturware können deshalb je nach Jahreszeit unterschiedlich vorteilhaft sein.

Die Basis-Rückmenge der Manufakturware ist kleiner, ihr Stückpreis höher. Jede der 14 Waren hat einen eigenen Markt, eine eigene Lagergrenze und eigene Verkaufsregeln. Daten: [waren.json](../data/waren.json) und [staedte.json](../data/staedte.json).

## Ausbau und Bedienung

1. Stufe 1 erschließt den Handel mit der Grundware.
2. Stufe 2 kostet zusätzlich 50 % des ursprünglichen Kontorbaupreises und senkt Fahrtkosten um 5 %.
3. Stufe 3 kostet zusätzlich 100 % des ursprünglichen Kontorbaupreises. Sie senkt Fahrtkosten insgesamt um 10 % und eröffnet die jeweilige Manufaktur.

Unter **Flotte → Rückware** wählst du Grundware oder Manufakturware für die ausgewählten Schiffe. Vor Stufe 3 nennt die Auswahl die fehlende Voraussetzung; ein Versand damit wird ohne Buchung abgewiesen. Die Vorschau nennt die gewählte Ware und die Gesamtausgaben. Risiko und Gewinnaussichten erscheinen als grobe Einschätzung statt als Prozentzahl oder vorausberechneter Verkaufserlös. Verlustfahrten werden deutlich hervorgehoben.

Du schickst weiterhin Salz. Die Verarbeitung ist in der Rückmenge abgebildet und geschieht vor Ort innerhalb derselben einmonatigen Reise. Zusätzliche Materiallieferungen, Produktionsschritte, Personalstellen oder laufende Manufakturgebühren gibt es nicht. Fisch verdirbt schnell, Stockfisch bleibt lagerfähig. Mehl verdirbt wie Getreide langsam; Pelzmäntel bleiben im Gegensatz zu Fellen haltbar. [Lagerhaltung](15-waren-saison-lager.md).

Unter **Verwalter → Dauerfahrten → Rückware** lässt sich dieselbe Wahl speichern. Wiederkehrende Fahrten brauchen weiterhin einen angestellten, bezahlten Flottenverwalter und ausreichend Geld unter Wahrung der Reserve. Ausbauen allein startet keine Fahrten. Nach Kontorverkauf bleiben Aufträge samt Warenwahl erhalten, sind aber deaktiviert; vor neuer Manufakturnutzung ist wieder Stufe 3 nötig.

![Warenwahl bei Mindestgröße](images/manufaktur-1024.png)

## Spielstände und laufende Reisen

Neue Spielstände verwenden inzwischen **Version 5** mit [Kalender und Jahreszeiten](14-kalender-und-jahreszeiten.md). Version 1, unversionierte Stände und Version 2 werden übernommen:

- Vorhandenes Bier bleibt Bier, vorhandener Stockfisch bleibt Stockfisch. Historische Warenkennungen bleiben erhalten: `fisch` bezeichnet weiterhin Stockfisch; neuer unverarbeiteter Fisch heißt intern `rohfisch`.
- Alte laufende Reisen aus Hamburg liefern noch Bier, solche aus Bergen noch Stockfisch, jeweils in ihrer ursprünglichen Menge. Neue Grundwarenfahrten liefern Malz beziehungsweise Fisch.
- Bei jeder neuen Abfahrt werden Rückware und Menge vor Reiseverlusten gespeichert. Späterer Kontorausbau oder Änderungen an der nächsten Dauerfahrt ändern die laufende Reise nicht.
- Bisherige Daueraufträge verwenden künftig Grundware. Bestehende Verkaufsregeln und Sättigungen bleiben ihrer ursprünglichen Ware zugeordnet. Wer künftig Fisch oder Malz automatisch verkaufen will, richtet dafür eine eigene Regel ein.
- Bier und Stockfisch werden wie alle Waren zu den neuen Basispreisen bewertet. Eine bereits bankrotte Firma bleibt beendet, auch wenn ihr Besitz dadurch höher bewertet wird.
- Der Zufallszustand bleibt erhalten. Fehlerhafte Spielstände ersetzen das laufende Spiel nicht.

Nach Speichern mit Version 5 ist der Stand nicht mehr für die vorherige Programmfassung geeignet.

## Konsolenbefehle

```text
bauen hamburg
ausbauen hamburg
ausbauen hamburg
fahrt s1 hamburg voll manufaktur
senden s1 hamburg voll manufaktur
dauer s2 hamburg 50 an manufaktur
regel bier 15 10 an
```

`grund` und `manufaktur` sind optionale letzte Argumente für `fahrt`, `senden` und `dauer`. Ohne Angabe gilt Grundware. `markt` zeigt beide Waren je Hafen mit saisonalen Angebotshinweisen und aktuellen Preisen. `rohfisch` bezeichnet Fisch, `fisch` bezeichnet Stockfisch.

Prüfergebnisse und Grenzen: [Prüfprotokoll](12-pruefprotokoll.md).
