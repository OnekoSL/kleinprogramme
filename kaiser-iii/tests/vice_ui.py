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
import json

ROOT = Path(__file__).resolve().parents[1]
VICE_ROOT = Path(os.environ.get('KAISER_VICE_DIR') or ROOT / 'tools/vice').resolve()
VICE = VICE_ROOT / 'bin/x64sc.exe'
OUT = ROOT / 'build/vice'
LEGACY_IMAGE = Path(os.environ.get('KAISER_LEGACY_IMAGE') or OUT / 'legacy-v1-original.d64').resolve()
LEGACY_V3_IMAGE = Path(os.environ.get('KAISER_LEGACY_V3_IMAGE') or OUT / 'legacy-v3-original.d64').resolve()
LEGACY_V4_IMAGE = Path(os.environ.get('KAISER_LEGACY_V4_IMAGE') or OUT / 'legacy-v4-original.d64').resolve()
LEGACY_V5_IMAGE = Path(os.environ.get('KAISER_LEGACY_V5_IMAGE') or OUT / 'legacy-v5-original.d64').resolve()
LEGACY_V6_IMAGE = Path(os.environ.get('KAISER_LEGACY_V6_IMAGE') or OUT / 'legacy-v6-original.d64').resolve()
LEGACY_V7_IMAGE = Path(os.environ.get('KAISER_LEGACY_V7_IMAGE') or ROOT / 'build/actions-v8/v7-baseline/KaiserIII.d64').resolve()
SAVE_VERSION, SAVE_SIZE, PLAYER_SIZE, CAMPAIGN_OFFSET = 8, 265, 50, 228
NAMES = ('ADLERFELS', 'LINDENAU', 'FALKENMARK', 'ROSENHEIM')
BUILDING_NAMES = ('KORNSPEICHER','MUEHLE','MARKTHALLE','HOSPITAL','DORF','PALAST','KIRCHE')
EVENT_NAMES = ('RUHIGES JAHR','KRANKHEIT','UNWETTERSCHAEDEN','HANDELSCHANCE','REICHE ERNTE','DUERRE',
               'ZUWANDERUNG','VORRATSSCHAEDLINGE','SCHATZFUND','RATTENPLAGE','MUEHLENBRAND','MARKTKRISE',
               'HOSPITAL UEBERLASTET','PEST IM DORF','SOZIALE UNRUHEN','HEXENVERFOLGUNG')
OBSERVED_EVENTS = {}
TACTICS = ('NICHTS TUN','INTRIGE','GELEITSCHUTZ','BOYKOTT')
ACTION_RESULTS = ('NICHTS GETAN','ABGEWEHRT','DURCHGESETZT','ZIELLIMIT: 40 TALER ERSTATTET','ZU WENIG GELD: NICHT AUSGEFUEHRT')
OBSERVED_ACTIONS = {}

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

    def wait(self, expected, timeout=25, previous=None):
        choices=(expected,) if isinstance(expected,str) else expected
        deadline=time.monotonic()+timeout
        while time.monotonic()<deadline:
            text=self.screen()
            if (text!=previous and text.splitlines()[0].strip().startswith('KAISER III')
                    and any(choice in text for choice in choices) and text.splitlines()[23].strip()): return text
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
        if 'v8' not in name:
            name='v8-'+name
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
        for invalid in ('65536','999999'):
            m.keys('1'); m.wait('STEUERSATZ IN PROZENT'); m.keys(invalid+'\r')
            m.wait('WERT AUSSERHALB DES BEREICHS.'); m.keys('Z'); m.wait('1 STEUERN')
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

def check_event_report(m,text,year):
    year_header(text,year)
    name=text.splitlines()[6].strip()
    assert name in EVENT_NAMES, 'Unknown or misplaced event name:\n'+text
    index=EVENT_NAMES.index(name)
    if index:
        money=re.search(r'EREIGNIS: ([+-]\d+) TALER / ([+-]\d+) KORN',text)
        people=re.search(r'MENSCHEN ([+-]\d+) / ZUFRIEDENHEIT ([+-]\d+)',text)
        assert money and people, 'Missing actual event deltas:\n'+text
        if name not in OBSERVED_EVENTS:
            OBSERVED_EVENTS[name]={'id':index,'year':year,'deltas':list(map(int,(*money.groups(),*people.groups())))}
            (OUT/'v8-observed-events.json').write_text(json.dumps(OBSERVED_EVENTS,indent=2)+'\n')
            if index>=9:
                m.snapshot(f'event-v8-{index}.png')
                print(f'VICE building event observed through normal play: {name}',flush=True)

def help_pages(m):
    m.keys('3')
    for title in ('SO REGIERST DU','KRISEN UND AUFSTIEG','DIE WAHL GEWINNEN','KAISERAMT UND ERBE'):
        text=m.wait(title)
        assert not text.splitlines()[24].strip(),text
        if title=='KAISERAMT UND ERBE': assert 'GEBAEUDE KOENNEN KRISEN AUSLOESEN.' in text,text
        m.keys('\r')
    m.wait('NEUES SPIEL')

