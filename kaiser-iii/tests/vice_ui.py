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

ROOT = Path(__file__).resolve().parents[1]
VICE_ROOT = Path(os.environ.get('KAISER_VICE_DIR') or ROOT / 'tools/vice').resolve()
VICE = VICE_ROOT / 'bin/x64sc.exe'
OUT = ROOT / 'build/vice'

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
        self.sock.settimeout(2)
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
        deadline=time.monotonic()+timeout
        while time.monotonic()<deadline:
            text=self.screen()
            if expected in text and text.splitlines()[23].strip(): return text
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
        assert 'JAHR  1 / 30' in text
        m.keys('6'); m.wait('DIE FUENF KURFUERSTEN'); m.snapshot('council.png')
        print('VICE UI: boot, new game, preview, year, disk save/load PASS',flush=True)
        m.keys('Z'); m.wait('DER JAHRESANFANG')
        # Exercise all three slots and alternate generations on real drive 8.
        for slot in '1231':
            m.keys('S'); m.wait('SPIEL SPEICHERN'); m.keys(slot); m.wait('BITTE BESTAETIGEN')
            m.keys('J'); m.wait('SPIELSTAND GESICHERT',60); m.keys('\r'); m.wait('DER JAHRESANFANG')
        # Complete all 30 years through real human-facing screens and inputs.
        for year in range(1,31):
            text=m.wait('DER JAHRESANFANG')
            assert f'JAHR {year:2} / 30' in text
            m.keys('\r'); m.wait('SPIELERWECHSEL'); m.keys('\r'); m.wait('1 STEUERN')
            if year==1:
                m.keys('5'); m.wait('BAUVORHABEN'); m.snapshot('buildings.png')
                m.keys('2'); m.wait('1 STEUERN')
                m.keys('1'); m.wait('STEUERSATZ IN PROZENT'); m.keys('15\r'); m.wait('1 STEUERN')
                assert '15%' in m.screen()
            m.keys('\r'); m.wait('BITTE BESTAETIGEN')
            started=time.monotonic()
            m.keys('J'); m.wait('WETTER:',45)
            if year==1:
                elapsed=time.monotonic()-started
                (OUT/'pal-time.txt').write_text(f'3 AI + settlement + UI/report, PAL no warp: {elapsed:.3f} seconds\n')
                print(f'VICE PAL without warp: {elapsed:.3f}s (includes monitor and screen overhead)',flush=True)
                assert elapsed<5.0
            if year==30: m.snapshot('year30.png')
            m.keys('\r')
            if year%10==0: print(f'VICE singleplayer: {year}/30 years',flush=True)
        m.wait('KAISERWAHL - DAS ERGEBNIS'); m.snapshot('election.png')
        m.keys('\r'); m.wait('DIE KRONE DES REICHES'); m.snapshot('winner.png')
        m.keys('\r'); m.wait('NEUES SPIEL')
        # Four humans: verify every handover and private decision screen.
        m.keys('1'); m.wait('ANZAHL MENSCHLICHER SPIELER'); m.keys('4\r'); m.wait('DER JAHRESANFANG')
        m.keys('\r')
        for name in ('ADLERFELS','LINDENAU','FALKENMARK','ROSENHEIM'):
            text=m.wait('SPIELERWECHSEL'); assert name in text
            m.keys('\r'); text=m.wait('1 STEUERN'); assert name in text
            m.keys('\r'); m.wait('BITTE BESTAETIGEN'); m.keys('J')
        for name in ('ADLERFELS','LINDENAU','FALKENMARK','ROSENHEIM'):
            text=m.wait('WETTER:',45); assert name in text
            m.keys('\r')
        m.wait('DER JAHRESANFANG')
        print('VICE full singleplayer, election, four-human handover, three slots: PASS',flush=True)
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
    if '--storage-only' in sys.argv: fixture()
    else: smoke()
    saved=OUT/'saved-test.d64'
    shutil.copyfile(OUT/'ui-test.d64',saved)
    disk_failure(saved,True,'DISKETTE SCHREIBGESCHUETZT')
    c1541=VICE.with_name('c1541.exe')
    full=OUT/'full-test.d64'; shutil.copyfile(saved,full)
    listing=subprocess.check_output([str(c1541),'-attach',str(full),'-list']).decode('latin1')
    blocks=int(re.search(r'(\d+) blocks free',listing)[1])
    filler=OUT/'filler.bin'; filler.write_bytes(bytes(blocks*254))
    subprocess.run([str(c1541),'-attach',str(full),'-write',str(filler),'filler'],check=True,stdout=subprocess.DEVNULL)
    disk_failure(full,False,'DISKETTE VOLL')
