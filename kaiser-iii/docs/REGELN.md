# Regeln und Rechenmodell, Version 8

Veröffentlicht am 5. Dezember 2026; siehe [Abnahme](ABNAHME.md).

Alle Regeln gelten gleichermaßen für Menschen und Computer. Die Konstanten und
Formeln stehen zentral im [Regelkern](../src/rules.c) und in [game.h](../src/game.h).
Ganzzahlige Division rundet ab; Saatgut, Kreditzinsen, Handelsgebühren und 120-Prozent-Rationen werden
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

## Geheime Aktionen im Dreijahrestakt

Aktionen sind freiwillig und nur in den Jahren 3, 6, 9 bis 60 möglich,
also in genau 20 Phasen. Jedes Land wählt verdeckt eine Taktik und bei aktiver
Taktik genau eines der drei anderen Länder. Außerhalb dieser Phasen,
bei ungültiger Taktik oder ungültigem beziehungsweise eigenem Ziel normalisiert
der Auftrag zu nichts tun ohne Ziel. Aufträge anderer Länder sind vorher unbekannt.

| Taktik | Einsatz | Überlegen gegen |
|---|---:|---|
| 0: Nichts tun | 0 Taler | niemanden |
| 1: Intrige | 40 Taler | Geleitschutz und nichts tun |
| 2: Geleitschutz | 40 Taler | Boykott und nichts tun |
| 3: Boykott | 40 Taler | Intrige und nichts tun |

Die Auswertung erfolgt nach allen Ländern mit Ernte, Versorgung, Pflichtkosten,
Bevölkerungsänderung und nötiger Schuldverwertung, aber vor den neuen
Kurfürstenwerten und einer anstehenden Wahl. Zuerst werden alle aktiven Einsätze
bezahlt. Hat ein Land weniger als 40 Taler in der Kasse, wird sein Versuch
kostenlos abgesagt und seine Taktik bietet keine Abwehr. Ein Kredit wird dafür
nicht aufgenommen. Alle Abwehrentscheidungen verwenden dann gleichzeitig die
finanzierten Taktiken. Gleiche oder überlegene Taktiken des Ziels wehren den
Angriff ab; ein finanziertes Manöver kann unabhängig von seinem eigenen Ziel
alle Angreifer abwehren. Abgewehrte Versuche behalten ihre Einsatzkosten.

Je Ziel trifft höchstens ein überlegener Angreifer. Die Priorität rotiert unter
den drei Gegnern dieses Ziels: bei nullbasiertem Ziel `j` und `k = 0,1,2` gilt
`i = (j + 1 + (k + Jahr / 3 - 1) % 3) % 4`.
Weitere überlegene Angreifer desselben Ziels erhalten die 40 Taler zurück.
Erst nach allen Erstattungen verursacht jeder zugeteilte Treffer
`min(80, verbleibende Zielkasse)` Taler Schaden. Ein Erfolg kann deshalb
null Schaden verursachen. Die Taler werden vernichtet, nicht übertragen.
Ein Angriff verändert weder Korn noch Gebäude, Menschen oder Zufriedenheit direkt.

Die letzten finanzierten Taktiken sind nach der Phase öffentlich und werden
zwischen den Phasen nicht verändert. Aktuelle Pläne bleiben geheim. Der
getrennte private Taktik-Zufallszustand wird je Phase genau einmal fortgeschrieben;
er verändert die Zufallsfolge von Wetter, Ereignissen und Markt nicht.
Öffentliche Ranglisten-Snapshots geben ihn nicht aus.

`action_result` unterscheidet 0: nichts getan, 1: abgewehrt, 2: durchgesetzt,
3: Zielobergrenze mit Erstattung und 4: zu wenig Kasse. Der Bericht weist nur
den tatsächlich verbliebenen Einsatz sowie verursachten und erlittenen Schaden
aus. Eigener Einsatz und eingehender Schaden zählen bereits zu `cost` und
vermindern dadurch auch die Finanzbewertung. Die normale Vorschau enthält keine
Aktionen und keine gegnerischen Pläne; die Oberfläche nennt diese Einschränkung.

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
In einem Ereignisjahr erhält jedes Land ein gewöhnliches oder ein
gebäudeabhängiges Ereignis. Die acht gewöhnlichen Ereignisse bleiben erhalten:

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

Die sieben zusätzlichen Ereignisse setzen ein bereits wirksames Gebäude voraus:

| Ereignis | Voraussetzung | Wirkung vor Versorgung und normalem Wachstum |
|---|---|---|
| Rattenplage | Kornspeicher | −10 % Korn nach der Ernte, höchstens 600 Korn |
| Mühlenbrand | Mühle | −10 % Ernte und 60 Taler je Mühlenstufe Reparaturkosten |
| Marktkrise | Markthalle | 80 Taler Kosten je Markthallenstufe |
| Hospitalüberlastung | Hospital und mindestens 1.000 Einwohner | 50 Taler Kosten je Hospitalstufe |
| Pest | Dorf | Verlust von `3 - floor(Hospitalstufe / 2)` Prozent der Menschen; −2 Zufriedenheit |
| Soziale Unruhen | Palast und Zufriedenheit unter 55 | 80 Taler Kosten je Palaststufe; −4 Zufriedenheit |
| Inquisition / Hexenverfolgung | Kirche | −1 % Einwohner, höchstens 20 Menschen; −4 Zufriedenheit |

Mindestens 100 Menschen bleiben erhalten. Es werden keine Gebäudestufen zerstört.
Bei der Ereignisauswahl wird genau eine Zufallszahl `roll` je Land gezogen:
`1 + roll % 15` bestimmt zunächst die Ereignisnummer. Die Nummern 9–15 gehören
in der Gebäudereihenfolge zum Kornspeicher bis zur Kirche. Das Gebäudeereignis
tritt nur ein, wenn `(roll >> 8) % 3 < Gebäudestufe` und seine weiteren
Voraussetzungen erfüllt sind. Sonst wird es durch das gewöhnliche Ereignis
`1 + (roll >> 16) % 8` ersetzt. Näherungsweise erhält jedes Gebäudeereignis
damit je Ereignisjahr eine Chance von 1/45, 2/45 oder 3/45 bei Stufe 1, 2 oder 3.
Es entstehen keine zusätzlichen Ereignisjahre. Ein Neubau erhöht das Risiko
erst im Folgejahr; ein freiwilliger Verkauf senkt es sofort. Maßgeblich ist
der Zustand nach Verkauf und Handel, vor dem Neubau.

Rattenverluste zählen zum Lagerverlust; der Mühlenbrand reduziert bereits den
Erntewert. Ereigniskosten und tatsächlich begrenzte Menschen-/Glücksänderungen
werden separat erläutert, bleiben aber in den Gesamtsummen enthalten.

Geld- und Kornobergrenzen bleiben wirksam. Der Bericht weist tatsächliche
Gutschriften aus; Kosten bleiben auch dann Kosten, wenn sie den Kredit erhöhen. Neue Gebäude schützen erst im Folgejahr.

Der normale Nahrungsbedarf beträgt ohne Dorf ein Korn je Einwohner. Mit einer
bereits wirksamen Dorfstufe `d` gilt nach den Ereignissen:
`Normalbedarf = floor(Einwohner × (100 - 8 × d) / 100)`.
Die gewählte Ration verlangt anschließend abgerundete 80 oder exakt 100 Prozent
dieses Normalbedarfs. Bei 120 Prozent wird aufgerundet:
`Bedarf = floor((Normalbedarf × 120 + 99) / 100)`.
Damit zählt eine vollständig ausgegebene 120-Prozent-Ration stets als 120 Prozent
Versorgung. Beispielsweise benötigt Normalbedarf 1.001 nun 1.202 statt 1.201 Korn.
Ausgegeben wird höchstens der vorhandene Kornbestand.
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
| Dorf | 300 × n² | 6 × n² | 25 | -8 Prozentpunkte normaler Kornbedarf, +0,5 Prozentpunkte gesundes Wachstum |
| Palast | 600 × n² | 20 × n² | 30 | +5 zum Jahreswert des Reichsverwalters, höchstens 100 insgesamt |
| Kirche | 240 × n² | 5 × n² | 15 | +1 Zufriedenheit jährlich, höchstens 100 insgesamt |

Alle sieben Gebäude sind bis Stufe 3 ausbaubar. Bei Dorf Stufe 3 bleiben somit
76 Prozent des gewöhnlichen Kornbedarfs und höchstens 1,5 zusätzliche
Prozentpunkte gesundes Wachstum; Palast Stufe 3 kostet jährlich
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
Stufe einen halben Prozentpunkt zum Satz. Mit wirksamer Dorfstufe `d` wird
`floor(Einwohner × (2 × floor(Zufriedenheit / 20) + d) / 200)` gerechnet;
die halben Prozentpunkte werden erst nach der Multiplikation abgerundet.
Beispielsweise wachsen 1.030 Einwohner bei 62 Zufriedenheit ohne Dorf um 30,
mit Dorf Stufe 1 um 36 Menschen. Der ausgewiesene Dorfbeitrag beträgt deshalb
sechs Menschen, obwohl ein halbes Prozent der Ausgangsbevölkerung 5,15 sind.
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

