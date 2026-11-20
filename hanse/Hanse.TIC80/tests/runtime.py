"""Run diagnostic carts in the real TIC-80, using a separate save filesystem.

Screenshots reconstruct TIC's own VRAM, not a separate implementation of the UI.
"""
from pathlib import Path
import json
import os
import re
import struct
import subprocess
import sys
import zlib
import hashlib
import time
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'tools'))
from build import ROOT, TIC, assemble, pack, lua

WORK=ROOT/'artifacts/runtime-tests'
WORK.mkdir(parents=True,exist_ok=True)

def run(name,extra,fs=None,timeout=35):
    source=assemble(extra,WORK/(name+'.lua'))
    cart=WORK/(name+'.tic')
    pack(source,cart)
    fs=fs or WORK/name
    fs.mkdir(parents=True,exist_ok=True)
    (fs/'test.tic').write_bytes(cart.read_bytes())
    env=dict(os.environ,SDL_VIDEODRIVER='dummy',SDL_AUDIODRIVER='dummy')
    flags=getattr(subprocess,'CREATE_NO_WINDOW',0)
    result=subprocess.run([str(TIC),'--cli','--skip','--fs='+str(fs),
        '--cmd=load test.tic & run & exit'],
        capture_output=True,text=True,env=env,timeout=timeout,creationflags=flags)
    output=result.stdout+result.stderr
    (ROOT/'artifacts'/(name+'.txt')).write_text(output,encoding='utf-8')
    if result.returncode or 'HANSE_FAIL:' in output or 'HANSE_OK:' not in output:
        raise RuntimeError(name+' failed: '+output[:3000])
    return output

def png(path,pixels,palette):
    def chunk(kind,data): return struct.pack('>I',len(data))+kind+data+struct.pack('>I',zlib.crc32(kind+data))
    indices=bytes(v for byte in pixels for v in (byte&15,byte>>4))
    rows=b''.join(b'\0'+indices[y*240:(y+1)*240] for y in range(136))
    path.write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>IIBBBBB',240,136,8,3,0,0,0))+
        chunk(b'PLTE',palette)+chunk(b'IDAT',zlib.compress(rows))+chunk(b'IEND',b''))

def kill_during_write(fs):
    """Terminate our own TIC process after a partial slot reached its test save file."""
    source=assemble('''
local wrote=false
function TIC()
 if not wrote then
  local old=SAVE.latest() local base=(1-old.slot)*128
  pmem(base,0) pmem(base+1,777) wrote=true
 end
 UI.render()
end
''',WORK/'kill-write.lua')
    cart=WORK/'kill-write.tic'
    pack(source,cart)
    (fs/'kill.tic').write_bytes(cart.read_bytes())
    savefile=fs/'.local'/hashlib.md5(b'hanse-etappe4-v1').hexdigest()
    initial=savefile.read_bytes()
    generations=[struct.unpack_from('<I',initial,slot*512+8)[0] for slot in (0,1)]
    target=1-generations.index(max(generations))
    log=ROOT/'artifacts/persist-killed-process.txt'
    with log.open('w',encoding='utf-8') as out:
        process=subprocess.Popen([str(TIC),'--cli','--skip','--fs='+str(fs),
            '--cmd=load kill.tic & run'],stdout=out,stderr=out,
            env=dict(os.environ,SDL_VIDEODRIVER='dummy',SDL_AUDIODRIVER='dummy'),
            creationflags=getattr(subprocess,'CREATE_NO_WINDOW',0))
        observed=False
        try:
            deadline=time.monotonic()+10
            while time.monotonic()<deadline and process.poll() is None:
                data=savefile.read_bytes()
                if len(data)==1024 and struct.unpack_from('<II',data,target*512)==(0,777):
                    observed=True
                    break
                time.sleep(0.02)
        finally:
            if process.poll() is None: process.kill()
            process.wait(timeout=5)
    if not observed: raise RuntimeError('Partial persistent write not observed before termination')
    with log.open('a',encoding='utf-8') as out:
        out.write('\nHOST: partial slot persisted; owned TIC process killed; exit='+str(process.returncode)+'\n')

DUMP='''
local function dump()
 local out={} for i=0,16319 do out[#out+1]=string.format('%02x',peek(i)) end
 trace('HANSE_SCREEN:'..table.concat(out))
 out={} for i=0,47 do out[#out+1]=string.format('%02x',peek(0x3fc0+i)) end
 trace('HANSE_PALETTE:'..table.concat(out))
end
'''

