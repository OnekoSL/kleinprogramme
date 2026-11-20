# Spieldaten und Balancing

Alle JSON-Dateien werden neben Engine-Clients und Tests in den Ausgabeordner `data` kopiert. Der Loader verwendet zuerst diesen Ausgabeordner. Nach Änderungen an den Quelldaten das Projekt neu bauen, damit die Ausgabe aktualisiert wird.

| Datei | Tatsächlich verwendeter Inhalt |
|---|---|
| spielstart.json | Startmonat, Bargeld, Rang, Startkontore und Startschiffe einschließlich Ladungskapazität |
| kalender.json | Startjahr/-monat, Zuordnung der Jahreszeiten, saisonale Sturm- und Warenfaktoren |
| konstanten.json | Salzpreis, Minus-Toleranz und Sturm-/Piratenverluste |
| ausbau.json | Kontorstufen, Lagerkapazitäten, Hafenrabatte, Personal, Geldreserve, Schiffstypen und Marktmodell |
| waren.json | Sieben Grundwaren, sieben Manufakturwaren und deren Basispreise |
| staedte.json | Ziele, Grundwarenausbeuten, Manufakturname/-ware/-ausbeute, Kontorpreise, Fahrtkosten und Ereignisrisiken |
| ausruestung.json | Geschützstufen, Kosten und Piratenabwehr |

Ein neues Spiel liest `spielstart.json`. Startkapital und Startflotte sind nicht zusätzlich in `NeuesSpiel` festgeschrieben. Neue Schiffe beziehen ihre Kapazität dagegen aus ihrem Typ in `ausbau.json`.

Die ungenutzten alten Angaben zu Handelsspanne, Salzwiederverkauf und Totalverlust wurden entfernt. Schiffs- und Geschützrestwerte werden einheitlich als Hälfte des Kaufpreises abgeleitet; sie haben keinen zweiten unabhängigen Preisparameter. Bei einem Reiseereignis entscheidet `anteil_sturm`; der verbleibende Anteil entfällt auf Piraten.

Neue Ausbauwerte verwenden die gleichnamigen C#-Felder (z. B. `HeimatKosten`). Die ursprünglichen Datendateien behalten ihre bestehenden Namen mit Unterstrichen. Spielstände werden unabhängig davon mit Versionskennung und den Feldnamen der Zustandsmodelle gespeichert.

Kapazitäten, positive Preise, Stufen, Wertebereiche und Stadt-/Warenreferenzen werden beim Laden geprüft. Die aktuelle Runde und Spielstände werden zusätzlich vor Übernahme validiert.

Die Manufakturen stehen im Feld `manufaktur` der Auslandshäfen. `ausbeute_pro_100_salz` darin ist die fertige Rückmenge pro 100 Salz. Eine neue Rezeptkette oder weitere Verarbeitungskosten gibt es nicht. `fisch` bleibt aus Kompatibilitätsgründen Stockfisch; `rohfisch` ist die neue Grundware Fisch. Details: [Manufakturen](../docs/13-manufakturen.md).

Regeln und konkrete Zahlen: [Spielanleitung](../docs/11-handelshaus.md). Die Texte [09 – Startdaten](../docs/09-startdaten.md) und ältere Tabellen sind historische Entwürfe; insbesondere feste Verkaufserlöse sind durch Marktsättigung überholt.


## Jahreszeitwerte

Start: März 1400. `Warenfaktoren` regelt das Angebot je Ware, `Preisfaktoren` den Preisaufschlag. Ohne Eintrag gilt Faktor 1. Grund- und Manufakturware werden unabhängig betrachtet. Reichliches Angebot: 1,25, bei Fisch/Stockfisch im Winter 1,15. Sommerknappheit: Felle 0,75; Fisch/Stockfisch 0,85. Teure Saison: Preisfaktor 1,25. Die [Warenmatrix](../docs/15-waren-saison-lager.md) nennt alle Jahreszeiten.

Die Rückmenge wird einmal gerundet und auf die Schiffskapazität begrenzt. Verkaufspreise werden erst nach Multiplikation von Basispreis, Saison und Sättigung gerundet. Lagerbewertung und automatische Regeln verwenden dieselbe Berechnung.

`waren.json` enthält zusätzlich `verderblich`, `frische_monate` und `verderb_anteil`: Fisch 1/0,25, Malz/Getreide/Mehl/Felle 3/0,10. Haltbare Waren verwenden false/0/0. Verderb wird pro Ware, Kontor und Eingangsmonat aufgerundet. Die Kennung `pelze` bleibt als Felle erhalten. Spielstandversion 5 speichert die Lagerposten; ihre Summen müssen den verderblichen Beständen entsprechen.

Sturmfaktoren: Frühling 1, Sommer 0,6, Herbst 1,75, Winter 1,5. Der Basis-Piratenanteil bleibt unverändert; nur die Sturmwahrscheinlichkeit wird multipliziert und bei Bedarf auf den verbleibenden Wahrscheinlichkeitsraum begrenzt. Die resultierende Ereigniswahrscheinlichkeit und der bedingte Sturmanteil werden bei Abfahrt gespeichert. Monatsnamen sind reine Darstellung des gespeicherten Kalenderbeginns plus Fortschritt; der vorhandene Rundenzähler bleibt intern erhalten.