def check_action_report(m,text,year):
    year_header(text,year)
    assert year%3==0,text
    tactic=next(i for i,name in enumerate(TACTICS) if f'TAKTIK: {name}' in text)
    result=next(i for i,name in enumerate(ACTION_RESULTS) if name in text)
    target=re.search(r'GEGNER: ([A-Z ]+)\n',text)[1].strip()
    fee,damage=map(int,re.search(r'EINSATZ (\d+) / SCHADEN (\d+)',text).groups())
    loss=int(re.search(r'ERLITTENER SCHADEN: (\d+)',text)[1])
    attacker=re.search(r'ANGREIFER: ([A-Z ]+)\n',text)[1].strip()
    assert fee in (0,40) and damage<=80 and loss<=80,text
    assert fee==(40 if result in (1,2) else 0),text
    if not tactic: assert result==0 and target=='KEINER' and damage==0,text
    key=f'{tactic}-{result}'
    data={'year':year,'tactic':tactic,'result':result,'target':target,'fee':fee,'damage':damage,'loss':loss,'attacker':attacker}
    if key not in OBSERVED_ACTIONS:
        OBSERVED_ACTIONS[key]=data
        (OUT/'v8-observed-actions.json').write_text(json.dumps(OBSERVED_ACTIONS,indent=2)+'\n')
        m.snapshot(f'action-v8-{key}.png')
    return data

def advance_report(m, year, expected_next, prefix=None):
    previous=m.screen()
    m.keys('\r')
    royal=False
    while True:
        text=m.wait(('AKTIONSBERICHT','FINANZBERICHT','DAS KAISERAMT',expected_next,'KAISERWAHL - DAS ERGEBNIS'),45,previous=previous)
        if 'AKTIONSBERICHT' in text:
            check_action_report(m,text,year)
        elif 'FINANZBERICHT' in text:
            year_header(text,year)
            assert 'ZINS: KREDIT' in text and 'AUTO-TILGUNG:' in text, text
            if prefix: m.snapshot(prefix+'-finance.png')
        elif 'DAS KAISERAMT' in text:
            year_header(text,year)
            assert 'KAISERZULAGE:' in text and 'HOFSTAAT:' in text, text
            if prefix: m.snapshot(prefix+'.png')
            royal=True
        else: return royal
        previous=text
        m.keys('\r')

def actions_ui():
    """Nine genuine hotseat years: secrecy, all tactics and rotating target cap."""
    m=Monitor()
    previous=(0,0,0,0)
    try:
        m.wait('NEUES SPIEL'); m.resource('Speed',1000)
        m.keys('1'); m.wait('ANZAHL MENSCHLICHER SPIELER'); m.keys('4\r'); m.wait('DER JAHRESANFANG')
        for year in range(1,10):
            phase=year%3==0
            choices=(1,2,3,0) if year==9 else (1,2,1,1)
            targets=(1,2,0,None) if year==9 else (1,0,1,1)
            m.keys('\r')
            for index,name in enumerate(NAMES):
                text=m.wait('SPIELERWECHSEL'); assert name in text,text
                assert all(other not in text for other in NAMES if other!=name),text
                m.keys('\r'); text=m.wait('1 STEUERN'); year_header(text,year)
                if phase:
                    assert 'A NICHTS TUN -> KEINER' in text,text
                    m.keys('A'); text=m.wait('GEHEIME AKTION')
                    assert '0 NICHTS TUN (0 TALER)' in text and '40 TALER' in text,text
                    if year==3 and index==0: m.snapshot('actions-v8-menu.png')
                    m.keys(str(choices[index]))
                    if choices[index]:
                        text=m.wait('GEGNER WAEHLEN'); assert name not in text,text
                        for rival in range(4):
                            if rival!=index:
                                line=text.splitlines()[5+rival*3]
                                assert NAMES[rival] in line and TACTICS[previous[rival]] in line,line
                        m.keys(str(targets[index]+1))
                    text=m.wait('1 STEUERN')
                    expected_target=NAMES[targets[index]] if targets[index] is not None else 'KEINER'
                    assert f'A {TACTICS[choices[index]]} -> {expected_target}' in text,text
                    if year==3 and index==0:
                        m.keys('7'); text=m.wait('VORSCHAU - SCHAETZUNG')
                        assert 'OHNE EREIGNISSE UND AKTIONEN.' in text,text
                        m.keys('\r'); m.wait('1 STEUERN')
                else:
                    assert not re.search(r'^\s*A .*->',text,re.M),text
                    m.keys('A'); assert '1 STEUERN' in m.wait('1 STEUERN')
                m.keys('\r'); m.wait('BITTE BESTAETIGEN'); m.keys('J')
            observed=[]
            for index,name in enumerate(NAMES):
                text=m.wait('WETTER:',45); check_event_report(m,text,year)
                assert name in text.splitlines()[2],text
                if phase:
                    m.keys('\r'); text=m.wait('AKTIONSBERICHT')
                    observed.append(check_action_report(m,text,year))
                    if year in (3,6): m.snapshot(f'actions-v8-year{year}-player{index}.png')
                advance_report(m,year,'WETTER:' if index<3 else 'DER JAHRESANFANG')
            if phase:
                assert [r['tactic'] for r in observed]==list(choices)
                if year in (3,6):
                    winner=2 if year==3 else 3
                    assert [r['result'] for r in observed]==[2 if i==winner else 1 if i==1 else 3 for i in range(4)],observed
                    assert observed[winner]['damage']==80 and observed[1]['loss']==80,observed
                    assert observed[1]['attacker']==NAMES[winner],observed
                else:
                    assert [r['result'] for r in observed]==[2,2,2,0],observed
                    assert [r['damage'] for r in observed]==[80,80,80,0],observed
                    assert [r['loss'] for r in observed]==[80,80,80,0],observed
                previous=choices
                print(f'VICE action phase year{year}: private choices, real fees/damage and target priority PASS',flush=True)
            if year==3:
                save_slot(m,1)
                m.keys('L'); m.wait('SPIEL LADEN'); m.keys('1'); m.wait('BITTE BESTAETIGEN')
                m.keys('J'); m.wait('SPIELSTAND GELADEN',60); m.keys('\r'); year_header(m.wait('DER JAHRESANFANG'),4)
        save_slot(m,1)
    finally: m.close()
    data=disk_file(OUT/'ui-test.d64','k3-1-b','v8-action-saved')
    check_wire(data,SAVE_VERSION,SAVE_SIZE)
    assert data[255:259]==bytes((1,2,3,0)) and struct.unpack_from('<I',data,259)[0]!=0
    print('VICE actions: all four choices, no action off-phase, target rotation, saved public tactics/private seed PASS',flush=True)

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
        data=disk_file(image,name,'v8-'+name)
        check_wire(data,SAVE_VERSION,SAVE_SIZE)
    succession=disk_file(image,'k3-3-b','v8-succession')
    assert succession[11]==31 and succession[CAMPAIGN_OFFSET]==60 and succession[CAMPAIGN_OFFSET+17]!=0
    print('VICE disk files: all three slots, alternating generations, 265-byte v8 CRC and saved first election: PASS',flush=True)

