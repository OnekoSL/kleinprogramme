# Salvenkommando

Zwei lokale Seespiele für Windows. Beim Schiffeversenken suchst du eine verdeckte Flotte. Im **Karibikgefecht** manövrierst du sichtbare Segelschiffe auf einer gemeinsamen Karte und versuchst, die gegnerische Flotte zu versenken.

## Starten

Zum Starten aus dem Quellcode brauchst du Windows 10 oder 11 und das .NET SDK 10. Öffne PowerShell im Ordner `salvenkommando` und starte das Spiel mit folgendem Befehl.

```powershell
dotnet run --project .\src\Salvenkommando.App
```

Für eine portable Windows-Version führe `.\Build.ps1` aus und öffne danach `release\Salvenkommando.exe` per Doppelklick. Die EXE enthält die .NET-Laufzeit und kann alleine in einen anderen Ordner kopiert werden. Zielsystem ist Windows 10 oder 11 auf x64. Beim ersten Start entpackt die EXE die Laufzeitbibliotheken in den Windows-Benutzerbereich.

Zwei Bildschirmbilder zeigen die Spieloberfläche. [Schiffeversenken](docs/bilder/schiffeversenken.png) · [Karibikgefecht](docs/bilder/karibikgefecht.png)

## Karibikgefecht

Öffne **Karibikgefecht** oben im Hauptfenster. Wähle für jede Seite unabhängig ein bis fünf Schiffe. Du kannst gegen den Computer oder zu zweit am selben PC spielen. Die Seekarte bildet ein großes Sechseck aus 91 Hexfeldern. Der Bug jedes Schiffs zeigt seine Fahrtrichtung an.

Jede Runde erteilst du jedem deiner Schiffe genau einen Befehl. Beide Seiten legen ihre Befehle verdeckt fest. Zeige auf einen Befehl, um den geplanten Kurs auf der Karte zu sehen. Bereits gesetzte Segel treiben ein Schiff auch dann weiter, wenn du in dieser Runde das Ruder oder die Kanonen bedienst.

| Befehl auf See | Wirkung |
| --- | --- |
| Segel | Das Schiff wird um eine Stufe schneller oder langsamer. Fahrt 0 bedeutet Stillstand, Fahrt 3 bedeutet drei Hexfelder pro Runde. |
| Ruder | Das Schiff dreht um 60 Grad nach Backbord oder Steuerbord und fährt auf dem neuen Kurs. |
| Kanonen | Beim ersten Schussfenster feuert das Schiff einmal auf alle sichtbaren Gegner in den vier seitlichen Hexreihen. Die Reichweite beträgt drei Felder. Das vorderste Schiff jeder Reihe deckt die Schiffe dahinter. |

**Jedes feuernde Schiff verteilt insgesamt 16 Schaden.** Gibt es nur auf einer Seite Ziele, gehen alle 16 Punkte an diese Seite. Liegen Ziele auf beiden Seiten, erhält jede Seite 8 Punkte. Zwei sichtbare Gegner auf derselben Seite teilen deren Anteil gleichmäßig. Liegen zum Beispiel zwei Gegner an Backbord und einer an Steuerbord, erhalten sie **4, 4 und 8 Schaden**.

Zu Rundenbeginn werden zuerst die schussbereiten Breitseiten beider Flotten gleichzeitig ausgewertet. Dann ändern die Schiffe Segel und Ruder. Es folgen bis zu drei gemeinsame Bewegungsschritte. Nach jedem Schritt prüfen alle Schiffe mit noch bereiten Kanonen ihre Schusslinie erneut. Sieht ein Schiff zum Beispiel in Schritt 1 erstmals einen einzelnen Gegner, feuert es sofort mit allen 16 Punkten. Ein weiterer Gegner, der erst in Schritt 2 in Schusslinie fährt, erhält von dieser Breitseite keinen Schaden. Du kannst die Phasen der letzten Runde auf der Karte einzeln ansehen.

Jedes Schiff startet mit **100 Rumpfpunkten**. Beim Rammen verliert das rammende Schiff 10 Rumpfpunkte, das gerammte Schiff 10 bis 30. Das gilt auch für zwei Schiffe derselben Flotte. Unter 50 Rumpfpunkten beträgt die Höchstfahrt 2, unter 25 nur noch 1. Mit 0 Rumpfpunkten sinkt das Schiff.

