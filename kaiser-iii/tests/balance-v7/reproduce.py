"""Reproduce the v7 balance study using bundled frozen cores. Local only."""
from pathlib import Path
import argparse, hashlib, json, shutil, subprocess, sys

HERE=Path(__file__).resolve().parent
REPO=HERE.parents[1]
p=argparse.ArgumentParser(description=__doc__)
p.add_argument('--zig',default='zig',help='Path to local Zig compiler')
p.add_argument('--output',type=Path,default=REPO/'build/balance-reproduction-v7')
p.add_argument('--check-only',action='store_true')
a=p.parse_args()
manifest=json.loads((HERE/'method-v7.json').read_text(encoding='utf-8'))
sha=lambda p: hashlib.sha256(p.read_bytes()).hexdigest()
for name,digest in manifest['v6_frozen_source_hashes'].items():
    assert sha(HERE/'sources-v6'/name)==digest, 'Frozen v6 source changed: '+name
for path,digest in manifest['core_hashes'].items():
    if path.endswith('ai_masked.c'):continue
    assert sha(HERE/'sources-v7'/Path(path).name)==digest, 'Frozen v7 source changed: '+path
assert sha(HERE/'study.c')==manifest['study_sha256']
fresh=list(map(int,(HERE/'seeds-holdout-v7.txt').read_text().split()))
paired=list(map(int,(HERE/'seeds-paired-v6.txt').read_text().split()))
prior=set(map(int,(HERE/'excluded-seeds.txt').read_text().split()))
assert len(fresh)==len(set(fresh))==len(paired)==len(set(paired))==300
assert len(prior)==3700 and set(fresh).isdisjoint(prior) and set(paired)<=prior
import numpy, pandas, PIL
subprocess.run([a.zig,'version'],check=True)
if a.check_only:
    print('PASS: frozen v6/v7 cores, study, 300 disjoint seeds and local prerequisites.')
    raise SystemExit(0)
out=a.output.resolve()
if out.exists():raise SystemExit('Refusing to overwrite an existing output directory')
final=out/'final'
for folder in ['sources','baseline-v6/sources','holdout','paired-v6']:(final/folder).mkdir(parents=True,exist_ok=True)
for version,destination in [('v6',final/'baseline-v6/sources'),('v7',final/'sources')]:
    for path in (HERE/('sources-'+version)).iterdir():shutil.copy2(path,destination/path.name)
    ai=(destination/'ai.c').read_text(encoding='utf-8-sig')
    signature='void ai_order(const World *w,U8 who,Order *out)'
    loop='for(b=0;b<BUILDINGS;++b) {\n        cost=build_cost(p,b);'
    assert ai.count(signature)==ai.count(loop)==1
    ai=ai.replace(signature,'void ai_order_masked(const World *w,U8 who,Order *out,U8 allowed)')
    ai=ai.replace(loop,'for(b=0;b<BUILDINGS;++b) {\n        if(!(allowed & (1U<<b))) continue;\n        cost=build_cost(p,b);')
    (destination/'ai_masked.c').write_text(ai,encoding='utf-8')
assert sha(final/'sources/ai_masked.c')==manifest['core_hashes']['sources/ai_masked.c']
for name in ['study.c','analyze.py','write_report.py','chart_helpers.py','excluded-seeds.txt']:
    shutil.copy2(HERE/name,final/name)
for folder,seedfile in [('holdout','seeds-holdout-v7.txt'),('paired-v6','seeds-paired-v6.txt'),('baseline-v6','seeds-paired-v6.txt')]:
    shutil.copy2(HERE/seedfile,final/folder/'seeds.txt')
(final/'method.json').write_text(json.dumps(manifest,indent=2)+'\n',encoding='utf-8')

def compile_study(source,exe):
    subprocess.run([a.zig,'cc','-std=c99','-O2','-I'+str(source),str(final/'study.c'),
        str(source/'rules.c'),str(source/'ai.c'),str(source/'ai_masked.c'),'-o',str(exe)],check=True)

def run_study(exe,directory,pairs):
    with (directory/'run.log').open('w',encoding='utf-8') as log:
        subprocess.run([str(exe),str(directory/'seeds.txt'),directory.as_posix()+'/',str(pairs)],stdout=log,check=True)
    print('Completed:',directory.name,flush=True)

compile_study(final/'baseline-v6/sources',final/'baseline-v6/study.exe')
compile_study(final/'sources',final/'study.exe')
run_study(final/'baseline-v6/study.exe',final/'baseline-v6',0)
for name,digest in manifest['v6_baseline_hashes'].items():
    assert sha(final/'baseline-v6'/name)==digest, 'Reproduced v6 baseline differs: '+name
run_study(final/'study.exe',final/'paired-v6',0)
run_study(final/'study.exe',final/'holdout',300)
for name,digest in manifest['expected_csv_sha256'].items():
    assert sha(final/name)==digest, 'Reproduced CSV differs: '+name
subprocess.run([sys.executable,str(final/'analyze.py')],check=True)
subprocess.run([sys.executable,str(final/'write_report.py')],check=True)
print('PASS: v6 baseline and all v7 data reproduced byte-for-byte; report:',out/'BALANCEPRUEFUNG.txt')
