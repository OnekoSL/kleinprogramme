# Regeln und Rechenmodell, Version 5

Alle Regeln gelten gleichermaßen für Menschen und Computer. Die Konstanten und
Formeln stehen zentral im [Regelkern](../src/rules.c) und in [game.h](../src/game.h).
Ganzzahlige Division rundet ab; Saatgut, Kreditzinsen und Handelsgebühren werden
aufgerundet. Werte werden an ihren angegebenen Grenzen begrenzt.

## Start und Grenzen

Jedes Land beginnt mit 1.000 Einwohnern, 300 Land, 1.000 Korn, 1.500 Talern und
60 Zufriedenheit. Es bestehen keine Schulden und keine Gebäude. Eine Partie
umfasst zwei Generationen mit insgesamt 60 Jahren. Die vier Ländernamen sind Adlerfels, Lindenau, Falkenmark und
Rosenheim. Die Spielerzahl ändert die Wirtschaft nicht.

Nach Jahr 30 wird erstmals gewählt. Der Erbe übernimmt Bevölkerung, Vermögen,
Gebäude, Schulden, Zufriedenheit und bisherige Entwicklung unverändert. Die
erste Wahl mit Stimmen und Punkten bleibt gespeichert. Nach Jahr 60 folgt die
Nachfolgewahl. Jede Wahl bewertet die unmittelbar vorausgegangenen fünf Jahre.
Die Web-Bestenliste addiert die Gesamtpunkte beider Wahlen (höchstens 1.000).

| Größe | Bereich |
|---|---|
| Einwohner | 100–10.000 |
| Land | 50–3.000 |
| Getreide während der Berechnung | 0–20.000; anschließend Lagergrenze |
| Kasse, Geldanlage | jeweils 0–60.000 |
| Gemeinsame Kreditschuld | 0–100.000.000; reguläres Kreditlimit siehe unten |
| Zufriedenheit | 0–100 |
| Gebäude | jeweils Stufe 0–3 |
| Jahresauftrag Getreide | -4.000 bis +4.000 |
| Jahresauftrag Land | -200 bis +200 |
| Kredit-/Tilgungsauftrag | -4.000 bis +4.000, zusätzlich Finanzgrenzen |
| Anlage-/Abhebungsauftrag | -4.000 bis +4.000, zusätzlich Guthaben und Kasse |

## Finanzen und Markt

Der Steuersatz ist in einzelnen Prozentpunkten von 0 bis 40 wählbar.
Jahressteuer = Einwohner zu Jahresbeginn × Steuersatz / 100. Gutgeschrieben und
im Bericht ausgewiesen wird höchstens der noch freie Platz in der Kasse.
Die bestehende Markthalle zahlt zusätzlich 65 Taler je Stufe. Kaiserzulagen und
tatsächlich gutgeschriebene Ereignisboni zählen ebenfalls zu den Einnahmen und
zur Finanzbewertung. Handelserlös und Notkredit zählen nicht dazu. Im Bericht
stehen Einnahmen und Kosten als Gesamtsummen; Ereignis- und Hofstaatsangaben
erläutern darin bereits enthaltene Beträge.

Kredit und frühere Rückstände bilden eine gemeinsame Schuld. Fehlende Taler bei
Pflicht- oder Ereigniskosten erhöhen dieses Konto. Das reguläre Kreditlimit
beträgt 40 Prozent der Einwohnerzahl. Neue Kredite sind nur innerhalb des Limits
möglich. Eine Tilgung senkt direkt die gemeinsame Schuld.

Die Bankanlage erhält jährlich abgerundete 5 Prozent Zinsen. Diese werden nach
den Ereignissen, vor den Jahreskosten auf die Anlage gutgeschrieben und gehören
zu den Einnahmen, jedoch nicht zur Kasse. Die Gutschrift ist durch die Anlagegrenze
begrenzt. Kreditzinsen betragen aufgerundete 10 Prozent der zu diesem Zeitpunkt
bestehenden Schuld; sie gehören zu den Jahreskosten. Beide Konten werden getrennt
verzinst, sodass kreditfinanzierte Anlagen keinen Zinsgewinn bringen.

