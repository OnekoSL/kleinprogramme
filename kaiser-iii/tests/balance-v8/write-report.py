"""Readable frozen v8 report and two local figures; no product modifications."""
from pathlib import Path
import json
import chart_helpers as charts
ROOT=Path(__file__).resolve().parent;charts.ROOT=ROOT
s=json.loads((ROOT/'summary.json').read_text(encoding='utf-8'))
NAMES=['Verwalter','Kaufmann','Reformer'];COLORS=['#2563eb','#c46b08','#16834b']
b=s['baseline']['v8']['mixed'];old=s['baseline']['v7']['mixed'];cf=s['focal_pass_minus_normal'];actions=s['actions_mixed']
def f(v,scale=1,d=2):return f'{v["mean"]*scale:.{d}f} [{v["ci95"][0]*scale:.{d}f}; {v["ci95"][1]*scale:.{d}f}]'.replace('.',',')
def sim(v,scale=1):return ('['+'; '.join(f'{x*scale:.3f}' for x in v['simultaneous_ci95'])+']').replace('.',',')
lines=['KAISER III v8 — VERDECKTE AKTIONEN: UNABHÄNGIGE 60-JAHRE-PRÜFUNG',
    '', 'ERGEBNIS',
    'Die Nachfolgewahl nach 60 Jahren liegt für alle drei KI-Typen nahe einem Drittel der Kronen.',
    'Keiner ihrer drei paarweisen Unterschiede ist mit den simultanen Intervallen gesichert.',
    'Das bedeutet keinen Beweis exakt gleicher Stärke. Nach 30 Jahren bleibt der Kaufmann schwächer.',
    'Dauerhaftes Nichtstun bleibt eine sinnvolle Option: Es bringt dem fokalen Haus etwa 0,6 zusätzliche',
    'Gesamtwahlpunkte. Ein verlässlicher Kronenvorteil ist weder für diese Pass-Strategie noch für',
    'die normale gemischte Aktionspolitik nachgewiesen. Die entsprechenden Intervalle enthalten null.',
    '', 'GEPRÜFTE LOKALE REGELN UND KI',
    'Alle drei Jahre wählen die Häuser gleichzeitig und verdeckt: Nichts tun (0 Taler), Intrige,',
    'Geleitschutz oder Handelsboykott (je 40 Taler). Intrige schlägt Geleitschutz, Geleitschutz schlägt',
    'Handelsboykott, Handelsboykott schlägt Intrige; jede aktive Taktik schlägt Nichtstun und verteidigt.',
    'Erst nach Jahreskosten und Pflichtverwertung werden alle finanzierbaren Gebühren bezahlt.',
    'Unter 40 Talern Kasse entfällt die Aktion einschließlich Abwehr. Pro Ziel wirkt höchstens ein',
    'überlegener Angriff; der Vorrang wechselt unter dessen drei Gegnern. Weitere überlegene Angriffe',
    'erhalten 40 Taler zurück und behalten ihre Abwehr. Erst danach wird höchstens 80 Taler Restkasse',
    'je Ziel vernichtet. Kein Transfer an den Angreifer, keine neuen Schulden und kein Gebäudeverlust.',
    'Die KI verwendet ausschließlich den öffentlichen bisherigen Zustand und eine private Zufallsquelle.',
    'Budget-, Versorgungs- und Schuldengates gehen vor. Bei geeignetem Ziel handelt sie mit 50 %,',
    'beziehungsweise 75 %, wenn das Ziel zuvor aussetzte oder die eigene Wertung führt. Die aktive',
    'Taktik kontert zu zwei Dritteln die letzte bekannte Zieltaktik; andernfalls wird gemischt.',
    'Die private Aktionsquelle wird aus öffentlichen Ranglisten-Snapshots entfernt; keine Vorschau',
    'aktueller Gegneraufträge. Die Browser-Vorschau bleibt ausdrücklich rein wirtschaftlich.',
    '', 'UNABHÄNGIGE NEUE SEEDS',
    '300 neue Seeds, disjunkt zu allen 4.050 früheren Prüf- und Trainingsseeds. Je Seed 36 gemischte,',
    '18 Zweiertyp- und drei homogene Aufstellungen, jeweils volle 60 Jahre. Im gemischten Turnier',
    'hat jeder Typ 14.400 Starts und gleich viele Starts je Sitz. Geteilte Kronen zählen anteilig.',
    'Typ | Anteil aller Kronen J30 % | Anteil aller Kronen J60 % | Gesamtwahlpunkte (max. 1.000)']
