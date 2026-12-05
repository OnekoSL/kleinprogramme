"""Independent frozen v8 analysis, preserving complete seed clusters."""
import os
os.environ.setdefault('OPENBLAS_NUM_THREADS','1')
from pathlib import Path
import json, hashlib
from itertools import combinations
import numpy as np
import pandas as pd

ROOT=Path(__file__).resolve().parent
NAMES=['Verwalter','Kaufmann','Reformer']
raw={v:pd.read_csv(ROOT/v/'players.csv') for v in ['v7','v8-disabled','v8']}
cf=pd.read_csv(ROOT/'v8/counterfactual.csv')
seeds=list(map(int,(ROOT/'seeds.txt').read_text().split()))
prior=set(map(int,(ROOT/'excluded-seeds.txt').read_text().split()))
assert len(seeds)==len(set(seeds))==300 and len(prior)==4050 and set(seeds).isdisjoint(prior)
assert raw['v7'].iloc[:,:57].equals(raw['v8-disabled'].iloc[:,:57])
for v,p in raw.items():
    assert len(p)==68400 and not p.duplicated(['study','seed_index','composition','seat']).any()
    assert p.query("study=='mixed'").groupby(['seed_index','persona','seat']).size().eq(12).all()
    assert np.allclose(p.groupby(['seed_index','composition'])[['win30','win60']].sum(),1)
    p['points']=p.points1+p.points2;p['hunger']=p.hungry1+p.hungry2;p['forced']=p.forced1+p.forced2
    p['overlimit']=p.overlimit1+p.overlimit2;p['any_hunger']=(p.hunger>0).astype(float);p['any_forced']=(p.forced>0).astype(float)
    for metric in ['phases','active','fees','damage','incoming','leader','debt_gate','food_gate','reserve_gate','counterable','counters']:
        p[metric]=p[metric+'1']+p[metric+'2']
assert len(cf)==43200 and cf.groupby(['seed_index','persona']).size().eq(48).all()
cf['delta_points']=cf.delta_points30+cf.delta_points60
weights=np.random.default_rng(2026120809).multinomial(300,np.full(300,1/300),size=10000)/300
def stats(g,fields):
    a=g.groupby('seed_index')[fields].mean().reindex(range(300)).to_numpy();assert not np.isnan(a).any()
    draws=weights@a
    return {f:{'mean':float(a[:,i].mean()),'ci95':np.quantile(draws[:,i],[.025,.975]).tolist()} for i,f in enumerate(fields)}

baseline={v:{mode:{str(p):stats(g,['win30','win60','points','hunger','forced','phases','active','fees','damage','incoming','debt2','overlimit','any_hunger','any_forced','people2','cash2','savings2'])
    for p,g in frame.groupby('persona')} for mode,frame in data.groupby('study')} for v,data in raw.items()}
counterfactual={str(p):stats(g,['delta_win30','delta_win60','delta_points','delta_hunger','delta_forced','delta_incoming','delta_fees']) for p,g in cf.groupby('persona')}
action={}
for p,g in raw['v8'].query("study=='mixed'").groupby('persona'):
    total=g.phases.sum();active=g.active.sum()
    action[str(p)]={'starts':len(g),'phases':int(total),'active_fraction':float(active/total),
        'choices':[(g[f'choice1_{i}'].sum()+g[f'choice2_{i}'].sum())/total for i in range(4)],
        'funded':[(g[f'funded1_{i}'].sum()+g[f'funded2_{i}'].sum())/total for i in range(4)],
        'result_counts':[int(g[f'result1_{i}'].sum()+g[f'result2_{i}'].sum()) for i in range(5)],
        'attacks_on_rival_leader_fraction':float(g.leader.sum()/active) if active else None,
        'counters_given_known_prior_fraction':float(g.counters.sum()/g.counterable.sum()) if g.counterable.sum() else None,
        'gate_violations':{m:int(g[m].sum()) for m in ['debt_gate','food_gate','reserve_gate']},
        'by_generation':{str(ph):{'phases':int(g[f'phases{ph}'].sum()),'active_fraction':float(g[f'active{ph}'].sum()/g[f'phases{ph}'].sum()),'fees_per_house':float(g[f'fees{ph}'].mean()),'damage_per_house':float(g[f'damage{ph}'].mean()),'incoming_per_house':float(g[f'incoming{ph}'].mean())} for ph in [1,2]}}
