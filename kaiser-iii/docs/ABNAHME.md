# Abnahme – Kaiser III

## Version 8 – veröffentlicht am 5. Dezember 2026

Version 8 ergänzt freiwillige geheime Aktionen in den Jahren 3, 6 bis 60:
nichts tun oder Intrige, Geleitschutz und Boykott. Aktive Taktiken kosten 40 Taler;
je Ziel ist höchstens ein Treffer bis 80 Taler möglich. Mehrere überlegene
Angreifer teilen keine feste Sitzplatzbevorzugung: die Priorität wechselt unter
den drei Rivalen des jeweiligen Ziels, weitere überlegene Versuche werden
erstattet. Die Wahl der KI mischt aktive Taktiken und nichts tun. Save-Version 8
enthält 265 Bytes; Versionen 1–7 bleiben lesbar. Die folgenden Testnachweise
stammen aus lokalen Prüfungen. Die geprüften
v7-Quellen und Artefakte liegen unverändert unter `build/actions-v8/v7-baseline`.

Die Veröffentlichung am **5. Dezember 2026** ist bestätigt: Der Release meldet
`result.success=true` und `ONEKO_COMMITTED`; **61 HTTPS-Prüfungen** bestanden.
Prüfdatei und Wartungsmodus wurden anschließend entfernt. Browserprüfungen der
deutschen und englischen Downloadbuttons, des Gaststarts und des Aktionsdialogs
zeigten keine Konsolenfehler. Der Quellstand
`4777357c5fa125995770d72fd0bffbb3e2dc4e83` ist auf GitHub verfügbar.
Die veröffentlichten C64-Dateien haben unverändert die unten dokumentierten
PRG- und D64-Prüfsummen; für die Veröffentlichung war kein Neubau erforderlich.

- Native und sim65-Regelprüfung: jeweils **20.349 Checks**, 200 vollständige KI-
  und 120 Vergleichspartien mit jeweils 60 Jahren. Zusätzlich bestehen
  **45 Bau-KI-Prüfungen** und **3.361 Aktions-/KI-Prüfungen**.
- Höchster sim65-Messwert für drei KI-Entscheidungen und eine Jahresauswertung:
  **3.419.172 Zyklen**, rechnerisch **3,471 Sekunden PAL**. Die Grenze von
  4,5 Millionen Zyklen bleibt unverändert.
- Zwei vollständige Referenzpartien stimmen zwischen nativem C, WASM und 6502
  überein. SHA-256 mit LF-Zeilenenden:
  `37d9c9b87a53e262fbf5b57cdeefb2639466d7c901f66d3e7e5cc9c641135ed0`.
- C64-Build: **45.835 Bytes PRG**, 174.848 Bytes D64, **181 Programmblöcke und
  483 freie Blöcke**. Statisches Speicherende **`$BF25`**, Abstand zu `$D000`
  **4.315 Bytes**; oberhalb der vorgeschriebenen 4 KB bleiben **219 Bytes**.
  SHA-256 PRG: `b6f44d3e5b322041d75eaef754ffeff816883eabb5327d8ab67435bbe65beeaa`;
  D64: `d973fdbae8e72a4415981e4dd9c81cd2f3c81112f9d5c36728bd87ed8c844235`.
- Der Build prüft **273 UI-Literale** mit dem echten C64-Zeichensatz und
  **268 Format-/Grenzwertkombinationen** gegen die Standardformatierung.
  Die verlustfreie Worttabelle enthält 95 Einträge, maximal zwei Verschachtelungen
  und einen 39-Byte-Ausgabepuffer. Ein unabhängiger Review fand keinen konkreten
  Fehler an Puffergrenzen, Formatargumenten oder den getrennten Scratch-Phasen.
- Echte VICE-Eingaben prüfen neun Viermenschen-Jahre: alle vier Taktiken,
  kein Aktionsmenü außerhalb der Phase, geheime Spielerwechsel, Abwehr,
  40 Taler Einsatz, 80 Taler Schaden und Erstattung bei Zielobergrenze.
  Derselbe mehrfach angegriffene Gegner erhält in Jahr 3 und 6 verschiedene
  priorisierte Angreifer. Jahr 9 prüft den vollständigen gleichzeitigen
  Dreierzyklus und einen passiven Spieler. Vorherige Taktiken und privater
  Aktionszustand bleiben beim Speichern/Laden erhalten.
- Die vollständige VICE-Kampagne über **60 Jahre**, beide Wahlseiten in Jahr 30
  und 60, unveränderte Erstwahl nach dem Laden, Dynastiesumme, vier menschliche
  Spieler und alle drei Speicherplätze mit v8-CRC bestehen. Die Zeitmessung des
  ersten Jahres bei normalem PAL-Tempo beträgt **2,297 Sekunden** einschließlich
  Monitor und Anzeige; die 5-Sekunden-Grenze bleibt unverändert. Die übrigen
  UI-Runden verwenden `Speed=1000`. Der Test wartet nach jedem Berichts-Return
  auf einen tatsächlich veränderten Bildschirm; dadurch sendet ein alter
  Bildschirm keine zusätzlichen Tastendrücke mehr in folgende Wahlseiten.

