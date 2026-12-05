"""Readable German report, generated from the frozen study summary."""
import json
from pathlib import Path
ROOT=Path(__file__).resolve().parent
s=json.loads((ROOT/'summary.json').read_text(encoding='utf-8'))
names=['Verwalter','Kaufmann','Reformer'];buildings={4:'Dorf',5:'Palast',6:'Kirche'}
def num(x,digits=2):return f'{x:.{digits}f}'.replace('.',',')
def ci(item,scale=1):return f"{num(item['mean']*scale)} [{num(item['ci95'][0]*scale)}; {num(item['ci95'][1]*scale)}]"
lines=['KAISER III – PRÜFUNG DER LOKALEN VERSION 6','Stand: 5. Dezember 2026. Maßgeblich ist FinalSnapshot3.',
    '', 'ERGEBNIS',
    'Die neue gemeinsame Wirtschaftsplanung reduziert Hunger und Zwangsverkäufe stark. Die drei KI-Typen erreichen nun sehr ähnliche Gesamtpunktzahlen. Die Kaiserwahl ist trotzdem nicht völlig ausgeglichen: Der Verwalter gewinnt im unabhängigen Lauf mehr Kronen als Kaufmann und Reformer.',
    'Alle Typen verwenden dieselbe Grundplanung für Nahrung, Steuern, Schulden und Rücklagen. Kleine Bauvorlieben unterscheiden sie weiterhin. Ein statistisch belegter Restvorteil bleibt bestehen; das Ergebnis ist kein Versprechen gleicher Siegchancen.',
    '', 'WAS GEÄNDERT WURDE',
    '120%-Rationen werden aufgerundet. Bei vollständig gelieferter Ration erreicht die berechnete Versorgung tatsächlich mindestens 120%. Die KI berücksichtigt Saatgut, den sofortigen Verlust von Ackerland durch Bauten, Finanzierung, Rücklagen und Wahlzeitpunkte. Sie baut nicht nur nach einem festen Gebäuderang.',
    'Sieben seltene Gebäudeereignisse ergänzen die Risiken vorhandener Gebäude. Sie ersetzen das gewöhnliche Landesereignis und verändern den Zwei-/Dreijahrestakt nicht. Das gesamte Paket wird hier mit v5 verglichen; die Verbesserung lässt sich aus diesem Vergleich nicht einem einzelnen Bestandteil zuschreiben.',
    '', 'VERGLEICH AUF IDENTISCHEN 300 SEEDS',
    'Je Version 10.800 gemischte Partien. Jeder Typ hat 14.400 Hausstarts. Geteilte Kronen werden anteilig gezählt; die drei Kronenanteile summieren sich je Wahl zu 100%.',
    'Typ        | Krone30 v5 -> v6 | Krone60 v5 -> v6 | Punkte beider Wahlen v5 -> v6 | Hungerjahre von60 v5 -> v6']
for p in range(3):
    a=s['baseline_mixed']['v5'][str(p)];b=s['baseline_mixed']['paired_v6'][str(p)]
    vals=[f"{num(a[k]['mean']*scale)} -> {num(b[k]['mean']*scale)}" for k,scale in [('crown_share30',100),('crown_share60',100),('dynasty_points',1),('hunger_total',1)]]
    lines.append(f'{names[p]:10} | '+' | '.join(vals))
lines+=['Kronenangaben in Prozent; höchstens 1.000 Dynastiepunkte. Hunger bedeutet Versorgung unter 95% des Normalbedarfs.',
    'Gepaarte Verbesserungen mit 95%-Konfidenzintervallen:']
for p in range(3):
    d=s['paired_v5_changes'][str(p)]
    lines.append(f"{names[p]}: Punkte {ci(d['delta_dynasty_points'])}; Hungerjahre {ci(d['delta_hunger_total'])}; zwangverkaufte Gebäudestufen {ci(d['delta_forced_total'])}.")
lines+=['','UNABHÄNGIGER LAUF MIT 300 NEUEN SEEDS',
    'Diese Seeds wurden weder im Training noch in den alten 300 Haupt- und 3.000 Sitzkontroll-Seeds verwendet. Zahlen mit 95%-Konfidenzintervallen:',
    'Typ        | Anteil Kronen30 % | Anteil Kronen60 % | Dynastiepunkte | Hungerjahre von60']