Aufträge werden in dieser Reihenfolge budgetiert und ausgeführt: freiwilliger
Gebäudeverkauf, Abhebung, Kreditaufnahme oder Tilgung, Einzahlung, Korn- und
Landhandel. Nur der volle Gebäudeverkaufserlös wird akzeptiert; bei unzureichendem
Platz in der Kasse entfällt der Verkauf. Künftige Steuern und Erlöse aus dem Korn-
und Landhandel werden bei der Kaufplanung nicht vorweggenommen. Bei knappem
Budget hat Getreide Vorrang vor Land. Verkäufe dürfen den Bestand nicht
überschreiten; mindestens 50 Land oder, falls größer, die gesamte bebaute Fläche
bleiben erhalten.

Nach Versorgung, Kosten, Bevölkerungsänderung und Lagerverlusten wird das dann
gültige Kreditlimit geprüft. Eine Überschreitung wird automatisch abgetragen:

1. Verfügbare Kasse, danach Geldanlage jeweils nur bis zur nötigen Tilgung.
2. Gebäudestufen: zuerst die oberste Stufe mit dem höchsten Rückkaufwert.
   Bei Gleichstand: Kornspeicher, Mühle, Markthalle, Hospital, Dorf, Palast,
   Kirche. Jede Stufe bringt
   60 Prozent ihres Baupreises; ein Überschuss bleibt in der Kasse.
3. Verbleibendes Korn, danach freies Land bis zum Mindestbestand von 50.
   Diese Verkäufe verwenden den zu Jahresbeginn angezeigten Preis minus
   aufgerundete 5 Prozent Gebühr und sind von der normalen Marktnachfrage unabhängig.

Verkauft wird jeweils nur so viel wie nötig. Reichen alle verfügbaren Werte nicht,
bleibt die ungedeckte Schuld bestehen. Die Verwertung zählt nicht zum regulären
Marktvolumen und beeinflusst den Folgepreis nicht. Der Bericht weist Entnahme,
verkaufte Mengen, Erlös und automatische Tilgung einzeln aus. Kapitalumschichtungen
sind keine laufenden Einnahmen oder Kosten.

Der Außenmarkt bietet und kauft jährlich jeweils 600–1.800 Korn in Schritten
von 100 und 30–90 Land in Schritten von 5. Alle vier Mengen werden zu Spielbeginn
und nach jedem Jahr unabhängig neu gezogen und stehen vor der Planung fest.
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

Freies Ackerland = Maximum aus 0 und Land abzüglich der von Gebäuden belegten
Fläche. Bestellbare Fläche = Minimum aus freiem Ackerland, Einwohnern / 3 und
Getreide × 10. Bei älteren Spielständen mit mehr Gebäudefläche als Land bleibt
die Erntefläche null, bis genügend Land hinzugekauft wurde.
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

Ereignisjahre liegen unregelmäßig zwei oder drei Jahre auseinander. Jahr 1
bleibt ruhig. Nach zwei Jahren wird mit 75 Prozent Wahrscheinlichkeit ein
Ereignisjahr ausgelöst; spätestens nach drei Jahren sicher. Das ergibt etwa
13 Ereignisjahre pro Generation. Das Wetter wechselt weiterhin jedes Jahr.
In einem Ereignisjahr erhält jedes Land unabhängig eines von acht
gleichwahrscheinlichen Ereignissen:

| Ereignis | Wirkung vor Versorgung und normalem Wachstum |
|---|---|
| Krankheit | Verlust von `(4 - Hospitalstufe)` Prozent der Menschen, mindestens 100 bleiben |
| Unwetterschäden | Kosten von Einwohnern / 10, höchstens 400 Taler |
| Handelschance | +120 Taler |
| Reiche Ernte | +10 Prozent Ernte |
| Dürre | −20 Prozent Ernte |
| Zuwanderung | Bis zu 60 zusätzliche Menschen, begrenzt auf fünf je Land und 10.000 insgesamt |
| Vorratsschädlinge | Verlust von `10 - 2 × Speicherstufe` Prozent des Korns nach der Ernte |
| Schatzfund | +200 Taler |