def finance_ui():
    """Use only normal orders to exercise savings, sales and liquidation."""
    def new(m, humans=1):
        m.wait('NEUES SPIEL'); m.resource('Speed',1000)
        m.keys('1'); m.wait('ANZAHL MENSCHLICHER SPIELER'); m.keys(str(humans)+'\r')
        m.wait('DER JAHRESANFANG')
    def plan(m):
        m.keys('\r'); m.wait('SPIELERWECHSEL'); m.keys('\r'); m.wait('1 STEUERN')
    def finance(m, loan, deposit):
        m.keys('6'); m.wait('FINANZEN')
        m.keys('1'); m.wait('KREDIT: + AUFNAHME'); m.keys(str(loan)+'\r'); m.wait('FINANZEN')
        m.keys('2'); m.wait('ANLAGE: + EINZAHLEN'); m.keys(str(deposit)+'\r'); m.wait('FINANZEN')
        m.keys('Z'); m.wait('1 STEUERN')
    def confirm(m):
        m.keys('\r'); text=m.wait(('BITTE BESTAETIGEN','AUFTRAEGE AN BUDGET'))
        assert 'BITTE BESTAETIGEN' in text, 'Unexpected order reduction:\n'+text
        m.keys('J')
    def financial_report(m, year):
        check_event_report(m,m.wait('WETTER:',45),year)
        m.keys('\r'); text=m.wait('FINANZBERICHT'); year_header(text,year)
        return text

    m=Monitor()
    try:
        new(m); plan(m)
        m.keys('5'); m.wait('BAUVORHABEN'); m.keys('1'); m.wait('1 STEUERN')
        finance(m,200,500)
        m.keys('7'); text=m.wait('VORSCHAU - SCHAETZUNG')
        assert 'KREDIT 200   ANLAGE 525' in text, text
        m.keys('\r'); m.wait('1 STEUERN'); confirm(m)
        text=financial_report(m,1)
        assert 'ZINS: KREDIT 20 / ANLAGE 25' in text, text
        assert 'AUFTRAG: KREDIT +200 / ANLAGE +500' in text, text
        m.snapshot('finance-savings.png'); m.keys('\r'); m.wait('DER JAHRESANFANG')
        plan(m)
        m.keys('5'); m.wait('BAUVORHABEN'); m.keys('V')
        text=m.wait('GEBAEUDEVERKAUF'); assert '108 TALER ERLOES' in text, text
        m.snapshot('building-sale.png'); m.keys('1'); text=m.wait('1 STEUERN')
        assert '5 VERKAUF: KORNSPEICHER' in text, text
        finance(m,-200,-100)
        m.keys('7'); text=m.wait('VORSCHAU - SCHAETZUNG')
        assert 'KREDIT 0   ANLAGE 446' in text, text
        m.keys('\r'); m.wait('1 STEUERN'); confirm(m)
        text=financial_report(m,2)
        assert 'VERKAUF: KORNSPEICHER / 108' in text, text
        assert 'ZINS: KREDIT 0 / ANLAGE 21' in text, text
        m.snapshot('finance-sale.png'); m.keys('\r'); m.wait('DER JAHRESANFANG')
        save_slot(m,1)
    finally: m.close()
    data=disk_file(OUT/'ui-test.d64','k3-1-a','finance-saved')
    check_wire(data,SAVE_VERSION,SAVE_SIZE)
    assert struct.unpack_from('<IH',data,36)==(0,446)
    assert data[44]==0, 'Sold granary survived in save'

    # Four humans ensure nobody else competes for the minimum guaranteed
    # supplies (600 grain / 30 land); no RNG or game variables are changed.
    for kind in ('savings','building'):
        m=Monitor()
        try:
            new(m,4); plan(m)
            m.keys('1'); m.wait('STEUERSATZ IN PROZENT'); m.keys('0\r'); m.wait('1 STEUERN')
            finance(m,400,640 if kind=='savings' else 0)
            m.keys('3'); m.wait('GETREIDE: + KAUF'); m.keys('600\r'); m.wait('1 STEUERN')
            if kind=='building':
                m.keys('4'); m.wait('LAND: + KAUF'); m.keys('20\r'); m.wait('1 STEUERN')
                m.keys('5'); m.wait('BAUVORHABEN'); m.keys('1'); m.wait('1 STEUERN')
            confirm(m)
            for name in NAMES[1:]:
                text=m.wait('SPIELERWECHSEL'); assert name in text
                m.keys('\r'); m.wait('1 STEUERN'); confirm(m)
            text=financial_report(m,1)
            # The temporary overdraft pauses population growth, leaving the
            # 1,000-person credit limit at 400 before compulsory repayment.
            assert 'KREDIT 400' in text, text
            if kind=='savings':
                assert 'ANLAGE 592' in text and 'ANLAGE ENTNOMMEN: 80' in text, text
                assert 'AUTO-TILGUNG: 80' in text and 'ZWANGSERLOES: 0' in text, text
            else:
                assert 'SPEI/MUE/MARK/HOSP: 1/0/0/0' in text, text
                assert 'AUTO-TILGUNG: 40' in text and 'ZWANGSERLOES: 108' in text, text
            m.snapshot('finance-forced-'+kind+'.png'); m.keys('\r')
            for name in NAMES[1:]:
                text=m.wait('WETTER:',45); assert name in text
                m.keys('\r')
            year_header(m.wait('DER JAHRESANFANG'),2)
        finally: m.close()
    print('VICE finance: bank deposit/withdrawal, both interest rates, repayment, 60% building sale, automatic savings/building liquidation: PASS',flush=True)

