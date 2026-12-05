"""Exercise the actual C64 UI through VICE's documented monitor interface.
Only the private test image is written. No operating-system UI injection.
"""
from pathlib import Path
import os
import re
import shutil
import socket
import struct
import subprocess
import time
import zlib
import sys
import binascii

ROOT = Path(__file__).resolve().parents[1]
VICE_ROOT = Path(os.environ.get('KAISER_VICE_DIR') or ROOT / 'tools/vice').resolve()
VICE = VICE_ROOT / 'bin/x64sc.exe'
OUT = ROOT / 'build/vice'
LEGACY_IMAGE = Path(os.environ.get('KAISER_LEGACY_IMAGE') or OUT / 'legacy-v1-original.d64').resolve()
NAMES = ('ADLERFELS', 'LINDENAU', 'FALKENMARK', 'ROSENHEIM')

class Monitor:
    def __init__(self, image=None, port=6513, launch=True, readonly=False):
        self.port = port
        self.proc = None
        self.log = None
        if launch:
            target = OUT / 'ui-test.d64'
            shutil.copyfile(image or ROOT / 'dist/KaiserIII.d64', target)
            self.log = (OUT / 'vice.log').open('w')
            startup = subprocess.STARTUPINFO()
            startup.dwFlags |= subprocess.STARTF_USESHOWWINDOW
            startup.wShowWindow = 0
            self.proc = subprocess.Popen([
                str(VICE), '-default', '-pal', '-minimized', '+sound',
                '+confirmonexit', '+saveres', '-drive8type', '1541', '-drive8truedrive',
                '+autostart-handle-tde', '-autostart-warp', '+warp',
                '-binarymonitor', '-binarymonitoraddress', f'ip4://127.0.0.1:{port}',
                *(['-attach8ro'] if readonly else []),
                '-autostart', str(target)], cwd=ROOT, stdout=self.log, stderr=self.log,
                startupinfo=startup)
        deadline=time.monotonic()+20
        while True:
            try:
                self.sock=socket.create_connection(('127.0.0.1',port),timeout=2)
                break
            except OSError:
                if time.monotonic()>deadline: raise
                time.sleep(.2)
        # GTK/DirectX initialization can outlast the socket's early accept.
        # A two-second receive timeout races the first monitor response.
        self.sock.settimeout(20)
        self.request_id=0

    def receive(self, length):
        data=b''
        while len(data)<length:
            chunk=self.sock.recv(length-len(data))
            if not chunk: raise RuntimeError('Monitor disconnected')
            data+=chunk
        return data

    def command(self, command, body=b''):
        self.request_id+=1
        self.sock.sendall(struct.pack('<BBIIB',2,2,len(body),self.request_id,command)+body)
        while True:
            header=self.receive(12)
            stx,version,length,typ,err,request=struct.unpack('<BBIBBI',header)
            assert stx==2 and version==2
            data=self.receive(length)
            if request==self.request_id:
                if err: raise RuntimeError((command,err,data))
                return data

    def run(self):
        self.command(0xaa)
        time.sleep(.04)

    def memory(self, start, end):
        data=self.command(1,struct.pack('<BHHBH',0,start,end,0,0))
        return data[2:]

    def resource(self, name, value):
        name=name.encode('ascii')
        self.command(0x52,bytes([1,len(name)])+name+b'\x04'+struct.pack('<I',value))

    def raster(self):
        if not hasattr(self,'raster_id'):
            data=self.command(0x83,b'\x00'); pos=2
            for _ in range(struct.unpack_from('<H',data)[0]):
                size=data[pos]; rid,bits,length=data[pos+1:pos+4]
                if data[pos+4:pos+4+length]==b'LIN': self.raster_id=rid
                pos+=size+1
        data=self.command(0x31,b'\x00'); pos=2
        for _ in range(struct.unpack_from('<H',data)[0]):
            size=data[pos]
            if data[pos+1]==self.raster_id: return struct.unpack_from('<H',data,pos+2)[0]
            pos+=size+1
        raise AssertionError('Missing LIN register')

    def step(self, count):
        self.command(0x71,struct.pack('<BH',0,count))
        while True:
            stx,version,length,typ,err,request=struct.unpack('<BBIBBI',self.receive(12))
            self.receive(length)
            if typ==0x62: return

    def screen(self):
        data=self.memory(0x400,0x7e7)
        assert len(data)==1000
        def char(n):
            n &= 127
            if n<32: return chr(n+64)
            if n<64: return chr(n)
            if 65<=n<=90: return chr(n)
            return '.'
        text='\n'.join(''.join(char(v) for v in data[i:i+40]) for i in range(0,1000,40))
        return text

    def wait(self, expected, timeout=25):
        choices=(expected,) if isinstance(expected,str) else expected
        deadline=time.monotonic()+timeout
        while time.monotonic()<deadline:
            text=self.screen()
            if any(choice in text for choice in choices) and text.splitlines()[23].strip(): return text
            self.run()
            time.sleep(.1)
        (OUT/'failure-screen.txt').write_text(text)
        self.snapshot('failure.png')
        raise AssertionError(f'Missing {expected!r}\n{text}')

    def keys(self, keys):
        raw=keys.encode('ascii')
        self.command(0x72,bytes([len(raw)])+raw)
        self.run()

    def snapshot(self, name):
        self.run(); time.sleep(.08); self.screen() # Finish the VIC-II frame.
        # Display Get exposes the VIC-II work buffer, not the last presented
        # frame. Stop in the lower border so every visible text row is rendered.
        for _ in range(60):
            if 280<=self.raster()<=300: break
            self.step(300)
        else: raise AssertionError('Could not align VIC-II capture')
        data=self.command(0x84,b'\x01\x00')
        fieldlen,width,height,x,y,iw,ih,bpp=struct.unpack_from('<IHHHHHHB',data)
        length=struct.unpack_from('<I',data,fieldlen)[0]
        pixels=data[fieldlen+4:fieldlen+4+length]
        assert bpp==8 and len(pixels)==width*height, (fieldlen,width,height,len(pixels))
        rawpalette=self.command(0x91,b'\x01')
        count=struct.unpack_from('<H',rawpalette)[0]
        palette=[]; pos=2
        for _ in range(count):
            size=rawpalette[pos]; palette.append(rawpalette[pos+1:pos+4]); pos+=size+1
        # VIC-II debug pixels include foreground flags above the four color bits.
        rows=b''.join(b'\x00'+b''.join(palette[p & 15] for p in pixels[row*width:(row+1)*width]) for row in range(height))
        def chunk(kind,content):
            return struct.pack('>I',len(content))+kind+content+struct.pack('>I',zlib.crc32(kind+content))
        png=b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>IIBBBBB',width,height,8,2,0,0,0))+chunk(b'IDAT',zlib.compress(rows))+chunk(b'IEND',b'')
        (OUT/name).write_bytes(png)
        (OUT/(Path(name).stem+'.txt')).write_text(self.screen())

    def close(self):
        try: self.command(0xbb)
        except (OSError,RuntimeError): pass
        self.sock.close()
        if self.proc:
            try: self.proc.wait(timeout=5)
            except subprocess.TimeoutExpired: self.proc.terminate(); self.proc.wait(timeout=5)
        if self.log: self.log.close()

