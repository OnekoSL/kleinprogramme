"""Readable German v7 report and local PNG/SVG figures from frozen statistics."""
from pathlib import Path
import json, math
import chart_helpers as charts

ROOT=Path(__file__).resolve().parent
charts.ROOT=ROOT
s=json.loads((ROOT/'summary.json').read_text(encoding='utf-8'))
NAMES=['Verwalter','Kaufmann','Reformer']
COLORS=['#2563eb','#c46b08','#16834b']
base=s['baseline_mixed']; usage=s['building_usage_mixed']; cf=s['counterfactual_holdout']
def f(v,scale=1,d=2):
    return f'{v["mean"]*scale:.{d}f} [{v["ci95"][0]*scale:.{d}f}; {v["ci95"][1]*scale:.{d}f}]'.replace('.',',')
def interval(v,scale=1):
    a,b=v['simultaneous_ci95'];return f'[{a*scale:.3f}; {b*scale:.3f}]'.replace('.',',')

lines=['KAISER III v7 — LOKALE BALANCEPRÜFUNG ÜBER 60 JAHRE',
    '', 'ERGEBNIS',
    'Das Dorf bringt unter der getesteten KI jetzt einen klaren Vorteil bei den Gesamtwahlpunkten.',
    'Ohne Dorf verliert ein Haus im Mittel etwa 9 bis 10 Punkte über beide Wahlen. Ein verlässlicher',
    'zusätzlicher Kronengewinn durch das Dorf ist dagegen mit diesen Daten nicht nachgewiesen.',
    'Der Verwaltervorteil wurde deutlich kleiner; ein Restvorteil bleibt. Exakte Gleichheit war kein Ziel.',
    '', 'UMGESETZTE LOKALE REGELN',
    'Dorf je Stufe: 8 % weniger Normalbedarf, 0,5 Prozentpunkte zusätzliches gesundes Wachstum.',
    'Auf Stufe 3 bleiben 76 % Normalbedarf; der Wachstumsbonus ist höchstens 1,5 Prozentpunkte.',
    'Baukosten 300 × Stufe², Unterhalt 6 × Stufe² und 25 Land je Ausbau bleiben unverändert.',
    'Die KI bewertet die höhere Nahrungseinsparung; ihre Speicher-Vorliebe als Verwalter sinkt von 5 auf 1.',
    'Die übrigen Vorlieben bleiben 5. Keine Änderung an Grundsteuer oder Kurfürsten-Nahrungswertung.',
    '', 'UNABHÄNGIGER PRÜFLAUF',
    '300 neue Seeds, je 36 gemischte, 18 Zweiertyp- und 3 homogene Aufstellungen: 17.100 volle Partien.',
    'In der gemischten Tabelle hat jeder Typ genau 14.400 Starts. Geteilte Kronen zählen anteilig.',
    'Anteile aller Kronen summieren sich je Wahl auf 100 %. 95%-Konfidenzintervalle in Klammern.',
    'Typ | Krone nach 30 Jahren % | Krone nach 60 Jahren % | Gesamtwahlpunkte (max. 1.000)']
for p in range(3):
    m=base['holdout_v7'][str(p)]
    lines.append(' | '.join([NAMES[p],f(m['crown_share30'],100),f(m['crown_share60'],100),f(m['dynasty_points'])]))
lines+=['','RESTUNTERSCHIEDE BEIDER WAHLEN',
    'Differenz der Kronenanteile, Prozentpunkte; zusätzlich simultanes 95%-Intervall über alle drei Typenpaare.']
for year in [30,60]:
    lines.append(f'Wahl nach {year} Jahren:')
    for d in s['holdout_persona_differences'][f'crown_share{year}']:
        lines.append(f'{NAMES[d["a"]]} minus {NAMES[d["b"]]}: {f(d,100,3)}; simultan {interval(d,100)}')
