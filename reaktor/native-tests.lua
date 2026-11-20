local productionTick=TIC
local function near(a,b) assert(math.abs(a-b)<.00001,string.format('%f ~= %f',a,b)) end
local function advance(s,n) for _=1,n do R.step(s) end end
local function pass(t) trace('PASS '..t) end
local function policy(s)
 -- Forecast load and use thermal feedback; valve responds to current pressure.
 local demand=s.targetDemand
 if s.ticks>=s.nextLoad-600 then demand=R.loads[s.load] end
 local desired=math.max(43,math.min(75,36+demand*.8))
 if s.v[1]<desired-2 then R.setLever(s,1,3) R.setLever(s,2,1)
 elseif s.v[1]>desired+2 then R.setLever(s,1,1) R.setLever(s,2,3)
 else R.setLever(s,1,2) R.setLever(s,2,2) end
 local required=s.demand+3
 local choice=3
 for level=1,3 do
  local output=s.v[2]*R.valves[level]*(.7+.006*s.v[1])*(R.eventActive(s) and s.event==3 and .7 or 1)
  if output>=required then choice=level break end
 end
 if s.v[2]>78 then choice=3 end
 R.setLever(s,3,choice)
end
local function capture(name)
 R.draw() trace('FRAME '..name)
 for y=0,135 do local row='' for x=0,239 do row=row..string.format('%x',pix(x,y)) end trace('PIX '..row) end