- Die Finanz-, Gebäudeverkaufs- und Gebäudewirkungsprüfungen einschließlich
  der aufgerundeten 120-Prozent-Ration bestehen. Schreibschutz und volle
  Diskette melden Fehler und erhalten den letzten gültigen Spielstand.
  Die Beobachterpartie erreicht die erste Wahl und den folgenden Hofbericht.
- Echte, in den jeweiligen alten Programmen erzeugte Spielstände aus v1,
  v3, v4, v5, v6 und v7 lassen sich unter v8 laden, mit 265 Bytes und gültiger
  Prüfsumme speichern und erneut laden. Historische Spielwerte bleiben bei
  der Migration erhalten; neue Taktikfelder und die private Zufallsquelle
  erhalten die vorgesehenen Startwerte. Die v7-Ausgangsdateien sind mit
  unveränderten Prüfsummen gesichert.
- Die UI-Prüfung wurde nach Korrektur zweier veralteter Testannahmen in
  getrennten Blöcken abgeschlossen: Berichtswechsel müssen den neuen
  Bildschirm abwarten, und vor dem Finanzbericht steht in Aktionsjahren
  der Aktionsbericht. Dafür war keine Änderung am Spiel erforderlich.
  Alle Testemulatoren sind beendet.
- Ein erneuter Build erzeugt byteidentische PRG- und D64-Dateien.
  Das aus der D64 extrahierte Programm ist mit `dist/kaiser3.prg` identisch.

Die lokale Website-Suite besteht mit **261 Tests**, zwölf unveränderten
übersprungenen Tests und keinem Fehler. Hinzu kommen 65 gezielte Webtests sowie
PHP/WASM-Parität über fünf vollständige Kampagnen. Zwei lokale API-Partien
mit jeweils 60 Jahren durchlaufen genau 20 Aktionsphasen. Die Prüfungen umfassen
alle vier Optionen, tatsächliche Einsätze, maskierte private Zufallsquellen,
Erstwahl-Laden, wiederholbare Endanfragen und genau einen Ranglisteneintrag.
Testkonto, Läufe und Wertungen wurden anschließend entfernt. Diese Nachweise
betreffen ausschließlich die lokale Umgebung; echte C64-Hardware bleibt ungeprüft.
Die strategische Balance wird in einer getrennten Studie untersucht.

Nachweise: `build/sim-tests-v8.txt`, `build/sim-ai-tests-v8.txt`,
`build/sim-actions-tests-v8.txt`, `build/actions-v8/final-build.txt`,
`build/ui-text-tests.txt`, `build/vice/v8-initial-ui-tests.txt` für die erfolgreichen
Aktions- und Eingabeblöcke sowie `build/vice/v8-campaign-ui.txt` für die vollständig
bestandene Kampagne. Die übrigen Nachweise stehen in
`build/vice/v8-remaining-ui.txt` (Diskettenfehler und Finanzen),
`build/vice/v8-buildings-ui.txt`, `build/vice/v8-observer-ui.txt`,
`build/vice/v8-legacy-ui.txt` und `build/actions-v8/reproducible-build.txt`.
Neue Bildschirmbilder tragen v8-Dateinamen.

## Lokale Version 7 vom 5. Dezember 2026

Version 7 erhöht die Kornersparnis des Dorfs auf acht Prozent je Stufe und
reduziert dessen zusätzliches gesundes Wachstum auf 0,5 Prozentpunkte je Stufe.
Baukosten, Unterhalt und Landbedarf bleiben unverändert. Der interne
Speicherzuschlag des Verwalters sinkt von fünf auf einen Punkt. Es gibt keine
neuen direkten Aktionen gegen andere Spieler. Save-Version 7 bleibt bei
257 Bytes und liest weiterhin die älteren Versionen einschließlich v6.

Die geprüften v6-Artefakte wurden vor dem Neubau hashgeprüft unter
`build/vice/legacy-v6-original.d64` und `.prg` gesichert. Die folgenden
v6-Nachweise bleiben historische Ergebnisse. Diese Arbeiten sind ausschließlich
lokal und keine Veröffentlichung.

- C64-Build: **45.557 Bytes PRG**, 174.848 Bytes D64, **180 Programmblöcke und
  484 freie Blöcke**. Statisches Speicherende **`$BFE9`**, Abstand zu `$D000`
  **4.119 Bytes**; oberhalb der vorgeschriebenen 4 KB bleiben **23 Bytes**.
  Die aus der D64 extrahierte PRG stimmt mit der einzelnen PRG überein.
  SHA-256 PRG: `ffaed65f29690743d3da49820f168af0ebfb02d17363b45dd5f79fc11ee60bea`;
  D64: `5b346a1062ac75ad2036c6f89f95efb6e1bdd43c37b9c47da56cd2a528994ef7`.
- Zwei vollständige Referenzpartien mit 1.084 Zeilen stimmen zwischen nativem C,
  WASM und 6502 überein. SHA-256 mit LF-Zeilenenden:
  `3ca0cab1fad663abe07808343f0bef5bca1d6733a7deaef9d87e88c1102cd2c1`.
- Native und sim65-Regelprüfung: jeweils **20.339 Checks**, 200 vollständige KI-
  und 120 Vergleichspartien mit jeweils 60 Jahren. Zusätzlich bestehen jeweils
  **45 separate KI-Prüfungen**. Die zusätzlichen v7-Fälle prüfen unter anderem Dorfbedarf,
  halbe Wachstumspunkte, Rundungsgrenzen und die Verwalterpräferenz.
