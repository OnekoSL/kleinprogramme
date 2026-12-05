"""Frozen v6 evaluation. Reads v5 inputs; writes only this final directory."""
import os
os.environ.setdefault('OPENBLAS_NUM_THREADS', '1')
import ast, hashlib, html, json, math, re
from pathlib import Path
from itertools import combinations
import numpy as np
import pandas as pd
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parent
OLD = Path(os.environ.get('KAISER_V5_BASELINE', ROOT.parent.parent / 'balance'))
NAMES = ['Verwalter', 'Kaufmann', 'Reformer']
BUILDINGS = ['Kornspeicher', 'Mühle', 'Markthalle', 'Hospital', 'Dorf', 'Palast', 'Kirche']
COLORS = ['#2563eb', '#c46b08', '#16834b']
REPS = 10000
SEEDS = np.arange(300)
weights = np.random.default_rng(2026120607).multinomial(300, np.full(300,1/300),size=REPS)/300

def stat(point, draws):
    return {'mean':float(point),'ci95':np.quantile(draws,[.025,.975]).tolist()}

def summarize(frame, metrics):
    x=frame.groupby('seed_index')[metrics].mean().reindex(SEEDS)
    assert not x.isna().any().any()
    a=x.to_numpy();b=weights@a
    return {m:stat(a[:,i].mean(),b[:,i]) for i,m in enumerate(metrics)}

def ratios(frame, numerator, denominator):
    a=frame.groupby('seed_index')[[numerator,denominator]].sum().reindex(SEEDS).to_numpy()
    b=weights@a
    return stat(a[:,0].sum()/a[:,1].sum(),b[:,0]/b[:,1]) if a[:,1].sum() else None

def simultaneous(values):
    means=values.mean(axis=0);draws=weights@values
    se=values.std(axis=0,ddof=1)/math.sqrt(300);ok=se>0
    q=np.quantile(np.max(np.abs((draws[:,ok]-means[ok])/se[ok]),axis=1),.95) if ok.any() else 0
    return [stat(means[i],draws[:,i])|{'simultaneous_ci95':[float(means[i]-q*se[i]),float(means[i]+q*se[i])]} for i in range(values.shape[1])]

def pairwise(frame, metric, group='persona'):
    x=frame.groupby(['seed_index',group])[metric].mean().unstack().reindex(SEEDS)
    pairs=list(combinations(x.columns,2))
    values=np.column_stack([x[a]-x[b] for a,b in pairs])
    return [{'a':int(a),'b':int(b),**s} for (a,b),s in zip(pairs,simultaneous(values))]

def augment(p):
    p=p.copy()
    p['dynasty_points']=p.points1+p.points2
    p['hunger_total']=p.hungry1+p.hungry2
    p['forced_total']=p.forced1+p.forced2
    p['overlimit_total']=p.overlimit1+p.overlimit2
    p['any_hunger']=(p.hunger_total>0).astype(float)
    p['any_forced']=(p.forced_total>0).astype(float)
    p['full120_total']=p.full1201+p.full1202
    p['missed120_total']=p.missed1201+p.missed1202
    p['normal_total']=p.normal_sum1+p.normal_sum2
    p['deficit_total']=p.deficit1+p.deficit2
    p['crown_share30']=p.win30*4/3
    p['crown_share60']=p.win60*4/3
    return p

