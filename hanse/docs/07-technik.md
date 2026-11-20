> Historischer Designstand vom Juli 2026. Aktuelle Regeln und umgesetzter Umfang: [Hanse – Spielanleitung](11-handelshaus.md).

# 07 – Technik

> **Entscheidung (2026-07-06): C# / .NET.** Native Windows-App.
> Offene Unterfrage: UI-Rahmen (Konsole / WinForms / WPF) – siehe unten.

## Anforderungen

- **Lokal lauffähig** auf Windows, ohne Server.
- Möglichst **wenig Installationsaufwand**.
- Rundenbasiert, keine Grafik-Engine nötig – Text/2D-Oberfläche genügt.
- Gut wart- und erweiterbar (Balancing-Daten leicht anpassbar).

## Gewählte Technologie: C# / .NET

Native Windows-App auf **.NET** (aktuelle LTS). Robust, gut wartbar, alle
Balancing-Daten als JSON daneben.

### Offene Unterfrage: UI-Rahmen

| Rahmen | Vorteile | Nachteile |
|--------|----------|-----------|
| **Konsole** (`Console`/Spectre.Console) | Schnellster MVP, Logik im Fokus, plattformunabh. | Schlichte Optik |
| **WinForms** | Einfache Tabellen/Buttons, klassisch, wenig Aufwand | Nur Windows, älterer Stil |
| **WPF** | Moderne, flexible UI (Datenbindung) | Etwas mehr Einarbeitung |

**Vorschlag für schlanken MVP:** mit einer **Konsolen-App** starten
(Spectre.Console für hübsche Tabellen/Menüs). Die Engine wird als eigenes
Projekt sauber getrennt, sodass später problemlos eine **WinForms-/WPF-**
Oberfläche auf dieselbe Engine gesetzt werden kann.

### Projektstruktur (Vorschlag)

```
Hanse.sln
├─ Hanse.Engine/      ← reine Spiellogik (kein UI), unit-testbar
│    Modelle, Preismodell, Zug-/Reiselogik, Speichern/Laden
├─ Hanse.Data/        ← Stammdaten als JSON (Städte, Waren, Schiffe, Distanzen)
└─ Hanse.Tests/       ← Unit-Tests für die Engine (Preismodell, Handel)
```

Eine spätere `Hanse.WinForms`/`Hanse.Wpf` referenziert einfach `Hanse.Engine`.

## Architektur (technologieunabhängig)

Klare Trennung von **Spiellogik** und **Oberfläche**:

```
┌────────────────────────────────────────────┐
│  UI (Anzeige & Eingabe)                     │
│   - Marktansicht, Hafen, Flotte, Nachrichten│
└───────────────┬────────────────────────────┘
                │ Aktionen (kaufen, reisen …)
                ▼
┌────────────────────────────────────────────┐
│  Spiellogik (Engine)                        │
│   - Preismodell   - Reise/Ereignisse        │
│   - Zugverwaltung - Regeln/Balancing        │
└───────────────┬────────────────────────────┘
                │ liest/schreibt
                ▼
┌────────────────────────────────────────────┐
│  Spielzustand (State) + Stammdaten          │
│   - Städte, Waren, Schiffe, Spieler         │
│   - Speichern/Laden (JSON)                   │
└────────────────────────────────────────────┘
```

Vorteil: Die Engine ist unabhängig testbar; die UI ist austauschbar.

## Datenmodell (Skizze)

Stammdaten (Balancing) und Spielzustand als einfache Strukturen, z. B. JSON:

```jsonc
// Globale Konstanten (Stammdaten)
{ "schiff_ladung": 100, "kontor_kapazitaet": 1000, "handelsspanne": 0.10 }

// Ware (Stammdaten)
{ "id": "pelze", "name": "Pelze", "basis": 300,
  "volatilitaet": 0.2, "verderblich": false }

// Stadt (Zustand + Stammdaten)
{ "id": "novgorod", "name": "Nowgorod", "region": "ost",
  "distanz": 4,                  // ab Lübeck – regelt Kosten/Risiko/Menge
  "tauschware": "pelze",         // was es hier gegen Salz gibt
  "kontor_baukosten": 8000,
  "markt": {                     // Angebot/Nachfrage (Preis- & Tauschmodell)
    "pelze": { "basis": 300, "bestand": 120, "bedarf": 200 }
  }
}

// Schiff (Zustand)
{ "id": "s1", "ladung_max": 100, "wehrhaftigkeit": 1,
  "ausruestung": { "geschuetze": 0 },
  "status": "luebeck",           // oder z.B. "reise:novgorod"
  "auftrag": null }              // { ziel, salz_menge }

// Kontor (Zustand) – Lager je Stadt, 1000/Ware
{ "stadt": "luebeck", "bestand": { "salz": 200, "pelze": 350 } }

// Spieler (Zustand)
{ "geld": 20000, "rang": "kraemer",
  "runden_im_minus": 0,          // 3 in Folge → Bankrott
  "schiffe": ["s1", "s2", "s3"],
  "kontore": ["luebeck"] }       // Handel nur in Städten dieser Liste
```

**Verfall-Regel:** Nach dem Einlagern einer Lieferung bleibt der Bestand einer
Ware über 1000 zunächst erhalten (in der Runde verkaufbar); beim Rundenende
wird er auf 1000 gekappt (Überschuss verfällt).

Balancing-Werte (Preise, Distanzen, Kontor-Baukosten, Wahrscheinlichkeiten,
Kapazitäten) liegen zentral in Datendateien – so lässt sich das Spielgefühl
anpassen, ohne Code zu ändern.

## Speichern & Laden

- Ein Spielstand = eine JSON-Datei.
- Web: Download/Upload der Datei oder Browser-`LocalStorage`.
- Menschenlesbar → leicht zu debuggen und zu inspizieren.

## Vorgehen / Meilensteine

1. **MVP-Kern:** 3 Schiffe, ~6 Städte, ~6 Waren, Salz-Tausch + Kontore,
   Verkauf in Lübeck, einfaches Preismodell, Kontor-Bau, Speichern/Laden.
   Spielbar von Anfang bis „reich“.
2. **Risiko:** Reise-Ereignisse (Sturm, Piraten) + Geschütze, Nachrichten.
3. **Tiefe:** Ränge, Jahreszeiten, Marktereignisse, größere Schiffstypen.
4. **Feinschliff:** Balancing, Versicherung, weitere Städte/Waren, UI-Politur.

