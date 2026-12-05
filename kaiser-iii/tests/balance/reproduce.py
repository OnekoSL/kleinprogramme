"""Reproduce the v6 evaluation locally. No network, installation or product writes."""
import argparse, hashlib, json, os, shutil, subprocess, sys
from pathlib import Path

HERE=Path(__file__).resolve().parent
PROJECT=HERE.parents[1]
V6_SOURCES=HERE.parent/'balance-v7/sources-v6'
V5='b95d32a790421664d6c75b61d84d4a1837945470'
parser=argparse.ArgumentParser(description=__doc__)
parser.add_argument('--zig',default='zig',help='Path to Zig executable')
parser.add_argument('--output',type=Path,default=PROJECT/'build/balance-reproduction-v6')
parser.add_argument('--check-only',action='store_true',help='Check local prerequisites and frozen source hashes without running games')
args=parser.parse_args()
manifest=json.loads((HERE/'method-v6.json').read_text())
hash_file=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
for name in ['rules.c','ai.c','game.h','save.c','save.h']:
    expected={manifest['core_hashes']['sources/'+name]}
    if name=='ai.c':expected.add(manifest['post_evaluation_source_normalization']['current_sha256'])
    if hash_file(V6_SOURCES/name) not in expected:raise SystemExit('Frozen v6 source changed: '+str(V6_SOURCES/name))
import numpy, pandas, PIL
subprocess.run([args.zig,'version'],check=True)
subprocess.run(['git','cat-file','-e',V5+':kaiser-iii/src/ai.c'],cwd=PROJECT.parent,check=True)
if args.check_only:
    print('Local compiler, Python libraries, historical v5 Git object and frozen v6 sources verified.')
    raise SystemExit(0)
out=args.output.resolve()
if out.exists():raise SystemExit('Output already exists; choose a fresh directory. Nothing will be overwritten.')
baseline=out/'baseline-v5';final=out/'balance-v6/final3'
(baseline/'sources').mkdir(parents=True)
(final/'sources').mkdir(parents=True)
(final/'paired-v5').mkdir();(final/'holdout').mkdir()
for name in ['rules.c','ai.c','game.h']:
    (baseline/'sources'/name).write_bytes(subprocess.check_output(['git','show',V5+':kaiser-iii/src/'+name],cwd=PROJECT.parent))
for name in ['rules.c','ai.c','game.h','save.c','save.h']:shutil.copyfile(V6_SOURCES/name,final/'sources'/name)
# v5 is reproduced only as a baseline; it never receives a forbidden-building order.
(baseline/'sources/ai_masked.c').write_text('#include "game.h"\n#include <stdlib.h>\nvoid ai_order_masked(const World*w,U8 who,Order*out,U8 mask){if(mask!=127)abort();ai_order(w,who,out);}\n')
source=(final/'sources/ai.c').read_text(encoding='utf-8-sig')
signature='void ai_order(const World *w,U8 who,Order *out)'
loop='for(b=0;b<BUILDINGS;++b) {\n        cost=build_cost(p,b);'
assert source.count(signature)==source.count(loop)==1
masked=source.replace(signature,'void ai_order_masked(const World *w,U8 who,Order *out,U8 allowed)')
masked=masked.replace(loop,'for(b=0;b<BUILDINGS;++b) {\n        if(!(allowed & (1U<<b))) continue;\n        cost=build_cost(p,b);')
(final/'sources/ai_masked.c').write_text(masked,encoding='utf-8')
for path,name in [(baseline/'seeds.txt','seeds-v5.txt'),(baseline/'holdout-seeds.txt','seeds-v5-seat-holdout.txt'),
    (final/'paired-v5/seeds.txt','seeds-v5.txt'),(final/'holdout/seeds.txt','seeds-holdout-v6.txt'),
    (final.parent/'train-seeds.txt','seeds-training.txt')]:shutil.copyfile(HERE/name,path)
for name in ['study.c','analyze.py','write_report.py','chart_helpers.py']:shutil.copyfile(HERE/name,final/name)
manifest['core_hashes']={p.relative_to(final).as_posix():hash_file(p) for p in (final/'sources').iterdir()}
manifest['v5_original_input_hashes']=dict(manifest['v5_input_hashes'])
manifest['v5_input_hashes'].pop('counterfactual.csv')  # Not an input to the v6-versus-v5 calculation.
manifest['reproduction']='Historical v5 baseline from local Git; original seed lists; bundled frozen v6 source hashes checked. Product sources and original build data untouched.'
(final/'method.json').write_text(json.dumps(manifest,indent=2)+'\n')

def compile_study(sources,exe):
    subprocess.run([args.zig,'cc','-std=c99','-O2','-I'+str(sources),
        str(sources/'rules.c'),str(sources/'ai.c'),str(sources/'ai_masked.c'),str(final/'study.c'),'-o',str(exe)],check=True)

def run_study(exe,directory,pairs):
    with (directory/'run.log').open('w',encoding='utf-8') as log:
        subprocess.run([str(exe),str(directory/'seeds.txt'),directory.as_posix()+'/',str(pairs)],stdout=log,check=True)
    print('Completed:',directory.name,flush=True)

compile_study(baseline/'sources',baseline/'study.exe')
compile_study(final/'sources',final/'study.exe')
run_study(baseline/'study.exe',baseline,0)
for name,digest in manifest['v5_input_hashes'].items():
    assert hash_file(baseline/name)==digest,'Historical v5 baseline differs: '+name
run_study(final/'study.exe',final/'paired-v5',300)
run_study(final/'study.exe',final/'holdout',0)
env=dict(os.environ,KAISER_V5_BASELINE=str(baseline))
subprocess.run([sys.executable,str(final/'analyze.py')],env=env,check=True)
subprocess.run([sys.executable,str(final/'write_report.py')],env=env,check=True)
print('Finished:',final.parent/'BALANCEPRUEFUNG.txt')
