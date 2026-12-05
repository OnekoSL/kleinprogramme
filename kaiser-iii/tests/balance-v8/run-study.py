"""Run a frozen local study; refuses existing data and never modifies the product."""
from pathlib import Path
import argparse,hashlib,json,subprocess
ROOT=Path(__file__).resolve().parent
p=argparse.ArgumentParser(description=__doc__)
p.add_argument('--zig',default=r'C:\Users\nukun\AppData\Local\KaiserIII-Toolchain\zig-x86_64-windows-0.14.1\zig.exe')
a=p.parse_args()
sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
method=json.loads((ROOT/'method.json').read_text())
assert all(sha(ROOT/n)==v for n,v in method['files'].items())
assert not any((ROOT/n).exists() for n in ['v7','v8-disabled','v8']), 'Existing study data will not be overwritten'
for v in ['v7','v8']:
    src=ROOT/('sources-'+v)
    subprocess.run([a.zig,'cc','-std=c99','-O2','-I'+str(src),str(ROOT/'study.c'),str(src/'rules.c'),str(src/'ai.c'),str(src/'save.c'),'-o',str(ROOT/(v+'.exe'))],check=True)
for name,v,mode in [('v7','v7',0),('v8-disabled','v8',2),('v8','v8',1)]:
    out=ROOT/name;out.mkdir()
    with (out/'run.log').open('w') as log:
        subprocess.run([str(ROOT/(v+'.exe')),str(ROOT/'seeds.txt'),out.as_posix()+'/',str(mode)],stdout=log,check=True)
    print(name,(out/'run.log').read_text().strip(),flush=True)
assert sha(ROOT/'v7/economic-trace.bin')==sha(ROOT/'v8-disabled/economic-trace.bin')
assert sha(ROOT/'v7/buildings.csv')==sha(ROOT/'v8-disabled/buildings.csv')
print('PASS: complete economic traces match v7 with all actions disabled.')
