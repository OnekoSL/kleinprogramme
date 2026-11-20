# Vier Ausbauvorschläge für Hanse

Stand: 10.09.2026. Konzept auf Grundlage des vorhandenen Quellcodes und der Projektunterlagen. Die vorgeschlagenen Regeln sind Entwürfe, keine bereits beschlossenen oder implementierten Funktionen. Spielzeiten sind Gestaltungsziele; Aufwand ist relativ zum vorhandenen Projekt eingeschätzt, keine Terminzusage.

## Ziel: leicht zugänglicher Handel mit sichtbarem Unternehmensaufbau

Hanse soll kurze, angenehme Spielsitzungen ermöglichen. Der Spieler entdeckt Gelegenheiten, organisiert seine Flotte und investiert die Erlöse in ein wachsendes Handelshaus. Eine Runde soll wenige interessante Entscheidungen enthalten; eine größere Firma soll sich mächtiger anfühlen und zugleich weniger Einzelklicks benötigen.

Erhalten bleiben: Einzelspieler auf Windows, Lübeck als Mittelpunkt, Salz gegen lokale Waren, Kontore als Marktzugang und Monate als Runden. Die bestehenden acht Städte und sieben Importwaren reichen für den nächsten Ausbau aus. Eine laufende Echtzeituhr ist dafür nicht nötig.

### Was den vorhandenen Prototyp begrenzt

- **Wenig Wechsel bei Handelsentscheidungen:** Verkaufspreise und Ausbeuten sind fest. Eine volle Hamburg-Fahrt bringt ohne Ereignisse 300 Mark Überschuss, Nowgorod 2.560 Mark; beide dauern einen Rundenwechsel. Die höheren Risiken und Kontorkosten relativieren das, schaffen aber keine wechselnden Marktgelegenheiten. Berechnung: Warenmenge mal Verkaufspreis minus 1.000 Mark Salz und Fahrtkosten; ohne Kontorinvestition und Ausrüstung.
- **Wachstum erzeugt Bedienarbeit:** Aussenden und Verkaufen werden einzeln ausgelöst. Die Windows-Oberfläche baut ihre Auswahllisten nach Aktionen neu auf und springt auf den ersten Eintrag zurück.
- **Fortschritt bleibt überwiegend eine Zahl:** Zusätzliche Schiffe sind gleichartig; Ränge verleihen bisher keine neuen Fähigkeiten. Kontore und Ausrüstung fehlen in der aktuellen Vermögensbewertung.
- **Risiko liefert überwiegend Verlustmeldungen:** Sturm und Piraten werden bei der Rückkehr ausgewürfelt. Eine verständliche Vorschau und positive Gelegenheiten fehlen.
- **Planung und Umsetzung unterscheiden sich:** Die Überlaufregel des Lagers ist anders implementiert als beschrieben. Einzelne Handelsfunktionen fehlen, und nicht alle JSON-Parameter werden genutzt.

Quellen im Projekt: [Spielvision](00-ueberblick.md), [Wirtschaft](02-wirtschaft.md), [Fortschritt](06-fortschritt.md), [Engine](../Hanse.Engine/GameEngine.cs), [Windows-Oberfläche](../Hanse.WinForms/MainForm.cs), [Städte](../data/staedte.json), [Waren](../data/waren.json).

## Gemeinsame Grundlage der vier Vorschläge

Diese Arbeiten sollten vor zusätzlichen Spielsystemen erfolgen:

1. **Rundenablauf eindeutig machen:** Am Ende der laufenden Runde Restüberschüsse und Zahlungsfähigkeit prüfen; anschließend den neuen Monat beginnen und Rücklieferungen bereitstellen. Frische Lieferungen bleiben bis zum nächsten Rundenende verkaufbar. Die bestehende Minus-Toleranz erhält eine sichtbare Warnung, wann die nächste Prüfung erfolgt.
2. **Bequeme Bedienung:** Letzten Auftrag wiederholen, mehrere Schiffe gemeinsam disponieren, Auswahlen erhalten und Waren gesammelt verkaufen. Vor Bestätigung Gesamtkosten und Erlös anzeigen.
3. **Ergebnisse erklären:** Monatsübersicht mit Einnahmen, Ausgaben, Verlusten, verfügbarem Geld und gebundenem Warenwert. Bargeld, Unternehmenswert und Gewinn dürfen nicht verwechselt werden. Kontore und Ausrüstung zu nachvollziehbaren Restwerten bewerten.
4. **Fehler verzeihlich gestalten:** Automatisch vor jedem Rundenwechsel speichern; manuelles Speichern und Laden behalten. Verkäufe von Schiffen, Ausrüstung und Kontoren ermöglichen. Ein späterer gemütlicher Modus kann einmalige Umschuldung gegen einen klar bezifferten Nachteil anbieten; keine unbegrenzten kostenlosen Rettungen.
5. **Daten und Spielstände verlässlich behandeln:** Eine eindeutige Quelle für den Startzustand festlegen, Werte und Referenzen validieren sowie eine Versionskennung für Spielstände vorsehen. Zufallszustand mit speichern, damit Laden nicht unbeabsichtigt die Ereignisse neu würfelt.

