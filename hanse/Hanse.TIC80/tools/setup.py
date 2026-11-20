"""Install project-local pinned tools, without changing system installations."""
from pathlib import Path
import argparse
import hashlib
import json
import subprocess
import sys
import urllib.request
import zipfile
from build import ROOT, TIC, ARCHIVE_SHA256

URL='https://github.com/nesbox/TIC-80/releases/download/v1.3.1/tic80-v1.3-win.zip'
parser=argparse.ArgumentParser()
parser.add_argument('--test-deps',action='store_true')
args=parser.parse_args()
archive=ROOT/'runtime/tic80-v1.3-win.zip'
archive.parent.mkdir(parents=True,exist_ok=True)
if not archive.exists(): urllib.request.urlretrieve(URL,archive)
digest=hashlib.sha256(archive.read_bytes()).hexdigest()
if digest!=ARCHIVE_SHA256: raise RuntimeError('TIC-80 archive SHA256 mismatch')
TIC.parent.mkdir(parents=True,exist_ok=True)
with zipfile.ZipFile(archive) as bundle:
    names=[n for n in bundle.namelist() if Path(n).name.lower()=='tic80.exe']
    if len(names)!=1: raise RuntimeError('Expected one tic80.exe in official archive')
    TIC.write_bytes(bundle.read(names[0]))
version=subprocess.run([str(TIC),'--version'],capture_output=True,text=True,check=True).stdout.strip()
if version!='1.3.1 (62c24e5)': raise RuntimeError('Unexpected TIC-80 version: '+version)
if args.test_deps:
    subprocess.run([sys.executable,'-m','pip','install','--target',str(ROOT/'runtime/python-deps'),'lupa==2.8'],check=True)
manifest={'version':version,'source':URL,'archive_sha256':digest,
          'exe_sha256':hashlib.sha256(TIC.read_bytes()).hexdigest()}
(ROOT/'runtime/manifest.json').write_text(json.dumps(manifest,indent=2),encoding='utf-8')
print(json.dumps(manifest))
