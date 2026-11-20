# Regeln und Rechenmodell, Version 1

Alle Regeln gelten gleichermaßen für Menschen und Computer. Die Konstanten und
Formeln stehen zentral im [Regelkern](../src/rules.c) und in [game.h](../src/game.h).
Ganzzahlige Division rundet ab; Saatgut, Zinsen und Handelsgebühren werden
aufgerundet. Werte werden an ihren angegebenen Grenzen begrenzt.

## Start und Grenzen

Jedes Land beginnt mit 1.000 Einwohnern, 300 Land, 1.000 Korn, 1.500 Talern und
60 Zufriedenheit. Es bestehen keine Schulden und keine Gebäude. Eine Partie
umfasst 30 Jahre. Die vier Ländernamen sind Adlerfels, Lindenau, Falkenmark und
Rosenheim. Die Spielerzahl ändert die Wirtschaft nicht.

| Größe | Bereich |
|---|---|
| Einwohner | 100–10.000 |
| Land | 50–3.000 |
| Getreide während der Berechnung | 0–20.000; anschließend Lagergrenze |
| Geld, Kreditschuld, Rückstand | jeweils 0–60.000 |
| Zufriedenheit | 0–100 |
| Gebäude | jeweils Stufe 0–3 |
| Jahresauftrag Getreide | -4.000 bis +4.000 |
| Jahresauftrag Land | -200 bis +200 |
| Kredit-/Tilgungsauftrag | -4.000 bis +4.000, zusätzlich Finanzgrenzen |

## Finanzen und Markt

Der Steuersatz ist in einzelnen Prozentpunkten von 0 bis 40 wählbar.
Jahressteuer = Einwohner zu Jahresbeginn × Steuersatz / 100.
Die bestehende Markthalle zahlt zusätzlich 65 Taler je Stufe. Ein Handelserlös,
Notkredit oder einmaliger Ereignisbonus zählt nicht als laufendes Einkommen
für den Schatzmeister.

Das Kreditlimit beträgt 40 Prozent der Einwohnerzahl, entsprechend zwei
normalen Jahressteuern zu je 20 Prozent. Bereits vorhandene Kredite werden
abgezogen. Sinkt das Limit unter die vorhandene Schuld, wird kein Kredit
weggenommen; zusätzliche Aufnahme ist dann gesperrt. Tilgung bedient zuerst
Rückstände, anschließend die Kreditschuld.

Käufe werden mit dem vorhandenen Geld nach Kreditaktion budgetiert, ohne
zukünftige Steuern oder Verkaufserlöse vorwegzunehmen. Bei knappem Budget hat
Getreide Vorrang vor Land. Verkäufe dürfen den vorhandenen Bestand nicht
überschreiten; mindestens 50 Land bleiben erhalten.

Der Außenmarkt bietet und kauft jährlich jeweils 1.200 Korn und 60 Land.
Spielerangebote und -nachfrage kommen hinzu. Für Käufer ist maximal das
Spielerangebot plus Außenmarktangebot ausführbar; für Verkäufer maximal die
Spielernachfrage plus Außenmarktnachfrage. Die beiden Mengen werden proportional
auf ihre Teilnehmer verteilt. Rundungsreste erhalten die Spieler beginnend mit
einem jährlich rotierenden Platz. Kein Vorteil entsteht durch die Reihenfolge
der Eingabe.

Korn startet bei 2 Talern je Einheit und bleibt zwischen 1 und 6. Land startet
bei 20 und bleibt zwischen 10 und 40. Eine Gebühr von aufgerundeten 5 Prozent
des gesamten Auftragswerts kommt beim Kaufen hinzu beziehungsweise wird beim
Verkaufen abgezogen. Übersteigt die Nachfrage das Spielerangebot um mehr als
ein Viertel des Außenmarktangebots, steigt der Preis nächstes Jahr um eins.
Bei entsprechendem Angebotsüberhang sinkt er um eins. Ansonsten bleibt er gleich.

## Aussaat, Wetter und Ernährung