Die Windows-Oberfläche kann zunächst weiterverwendet werden. Eine Übersichtskarte und wenige aussagekräftige Grafiken bringen hier mehr als ein sofortiger kompletter Wechsel der Oberflächentechnik.

## Vorschlag 1: Das wachsende Handelshaus

**Schwerpunkt:** Ein entspanntes Handels-Tycoon mit automatisierten Routen und sichtbarem Ausbau. Dies ist der direkteste Ausbau des vorhandenen Spiels.

### Neue Spielschleife

Marktüberblick ansehen → wenige Routen anpassen → Gewinn investieren → Monat abschließen → das gewachsene Unternehmen betrachten.

### Die wichtigsten Erweiterungen

- **Hansekarte als Hauptansicht:** Städte als anklickbare Häfen, eigene Kontore mit Ausbaustufe, aktive Verbindungen mit kleinen Schiffssymbolen. Eine kurze Rückkehranimation kann übersprungen werden.
- **Daueraufträge:** Ein Schiff fährt wiederholt dieselbe Route. Der Spieler legt eine Geldreserve und einen Mindestbestand für den Verkauf fest. Reicht das frei verfügbare Geld nicht, pausiert die Route mit verständlichem Hinweis; sie erzeugt nicht stillschweigend weitere Schulden.
- **Kontore mit drei Ausbaustufen:** Beispielsweise Niederlassung, Handelshaus und Handelszentrum. Ausbauten vergrößern das Lager, verbessern Einkaufskonditionen oder erschließen eine Spezialisierung. Sichtbar veränderte Hafensymbole vermitteln Wachstum.
- **Drei Schiffsprofile:** Günstiges kleines Schiff, großes Frachtschiff und robustes Fernhandelsschiff. Da Reisen weiterhin einen Monat dauern, unterscheiden sich die Profile durch Ladung, Fahrtkosten und Schutz, nicht durch eine wirkungslose Geschwindigkeitszahl.
- **Sanfte Marktsättigung:** Hohe Verkäufe einer Ware drücken deren Preis innerhalb klarer Grenzen. Nachfrage erholt sich über Folgemonate. Die Oberfläche zeigt Absatzchancen und den Gesamterlös der geplanten Menge vorab. Mehrere kleine Verkäufe müssen zusammen denselben Preiseffekt haben wie ein großer Verkauf.

**Beispiel:** Drei Schiffe versorgen dauerhaft die Fischroute. Weil der Lübecker Fischmarkt gut gefüllt ist, verlegt der Spieler eines nach Riga und investiert den Monatsgewinn in das dortige Handelshaus. Die anderen Routen erledigen ihre Routine automatisch.

**Warum das zum Ziel passt:** Die Firma wächst sichtbar, der Spieler führt zunehmend ein Unternehmen. Neue Schiffe bedeuten zusätzliche Möglichkeiten statt wiederholter Eingaben.

**Kleinste sinnvolle Ausbaustufe:** Daueraufträge, Monatsbilanz, Kontorausbau und einfache Kartenübersicht. Danach Schiffsprofile und Marktsättigung ergänzen.

**Aufwand:** mittel. Engine und Daten bleiben gut nutzbar; Routenverwaltung, Marktstatus und Übersicht benötigen Erweiterungen.

**Hauptrisiko:** Vollautomatik kann zum bloßen Weiterklicken führen. Marktveränderungen und neue Ausbauentscheidungen sollen gelegentlich Eingriffe lohnend machen, ohne jeden Monat alle Routen unbrauchbar zu machen.

