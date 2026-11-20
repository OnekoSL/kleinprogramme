> Historischer Designstand vom Juli 2026. Aktuelle Regeln und umgesetzter Umfang: [Hanse – Spielanleitung](11-handelshaus.md).

# 02 – Wirtschaft & Waren

Das Herz der Simulation. Hier entscheidet sich, ob sich Handel „echt“ anfühlt.

## Das Handelsmodell: Salz gegen Ware

Der Kreislauf beruht auf dem historischen Lübecker Exportgut **Salz**
(aus Lüneburg):

1. In Lübeck **Salz kaufen** (kostet Geld).
2. Salz mit einem Schiff (100 Einheiten) zu einer Stadt bringen, **in der der
   Spieler ein Kontor besitzt**.
3. Dort wird das **Salz gegen die lokale Ware getauscht** – jede Stadt bietet
   ihre eigene Spezialität (Pelze in Novgorod, Fisch in Bergen, Tuch in Brügge …).
4. Das Schiff bringt die eingetauschte Ware zurück ins **Lübecker Kontor**.
5. Dort wird sie gegen **Geld verkauft** – der Gewinn finanziert mehr Salz,
   Schiffe und **neue Kontore**.

**Kontore sind die Eintrittskarte:** Handel ist nur in Städten möglich, in denen
der Spieler ein Kontor gebaut hat. Neue Kontore erschließen neue – meist fernere
und wertvollere – Märkte.

**Salz** ist damit keine gewöhnliche Handelsware, sondern das **universelle
Tauschmittel** des Spiels.

## Warenkatalog

Vorschlag für den Start – ein überschaubares, thematisch passendes Sortiment.
Jede Ware hat ein **Normalpreis-Niveau**, eine **Volatilität** (wie stark der
Preis schwankt) und typische **Erzeuger-/Verbraucherregionen**.

| Ware | Charakter | Günstig in (Erzeuger) | Teuer in (Bedarf) |
|------|-----------|-----------------------|-------------------|
| Getreide | Grundnahrung, saisonal | Danzig, Reval, Riga | Bergen, Brügge |
| Salz | Haltbarmachung, stabil | Lüneburg (via Lübeck), Brügge | Ostseeraum, Bergen |
| Fisch (Hering) | Verderblich, saisonal | Bergen, Schonen, Stockholm | Binnen-/Südstädte |
| Tuch / Tuchwaren | Fertigware, hochwertig | Brügge, London, Hamburg | Novgorod, Osten |
| Bier | Konsumgut | Hamburg, Bremen | überall Bedarf |
| Pelze | Luxus, hoher Wert | Novgorod, Reval, Riga | Brügge, London |
| Wachs | Kirche/Kerzen, wertvoll | Novgorod, Riga | Westen |
| Holz / Bauholz | Massengut | Danzig, Riga, Stockholm | Brügge, Niederlande |
| Honig | Konsum/Met | Osten (Novgorod, Riga) | Westen |
| Wein | Luxus, Import | Brügge, Köln (via Westen) | Ostseeraum, Bergen |
| Eisen / Erz | Rohstoff | Stockholm (Schweden) | überall Bedarf |

**Prinzip:** Der Westen (Brügge, London) liefert Fertigwaren & Wein, der Osten
(Novgorod, Riga) Rohstoffe, Pelze & Wachs. Lübeck sitzt als Drehkreuz in der
Mitte und ist der **Verkaufsmarkt** des Spielers: Waren werden von den
Zielstädten geholt und in Lübeck zu Geld gemacht.

**Entfernung = Wert:** Die wertvollsten Waren liegen in den **fernen** Städten
(London, Novgorod). Sie einzuholen kostet mehr Fahrt und Risiko – lohnt sich
aber durch die höhere Marge in Lübeck. (Siehe [03 – Städte](03-staedte.md).)

