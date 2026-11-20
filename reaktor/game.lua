-- title: Reaktor: Laeuft doch!
-- author: sludzuweit
-- script: lua
-- saveid: sludzuweit-reaktor-tic80-v2
R={}
local floor,min,max=math.floor,math.min,math.max
R.names={"TEMPERATUR","DRUCK"}
R.actions={"BRENNSTAEBE","KUEHLUNG","TURBINE"}
R.levels={"KLEIN","MITTEL","VIEL"}
R.hints={"MEHR EINGEFAHREN: LANGSAM MEHR WAERME","MEHR KUEHLUNG: TEMPERATUR SINKT","MEHR DAMPF: LEISTUNG RAUF, DRUCK RUNTER"}
R.rodHeat={30,65,100}
R.cooling={.4,1.6,2.2}
R.valves={.18,.45,.85}
R.loads={20,28,36,42}
R.events={"LUEFTER HAT FEIERABEND","VENTIL MACHT DICHT","TURBINE HAT SCHLUCKAUF","KUEHLUNG IM STREIK"}
R.effects={"TEMPERATUR +1/s","DRUCK +1/s","LEISTUNG -30%","KUEHLWIRKUNG HALBIERT"}
function R.random(s)
 s.rng=(s.rng*48271)%2147483647
 return s.rng
end
function R.event(s)
 local n=R.random(s)%4+1
 if n==s.lastEvent then n=n%4+1 end
 s.event=n s.lastEvent=n
end
function R.new(seed)
 local s={mode="run",ticks=0,v={50,50},heat=65,levers={2,2,2},danger={0,0,0},integrity=100,rng=max(1,floor(seed or 1)%2147483647),nextEvent=1500,lastEvent=0,cause="",demand=24,targetDemand=24,nextLoad=1800,lastLoad=0}
 R.event(s) R.chooseLoad(s) s.power=R.power(s) s.rates=R.rates(s)
 return s
end
function R.factor(s) return min(2,1+floor(s.ticks/1800)*.1) end
function R.chooseLoad(s)
 local n=R.random(s)%4+1
 if n==s.lastLoad then n=n%4+1 end
 s.load=n s.lastLoad=n
end
function R.setLever(s,i,level)
 if s.mode~="run" or i<1 or i>3 or level<1 or level>3 or level~=floor(level) then return false end
 if s.levers[i]==level then return false end
 s.levers[i]=level s.power=R.power(s) s.rates=R.rates(s)
 return true
end
function R.eventActive(s) return s.ticks>=s.nextEvent and s.ticks<s.nextEvent+360 end
function R.flow(s) return s.v[2]*R.valves[s.levers[3]] end
function R.power(s)
 local efficiency=R.eventActive(s) and s.event==3 and .7 or 1
 return R.flow(s)*(.7+.006*s.v[1])*efficiency
end
function R.rates(s)
 local eventActive=R.eventActive(s)
 local cooling=R.cooling[s.levers[2]]*(eventActive and s.event==4 and .5 or 1)
 local t=(s.heat-s.v[1])/12+.8*R.factor(s)-cooling
 local p=max(0,s.v[1]-25)*.09-R.flow(s)*.08-.15
 if eventActive then
  if s.event==1 then t=t+1 elseif s.event==2 then p=p+1 end
 end
 return {t,p}
end
function R.step(s)
 if s.mode~="run" then return end
 if s.ticks>=s.nextEvent+360 then s.nextEvent=s.nextEvent+1500 R.event(s) end
 if s.ticks>=s.nextLoad then
  s.targetDemand=R.loads[s.load] s.nextLoad=s.nextLoad+1800 R.chooseLoad(s)
 end
 s.demand=s.demand+max(-1/60,min(1/60,s.targetDemand-s.demand))
 s.heat=s.heat+(R.rodHeat[s.levers[1]]-s.heat)/480
 s.rates=R.rates(s)
 local damage=0
 for i=1,2 do
  s.v[i]=max(0,min(100,s.v[i]+s.rates[i]/60))
  if s.v[i]<=10 or s.v[i]>=90 then s.danger[i]=s.danger[i]+1 else s.danger[i]=0 end
  if s.danger[i]>240 then damage=25 s.cause=R.names[i]..(s.v[i]<=10 and " ZU NIEDRIG" or " ZU HOCH") end
 end
 s.power=R.power(s)
 if s.power<s.demand-3 then s.danger[3]=s.danger[3]+1 else s.danger[3]=0 end
 if s.danger[3]>480 and damage==0 then damage=12.5 s.cause="STROMVERSORGUNG AUSGEFALLEN" end
 s.ticks=s.ticks+1
 s.integrity=max(0,s.integrity-damage/60)
 if s.integrity<.000001 then s.integrity=0 s.mode="result" end
end
function R.load()
 local best=pmem(1)
 R.best=(pmem(0)==73109 and best>=0 and best<=2147483647) and best or 0
 R.sound=not (pmem(0)==73109 and pmem(2)==1)
