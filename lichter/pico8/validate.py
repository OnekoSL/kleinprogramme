"""Execute the actual cartridge Lua with a small PICO-8 API test adapter.

Requires lupa and Pillow. This checks Lua/game logic, NOT native PICO-8
fixed-point execution, CPU timing, font rendering or cartridge loading.
"""
import json
import math
from pathlib import Path
import random
from lupa import LuaRuntime
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parent
SOURCE = (ROOT / 'lichter.p8').read_text(encoding='utf-8').split('__lua__\n', 1)[1]
PUZZLES = json.loads((ROOT / 'puzzles.json').read_text(encoding='utf-8'))
PALETTE = ['#000000','#1d2b53','#7e2553','#008751','#ab5236','#5f574f','#c2c3c7','#fff1e8','#ff004d','#ffa300','#ffec27','#00e436','#29adff','#83769c','#ff77a8','#ffccaa']
FONT = {
 'a':['010','101','111','101','101'], 'c':['011','100','100','100','011'],
 'e':['111','100','110','100','111'], 'g':['011','100','101','101','011'],
 'h':['101','101','111','101','101'], 'i':['111','010','010','010','111'],
 'l':['100','100','100','100','111'], 'o':['010','101','101','101','010'],
 'r':['110','101','110','101','101'], 's':['011','100','010','001','110'],
 't':['111','010','010','010','010'], 'u':['101','101','101','101','111'],
 'v':['101','101','101','101','010'], 'z':['111','001','010','100','111'],
 '0':['111','101','101','101','111'], '1':['010','110','010','010','111'],
 '2':['110','001','010','100','111'], '3':['110','001','010','001','110'],
 '4':['101','101','111','001','001'], '5':['111','100','110','001','110'],
 '6':['011','100','111','101','111'], '7':['111','001','010','010','010'],
 '8':['111','101','111','101','111'], '9':['111','101','111','001','110'],
}

class Cart:
    def __init__(self, memory=None):
        self.memory = dict(memory or {})
        self.held = set()
        self.pressed = set()
        self.rng = random.Random(72)
        self.image = Image.new('RGB', (128, 128))
        self.pen = ImageDraw.Draw(self.image)
        self.lua = LuaRuntime(unpack_returned_tuples=True)
        self.g = self.lua.globals()
        self.g.flr = math.floor
        self.g.min = min
        self.g.max = max
        self.g.rnd = lambda n=1: self.rng.random() * n
        self.g.cartdata = lambda name: bool(self.memory)
        self.g.dget = lambda i: self.memory.get(i, 0)
        self.g.dset = self.dset
        self.g.btn = lambda i: i in self.held
        self.g.btnp = lambda i: i in self.pressed
        self.g.menuitem = lambda *args: None
        self.g.cls = lambda c: self.pen.rectangle((0,0,127,127), fill=PALETTE[int(c)])
        self.g.rectfill = lambda x,y,x2,y2,c: self.rectangle(x,y,x2,y2,c,True)
        self.g.rect = lambda x,y,x2,y2,c: self.rectangle(x,y,x2,y2,c,False)
        self.g.pset = lambda x,y,c: self.pen.point((math.floor(x),math.floor(y)), fill=PALETTE[int(c)])
        self.g.line = lambda x,y,x2,y2,c: self.pen.line(tuple(map(math.floor,(x,y,x2,y2))), fill=PALETTE[int(c)])
        self.g.circ = lambda x,y,r,c: self.pen.ellipse((x-r,y-r,x+r,y+r), outline=PALETTE[int(c)])
        self.g.print = self.print_text
        self.lua.execute('''
            function add(t,v) table.insert(t,v) return v end
            function deli(t,i) return table.remove(t,i or #t) end
            function all(t)
              local i=0
              return function() i=i+1 return t[i] end
            end
            sub=string.sub
            tonum=tonumber
            function split(s,sep,convert)
              local result={}
              for item in string.gmatch(s,"[^"..sep.."]+") do
                table.insert(result,convert~=false and tonumber(item) or item)
              end
              return result
            end
        ''')
        self.lua.execute(SOURCE)
        self.g._init()

    def dset(self, i, v):
        assert 0 <= i <= 63 and i == int(i), i
        assert -32768 <= v < 32768 and v == int(v), (i, v)
        self.memory[int(i)] = int(v)

    def rectangle(self,x,y,x2,y2,c,fill):
        coords=tuple(map(math.floor,(x,y,x2,y2)))
        self.pen.rectangle(coords, **{'fill' if fill else 'outline': PALETTE[int(c)]})

    def print_text(self,text,x,y,c):
        for index,char in enumerate(str(text).lower()):
            for dy,row in enumerate(FONT.get(char, [])):
                for dx,pixel in enumerate(row):
                    if pixel=='1':
                        self.pen.point((math.floor(x)+index*4+dx,math.floor(y)+dy),fill=PALETTE[int(c)])

    def state(self):
        return sum(1 << (i-1) for i in range(1,int(self.g.cells)+1) if self.g.board[i])

    def frame(self, held=(), pressed=()):
        self.held=set(held)
        self.pressed=set(pressed)
        self.g._update()