Geld- und Kornobergrenzen bleiben wirksam. Der Bericht weist tatsächliche
Gutschriften aus; Kosten bleiben auch dann Kosten, wenn sie den Kredit erhöhen. Neue Gebäude schützen erst im Folgejahr.

Der normale Nahrungsbedarf beträgt ohne Dorf ein Korn je Einwohner. Mit einer
bereits wirksamen Dorfstufe `d` gilt nach den Ereignissen:
`Normalbedarf = floor(Einwohner × (100 - 5 × d) / 100)`.
Die gewählte Ration verlangt anschließend abgerundete 80, 100 oder 120 Prozent
dieses Normalbedarfs; ausgegeben wird höchstens der vorhandene Kornbestand.
`Versorgung = min(120, floor(ausgegebenes Korn × 100 / Normalbedarf))`.
Eine vollständig ausgegebene 80-Prozent-Ration bleibt damit Unterversorgung;
das Dorf verursacht keine scheinbare Versorgungslücke durch einen unveränderten
Vergleichsbedarf. Der Bericht nennt den Normalbedarf und als Dorfersparnis
`Einwohner - Normalbedarf`, vor Anwendung der gewählten Ration. Die Rundung kann
die Ersparnis um weniger als ein Korn über den rechnerischen Prozentwert heben.

## Kaiseramt in der zweiten Generation

Die Sieger der ersten Wahl führen das Kaiseramt in den Jahren 31–60. Jeder
Kaiser erhält jährlich 180 Taler, soweit die Geldobergrenze dies zulässt.
Der Hofstaat kostet jährlich `120 + Einwohner / 25` Taler zusätzlich zum
normalen Unterhalt. Maßgeblich ist die Bevölkerung nach den Ereignissen und
vor dem normalen Wachstum. Unbezahlter Hofstaat erhöht den Kredit. Die
Vorschau enthält Zulage und Hofstaat, aber keine zufälligen Ereignisse.

In jedem Ereignisjahr erhält jeder amtierende Kaiser außerdem unabhängig
eines von sechs gleichwahrscheinlichen Hofereignissen:

| Hofereignis | Wirkung |
|---|---|
| Grenzkrieg | −300 Taler, bis zu −150 Korn, −2 Prozent Einwohner (mindestens 100 bleiben), −3 Zufriedenheit |
| Reichstribut | +250 Taler |
| Hofintrige | −150 Taler, −4 Zufriedenheit |
| Reichstag | +120 Taler, +3 Zufriedenheit |
| Kaiserhochzeit | −200 Taler, +5 Zufriedenheit |
| Friedensvertrag | +180 Taler, +2 Zufriedenheit |

Hofereignisse werden nach gewöhnlichen Ereignissen und Ernte, vor Versorgung,
Unterhalt und Wachstum abgerechnet. Kornverluste erscheinen auch im gesamten
Lagerverlust. Bei geteilter Krone erhält jeder Mitkaiser die volle Zulage,
trägt den vollen Hofstaat und zieht eigene Hofereignisse.

## Ausbau, Unterhalt und Bevölkerung

| Gebäude | Baukosten für Stufe n | Jährlicher Unterhalt | Land je Stufe | Wirkung je Stufe |
|---|---|---|---|---|
| Kornspeicher | 180 × n² | 3 × n² | 10 | +1.200 Lagerkapazität, -3 Prozentpunkte Verderb |
| Mühle | 220 × n² | 5 × n² | 20 | +15 Prozentpunkte Ertrag |
| Markthalle | 260 × n² | 6 × n² | 15 | +65 Taler Einkommen |
| Hospital | 180 × n² | 4 × n² | 10 | -1 Prozentpunkt Krankheitsverlust |
| Dorf | 300 × n² | 6 × n² | 25 | -5 Prozentpunkte normaler Kornbedarf, +1 Prozentpunkt gesundes Wachstum |
| Palast | 600 × n² | 20 × n² | 30 | +5 zum Jahreswert des Reichsverwalters, höchstens 100 insgesamt |
| Kirche | 240 × n² | 5 × n² | 15 | +1 Zufriedenheit jährlich, höchstens 100 insgesamt |