Ein Schiff, das über den Kartenrand fährt, gehört zur Reserve und gewinnt für jede ganze Runde außerhalb 5 Rumpfpunkte bis maximal 100 zurück. Solange eines deiner Schiffe auf der Karte ist, kannst du ein Reserveschiff weiter reparieren lassen oder zurückholen. Zur Rückkehr wählst du ein freies Randfeld. Das Schiff läuft dort mit Fahrt 0 ein.

**Verlierst du dein letztes Schiff auf See, müssen in der nächsten Befehlsrunde alle deine überlebenden Reserveschiffe zurückkehren.** Das gilt auch für ein letztes Schiff, das selbst über den Rand fährt. Die Seekarte markiert die freien Randfelder. Wähle für jedes Schiff ein eigenes Feld. Haben beide Seiten nur noch Reserven, wählen beide verdeckt. Beanspruchen zwei Pflichtankünfte dasselbe Feld, erhält ein Schiff den Platz per Los und das andere ein nahes freies Randfeld. Pflichtankünfte haben Vorrang vor freiwilligen Rückkehrern. Treffen zwei freiwillige Rückkehrbefehle am selben Feld zusammen, bleiben beide Schiffe diese Runde draußen.

Du gewinnst, sobald alle gegnerischen Schiffe versenkt sind. Sinken beide letzten Schiffe in derselben Phase und hat keine Seite Reserven, endet die Partie unentschieden.

## Schiffe versenken

1. **Gegner wählen:** alleine gegen den Computer oder zwei Personen an einem PC. Die Computerstufen sind **Einfach**, **Taktisch** und **Admiral**. Keine davon erhält geheime Schiffspositionen.
2. **Spielmodus wählen:** **Salvenmodus**, **Schadensmodus** oder **Feste Salve (5 Schuss)**. Alle drei funktionieren gegen alle drei Computerstufen und zu zweit. Eine Änderung vor dem Start erhält die bereits aufgestellte Flotte. Während einer Partie bleibt der Modus festgelegt; zu zweit gilt das bereits ab der Übergabe zur Aufstellung von Spieler 2.
3. **Seegebiet wählen:** Zur Auswahl stehen Quadratkarten mit 10 × 10, 12 × 12 oder 14 × 14 Feldern und Sechseckkarten mit **61, 91 oder 127 Feldern**. Die Voreinstellung ist 12 × 12. Beide Spieler erhalten dieselbe Kartenform und -größe.
4. **Flotte aufstellen:** Eine zufällige Flotte ist bereits bereit. Zum Versetzen eine Schiffskarte wählen und das neue Anfangsfeld anklicken. **R**, Rechtsklick oder der Drehknopf wechselt die Ausrichtung. Auf Sechseckkarten gibt es drei Richtungen entlang der Feldreihen. Mit **Leeren** beginnt die Platzierung von vorn, mit **Zufällig** verteilst du alle fünf Schiffe neu.
5. **Gefecht starten:** Auf dem gegnerischen Feld alle Ziele der Salve markieren. Ein zweiter Klick entfernt eine Markierung. **Zufällig auffüllen** ergänzt freie Ziele, ohne Kenntnis der Schiffspositionen.
6. **Salve abfeuern:** Erst jetzt erscheinen Treffer und versenkte Schiffe. Das Funkprotokoll zeigt die letzte Runde. Mit **‹ / ›** blätterst du zu älteren beziehungsweise neueren Runden. Die hellen Rahmen auf den Feldern markieren die letzte Salve. Die Trefferzeilen im Protokoll zeigen beim Darüberfahren die Koordinaten und Namen der versenkten Schiffe.

Beide Spielfelder und alle Bedienelemente passen vollständig ins Spielfenster. Die Spielfelder passen ihre quadratische Größe an die verfügbare Breite und Höhe an; die Feldbeschriftung wird in der jeweiligen Größe neu gezeichnet. Im Hauptfenster gibt es keine Scrollbereiche. Die Mindestgröße beträgt 1000 × 720 Windows-Layoutpixel einschließlich Fensterrahmen. Beim Start wird die Fenstergröße auf den verfügbaren Arbeitsbereich begrenzt, soweit es die Mindestgröße erlaubt.

## Regeln