def expected_mask(n,layers,index):
    area=n*n
    z,cell=divmod(index,area)
    y,x=divmod(cell,n)
    result=0
    for a,b,c in [(z,y,x),(z,y-1,x),(z,y+1,x),(z,y,x-1),(z,y,x+1),(z-1,y,x),(z+1,y,x)]:
        if 0<=a<layers and 0<=b<n and 0<=c<n:
            result |= 1 << (a*area+b*n+c)
    return result


def main():
    cart=Cart()
    assert cart.g.cursor==5 and cart.g.round==1
    cart.frame([4])
    assert cart.g.solved and cart.g.moves==1
    for _ in range(30): cart.frame([4])
    assert cart.g.round==1, 'held action must not skip the win screen'
    cart.frame()
    cart.frame([4])
    assert cart.g.round==2
    print('PASS: onboarding, action edge detection and round transition')

    cart.g.practice=True
    for puzzle in PUZZLES:
        cart.g.new_round(puzzle['round'])
        assert int(cart.g.n)==puzzle['size'] and int(cart.g.layers)==puzzle['layers']
        assert cart.state()==int(puzzle['initial'],16)
        for move in puzzle['solution']: cart.g.play(move)
        assert cart.state()==0 and cart.g.solved
        assert cart.g.moves==puzzle['minimum']
        for _ in puzzle['solution']: cart.g.undo_move()
        assert cart.state()==int(puzzle['initial'],16) and cart.g.moves==0
    print('PASS: all 160 cartridges puzzles, exact solutions and undo')

    for r in [1,4,25,35,50,65,85,105]:
        cart.g.new_round(r)
        initial=cart.state()
        for i in range(1,int(cart.g.cells)+1):
            cart.g.toggle(i)
            assert initial ^ cart.state()==expected_mask(int(cart.g.n),int(cart.g.layers),i-1)
            cart.g.toggle(i)
            for dx,dy in [(-1,0),(1,0),(0,-1),(0,1)]:
                cart.g.cursor=i
                cart.g.navigate(dx,dy)
                assert 1<=cart.g.cursor<=cart.g.cells
        cart.g._draw()
    print('PASS: every field, layer boundary and navigation direction')

    for sym in range(16):
        puzzle=PUZZLES[144]
        cart.g.new_round(145)
        cart.g.sym=sym
        cart.g.decode()
        cart.g.reset_board()
        n=puzzle['size']; area=n*n
        for move in puzzle['solution']:
            z,cell=divmod(move-1,area); y,x=divmod(cell,n)
            if sym//4%2: x=n-1-x
            for _ in range(sym%4): x,y=n-1-y,x
            if sym>=8: z=puzzle['layers']-1-z
            cart.g.play(z*area+y*n+x+1)
        assert cart.state()==0
    print('PASS: all 16 late-game symmetries preserve solutions')

    cart=Cart()
    cart.g.new_round(105)
    for _ in range(109):
        cart.g.play(64)
    before=cart.state()
    saved=dict(cart.memory)
    restored=Cart(saved)
    assert restored.state()==before and restored.g.moves==109
    assert len(restored.g.history)==96
    restored.g.undo_move()
    assert restored.g.moves==108
    assert before ^ restored.state()==expected_mask(4,4,63)
    restored.g.restart_round()
    assert restored.state()==int(PUZZLES[104]['initial'],16)
    assert restored.g.moves==0
    print('PASS: save/reload, bit 63, 96-step undo buffer and restart')

    memory=dict(restored.memory)
    for r in [25,50,85]:
        restored.g.trial(r)
        restored.g.play(1)
        assert restored.memory==memory
    restored.g.resume_game()
    assert restored.g.round==105 and not restored.g.practice
    corrupted=dict(memory); corrupted[56]=(corrupted[56]+1)%256
    assert Cart(corrupted).g.round==1
    print('PASS: practice isolates progress and damaged saves recover')

    cart.g.practice=True
    for r in [161,162,1000,32000]:
        cart.g.new_round(r)
        assert 137<=cart.g.pack_id<=160 and cart.g.minimum==24
        assert cart.state()>0
    print('PASS: extended progression stays within PICO-8 numeric range')

    previews=[]
    for r in [1,25,50,105]:
        cart.g.new_round(r)
        cart.g.frame=80
        cart.g._draw()
        previews.append(cart.image.copy().resize((384,384),Image.Resampling.NEAREST))
    sheet=Image.new('RGB',(768,768))
    for i,img in enumerate(previews): sheet.paste(img,((i%2)*384,(i//2)*384))
    sheet.save(ROOT/'preview-simulated.png')
    print('Wrote preview-simulated.png (API adapter rendering, NOT a native screenshot).')


if __name__=='__main__':
    main()
