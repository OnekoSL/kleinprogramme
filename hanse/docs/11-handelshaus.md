# Hanse – Spielanleitung zum Handelshaus-Ausbau

Stand: 10.09.2026. Diese Anleitung beschreibt die implementierte Ausbaustufe. Die ursprünglichen Designtexte 00–09 enthalten weiterhin ältere Entwürfe.

## Dein erstes Geschäft

Du beginnst in Lübeck mit 10.000 Mark, drei Handelsschiffen und einem Kontor. Das Spiel beginnt im März 1400; jeder Abschluss führt in den nächsten Kalendermonat. Jede Fahrt kehrt beim nächsten Monatswechsel zurück, unabhängig von der Entfernung.

1. Auf der Karte einen Auslandshafen wählen, beispielsweise Bergen.
2. Dort ein Kontor errichten. Es erlaubt den Handel mit diesem Hafen.
3. Im Bereich **Flotte** ein oder mehrere Schiffe wählen; Strg/Umschalt ermöglicht Mehrfachauswahl.
4. Ziel, Rückware und Vorschau prüfen. Grundware ist voreingestellt; Manufakturware wird im Zielhafen ab Kontorstufe 3 verfügbar. **Volle Ladung je Schiff** ist voreingestellt; alternativ die Salzmenge reduzieren.
5. **Gewählte Schiffe auf Fahrt schicken** bezahlt Salz und Fahrtkosten gemeinsam und lädt die Schiffe. Ein separater Salzkauf ist nicht nötig.
6. Den Monat abschließen. Rücklieferungen liegen danach im Lübecker Lager.
7. Unter **Lager** eine Verkaufsmenge oder mehrere Waren auswählen und zum angezeigten Gesamterlös verkaufen.

Im Frühling benötigt eine volle Bergenfahrt zunächst 1.000 Mark Salz und 300 Mark Fahrtkosten. Ohne Reiseereignis bringt sie 85 Fisch. Bei ungesättigtem Markt ergibt der Verkauf dieser 85 Einheiten 2.499 Mark; große Verkäufe senken bereits während des Verkaufs den Preis. Die Fahrtvorschau nennt die tatsächlichen Gesamtausgaben und beschreibt Risiko sowie Gewinnaussichten in groben Worten. Die Einschätzung berücksichtigt den heutigen Markt und mögliche Reiseverluste; sie verspricht keinen bestimmten Erlös.

## Karte und Firmenübersicht

Die Karte ist schematisch. Kontorsymbole werden mit jeder Stufe größer und zeigen die Stufennummer. Gepunktete Linien verbinden eigene Auslandskontore mit Lübeck; durchgezogene Linien zeigen laufende Fahrten und die Zahl der ausgesandten Schiffe.

Die Bereiche rechts sind:

| Bereich | Bedienung |
|---|---|
| Flotte | Schiffe auswählen, aussenden, kaufen, ausrüsten und verkaufen |
| Lager | Bestände, aktuelle Stückpreise und Gesamterlöse; Einzel- und Sammelverkauf |
| Kontore | Stufen, Vorteile, Restwerte, Ausbau und Verkauf |
| Verwalter | Stellen, Geldreserve, Dauerfahrten und Verkaufsregeln |
| Handelsbuch | Kurzer Monatsrückblick: Kassenänderung, eingetroffene Warenmengen und besondere Ereignisse |

Alle Aktionsbereiche sind bei Bedarf scrollbar. Eine Übersicht bleibt auch bei 1024 × 700 verfügbar. Die Kopfzeile zeigt Bargeld, Unternehmenswert, Rang, anstehende Gehälter und den Minus-Zähler.

**Unternehmenswert** ist eine Schätzung: Bargeld plus Lagerware zum aktuellen Stückpreis plus Restwerte von Schiffen, Geschützen und Kontoren. Er ist nicht mit sofort verfügbarem Geld gleichzusetzen. Der Erlös bei einem kompletten Warenverkauf kann wegen der Marktsättigung niedriger ausfallen. Ausgaben für Salz und Fahrten werden sofort gebucht; erwartete Rücklieferungen zählen erst nach Ankunft zum Lagerwert.

## Kontore ausbauen

Die Heimatstufen werden nacheinander gekauft:

| Stammkontor | Zusätzliche Kosten | Lager je Ware | Freischaltung |
|---|---:|---:|---|
| Stufe 1 | Zum Start vorhanden | 1.000 | Handelsschiffe, manueller Handel |
| Stufe 2 | 4.000 Mark | 1.500 | Frachtschiff und Flottenverwalter |
| Stufe 3 | 10.000 Mark | 2.000 | Robustes Fernhandelsschiff und Kontorverwalter |

Personal wird dadurch nur verfügbar, noch nicht angestellt.

Auslandskontor Stufe 2 kostet zusätzlich die Hälfte des ursprünglichen Kontorpreises und reduziert Fahrtkosten dorthin um 5 %. Stufe 3 kostet zusätzlich den ursprünglichen Kontorpreis und reduziert Fahrtkosten insgesamt um 10 %. Der Salzpreis bleibt gleich. Stufe 3 eröffnet zusätzlich eine Manufaktur: Grundware oder veredelte Ware sind dann je Fahrt wählbar. [Alle sieben Warenpaare, Mengen und Preise](13-manufakturen.md).

Auslandskontore können für die Hälfte der Bau- und Ausbaukosten verkauft werden, sofern keine Fahrt dorthin läuft und kein Warenbestand darin liegt. Zugehörige Daueraufträge werden deaktiviert. Das Lübecker Stammkontor bleibt bestehen.

## Schiffstypen und Ausrüstung

| Schiff | Preis | Salzladung | Fahrtkosten | Sturmverlust |
|---|---:|---:|---:|---:|
| Handelsschiff | 4.000 | 100 | Normal | Normal |
| Frachtschiff | 10.000 | 200 | Faktor 1,6 | Normal |
| Robustes Fernhandelsschiff | 8.000 | 120 | Faktor 1,2 | Halbiert |

Bei der Fahrt werden Schiffsfaktor und Hafenrabatt gemeinsam angewendet; erst das Ergebnis wird auf ganze Mark gerundet. Die Ausbeute wächst mit der gelieferten Salzmenge. Alle Typen brauchen einen Monat.

Geschütze kosten 1.500 Mark pro Stufe, höchstens drei Stufen. Sie helfen gegen Piraten; der robuste Schiffstyp schützt zusätzlich gegen Sturm. Schiffe im Hafen lassen sich einschließlich ihrer Geschütze zum halben Kaufpreis verkaufen. Einzelne Geschützstufen lassen sich ebenfalls zur Hälfte ihres Kaufpreises zurückverkaufen.

## Personal und Automatisierung

### Flottenverwalter

Ab Stammkontor Stufe 2 verfügbar. Anstellung: **1.000 Mark**, Monatsgehalt: **150 Mark**.

Unter **Verwalter → Dauerfahrten** werden je Schiff Zielkontor, Salzmenge, Rückware (Grundware oder Manufakturware) und Aktivierung gespeichert. Die Reihenfolge der Aufträge ist die Priorität; die Pfeile verschieben den ausgewählten Auftrag.

Beim Monatsabschluss versendet der bezahlte Verwalter verfügbare Schiffe nach diesen Vorgaben. Bereits manuell ausgesandte Schiffe werden übersprungen. Automatische Fahrten sind immer vollständig finanziert und respektieren die unter **Stellen** gespeicherte Geldreserve, anfangs 1.000 Mark. Reicht das Geld nicht, pausiert der Auftrag und der Monatsbericht nennt den Grund. Es wird nicht stillschweigend auf eine kleinere Ladung ausgewichen.

### Kontorverwalter

Ab Stammkontor Stufe 3 verfügbar. Anstellung: **1.500 Mark**, Monatsgehalt: **200 Mark**.

Unter **Verwalter → Verkaufsregeln** werden pro Ware ein Mindestpreis, ein zu behaltender Restbestand und die Aktivierung festgelegt. Neue Regeln sind zunächst ausgeschaltet. Als Preisvorschlag erscheint der Basispreis der Ware.

Der bezahlte Verwalter verkauft nur den Bestand oberhalb der Reserve. Er prüft den Preis jeder weiteren Einheit und stoppt, sobald der Mindestpreis unterschritten würde. Die Verkaufserlöse stehen anschließend für automatische Fahrten zur Verfügung.

### Gehälter und Entlassung