end
function R.save()
 pmem(0,73109) pmem(1,R.best) pmem(2,R.sound and 0 or 1)
end
function R.beep(note,duration,volume,effect)
 if R.sound then sfx(effect or 0,note,duration or 9,0,volume or 3) end
end
function R.start()
 R.s=R.new(1+floor(time())%2147483646) R.tip=0 R.tipTicks=0 R.warned=-1
end
function R.hit(x,y,b) return x>=b[1] and x<b[1]+b[3] and y>=b[2] and y<b[2]+b[4] end
R.buttons={{4,108,75,27},{83,108,75,27},{162,108,74,27}}
R.pauseButton={199,3,37,10}
R.startButton={48,110,144,18}
function R.input()
 local x,y,left=mouse()
 local click=left and not R.previousLeft
 R.previousLeft=left R.mx=x R.my=y
 local edges={}
 for _,k in ipairs({28,29,30,16,13,50}) do
  local down=key(k) edges[k]=down and not R.previousKeys[k] R.previousKeys[k]=down
 end
 if edges[13] then R.sound=not R.sound R.save() if not R.sound then for ch=0,3 do sfx(-1,-1,-1,ch) end end end
 local s=R.s
 if s.mode=="start" or s.mode=="result" then
  if edges[50] or (click and R.hit(x,y,R.startButton)) then R.start() end
  return
 end
 if edges[16] or (click and R.hit(x,y,R.pauseButton)) then
  s.mode=s.mode=="pause" and "run" or "pause"
  if s.mode=="pause" then sfx(-1) end
  return
 end
 if s.mode=="pause" then return end
 for i=1,3 do
  local level=nil local b=R.buttons[i]
  if edges[27+i] then level=s.levers[i]%3+1 end
  if click and y>=b[2]+12 and R.hit(x,y,b) then level=min(3,1+floor((x-b[1])/25)) end
  if level and R.setLever(s,i,level) then R.tip=i R.tipTicks=150 R.beep(44+i*4,8,3) end
 end
end
local function text(t,x,y,c,small)
 return print(t,x,y,c or 12,false,1,small~=false)
end
local function center(t,y,c,small)
 local w=print(t,0,-20,c or 12,false,1,small~=false)
 text(t,floor((240-w)/2),y,c,small)
end
function R.clock(ticks)
 local sec=floor(ticks/60)
 return string.format("%02d:%02d",floor(sec/60),sec%60)
end
function R.button(b,label,color,offset)
 rect(b[1],b[2],b[3],b[4],color or 15) rectb(b[1],b[2],b[3],b[4],14)
 local w=print(label,0,-20,12,false,1,true)
 text(label,b[1]+floor((b[3]-w)/2),b[2]+(offset or 4),12)
end
function R.machine(s)
 rect(153,22,82,45,14) rectb(153,22,82,45,13)
 rect(169,28,48,34,15) rectb(169,28,48,34,6)
 local pulse=floor(s.ticks/15)%2
 circ(193,47,12,8) circ(193,47,9,6) circ(193,47,5+pulse,5)
 for i=0,2 do rect(180+i*11,27,3,5+s.levers[1]*5,4) end
 circ(189,48,1,12) circ(198,48,1,12) line(190,53,196,53,15)
 for i=0,2 do rect(159,29+i*11,5,5,s.danger[i+1]>0 and 2 or 6) end
 for i=0,2 do line(220,31+i*10,230,31+i*10,15) end
 text("STAEBE "..({"AUSGEFAHREN","MITTEL","EINGEFAHREN"})[s.levers[1]],151,71,4)
