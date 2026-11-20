# Die neue Hanse-Seekarte

Stand: 11.09.2026.

Die [Vorlage im Projektordner](../Haupthandelsroute_Hanse.png) ist die ursprüngliche gemeinfreie Karte „Haupthandelsroute Hanse“ von Flo Beck aus dem Jahr 2006. Sie wurde per Bildgenerierung als helle, leicht gealterte Seekarte neu gestaltet. Die [fertige Kartengrafik](../Hanse.WinForms/Assets/hanse-seekarte.png) ist als Ressource im Spiel eingebettet. [Vorlage und Rechtehinweis auf Wikimedia Commons](https://commons.wikimedia.org/wiki/File:Haupthandelsroute_Hanse.png)

Die dunklen Routenbalken, der schwarze Außenrand und die festen Beschriftungen sind entfernt. Die Grafik zeigt dezente Papierstruktur, sepiafarbene Küsten und blasses blaugrünes Meer. Ihr Seitenverhältnis bleibt beim Vergrößern erhalten; freie Flächen erhalten einen hellen Pergamentton.

[HanseMap.cs](../Hanse.WinForms/HanseMap.cs) zeichnet die acht Spielhäfen, Kontorstufen, Auswahlringe und Handelswege über den Hintergrund. Die Häfen wurden an die neue Karte angepasst; Stockholm ergänzt die Vorlage. Hafenpunkte und Namen sind anklickbar. Hamburg und Lübeck haben versetzte Beschriftungen. Aktive Wege verwenden dünne Linien mit Zwischenpunkten um Dänemark, statt breite Flächen über der Karte zu verdecken. Die Routen bleiben schematisch und sind keine Navigationsdaten.

![Neue Karte im Spiel bei 1024 × 700](images/seekarte-1024.png)

![Aktive Handelsfahrt auf der Seekarte](images/seekarte-fahrten.png)

## Prüfung

- Vollständiger Build in beiden Ausgabeordnern: jeweils 0 Warnungen, 0 Fehler.
- WinForms-Smoke-Test erfolgreich.
- Alle acht Hafenpunkte waren in der großen Ansicht und bei 1024 × 700 sichtbar und per Mausklick auswählbar.
- Der bestehende Durchlauf erreicht weiterhin beide Verwalter, automatische Fahrten und Verkauf; die kleine und große Kartenansicht wurden visuell geprüft.
- Wirtschaftsregeln und Spielstandformat wurden nicht verändert. Hohe DPI-Skalierungen wurden nicht gesondert geprüft.