- Höchster sim65-Messwert für drei KI-Entscheidungen und eine Jahresauswertung:
  **2.761.526 Zyklen**, rechnerisch **2,803 Sekunden PAL**. Die Grenze von
  4,5 Millionen Zyklen bleibt unverändert.
- VICE `--buildings-only`: alle sieben Bauauswahlen, beide Menüseiten und
  Dorf/Palast/Kirche mit verzögerter Wirkung, tatsächlichem Jahresbericht,
  Speichern/Laden und sofortigem Verkauf für 60 Prozent bestehen. Bei 1.030
  Einwohnern verlangt Dorf Stufe 1 genau **947 Korn Normalbedarf**; der Bericht
  nennt 83 gesparte Korn und bei 62 Zufriedenheit **sechs zusätzliche Menschen**
  gegenüber dem abgerundeten Wachstum ohne Dorf. Die 120-Prozent-Ration verlangt
  **1.137 Korn** und gewährt den vollständigen Zufriedenheitsbonus.
- VICE `--legacy-v6-only`: die unveränderte v6-Oberfläche erzeugt einen echten
  Spielstand mit Dorf, Palast und Kirche. Nach Austausch allein des Programms
  sind Laden, Speichern als v7 und erneutes Laden erfolgreich. Sämtliche
  Zustandsbytes von Offset 11 bis vor der CRC bleiben identisch; nur Versionskopf,
  Speichergeneration und CRC ändern sich.
- VICE `--campaign-only`: vollständige **60-Jahre-Partie**, beide Wahlen,
  unveränderte Erstwahl nach dem Laden, Dynastiesumme, vier menschliche Spieler
  und alle drei Speicherplätze mit v7-CRC bestehen. Die Beobachterpartie erreicht
  Jahr 31 mit korrekten Hofberichten aller gekrönten Häuser. Die gemessene
  Jahresauswertung bei normalem PAL-Tempo benötigt **2,047 Sekunden** einschließlich
  Monitor und Anzeige; die 5-Sekunden-Grenze bleibt unverändert. Eine natürlich
  auftretende Rattenplage wurde mit Namen und Ereigniswerten geprüft.

Nachweise dieser Blöcke: `build/vice/v7-buildings-ui.txt`,
`build/vice/v7-legacy-v6-ui.txt`, `build/vice/v7-campaign-ui.txt`,
`build/native-tests-v7.txt`, `build/native-ai-tests-v7.txt`,
`build/tests.txt`, `build/ai-tests.txt`, `build/engine-parity-v7.txt` und
`build/engine-parity-6502-v7.txt`.
Neue Bilder tragen v7-Dateinamen. Alle gestarteten Emulatoren sind beendet.
Die unveränderten Finanz- und Diskettenfehlerpfade sowie die echten
v1-/v3-/v4-/v5-Migrationen wurden nicht nochmals als VICE-Blöcke ausgeführt;
ihre vollständigen v6-Nachweise stehen im folgenden historischen Abschnitt.
Die v7-Codec-Regressionen laufen im Regeltest. Echte C64-Hardware bleibt ungeprüft;
strategische Balance wird getrennt untersucht.

## Lokal geprüfte Version 6 vom 5. Dezember 2026

Version 6 korrigiert die aufgerundete 120-Prozent-Ration, überarbeitet die
KI-Planung und ergänzt sieben gebäudeabhängige Ereignisse innerhalb der
bestehenden Ereignisjahre. Es gibt keine zusätzlichen Ereignisrunden oder
Gebäudezerstörung. Die C64-Anzeige nennt die tatsächlichen Ereignisfolgen für
Taler, Korn, Menschen und Zufriedenheit. Save-Version 6 bleibt bei 257 Bytes
und kann Version 5 sowie die älteren Formate laden.

Dieser Abschnitt dokumentiert ausschließlich lokale Arbeit, keine neue
Veröffentlichung. Die bisherige v5-Diskette wurde vor dem Neubau unter
`build/vice/legacy-v5-original.d64` gesichert. Die früheren v5-Bilder bleiben
unverändert; neue Aufnahmen tragen v6-Dateinamen.

Die UI spart durch einen gemeinsamen temporären Puffer 159 Bytes; vier
Hilfeseiten bleiben erhalten und werden tabellengesteuert ausgegeben.
Gegenüber dem ersten v6-UI-Entwurf sparen feste Textspalten und interne
`__fastcall__`-Helfer weitere 525 Bytes Programmcode, ohne Texte zu entfernen.

- Native C- und sim65-Regelprüfung: **20.324 Checks**, 200 vollständige KI-
  und 120 Vergleichspartien mit jeweils 60 Jahren. Zusätzlich bestehen
  **39 separate KI-Prüfungen** aus `tests/test_ai.c` nativ und auf dem 6502,
  unter anderem zu Wahlfenster, Saatgut und Nahrungsreserve bei Flächenverlust.
- Höchster sim65-Messwert für drei KI-Entscheidungen und eine Jahresauswertung:
  **2.748.550 Zyklen**, rechnerisch **2,790 Sekunden PAL**. Die Grenze von
  4,5 Millionen Zyklen bleibt unverändert.
