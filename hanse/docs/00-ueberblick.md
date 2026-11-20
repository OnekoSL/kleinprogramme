> Historischer Designstand vom Juli 2026. Aktuelle Regeln und umgesetzter Umfang: [Hanse – Spielanleitung](11-handelshaus.md).

# 00 – Überblick

## Vision

*Hanse* ist eine rundenbasierte Wirtschaftssimulation. Der Spieler ist ein
Kaufmann mit Kontor in **Lübeck**, der Herzstadt der Hanse. Von hier aus
handelt er mit Waren über die Ost- und Nordsee, baut seine Flotte aus und
steigt vom kleinen Krämer zum angesehenen Patrizier auf.

Vorbild ist der C64-Klassiker: überschaubare Regeln, aber genug Tiefe, dass
sich vorausschauendes Handeln lohnt. Kein Echtzeit-Stress – man denkt in
Zügen, nicht in Millisekunden.

## Spielgefühl

- **Ruhig und überlegt.** Der Spieler plant Handelsrouten, beobachtet Preise
  und wägt Risiken ab.
- **Nachvollziehbar.** Preise bewegen sich nach klaren Regeln (Angebot &
  Nachfrage), nicht nach undurchschaubarem Zufall.
- **Spannung durch Risiko.** Jede Seereise kann durch Sturm oder Piraten
  scheitern – Versicherung, Route und Schiffswahl sind echte Entscheidungen.
- **Belohnung durch Wachstum.** Sichtbarer Fortschritt: mehr Geld, größere
  Schiffe, mehr Lager, höherer Rang.

## Die Kernschleife

Der Spieler bleibt in **Lübeck** und steuert von dort seine Schiffe. Jede
Runde ist **ein Monat**. Schiffe, die man aussendet, kehren **am Anfang der
nächsten Runde** wieder nach Lübeck zurück.

```
   RUNDE N — im Kontor zu Lübeck:
   1. Markt & Nachrichten ansehen
   2. Je Schiff: Zielstadt wählen, Auftrag + Schutz
      (z. B. Geschütze) bezahlen  →  Fahrtkosten ∝ Entfernung
   3. Schiffe AUSLAUFEN lassen und Runde beenden
        │
        ▼   (ein Monat vergeht)
   RUNDE N+1 — die Schiffe laufen wieder in Lübeck ein:
   4. Ereignisse werden aufgelöst
      (fernere Ziele = mehr Risiko, aber wertvollere Waren)
   5. Zurückgebrachte Waren in Lübeck VERKAUFEN → Gewinn
        │
        └──────────────►  weiter mit Schritt 1
```

**Der zentrale Regler ist die Entfernung:** Ferne Städte liefern die
wertvolleren Waren – kosten aber mehr Fahrt und bergen mehr Risiko. Ziel jeder
Runde: mit **Gewinn** zurückkehren und das Vermögen mehren.

## Abgrenzung – was ist es NICHT

Um den Umfang klein zu halten, verzichtet die erste Version bewusst auf:

- Militär / Seeschlachten als eigenes Spielsystem (Piraten nur als Ereignis)
- Städtebau / Produktionsketten in eigener Stadt
- Mehrspieler / KI-Konkurrenten (evtl. später)
- Diplomatie und Politik im Detail

Diese Punkte sind als mögliche Erweiterungen notiert, nicht als Teil des MVP.

## Zielgruppe & Plattform

- Einzelspieler, lokal auf dem eigenen Windows-Rechner lauffähig.
- Kein Server, keine Installation komplexer Abhängigkeiten (Ziel).
- Technologie: **C# / .NET** (entschieden) – siehe [07 – Technik](07-technik.md).

