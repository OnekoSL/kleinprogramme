"""Frozen v7 evaluation. Reads frozen v6 inputs; writes only this final directory."""
import os
os.environ.setdefault('OPENBLAS_NUM_THREADS', '1')
import ast, hashlib, html, json, math, re
from pathlib import Path
from itertools import combinations
import numpy as np
import pandas as pd
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parent
OLD = ROOT / 'baseline-v6'
NAMES = ['Verwalter', 'Kaufmann', 'Reformer']
BUILDINGS = ['Kornspeicher', 'Mühle', 'Markthalle', 'Hospital', 'Dorf', 'Palast', 'Kirche']
COLORS = ['#2563eb', '#c46b08', '#16834b']
REPS = 10000
SEEDS = np.arange(300)
weights = np.random.default_rng(2026120708).multinomial(300, np.full(300,1/300),size=REPS)/300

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
raw={name:pd.read_csv(path/'players.csv') for name,path in [('v6',OLD),('paired_v7',ROOT/'paired-v6'),('holdout_v7',ROOT/'holdout')]}
data={name:augment(p) for name,p in raw.items()}
buildings={name:pd.read_csv(path/'buildings.csv') for name,path in [('v6',OLD),('paired_v7',ROOT/'paired-v6'),('holdout_v7',ROOT/'holdout')]}
cf=pd.read_csv(ROOT/'holdout/counterfactual.csv')
method=json.loads((ROOT/'method.json').read_text())
for path,digest in method['core_hashes'].items(): assert hashlib.sha256((ROOT/path).read_bytes()).hexdigest()==digest
for path,digest in method['v6_baseline_hashes'].items(): assert hashlib.sha256((OLD/path).read_bytes()).hexdigest()==digest
for name,p in data.items():
    assert len(p)==68400 and not p.duplicated(key).any()
    assert p.groupby('seed_index').seed.nunique().eq(1).all()
    assert (p.persona==(p.composition//(3**p.seat))%3).all()
    assert p.groupby(key[:3]).size().eq(4).all()
    assert np.allclose(p.groupby(key[:3])[['win30','win60']].sum(),1,atol=1e-8)
    assert p.query("study=='mixed'").groupby(['seed_index','persona','seat']).size().eq(12).all()
    assert len(buildings[name])==478800
assert set(data['holdout_v7'].seed).isdisjoint(set(data['v6'].seed))
prior=set(map(int,(ROOT/'excluded-seeds.txt').read_text().split()))
assert set(data['holdout_v7'].seed).isdisjoint(prior)
for path,paired_count in [('paired-v6',0),('holdout',43200)]:
    log=(ROOT/path/'run.log').read_text(encoding='utf-8-sig')
    assert re.search(fr'DONE baseline=17100 paired={paired_count} neutral_order_checks=2592000',log)
assert set(cf.excluded)=={4}
assert len(cf)==43200 and not cf.duplicated(['seed_index','composition','seat','excluded']).any()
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
holdout=data['holdout_v7'].query("study=='mixed'")
type_diffs={metric:pairwise(holdout,metric) for metric in ['crown_share30','crown_share60','dynasty_points','hunger_total']}

paired=data['v6'].merge(data['paired_v7'],on=key,suffixes=('_v6','_v7'),validate='one_to_one')
assert (paired.seed_v6==paired.seed_v7).all() and (paired.persona_v6==paired.persona_v7).all()
paired['persona']=paired.persona_v6
delta_metrics=['crown_share30','crown_share60','dynasty_points','hunger_total','forced_total','any_hunger','any_forced','overlimit_total','people2','happy2','debt2']
for m in delta_metrics: paired['delta_'+m]=paired[m+'_v7']-paired[m+'_v6']
v6_changes={str(p):summarize(g,['delta_'+m for m in delta_metrics]) for p,g in paired.query("study=='mixed'").groupby('persona')}
paired_type_changes={m:pairwise(paired.query("study=='mixed'"),'delta_'+m) for m in ['crown_share30','crown_share60','dynasty_points']}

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
duels=data['holdout_v7'].query("study=='duel'").copy()
duels['pair']=duels.composition.map(lambda c:'-'.join(map(str,sorted({(c//3**i)%3 for i in range(4)}))))
for pair,g in duels.groupby('pair'):
    assert g.groupby(['seed_index','composition','persona']).size().eq(2).all()
    assert g.groupby('seed_index').composition.nunique().eq(6).all()
    g=g.copy();g['two_house_crown30']=g.win30*2;g['two_house_crown60']=g.win60*2
    head_to_head[pair]={str(p):summarize(pg,['two_house_crown30','two_house_crown60','dynasty_points','hunger_total']) for p,pg in g.groupby('persona')}
seats={study:{metric:pairwise(g,metric,'seat') for metric in ['win30','win60']} for study,g in data['holdout_v7'].query("study!='duel'").groupby('study')}

summary={'method':method|{'bootstrap_reps':REPS,'bootstrap_seed':2026120708,
    'ci':'95% percentile bootstrap over300 complete seed blocks. Paired v6 changes retain seed/composition/seat. Type contrasts include simultaneous95% over3 pairs per metric. Counterfactual win60 includes simultaneous95% over3 comparisons.',
    'crown_denominator':'win=shared crown credit per house start; crown_share=share of all crowns, equal14400starts/persona; multiplywinby4/3. H2H combines2houses of each type, reference50%.',
    'interpretation':'Complete v7 bundle versus v6, not isolated causal effects of food savings, growth and persona preference. Independent new seeds were not used for tuning. Current heuristic performance does not establish human balance.',
    'building_cost':'upkeep is calculated obligation, not cash paid; held counts effective levels at year start. Forced counts are building levels sold, not sale events or per-building counts.',
    'counterfactual':'Only focal AI availability changes; decisions are reoptimized. Building-conditioned event outcomes can differ before year30 despite identical random draws; after different first emperors the random draw order can also diverge. Total policy effect, not an experiment with fixed event outcomes.',
    'practical_relevance':'No preregistered equivalence margin; report magnitudes and uncertainty, not exact equality.'},
    'validation':{'paired_games':17100,'holdout_games':17100,'counterfactual_games':43200,'neutral_order_checks':5184000,'frozen_sources_hash_match':True,'v6_raw_data_unchanged':True,
        'csv_sha256':{str(p.relative_to(ROOT)):hashlib.sha256(p.read_bytes()).hexdigest() for p in ROOT.glob('*/*.csv')}},
    'baseline_mixed':baseline,'holdout_persona_differences':type_diffs,'paired_v6_changes':v6_changes,
    'building_usage_mixed':usage,'counterfactual_holdout':counterfactual,'head_to_head_holdout':head_to_head,'seat_differences_holdout':seats,
    'paired_type_advantage_changes':paired_type_changes}
(ROOT/'summary.json').write_text(json.dumps(summary,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')

print('PASS: frozen sources, 300 disjoint seed blocks, 57 compositions, paired keys, crowns and neutral checks.')
for persona in range(3):
    m=baseline['holdout_v7'][str(persona)]
    c=counterfactual[f'{persona}-4']
    print(NAMES[persona], 'crowns30/60', m['crown_share30'], m['crown_share60'],
        'without village crowns60', c['delta_win60'], 'without village points',c['delta_dynasty_points'])
