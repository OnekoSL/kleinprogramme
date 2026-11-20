# Wurzel & Wunder

Ein kleines Fantasy-Aufbauspiel für den lokalen PC. Natur und Magie müssen im Gleichgewicht bleiben, während das Dorf wächst.

## Starten

Unter Windows **Start Fantasy.cmd** doppelklicken. Alternativ **index.html** direkt in einem aktuellen Browser öffnen. Kein Server, keine Installation, keine Internetverbindung und keine externen Ressourcen erforderlich.

## Spielen

Gebäude auswählen und auf ein freies Feld klicken. Alle acht Sekunden vergeht ein Tag, solange die Seite sichtbar und keine Spielhilfe geöffnet ist. Mit **Pause** und **Nächster Tag** kann man in Ruhe selbst weiterspielen. „Kräfte ausgleichen“ lässt einen Tag vergehen und gibt danach der schwächeren Kraft 12 Punkte; bei Gleichstand erhält Natur den Bonus.

| Gebäude | Material | Sofort beim Bau | Jeden Tag |
| --- | ---: | --- | --- |
| Waldhäuschen | 25 | −4 Natur, −4 Magie | +4 Material, −1 Natur, −1 Magie |
| Lebenshain | 20 | +12 Natur | +3 Natur |
| Kristallturm | 20 | +12 Magie | +3 Magie |
| Quellenschrein | 35 | +5 Natur, +5 Magie | +1 Natur, +1 Magie |

Grundproduktion: 8 Material pro Tag. Kräfte bleiben zwischen 0 und 100. Bei mehr als 25 Punkten Unterschied verliert die schwächere Kraft nach der Tagesproduktion und dem Wetter zusätzlich 5 Punkte. Liegt eine Kraft am Tagesbeginn unter 15, produziert jedes Haus an diesem Tag nur 1 Material. Alle fünf Tage gibt es Regen (+6 Natur), Sternenstaub (+6 Magie) oder Wind (−4 zu beiden Kräften).

**Ziel:** mindestens acht Häuser; beide Kräfte mindestens 30; höchstens 15 Punkte Unterschied. Diese Bedingungen müssen drei aufeinanderfolgende Tagesenden erfüllen. Bauen und Ausgleichen unterbrechen die Serie. Nach dem Sieg kann man weiterbauen. Es gibt keine endgültige Niederlage; die kostenlose Ausgleichsaktion und die Grundproduktion erlauben Erholung.

**Tastatur:** 1–4 wählen Gebäude. Mit Tab zur Dorfkarte wechseln, mit Pfeiltasten ein Feld auswählen und mit Enter bauen. Leertaste pausiert, wenn Karte oder Seitenhintergrund fokussiert sind. Escape hebt die Gebäudeauswahl auf.

## Speichern

Das Spiel speichert nach jeder Aktion automatisch im lokalen Browserspeicher. Das gilt für diesen Browser und dieses Browserprofil; privates Browsen oder das Löschen von Browserdaten kann den Fortschritt entfernen. Falls der Speicher gesperrt ist, wird das im Fußbereich angezeigt. Bei direkt geöffneten lokalen Dateien kann das Speicherverhalten browserabhängig sein. „Neues Dorf“ ersetzt nach Rückfrage den bisherigen Spielstand.

## Prüfen

Mit installiertem Node.js im Spielordner: `node --test game.test.js app.test.js`. Die Tests prüfen Baukosten, ungültige Bauplätze, Tagesproduktion, Balancefolgen, Erholung, Sieg, einen vollständigen Aufbau über legale Aktionen und Spielstandprüfung. Zusätzliche Tests führen das Oberflächenskript mit simulierten DOM- und Canvas-Schnittstellen aus und prüfen Tastaturbau, Speicherung, Pause, unsichtbare Seite, Spielhilfe, Sieganzeige und gesperrten Speicher. Sie ersetzen keine visuelle Browserprüfung.