Gehälter werden beim Monatsabschluss vor Verkäufen und Fahrten bezahlt, zuerst für die Flotte, danach für das Kontor. Ist ein Gehalt nicht vollständig bezahlbar, pausiert diese Stelle für den Monat. Es entstehen keine Gehaltsschulden. Der Spieler kann vor dem Abschluss selbst Waren verkaufen, um die Zahlung zu ermöglichen.

Entlassung beendet Aufgaben und Gehaltspflicht sofort; Einstellungen bleiben gespeichert. Ohne bezahltes Personal sind auch aktiv gespeicherte Regeln wirkungslos. Ein später neu angestellter Verwalter übernimmt die gespeicherten aktiven Regeln beim nächsten Monatsabschluss.

## Markt und Lager

Jede Importware hat eine eigene Sättigung. Pro verkaufter Einheit steigt sie um eins bis höchstens 600. Der Preisfaktor beträgt `max(0,70; 1 − Sättigung × 0,0005)`. Jeder Einzelpreis wird auf ganze Mark gerundet. Eine große Transaktion ist deshalb genauso teuer oder günstig wie dieselbe Menge in mehreren unmittelbar aufeinanderfolgenden Verkäufen.

Zu Beginn eines neuen Monats sinkt die Sättigung um 150, mindestens auf null. Es gibt keine zusätzlichen zufälligen Preisänderungen.

**Lagerüberschuss:** Frische Rücklieferungen können über die Lagergrenze hinaus eingelagert werden. Der Spieler kann sie während des neuen Monats verkaufen. Erst beim folgenden Monatsabschluss verfällt der dann noch vorhandene Überschuss.

## Schulden und Bankrott

**Sobald die Schulden den gesamten Besitzwert erreichen oder übersteigen, bist du sofort pleite.** Der Besitzwert umfasst Lagerwaren zu aktuellen Stückpreisen sowie die Restwerte aller Schiffe, Geschütze und Kontore. Das negative Bargeld wird dabei nicht nochmals vom Besitzwert abgezogen.

Beispiel: Bei 10.000 Mark Besitz sind −9.999 Mark Bargeld noch erlaubt; ab −10.000 Mark endet das Spiel. Der angezeigte Unternehmenswert (Bargeld plus Besitzwert) beträgt dann null oder weniger.

Die Prüfung erfolgt nach jeder vollständig abgeschlossenen Aktion, einschließlich des Restwerts neu gekaufter Anlagen. Auch sinkende Warenpreise oder verfallender Lagerüberschuss können die Grenze auslösen. Danach sind weitere Spielaktionen und Monatswechsel gesperrt; Laden und ein neues Spiel bleiben verfügbar.

Zusätzlich bleibt die bisherige Regel bestehen: Drei Monatsabschlüsse in Folge mit negativem Bargeld beenden das Spiel auch dann, wenn noch genug Besitz vorhanden ist.

## Was beim Monatsabschluss geschieht

1. Den aktuellen Zustand automatisch sichern. Bei einem Schreibfehler bleibt der Spielzustand unverändert und der Abschluss kann erneut versucht werden.
2. Gehälter prüfen und bezahlen.
3. Verkaufsregeln des bezahlten Kontorverwalters ausführen.
4. Dauerfahrten des bezahlten Flottenverwalters ausführen.
5. Alte Ware teilweise verderben lassen, verbleibende Lagerüberschüsse begrenzen und Zahlungsfähigkeit prüfen.
6. Bei Schulden ab dem gesamten Besitzwert oder der dritten negativen Monatsabrechnung in Folge endet das Spiel. Es beginnen weder ein neuer Monat noch Rücklieferungen.
7. Andernfalls neuen Monat beginnen, Marktpreise erholen lassen und Reisen auflösen.
8. Rücklieferungen einlagern, die Schuldengrenze mit den neuen Saisonpreisen erneut prüfen, Rang aktualisieren und Monatsbericht bereitstellen.

Ein nichtnegativer Kontostand bei der Prüfung setzt den Minus-Zähler zurück. Manuelle Investitionen und Fahrten dürfen innerhalb der beschriebenen Pleitegrenzen ins Minus führen; die automatische Flottenverwaltung hält dagegen ihre Reserve ein.

## Speichern und Fortsetzen

