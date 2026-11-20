> Historischer Designstand vom Juli 2026. Aktuelle Regeln und umgesetzter Umfang: [Hanse – Spielanleitung](11-handelshaus.md).

# 09 – Startdaten & Beispielrunde

Konkrete Startwerte für den MVP – bewusst gerundet und leicht nachrechenbar.
Alle Zahlen sind **Balancing-Platzhalter**: stimmig gewählt, aber jederzeit in
den JSON-Dateien unter [`../data/`](../data/) anpassbar.

## Globale Konstanten

| Größe | Wert |
|-------|------|
| Währung | Mark (Lübische Mark) |
| **Startkapital** | **10.000 Mark** |
| Salz – Kaufpreis (Lübeck) | 10 Mark / Einheit |
| Salz – Rückkaufpreis (Lübeck) | 8 Mark / Einheit |
| Schiff – Ladung | 100 Einheiten |
| Schiff – Kaufpreis | 4.000 Mark |
| Schiff – Verkaufspreis | 2.000 Mark |
| Kontor – Kapazität | 1.000 Einheiten / Ware |
| Handelsspanne (Lübeck) | 10 % |
| Überziehungs-Toleranz | 2 Runden (3. Minus-Runde in Folge = Bankrott) |

## Waren

Jede Ware hat einen **Verkaufs-Basispreis in Lübeck**. Das ist der Preis bei
normalem Lagerbestand; große Verkaufsmengen drücken ihn (Preismodell, [02](02-wirtschaft.md)).

| Ware | Verkaufspreis Lübeck (Basis) | Herkunft |
|------|------------------------------|----------|
| Bier | 14 | Hamburg |
| Getreide | 18 | Danzig |
| Eisen | 20 | Stockholm |
| Fisch (Stockfisch) | 26 | Bergen |
| Tuch | 30 | Brügge |
| Wachs | 40 | Riga |
| Pelze | 58 | Nowgorod |

> **Salz** ist keine Verkaufsware, sondern das **Tauschmittel** – man kauft es in
> Lübeck und tauscht es in den Zielstädten gegen die obigen Waren.

## Städte

Alle Distanzen ab **Lübeck**. Die Fahrt dauert immer eine Runde; die Distanz
regelt **Ausbeute, Fahrtkosten, Kontor-Baukosten und Risiko**.

| Stadt | Distanz | Tauschware | Ausbeute je 100 Salz | Fahrtkosten | Kontor-Baukosten | Ereignisrisiko |
|-------|:------:|-----------|:--------------------:|:-----------:|:----------------:|:--------------:|
| **Lübeck** | 0 | — (Heimatmarkt) | — | — | Startbesitz | — |
| Hamburg | 1 | Bier | 100 | 100 | 2.000 | 4 % |
| Danzig | 2 | Getreide | 95 | 200 | 3.000 | 7 % |
| Stockholm | 2 | Eisen | 90 | 200 | 3.000 | 8 % |
| Bergen | 3 | Fisch | 85 | 300 | 4.500 | 11 % |
| Brügge | 3 | Tuch | 80 | 300 | 4.500 | 11 % |
| Riga | 4 | Wachs | 75 | 400 | 6.000 | 15 % |
| **Nowgorod** | 5 | Pelze | 70 | 500 | 8.000 | 19 % |

**Tauschverhältnis:** 100 Einheiten Salz ergeben die in „Ausbeute" genannte
Menge lokaler Ware. Nah = viel Ware, aber billig; fern = weniger Ware, dafür
sehr wertvoll.

## Ertrag je voller Fahrt (100 Salz, Basispreise, ohne Ereignis)

`Ertrag = Ausbeute × Verkaufspreis − (Salz 1.000 + Fahrtkosten)`

| Ziel | Erlös in Lübeck | − Salz | − Fahrt | **Reingewinn** |
|------|:---------------:|:------:|:-------:|:--------------:|
| Hamburg | 100 × 14 = 1.400 | 1.000 | 100 | **+300** |
| Danzig | 95 × 18 = 1.710 | 1.000 | 200 | **+510** |
| Stockholm | 90 × 20 = 1.800 | 1.000 | 200 | **+600** |
| Bergen | 85 × 26 = 2.210 | 1.000 | 300 | **+910** |
| Brügge | 80 × 30 = 2.400 | 1.000 | 300 | **+1.100** |
| Riga | 75 × 40 = 3.000 | 1.000 | 400 | **+1.600** |
| Nowgorod | 70 × 58 = 4.060 | 1.000 | 500 | **+2.560** |

> Sauberer Gradient: **nah = sicher, aber mager; fern = fett, aber riskant.**
> Das Ereignisrisiko (rechte Spalte oben) frisst bei fernen Zielen einen Teil
> des Gewinns wieder auf – dagegen helfen **Geschütze**.