Bestellbare Fläche = Minimum aus Land, Einwohnern / 3 und Getreide × 10.
Saatgut = aufgerundete bestellbare Fläche / 10; es wird vor der Ernte verbraucht.
Gekauftes Land ist sofort verfügbar, verkaufte Flächen entfallen sofort.

Normale Ernte = bestellbare Fläche × 4 × (100 + 15 × Mühlenstufe) / 100.
Das Wetter skaliert diese Menge für alle Länder gemeinsam:

| Erntefaktor | Wahrscheinlichkeit |
|---|---|
| 70 % | 10 % |
| 85 % | 20 % |
| 100 % | 40 % |
| 115 % | 20 % |
| 130 % | 10 % |

Bei Zufriedenheit unter 40 wird die Ernte zusätzlich mit
`(60 + Zufriedenheit) / 100` multipliziert. Bei 0 bleiben also 60 Prozent
der ansonsten möglichen Ernte. Die KI berücksichtigt diese Wirkung in ihren
Vorschauen.

Pro Land wird danach ein Ereignis gezogen: 8 % Krankheit, 8 % Reparaturen,
8 % Handelschance, 8 % lokale Mehrernte, 68 % ruhiges Jahr. Krankheit kostet
`(4 - Hospitalstufe)` Prozent der Einwohner. Reparaturen kosten 10 Prozent der
Einwohnerzahl, höchstens 400 Taler. Handelschancen bringen 120 Taler, lokale
Mehrernte erhöht die Ernte um 10 Prozent. Neue Hospitalstufen wirken erst
nächstes Jahr.

Der normale Nahrungsbedarf beträgt ein Korn je Einwohner. Die gewählte Ration
verlangt 80, 100 oder 120 Prozent davon; ausgegeben wird höchstens der vorhandene
Bestand. Die Versorgung wird gegen den normalen Bedarf gemessen. Eine vollständig
ausgegebene 80-Prozent-Ration ist weiterhin Unterversorgung.

## Ausbau, Unterhalt und Bevölkerung

| Gebäude | Baukosten für Stufe n | Jährlicher Unterhalt | Wirkung je Stufe |
|---|---|---|---|
| Kornspeicher | 180 × n² | 3 × n² | +1.200 Lagerkapazität, -3 Prozentpunkte Verderb |
| Mühle | 220 × n² | 5 × n² | +15 Prozentpunkte Ertrag |
| Markthalle | 260 × n² | 6 × n² | +65 Taler Einkommen |
| Hospital | 180 × n² | 4 × n² | -1 Prozentpunkt Krankheitsverlust |

Die Baukosten fallen sofort an. Wirkung und Unterhalt der neuen Stufe beginnen
erst nächstes Jahr. Bei Jahresbeginn vorhandene Rückstände sperren Bauaufträge
für dieses Jahr, auch wenn gleichzeitig getilgt wird. Nicht finanzierbare
Bauvorhaben entfallen ohne Baukosten.

Pflichtkosten bestehen aus Einwohnern / 25 Verwaltung, Gebäudeunterhalt und
aufgerundeten 10 Prozent Kreditzinsen. Unbezahlte Kosten werden Rückstände;
sie verzinsen sich nicht zusätzlich. Sie sperren Wachstum und Neubauten,
verschlechtern Zufriedenheit und Wahlbewertung. Sie werden durch bewusste
Tilgung abgetragen und verschwinden nicht durch spätere Steuerzahlungen.

Änderung der Zufriedenheit:

- Bis 20 Prozent Steuern: `+(20 - Steuern) / 5`.
- Über 20 Prozent Steuern: `-(Steuern - 20) / 2`.
- Versorgung ab 120 Prozent: +3; ab 100 Prozent: +1.
- Unter 100 Prozent: `-((100 - Versorgung) / 4 + 1)`.
- Vorhandene Rückstände nach Kostenabrechnung: zusätzlich -4.