lines+=['Der untere simultane Rand für Verwalter gegen Kaufmann bei Jahr 60 liegt sehr nahe null. Die Größenordnung',
    'ist aussagekräftiger als eine harte Trennung nach statistischer Signifikanz.',
    '', 'GEPAARTER VORHER-NACHHER-VERGLEICH',
    'v6 und v7 verwenden dieselben 300 früheren v6-Prüfseeds, Aufstellungen und Sitzplätze.',
    'Das misst das gesamte neue Paket; Nahrungseinsparung, Wachstum und Vorliebe sind nicht isoliert.',
    'Typ | Kronenanteil60 v6 % | Kronenanteil60 v7 % | Änderung pp | Änderung Gesamtwahlpunkte']
for p in range(3):
    old=base['v6'][str(p)];new=base['paired_v7'][str(p)];d=s['paired_v6_changes'][str(p)]
    lines.append(' | '.join([NAMES[p],f(old['crown_share60'],100),f(new['crown_share60'],100),f(d['delta_crown_share60'],100),f(d['delta_dynasty_points'])]))
lines.append('Änderung des Typenabstands (v7 minus v6), simultane 95%-Intervalle in Prozentpunkten:')
for d in s['paired_type_advantage_changes']['crown_share60'][:2]:
    lines.append(f'{NAMES[d["a"]]} minus {NAMES[d["b"]]}: {d["mean"]*100:.3f} pp; {interval(d,100)}'.replace('.',','))
lines+=['','DORF-GEGENPROBE AUF DEN 300 NEUEN SEEDS',
    '43.200 zusätzliche vollständige Partien. Jeweils nur ein Haus darf kein Dorf wählen; die KI',
    'bewertet ihre übrigen Möglichkeiten neu. Gleicher Ausgangsseed und gleiche Aufstellung.',
    'Alle folgenden Änderungen sind OHNE Dorf minus MIT Dorf. Negative Punkte bedeuten Dorfvorteil.',
    'Wahldelta: anteilige Kronengutschrift je Hausstart, nicht Anteil aller Kronen; nicht mit 4/3 skaliert.',
    'Typ | Änderung Gesamtwahlpunkte | Kronengutschrift60 pp | simultanes Intervall der Kronendifferenz']
for p in range(3):
    m=cf[f'{p}-4']
    lines.append(' | '.join([NAMES[p],f(m['delta_dynasty_points']),f(m['delta_win60'],100),interval(m['delta_win60'],100)]))
lines+=['Alle drei simultanen Kronenintervalle enthalten null. Ein Punktegewinn garantiert keine Krone:',
    'Die Wahl vergleicht mehrere Kurfürstenwertungen und relative Leistungen der Häuser.',
    '', 'WANN UND WIE DAS DORF GENUTZT WIRD',
    'Typ | jemals gebaut % | erstes Baujahr Median [25%;75%] | wirksame Stufe G1/G2 | Endstufe30/60']
for p in range(3):
    m=usage['holdout_v7'][f'{p}-4'];first=m['first_year_among_builders']
    lines.append(f'{NAMES[p]} | {f(m["ever_built"],100)} | {first["median"]:.0f} [{first["q25"]:.0f};{first["q75"]:.0f}] | '
        f'{m["effective_level1"]["mean"]:.3f}/{m["effective_level2"]["mean"]:.3f} | {m["level1"]["mean"]:.3f}/{m["level2"]["mean"]:.3f}'.replace('.',','))
lines+=['Wirksame Stufen sind Jahresanfangsbestände, gemittelt über je 30 Jahre. Ein Neubau wirkt erst',
    'im Folgejahr. Der Median des ersten Dorfbaus lag in der früheren v6-Prüfung bei Jahr 36.',
    'Typ | gesparter Normalbedarf in G2 (Korn) | zusätzliche Geburten in G2 | Dorf-Baukosten gesamt | Unterhaltslast gesamt']
for p in range(3):
    m=base['holdout_v7'][str(p)];u=usage['holdout_v7'][f'{p}-4']
    lines.append(f'{NAMES[p]} | {f(m["village_food2"])} | {f(m["village_people2"])} | '
        f'{u["spent1"]["mean"]+u["spent2"]["mean"]:.1f} | {u["upkeep1"]["mean"]+u["upkeep2"]["mean"]:.1f}'.replace('.',','))