for p in range(3):
    m=b[str(p)];lines.append(' | '.join([NAMES[p],f(m['win30'],400/3),f(m['win60'],400/3),f(m['points'])]))
lines+=['','PAARWEISE TYPENUNTERSCHIEDE',
    'Anteile aller Kronen in Prozentpunkten; 95%-Intervalle, zusätzlich simultan über alle drei Paare je Wahl.']
for year in [30,60]:
    lines.append(f'Wahl nach {year} Jahren:')
    for d in s['type_contrasts'][f'win{year}']:
        lines.append(f'{NAMES[d["a"]]} minus {NAMES[d["b"]]}: {f(d,100,3)}; simultan {sim(d,100)}')
lines+=['','FOKALE PASS-GEGENPROBE',
    '43.200 zusätzliche Partien auf denselben 300 neuen Seeds. Jeweils nur ein Haus setzt nach seiner',
    'normalen Wirtschaftsplanung immer aus; die drei anderen behalten ihre KI. Kein Geldausgleich.',
    'Differenzrichtung: dauerhaftes PASS minus normale Aktionspolitik. Positive Punkte begünstigen Pass.',
    'Das Wahldelta ist anteilige Kronengutschrift je Hausstart, nicht Anteil aller Kronen (kein Faktor 4/3).',
    'Typ | Änderung Gesamtwahlpunkte | simultanes Punkteintervall | Kronengutschrift J60 pp | simultanes Kronenintervall']
for p in range(3):
    m=cf[str(p)];lines.append(' | '.join([NAMES[p],f(m['delta_points'],1,3),sim(m['delta_points']),f(m['delta_win60'],100,3),sim(m['delta_win60'],100)]))
lines+=['Die Punkteverbesserung durch Pass ist klein im Verhältnis zu rund 730 Gesamtpunkten. Sie',
    'garantiert keine Krone: Mehrere relative Kurfürstenwertungen entscheiden, nicht nur die Summe.',
    'Alle drei simultanen Kronenintervalle umfassen null. Keine behauptete Überlegenheit einer Option.',
    '', 'AKTIONSNUTZUNG UND TATSÄCHLICHE FOLGEN',
    'Je Haus 20 Aktionsphasen. Die Taktikanteile beziehen sich auf alle Phasen, einschließlich Nichtstun.',
    'Typ | Nichts/Intrige/Geleitschutz/Boykott % | aktive Wahl % | echte Gebühren je 60 Jahre | Schaden ausgehend/eingehend']
for p in range(3):
    a=actions[str(p)];m=b[str(p)]
    lines.append(f'{NAMES[p]} | '+ '/'.join(f'{x*100:.2f}' for x in a['choices'])+f' | {a["active_fraction"]*100:.2f} | {f(m["fees"])} | {f(m["damage"])}/{f(m["incoming"])}')
lines+=['Angerichteter Schaden ist kein Einkommen. Die Gebühr entfällt nur bei Pass, fehlender Finanzierung',
    'oder Erstattung wegen der Zielobergrenze; auch ein abgewehrter Angriff kostet 40 Taler.',
    'Typ | Phasen | pass / abgewehrt / durchgesetzt / Zielobergrenze / nicht finanzierbar']
for p in range(3):
    a=actions[str(p)];lines.append(f'{NAMES[p]} | {a["phases"]} | '+ ' / '.join(map(str,a['result_counts'])))
unfunded=sum(a['result_counts'][4] for a in actions.values());phases=sum(a['phases'] for a in actions.values())
lines += [f'Nicht finanzierbar nach den realen Jahresfolgen: {unfunded} von {phases} Hausphasen ({100*unfunded/phases:.3f} %).',
    'Durchgesetzt bezeichnet den Vorrang eines überlegenen Angriffs; bei leerer Zielkasse kann sein',
    'tatsächlicher Schaden null sein. Alle Geldzahlen stammen aus den ausgeführten Berichten.',
    'Aktive Wahlquote in Generation 1 / 2 und Angriff auf einen punktbesten Rivalen:']