| Spielmodus | Schüsse pro Runde | Wirkung von Schäden |
| --- | --- | --- |
| Salvenmodus (Voreinstellung, bisheriger Modus) | Vier pro nicht versenktem Schiff; anfangs **20**. | Beschädigte Schiffe zählen weiterhin vollständig. Ein versenktes Schiff kostet ab der nächsten Runde vier Schüsse. |
| Schadensmodus | Einer pro noch ungetroffenem Schiffsfeld; anfangs **17**. | Jeder neue Treffer kostet ab der nächsten Runde einen Schuss. Drei Treffer bedeuten beispielsweise 14 verbleibende Schüsse, auch wenn noch kein Schiff versenkt ist. |
| Feste Salve | **Fünf**, solange die Partie läuft. | Beschädigungen und versenkte Schiffe ändern die Schusszahl nicht. |

- Beide Flotten bestehen aus fünf Schiffen mit den Längen **5, 4, 3, 3 und 2**.
- Auf Quadratkarten liegen Schiffe waagerecht oder senkrecht und halten auch diagonal Abstand. Auf Sechseckkarten dürfen sie auf jeder der drei geraden Achsen liegen. Zwischen verschiedenen Schiffen muss mindestens ein Hexfeld frei bleiben.
- Die Schussanzeige gibt die exakte Zahl unterschiedlicher Ziele für die aktuelle Salve vor. Bereits beschossene Felder können nicht erneut gewählt werden. Sind weniger freie Felder als Schüsse verfügbar, müssen alle verbleibenden freien Felder markiert werden. Diese Begrenzung gilt in allen drei Modi.
- **Beide Salven gelten gleichzeitig.** Der Computer legt seine Salve bereits zu Rundenbeginn fest; er reagiert nicht auf neue Treffer innerhalb derselben Runde.
- Es zählt die Feuerkraft **zu Rundenbeginn**. Bereits festgelegte Salven werden auch dann vollständig abgefeuert, wenn die eigene Flotte während dieser Runde beschädigt oder versenkt wird.
- Ein Schiff ist erst versenkt, wenn alle seine Felder getroffen sind. Sind beide Flotten in derselben Runde vollständig versenkt, gibt es ein **Unentschieden**.
- Bei Spielende werden beide Flotten aufgedeckt.

## Computergegner

- **Einfach:** wählt zufällig unter den noch unbeschossenen Feldern.
- **Taktisch:** wechselt zwischen vier Suchweisen: wahrscheinlichen Schiffspositionen, versetzten Rastern, einzelnen Sektoren und Randbereichen. Die Wahl und Reihenfolge variieren von Partie zu Partie. Eine Suchweise bleibt normalerweise ein bis drei Runden aktiv; nach einer Salve ohne Treffer wechselt sie sofort.
- **Admiral:** nutzt dieselben Suchweisen, wechselt spätestens nach zwei Runden und berücksichtigt bereits abgedeckte mögliche Schiffspositionen stärker. Bekannte Treffer werden konzentrierter verfolgt; Suchschüsse werden breiter verteilt.

Beide höheren Stufen richten die Suche nach den noch gesuchten Schiffslängen und dem bisherigen Beschuss aus. Wenig untersuchte Randbereiche werden bei der Wahl einer neuen Suchweise stärker berücksichtigt. Zusammenhängende Treffer geben die Richtung für weitere Schüsse vor. Die sicheren Wasserfelder unmittelbar neben versenkten Schiffen bleiben möglichst ausgespart; nur wenn die vorgeschriebene Salve mehr Ziele als plausible Schiffsfelder verlangt, werden sie ergänzt.

Der Computer merkt sich seine Vorgehensweise über die Runden derselben Partie. Seine gesamte Salve steht bereits fest, bevor du deine Ziele markierst. Ergebnisse einzelner Schüsse derselben Salve und deine noch verdeckte Flotte kann er nicht auswerten.

## Zwei Personen am selben PC

Spieler 1 stellt auf, dann übernimmt Spieler 2 hinter einem verdeckenden Übergabebildschirm. Anschließend markiert Spieler 1 seine Salve, übergibt verdeckt und Spieler 2 markiert seine Salve. Erst danach wird die Runde ausgewertet. Für die nächste Runde übernimmt wieder Spieler 1. Während der andere aufstellt oder plant, muss die jeweils andere Person wegschauen.

## Tastatur und Spielstand