def tax_input():
    m=Monitor()
    try:
        m.wait('NEUES SPIEL'); m.keys('1'); m.wait('ANZAHL MENSCHLICHER SPIELER')
        m.keys('\r'); m.wait('DER JAHRESANFANG')
        m.keys('\r'); m.wait('SPIELERWECHSEL'); m.keys('\r'); m.wait('1 STEUERN')
        m.keys('1'); m.wait('STEUERSATZ IN PROZENT'); m.keys('18\r')
        assert '18%' in m.wait('1 STEUERN')
        m.snapshot('tax-18-orders.png')
        m.keys('7'); assert 'STEUERN 180 ' in m.wait('VORSCHAU - SCHAETZUNG')
        m.snapshot('tax-18-preview.png')
        m.keys('\r'); m.wait('1 STEUERN')
        m.keys('\r'); m.wait('BITTE BESTAETIGEN'); m.keys('J'); m.wait('WETTER:',45)
        m.keys('\r'); m.wait('DER JAHRESANFANG')
        print('VICE: 18% retained, preview tax 180, confirmed year completed: PASS',flush=True)
    finally: m.close()

def year_header(text, year, years=60):
    assert f'JAHR {year:2} / {years}' in text.splitlines()[0], text
    assert not text.splitlines()[24].strip(), 'Text overflows into row 25:\n'+text