for p in range(3):
    a=actions[str(p)];lines.append(f'{NAMES[p]}: {100*a["by_generation"]["1"]["active_fraction"]:.2f} / {100*a["by_generation"]["2"]["active_fraction"]:.2f} %; Führende unter Rivalen {100*a["attacks_on_rival_leader_fraction"]:.2f} %.')
lines+=['Führende Rivalen sind Häuser mit der höchsten Gesamtwertung unter den drei Gegnern zu',
    'Jahresbeginn; Gleichstände zählen mit. Es gab keine aktive Wahl mit verletztem Vorschau-Gate:',
    'Kredit=0, Versorgung mindestens 100 % und Kasse mindestens Unterhalt +300+40 bei 70%-Ernte.',
    'Das ist eine Prognosekontrolle, keine Garantie gegen spätere Ereignisse oder Marktrationierung.',
    '', 'VERSORGUNG, SCHULDEN UND ZWANGSVERKÄUFE',
    'Typ | Hungerjahre je 60 Jahre | mindestens einmal Hunger % | zwangsverkaufte Gebäudestufen | Kredit Jahr60']
for p in range(3):
    m=b[str(p)];lines.append(' | '.join([NAMES[p],f(m['hunger'],1,4),f(m['any_hunger'],100,3),f(m['forced'],1,4),f(m['debt2'])]))
lines+=['Hunger: Versorgung unter 95 %. Verwertung zählt Gebäudestufen, nicht Ereignisse. In diesen',
    'Läufen blieb am Jahresende kein Kredit über dem Limit. Das beweist keine allgemeine Unmöglichkeit.',
    'Gepaarter v8-minus-v7-Vergleich auf genau denselben neuen Seeds:',
    'Typ | Änderung Kronenanteil60 pp | Änderung Gesamtwahlpunkte | Änderung Hungerjahre | Änderung verkaufte Stufen']
for p in range(3):
    m=s['v8_minus_v7'][str(p)];lines.append(' | '.join([NAMES[p],f(m['delta_win60'],400/3),f(m['delta_points']),f(m['delta_hunger'],1,4),f(m['delta_forced'],1,4)]))
lines+=['Die Gebühren und Schäden senken die Gesamtwahlpunkte gegenüber v7 um etwa 2,5 bis 3 Punkte.',
    'Die Hunger- und Verwertungsänderungen schließen null ein; die absoluten Häufigkeiten bleiben klein.',
    '', 'DIREKTE ZWEI-GEGEN-ZWEI-VERGLEICHE',
    'Je Paar 1.800 Spiele, alle sechs 2+2-Anordnungen. Kronengutschrift beider Häuser eines Typs zusammen, Referenz 50 %.']
for pair,g in s['head_to_head'].items():
    a,z=map(int,pair.split('-'));m=g[str(a)]
    lines.append(f'{NAMES[a]} gegen {NAMES[z]}: Anteil {NAMES[a]} J30 {f(m["win30"],200)} %, J60 {f(m["win60"],200)} %.')