Mit **Tab** ein Spielfeld fokussieren, mit den **Pfeiltasten** navigieren und mit **Leertaste/Eingabe** ein Feld auswählen. Auf Sechseckkarten führen **Pos1** und **Ende** in die beiden zusätzlichen Nachbarrichtungen. **R** dreht bei der Aufstellung das ausgewählte Schiff.

Die Partie bleibt im Arbeitsspeicher. Beim Schließen oder Starten eines neuen klassischen Gefechts wird eine laufende Partie nach Rückfrage verworfen.

## Entwickeln

Voraussetzung für einen eigenen Build: .NET SDK 10 unter Windows. Für das erste eigenständige Release kann die Wiederherstellung der Windows-Laufzeitpakete eine Internetverbindung benötigen. Das fertige Spiel benötigt keine Verbindung.

```powershell
.\Build.ps1
```

Nur die Regeln und vollständige simulierte Partien prüfen:

```powershell
.\Build.ps1 -TestOnly
```

- `src/Salvenkommando.Core`: Spielregeln, Flotten, gleichzeitige Auswertung und Computergegner; unabhängig von der Oberfläche.
- `src/Salvenkommando.App`: native WPF-Oberfläche, Solospiel und verdeckter Modus für zwei Personen.
- `tests/Salvenkommando.Tests`: Tests ohne zusätzliche Testpakete; ungültige Salven, Platzierungsregeln, Unentschieden, Feuerkraft, Sichtbarkeit und komplette Partien.
- `tools/Create-Icon.ps1`: erzeugt das Vektor-basierte Anwendungssymbol mit Windows-Zeichenfunktionen.

## Prüfstand · 20.11.2026

Version 2.3 hat 30 Testgruppen bestanden. Die Tests für die Breitseite prüfen sechs Zielanordnungen in allen sechs Fahrtrichtungen, verdeckte Ziele und Treffer während der Bewegung. Alle 18 simulierten Karibikgefechte endeten innerhalb von 120 Runden. Über die Spieloberfläche wurden unter anderem drei gleichzeitige Treffer mit 4, 4 und 8 Schaden auf der Karte und im Logbuch geprüft.

Beim klassischen Schiffeversenken decken 540 vollständige Computerpartien beide Kartenformen, alle sechs Kartengrößen, die drei Schussregeln und sämtliche Paarungen der drei Computerstufen ab. Die Prüfung der Hexkarten umfasst außerdem die dritte Schiffsachse, den Abstand zwischen Schiffen, ungültige Eckfelder und die letzte Salve bei nur einem übrigen Ziel.

Die echte WPF-Oberfläche wurde zusätzlich ohne Desktop-Eingaben gerendert und visuell geprüft. Die Prüfbilder zeigen die Aufstellung, alle vier geöffneten Auswahllisten einschließlich „Admiral“, die jeweilige Zielanzahl, die Rundenauswertung und die verdeckte Übergabe. Der Komponenten-Prüflauf durchlief für jeden Modus Solorunden gegen alle drei Computerstufen sowie eine vollständige Runde mit zwei Personen. Auch die tatsächliche Zuordnung der Schwierigkeitsstufe, das Beibehalten des KI-Gedächtnisses zwischen Runden, unveränderte Computersalven beim Ändern menschlicher Ziele, die Beibehaltung der Flotten bei Moduswechsel, die Sperre während des Gefechts und das Blättern im Protokoll sind geprüft.

105 Layoutprüfungen für Quadratkarten und 20 für Sechseckkarten decken fünf Fenstergrößen von 984 × 680 bis 1904 × 1000 Layoutpixeln ab. Geprüft wurden die Sichtbarkeit beider Spielfelder und der Bedienelemente, Überschneidungen mit Schaltflächen und das Fehlen von Scrollbereichen im Hauptfenster.

Die Live-Fensteraufnahme ist weiterhin nicht verifiziert: Beide verfügbaren Windows-Aufnahmewege lieferten beim vorherigen Prüflauf einen Timeout. Die Prüfbilder stammen direkt aus WPF und sind keine Aufnahmen des laufenden Desktopfensters.

Mit folgendem Befehl erzeugst du die WPF-Prüfbilder und den Komponenten-Prüfbericht in `verification/visual/`.

```powershell
dotnet run --project tools\VisualCheck -c Release
```
