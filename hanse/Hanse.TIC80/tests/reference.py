"""Build a separate C# oracle; engine source and user save files are untouched."""
from pathlib import Path
import json
import subprocess
import sys
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'tools'))
from build import ROOT, REPO, lua

def generate():
    result=subprocess.run(['dotnet','run','--project',str(ROOT/'tests/reference/Reference.csproj'),
        '--verbosity','quiet','--',str(REPO/'data')],capture_output=True,text=True,timeout=90)
    if result.returncode: raise RuntimeError(result.stdout+result.stderr)
    data=json.loads(result.stdout[result.stdout.index('{'):])
    artifacts = ROOT / 'artifacts'
    artifacts.mkdir(exist_ok=True)
    (artifacts/'reference.json').write_text(json.dumps(data,indent=2),encoding='utf-8')
    (artifacts/'reference.lua').write_text('REFERENCE='+lua(data)+'\n',encoding='ascii')
    return data

if __name__=='__main__':
    data=generate()
    print(json.dumps({k:len(v) for k,v in data.items()}))
