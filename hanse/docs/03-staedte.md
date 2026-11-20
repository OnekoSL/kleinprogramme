> Historischer Designstand vom Juli 2026. Aktuelle Regeln und umgesetzter Umfang: [Hanse – Spielanleitung](11-handelshaus.md).

# 03 – Städte & Karte

## Lübeck – die Basis

Lübeck ist der Heimathafen des Spielers: „Königin der Hanse“. Hier steht das
Kontor, hier beginnt und endet in der Regel jede Handelsreise. Nur in Lübeck
(im MVP) kann der Spieler **Schiffe und Lager kaufen/aufrüsten**.

Lübeck ist zudem das Tor zum **Salz aus Lüneburg** – der klassischen
Grundlage des Hansehandels.

## Handelsstädte (Vorschlag)

Ein kompaktes, aber charakteristisches Netz. Grob von West nach Ost:

| Stadt | Region | Profil (liefert → braucht) |
|-------|--------|-----------------------------|
| **Brügge** | Flandern (West) | Tuch, Wein → Pelze, Wachs, Rohstoffe |
| **London** | England (West) | Tuch, Wolle → Pelze, Wein, Wachs |
| **Hamburg** | Nordsee | Bier → Getreide, Pelze |
| **Bremen** | Nordsee | Bier, Tuch → Getreide, Fisch |
| **Lübeck** | Ostsee (Basis) | Salz (Lüneburg), Drehkreuz → alles |
| **Bergen** | Norwegen | Fisch (Stockfisch) → Getreide, Salz, Bier |
| **Kopenhagen / Schonen** | Sund | Hering → Tuch, Salz |
| **Stockholm** | Schweden | Eisen, Holz → Salz, Tuch, Getreide |
| **Visby (Gotland)** | Ostsee-Mitte | Umschlag → gemischt |
| **Danzig** | Preußen | Getreide, Holz → Tuch, Wein, Salz |
| **Riga / Reval** | Livland | Pelze, Wachs, Getreide → Tuch, Salz |
| **Novgorod** | Russland (Ost) | Pelze, Wachs, Honig → Tuch, Salz, Wein |

**Offene Frage:** Wie viele Städte im MVP? Vorschlag: mit **6–8** starten
(z. B. Lübeck, Hamburg, Brügge, Bergen, Danzig, Riga, Novgorod) und später
erweitern. (→ [08](08-offene-fragen.md))

## Distanzen ab Lübeck

Es gibt nur **eine Distanz pro Stadt: die Entfernung von Lübeck** (Nabe). Alle
Fahrten sind Rundreisen ab/nach Lübeck und dauern **je eine Runde** – die
Distanz regelt nicht die Zeit, sondern **Kosten, Risiko, Warenmenge und
Warenwert**.

```
                 Bergen
                   |
   London --- Brügge --- Hamburg --- LÜBECK --- Visby --- Riga --- Novgorod
                                       |            |
                                   Kopenhagen    Danzig
                                       |
                                   Stockholm
```

Distanzstufen ab Lübeck (Platzhalter, konkrete Werte im Balancing):

| Stufe | Städte | Charakter |
|-------|--------|-----------|
| **Nah** | Hamburg, Kopenhagen, Visby, Danzig | billig & sicher, aber geringe Marge |
| **Mittel** | Brügge, Bergen, Stockholm, Riga | ausgewogen |
| **Fern** | London, Novgorod | teuer & riskant – **die wertvollsten Waren** |

**Leitprinzip:** *Je weiter, desto wertvoller die Ware* – aber desto höher auch
Fahrtkosten und Ereignisrisiko. Die Distanzwerte je Stadt liegen als Datentabelle
vor (siehe Datenmodell in [07 – Technik](07-technik.md)) und speisen die Formeln
für Kosten/Risiko/Menge (siehe [04 – Schiffe](04-schiffe.md)).

## Kontore – Voraussetzung für Handel

In einer Stadt kann der Spieler nur handeln (Salz gegen lokale Ware tauschen),
wenn er dort ein **Kontor** besitzt. Kontore müssen **gebaut/gekauft** werden.

- **Start:** ein Kontor in **Lübeck** (Heimatmarkt: hier wird verkauft und Salz
  gekauft). Startkapital reicht zusätzlich für **ein weiteres Kontor**.
- **Bau eines Kontors** kostet Geld (Vorschlag: fernere/wertvollere Städte
  teurer – zu balancieren).
- **Kapazität je Kontor: 1000 Einheiten pro Ware.** Überschuss aus einer
  Lieferung verfällt am Rundenende (vorher noch verkaufbar) – siehe
  [01 – Spielmechanik](01-spielmechanik.md).
- **Jede Stadt bietet eine typische Tauschware** (ihre Spezialität), die der
  Spieler dort gegen Salz erhält – siehe Profil-Tabelle oben.

So wird der **Kontor-Ausbau** zum roten Faden des Fortschritts: erst nahe,
sichere Märkte, dann Schritt für Schritt die fernen, lukrativen erschließen.

## Stadt-Eigenschaften (Datenfelder)

Pro Stadt speichern wir u. a.:

- Name, Region, `distanz` (ab Lübeck)
- **`tauschware`** – welche lokale Ware es hier gegen Salz gibt
- Pro Ware: `basis`-Preis, `bestand`, `bedarf` (fürs Preis-/Tauschmodell)
- **`kontor_baukosten`** – Preis, hier ein Kontor zu errichten
- `hat_kontor` – besitzt der Spieler hier bereits ein Kontor?
- Optional später: Ansehen des Spielers, Kontor-Ausbaustufe