end
local function tests()
 R.sound=false
 local s=R.new(1)
 near(s.power,22.5) assert(#s.v==2 and s.levers[1]==2)
 assert(not R.setLever(s,1,2) and not R.setLever(s,3,4))
 local temp=s.v[1] local heat=s.heat
 assert(R.setLever(s,1,3)) near(s.heat,heat) near(s.v[1],temp)
 R.step(s) assert(s.heat>heat and s.heat<66 and s.v[1]<51)
 advance(s,600) assert(s.heat>85 and s.v[1]>temp)
 s=R.new(1) local low=R.power(s) R.setLever(s,3,3)
 assert(s.power>low) local highRate=R.rates(s)[2]
 R.setLever(s,3,1) assert(R.rates(s)[2]>highRate)
 local pressure=s.v[2] R.setLever(s,3,3) advance(s,60) assert(s.v[2]<pressure)
 local t1=R.new(1) local t2=R.new(1) R.setLever(t1,2,1) R.setLever(t2,2,3)
 advance(t1,60) advance(t2,60) assert(t1.v[1]>t2.v[1])
 s.mode='pause' local tick=s.ticks local h=s.heat local p=s.power
 advance(s,600) assert(s.ticks==tick and s.heat==h and s.power==p and s.levers[3]==3)
 pass('persistent levers, rod inertia, cooling, instant turbine power, pressure consumption and pause')
 s=R.new(1) s.v={100,100} s.heat=100 s.levers={3,1,1}
 advance(s,240) near(s.integrity,100)
 advance(s,60) near(s.integrity,75)
 s.v={50,50} s.heat=65 s.levers={2,2,2} R.step(s)
 assert(s.danger[1]==0 and s.danger[2]==0) near(s.integrity,75)
 s=R.new(1) s.levers[3]=1 s.demand=42 s.targetDemand=42
 advance(s,480) near(s.integrity,100)
 advance(s,60) near(s.integrity,87.5)
 s.demand=0 s.targetDemand=0 R.step(s) assert(s.danger[3]==0)
 s=R.new(1) s.v={100,100} s.heat=100 s.levers={3,1,1}
 advance(s,480) assert(s.mode=='result' and s.integrity==0)
 s=R.new(1) s.ticks=18000 near(R.factor(s),2)
 pass('thermal/pressure grace, non-additive damage, eight-second shortage grace, recovery and failure')
 local a,b=R.new(17),R.new(17)
 for _=1,12 do assert(a.event==b.event and a.load==b.load) local old=a.event R.event(a) R.event(b) assert(a.event~=old) R.chooseLoad(a) R.chooseLoad(b) end
 for event=1,4 do
  s=R.new(1) s.event=event s.ticks=1499 local before=R.rates(s) local power=R.power(s)
  s.ticks=1500 local during=R.rates(s)
  if event==1 then near(during[1]-before[1],1)
  elseif event==2 then near(during[2]-before[2],1)
  elseif event==3 then near(R.power(s),power*.7)
  else near(during[1]-before[1],.8) end
  s.ticks=1860 local after=R.rates(s) near(after[1],before[1]+.08) near(after[2],before[2]) near(R.power(s),power)
 end
 s=R.new(1) s.ticks=1800 local target=R.loads[s.load] R.step(s)
 assert(s.targetDemand==target and s.nextLoad==3600) assert(math.abs(s.demand-24)<=1/60+.00001)
 pass('reproducible events and loads, six-second faults, ten-second load forecast and demand ramp')
 for seed=1,10 do
  s=R.new(seed)
  for _=1,36000 do policy(s) R.step(s) end
  assert(s.mode=='run','policy failed seed '..seed..' at '..s.ticks..' '..s.cause)
  trace('BALANCE seed '..seed..' integrity '..math.floor(s.integrity)..' time '..R.clock(s.ticks))
 end
 local fixed=R.new(1) for i=1,3 do R.setLever(fixed,i,3) end
 advance(fixed,36000) assert(fixed.mode=='result','all-high strategy survives')
 trace('BALANCE all-high fails '..R.clock(fixed.ticks))
 pass('ten seeds survive ten minutes, fixed all-high eventually fails')
 local storage={} local realPmem=pmem
 pmem=function(i,v) if v~=nil then storage[i]=v end return storage[i] or 0 end
 R.load() assert(R.best==0 and R.sound) R.best=12345 R.sound=false R.save() R.best=0 R.sound=true R.load()
 assert(R.best==12345 and not R.sound) storage[1]=-1 R.load() assert(R.best==0)
 pmem=realPmem pass('record and mute persistence')
 local held={} local mx,my,left=-1,-1,false
 key=function(i) return held[i] or false end mouse=function() return mx,my,left end
 R.previousKeys={} R.previousLeft=false R.sound=false R.best=0 R.s={mode='start'}
 held[50]=true R.input() assert(R.s.mode=='run' and R.s.levers[1]==2)
 held={} R.input() held[28]=true R.input() assert(R.s.levers[1]==3)
 for _=1,120 do R.input() end assert(R.s.levers[1]==3)
 held={} R.input() held[28]=true R.input() assert(R.s.levers[1]==1)
 held={} R.input()
 for i,b in ipairs(R.buttons) do for level=1,3 do
  mx,my,left=b[1]+(level-1)*25+10,b[2]+18,false R.input() left=true R.input() assert(R.s.levers[i]==level)
 end end
 for _=1,120 do R.input() end assert(R.s.levers[3]==3)
 held[16]=true R.input() assert(R.s.mode=='pause')
 held={} left=false R.input() held[28]=true R.input() assert(R.s.levers[1]==3)
 held={} R.input() held[16]=true R.input() assert(R.s.mode=='run')
 held={} R.input() R.start() productionTick() assert(R.s.ticks==1)
 held[16]=true productionTick() assert(R.s.mode=='pause' and R.s.ticks==1)
 for _=1,60 do productionTick() end assert(R.s.ticks==1)
 held={} productionTick() held[16]=true productionTick() assert(R.s.mode=='run' and R.s.ticks==2)
 held={} R.s.v={100,100} R.s.heat=100 R.s.levers={3,1,1} R.s.danger[1]=240 R.s.integrity=.1
 productionTick() assert(R.s.mode=='result' and R.best==R.s.ticks)
 held[50]=true productionTick() assert(R.s.mode=='run' and R.s.levers[1]==2)
 held={} productionTick() held[13]=true productionTick() assert(R.sound)
 productionTick() assert(R.sound) held={} productionTick() held[13]=true productionTick() assert(not R.sound)
 pass('all nine mouse positions, held inputs, keyboard cycling, pause, production loop, restart and mute')
 assert(peek(0xffe4+1)~=0 and peek(0x100e4+20)>0) pass('cartridge sound assets')
 local palette='' for i=0,47 do palette=palette..string.format('%02x',peek(0x3fc0+i)) end trace('PALETTE '..palette)
 R.mx=-1 R.my=-1 R.tipTicks=0 R.s={mode='start'} capture('start')
 R.s=R.new(7) capture('normal') R.s.ticks=1300 capture('warning')
 R.s.mode='pause' capture('pause')
 R.s=R.new(3) R.s.v={95,50} R.s.power=R.power(R.s) R.s.danger[1]=200 capture('danger')
 R.s.mode='result' R.s.cause='STROMVERSORGUNG AUSGEFALLEN' capture('result')
 trace('ALL REAKTOR NATIVE TESTS PASSED')
end
function TIC() tests() exit() end