for p in range(3):
    m=s['baseline_mixed']['holdout_v6'][str(p)]
    lines.append(f'{names[p]:10} | '+' | '.join(ci(m[k],scale) for k,scale in [('crown_share30',100),('crown_share60',100),('dynasty_points',1),('hunger_total',1)]))
lines+=['Die Nachfolgewahl zeigt einen Restvorteil des Verwalters. Gleichzeitige 95%-Intervalle berücksichtigen alle drei Typenpaare:']
for item in s['holdout_persona_differences']['crown_share60']:
    lo,hi=item['simultaneous_ci95']
    lines.append(f"{names[item['a']]} minus {names[item['b']]}: {num(item['mean']*100)} Prozentpunkte [{num(lo*100)}; {num(hi*100)}].")
lines+=['Auch echte Zwei-gegen-zwei-Partien bestätigen den Verwaltervorteil. Je Paar wurden 1.800 Spiele mit allen sechs Sitzanordnungen geprüft:']
for pair,entry in s['head_to_head_holdout'].items():
    a,b=map(int,pair.split('-'));lines.append(f"{names[a]} gegen {names[b]}: Kronenanteil beider {names[a]}-Häuser nach60Jahren {ci(entry[str(a)]['two_house_crown60'],100)}%.")
lines+=['Bei den Sitzplätzen schließt in beiden Kontrollgruppen und beiden Wahlen jedes simultane Intervall null ein. Ein systematischer Sitzvorteil wurde hier nicht bestätigt; exakte Gleichheit ist dadurch nicht bewiesen.',
    '', 'VERSORGUNG UND ZWANGSVERKÄUFE',
    'Anteil der Hausläufe mit mindestens einem Hungerjahr bzw. mindestens einer automatisch verkauften Gebäudestufe im unabhängigen Lauf:']
for p in range(3):
    m=s['baseline_mixed']['holdout_v6'][str(p)]
    lines.append(f"{names[p]}: Hunger {ci(m['any_hunger'],100)}%; Zwangsverkauf {ci(m['any_forced'],100)}%; im Mittel {ci(m['forced_total'])} zwangsverkaufte Stufen über60Jahre.")
lines+=['Bei vollständig gelieferter 120%-Ration wurde im v6-Lauf kein Unterschreiten der 120%-Schwelle mehr beobachtet. Zwangsverkaufszahlen zählen Gebäudestufen, nicht einzelne Verkaufsvorgänge.',
    '', 'WANN UND WIE DIE NEUEN GEBÄUDE GENUTZT WERDEN',
    'Im unabhängigen Lauf, jeweils pro Haus. Mittlere wirksame Stufe bedeutet: Summe der zu Jahresbeginn wirksamen Stufen geteilt durch30Jahre. Neue Stufen wirken erst im Folgejahr.',
    'Typ / Gebäude | jemals gebaut % | erstes Baujahr: Median [mittlere50%] | wirksame Stufe G1/G2 | Endstufe nach30/60']
for p in range(3):
    for b in [4,5,6]:
        m=s['building_usage_mixed']['holdout_v6'][f'{p}-{b}'];first=m['first_year_among_builders']
        lines.append(f"{names[p]} / {buildings[b]} | {num(m['ever_built']['mean']*100)} | {num(first['median'],0)} [{num(first['q25'],0)}; {num(first['q75'],0)}] | {num(m['effective_level1']['mean'])}/{num(m['effective_level2']['mean'])} | {num(m['level1']['mean'])}/{num(m['level2']['mean'])}")
lines+=['Das Dorf wird meist in der zweiten Generation gebaut, die Kirche früh. Der Palast wird spät gebaut: in diesen Partien erstmals in Jahr55–60, nicht vor der ersten Wahl. Ein Bau in Jahr60 kann noch zur Baumeisterwertung beitragen, aber nicht mehr zur laufenden Palastwirkung. Der Palast ist daher kein pauschal früher Standardbau.',
    'Tatsächlich verbuchte Beiträge der zweiten Generation, aufsummiert über30Jahre:']