## Vorschlag 2: Der lebendige Hansemarkt

**Schwerpunkt:** Kurze Handelsgelegenheiten, sympathische Auftraggeber und eine sich verändernde Wirtschaft. Der Spieler handelt aktiv, ohne viele Systeme verwalten zu müssen.

### Neue Spielschleife

Nachrichten und Aufträge ansehen → eine Gelegenheit auswählen → Flotte und Vorräte einsetzen → Lieferung erfüllen → Beziehungen und Handelsprivilegien ausbauen.

### Die wichtigsten Erweiterungen

- **Kleine Auftragstafel:** Gleichzeitig höchstens drei Angebote. Beispielsweise Fisch für ein Stadtfest oder Tuch für eine Kaufmannsgilde. Im ersten Ausbau werden alle Aufträge in Lübeck abgegeben; das bestehende Reisemodell bleibt erhalten.
- **Faire Fristen:** Eine neu angebotene Bestellung lässt mindestens eine vollständige Handelsfahrt mit anschließendem Verkauf beziehungsweise Abgabe zu. Angebote berücksichtigen erreichbare Städte und verfügbare Kapazität; unerreichbare Aufträge werden klar als spätere Chancen markiert oder nicht angeboten.
- **Zeitlich begrenzte Marktanlässe:** Festwochen, gute Fangsaison oder ein großer Bauauftrag verändern für einige Monate Preise oder Tauscherträge. Dauer und Wirkung sind sichtbar, nach Möglichkeit einen Monat vorher angekündigt.
- **Wiederkehrende Geschäftspartner:** Drei bis fünf Figuren mit kurzen Texten. Erfüllte Bestellungen verbessern eine Beziehung und eröffnen Wahlmöglichkeiten wie bessere Vergütung oder längere Fristen.
- **Einfache Risikoentscheidungen:** Bei der Planung etwa normale Fahrt oder bezahlter Schutz mit sichtbarer Wirkung. Positive Reiseereignisse ergänzen die bisherigen Verluste. Nicht jede einzelne Reise öffnet ein Dialogfenster.

**Beispiel:** Ein Auftraggeber benötigt innerhalb von drei Monaten 150 Tuch. Der Spieler hat bereits 70 im Lager und schickt ein Schiff nach Brügge. Er entscheidet, die vorhandenen Waren für den Auftrag zu reservieren, obwohl der aktuelle Marktpreis ebenfalls attraktiv ist.

**Warum das zum Ziel passt:** Jede kurze Sitzung bekommt ein konkretes Vorhaben. Handel bleibt zentral; Kontakte und Privilegien lassen das Handelshaus dauerhaft wachsen.

**Kleinste sinnvolle Ausbaustufe:** Auftragstafel mit drei Auftragstypen, Reservierung von Waren, zwei positive Marktanlässe und eine verständliche Monatsmeldung.

**Aufwand:** mittel. Benötigt Auftragszustände, zeitlich begrenzte Markteffekte, Abgabeprüfung und einige Texte, aber keinen Umbau des Handelsnetzes.

**Hauptrisiko:** Fristen können das Spiel hektisch machen. Nur freiwillig angenommene Aufträge binden den Spieler; Scheitern kostet vor allem den Bonus und etwas Ansehen. Zufallsverluste sollen nicht zusätzlich eine ruinöse Vertragsstrafe auslösen.

## Vorschlag 3: Lübecks kleiner Handels- und Gewerbehafen

**Schwerpunkt:** Ein sichtbarer Heimatort, in den Handelsgewinne fließen. Wenige einfache Veredelungen geben importierten Waren einen zweiten Verwendungszweck.

### Neue Spielschleife

Rohstoffe importieren → direkt verkaufen oder verarbeiten → Erzeugnisse absetzen → Hafenbetriebe und Flotte erweitern.

### Die wichtigsten Erweiterungen

