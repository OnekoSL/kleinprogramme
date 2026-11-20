> Historischer Designstand vom Juli 2026. Aktuelle Regeln und umgesetzter Umfang: [Hanse – Spielanleitung](11-handelshaus.md).

# 06 – Fortschritt & Ziele

## Was den Spieler antreibt

Sichtbares Wachstum in mehreren Dimensionen:

1. **Vermögen** – die zentrale Kennzahl (Bargeld + Wert von Waren, Schiffen,
   Kontoren).
2. **Flotte** – mehr Schiffe (Start: 3) → mehr parallele Tauschfahrten.
3. **Kontore** – neue Handelsniederlassungen erschließen fernere, wertvollere
   Märkte. Der **Kontor-Ausbau ist der rote Faden des Fortschritts**: von nahen,
   sicheren Städten zu fernen, lukrativen.
4. **Ansehen / Rang** – gesellschaftlicher Aufstieg.

## Ränge / Titel (Vorschlag)

Aufstieg an Vermögensschwellen gekoppelt (Zahlen als Platzhalter):

| Rang | Vermögen ab | Vorbild Hanse |
|------|-------------|----------------|
| Krämer | Start | Kleinhändler |
| Kaufmann | 20.000 | vollwertiger Händler |
| Fernhändler | 75.000 | überregionaler Handel |
| Patrizier | 200.000 | Ratsfähige Oberschicht |
| Ratsherr | 500.000 | Sitz im Rat |
| Bürgermeister | 1.000.000 | höchstes Ziel |

Höhere Ränge könnten kleine Vorteile bringen (bessere Konditionen, mehr
Lager, Zugang zu größeren Schiffen) – zu entscheiden.

## Sieg- / Endbedingung ✅ ENTSCHIEDEN

**Offenes Sandbox-Spiel mit Rangaufstieg** (Krämer → Bürgermeister). Kein
Zeitlimit, kein erzwungenes Zielvermögen. **Bankrott ist die einzige
Niederlage.** (Zielvermögen/Highscore möglich als späterer Modus.)

### Überziehung & Bankrott

Der Spieler darf sein Konto **überziehen** (ins Minus gehen) – das erlaubt
mutige Investitionen, bevor die Importware verkauft ist. Aber:

- **Toleranz:** bis zu **2 Runden hintereinander im Minus.**
- Am **Ende der 3. Minus-Runde in Folge** muss das Geld wieder **≥ 0** sein.
- Ist es dann noch negativ → **Bankrott, Spielende.**
- Sobald das Geld ≥ 0 ist, wird der Minus-Zähler zurückgesetzt.

Umsetzung: ein Zähler `runden_im_minus`; am Rundenende `+1` wenn Geld < 0,
sonst `= 0`. Erreicht er **3**, ist das Spiel verloren.

## Kennzahlen fürs Feedback

Damit der Spieler seinen Fortschritt spürt, zeigt das Spiel u. a.:

- aktuelles Bargeld und geschätztes Gesamtvermögen
- Gewinn/Verlust der letzten Reise(n)
- Rang und Fortschritt zum nächsten Rang
- Handelsbilanz je Ware (womit verdiene ich?)