for p in range(3):
    m=s['baseline_mixed']['holdout_v6'][str(p)]
    lines.append(f"{names[p]}: Dorf spart {num(m['village_food2']['mean'],0)} Korn Normalbedarf und bringt {num(m['village_people2']['mean'],0)} zusätzliche Geburten. Palast: {num(m['palace_points2']['mean'])} Reichsverwalter-Jahrespunkte. Kirche: {num(m['church_happy2']['mean'])} Zufriedenheitspunkte.")
lines+=['Diese Beiträge sind keine finanzielle Nettorendite und keine direkt zusätzlich gewonnenen Wahlpunkte. Wahlwerte mitteln fünf Jahre. Unterhalt in den Detaildaten ist die berechnete Verpflichtung und kann kreditfinanziert werden.',
    '', 'GEGENPROBEN: IST DAS DORF JETZT HILFREICH?',
    'Für jedes Haus wird jeweils Dorf, Palast oder Kirche aus den Bauoptionen der KI entfernt; die KI bewertet ihre verbleibenden Möglichkeiten neu. Die Regeln und Gegner bleiben gleich. Auf den alten300Seeds sind das129.600 zusätzliche Partien, je Typ und Sperre14.400 fokale Hausstarts.',
    'Delta bedeutet OHNE Gebäude minus normaler KI. Positive Kronen-/Punktedifferenzen sprechen für die Sperre. Kronendifferenzen beziehen sich hier auf einen einzelnen Hausstart, nicht auf den Anteil aller Kronen.',
    'Typ / gesperrt | Krone60: Änderung in Prozentpunkten [95%-CI] | Dynastiepunkte: Änderung [95%-CI]']
for p in range(3):
    for b in [4,5,6]:
        m=s['counterfactual_paired_seeds'][f'{p}-{b}'];lines.append(f"{names[p]} / {buildings[b]} | {ci(m['delta_win60'],100)} | {ci(m['delta_dynasty_points'])}")
lines+=['Das Dorf unterstützt jetzt verlässlich die Versorgung und das Bevölkerungswachstum, ist für die Kaiserwahl unter dieser KI aber weiterhin nicht insgesamt vorteilhaft: Ohne Dorf steigt die Kronengutschrift nach60Jahren um etwa5,0–5,7Prozentpunkte, die Gesamtwertung um3,5–4,2Punkte. Dafür fehlen am Ende rund700–712Einwohner. Die frühere starke Hungerbelastung durch Dorfplanung wurde beseitigt; ein verbleibender Zielkonflikt zwischen Wachstum, Kosten und Wahlerfolg bleibt sichtbar.',
    'Palast und Kirche helfen dieser KI beim Wahlerfolg: Ihre Sperre verschlechtert die Nachfolgewahl deutlich. Das misst ihren Nutzen innerhalb der konkreten Strategie, nicht die allgemeine Stärke für menschliche Spieler. Alle neun Kronen-Gegenproben behalten ihre jeweilige Richtung auch mit simultanen 95%-Intervallen.',
    '', 'METHODIK, TRENNUNG VON TRAINING UND AUSWERTUNG',
    'Training:50 getrennte Seeds. Endauswertung:300 neue, vorab festgelegte Seeds; zusätzlich300 ursprüngliche v5-Seeds für den gepaarten Vorher-/Nachhervergleich. ProSeed36 gemischte,18 Zwei-gegen-zwei- und3 homogene Anordnungen, jede Partie vollständig über60Jahre. Jeder Typ und jeder Sitz sind im gemischten Turnier exakt gleich häufig vertreten.',
    'FinalSnapshot3:34.200 Baseline-Partien plus129.600 Gegenproben, zusammen163.800Partien. In beiden Baselines wurden insgesamt5.184.000 normalisierte KI-Aufträge feldweise mit der Variante ohne Gebäudesperre verglichen: alle identisch.',
    '95%-Konfidenzintervalle:10.000 Bootstrapziehungen ganzer Seedblöcke; nicht alle korrelierten Partien als unabhängige Stichproben behandelt. Vorher-/Nachherdifferenzen sind nach Seed, Anordnung und Sitz gepaart. Haupt-Typenvergleiche werden zusätzlich simultan über drei Paare geprüft, Gegenproben über neun Vergleiche. Keine vorab festgelegte Äquivalenzgrenze; ein Intervall über null beweist keine Gleichheit.',
    'Gebäudeabhängige Ereignisse können bei gleicher Zufallszahl unterschiedlich ausfallen. Nach anderer erster Kaiserwahl können sich auch spätere Zufallsziehungen verschieben. Gegenproben messen deshalb den gesamten Strategieeffekt, nicht einen isolierten Gebäudebonus bei festgehaltenen Ereignissen.',
    'Zwei Vorläufe wurden als Entwürfe archiviert. Unabhängige Szenariotests fanden vor Mitteilung ihrer Ergebnisse Fehler in Palastgewichtung, Saatgutbeschaffung und Berücksichtigung verlorener Anbaufläche. Diese Vertragskorrekturen führten zu FinalSnapshot3. Es gab keine anschließende Anpassung an die Holdout-Ergebnisse.',
    'Maßgebliche lokale Dateien: final3/summary.json, final3/analysis.txt, final3/method.json, final3/paired-v5/*.csv und final3/holdout/*.csv. Alte v5-Rohdaten unter build/balance sind hashgeprüft unverändert.',
    'V5-Quellstand: b95d32a790421664d6c75b61d84d4a1837945470. V6 ist ein lokaler, nicht veröffentlichter Quellsnapshot.']