def screenshot(name,page,extra=''):
    code=DUMP+'''
local frame=0
function TIC()
 frame=frame+1
 GAME=STATE.new(true) UI.reset() UI.page='''+repr(page)+'''
 '''+extra+'''
 UI.render()
 if frame==2 then dump() trace('HANSE_OK:screen') exit() end
end
'''
    output=run(name,code)
    screen=bytes.fromhex(re.search(r'HANSE_SCREEN:([0-9a-f]+)',output)[1])
    palette=bytes.fromhex(re.search(r'HANSE_PALETTE:([0-9a-f]+)',output)[1])
    png(ROOT/'artifacts'/(name+'.png'),screen,palette)

def native_suite(name,filename,function,fields,control,data):
    """Partition oracle fixtures so diagnostics also fit one free code bank."""
    spec=(ROOT/'tests'/filename).read_text(encoding='ascii')
    trailer='\nfunction TIC() local ok,n=pcall('+function+'); trace(ok and ("HANSE_OK:"..n) or ("HANSE_FAIL:"..tostring(n))); exit() end\n'
    production=assemble().stat().st_size
    empty={key:[] for key in data}
    def source(values,controls):
        return 'REFERENCE='+lua(values)+'\n'+control+'='+str(controls).lower()+'\n'+spec+trailer
    batches=[]
    current={key:[] for key in data}
    for key in fields:
        for row in data[key]:
            current[key].append(row)
            if production+len(source(current,False))+2>=65536:
                current[key].pop()
                if not any(current.values()): raise RuntimeError('Single test fixture exceeds code bank')
                batches.append(current)
                current={k:[] for k in data}; current[key].append(row)
    if any(current.values()): batches.append(current)
    batches.append(empty)
    count=0; logs=[]
    for i,values in enumerate(batches):
        output=run(name+'-'+str(i+1),source(values,i==len(batches)-1))
        count+=int(re.search(r'HANSE_OK:(\d+)',output)[1]); logs.append(output)
    (ROOT/'artifacts'/(name+'.txt')).write_text('\n'.join(logs),encoding='utf-8')
    return count,len(batches)