- Zwei vollständige Referenzpartien mit 1.084 Zeilen stimmen zwischen nativem C,
  WASM und 6502 überein. SHA-256 der Ausgabe mit LF-Zeilenenden:
  `4131f7fdf0b2160f57c7d7dd7dc971d06b56c3764cd529ba4ad871fb7517e320`.
- Lokaler C64-Build: cc65 V2.19, Git `0264732`, mit `-Ors`; **45.550 Bytes PRG**,
  174.848 Bytes D64, **180 Programmblöcke und 484 freie Blöcke**.
  Statisches Speicherende **`$BFE2`**, Abstand zu `$D000` **4.126 Bytes**.
  Oberhalb des verlangten 4-KB-Stackabstands bleiben nur **30 Bytes** Reserve.
- Der wiederholte Build liefert bytegleiche Artefakte. Das aus der D64
  extrahierte Programm stimmt exakt mit der separat gelieferten PRG überein.
  SHA-256 PRG: `a84dd9cc8f6837d124779f2da81cd429830782b0e88aa5e78e089603e882969c`;
  D64: `67bd901d03b3541cbb11822f918620131d2a3eb4a23870e9b76225825be6eafd`.

Die VICE-Standardprüfung besteht mit allen vier Hilfeseiten, Finanzaktionen,
Gebäudeausbau und Verkauf, allen drei Speicherplätzen sowie Schreibschutz und
voller Diskette bei weiterhin lesbarer letzter Sicherung. Die 120-Prozent-Ration
verlangt bei 978 Korn Normalbedarf korrekt **1.174 Korn** und gewährt bei voller
Versorgung drei Zufriedenheitspunkte. Echte Oberflächen von v1, v3, v4 und v5
erzeugen Altspielstände; nach Austausch allein des Programms lassen sie sich
unter v6 laden, speichern und erneut laden. Der v5-Fall enthält Dorf, Palast und
Kirche; seine Zustandsbytes bleiben vollständig erhalten.

Nach den abschließenden KI-Korrekturen wurden auf den oben genannten Artefakten
die gesamte 60-Jahre-Partie, beide Wahlen, unveränderte Erstwahl nach dem Laden,
Dynastiesumme, vier menschliche Spieler und alle Slots erneut geprüft. Die
zusätzliche Beobachterpartie erreicht Jahr 31 mit korrekten Hofberichten aller
Kaiserhäuser. Die gemessene Jahresauswertung bei normalem PAL-Tempo benötigt
**2,094 Sekunden**, einschließlich Monitor und Anzeige; die 5-Sekunden-Grenze
bleibt unverändert. Weitere Regressionen verwenden `Speed=1000`.

Im finalen Kampagnenlauf traten Mühlenbrand, Rattenplage, Hexenverfolgung und
Hospitalüberlastung auf; Namen und alle vier Ereigniswerte wurden geprüft und
fotografiert. Die vorherige Vollsuite erfasste zusätzlich eine Marktkrise.
Seltene Ereignisse werden nicht durch veränderte Spielvariablen erzwungen;
die UI-Prüfung behauptet deshalb nicht, alle sieben neuen Fälle beobachtet zu
haben. Alle gestarteten Emulatorprozesse sind beendet. Echte C64-Hardware wurde
nicht geprüft; strategische Balance wird getrennt von diesen Funktionsnachweisen
untersucht.

Nachweise: `build/tests.txt`, `build/engine-parity-v6.txt`,
`build/engine-parity-6502-v6.txt`, `build/vice/v6-initial-ui-tests.txt`,
`build/vice/v6-final-campaign-ui.txt`, `build/vice/v6-observed-events.json`
und `build/vice/v6-initial-observed-events.json`.

Die zugehörige lokale Webprüfung besteht ebenfalls: 54 Spieltests (22 Engine-
und 32 UI-Tests), 28 PHP/WASM-Paritätsfälle sowie die gesamte Website-Suite mit
251 bestandenen Tests, zwölf unabhängigen übersprungenen Kartenspieltests und
keinem Fehler. Zwei vollständige API-Partien über je 60 Jahre enden mit 726
Punkten und Sieg beziehungsweise 94 Punkten und Niederlage. Erstwahl-Laden,
wiederholte Endanfragen mit genau einem Ergebnis und 27 beziehungsweise 26
gewöhnliche sowie 14 beziehungsweise 13 imperiale Ereignisjahre sind geprüft.
Der API-Lauf erfolgt ausschließlich über `127.0.0.1`, seriell mit mindestens
1,1 Sekunden Abstand; Testkonto, Spielstände und Wertungseinträge wurden danach
entfernt. Eine lokale Browserprüfung bestätigt die Hilfe mit sieben
Gebäuderisiken und die 120-Prozent-Vorschau visuell und im DOM, ohne
Konsolenfehler. Auch diese Nachweise beinhalten keine Veröffentlichung.

## Historische sieben Gebäude – Version 5 vom 5. Dezember 2026