Alle sieben Gebäude sind bis Stufe 3 ausbaubar. Bei Dorf Stufe 3 bleiben somit
85 Prozent des gewöhnlichen Kornbedarfs; Palast Stufe 3 kostet jährlich
180 Taler Unterhalt. Die Landfläche ist die Summe aller Stufen mal Landbedarf.

Jede neue Stufe belegt sofort zusätzliches Land, das schon in diesem Jahr für
Korn fehlt. Eine Mühle auf Stufe 3 belegt insgesamt 60 Land. Der Bau wird nach
dem tatsächlich ausgeführten Handel geprüft und entfällt bei zu wenig freiem
Land ohne Baukosten. Ein Landkauf kann daher einen Bau ermöglichen; bei knappen
Marktmengen ist die Vorschau keine Baugarantie.

Die Baukosten fallen sofort an. Wirkung und Unterhalt der neuen Stufe beginnen
erst nächstes Jahr. Ein zum Bauzeitpunkt überschrittenes Kreditlimit verhindert
den Ausbau; eine vorherige Tilgung kann ihn ermöglichen. Nicht finanzierbare
Bauvorhaben entfallen ohne Baukosten.

Alternativ zum Ausbau kann jährlich die höchste Stufe eines Gebäudes freiwillig
verkauft werden. Der Erlös beträgt 60 Prozent ihres Baupreises (beispielsweise
Mühle Stufe 2: 220 × 4 × 60 % = 528 Taler). Verkauf, Flächenfreigabe und Wegfall
der Wirkung erfolgen vor Handel, Einnahmen und Ernte. Bei einer automatischen
Verwertung am Jahresende endet die Wirkung dagegen erst für das Folgejahr.

Pflichtkosten bestehen aus Einwohnern / 25 Verwaltung, Gebäudeunterhalt,
Kreditzinsen und gegebenenfalls Hofstaat. Unbezahlte Kosten erhöhen den gemeinsamen
Kredit. Eine Überschreitung nach der Kostenabrechnung vermindert die Zufriedenheit
um vier Punkte und verhindert positives Bevölkerungswachstum. Die anschließende
Verwertung kann die Schuld noch im selben Jahresabschluss unter das Limit bringen.

Änderung der Zufriedenheit:

- Bis 20 Prozent Steuern: `+(20 - Steuern) / 5`.
- Über 20 Prozent Steuern: `-(Steuern - 20) / 2`, abgerundet. Bei 25 Prozent sind das −3 Punkte.
- Versorgung ab 120 Prozent: +3; ab 100 Prozent: +1.
- Unter 100 Prozent: `-((100 - Versorgung) / 4 + 1)`.
- Überschrittenes Kreditlimit nach Kostenabrechnung: zusätzlich -4.

Diese normalen Änderungen werden zunächst auf 0–100 begrenzt. Danach erhöht
die bereits wirksame Kirchenstufe die Zufriedenheit nochmals bis höchstens 100,
bevor das Bevölkerungswachstum berechnet wird. Der Bericht `church_happy` nennt
die tatsächliche Erhöhung: bei 99 Zufriedenheit und Kirche Stufe 3 beispielsweise
nur einen Punkt. Auch Hofereignisse sind zu diesem Zeitpunkt bereits enthalten.