lines+=['Unterhalt ist die errechnete Verpflichtung, nicht zwingend eine Zahlung aus vorhandener Kasse.',
    '', 'VERSORGUNG UND ZWANGSVERKÄUFE',
    'Typ | Hungerjahre je 60 Jahre | mindestens ein Hungerjahr % | zwangsverkaufte Gebäudestufen je 60 Jahre']
for p in range(3):
    m=base['holdout_v7'][str(p)]
    lines.append(' | '.join([NAMES[p],f(m['hunger_total'],1,4),f(m['any_hunger'],100,3),f(m['forced_total'],1,4)]))
lines+=['Hunger bedeutet Versorgung unter 95 %. Im neuen gemischten Prüflauf wurde keine Gebäudestufe',
    'zwangsverkauft. Das beweist nicht, dass Verwertung unmöglich ist: Im gepaarten Lauf kommen',
    'weiterhin sehr seltene Fälle vor. Ein Bootstrap-Intervall [0;0] bei keiner Beobachtung ist kein',
    'belastbares oberes Risikolimit. Die gepaarten Hungeränderungen schließen bei allen Typen null ein.',
    '', 'DIREKTER VERGLEICH MIT JE ZWEI HÄUSERN PRO TYP',
    'Je Paar 1.800 Partien, alle sechs 2-gegen-2-Sitzanordnungen. Anteil beider Häuser zusammen, Referenz 50 %.']
for pair,groups in s['head_to_head_holdout'].items():
    a,b=map(int,pair.split('-'));m=groups[str(a)]
    lines.append(f'{NAMES[a]} gegen {NAMES[b]}: Kronenanteil {NAMES[a]} J30 {f(m["two_house_crown30"],100)} %, J60 {f(m["two_house_crown60"],100)} %.')
lines+=['','SITZPLATZKONTROLLE',
    'Für gemischte und homogene Partien wurden alle sechs Sitzpaar-Unterschiede zu beiden Wahlen',
    'mit simultanen 95%-Intervallen je Studie/Wahl geprüft. Alle Intervalle enthalten null.',
    'Das liefert keinen bestätigten Hinweis auf einen Sitzvorteil und ist kein Beweis exakter Gleichheit.',
    '', 'METHODIK, QUELLEN UND GRENZEN',
    'Vor der Prüfung: unveränderter v6-Snapshot unter v6-baseline/; Parameterwahl nur anhand gezielter',
    'Tests und 50 neuen Trainingsseeds. Die 300 neuen Prüfsamen sind disjunkt zu allen 3.700 zuvor',
    'verwendeten v5/v6- und v7-Trainingsseeds. Auswahl: Python Random(2026120707), Zurückweisung',
    'früherer Seeds und Duplikate. Nach Sichtung dieser Ergebnisse wurde nicht nachjustiert.',
    'Das gemischte Turnier verwendet je Seed alle 36 Anordnungen mit jedem Typ mindestens einmal.',
    'Jeder Typ hat 48 Starts pro Seed und zwölf je Sitz. Dieselben vollständigen Seedblöcke werden',
    '10.000-mal gebootstrapt (NumPy-Samplingseed 2026120708). Korrelierte Häuser und Anordnungen',
    'werden nicht als unabhängige Stichproben behandelt. Gepaarte Änderungen behalten Seed,',
    'Komposition und Sitz zusammen. Typen- und Gegenprobenintervalle kontrollieren jeweils ihre',
    'angegebene Familie von drei Vergleichen; Sitzintervalle jeweils sechs Vergleiche.',
    'Die Dorf-Gegenprobe misst die Wirkung der Verfügbarkeit unter dieser KI. Unterschiedliche',
    'Gebäudebestände können Ereignisse verändern; nach verschiedenen Erstkaisern kann auch die',
    'Zufallsfolge abweichen. Es ist kein Experiment mit festgehaltenen Ereignisfolgen und keine',
    'allgemeine Aussage über optimale menschliche Strategien. Es gibt keine vorab definierte',
    'Äquivalenzgrenze, deshalb keine Behauptung, alle Typen seien gleich stark.',
    '34.200 neu gerechnete Baselines + 43.200 Gegenproben = 77.400 volle 60-Jahre-Partien.',
    '5.184.000 feldweise Auftragsvergleiche prüfen die neutrale KI-Maske gegen die Original-KI.',
    'Die v6-Ausgangsdaten werden zusätzlich aus dem eingefrorenen v6-Core reproduzierbar gehalten.',
    'Alle Rohdaten bleiben im ignorierten build-Verzeichnis; tests/balance-v7 enthält das kleine',
    'Reproduktionspaket mit Source-Snapshots, Seeds, Studiencode und Analyse. Die historische',
    'v6-Studie und tests/balance bleiben unverändert.',
    '', 'Prüfsummen des eingefrorenen v7-Cores:']