Manuelles Speichern und Laden bleiben verfügbar. Die automatische Sicherung liegt unter `%LOCALAPPDATA%\Hanse\Saves\autosave.sav.json`; die vorherige Datei unter demselben Namen mit zusätzlichem `.bak`.

Der Autosave enthält den Zustand **vor** dem Monatsabschluss. Beim Laden erscheinen die gespeicherten Aufträge, Personalstellen, Marktstände und Berichte wieder. Auch der Zufallszustand ist gespeichert: derselbe Spielstand erzeugt bei denselben Aktionen dieselben Reiseereignisse.

Spielstände der ursprünglichen Fassung werden übernommen: vorhandene Schiffskapazitäten bleiben erhalten, Kontore beginnen auf Stufe 1, Personal und Automatik bleiben aus, Märkte sind ungesättigt. Nach dem Speichern als Version 5 ist ein solcher Stand nicht mehr für die ursprüngliche Programmversion gedacht. Spielstände, deren Schulden bereits den Besitzwert erreichen, werden beim Laden als bankrott übernommen. Fehlgeschlagene Ladevorgänge ersetzen das laufende Spiel nicht.

Version-2-Spielstände behalten Kontorstufen, Personal, Vorräte und Regeln. Laufende Reisen behalten ihre bisherige Rückware; neue Fahrten wählen Grundware oder Manufakturware. Details zur Übernahme und den neuen Preisen stehen in der [Manufakturanleitung](13-manufakturen.md).

## Balancing und Prüfgrenze

Die Preise und Gehälter sind erste Balancingwerte. Der deterministische Oberflächentest ohne Reiseverluste erreicht eine Bergener Manufaktur und beide Verwalter einschließlich automatischen Verkaufs im August 1401 (18. Spielmonat); daraus folgt keine garantierte Dauer im normalen Spiel. [Stammdaten](../data/README.md) und [Prüfprotokoll](12-pruefprotokoll.md) beschreiben die Anpassungspunkte und die durchgeführten Prüfungen.


## Hanseatische Sprachfassung

Die Oberfläche spricht den Spieler weiterhin mit „du“ an. Begrüßung, Handelsmeldungen und Reiseereignisse erhalten einen leichten hanseatischen Ton: Schiffe gehen auf Fahrt, Ware wird verhandelt, Verwalter stehen in deinen Diensten. „Lohn“ bezeichnet das bisherige Gehalt. Der Bereich „Verwalter“ enthält die Personalverwaltung; das „Handelsbuch“ zeigt die Monatsberichte.

Bedienbegriffe, Mengen, Preise und Voraussetzungen bleiben eindeutig. Spielregeln, Balancing und Spielstandformat sind von der Sprachfassung unberührt. Bereits gespeicherte Berichtsmeldungen behalten ihren bisherigen Wortlaut.


## Das kurze Handelsbuch

Der Monatsrückblick fasst eingetroffene Waren je Herkunft zusammen, etwa „270 Eisen aus Stockholm eingetroffen“. Die Menge nach Reiseverlusten zählt; die Zahl der beteiligten Schiffe wird nicht aufgeführt. Dazu kommen die Veränderung deiner Kasse und besondere Ereignisse. Investitionen werden als solche erwähnt, damit eine kleinere Kasse nicht mit einem Handelsverlust verwechselt wird.

Gleichartige Verwaltermeldungen werden gebündelt. Pausen, fehlende Löhne, Lagerverfall und Bankrott bleiben erkennbar. Die zugrunde liegenden Buchungen und Einzelmeldungen bleiben im Spielstand erhalten; auch ältere Monatsberichte werden beim Anzeigen zusammengefasst.


## Handel im Jahreslauf

Jede Grund- und Manufakturware hat eigene Angebots- und Preissaisons. Fisch verdirbt schnell; Malz, Getreide, Mehl und Felle langsam. Das Lager warnt mit „Bald verkaufen“, und Verkäufe entnehmen ältere Ware zuerst. [Warenübersicht und Lagerregeln](15-waren-saison-lager.md).

Für eine Reise zählen Menge und Wetter bei der Abfahrt. Der Herbst bringt die höchste Sturmgefahr. Die Kopfzeile zeigt Monatsnamen, Jahr und Jahreszeit; das Handelsbuch datiert den abgeschlossenen Monat. [Kalender und Spielstandübernahme](14-kalender-und-jahreszeiten.md).