Version 5 ergänzt Dorf, Palast und Kirche mit jeweils drei Stufen. Die C64-UI
zeigt alle sieben Gebäude auf zwei Menüseiten, in der Länderübersicht und bei
Verkäufen. Vorschau und Jahresbericht nennen normalen Kornbedarf sowie
tatsächliche Dorf-, Kirchen- und Palastbeiträge. Neubauten wirken ab dem
Folgejahr, freiwillige Verkäufe sofort. Spielstände haben nun 257 Bytes;
ältere Versionen bleiben lesbar und erhalten die drei neuen Gebäude auf Stufe null.

- Native C-Referenz und sim65 bestehen jeweils **20.015 Prüfungen**, darunter
  200 KI- und 120 Vergleichspartien mit jeweils 60 Jahren.
- Höchster sim65-Messwert für drei KI-Entscheidungen und eine Jahresauswertung:
  **4.346.192 CPU-Zyklen**, rechnerisch etwa **4,41 Sekunden PAL**. Die bisherige
  Grenze von 4,5 Millionen Zyklen bleibt unverändert. Die KI prüft höchstens
  drei ausgewählte Baukandidaten zusätzlich zu Geldreserve und möglichem Landkauf.
- Die beiden Referenzpartien stimmen zwischen nativem C, WASM und 6502 überein;
  SHA-256 der Ausgabe mit LF-Zeilenenden:
  `89dfe0640385bfda1f9020ace4815d977297df2d31211d16ad5cbd4c39069443`.
- Der finale C64-Build mit cc65 V2.19, Git `0264732`, und `-Ors` umfasst
  **45.154 Bytes PRG**, 174.848 Bytes D64, 178 Programmblöcke und 486 freie
  Diskettenblöcke. Statisches Speicherende ist **`$BF83`**, der Abstand zu
  `$D000` beträgt **4.221 Bytes**. Oberhalb des vorgeschriebenen 4-KB-Abstands
  verbleiben damit nur **125 Bytes** zusätzliche Reserve.
- Zwei Builds sind bytegleich; die aus dem D64 extrahierte PRG stimmt mit der
  separat gelieferten Datei überein. Aktuelle Hashes stehen in
  [dist/SHA256SUMS](../dist/SHA256SUMS).
- Die vollständige VICE-Partie besteht mit beiden Wahlen, gespeicherter
  Erstwahl samt identischem Ergebnis nach dem Laden, Dynastiesumme, vier
  menschlichen Spielern und einer zusätzlichen Beobachterpartie bis Jahr 31.
  Alle drei Slots, 257-Byte-CRC-Dateien, Finanzaktionen, Schreibschutz und volle
  Diskette einschließlich weiterhin lesbarer letzter Sicherung sind geprüft.
- Die Jahresauswertung bei normalem PAL-Tempo benötigt **4,156 Sekunden**
  einschließlich Monitor und Anzeige. Weitere UI-Regressionsjahre laufen mit
  `Speed=1000`. Die abschließende Beschriftungskürzung ist zusätzlich am
  finalen Programm geprüft; Regeln und KI entsprechen dem vollständigen Lauf.
- Der gezielte VICE-Gebäudetest ist bestanden: sieben Auswahltasten, Seitenwechsel,
  Bau aller drei Erweiterungen, verzögerte Wirkung, tatsächliche Jahresbeiträge,
  Speichern/Laden und Verkauf zu 60 Prozent mit sofortigem Wirkungsverlust.
- Echte ältere Oberflächen erzeugen v1-, v3- und v4-Spielstände mit 210, 237
  beziehungsweise 245 Bytes. Nach Austausch allein des Programms bleiben
  Besitz, Historie, Wahlstand und RNG erhalten. Die drei neuen Gebäude starten
  bei null; v4-Anlagen und Kredite bleiben erhalten. Alle drei Fälle bestehen
  einschließlich Speichern mit 257 Bytes und erneutem Laden.

Nachweise: `build/tests.txt`, `build/parity-6502.txt`, `build/vice/v5-ui-tests.txt`,
`build/vice/v5-buildings-ui.txt`, `build/vice/v5-final-buildings-ui.txt` und
`build/vice/v5-legacy-ui.txt`.
Echte C64-Hardware wurde nicht geprüft. Die folgenden Messwerte gehören
ausdrücklich zu früheren Versionen.

## Historische Finanzregeln und C64-Build v4 vom 5. Dezember 2026

Die Finanzregeln dieser Fassung vereinigen Kredit und Rückstände, ergänzen Geldanlagen mit
5 Prozent Zinsen, behält 10 Prozent Kreditzins bei und erlaubt den Verkauf
der obersten Gebäudestufe zu 60 Prozent ihres Baupreises. Kreditüberschreitungen
werden aus Kasse, Anlage, Gebäuden, Korn und freiem Land getilgt; unbefriedigte
Restschulden bleiben bestehen. Die 60-Jahre-Kampagne mit beiden Wahlen bleibt erhalten.

- 15 WASM-Engine-Tests bestanden. Native C-Referenz und sim65 bestehen jeweils
  **19.994 Prüfungen**, einschließlich 200 KI- und 120 Vergleichspartien mit
  je 60 Jahren. Die bisherigen Zeit- und Balancegrenzen bleiben unverändert.
- Höchster sim65-Messwert für drei KI-Entscheidungen und eine Jahresauswertung:
  **3.941.175 CPU-Zyklen**, rechnerisch etwa **4,00 Sekunden PAL**.