- **Hafenbild mit festen Bauplätzen:** Kontor, Lager, Werkstätten und Werft erhalten feste Plätze und zwei bis drei sichtbare Ausbaustufen. Freies Platzieren, Straßen und Einwohnerverwaltung werden für diesen Vorschlag nicht benötigt.
- **Nur drei kurze Verarbeitungsketten:** Beispielsweise Wachs zu Kerzen, Tuch zu Segeln sowie Eisen zu Werkzeugen. Jede Kette umfasst einen Verarbeitungsschritt pro Monat und zeigt Einsatz, Kosten und erwarteten Erlös.
- **Echte Abwägung:** Direkter Verkauf bringt sofort Geld; Verarbeitung benötigt eine Investition, Betriebskapital und einen Monat, kann aber einen höheren Erlös liefern. Begrenzte Absatzmöglichkeiten verhindern, dass Verarbeitung immer automatisch die beste Wahl ist.
- **Betriebe mit begrenzter Kapazität:** Der Spieler priorisiert Aufträge und reserviert Rohstoffe. Bei fehlenden Vorräten oder Geld pausiert ein Betrieb nachvollziehbar.
- **Handel und Ausbau verbinden:** Größere Lager, bessere Werftleistungen oder ein Segelmacher unterstützen das Handelsunternehmen. Diese Vorteile sollen wählbar sein, ohne Spieler zu jeder Produktionskette zu zwingen.

**Beispiel:** Wachs aus Riga lässt sich sofort gewinnbringend verkaufen. Eine Kerzenwerkstatt könnte mehr daraus verdienen. Der Spieler behält einen Teil des Wachses, verkauft den Rest zur Finanzierung der nächsten Reise und baut später die Werkstatt aus.

**Warum das zum Ziel passt:** Das verdiente Geld verwandelt sich in einen sichtbaren Hafen. Der Tycoon-Anteil wird stärker, und Waren werden zu Investitionsentscheidungen statt bloßen Verkaufspositionen.

**Kleinste sinnvolle Ausbaustufe:** Ein Hafenbild, Lagerausbau und genau eine Verarbeitungskette. Erst nach Spieltests weitere Betriebe hinzufügen.

**Aufwand:** höher. Produktionszustände, neue Waren, Reservierungen, Monatsabrechnung und passende Grafiken kommen hinzu. Dies erweitert die ursprüngliche MVP-Abgrenzung ausdrücklich um lokale Produktion.

**Hauptrisiko:** Produktionsketten können den Handel verdrängen oder unnötig kompliziert werden. Deshalb geringe Betriebszahl, keine Ketten mit mehreren Zwischenprodukten und transparente Monatskosten.

## Vorschlag 4: Die Karriere eines Hansekaufmanns

**Schwerpunkt:** Kleine, abgeschlossene Etappen mit einer dauerhaften Firma. Besonders geeignet für gelegentliches Spielen und Wiedereinstieg nach einer Pause.

### Neue Spielschleife

Ein überschaubares Etappenziel wählen → mehrere Monate handeln und investieren → Meilenstein erreichen → Belohnung auswählen → mit derselben Firma weiterspielen.

### Die wichtigsten Erweiterungen

- **Vier bis sechs Karriereetappen:** Erste profitable Handelsverbindung, zweites Auslandskontor, mehrere Waren regelmäßig handeln, eine spezialisierte Flotte aufbauen und schließlich ein angesehenes Handelshaus führen.
- **Ziele statt Pflichtanleitung:** Nach einem kurzen Einstieg kann der Spieler zwischen zwei Vorhaben wählen. Etappen verlangen echte wirtschaftliche Erfolge, etwa mehrere profitable Monate; reine Käufe auf Kredit gelten nicht als Erfolg.
- **Belohnungen mit Auswahl:** Eine Etappe gewährt beispielsweise bessere Lagerkonditionen oder günstigere Schiffsaufrüstung. Auch ein neues Kontorbild, Firmenwappen oder Schiffsname kann Fortschritt zeigen.
- **Guter Wiedereinstieg:** Beim Laden zeigt eine Karte das aktuelle Vorhaben, die zuletzt getroffene Entscheidung und die nächsten fälligen Reisen. Ein kleines Handelsbuch hält erreichte Meilensteine fest.
- **Optional kurze Szenarien:** Nach Ausbau der Sandbox etwa zwölf Monate mit begrenztem Startkapital oder einer bestimmten Warenspezialisierung. Eine Abschlussbilanz bewertet Gewinn und Firmenentwicklung; die normale Sandbox bleibt ohne Zeitlimit.