def building_bonuses(text):
    normal=re.search(r'NORMALBEDARF: (\d+) KORN',text)
    village=re.search(r'DORF: -(\d+) KORN / \+(\d+) EINW\.',text)
    other=re.search(r'KIRCHE \+(\d+) GLUECK / PALAST \+(\d+) PKT',text)
    assert normal and village and other,text
    assert not text.splitlines()[24].strip(), 'Building report overflowed the screen'
    return tuple(map(int,(normal[1],village[1],village[2],other[1],other[2])))

def buildings_ui():
    """Select all seven buildings; build, use and sell the three additions."""
    for index,cost,land,sale in ((4,300,25,180),(5,600,30,360),(6,240,15,144)):
        name=BUILDING_NAMES[index]
        m=Monitor()
        try:
            m.wait('NEUES SPIEL'); m.resource('Speed',1000)
            m.keys('1'); m.wait('ANZAHL MENSCHLICHER SPIELER'); m.keys('\r'); m.wait('DER JAHRESANFANG')
            m.keys('1'); text=m.wait('GEBAEUDE / STUFE')
            assert all(building in text for building in BUILDING_NAMES),text
            year_header(text,1); m.keys('\r'); m.wait('DER JAHRESANFANG')
            for year in (1,2,3):
                m.keys('\r'); m.wait('SPIELERWECHSEL'); m.keys('\r'); m.wait('1 STEUERN')
                if year==1:
                    if index==4:
                        # Every direct key works independently of the visible page.
                        for selected,building in enumerate(BUILDING_NAMES,1):
                            m.keys('5'); text=m.wait('BAUVORHABEN')
                            assert '1-7: WAHL' in text,text
                            m.keys(str(selected)); text=m.wait('1 STEUERN')
                            assert f'5 BAU: {building}' in text,text
                        m.keys('5'); m.wait('BAUVORHABEN'); m.keys('Z')
                        assert '5 BAU: KIRCHE' in m.wait('1 STEUERN')
                        m.keys('5'); m.wait('BAUVORHABEN'); m.keys('0')
                        assert '5 BAU: KEIN AUSBAU' in m.wait('1 STEUERN')
                    m.keys('5'); m.wait('BAUVORHABEN'); m.keys('N'); text=m.wait('5 DORF')
                    assert f'{cost} TALER + {land} LAND' in text,text
                    assert '-8% KORN, +0.5%-PUNKT WACHSTUM' in text,text
                    assert all(building in text for building in BUILDING_NAMES[4:]),text
                    year_header(text,1)
                    if index==4: m.snapshot('buildings-v8.png')
                    m.keys('N'); m.wait('1 KORNSPEICHER'); m.keys('N'); m.wait('5 DORF')
                    m.keys(str(index+1)); assert f'5 BAU: {name}' in m.wait('1 STEUERN')
                elif year==3:
                    m.keys('5'); m.wait('BAUVORHABEN'); m.keys('N'); m.wait('5 DORF')
                    m.keys('V'); text=m.wait('GEBAEUDEVERKAUF')
                    assert f'{sale} TALER ERLOES' in text,text
                    m.keys(str(index+1)); assert f'5 VERKAUF: {name}' in m.wait('1 STEUERN')
                m.keys('7'); text=m.wait('VORSCHAU - SCHAETZUNG'); values=building_bonuses(text)
                if year in (1,3):
                    assert values[1:]==(0,0,0,0), 'New construction/sale changed active bonuses: '+text
                elif index==4:
                    assert values[1]>0 and values[2]>0 and values[3:]==(0,0),text
                    population=values[0]+values[1]
                    happy=int(re.search(r'ZUFRIEDENHEIT (\d+)',text)[1])
                    assert values[0]==population*92//100,text
                    assert values[2]==population*((happy//20)*2+1)//200-population*(happy//20)//100,text
                elif index==5:
                    assert values[1:]==(0,0,0,5),text
                else:
                    assert values[1:]==(0,0,1,0),text
                if year==2: m.snapshot('effects-'+name.lower()+'-forecast.png')
                m.keys('\r'); m.wait('1 STEUERN')
                if year==2 and index==4:
                    # The normal need with village1 is not divisible by five.
                    # A fully funded 120% ration must still grant +3 happiness.
                    baseline_happy=int(re.search(r'ZUFRIEDENHEIT (\d+)',text)[1])
                    m.keys('2'); m.wait('120%'); m.keys('7'); rich=m.wait('VORSCHAU - SCHAETZUNG')
                    normal=building_bonuses(rich)[0]
                    food,need=map(int,re.search(r'NAHRUNG (\d+) VON (\d+)',rich).groups())
                    assert normal%5 and need==(normal*120+99)//100 and food==need,rich
                    assert int(re.search(r'ZUFRIEDENHEIT (\d+)',rich)[1])==min(100,baseline_happy+2),rich
                    m.snapshot('ration-120-v8.png'); m.keys('\r'); m.wait('1 STEUERN')
                    m.keys('22'); m.wait('100%')
                    print('VICE 120% ration: rounded-up grain need and full happiness bonus: PASS',flush=True)
                m.keys('\r')
                text=m.wait(('BITTE BESTAETIGEN','AUFTRAEGE AN BUDGET'))
                assert 'BITTE BESTAETIGEN' in text,text
                m.keys('J'); text=m.wait('WETTER:',45); check_event_report(m,text,year)
                values=building_bonuses(text)
                if year==1:
                    assert f'BAU: {name}' in text and values[1:]==(0,0,0,0),text
                elif year==2:
                    assert values[1 if index==4 else 4 if index==5 else 3]>0,text
                    m.snapshot('building-effects-v8.png' if index==4 else 'effects-'+name.lower()+'-report.png')
                else:
                    assert values[1:]==(0,0,0,0),text
                    m.keys('\r'); text=m.wait('AKTIONSBERICHT')
                    assert check_action_report(m,text,year)['tactic']==0,text
                    m.keys('\r'); text=m.wait('FINANZBERICHT'); year_header(text,year)
                    assert f'VERKAUF: {name} / {sale}' in text,text
                    assert 'DORF/PALAST/KIRCHE: 0/0/0' in text,text
                    m.snapshot('sale-'+name.lower()+'.png')
                advance_report(m,year,'DER JAHRESANFANG')
                if year==2:
                    save_slot(m,1)
                    m.keys('L'); m.wait('SPIEL LADEN'); m.keys('1'); m.wait('BITTE BESTAETIGEN')
                    m.keys('J'); m.wait('SPIELSTAND GELADEN',60); m.keys('\r')
                    year_header(m.wait('DER JAHRESANFANG'),3)
                    m.keys('1'); text=m.wait('GEBAEUDE / STUFE')
                    assert re.search(rf'{name}\s+1\b',text),text
                    m.snapshot('land-'+name.lower()+'.png'); m.keys('\r'); m.wait('DER JAHRESANFANG')
            save_slot(m,1)
        finally: m.close()
        built=disk_file(OUT/'ui-test.d64','k3-1-a','building-'+name.lower())
        sold=disk_file(OUT/'ui-test.d64','k3-1-b','sold-'+name.lower())
        check_wire(built,SAVE_VERSION,SAVE_SIZE); check_wire(sold,SAVE_VERSION,SAVE_SIZE)
        assert built[44+index]==1 and sold[44:51]==bytes(7), 'Seven-building save/sale mismatch'
        print(f'VICE {name}: two-page menu, delayed bonuses, actual report, save/reload and immediate 60% sale: PASS',flush=True)

def smoke():
    m=Monitor()
    try:
        m.wait('NEUES SPIEL'); m.snapshot('title.png'); help_pages(m)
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
            m.keys('J'); text=m.wait('WETTER:',45)
            check_event_report(m,text,year)
            if year==1:
                elapsed=time.monotonic()-started
                (OUT/'v8-pal-time.txt').write_text(f'3 AI + settlement + UI/report, PAL no warp: {elapsed:.3f} seconds\n')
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
                text=m.wait('WETTER:',45); check_event_report(m,text,year)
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
    """Create a genuine v1 UI save, upgrade only its program, load with v8."""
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
    upgraded=OUT/'legacy-v1-to-v8.d64'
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
        m.keys('1'); migrated=m.wait('ZUFRIEDENHEIT'); m.snapshot('legacy-v1-to-v8-land.png')
        # Labels changed; loans/arrears merge and savings start at zero.
        for row in (7,9,11):
            assert migrated.splitlines()[row]==old_land.splitlines()[row], (row,migrated,old_land)
        m.keys('\r'); m.wait('DER JAHRESANFANG'); save_slot(m,1)
        m.keys('L'); m.wait('SPIEL LADEN'); m.keys('1'); m.wait('BITTE BESTAETIGEN')
        m.keys('J'); m.wait('SPIELSTAND GELADEN',60); m.keys('\r'); year_header(m.wait('DER JAHRESANFANG'),2)
    finally: m.close()
    renewed=disk_file(OUT/'ui-test.d64','k3-1-b','legacy-migrated')
    check_wire(renewed,SAVE_VERSION,SAVE_SIZE)
    check_migrated_players(old,renewed)
    assert renewed[CAMPAIGN_OFFSET]==60 and renewed[CAMPAIGN_OFFSET+1]==1 and renewed[CAMPAIGN_OFFSET+2:255]==bytes(25)
    print('VICE legacy: genuine v1 210-byte save, v8 load, merged debt, unchanged assets/RNG, migration to265 bytes and reload: PASS',flush=True)

def check_migrated_players(old,new):
    assert new[255:259]==bytes(4), 'Old games must start with no previous tactics'
    seed=struct.unpack_from('<I',old,12)[0]^0xa53c9e17
    assert struct.unpack_from('<I',new,259)[0]==(seed or 1), 'Wrong private action seed'
    if old[4]>=5:
        assert new[11:len(old)-2]==old[11:-2], 'Migration changed the legacy state payload'
        return
    assert new[11:28]==old[11:28], 'Migration changed year, markets or RNG'
    old_size=47 if old[4]>=4 else 45
    old_building=16 if old[4]>=4 else 14
    for player in range(4):
        before,after=28+old_size*player,28+PLAYER_SIZE*player
        assert new[after:after+8]==old[before:before+8], 'Migration changed assets'
        if old[4]>=4:
            assert new[after+8:after+14]==old[before+8:before+14], 'Migration changed credit/savings'
        else:
            debt,arrears=struct.unpack_from('<HH',old,before+8)
            assert struct.unpack_from('<IH',new,after+8)==(debt+arrears,0)
        assert new[after+14:after+20]==old[before+old_building-2:before+old_building+4], 'Migration changed happiness/title/buildings'
        assert new[after+20:after+23]==bytes(3), 'New buildings must start at zero'
        assert new[after+23:after+PLAYER_SIZE]==old[before+old_building+4:before+old_size], 'Migration changed player/history'

def legacy_v3_load():
    """Create and migrate a genuine 237-byte save with a nonzero v3 loan."""
    assert LEGACY_V3_IMAGE.is_file(), f'Legacy v3 image missing: {LEGACY_V3_IMAGE}'
    m=Monitor(image=LEGACY_V3_IMAGE)
    try:
        m.wait('NEUES SPIEL'); m.resource('Speed',1000)
        m.keys('1'); m.wait('ANZAHL MENSCHLICHER SPIELER'); m.keys('\r'); m.wait('DER JAHRESANFANG')
        m.keys('\r'); m.wait('SPIELERWECHSEL'); m.keys('\r'); m.wait('1 STEUERN')
        m.keys('6'); m.wait('KREDIT: + AUFNAHME'); m.keys('200\r'); m.wait('1 STEUERN')
        m.keys('\r'); m.wait('BITTE BESTAETIGEN'); m.keys('J'); m.wait('WETTER:',45)
        m.keys('\r'); m.wait('DER JAHRESANFANG'); save_slot(m,1)
    finally: m.close()
    image=OUT/'legacy-v3-to-v8.d64'; shutil.copyfile(OUT/'ui-test.d64',image)
    old=disk_file(image,'k3-1-a','legacy-v3-original')
    check_wire(old,3,237); assert struct.unpack_from('<H',old,36)[0]==200
    result=subprocess.run([str(VICE.with_name('c1541.exe')),'-attach',str(image),'-delete','kaiser iii',
                           '-write',str(ROOT/'dist/kaiser3.prg'),'kaiser iii'],capture_output=True,text=True)
    assert result.returncode==0, result.stdout+result.stderr
    assert disk_file(image,'k3-1-a','legacy-v3-before-load')==old
    m=Monitor(image=image)
    try:
        m.wait('NEUES SPIEL'); m.resource('Speed',1000); m.keys('2'); m.wait('SPIEL LADEN'); m.keys('1')
        m.wait('SPIELSTAND GELADEN',60); m.keys('\r'); year_header(m.wait('DER JAHRESANFANG'),2)
        m.keys('1'); text=m.wait('ZUFRIEDENHEIT')
        assert re.search(r'KREDIT\s+200\s+ANLAGE\s+0',text),text
        m.snapshot('legacy-v3-to-v8-land.png'); m.keys('\r'); m.wait('DER JAHRESANFANG'); save_slot(m,1)
        m.keys('L'); m.wait('SPIEL LADEN'); m.keys('1'); m.wait('BITTE BESTAETIGEN')
        m.keys('J'); m.wait('SPIELSTAND GELADEN',60); m.keys('\r'); year_header(m.wait('DER JAHRESANFANG'),2)
    finally: m.close()
    new=disk_file(OUT/'ui-test.d64','k3-1-b','legacy-v3-migrated')
    check_wire(new,SAVE_VERSION,SAVE_SIZE); check_migrated_players(old,new)
    assert new[CAMPAIGN_OFFSET:255]==old[208:235], 'Migration changed campaign or first election'
    print('VICE legacy v3: genuine 237-byte loan save, v8 load/save/reload, 265-byte CRC, unchanged history/campaign: PASS',flush=True)

def legacy_v4_load():
    """Preserve a genuine v4 deposit, debt and granary while adding zero levels."""
    assert LEGACY_V4_IMAGE.is_file(), f'Legacy v4 image missing: {LEGACY_V4_IMAGE}'
    m=Monitor(image=LEGACY_V4_IMAGE)
    try:
        m.wait('NEUES SPIEL'); m.resource('Speed',1000)
        m.keys('1'); m.wait('ANZAHL MENSCHLICHER SPIELER'); m.keys('\r'); m.wait('DER JAHRESANFANG')
        m.keys('\r'); m.wait('SPIELERWECHSEL'); m.keys('\r'); m.wait('1 STEUERN')
        m.keys('5'); m.wait('BAUVORHABEN'); m.keys('1'); m.wait('1 STEUERN')
        m.keys('6'); m.wait('FINANZEN'); m.keys('1'); m.wait('KREDIT: + AUFNAHME')
        m.keys('200\r'); m.wait('FINANZEN'); m.keys('2'); m.wait('ANLAGE: + EINZAHLEN')
        m.keys('500\r'); m.wait('FINANZEN'); m.keys('Z'); m.wait('1 STEUERN')
        m.keys('\r'); m.wait('BITTE BESTAETIGEN'); m.keys('J'); m.wait('WETTER:',45)
        advance_report(m,1,'DER JAHRESANFANG'); save_slot(m,1)
    finally: m.close()
    image=OUT/'legacy-v4-to-v8.d64'; shutil.copyfile(OUT/'ui-test.d64',image)
    old=disk_file(image,'k3-1-a','legacy-v4-original')
    check_wire(old,4,245); assert struct.unpack_from('<IH',old,36)==(200,525) and old[44]==1
    result=subprocess.run([str(VICE.with_name('c1541.exe')),'-attach',str(image),'-delete','kaiser iii',
                           '-write',str(ROOT/'dist/kaiser3.prg'),'kaiser iii'],capture_output=True,text=True)
    assert result.returncode==0, result.stdout+result.stderr
    assert disk_file(image,'k3-1-a','legacy-v4-before-load')==old
    m=Monitor(image=image)
    try:
        m.wait('NEUES SPIEL'); m.resource('Speed',1000); m.keys('2'); m.wait('SPIEL LADEN'); m.keys('1')
        m.wait('SPIELSTAND GELADEN',60); m.keys('\r'); year_header(m.wait('DER JAHRESANFANG'),2)
        m.keys('1'); text=m.wait('GEBAEUDE / STUFE')
        assert re.search(r'KREDIT\s+200\s+ANLAGE\s+525',text),text
        assert re.search(r'KORNSPEICHER\s+1\b',text),text
        assert all(re.search(rf'{name}\s+0\b',text) for name in BUILDING_NAMES[4:]),text
        m.snapshot('legacy-v4-to-v8-land.png'); m.keys('\r'); m.wait('DER JAHRESANFANG'); save_slot(m,1)
        m.keys('L'); m.wait('SPIEL LADEN'); m.keys('1'); m.wait('BITTE BESTAETIGEN')
        m.keys('J'); m.wait('SPIELSTAND GELADEN',60); m.keys('\r'); year_header(m.wait('DER JAHRESANFANG'),2)
    finally: m.close()
    new=disk_file(OUT/'ui-test.d64','k3-1-b','legacy-v4-migrated')
    check_wire(new,SAVE_VERSION,SAVE_SIZE); check_migrated_players(old,new)
    assert new[CAMPAIGN_OFFSET:255]==old[216:243], 'Migration changed campaign or first election'
    print('VICE legacy v4: genuine 245-byte deposit/credit/building save, v8 load/save/reload, 265-byte CRC, three zero buildings: PASS',flush=True)

def legacy_buildings_load(version,source):
    """Preserve all three additions in a real v5/v6/v7 save without changing payload."""
    assert source.is_file(), f'Legacy v{version} image missing: {source}'
    m=Monitor(image=source)
    try:
        m.wait('NEUES SPIEL'); m.resource('Speed',1000)
        m.keys('1'); m.wait('ANZAHL MENSCHLICHER SPIELER'); m.keys('\r'); m.wait('DER JAHRESANFANG')
        for year,choice in enumerate('567',1):
            m.keys('\r'); m.wait('SPIELERWECHSEL'); m.keys('\r'); m.wait('1 STEUERN')
            m.keys('5'); m.wait('BAUVORHABEN'); m.keys(choice); m.wait('1 STEUERN')
            m.keys('\r'); m.wait('BITTE BESTAETIGEN'); m.keys('J'); m.wait('WETTER:',45)
            advance_report(m,year,'DER JAHRESANFANG')
        save_slot(m,1)
    finally: m.close()
    image=OUT/f'legacy-v{version}-to-v8.d64'; shutil.copyfile(OUT/'ui-test.d64',image)
    old=disk_file(image,'k3-1-a',f'legacy-v{version}-original')
    check_wire(old,version,257); assert old[48:51]==bytes((1,1,1)) and old[11]==4
    result=subprocess.run([str(VICE.with_name('c1541.exe')),'-attach',str(image),'-delete','kaiser iii',
                           '-write',str(ROOT/'dist/kaiser3.prg'),'kaiser iii'],capture_output=True,text=True)
    assert result.returncode==0, result.stdout+result.stderr
    assert disk_file(image,'k3-1-a',f'legacy-v{version}-before-load')==old
    m=Monitor(image=image)
    try:
        m.wait('NEUES SPIEL'); m.resource('Speed',1000); m.keys('2'); m.wait('SPIEL LADEN'); m.keys('1')
        m.wait('SPIELSTAND GELADEN',60); m.keys('\r'); year_header(m.wait('DER JAHRESANFANG'),4)
        m.keys('1'); text=m.wait('GEBAEUDE / STUFE')
        assert all(re.search(rf'{name}\s+1\b',text) for name in BUILDING_NAMES[4:]),text
        m.snapshot(f'legacy-v{version}-to-v8-land.png'); m.keys('\r'); m.wait('DER JAHRESANFANG'); save_slot(m,1)
        m.keys('L'); m.wait('SPIEL LADEN'); m.keys('1'); m.wait('BITTE BESTAETIGEN')
        m.keys('J'); m.wait('SPIELSTAND GELADEN',60); m.keys('\r'); year_header(m.wait('DER JAHRESANFANG'),4)
    finally: m.close()
    new=disk_file(OUT/'ui-test.d64','k3-1-b',f'legacy-v{version}-migrated')
    check_wire(new,SAVE_VERSION,SAVE_SIZE); check_migrated_players(old,new)
    print(f'VICE legacy v{version}: genuine village/palace/church save, v8 load/save/reload, 265-byte format and identical legacy state payload: PASS',flush=True)

def legacy_v5_load():
    legacy_buildings_load(5,LEGACY_V5_IMAGE)

def legacy_v6_load():
    legacy_buildings_load(6,LEGACY_V6_IMAGE)

def legacy_v7_load():
    legacy_buildings_load(7,LEGACY_V7_IMAGE)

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
    if '--finance-only' in sys.argv:
        finance_ui(); sys.exit(0)
    if '--buildings-only' in sys.argv:
        buildings_ui(); sys.exit(0)
    if '--screenshots' in sys.argv:
        screenshots(); sys.exit(0)
    if '--observer-only' in sys.argv:
        observer_court(); sys.exit(0)
    if '--legacy-only' in sys.argv:
        legacy_load(); legacy_v3_load(); legacy_v4_load(); legacy_v5_load(); legacy_v6_load(); legacy_v7_load(); sys.exit(0)
    if '--legacy-v5-only' in sys.argv:
        legacy_v5_load(); sys.exit(0)
    if '--legacy-v6-only' in sys.argv:
        legacy_v6_load(); sys.exit(0)
    if '--legacy-v7-only' in sys.argv:
        legacy_v7_load(); sys.exit(0)
    if '--actions-only' in sys.argv:
        actions_ui(); sys.exit(0)
    if '--campaign-only' in sys.argv or '--smoke-only' in sys.argv:
        smoke()
        saved_campaign=OUT/'saved-v8-campaign.d64'
        shutil.copyfile(OUT/'ui-test.d64',saved_campaign)
        check_saved_image(saved_campaign)
        if '--campaign-only' in sys.argv: observer_court()
        sys.exit(0)
    saved=OUT/'saved-test.d64'
    if '--after-smoke' not in sys.argv:
        if '--storage-only' in sys.argv: fixture()
        else:
            tax_input(); actions_ui(); smoke()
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
        finance_ui()
        buildings_ui()
        observer_court()
        if LEGACY_IMAGE.is_file(): legacy_load()
        else: print(f'VICE legacy test skipped: set KAISER_LEGACY_IMAGE to an original v1 D64 ({LEGACY_IMAGE} missing)',flush=True)
        if LEGACY_V3_IMAGE.is_file(): legacy_v3_load()
        else: print(f'VICE v3 legacy test skipped: set KAISER_LEGACY_V3_IMAGE ({LEGACY_V3_IMAGE} missing)',flush=True)
        if LEGACY_V4_IMAGE.is_file(): legacy_v4_load()
        else: print(f'VICE v4 legacy test skipped: set KAISER_LEGACY_V4_IMAGE ({LEGACY_V4_IMAGE} missing)',flush=True)
        if LEGACY_V5_IMAGE.is_file(): legacy_v5_load()
        else: print(f'VICE v5 legacy test skipped: set KAISER_LEGACY_V5_IMAGE ({LEGACY_V5_IMAGE} missing)',flush=True)
        if LEGACY_V6_IMAGE.is_file(): legacy_v6_load()
        else: print(f'VICE v6 legacy test skipped: set KAISER_LEGACY_V6_IMAGE ({LEGACY_V6_IMAGE} missing)',flush=True)
        if LEGACY_V7_IMAGE.is_file(): legacy_v7_load()
        else: print(f'VICE v7 legacy test skipped: set KAISER_LEGACY_V7_IMAGE ({LEGACY_V7_IMAGE} missing)',flush=True)