- C64 und Simulator verwenden cc65 V2.19, Git `0264732`, mit **`-Ors`**.
  Bereits geprüfte KI-Aufträge werden für die zwei Ernteschätzungen nicht
  erneut normalisiert. Die vollständigen Referenzpartien bleiben unverändert.
- 43.123 Bytes PRG mit Ladeadresse `$0801`, 174.848 Bytes D64;
  170 Programmblöcke und 494 freie Diskettenblöcke.
- Statisches Speicherende `$B71A`, **6.374 Bytes** Abstand zur Stackobergrenze
  `$D000`; der geforderte 4-KB-Abstand bleibt erhalten.
- Zwei aufeinanderfolgende Builds sind bytegleich. Die PRG-Datei aus dem D64
  entspricht bytegenau der separat gelieferten PRG. Die Prüfsummen der jeweils
  aktuellen Ausgabe stehen in [dist/SHA256SUMS](../dist/SHA256SUMS).
- Die beiden 6502-Referenzpartien stimmen vollständig mit WASM/native überein:
  1.084 Zeilen, 164.680 Bytes mit LF-Zeilenenden, SHA-256
  `11e9e2c76c4544e524ad17abd4cfdb521f17cf9ad29f2193f631b82a53ddd8c5`.

GTK3VICE 3.10 mit echter 1541-Emulation prüft die Oberfläche über normale
Tastatureingaben im emulierten C64; Spielvariablen werden nicht verändert:

- Vollständige 60-Jahre-Partie, beide Wahlen, gespeicherte erste Wahl mit
  unverändertem Ergebnis nach dem Laden, Dynastiesumme und vier menschliche Spieler.
- Einzahlen, Abheben, beide Zinssätze, Kreditaufnahme und manuelle Tilgung;
  freiwilliger Speicherverkauf für 108 Taler und dessen sofortige Wirkung.
- Automatische Bankentnahme und erzwungener Gebäudeverkauf. Die zugehörigen
  Viermenschenfälle bleiben innerhalb der garantierten Mindestangebote des
  Marktes, damit die Zuteilung ohne Eingriff in Spielzustand oder RNG eindeutig ist.
- Alle drei Slots, wechselnde Dateigenerationen, 245-Byte-v4-Dateien mit CRC,
  Schreibschutz und volle Diskette mit weiterhin lesbarer letzter Sicherung.
- Echte ältere Oberflächen erzeugen einen v1-Spielstand mit 210 Bytes und
  einen v3-Spielstand mit 237 Bytes und 200 Talern Kredit. Nach Austausch allein
  des Programms lädt v4 diese Dateien, erhält Besitz, Historie und RNG,
  schreibt 245 Bytes und lädt die neuen Sicherungen erneut. Die Codec-Tests
  prüfen außerdem das verlustfreie Zusammenlegen hoher alter Rückstände/Kredite.
- Eine Jahresauswertung im C64 lief bei normalem PAL-Tempo in **4,391 Sekunden**,
  einschließlich Monitor- und Anzeigeaufwand. Die weiteren langen UI-Fälle
  verwenden `Speed=1000`.

Die lokalen Nachweise liegen in `build/tests.txt`,
`build/engine-parity-v4-6502.txt` und `build/vice/v4-ui-tests.txt`.
Die gezielten Finanz- und Migrationsläufe stehen zusätzlich in
`v4-finance-ui.txt` und `v4-legacy-ui.txt`. Echte C64-Hardware wurde nicht geprüft.

Die folgenden Abschnitte dokumentieren ausschließlich die früheren Fassungen.

## Historischer Browser- und Quellstand v3 vom 5. Dezember 2026