for name,digest in s['method']['core_hashes'].items():lines.append(f'{name}: {digest}')
lines+=['Native/C64/WASM-Referenz: '+s['method']['native_wasm_parity_sha256'],
    '', 'Auswertung rein lokal; keine Livezugriffe, Veröffentlichung oder Git-Push. Direkte Aktionen',
    'gegen andere Spieler sind nur Vorschläge und nicht Bestandteil dieser Regeln oder Studie.']
text='\n'.join(lines)+'\n'
(ROOT/'analysis.txt').write_text(text,encoding='utf-8')
(ROOT.parent/'BALANCEPRUEFUNG.txt').write_text(text,encoding='utf-8')

c=charts.Canvas(1400,1050,'Kaiser III v7: unabhängige 60-Jahre-Prüfung','300 neue Seeds · gleiche Starts je Typ · geteilte Kronen anteilig · keine Nachjustierung nach diesen Ergebnissen')
for i,(metric,title,scale,unit,limits,ref) in enumerate([
    ('crown_share30','Kaiserwahl nach 30 Jahren',100,'Anteil aller Kronen (%)',(25,40),100/3),
    ('crown_share60','Nachfolgewahl nach 60 Jahren',100,'Anteil aller Kronen (%)',(25,40),100/3),
    ('delta_dynasty_points','Dorf-Gegenprobe: Gesamtwahlpunkte',1,'Ohne Dorf minus mit Dorf (Punkte)',(-13,0),0),
    ('delta_win60','Dorf-Gegenprobe: Kronengutschrift',100,'Ohne Dorf minus mit Dorf (pp je Hausstart)',(-5,5),0)]):
    group=base['holdout_v7'] if i<2 else {str(p):cf[f'{p}-4'] for p in range(3)}
    rows=[(NAMES[p],group[str(p)][metric],scale,COLORS[p]) for p in range(3)]
    if i==3:rows=[(n,v|{'ci95':v['simultaneous_ci95']},scale,color) for n,v,scale,color in rows]
    charts.forest(c,45+(i%2)*680,145+(i//2)*410,630,340,title,rows,limits,unit,ref,digits=2)
c.save('01-independent-v7')
c=charts.Canvas(1400,1130,'Kronenanteile: v6 und v7 auf denselben Seeds','Gepaarter Vergleich auf 300 früheren v6-Prüfseeds. Grau: v6; Farben: v7. Geteilte Kronen anteilig.')
for i,year in enumerate([30,60]):
    rows=[]
    for p in range(3):
        rows.append((NAMES[p]+' v6',base['v6'][str(p)][f'crown_share{year}'],100,'#64748b'))
        rows.append((NAMES[p]+' v7',base['paired_v7'][str(p)][f'crown_share{year}'],100,COLORS[p]))
    charts.forest(c,45,140+i*440,1300,385,f'Wahl nach {year} Jahren',rows,(25,42),'Anteil aller Kronen (%)',100/3,230,2)
c.save('02-crowns-v6-v7-paired')
print('Written BALANCEPRUEFUNG.txt, analysis.txt and two PNG/SVG pairs.')