def save_slot(m, slot):
    m.keys('S'); m.wait('SPIEL SPEICHERN'); m.keys(str(slot)); m.wait('BITTE BESTAETIGEN')
    m.keys('J'); m.wait('SPIELSTAND GESICHERT',60); m.keys('\r'); m.wait('DER JAHRESANFANG')

def election_pages(m, first, prefix):
    text=m.wait('KAISERWAHL - DAS ERGEBNIS')
    year_header(text,30 if first else 60)
    m.snapshot(prefix+'-election.png')
    m.keys('\r'); crown=m.wait('DIE KRONE DES REICHES')
    year_header(crown,30 if first else 60)
    m.snapshot(prefix+'-winner.png')
    winners={name for i,name in enumerate(NAMES) if 'KAISERWUERDE' in crown.splitlines()[6+i*3]}
    assert winners, crown
    m.keys('\r')
    if first:
        m.wait('DER ERBE UEBERNIMMT'); m.keys('\r'); year_header(m.wait('DER JAHRESANFANG'),31)
    else:
        text=m.wait('DIE BILANZ DER DYNASTIEN'); year_header(text,60)
        m.snapshot(prefix+'-dynasty.png'); m.keys('\r'); m.wait('NEUES SPIEL')
    return crown,winners

def advance_report(m, year, expected_next, prefix=None):
    m.keys('\r')
    text=m.wait(('DAS KAISERAMT',expected_next,'KAISERWAHL - DAS ERGEBNIS'),45)
    if 'DAS KAISERAMT' not in text: return False
    year_header(text,year)
    assert 'KAISERZULAGE:' in text and 'HOFSTAAT:' in text, text
    if prefix: m.snapshot(prefix+'.png')
    m.keys('\r'); m.wait((expected_next,'KAISERWAHL - DAS ERGEBNIS'),45)
    return True

def disk_file(image, name, label):
    target=OUT/(label+'.seq')
    target.unlink(missing_ok=True)
    result=subprocess.run([str(VICE.with_name('c1541.exe')),'-attach',str(image),'-read',name+',s',str(target)],
                          capture_output=True,text=True)
    assert result.returncode==0 and target.is_file(), result.stdout+result.stderr
    return target.read_bytes()

def check_wire(data, version, size):
    assert len(data)==size and data[:4]==b'K3SV' and data[4]==version
    assert struct.unpack_from('<H',data,5)[0]==size
    assert binascii.crc_hqx(data[:-2],0xffff)==struct.unpack_from('<H',data,size-2)[0]

def check_saved_image(image):
    for name in ('k3-1-a','k3-1-b','k3-2-a','k3-3-a','k3-3-b'):
        data=disk_file(image,name,'v3-'+name)
        check_wire(data,3,237)
    succession=disk_file(image,'k3-3-b','v3-succession')
    assert succession[11]==31 and succession[208]==60 and succession[225]!=0
    print('VICE disk files: all three slots, alternating generations, 237-byte v3 CRC and saved first election: PASS',flush=True)