key=['study','seed_index','composition','seat']
raw={name:pd.read_csv(path/'players.csv') for name,path in [('v5',OLD),('paired_v6',ROOT/'paired-v5'),('holdout_v6',ROOT/'holdout')]}
data={name:augment(p) for name,p in raw.items()}
buildings={name:pd.read_csv(path/'buildings.csv') for name,path in [('v5',OLD),('paired_v6',ROOT/'paired-v5'),('holdout_v6',ROOT/'holdout')]}
cf=pd.read_csv(ROOT/'paired-v5/counterfactual.csv')
method=json.loads((ROOT/'method.json').read_text())
for path,digest in method['core_hashes'].items(): assert hashlib.sha256((ROOT/path).read_bytes()).hexdigest()==digest
for path,digest in method['v5_input_hashes'].items(): assert hashlib.sha256((OLD/path).read_bytes()).hexdigest()==digest
for name,p in data.items():
    assert len(p)==68400 and not p.duplicated(key).any()
    assert p.groupby('seed_index').seed.nunique().eq(1).all()
    assert (p.persona==(p.composition//(3**p.seat))%3).all()
    assert p.groupby(key[:3]).size().eq(4).all()
    assert np.allclose(p.groupby(key[:3])[['win30','win60']].sum(),1,atol=1e-8)
    assert p.query("study=='mixed'").groupby(['seed_index','persona','seat']).size().eq(12).all()
    assert len(buildings[name])==478800
assert set(data['holdout_v6'].seed).isdisjoint(set(data['v5'].seed))
prior=set(map(int,(OLD/'holdout-seeds.txt').read_text().split()))|set(map(int,(ROOT.parent/'train-seeds.txt').read_text().split()))
assert set(data['holdout_v6'].seed).isdisjoint(prior)
for path,paired_count in [('paired-v5',129600),('holdout',0)]:
    log=(ROOT/path/'run.log').read_text(encoding='utf-8-sig')
    assert re.search(fr'DONE baseline=17100 paired={paired_count} neutral_order_checks=2592000',log)
assert len(cf)==129600 and not cf.duplicated(['seed_index','composition','seat','excluded']).any()
assert cf.groupby(['seed_index','persona','excluded']).size().eq(48).all()

metrics=['win30','win60','crown_share30','crown_share60','dynasty_points','hunger_total','forced_total',
    'overlimit_total','any_hunger','any_forced','hungry1','hungry2','underfed1','underfed2','forced1','forced2',
    'points1','points2','people1','people2','happy1','happy2','debt1','debt2',
    'village_food1','village_food2','village_people1','village_people2','palace_points1','palace_points2','church_happy1','church_happy2',
    'treasury1','treasury2','food1','food2','citizens1','citizens2','builder1','builder2','realm1','realm2']
baseline={}
for name,p in data.items():
    mixed=p.query("study=='mixed'")
    baseline[name]={str(persona):summarize(g,metrics)|{'food_deficit_share':ratios(g,'deficit_total','normal_total'),
        'missed120_given_full':ratios(g,'missed120_total','full120_total')} for persona,g in mixed.groupby('persona')}
holdout=data['holdout_v6'].query("study=='mixed'")
type_diffs={metric:pairwise(holdout,metric) for metric in ['crown_share30','crown_share60','dynasty_points','hunger_total']}

paired=data['v5'].merge(data['paired_v6'],on=key,suffixes=('_v5','_v6'),validate='one_to_one')
assert (paired.seed_v5==paired.seed_v6).all() and (paired.persona_v5==paired.persona_v6).all()
paired['persona']=paired.persona_v5
delta_metrics=['crown_share30','crown_share60','dynasty_points','hunger_total','forced_total','any_hunger','any_forced','overlimit_total','people2','happy2','debt2']
for m in delta_metrics: paired['delta_'+m]=paired[m+'_v6']-paired[m+'_v5']
v5_changes={str(p):summarize(g,['delta_'+m for m in delta_metrics]) for p,g in paired.query("study=='mixed'").groupby('persona')}

usage={}
for name,frame in buildings.items():
    usage[name]={}
    for (p,b),g in frame.query("study=='mixed'").groupby(['persona','building']):
        g=g.copy();g['ever_built']=(g.first_year>0).astype(float)
        for ph in [1,2]:
            g[f'effective_level{ph}']=g[f'held{ph}']/30
            g[f'phase_built{ph}']=(g[f'built{ph}']>0).astype(float)
        cols=['ever_built']+[f'{m}{ph}' for ph in [1,2] for m in ['built','held','level','spent','upkeep','effective_level','phase_built']]
        usage[name][f'{p}-{b}']=summarize(g,cols)
        first=g.loc[g.first_year>0,'first_year']
        usage[name][f'{p}-{b}']['first_year_among_builders']={'n':len(first),
            'median':float(first.median()) if len(first) else None,
            'q25':float(first.quantile(.25)) if len(first) else None,
            'q75':float(first.quantile(.75)) if len(first) else None}

cf['delta_dynasty_points']=cf.delta_points30+cf.delta_points60
cf['changed_crown30']=(cf.base_crown30!=cf.variant_crown30).astype(float)
cf['changed_shocks']=(cf.first_shock_difference!=0).astype(float)
cf_metrics=[c for c in cf if c.startswith('delta_')]+['changed_crown30','changed_shocks']
counterfactual={f'{p}-{b}':summarize(g,cf_metrics) for (p,b),g in cf.groupby(['persona','excluded'])}
x=cf.groupby(['seed_index','persona','excluded']).delta_win60.mean().unstack(['persona','excluded']).reindex(SEEDS)
for (p,b),s in zip(x.columns,simultaneous(x.to_numpy())):counterfactual[f'{p}-{b}']['delta_win60']=s

head_to_head={}
duels=data['holdout_v6'].query("study=='duel'").copy()
duels['pair']=duels.composition.map(lambda c:'-'.join(map(str,sorted({(c//3**i)%3 for i in range(4)}))))
for pair,g in duels.groupby('pair'):
    assert g.groupby(['seed_index','composition','persona']).size().eq(2).all()
    assert g.groupby('seed_index').composition.nunique().eq(6).all()
    g=g.copy();g['two_house_crown30']=g.win30*2;g['two_house_crown60']=g.win60*2
    head_to_head[pair]={str(p):summarize(pg,['two_house_crown30','two_house_crown60','dynasty_points','hunger_total']) for p,pg in g.groupby('persona')}
seats={study:{metric:pairwise(g,metric,'seat') for metric in ['win30','win60']} for study,g in data['holdout_v6'].query("study!='duel'").groupby('study')}

summary={'method':method|{'bootstrap_reps':REPS,'bootstrap_seed':2026120607,
    'ci':'95% percentile bootstrap over300 complete seed blocks. Paired v5 changes retain seed/composition/seat. Type contrasts include simultaneous95% over3 pairs per metric. Counterfactual win60 includes simultaneous95% over9 comparisons.',
    'crown_denominator':'win=shared crown credit per house start; crown_share=share of all crowns, equal14400starts/persona; multiplywinby4/3. H2H combines2houses of each type, reference50%.',
    'interpretation':'Complete v6 bundle versus v5, not isolated causal effects of the rounding fix, AI, and events. Independent new seeds were not used for tuning. Current heuristic performance does not establish human balance.',
    'building_cost':'upkeep is calculated obligation, not cash paid; held counts effective levels at year start. Forced counts are building levels sold, not sale events or per-building counts.',
    'counterfactual':'Only focal AI availability changes; decisions are reoptimized. Building-conditioned event outcomes can differ before year30 despite identical random draws; after different first emperors the random draw order can also diverge. Total policy effect, not an experiment with fixed event outcomes.',
    'practical_relevance':'No preregistered equivalence margin; report magnitudes and uncertainty, not exact equality.'},
    'validation':{'paired_games':17100,'holdout_games':17100,'counterfactual_games':129600,'neutral_order_checks':5184000,'frozen_sources_hash_match':True,'v5_raw_data_unchanged':True,
        'csv_sha256':{str(p.relative_to(ROOT)):hashlib.sha256(p.read_bytes()).hexdigest() for p in ROOT.glob('*/*.csv')}},
    'baseline_mixed':baseline,'holdout_persona_differences':type_diffs,'paired_v5_changes':v5_changes,
    'building_usage_mixed':usage,'counterfactual_paired_seeds':counterfactual,'head_to_head_holdout':head_to_head,'seat_differences_holdout':seats}
(ROOT/'summary.json').write_text(json.dumps(summary,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')

def f(s,scale=1):return f"{s['mean']*scale:.3f} [{s['ci95'][0]*scale:.3f}; {s['ci95'][1]*scale:.3f}]"
lines=['KAISER III v6 – UNABHÄNGIGE AUSWERTUNG',
    '300 neue Seeds ohne Überschneidung mit 3.300 v5-Seeds oder 50 Trainingsseeds; 17.100 Partien.',
    'Zusätzlich 17.100 v6-Partien auf den 300 ursprünglichen v5-Seeds und 129.600 fokale Gebäude-Gegenproben.',
    '95%-Konfidenzintervalle in Klammern; 10.000 Bootstrapziehungen vollständiger Seedblöcke.',
    '', 'NEUE UNABHÄNGIGE SEEDS',
    'Alle Typen haben 14.400 Starts im gemischten Turnier. Geteilte Kronen zählen anteilig.',
    'Typ | Anteil aller Kronen30 % | Anteil aller Kronen60 % | Dynastiepunkte | Hungerjahre /60 | Zwangsverkaufte Stufen /60']
for p in range(3):
    m=baseline['holdout_v6'][str(p)]
    lines.append(' | '.join([NAMES[p],f(m['crown_share30'],100),f(m['crown_share60'],100),f(m['dynasty_points']),f(m['hunger_total']),f(m['forced_total'])]))
lines+=['','GEPAARTE PERSONAUNTERSCHIEDE IM HOLDOUT (A minus B)']
for metric,items in type_diffs.items():
    scale=100 if metric.startswith('crown') else 1
    for item in items:
        low,high=item['simultaneous_ci95']
        lines.append(f"{metric}, {NAMES[item['a']]}−{NAMES[item['b']]}: {f(item,scale)}; simultan [{low*scale:.3f}; {high*scale:.3f}]")
lines+=['','V6 MINUS V5 AUF IDENTISCHEN SEEDS UND STARTPLÄTZEN', 'Änderungen betreffen das gesamte Paket aus Regeln und KI.']
for p,m in v5_changes.items():
    for metric,s in m.items():lines.append(f"{NAMES[int(p)]}, {metric}: {f(s,100 if 'crown' in metric or 'any_' in metric else 1)}")
lines+=['','DORF/PALAST/KIRCHE IM HOLDOUT', 'Typ | Gebäude | jemals gebaut % | wirksame Stufe G1/G2 | Endstufe30/60 | Baukosten G1/G2 | Unterhaltsverpflichtung G1/G2']
for p in range(3):
    for b in [4,5,6]:
        m=usage['holdout_v6'][f'{p}-{b}']
        lines.append(' | '.join([NAMES[p],BUILDINGS[b],f(m['ever_built'],100)]+[f(m[k]) for k in ['effective_level1','effective_level2','level1','level2','spent1','spent2','upkeep1','upkeep2']]))
lines+=['','GEPAARTE GEGENPROBEN: OHNE GEBÄUDE MINUS ORIGINAL', 'Positive Kronen-/Punktedifferenz begünstigt die Sperre; keine Aussage über universelle Gebäudestärke.']
for p in range(3):
    for b in [4,5,6]:
        m=counterfactual[f'{p}-{b}'];lines.append(f"{NAMES[p]}, ohne {BUILDINGS[b]}: Krone60 je Start {f(m['delta_win60'],100)}pp; Dynastiepunkte {f(m['delta_dynasty_points'])}; Hungerjahre {f(m['delta_hungry'])}")
lines+=['','DIREKTE ZWEI-GEGEN-ZWEI-VERGLEICHE IM HOLDOUT', 'Je Paar 1.800 Spiele; Kronengutschrift beider Häuser eines Typs zusammen, Referenz 50%.']
for pair,entry in head_to_head.items():
    a,b=map(int,pair.split('-'));m=entry[str(a)]
    lines.append(f"{NAMES[a]} gegen {NAMES[b]}: Anteil {NAMES[a]} J30 {f(m['two_house_crown30'],100)}%; J60 {f(m['two_house_crown60'],100)}%")
lines+=['','METHODIK UND GRENZEN',summary['method']['ci'],summary['method']['building_cost'],summary['method']['counterfactual'],summary['method']['practical_relevance'],
    'Grafiken und sämtliche Kennzahlen stammen aus den eingefrorenen lokalen Daten. Keine Veröffentlichung und keine Produktänderungen durch die Auswertung.']
(ROOT/'analysis.txt').write_text('\n'.join(lines)+'\n',encoding='utf-8')

import chart_helpers
chart_helpers.ROOT=ROOT
Canvas,forest=chart_helpers.Canvas,chart_helpers.forest
c=Canvas(1400,1040,'Kaiser III v6: unabhängiger Vergleich','300 neue Seeds, 10.800 gemischte Partien. 14.400 Starts je Typ; geteilte Kronen zählen anteilig.')
for i,(metric,title,limits,scale,unit,ref) in enumerate([
    ('crown_share30','Erste Kaiserwahl',(20,45),100,'Anteil aller Kronen (%)',100/3),
    ('crown_share60','Nachfolgewahl',(20,45),100,'Anteil aller Kronen (%)',100/3),
    ('dynasty_points','Beide Wahlen zusammen',(650,800),1,'Dynastiepunkte (höchstens 1.000)',None),
    ('hunger_total','Hunger über 60 Jahre',(0,1),1,'Jahre mit Versorgung unter 95%',None)]):
    rows=[(NAMES[p],baseline['holdout_v6'][str(p)][metric],scale,COLORS[p]) for p in range(3)]
    # Keep every interval visible even when the expected balance range is exceeded.
    low=min(s['ci95'][0]*scale for _,s,_,_ in rows);high=max(s['ci95'][1]*scale for _,s,_,_ in rows)
    limits=(min(limits[0],math.floor(low)),max(limits[1],math.ceil(high)))
    forest(c,45+(i%2)*680,140+(i//2)*410,630,340,title,rows,limits,unit,ref,digits=2)
c.save('01-independent-v6')
c=Canvas(1400,1030,'Was verändert das v6-Paket gegenüber v5?','Gepaarter Vergleich auf denselben 300 Seeds. Regeln und KI ändern sich gemeinsam; keine isolierte Ursachenmessung.')
for i,(metric,title,limits,unit) in enumerate([
    ('delta_dynasty_points','Zusätzliche Dynastiepunkte',(100,400),'Punkte'),
    ('delta_hunger_total','Änderung der Hungerjahre',(-25,0),'Jahre mit Versorgung unter 95%')]):
    rows=[(NAMES[p],v5_changes[str(p)][metric],1,COLORS[p]) for p in range(3)]
    forest(c,45,140+i*405,1300,330,title,rows,limits,unit,0,180,2)
c.save('02-v6-versus-v5')
c=Canvas(1400,1130,'Kronenanteile: v5 und v6 auf denselben Seeds','Gepaarter Vergleich auf den ursprünglichen 300 Seeds. Grau: v5; Farben: endgültiges v6. Geteilte Kronen anteilig.')
for i,year in enumerate([30,60]):
    rows=[]
    for p in range(3):
        rows.append((NAMES[p]+' v5',baseline['v5'][str(p)][f'crown_share{year}'],100,'#64748b'))
        rows.append((NAMES[p]+' v6',baseline['paired_v6'][str(p)][f'crown_share{year}'],100,COLORS[p]))
    forest(c,45,140+i*440,1300,385,f'Wahl nach {year} Jahren',rows,(15,55),'Anteil aller Kronen (%)',100/3,230,2)
c.save('03-crowns-v5-v6-paired')
print('Written final summary.json, analysis.txt and three PNG/SVG pairs. All input and source checks passed.')
print('\n'.join(lines[5:12]))