for path,digest in s['method']['core_hashes'].items():
    if path in ['sources/ai.c','sources/rules.c','sources/game.h']:lines.append(f'{path}: SHA256 {digest}')
normalization=s['method'].get('post_evaluation_source_normalization')
if normalization:
    lines.append('Nachträgliche reine Dateibereinigung von src/ai.c: UTF-8-BOM und überzählige EOF-Leerzeile entfernt. Nach BOM-/CRLF-/EOF-Normalisierung ist der Inhalt exakt identisch; keine neue Berechnung erforderlich.')
    lines.append('Aktuelles src/ai.c: SHA256 '+normalization['current_sha256'])
lines+=['Finaler Native-/6502-/WASM-Referenzlauf nach Zeilenenden-Normalisierung:4131f7fdf0b2160f57c7d7dd7dc971d06b56c3764cd529ba4ad871fb7517e320.',
    'Webprüfungen:22 Engine- und32 UI-Tests bestanden. Spielstandversion6 bleibt257Byte und übernimmt Version5 mit gleicher Länge.',
    '', 'GRAFIKEN',
    'final3/03-crowns-v5-v6-paired.png: Kronenanteile nach30/60Jahren auf identischen Seeds.',
    'final3/01-independent-v6.png: unabhängige neue Seeds mit95%-Konfidenzintervallen.',
    'final3/02-v6-versus-v5.png: gepaarte Änderungen von Punkten und Hungerjahren.',
    'Alle Grafiken liegen zusätzlich als SVG vor. Die Auswertung lief rein lokal, ohne Livezugriffe, Veröffentlichung oder Git-Push. Ergänzende UI- und API-Prüfungen fanden ausschließlich auf 127.0.0.1 statt.']
# Keep generated German prose readable where quantities adjoin words.
import re
report='\n'.join(lines)+'\n'
report=re.sub(r'([A-Za-zÄÖÜäöüß])(?=\d)',r'\1 ',report)
report=re.sub(r'(\d)(?=[A-Za-zÄÖÜäöüß])',r'\1 ',report)
# The broad prose cleanup must not alter machine identifiers or verified paths/hashes.
report='\n'.join(line if 'SHA256' in line or '4131f7' in line or 'b95d32' in line or 'final3/' in line else re.sub(r'(\d)(?=[A-Za-zÄÖÜäöüß])',r'\1 ',re.sub(r'([A-Za-zÄÖÜäöüß])(?=\d)',r'\1 ',line)) for line in lines)+'\n'
report=report.replace('v 5','v5').replace('v 6','v6').replace('G 1','G1').replace('G 2','G2')
(ROOT.parent/'BALANCEPRUEFUNG.txt').write_text(report,encoding='utf-8')
print('Written BALANCEPRUEFUNG.txt.')