if __name__=='__main__':
    from reference import generate
    data=generate()
    run('native-main-smoke','''
local mainTick=TIC local frames=0
function TIC()
 mainTick() frames=frames+1
 if frames==3 then trace('HANSE_OK:main-TIC') exit() end
end
''')
    spec=(ROOT/'tests/spec.lua').read_text(encoding='ascii')
    output=run('native-tests',spec+'''
function TIC()
 local ok,count=pcall(TEST.run)
 trace(ok and ('HANSE_OK:'..count) or ('HANSE_FAIL:'..tostring(count))) exit()
end
''')
    count=int(re.search(r'HANSE_OK:(\d+)',output)[1])
    n,base_batches=native_suite('native-economy-tests','economy.lua','ECONTEST.run',
        ['prices','trips','sales','months','events'],'ECON_CONTROL',data)
    count+=n
    n,expansion_batches=native_suite('native-expansion-tests','expansion.lua','EXPTEST.run',
        ['upgrades','purchases','assets','advancedTrips','advancedEvents','ranks'],'EXP_CONTROL',data)
    count+=n
    # Separate TIC processes; both cartridges use the same dedicated saveid and FS.
    fs=WORK/'persistence'
    run('persist-write-start',"function TIC() local ok,e=pcall(SAVE.save,STATE.new(false)); trace(ok and 'HANSE_OK:start-written' or ('HANSE_FAIL:'..e)); exit() end",fs)
    verify="""
function TIC()
 local ok,s=pcall(SAVE.load)
 local expected=STATE.new(%s)
 local valid=ok and SAVE.encode(s)==SAVE.encode(expected)
 trace(valid and 'HANSE_OK:restart-verified' or ('HANSE_FAIL:'..tostring(s))) exit()
end
"""
    run('persist-read-start',verify%'false',fs)
    run('persist-write-expanded',"function TIC() local ok,e=pcall(SAVE.save,STATE.new(true)); trace(ok and 'HANSE_OK:expanded-written' or ('HANSE_FAIL:'..e)); exit() end",fs)
    run('persist-read-expanded',verify%'true',fs)
    # Invalidate the newer slot and write part of the replacement, then end process.
    run('persist-interrupted-write',"function TIC() local old=SAVE.latest(); local base=(1-old.slot)*128; pmem(base,0); pmem(base+1,777); trace('HANSE_OK:partial-write'); exit() end",fs)
    run('persist-read-after-interruption',verify%'true',fs)
    # Populate two valid slots, then kill the actual process during partial replacement.
    run('persist-before-kill-start',"function TIC() SAVE.save(STATE.new(false)); trace('HANSE_OK:start'); exit() end",fs)
    run('persist-before-kill-expanded',"function TIC() SAVE.save(STATE.new(true)); trace('HANSE_OK:expanded'); exit() end",fs)
    kill_during_write(fs)
    run('persist-read-after-kill',verify%'true',fs)
    voyage=WORK/'voyage-persistence'
    run('persist-write-voyage',"function TIC() local s=ECON.build(STATE.new(false),2); s=ECON.dispatch(s,{1,2},2,100); SAVE.save(s); trace('HANSE_OK:voyage'); exit() end",voyage)
    run('persist-read-voyage',"function TIC() local s=ECON.build(STATE.new(false),2); s=ECON.dispatch(s,{1,2},2,100); local expected=ECON.month(s,function() end); local actual=ECON.month(SAVE.load(),function() end); trace(SAVE.encode(expected)==SAVE.encode(actual) and 'HANSE_OK:journey-restart' or 'HANSE_FAIL:journey'); exit() end",voyage)
    mixed_source="""
local function mixed()
 local s=STATE.new(false) s.money=1000000
 s=ECON.invest(s,'upgrade',{target=1}) s=ECON.invest(s,'upgrade',{target=1})
 for city=2,8 do s=ECON.build(s,city) s=ECON.invest(s,'upgrade',{target=city}) s=ECON.invest(s,'upgrade',{target=city}) end
 for id=4,32 do s=ECON.invest(s,'buy',{kind=(id-1)%3+1}) end
 for _,v in ipairs(s.ships) do
  for level=1,v.id%4 do s=ECON.invest(s,'gunsBuy',{ids={v.id}}) end
  s=ECON.dispatch(s,{v.id},(v.id%7)+2,DATA.types[v.kind].Ladung,v.id%2==0)
 end
 return s
end
"""
    mixed_fs=WORK/'mixed-32-persistence'
    run('persist-write-mixed-32',mixed_source+"function TIC() SAVE.save(mixed()); trace('HANSE_OK:mixed-written'); exit() end",mixed_fs)
    run('persist-read-mixed-32',mixed_source+"function TIC() local expected=ECON.month(mixed(),function() end); local actual=ECON.month(SAVE.load(),function() end); trace(SAVE.encode(expected)==SAVE.encode(actual) and 'HANSE_OK:mixed-restart' or 'HANSE_FAIL:mixed'); exit() end",mixed_fs)
    screenshot('screen-map','map')
    screenshot('screen-fleet','fleet','UI.cursors.fleet=32 UI.marks.fleet[32]=true')
    screenshot('screen-stock','stock','UI.cursors.stock=14 UI.marks.stock[14]=true')
    screenshot('screen-port','port','UI.port=8')
    screenshot('screen-help','help')
    screenshot('screen-menu','menu','UI.cursors.menu=7')
    screenshot('screen-money','map','GAME.money=math.mininteger')
    screenshot('screen-start','start',"GAME=STATE.new(false) UI.started=false UI.canContinue=false UI.cursors.start=2 UI.startMessage='Noch keine Sicherung'")
    screenshot('screen-trip','fleet',"GAME=ECON.build(STATE.new(false),2) UI.port=2 UI.action('confirm') UI.action('confirm')")
    screenshot('screen-sale','stock',"GAME=ECON.build(STATE.new(false),2) GAME=ECON.dispatch(GAME,{1},2,100) GAME=ECON.month(GAME,function() end) UI.cursors.stock=1 UI.action('confirm')")
    screenshot('screen-report','map',"GAME=ECON.build(STATE.new(false),2) GAME=ECON.dispatch(GAME,{1},2,100) local report GAME,report=ECON.month(GAME,function() end) UI.dialog={'Monatsbericht','',kind='report',lines=report,offset=1}")
    screenshot('screen-company','firm')
    screenshot('screen-purchase','firm',"GAME=STATE.new(false) UI.purchaseMenu()")
    screenshot('screen-upgrade','map',"GAME=STATE.new(false) UI.port=2 GAME=ECON.build(GAME,2) UI.officeMenu() UI.action('confirm')")
    screenshot('screen-manufacture','map',"UI.port=2 UI.manufacture=true")
    screenshot('screen-equipment','fleet',"GAME=STATE.new(false) GAME.money=10000 UI.marks.fleet[1]=true UI.marks.fleet[2]=true UI.investment('gunsBuy',{ids={1,2}})")
    report={'result':'passed','native_checks':count,'runtime':'TIC-80 1.3.1',
       'process_restart_checks':6,'forced_process_termination':True,
       'screenshots':16,'save_bytes':432,'reserve_per_slot':80,'oracle_batches':base_batches+expansion_batches}
    (ROOT/'artifacts/runtime-tests.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
    print(json.dumps(report))