**Beispiel:** Die aktuelle Etappe lautet, mit zwei verschiedenen Waren in drei Monaten Gewinne zu erzielen. Der Spieler baut eine zweite Handelsbeziehung auf. Als Abschluss wählt er einen Lagerbonus und sieht das Firmenkontor eine Stufe größer werden.

**Warum das zum Ziel passt:** Kleine Ziele beantworten jederzeit die Frage „Was mache ich als Nächstes?“. Handel und Investitionen bleiben die Mittel zum Erfolg. Als Gestaltungsziel kann eine frühe Etappe in etwa 15–30 Minuten erreichbar sein; das muss mit Spieltests abgestimmt werden.

**Kleinste sinnvolle Ausbaustufe:** Drei Etappenziele, sichtbarer Fortschritt, Monatsbilanz und eine Abschlussbelohnung. Zusätzliche Szenarien erst nach Stabilisierung des Grundspiels.

**Aufwand:** niedrig bis mittel für die erste Etappenfassung, höher mit mehreren Szenarien. Benötigt Zielauswertung und eine Historie wirtschaftlicher Ergebnisse.

**Hauptrisiko:** Eine Karriere allein behebt die wiederholten Handelsaktionen nicht. Sie benötigt mindestens Sammelaktionen und Auftrag-wiederholen aus der gemeinsamen Grundlage. Etappen dürfen die freie Sandbox nicht blockieren.

## Vergleich und empfohlene Richtung

| Vorschlag | Hauptreiz | Tycoon-Schwerpunkt | Relative Arbeit | Zentrale Begrenzung |
|---|---|---|---|---|
| 1 – Handelshaus | Routen organisieren, Firma wachsen sehen | Flotte und Kontornetz | Mittel | Automatik braucht gelegentlich neue Entscheidungen |
| 2 – Hansemarkt | Gelegenheiten erkennen, Aufträge erfüllen | Handelskontakte und Privilegien | Mittel | Freiwillige Aufträge, faire Fristen |
| 3 – Gewerbehafen | Sichtbar bauen, Waren veredeln | Hafenbetriebe und Investitionen | Höher | Höchstens wenige kurze Produktionsketten |
| 4 – Kaufmannskarriere | Überschaubare Ziele und Erfolgsmomente | Entwicklung eines eigenen Unternehmens | Niedrig bis mittel | Ziele ersetzen keine bequeme Bedienung |

**Empfehlung:** Vorschlag 1 als Grundrichtung, anschließend die kleine Auftragstafel aus Vorschlag 2. Diese Kombination passt am unmittelbarsten zu „luftigem Zeitvertreib mit Handel und Tycoon“. Vorschlag 3 ist eine spätere bewusste Erweiterung des Umfangs. Vorschlag 4 eignet sich ergänzend als Einstieg und Motivation, sobald der Handelsablauf angenehm funktioniert.

Eine erste spielbare Ausbaustufe sollte enthalten: korrigierter Rundenwechsel, automatische Sicherung, Sammelaktionen, wiederholbare Routen, Monatsbilanz, sichtbarer Kontorausbau und eine einfache Kartenübersicht. Danach lässt sich mit wenigen Markt- und Auftragsereignissen prüfen, ob genug Abwechslung entsteht. Eine vollständige Wirtschaftssimulation, größere Weltkarte oder KI-Konkurrenz ist dafür zunächst nicht erforderlich.

### Woran wir die Verbesserung beurteilen sollten

- Ein neues Schiff erhöht den möglichen Ertrag, ohne im gleichen Maß zusätzliche Routineklicks zu erzeugen.
- Der Spieler versteht vor einer Fahrt Kosten und Risiko und nachher das tatsächliche Ergebnis.
- Es gibt wiederholt einen sinnvollen Anlass, Route, Verkaufsmenge oder Investition zu ändern.
- Spätestens nach wenigen Monaten wird eine eigene Ausbauentscheidung sichtbar.
- Unterbrechen und Fortsetzen funktioniert ohne Verlust von Routen, Aufträgen und Ereigniszuständen.

## Prüfgrenze

Diese Analyse basiert auf lokal gelesenem Quellcode und Dokumentation. Sie enthält Gestaltungsvorschläge und relative Aufwandseinschätzungen, keine durch Spieltests bestätigten Balancewerte. Für dieses Konzept wurden keine Programmdateien verändert, kein Build und keine Laufzeit- oder Spieltests ausgeführt.