def smoke():
    m=Monitor()
    try:
        m.wait('NEUES SPIEL'); m.snapshot('title.png')
        m.keys('1'); m.wait('ANZAHL MENSCHLICHER SPIELER')
        m.keys('\r'); m.wait('DER JAHRESANFANG'); m.snapshot('year.png')
        m.keys('S'); m.wait('SPIEL SPEICHERN')
        m.keys('1'); m.wait('BITTE BESTAETIGEN')
        m.keys('J'); m.wait('SPIELSTAND GESICHERT',60); m.snapshot('saved.png')
        m.keys('\r'); m.wait('DER JAHRESANFANG')
        m.keys('\r'); m.wait('SPIELERWECHSEL')
        m.keys('\r'); m.wait('1 STEUERN'); m.snapshot('orders.png')
        m.keys('7'); m.wait('VORSCHAU - SCHAETZUNG'); m.snapshot('forecast.png')
        m.keys('\r'); m.wait('1 STEUERN')
        m.keys('\r'); m.wait('BITTE BESTAETIGEN')
        m.keys('J'); m.wait('WETTER:',45); m.snapshot('report.png')
        m.keys('\r'); m.wait('DER JAHRESANFANG')
        m.keys('L'); m.wait('SPIEL LADEN')
        m.keys('1'); m.wait('BITTE BESTAETIGEN')
        m.keys('J'); m.wait('SPIELSTAND GELADEN',60)
        m.keys('\r'); text=m.wait('DER JAHRESANFANG')
        year_header(text,1)
        m.keys('6'); m.wait('DIE FUENF KURFUERSTEN'); m.snapshot('council.png')
        print('VICE UI: boot, new game, preview, year, disk save/load PASS',flush=True)
        m.keys('Z'); m.wait('DER JAHRESANFANG')
        # Exercise all three slots and alternate generations on real drive 8.
        for slot in '1231':
            m.keys('S'); m.wait('SPIEL SPEICHERN'); m.keys(slot); m.wait('BITTE BESTAETIGEN')
            m.keys('J'); m.wait('SPIELSTAND GESICHERT',60); m.keys('\r'); m.wait('DER JAHRESANFANG')
        # Complete all 60 years through real human-facing screens and inputs.
        imperial_seen=False
        for year in range(1,61):
            text=m.wait('DER JAHRESANFANG')
            year_header(text,year)
            m.keys('\r'); m.wait('SPIELERWECHSEL'); m.keys('\r'); m.wait('1 STEUERN')
            if year==1:
                m.keys('5'); m.wait('BAUVORHABEN'); m.snapshot('buildings.png')
                m.keys('2'); m.wait('1 STEUERN')
                m.keys('1'); m.wait('STEUERSATZ IN PROZENT'); m.keys('15\r'); m.wait('1 STEUERN')
                assert '15%' in m.screen()
            m.keys('\r'); m.wait('BITTE BESTAETIGEN')
            started=time.monotonic()
            m.keys('J'); year_header(m.wait('WETTER:',45),year)
            if year==1:
                elapsed=time.monotonic()-started
                (OUT/'pal-time.txt').write_text(f'3 AI + settlement + UI/report, PAL no warp: {elapsed:.3f} seconds\n')
                print(f'VICE PAL without warp: {elapsed:.3f}s (includes monitor and screen overhead)',flush=True)
                assert elapsed<5.0
                # Only this first year is a PAL timing measurement. Fast-forward
                # the remaining UI regression without changing game state.
                m.resource('Speed',1000)
            if year in (30,60): m.snapshot(f'year{year}.png')
            imperial_seen=advance_report(m,year,'DER JAHRESANFANG','singleplayer-court' if not imperial_seen else None) or imperial_seen
            if year==30:
                first,_=election_pages(m,True,'first')
                # Slot 2 deliberately retains only one generation for the full
                # disk test. Slot 3 exercises succession persistence and reload.
                save_slot(m,3)
                m.keys('L'); m.wait('SPIEL LADEN'); m.keys('3'); m.wait('BITTE BESTAETIGEN')
                m.keys('J'); m.wait('SPIELSTAND GELADEN',60); m.keys('\r')
                resumed,_=election_pages(m,True,'resumed-first')
                assert resumed==first, 'Reload changed the first election'
            if year%10==0: print(f'VICE singleplayer: {year}/60 years',flush=True)
        election_pages(m,False,'final')
        # Four humans: verify every handover and private decision screen.
        m.keys('1'); m.wait('ANZAHL MENSCHLICHER SPIELER'); m.keys('4\r'); m.wait('DER JAHRESANFANG')
        m.keys('\r')
        for name in NAMES:
            text=m.wait('SPIELERWECHSEL'); assert name in text
            m.keys('\r'); text=m.wait('1 STEUERN'); assert name in text
            m.keys('\r'); m.wait('BITTE BESTAETIGEN'); m.keys('J')
        for name in NAMES:
            text=m.wait('WETTER:',45); assert name in text
            m.keys('\r')
        m.wait('DER JAHRESANFANG')
        print('VICE full 60-year singleplayer, both elections, succession reload, dynasty balance, four-human handover: PASS',flush=True)
    finally:
        m.close()

def disk_failure(image, readonly, expected):
    m=Monitor(image=image,readonly=readonly)
    try:
        m.wait('NEUES SPIEL'); m.keys('2'); m.wait('SPIEL LADEN')
        m.keys('1'); m.wait('SPIELSTAND GELADEN',60); m.keys('\r'); m.wait('DER JAHRESANFANG')
        m.keys('S'); m.wait('SPIEL SPEICHERN'); m.keys('2'); m.wait('BITTE BESTAETIGEN')
        m.snapshot('save-confirm.png')
        m.keys('J'); m.wait(expected,60); m.snapshot('protected.png' if readonly else 'full.png')
        m.keys('\r'); m.wait('DER JAHRESANFANG')
        m.keys('L'); m.wait('SPIEL LADEN'); m.keys('2'); m.wait('BITTE BESTAETIGEN')
        m.keys('J'); m.wait('SPIELSTAND GELADEN',60)
        print(f'VICE {expected}; previous save still readable: PASS',flush=True)
    finally: m.close()