paired=raw['v7'].merge(raw['v8'],on=['study','seed_index','composition','seat'],suffixes=('_v7','_v8'),validate='one_to_one')
assert (paired.seed_v7==paired.seed_v8).all() and (paired.persona_v7==paired.persona_v8).all()
for m in ['win30','win60','points','hunger','forced']:paired['delta_'+m]=paired[m+'_v8']-paired[m+'_v7']
changes={str(p):stats(g,['delta_win30','delta_win60','delta_points','delta_hunger','delta_forced']) for p,g in paired.query("study=='mixed'").groupby('persona_v7')}
duels={}
d=raw['v8'].query("study=='duel'").copy()
d['pair']=d.composition.map(lambda c:'-'.join(map(str,sorted({c//3**i%3 for i in range(4)}))))
for pair,g in d.groupby('pair'):
    assert g.groupby(['seed_index','composition','persona']).size().eq(2).all()
    duels[pair]={str(p):stats(pg,['win30','win60','points','hunger']) for p,pg in g.groupby('persona')}
seat={}
for mode,g in raw['v8'].query("study!='duel'").groupby('study'):
    seat[mode]={}
    for metric in ['win30','win60']:
        x=g.groupby(['seed_index','seat'])[metric].mean().unstack().reindex(range(300))
        pairs=list(combinations(x.columns,2));a=np.column_stack([x[i]-x[j] for i,j in pairs])
        point=a.mean(axis=0);draws=weights@a;se=a.std(axis=0,ddof=1)/np.sqrt(300)
        q=np.quantile(np.max(np.abs((draws-point)/se),axis=1),.95)
        seat[mode][metric]=[{'a':int(i),'b':int(j),'mean':float(point[k]),'simultaneous_ci95':[float(point[k]-q*se[k]),float(point[k]+q*se[k])]} for k,(i,j) in enumerate(pairs)]

def simultaneous(a):
    means=a.mean(axis=0);draws=weights@a;se=a.std(axis=0,ddof=1)/np.sqrt(300);ok=se>0
    q=np.quantile(np.max(np.abs((draws[:,ok]-means[ok])/se[ok]),axis=1),.95) if ok.any() else 0
    return [{'mean':float(means[i]),'ci95':np.quantile(draws[:,i],[.025,.975]).tolist(),
        'simultaneous_ci95':[float(means[i]-q*se[i]),float(means[i]+q*se[i])]} for i in range(a.shape[1])]

contrasts={}
for metric in ['win30','win60','points']:
    x=raw['v8'].query("study=='mixed'").groupby(['seed_index','persona'])[metric].mean().unstack().reindex(range(300))
    pairs=list(combinations(x.columns,2));a=np.column_stack([x[i]-x[j] for i,j in pairs])
    if metric.startswith('win'):a*=4/3
    contrasts[metric]=[dict(a=int(i),b=int(j),**s) for (i,j),s in zip(pairs,simultaneous(a))]
for metric in ['delta_win30','delta_win60','delta_points']:
    a=cf.groupby(['seed_index','persona'])[metric].mean().unstack().reindex(range(300)).to_numpy()
    for i,s in enumerate(simultaneous(a)):counterfactual[str(i)][metric]=s

for ph in [1,2]:
    p=raw['v8']
    assert (sum(p[f'choice{ph}_{i}'] for i in range(4))==p[f'phases{ph}']).all()
    assert (sum(p[f'funded{ph}_{i}'] for i in range(4))==p[f'phases{ph}']).all()
    assert (sum(p[f'result{ph}_{i}'] for i in range(5))==p[f'phases{ph}']).all()
    assert (p[f'fees{ph}']==40*(p[f'result{ph}_1']+p[f'result{ph}_2'])).all()
    assert (p[f'damage{ph}']<=80*p[f'result{ph}_2']).all()
    totals=p.groupby(['seed_index','composition'])[[f'damage{ph}',f'incoming{ph}']].sum()
    assert (totals.iloc[:,0]==totals.iloc[:,1]).all()
sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
method=json.loads((ROOT/'method.json').read_text())
assert all(sha(ROOT/n)==v for n,v in method['files'].items())
trace_digest=sha(ROOT/'v7/economic-trace.bin')
assert trace_digest==sha(ROOT/'v8-disabled/economic-trace.bin')
assert (ROOT/'v7/economic-trace.bin').stat().st_size==258552000
summary={'method':method,'status':'Independent frozen evaluation; no outcome-based retuning','seed_count':300,
    'bootstrap':{'reps':10000,'seed':2026120809,'unit':'entire seed block','simultaneous':'3 type contrasts per metric;3 focal pass contrasts per metric;6 seat contrasts per study/election'},
    'equivalence':{'every_economic_save_byte_equal':True,'economic_trace_sha256':trace_digest,'bytes_each':258552000,'baseline_rows_equal':True},
    'baseline':baseline,'focal_pass_minus_normal':counterfactual,'actions_mixed':action,'v8_minus_v7':changes,
    'head_to_head':duels,'seat_differences':seat,'type_contrasts':contrasts,
    'csv_sha256':{p.relative_to(ROOT).as_posix():sha(p) for p in ROOT.glob('*/*.csv')}}
(ROOT/'summary.json').write_text(json.dumps(summary,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
for persona in range(3):
    b=baseline['v8']['mixed'][str(persona)];c=counterfactual[str(persona)]
    print(NAMES[persona],'crown60',b['win60'],'points',b['points'],'pass delta',c['delta_win60'],c['delta_points'])
print('PASS: independent data, sources, whole-block bootstrap, phase accounting and v7 economic equivalence.')