**Entschieden:** Waren sind **nicht verderblich** – keine Lagerkosten durch
Verderb. Der Spieler kann Bestände also risikolos halten und auf gute
Verkaufspreise warten.

## Preismodell

Im Salz-Tausch-Modell gibt es **zwei Stellschrauben**, die das gleiche
Angebot/Nachfrage-Prinzip nutzen:

1. **Verkaufspreis in Lübeck** – wie viel Geld die zurückgebrachten Waren beim
   Verkauf bringen. Große Mengen drücken den Preis (der Lübecker Markt sättigt).
2. **Tauschverhältnis am Zielhafen** – wie viel lokale Ware der Spieler für seine
   gelieferte Salzmenge bekommt. Fernere/wertvollere Waren = ungünstigeres
   Verhältnis pro Einheit, aber höherer Endwert in Lübeck.

Beides folgt demselben Modell unten. „Kaufen/Verkaufen“ meint dabei je nach
Kontext den Lübecker Geldverkauf bzw. den Salz-Tausch.

Ziel: nachvollziehbar, kein reiner Zufall. Ein **Angebot/Nachfrage-Modell**
pro Stadt & Ware.

Jede Stadt hält für jede Ware:

- `basis` – langfristiges Normalpreis-Niveau (stadtspezifisch)
- `bestand` – aktuell verfügbare Menge (Vorrat)
- `bedarf` – wie viel die Stadt normalerweise aufnimmt

Der **aktuelle Preis** ergibt sich aus dem Verhältnis Bestand ↔ Bedarf:

```
preis = basis * f(bedarf / bestand)
```

- Viel Bestand, wenig Bedarf → Preis unter Normal (Erzeugerstadt → günstig kaufen).
- Wenig Bestand, viel Bedarf → Preis über Normal (Bedarfsstadt → teuer verkaufen).

### Spielereinfluss

- **Kauf** durch den Spieler senkt den `bestand` → Preis steigt (die nächste
  Einheit wird teurer). Große Käufe „fressen“ die Marge.
- **Verkauf** durch den Spieler erhöht den `bestand` → Verkaufspreis sinkt.

Das verhindert unendliches Skalieren mit einer einzigen Route und belohnt das
Verteilen des Handels auf mehrere Waren und Städte.

### Handelsspanne (Marge der Stadt)

```
kaufpreis   = preis * (1 + spanne)   ← was der Spieler zahlt
verkaufpreis = preis * (1 - spanne)   ← was der Spieler bekommt
```

`spanne` z. B. 5–15 %. Ohne Preisunterschied zwischen Städten ist reines
Hin-und-Her also ein Verlustgeschäft – man muss echte Preisgefälle finden.

### Regeneration & Drift

Pro Zug bewegt sich `bestand` jeder Stadt langsam zurück zum Normalwert
(Nachschub/Verbrauch). So heilen vom Spieler verursachte Preisverzerrungen
über einige Züge – der Markt „vergisst“ Großkäufe allmählich.

### Jahreszeit & Zufall

- **Saison-Modifikator** je Ware (Getreide billig nach der Ernte im Herbst,
  Fisch billig zur Fangsaison usw.).
- Kleine **Zufallsschwankung** pro Runde (± wenige Prozent), damit der Markt
  nicht mechanisch wirkt.
- Große **Ereignisse** (Missernte, Krieg) sind gesondert behandelt in
  [05 – Ereignisse](05-ereignisse.md).

## Beispiel-Rechnung (illustrativ)

> Getreide in Danzig: `basis` 100, viel Bestand → Preis 80.
> Kaufpreis = 80 × 1,1 = **88 Mark/Einheit**.
> In Bergen: `basis` 120, wenig Bestand → Preis 150.
> Verkaufspreis = 150 × 0,9 = **135 Mark/Einheit**.
> Rohgewinn ≈ 47 Mark/Einheit – abzüglich Fahrtkosten (∝ Distanz) und Risiko.

Konkrete Zahlen sind Platzhalter und werden im Balancing festgelegt.