def fixture():
    m=Monitor()
    try:
        m.wait('NEUES SPIEL'); m.keys('1'); m.wait('ANZAHL MENSCHLICHER SPIELER')
        m.keys('\r'); m.wait('DER JAHRESANFANG')
        for slot in '12':
            m.keys('S'); m.wait('SPIEL SPEICHERN'); m.keys(slot); m.wait('BITTE BESTAETIGEN')
            m.keys('J'); m.wait('SPIELSTAND GESICHERT',60)
            m.keys('\r'); m.wait('DER JAHRESANFANG')
    finally: m.close()

def observer_court():
    """Reach an imperial year via actual AI turns, guaranteeing royal reports."""
    m=Monitor()
    try:
        m.wait('NEUES SPIEL'); m.resource('Speed',1000); m.keys('4')
        crowned=set(); reported=set()
        for year in range(1,32):
            year_header(m.wait('DER JAHRESANFANG'),year)
            m.keys('\r')
            for index,name in enumerate(NAMES):
                text=m.wait('WETTER:',45); year_header(text,year)
                assert name in text.splitlines()[2], text
                next_page='WETTER:' if index<3 else 'DER JAHRESANFANG'
                royal=advance_report(m,year,next_page,f'observer-court-{index}' if year==31 else None)
                if year==31 and royal: reported.add(name)
            if year==30:
                _,crowned=election_pages(m,True,'observer-first')
            if year%10==0: print(f'VICE observer: {year}/31 years',flush=True)
        assert reported==crowned and reported, (reported,crowned)
        year_header(m.wait('DER JAHRESANFANG'),32)
        print('VICE observer: every crowned house receives allowance/court report in year31, correct header, next year reachable: PASS',flush=True)
    finally: m.close()

def legacy_load():
    """Create a genuine v1 UI save, upgrade only its program, load with v3."""
    assert LEGACY_IMAGE.is_file(), f'Legacy image missing: {LEGACY_IMAGE}'
    m=Monitor(image=LEGACY_IMAGE)
    try:
        m.wait('NEUES SPIEL'); m.resource('Speed',1000)
        m.keys('1'); m.wait('ANZAHL MENSCHLICHER SPIELER'); m.keys('\r')
        year_header(m.wait('DER JAHRESANFANG'),1,30)
        m.keys('\r'); m.wait('SPIELERWECHSEL'); m.keys('\r'); m.wait('1 STEUERN')
        m.keys('\r'); m.wait('BITTE BESTAETIGEN'); m.keys('J'); m.wait('WETTER:',45)
        m.keys('\r'); year_header(m.wait('DER JAHRESANFANG'),2,30)
        save_slot(m,1)
        m.keys('1'); old_land=m.wait('ZUFRIEDENHEIT'); m.snapshot('legacy-v1-land.png')
    finally: m.close()
    legacy_saved=OUT/'legacy-v1-saved.d64'
    shutil.copyfile(OUT/'ui-test.d64',legacy_saved)
    old=disk_file(legacy_saved,'k3-1-a','legacy-original')
    check_wire(old,1,210); assert old[11]==2
    upgraded=OUT/'legacy-v3-upgrade.d64'
    shutil.copyfile(legacy_saved,upgraded)
    # Replace only the executable on the private fixture; all SEQ save bytes
    # are left exactly as written by the old program's actual disk UI.
    result=subprocess.run([str(VICE.with_name('c1541.exe')),'-attach',str(upgraded),
                           '-delete','kaiser iii','-write',str(ROOT/'dist/kaiser3.prg'),'kaiser iii'],
                          capture_output=True,text=True)
    assert result.returncode==0, result.stdout+result.stderr
    assert disk_file(upgraded,'k3-1-a','legacy-before-load')==old
    m=Monitor(image=upgraded)
    try:
        text=m.wait('NEUES SPIEL'); assert '60 JAHRE' in text
        m.resource('Speed',1000); m.keys('2'); m.wait('SPIEL LADEN'); m.keys('1')
        m.wait('SPIELSTAND GELADEN',60); m.keys('\r'); year_header(m.wait('DER JAHRESANFANG'),2)
        m.keys('1'); migrated=m.wait('ZUFRIEDENHEIT'); m.snapshot('legacy-v3-land.png')
        # Header/capacity labels changed in v3, economic values did not.
        for row in (7,9,11,13,16,17,18,19):
            assert migrated.splitlines()[row]==old_land.splitlines()[row], (row,migrated,old_land)
        m.keys('\r'); m.wait('DER JAHRESANFANG'); save_slot(m,1)
        m.keys('L'); m.wait('SPIEL LADEN'); m.keys('1'); m.wait('BITTE BESTAETIGEN')
        m.keys('J'); m.wait('SPIELSTAND GELADEN',60); m.keys('\r'); year_header(m.wait('DER JAHRESANFANG'),2)
    finally: m.close()
    renewed=disk_file(OUT/'ui-test.d64','k3-1-b','legacy-migrated')
    check_wire(renewed,3,237)
    assert renewed[11:208]==old[11:208], 'Migration changed existing world or RNG'
    assert renewed[208]==60 and renewed[209]==1 and renewed[210:235]==bytes(25)
    print('VICE legacy: genuine v1 210-byte save, v3 load with unchanged assets/RNG, migration to237 bytes and reload: PASS',flush=True)