lines+=['','SITZKONTROLLE UND WIRTSCHAFTLICHE KONTROLLE',
    'Alle sechs Sitzpaar-Unterschiede wurden je Wahl in gemischten und homogenen Partien simultan',
    'geprüft. Alle Intervalle enthalten null; kein bestätigter Sitzvorteil, kein Beweis exakter Gleichheit.',
    'Mit allen Aktionen ausgeschaltet stimmt v8 exakt mit v7 überein: je Version 258.552.000 normalisierte',
    'Savebytes nach jedem einzelnen Jahr, sämtliche bisherigen 57 Spielerdatenspalten und die',
    'Gebäudedaten. Ausgelassen sind ausschließlich Version/Länge, neue Taktikhistorie/private Quelle',
    'und Prüfsumme. So werden vollständige wirtschaftliche Pfade statt nur Endmittelwerte verglichen.',
    '', 'METHODIK UND GRENZEN',
    'Parameter wurden ausschließlich vor diesem Prüflauf auf 50 separaten Trainingsseeds festgelegt.',
    'Die 300 neuen Seeds: Python Random(2026120808), Werte aus1..2^32−1, Zurückweisung der4.050',
    'früheren Seeds und Duplikate. Nach Sichtung dieser Ergebnisse erfolgte keine Nachjustierung.',
    'Je Seed alle57Aufstellungen. Das gemischte Turnier hat36Anordnungen mit jedem Typ mindestens',
    'einmal:48Starts je Typ/Seed,12je Sitz. 10.000 Bootstrapziehungen kompletter300Seedblöcke',
    '(NumPy-Seed2026120809) behalten Korrelationen zwischen Häusern, Aufstellungen und Gegenproben.',
    'Punktweise95%-Intervalle; simultane Intervalle je Familie von3Typenkontrasten oder3Passkontrasten',
    'und je6Sitzkontrasten. Wahlen werden getrennt ausgewertet. Keine vorab festgelegte Äquivalenzgrenze.',
    'Die Gegenprobe misst diese KI-Politik einschließlich späterer Reaktionen. Wirtschaft, Zielwahl und',
    'öffentliche Historie verändern sich gemeinsam. Nach einer anderen ersten Kaiserwahl kann auch',
    'die Ereigniszufallsfolge abweichen. Es ist kein Experiment mit festgehaltenen Folgeereignissen.',
    'Menschliche Strategien, andere Spielerzahlen und optimale Ausnutzung werden dadurch nicht bewiesen.',
    '51.300 Baselines (v7, v8, v8ohneAktionen) plus43.200Gegenproben =94.500 volle60-Jahre-Partien.',
    'Quellen sind eingefroren; spätere semantikgleiche C64-Compileroptimierungen ändern die Politik nicht.',
    'Große Rohdaten bleiben unter build/actions-v8/final. tests/balance-v8 enthält eingefrorene Cores,',
    'Seeds, Studiencode, Reproduktionsanleitung und diesen Bericht. Historische v7-Daten unverändert.',
    '', 'Eingefrorene v8-Quellen:']
for name,digest in s['method']['files'].items():
    if name.startswith('sources-v8/'):lines.append(f'{name}: {digest}')
lines+=['Native/C64/WASM-Referenz: '+s['method']['native_wasm_reference'],
    '', 'Alles lokal ausgewertet. Keine Livezugriffe, Veröffentlichung oder Git-Push durch diese Studie.']
text='\n'.join(lines)+'\n';(ROOT/'analysis.txt').write_text(text,encoding='utf-8');(ROOT.parent/'BALANCEPRUEFUNG.txt').write_text(text,encoding='utf-8')
c=charts.Canvas(1400,1050,'Kaiser III v8: unabhängige Aktionsprüfung','300 neue Seeds · gleiche Starts je Typ · geteilte Kronen anteilig · keine Nachjustierung nach diesen Ergebnissen')
for i,(metric,title,scale,unit,limits,ref) in enumerate([
    ('win30','Kaiserwahl nach 30 Jahren',400/3,'Anteil aller Kronen (%)',(25,40),100/3),
    ('win60','Nachfolgewahl nach 60 Jahren',400/3,'Anteil aller Kronen (%)',(25,40),100/3),
    ('delta_points','Immer passen: Gesamtwahlpunkte',1,'Pass minus normale Aktionspolitik (Punkte)',(-.5,1.5),0),
    ('delta_win60','Immer passen: Kronengutschrift',100,'Pass minus normale Politik (pp je Hausstart)',(-3,3),0)]):
    group=b if i<2 else cf
    rows=[(NAMES[p],group[str(p)][metric],scale,COLORS[p]) for p in range(3)]
    if i>=2:rows=[(n,v|{'ci95':v['simultaneous_ci95']},scale,color) for n,v,scale,color in rows]
    charts.forest(c,45+(i%2)*680,145+(i//2)*410,630,340,title,rows,limits,unit,ref,digits=2)
c.save('01-independent-v8')
c=charts.Canvas(1400,1130,'Kronenanteile: v7 und v8 auf denselben Seeds','Gepaarter Vergleich auf300 neuen Prüfseeds. Grau:v7; Farben:v8. Geteilte Kronen anteilig.')
for i,year in enumerate([30,60]):
    rows=[]
    for p in range(3):
        rows.append((NAMES[p]+' v7',old[str(p)][f'win{year}'],400/3,'#64748b'))
        rows.append((NAMES[p]+' v8',b[str(p)][f'win{year}'],400/3,COLORS[p]))
    charts.forest(c,45,140+i*440,1300,385,f'Wahl nach {year} Jahren',rows,(25,42),'Anteil aller Kronen (%)',100/3,230,2)
c.save('02-crowns-v7-v8-paired')
print('Written German report and two PNG/SVG pairs.')