## Schiffe & Ausrüstung

MVP: alle Schiffe gleich (Ladung 100). Zusatzschutz über Geschütze.

| Ausrüstung | Kosten | Verkauf | Wirkung |
|------------|:------:|:-------:|---------|
| Geschütze Stufe 1 | 1.500 | 750 | senkt den Piraten-Anteil des Risikos um ⅓ |
| Geschütze Stufe 2 | +1.500 | 750 | senkt ihn um ⅔ |
| Geschütze Stufe 3 | +1.500 | 750 | senkt ihn nahezu vollständig |

**Ereignis-Aufschlüsselung** (bei ausgelöstem Ereignis):
- ~60 % **Sturm** – Verlust von 30 % der Ladung (Geschütze helfen nicht).
- ~40 % **Piraten** – Verlust von 60 % der Ladung; Wahrscheinlichkeit/Schaden
  durch Geschütze reduziert. Totalverlust nur bei fernsten Zielen und selten.

## Startzustand

| | |
|---|---|
| Geld | 10.000 Mark |
| Kontore | Lübeck |
| Schiffe | 3 (alle in Lübeck, leer) |
| Rang | Krämer |
| Minus-Zähler | 0 |

Da anfangs nur das Lübecker Kontor existiert, ist der **erste Zug**: ein
Auslands-Kontor bauen, Salz kaufen, Schiffe aussenden.

---

## Beispielrunde – der solide Einstieg

**Start:** Geld 10.000 · Schiffe s1, s2, s3 in Lübeck · Kontor: Lübeck.

### Runde 1 – Planen & Aussenden
| Aktion | Kosten | Geld danach |
|--------|-------:|------------:|
| Kontor in **Bergen** bauen | −4.500 | 5.500 |
| 2 × 100 Salz kaufen | −2.000 | 3.500 |
| s1 + s2 nach Bergen (Fahrt 2 × 300) | −600 | **2.900** |

s3 bleibt im Hafen (noch kein zweites Auslands-Kontor). Runde beenden – Geld
**+2.900**, Minus-Zähler 0. s1 und s2 laufen aus.

### Runde 2 – Rückkehr & Abrechnung
- **s1** kehrt heil zurück: 100 Salz → **85 Fisch**.
- **s2** gerät in einen **Sturm** (−30 %): 85 → **≈ 60 Fisch**.
- Lübecker Kontor: **145 Fisch** eingelagert (< 1.000, kein Verfall).

**Planen & Aussenden:**
| Aktion | Betrag | Geld danach |
|--------|-------:|------------:|
| 145 Fisch verkaufen (× 26) | +3.770 | 6.670 |
| 2 × 100 Salz + Fahrt nach Bergen | −2.600 | **4.070** |

### Ergebnis
Nach einem vollen Zyklus: Geld 6.670 → 4.070 (Schiffe wieder unterwegs), **plus
ein bleibendes Bergen-Kontor** (Wert 4.500). Ab jetzt wirft die Bergen-Route mit
2 Schiffen **≈ +1.820 pro Runde** ab (2 × 910, abzüglich gelegentlicher
Ereignisse). Das Vermögen wächst stetig; mit dem Gewinn lassen sich weitere
Kontore (fernere, lukrativere Städte) und Schiffe finanzieren.

---

## Beispiel – der riskante Sprung (Überziehung)

Zeigt die Bankrott-Regel in Aktion.

### Runde 1 – all-in auf Nowgorod
| Aktion | Kosten | Geld danach |
|--------|-------:|------------:|
| Kontor in **Nowgorod** bauen | −8.000 | 2.000 |
| 3 × 100 Salz kaufen | −3.000 | −1.000 |
| s1 + s2 + s3 nach Nowgorod (Fahrt 3 × 500) | −1.500 | **−2.500** |

Rundenende: Geld **−2.500** → **Minus-Zähler 1** (erlaubt, Toleranz bis 2).

### Runde 2 – die Ernte
- 3 Schiffe bringen je ~70 Pelze; einer wird von **Piraten** erleichtert.
  Angenommen gesamt **≈ 190 Pelze**.
- Verkauf: 190 × 58 = **+11.020** → Geld −2.500 + 11.020 = **+8.520**.

Geld wieder positiv → **Minus-Zähler zurück auf 0**. Der Coup ist geglückt und
hat in zwei Runden ein Vermögen aufgebaut – **aber**: Hätten zwei der drei
Schiffe ihre Ladung verloren, wäre der Erlös zu klein geblieben, das Konto
länger im Minus, und ab der 3. Minus-Runde drohte der **Bankrott**. Genau diese
Abwägung macht Geschütze und den vorsichtigen Ausbau attraktiv.