def screenshots():
    m=Monitor()
    try:
        m.wait('NEUES SPIEL'); m.snapshot('title.png')
        m.keys('1'); m.wait('ANZAHL MENSCHLICHER SPIELER'); m.keys('\r'); m.wait('DER JAHRESANFANG'); m.snapshot('year.png')
        m.keys('6'); m.wait('DIE FUENF KURFUERSTEN'); m.snapshot('council.png'); m.keys('Z'); m.wait('DER JAHRESANFANG')
        m.keys('\r'); m.wait('SPIELERWECHSEL'); m.keys('\r'); m.wait('1 STEUERN'); m.snapshot('orders.png')
        m.keys('5'); m.wait('BAUVORHABEN'); m.snapshot('buildings.png'); m.keys('Z'); m.wait('1 STEUERN')
        m.keys('7'); m.wait('VORSCHAU - SCHAETZUNG'); m.snapshot('forecast.png'); m.keys('\r'); m.wait('1 STEUERN')
        m.keys('\r'); m.wait('BITTE BESTAETIGEN'); m.keys('J'); m.wait('WETTER:'); m.snapshot('report.png')
        print('VIC-II captures aligned to lower border: PASS',flush=True)
    finally: m.close()

if __name__=='__main__':
    if not VICE.is_file():
        sys.exit(f'VICE fehlt: {VICE}. Siehe docs/ENTWICKLUNG.md.')
    OUT.mkdir(parents=True, exist_ok=True)
    if '--tax-only' in sys.argv:
        tax_input(); sys.exit(0)
    if '--screenshots' in sys.argv:
        screenshots(); sys.exit(0)
    if '--observer-only' in sys.argv:
        observer_court(); sys.exit(0)
    if '--legacy-only' in sys.argv:
        legacy_load(); sys.exit(0)
    saved=OUT/'saved-test.d64'
    if '--after-smoke' not in sys.argv:
        if '--storage-only' in sys.argv: fixture()
        else: smoke()
        shutil.copyfile(OUT/'ui-test.d64',saved)
    else: assert saved.is_file(), f'Completed smoke fixture missing: {saved}'
    if '--storage-only' not in sys.argv: check_saved_image(saved)
    disk_failure(saved,True,'DISKETTE SCHREIBGESCHUETZT')
    c1541=VICE.with_name('c1541.exe')
    full=OUT/'full-test.d64'; shutil.copyfile(saved,full)
    listing=subprocess.check_output([str(c1541),'-attach',str(full),'-list']).decode('latin1')
    blocks=int(re.search(r'(\d+) blocks free',listing)[1])
    filler=OUT/'filler.bin'; filler.write_bytes(bytes(blocks*254))
    subprocess.run([str(c1541),'-attach',str(full),'-write',str(filler),'filler'],check=True,stdout=subprocess.DEVNULL)
    disk_failure(full,False,'DISKETTE VOLL')
    if '--storage-only' not in sys.argv:
        observer_court()
        if LEGACY_IMAGE.is_file(): legacy_load()
        else: print(f'VICE legacy test skipped: set KAISER_LEGACY_IMAGE to an original v1 D64 ({LEGACY_IMAGE} missing)',flush=True)