Bei Versorgung unter 95 Prozent verlassen
`Einwohner × (100 - Versorgung) / 400 + 1` Menschen das Land.
Andernfalls verursacht Zufriedenheit unter 40 einen Verlust von
`Einwohner × (41 - Zufriedenheit) / 500 + 1`.
Sonst wächst das Land um 2–5 Prozent abhängig von der Zufriedenheit.
Wachstum ist auf fünf Einwohner je Land begrenzt und entfällt bei Rückständen.
Der Mindestbestand von 100 Einwohnern bleibt auch bei Krankheiten erhalten.

Das Lager fasst zunächst 1.000 Korn, dazu 1.200 je Speicherstufe. Überschüsse
verfallen. Vom verbleibenden Bestand verderben 10, 7, 4 oder 1 Prozent entsprechend
der bisherigen Speicherstufe. Der Jahresbericht fasst Überlauf und Verderb zusammen.

## Kurfürsten und Titel

Jährlich entstehen fünf Werte von 0–100; negative Ergebnisse werden null,
größere Ergebnisse hundert. `Versorgung` ist hier höchstens 100, sofern nicht
anders angegeben. Die Wahl verwendet je Kategorie die letzten fünf Jahreswerte.
Vorher werden nur bereits abgeschlossene Jahre gemittelt.

1. **Schatzmeister:** 40 + 100 × (laufendes Einkommen - Pflicht-/Ereigniskosten)
   / (Einwohner + 1), abzüglich 60 × Kredit / (Einwohner + 1) und
   100 × Rückstand / (Einwohner + 1). Investitionskosten sind keine laufenden Kosten.
2. **Landeshüter:** 70 Prozent der Versorgung, dazu bis zu 30 Reservepunkte
   aus 30 × gelagertem Korn / (Einwohner + 1).
3. **Bürgervertreter:** Zufriedenheit abzüglich fehlender Versorgungsprozente.
4. **Baumeister:** Summe aller Gebäudestufen × 100 / 12; bei Rückständen null.
5. **Reichsverwalter:** Einwohner × 25 / 1.000 + Zufriedenheit / 4,
   abzüglich fehlender Versorgungsprozente.

Titel verwenden den Durchschnitt der fünf Werte des gerade abgeschlossenen
Jahres: Graf ab 45, Fürst ab 60, Herzog ab 75. Titel sinken nicht wieder.

Jeder Kurfürst wählt den Kandidaten mit seinem höchsten Kategorie-Mittelwert.
Bei Gleichheit entscheidet die Summe der fünf Mittelwerte. Bleibt Gleichstand,
enthält sich der Kurfürst. Drei Stimmen beenden den ersten Wahlgang.
Sonst qualifizieren Stimmenzahl und anschließend Gesamtwert die besten zwei.
Ein exakter Gleichstand an der Qualifikationsgrenze nimmt alle gleichrangigen
Kandidaten mit in die Stichwahl. Dort wird mit denselben Regeln neu abgestimmt.
Die meisten Stimmen gewinnen, danach entscheidet der Gesamtwert. Vollständig
gleichwertige Sieger teilen sich die Krone; kein Sitzplatz oder Zufallswurf
entscheidet die Wahl.

## Computergegner

Die KI erhält ausschließlich `World`, ohne Zufallszustand und ohne aktuelle
Aufträge. Sie bewertet höchstens sechs Kandidaten: Geld behalten, eines von vier
Gebäuden ausbauen oder Land kaufen. Jeder Kandidat wird mit dem gemeinsamen
Regelkern für normale Ernte und 70-Prozent-Ernte berechnet. Die Vorschau nimmt
vollständigen Handel an; Marktknappheit bleibt ein Risiko wie für Menschen.

Verwalter gewichten Reserven, Kaufleute Einkommen, Reformer Zufriedenheit und
Wachstum stärker. Schulden, Rückstände und drohende Versorgungslücken geben
Abzüge. Eine aus öffentlich bekanntem Jahr und Sitzplatz abgeleitete Variation
löst gleiche Kandidatenbewertungen auf. Die KI liest keine künftigen Ereignisse
und verwendet keine Ressourcenboni.