Bei Versorgung unter 95 Prozent verlassen
`Einwohner × (100 - Versorgung) / 400 + 1` Menschen das Land.
Andernfalls verursacht Zufriedenheit unter 40 einen Verlust von
`Einwohner × (41 - Zufriedenheit) / 500 + 1`.
Sonst gilt als Grundwachstum `floor(Einwohner × (2 + floor((Zufriedenheit - 40) / 20)) / 100)`,
also 2–5 Prozent. Nur in diesem positiven Zweig addiert das Dorf je wirksamer
Stufe einen Prozentpunkt zum Satz; danach wird erneut ganzzahlig abgerundet.
Bei Unterversorgung unter 95 Prozent oder Zufriedenheit unter 40 gibt es keinen
Dorfbonus gegen Abwanderung. Positives Wachstum entfällt bei überschrittenem
Kreditlimit nach Kostenabrechnung. Es wird außerdem auf den freien Platz bis
`min(5 × Land, 10.000)` Einwohner begrenzt; ein bereits überschrittenes
Kapazitätslimit bewirkt keine zusätzliche Abwanderung.
Der Bericht `village_people` zählt nur die zusätzlichen Menschen über das
Grundwachstum nach dieser Kapazitätsgrenze: `max(0, begrenztes Dorfwachstum - Grundwachstum)`.
Ohne möglichen zusätzlichen Zuwachs ist der Berichtswert null.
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
   / (Einwohner + 1), abzüglich 60 × Kredit / (Einwohner + 1). Investitionskosten sind keine laufenden Kosten.
2. **Landeshüter:** 70 Prozent der Versorgung, dazu bis zu 30 Reservepunkte
   aus 30 × gelagertem Korn / (Einwohner + 1).
3. **Bürgervertreter:** Zufriedenheit abzüglich fehlender Versorgungsprozente.
4. **Baumeister:** `min(100, Summe aller sieben Gebäudestufen × 100 / 12)`;
   bei nach der Verwertung noch überschrittenem Kreditlimit null. Der bisherige
   Divisor 12 bleibt erhalten. Gezählt wird der Bestand am Jahresende, auch
   frisch fertiggestellte Stufen und unter Abzug erzwungener Verkäufe.
5. **Reichsverwalter:** Einwohner × 25 / 1.000 + Zufriedenheit / 4,
   abzüglich fehlender Versorgungsprozente, zuzüglich fünf Punkte je bereits
   wirksamer Palaststufe; insgesamt auf 0–100 begrenzt.

Für den Palast wird zuerst der unbeschränkte Grundwert `raw` aus Bevölkerung,
Zufriedenheit und Versorgung berechnet. Mit `score(x) = min(100, max(0, x))`
ist der tatsächliche Berichtswert
`palace_points = score(raw + 5 × Palaststufe) - score(raw)`.
Bei negativem Grundwert kann der Palast also zunächst nur dessen Defizit
ausgleichen; bei einem Grundwert nahe 100 zählt nur der noch freie Abstand.
Ein Neubau bringt erst im Folgejahr Palastpunkte. Ein freiwilliger Verkauf
senkt den Bonus sofort, eine Zwangsverwertung erst im Folgejahr.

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

Die KI berücksichtigt freies Ackerland sowohl für die erwartete Ernte als auch
für ihren Landbedarf. Sie erhält ausschließlich `World`, ohne Zufallszustand und ohne aktuelle
Aufträge. Sie wählt aus allen sieben Gebäuden höchstens drei bezahlbare,
flächenmäßig mögliche Baukandidaten nach öffentlich bekannten Nutzenwerten aus.
Zusätzlich vergleicht sie Geld behalten und, wenn sinnvoll, Land kaufen:
höchstens fünf Kandidaten erhalten die vollständigen Vorschauen. Dorfbedarf und
freie Ackerfläche werden je Entscheidung einmal berechnet. Bei hoher Kasse legt sie Geld an; bei niedriger
Kasse hebt sie vorhandene Anlagen ab. Jeder Kandidat wird mit dem gemeinsamen
Regelkern für normale Ernte und 70-Prozent-Ernte berechnet. Die Vorschau nimmt
vollständigen Handel an; Marktknappheit bleibt ein Risiko wie für Menschen.

Verwalter gewichten Reserven, Kaufleute Einkommen, Reformer Zufriedenheit und
Wachstum stärker. Schulden, ein überschrittenes Kreditlimit und drohende Versorgungslücken geben
Abzüge. Eine aus öffentlich bekanntem Jahr und Sitzplatz abgeleitete Variation
löst gleiche Kandidatenbewertungen auf. Die KI liest keine künftigen Ereignisse
und verwendet keine Ressourcenboni.