Die KI erhält `World` ohne Ereignis-Zufallszustand und ohne aktuelle
gegnerische Aufträge. Der darin enthaltene separate private Taktik-Zufallszustand
dient ausschließlich der gemischten Aktionswahl. Alle drei Typen verwenden dieselbe Versorgung und
Finanzplanung. Der Grundsteuersatz beträgt 22 plus zweimal die Kirchenstufe;
unter 45 Zufriedenheit sinkt er um acht, über 55 steigt er um vier Punkte.
Bei geringer Zufriedenheit und reichlich Korn nutzt jeder Typ die 120-Prozent-Ration.
Das begrenzt unfinanzierbares Bevölkerungswachstum, ohne einem Typ Ressourcenboni
zu geben. Eine Kornreserve von einem Viertel des Normalbedarfs und nötiges Saatgut
werden eingeplant; fehlendes Saatgut wird auch bei rechnerisch hoher Ernte gekauft.
Notfalls ist dafür ein Kredit innerhalb des regulären Limits möglich.

Nach Handel und Tilgung prüft eine vollständige Vorschau mit 70-Prozent-Wetter
die Versorgung und verbleibende Kasse. Bei Schulden oder unvollständiger
Versorgung entfällt die Expansion. Ein Jahresunterhalt plus 200 Taler bleibt
als Reserve. Land und alle sieben Gebäude konkurrieren anschließend nach
Baukosten, zusätzlich belegtem Ackerland, marginalem Unterhalt und erwartetem
Nutzen für höchstens acht verbleibende Jahre. Der Bau darf die Nahrung dieses
Jahres auch durch den sofortigen Flächenverlust nicht gefährden. Unbekannte
Marktknappheit und Ereignisse bleiben trotzdem Risiken.

Ein Dorf kommt nur infrage, wenn nach seinem Flächenverbrauch selbst die
70-Prozent-Ernte mindestens 110 Prozent des bisherigen Normalbedarfs deckt.
Paläste werden in den letzten sechs Planungsjahren vor einer Wahl geprüft
(Jahre 25–30 beziehungsweise 55–60); ihr Wahlbonus zählt nur anteilig für
die tatsächlich verbleibenden Wirkungsjahre im Fünfjahresfenster. Im Wahljahr
selbst entsteht kein fiktiver Palastbonus. Zusätzliche Baupunkte können einen
Bau dennoch rechtfertigen, solange deren Grenze von 100 nicht erreicht ist.
Auch Kirchen- und Reichsverwalterwerte werden an ihren Grenzen bewertet.

Bei wirtschaftlich ähnlich guten Bauten bevorzugt der Verwalter Kornspeicher,
der Kaufmann Markthallen und der Reformer Hospitäler beziehungsweise Kirchen.
Der Zuschlag zum internen Bauwert beträgt für den Verwalter-Kornspeicher
einen Punkt, für die genannten Vorlieben von Kaufmann und Reformer je fünf.
Diese Punkte sind keine Kurfürstenpunkte und keine Ressourcenboni.
Diese kleinen Präferenzen können die gemeinsamen Versorgungs- und Finanzgrenzen
nicht überstimmen. Unbenötigtes Geld fließt in die Bankanlage; für Kornkäufe
reserviertes Geld wird nicht vorher eingezahlt. Die KI liest keine künftigen
Ereignisse und verwendet keine Ressourcenboni.

In Aktionsjahren folgt eine weitere 70-Prozent-Vorschau des fertigen
Wirtschaftsplans. Nur ohne Schulden, bei voller Versorgung und mindestens einem
Jahresunterhalt plus 340 Talern Restkasse erwägt die KI eine aktive Taktik.
Sie bevorzugt wirtschaftlich angreifbare, gut bewertete Rivalen. Die öffentliche
vorherige Taktik beeinflusst eine gemischte Entscheidung: auch bei ausreichendem
Geld bleibt nichts tun möglich. Nach einem zuvor passiven Gegner oder bei eigener
führender Wertung handelt sie in etwa drei Vierteln, sonst in etwa der Hälfte
der geeigneten Fälle. Gegen eine aktive vorherige Taktik bevorzugt sie in zwei
Dritteln der Ziehungen den passenden Konter; andernfalls wählt sie eine der drei
aktiven Taktiken. Diese Gewichte sind keine Kenntnis des aktuellen Auftrags.
Der private Taktik-Zufallszustand verhindert, dass die Wahl ausschließlich aus
den veröffentlichten Beständen und Vorjahrestaktiken abgelesen werden kann.
