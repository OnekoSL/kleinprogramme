# Kartengrundlage

Made with Natural Earth. Grundlage: [Natural Earth 1:50m Land](https://www.naturalearthdata.com/downloads/50m-physical-vectors/50m-land/), Landpolygone einschließlich größerer Inseln. Die Daten sind [Public Domain](https://www.naturalearthdata.com/about/terms-of-use/).

Das unveränderte Quellarchiv `ne_50m_land.zip` stammt von `https://naciscdn.org/naturalearth/50m/physical/ne_50m_land.zip`, abgerufen am 07.10.2026. SHA256:

```text
0b8e670cf80dce9cbebe2a193bc44ba5602758c22e1fa603980553646d7ff162
```

`tools/map.py` liest die Polygongeometrie mit der Python-Standardbibliothek und erzeugt `src/map.lua` bei jedem Build ohne Netzwerkzugriff. Vorher wird die Archivprüfsumme geprüft. Der Ausschnitt reicht von 0 bis 34,5 Grad östlicher Länge und 50,7 bis 64,5 Grad nördlicher Breite. Eine rechteckige Projektion bildet ihn auf 139 × 112 Pixel ab und nutzt die gesamte linke Inhaltshöhe zwischen Kopf- und Fußzeile. Kartenüberschrift und doppelter Hafenname entfallen; der Hafenname bleibt rechts in den Details. Die Achsen werden an den verfügbaren Platz angepasst; die Darstellung ist schematisch und keine Navigationskarte.

Landflächen und Küstenränder werden als horizontale Pixelspannen gespeichert. Sehr kleine Inseln und Buchten können bei dieser Auflösung entfallen. Die Hafenpunkte verwenden ungefähre Stadtkoordinaten, auf derselben Projektion wie die Küste. Brügge und Nowgorod liegen im Binnenland; Flüsse und historische Wasserwege sind noch nicht eingezeichnet. Eine historische Küstenrekonstruktion für 1400 ist nicht enthalten.

Kartengeometrie und Hafenanzeigepositionen gehören ausschließlich zur Oberfläche. Die ursprünglichen Spieldaten, deren Fingerabdruck und das Speicherformat bleiben unverändert. Die geraden Beispielverbindungen wurden entfernt, weil sie Küsten verdeckten und keine ausgearbeiteten Seewege darstellten.