end
function R.panel(s)
 rect(0,0,240,16,8)
 text("ZEIT "..R.clock(s.ticks),4,5)
 text("BEST "..R.clock(R.best),84,5,13)
 R.button(R.pauseButton,s.mode=="pause" and "WEITER" or "P PAUSE")
 for i=1,2 do
  local y=21+(i-1)*21 local v=s.v[i]
  local color=(v<=10 or v>=90) and 2 or ((v>=25 and v<=75) and 6 or 4)
  text(R.names[i],5,y,13) text(string.format("%02d",floor(v+.5)),94,y,color)
  local trend=s.rates[i]
  local xx=78
  line(xx,y+6,xx,y,12)
  if trend>=0 then line(xx,y,xx-2,y+2,12) line(xx,y,xx+2,y+2,12)
  else line(xx,y+6,xx-2,y+4,12) line(xx,y+6,xx+2,y+4,12) end
  rect(5,y+9,136,7,15) rect(39,y+9,68,7,7)
  rect(5,y+10,floor(v*1.36),5,color)
  line(18,y+9,18,y+15,12) line(127,y+9,127,y+15,12)
  if s.danger[i]>0 then text(string.format("! %.1fs",max(0,240-s.danger[i])/60),106,y,2) end
 end
 R.machine(s)
 local adequate=s.power>=s.demand-3
 text("LEISTUNG / SOLL",5,63,13)
 text(string.format("%.0f / %.0f",s.power,s.demand),88,63,adequate and 6 or 2)
 rect(5,72,136,6,15) rect(5,73,min(136,floor(s.power*1.36)),4,adequate and 6 or 2)
 local targetX=5+floor(s.demand*1.36) line(targetX,71,targetX,78,12)
 if s.danger[3]>0 then text(string.format("STROM FEHLT! %.1fs",max(0,480-s.danger[3])/60),4,81,2)
 else text("NETZ: STROM LIEFERN!",4,81,13) end
 if s.ticks>=s.nextLoad-600 then text(string.format("IN %.0fs: SOLL %d",(s.nextLoad-s.ticks)/60,R.loads[s.load]),140,81,4) end
 text("ZUSTAND",5,100,13) rect(43,100,56,6,15) rect(43,100,floor(s.integrity*.56),6,s.integrity<40 and 2 or 6)
 text(floor(s.integrity+.5).."%",103,100,12)
 local warning=s.ticks>=s.nextEvent-300 and s.ticks<s.nextEvent+360
 if warning then
  local active=s.ticks>=s.nextEvent
  text((active and "! " or "IN ")..string.format("%.1fs ",(active and s.nextEvent+360-s.ticks or s.nextEvent-s.ticks)/60)..R.events[s.event],4,91,4)
  text(R.effects[s.event],132,100,4)
 else
  local hover=0
  for i,b in ipairs(R.buttons) do if R.mx and R.hit(R.mx,R.my,b) then hover=i end end
  if hover>0 then text(R.hints[hover],4,91,11)
  elseif R.tipTicks>0 then text(R.hints[R.tip],4,91,11)
  else text("ALLES NORMAL. ANGEBLICH.",4,91,13) end
  text("M TON "..(R.sound and "AN" or "AUS"),165,100,13)
 end
 for i,b in ipairs(R.buttons) do
  R.button(b,i.." "..R.actions[i],15,2)
  line(b[1]+12,b[2]+10,b[1]+62,b[2]+10,14)
  local handle=b[1]+12+(s.levers[i]-1)*25
  rect(handle-2,b[2]+9,5,3,5)
  for level=1,3 do
   local x=b[1]+(level-1)*25
   rect(x,b[2]+12,24,13,s.levers[i]==level and 7 or 8)
   rectb(x,b[2]+12,24,13,s.levers[i]==level and 5 or 14)
   text(R.levels[level],x+1,b[2]+16,s.levers[i]==level and 5 or 13)
  end
 end
 if s.mode=="pause" then
  rect(23,31,194,49,8) rectb(23,31,194,49,13)
  center("KAFFEEPAUSE",40,4,false) center("P ODER WEITER: FORTSETZEN",57)
  center("DIE MASCHINE WARTET.",68,13)
 end
end
function R.draw()
 cls(15)
 local s=R.s
 if s.mode=="start" then
  center("REAKTOR",9,5,false) center("LAEUFT DOCH!",21,4,false)
  center("LIEFERE STROM. BEHALTE DIE NERVEN.",37)
  text("1 STAEBE: MEHR REIN = LANGSAM WAERMER",9,49,11)
  text("2 KUEHLUNG: MEHR = TEMPERATUR RUNTER",9,59,11)
  text("3 TURBINE: MEHR STROM, DRUCK FAELLT",9,69,11)
  center("1-3: KLEIN/MITTEL/VIEL. MAUS: WAHL",81,13)
  center("4s ROT: SCHADEN. 8s STROMMANGEL: AUCH!",91,4)
  center("P PAUSE / M TON. SOLL WIRD ANGEKUENDIGT.",101,13)
  R.button(R.startButton,"ENTER / START",7)
 elseif s.mode=="result" then
  center("TJA. WAR WOHL ZU VIEL.",13,2,false)
  center("DIE GARANTIE IST GERADE ABGELAUFEN.",33,13)
  center("BETRIEBSZEIT "..R.clock(s.ticks),53,12,false)
  center("REKORD "..R.clock(R.best),69,5,false)
  center(s.cause,88,4)
  R.button(R.startButton,"ENTER / NOCH EIN VERSUCH",7)
 else R.panel(s) end
end
function BOOT()
 R.load() R.s={mode="start"} R.previousKeys={} R.previousLeft=false R.tipTicks=0
end
function TIC()
 R.input()
 local s=R.s
 if s.mode=="run" then
  local dangerBefore={s.danger[1],s.danger[2],s.danger[3]}
  R.step(s)
  R.tipTicks=max(0,R.tipTicks-1)
  if s.ticks==s.nextEvent-300 and R.warned~=s.nextEvent then R.warned=s.nextEvent R.beep(64,15,5) end
  if s.ticks%120==0 then R.beep(24,3,1) end
  for i=1,3 do if dangerBefore[i]==0 and s.danger[i]>0 then R.beep(68,12,4) break end end
  if s.mode=="result" then
   if s.ticks>R.best then R.best=s.ticks end
   R.save() R.beep(41,30,5,1)
  end
 end
 R.draw()
end