Die damalige Browserfassung umfasst zwei Generationen und 60 Jahre, Wahlen
nach Jahr 30 und 60 mit dauerhaft gespeicherter erster Wahl, Kaiseramt mit Hofstaat und Ereignissen, Gebäudeflächen
und variable Märkte. **Elf Engine-Tests und 19.979 native C-Prüfungen** bestanden,
einschließlich 200 KI- und 120 Vergleichspartien mit jeweils 60 Jahren. Zwei
vollständige Partien stimmen zwischen WebAssembly und einer unabhängig
kompilierten nativen C-Referenz überein. Details stehen in
[Entwicklung und Tests](ENTWICKLUNG.md#regelversion-8-im-browser-prüfen).

## Historischer C64-Build v3 vom 5. Dezember 2026

Die damalige Diskette und PRG-Datei wurden auf **Version 3 mit 60 Jahren**
aktualisiert. Gebaut wurde mit cc65 V2.19, Git `0264732`, und c1541 aus VICE 3.10.
Die verwendeten Downloadarchive sind in [toolchain.json](../tools/toolchain.json)
mit SHA-256-Werten dokumentiert. Zwei aufeinanderfolgende Builds lieferten
bytegleiche Dateien; die aus dem D64 zurückgelesene PRG-Datei stimmt ebenfalls
bytegenau mit dem Build überein.

- 43.833 Bytes PRG mit Ladeadresse `$0801`, 174.848 Bytes D64.
- 173 Programmblöcke, 491 freie Diskettenblöcke.
- Statisches Speicherende `$B8BD`, 5.955 Bytes Abstand zur Stackobergrenze
  `$D000`; der Build verlangt mindestens 4.096 Bytes.
- **19.979 Prüfungen bestanden im sim65-6502-Simulator**, einschließlich
  200 KI- und 120 Vergleichspartien mit jeweils 60 Jahren.
- Höchster Messwert für drei KI-Entscheidungen und eine Jahresauswertung:
  **4.411.845 CPU-Zyklen**, rechnerisch etwa **4,48 Sekunden PAL**.
  Der Simulator berücksichtigt keine VIC-II-Busbelegung.
- Die beiden Referenzpartien von `web/engine-parity.c` stimmen auf dem 6502
  vollständig mit WASM und der nativen C-Referenz überein. Das umfasst Aufträge,
  alle Jahresberichte, Spielstandbytes und Wahlergebnisse.
- Hofberichte und erste Wahl zeigen das abgeschlossene Regierungsjahr.
  Nach der Schlusswahl erscheinen die Summe beider Wahlpunktzahlen und die
  Titelverteidigung beziehungsweise der Wechsel des Kaiserhauses.

Diese v3-Artefakte gehören zum Git-Stand `c93474af`; der aktuelle lokale
Artefaktstand ist im obersten Abschnitt dokumentiert.

Die tatsächliche C64-Oberfläche wurde anschließend in GTK3VICE 3.10 mit
1541-Laufwerksemulation geprüft:

- Start, Vorschau, Aufträge und vollständige Einzelspielerpartie über 60 Jahre.
- Erste Wahl nach Jahr 30, Speichern/Laden in Jahr 31 mit unverändertem
  Wahlergebnis, Schlusswahl nach Jahr 60 und Dynastiesumme.
- Vier menschliche Spieler mit jeweils eigener Übergabe und Entscheidung.
- Alle drei Speicherplätze mit echten 237-Byte-SEQ-Dateien und gültiger CRC;
  wechselnde Dateigenerationen und gespeicherte erste Wahl.
- Schreibschutz und volle Diskette: Fehlermeldung, vorheriger Spielstand bleibt
  anschließend ladbar.
- Beobachterpartie bis Jahr 31: Jedes gewählte Kaiserhaus erhält die Zulage
  und den Hofbericht mit korrektem Jahr; Jahr 32 bleibt erreichbar.
- Echter aktiver v1-Spielstand: von der alten C64-Fassung über deren Oberfläche
  gespeichert (210 Bytes), danach nur das Programm auf der Testdiskette ersetzt.
  v3 lädt Besitz und Zufallszustand unverändert, speichert 237 Bytes und lädt
  diese neue Sicherung erneut erfolgreich. Der abgeschlossene Altpartie-Fall
  bleibt durch Codec- und Regeltests abgedeckt, da die alte Oberfläche am
  Spielende keinen neuen Speicherstand mehr anlegen kann.
- Eine Jahresauswertung mit drei KI-Spielern dauerte bei normalem PAL-Tempo
  **4,266 Sekunden**, einschließlich Monitor- und Anzeigeaufwand. Die übrigen
  langen UI-Regressionen wurden anschließend mit `Speed=1000` beschleunigt.

Die damaligen Protokolle stehen lokal unter `build/vice/`, insbesondere
`v3-ui-tests.txt` für die vollständige Kampagne und `v3-ui-tests-tail.txt` für
die anschließend geprüften Disketten-, Beobachter- und Migrationsfälle.
Der Testadapter wurde für den längeren GTK-Start, die VICE-3.10-Ressource
`Speed` und den ausdrücklichen SEQ-Dateityp beim Auslesen mit c1541 angepasst.
Die bestandene Kampagne wurde dabei unverändert für die folgenden Dateiprüfungen
weiterverwendet; Spielvariablen wurden nicht manipuliert.

Echte C64-Hardware wurde weiterhin nicht geprüft. Die nachfolgenden historischen
Messwerte gehören ausschließlich zur früheren Fassung v1.

## Historische C64-Abnahme v1

Grundabnahme: **14. Oktober 2026**. Zielsystem: PAL-C64, 64 KB RAM, 1541 auf Laufwerk 8.

## Korrektur vom 15. Oktober 2026: genaue Steuereingabe

Steuern lassen sich jetzt in einzelnen Prozentpunkten einstellen. Die Eingabe
18 bleibt auch nach der Auftragsprüfung 18; die frühere Abrundung auf 15 entfällt.
Die Speicherdateiversion bleibt unverändert.

- Regressionstest für jeden ganzzahligen Satz von 0 bis 40: Normalisierung
  erhält den Wert, die Vorschau berechnet den entsprechenden Steuerbetrag.
- Jahresauswertung mit 1.000 Einwohnern und 18 Prozent: 180 Taler Steuern.
- Tatsächlicher VICE-Eingabeablauf: 18 eingeben, Anzeige 18 %, Vorschau mit
  180 Talern, bestätigen und Jahresauswertung abschließen.
- Neuer Build: 36.425 Bytes PRG, statisches Speicherende $9AE9,
  13.591 Bytes Abstand zur Stackobergrenze. Weiterhin 520 freie Diskettenblöcke.
- Erneuter sim65-Lauf: **10.155 Prüfungen bestanden**, 200 vollständige
  KI-Partien und 120 Vergleichspartien. Die Siegverteilungen blieben gleich.
  Höchster Messwert für drei KI-Entscheidungen und Jahresauswertung:
  3.684.432 CPU-Zyklen (rechnerisch 3,74 Sekunden PAL).

Die folgenden Ergebnisse der vollständigen Oberflächenabnahme stammen vom
14. Oktober; der gezielte Steuereingabetest prüft die oben genannte Korrektur.

## Automatisierte Regeltests

Bei der Grundabnahme bestanden **10.072 Prüfungen**. `build.ps1 -Test` erzeugt das Protokoll weiterer Läufe unter `build/tests.txt`.

- 200 vollständige KI-Partien mit rotierenden Sitzplätzen und Persönlichkeiten.
- 120 zusätzliche Vergleichspartien gegen vereinfachte Strategien.
- Zusätzlich eine komplette Grenzwertpartie mit maximalen Beständen,
  Rückständen und zufälligen, absichtlich ungültigen Aufträgen.
- Geprüft: Budgetierung, Aussaat, Hunger, Kredit und Rückstände, verzögerte
  Gebäudewirkung, proportionale Marktverteilung, Gebühren, deterministische
  Wiederholung, Wahlausgänge, Rundungsfälle und Wertgrenzen.
- Codec und Speicherung: Prüfsumme, Formatversion, vollständige Fortsetzung,
  unveränderter Zustand nach Ladefehlern, unterbrochene Schreibvorgänge sowie
  voller und schreibgeschützter Speichermedium-Adapter.

| Vergleichsstrategie | Siege in 40 Partien |
|---|---:|
| Dauerhaft maximale Steuern | 6 |
| Keine Gebäude und keine Landkäufe | 0 |
| Zyklischer Gebäudeausbau | 13 |

Die Baselines verwenden weiterhin die grundlegende KI-Versorgungslogik.
Geteilte Siege zählen als Siege. Die Sitzplätze erzielten in den 200
Standardpartien 53 / 41 / 51 / 57 Siege einschließlich geteilter Siege.
Alle drei Persönlichkeiten konnten gewinnen; Gleichstärke ist damit nicht
abschließend nachgewiesen. Insbesondere die Reformer gewannen in dieser
Stichprobe häufiger als die anderen Profile.

## Tatsächliche C64-Oberfläche und Diskette

Die VICE-Tests der Grundabnahme deckten folgende Schritte ab. Weitere Läufe erzeugen Bilder und Protokolle unter `build/vice/`.

- Start des D64, Hauptmenü und Spielereinrichtung.
- Zahleneingabe, Gebäudeauswahl, Vorschau, Jahresauswertung und Kurfürstenansicht.
- Eine vollständige Einzelspielerpartie über die echte Oberfläche bis zur Wahl.
- Übergabe und Entscheidungen aller vier menschlichen Spieler samt Berichten.
- Speichern und Zurücklesen echter SEQ-Dateien mit 1541-Laufwerksemulation,
  alle drei Speicherplätze und wechselnde Dateigenerationen.
- Schreibschutz und vollständig belegte Testdiskette: verständliche Fehlermeldung;
  vorhandene Spielstände bleiben ladbar.

Die UI-Tests geben Tasten über VICE ein und lesen den emulierten Bildschirm.
Sie verändern keine Wirtschaftswerte oder Jahreszahlen, um den Ablauf abzukürzen.
Die Testpartie bestätigt die vollständige Bedienbarkeit, nicht die Stärke einer
menschlichen Strategie oder die gewünschte Spieldauer.

## Laufzeit und Ressourcen

- Schlechtester gemessener sim65-Wert der Kampagnen: **3.734.667 CPU-Zyklen**
  für drei KI-Entscheidungen plus Jahresauswertung, rechnerisch etwa **3,79 s**
  bei PAL-Takt. Der Simulator bildet dabei keine VIC-II-Busbelegung nach.
- Gesonderte Messung im tatsächlichen PAL-VICE **ohne Warp**:
  **3,575 s**, einschließlich Monitor- und Berichtsanzeige-Aufwand.
  Das ist eine konkrete gemessene
  Jahresrunde; die umfassendere Stichprobe stammt aus sim65.
- Statisches Speicherende: **$9AFF**. Abstand zur Stackobergrenze $D000:
  **13.569 Bytes**; mindestens 4 KB werden vom Build verlangt.
- Das Programm belegt **144 Diskettenblöcke**. Das Auslieferungsimage besitzt
  **520 freie Blöcke**; sechs Spielstandhälften benötigen jeweils einen Datenblock.
- D64-Größe: **174.848 Bytes**.

## Auslieferungsstand und Grenzen

- [D64](../dist/KaiserIII.d64), [Startdatei](../Kaiser%20III%20starten.cmd), [Anleitung](../README.md).
- Der Build erzeugt die PRG-Datei unter `dist/kaiser3.prg` und protokolliert die Prüfsummen unter `build/artifacts.txt`.
- Keine Flash-, Hardware- oder Messarbeiten an einem realen C64 durchgeführt.
- Die Zielspieldauer von 45–60 Minuten und langfristiger Spielspaß bleiben
  Gegenstand menschlicher Spieltests. Es handelt sich um eine spielbare erste
  Vollversion mit automatisiert geprüfter Anfangsbalance.
