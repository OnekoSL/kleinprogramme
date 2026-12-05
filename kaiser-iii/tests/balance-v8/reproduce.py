"""Reproduce the frozen local v8 study without using or modifying product files."""
from pathlib import Path
import argparse,hashlib,json,shutil,subprocess,sys
HERE=Path(__file__).resolve().parent
p=argparse.ArgumentParser(description=__doc__)
p.add_argument('--zig',default='zig')
p.add_argument('--output',type=Path,default=HERE.parents[1]/'build/actions-v8-reproduction')
p.add_argument('--check-only',action='store_true')
a=p.parse_args();sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
m=json.loads((HERE/'method.json').read_text())
assert all(sha(HERE/n)==v for n,v in m['files'].items())
seeds=list(map(int,(HERE/'seeds.txt').read_text().split()))
excluded=set(map(int,(HERE/'excluded-seeds.txt').read_text().split()))
training=set(map(int,(HERE/'training-seeds.txt').read_text().split()))
assert len(seeds)==len(set(seeds))==300 and len(excluded)==4050
assert set(seeds).isdisjoint(excluded) and len(training)==50 and training<=excluded
import numpy,pandas,PIL
subprocess.run([a.zig,'version'],check=True)
if a.check_only:
    print('PASS: frozen sources, seeds, compiler and Python libraries.');raise SystemExit(0)
out=a.output.resolve()
if out.exists():raise SystemExit('Refusing to overwrite an existing output directory')
final=out/'final';final.mkdir(parents=True)
for name in ['sources-v7','sources-v8']:shutil.copytree(HERE/name,final/name)
for name in ['method.json','seeds.txt','excluded-seeds.txt','study.c','study-common.c','run-study.py','analyze.py','write-report.py','chart_helpers.py']:
    shutil.copy2(HERE/name,final/name)
subprocess.run([sys.executable,'-X','utf8',str(final/'run-study.py'),'--zig',a.zig],check=True)
for name,digest in m['expected_csv_sha256'].items():assert sha(final/name)==digest,'CSV differs: '+name
assert sha(final/'v7/economic-trace.bin')==m['expected_trace_sha256']
subprocess.run([sys.executable,'-X','utf8',str(final/'analyze.py')],check=True)
subprocess.run([sys.executable,'-X','utf8',str(final/'write-report.py')],check=True)
assert (out/'BALANCEPRUEFUNG.txt').read_bytes()==(HERE/'BALANCEPRUEFUNG.txt').read_bytes()
print('PASS: all9CSVs, economic traces and report reproduce exactly:',out)
