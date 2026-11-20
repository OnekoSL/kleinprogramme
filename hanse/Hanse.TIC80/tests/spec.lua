TEST={count=0}
local inputTick=TIC
local function check(ok,msg)
 TEST.count=TEST.count+1 assert(ok,msg or 'Test fehlgeschlagen')
end
local function equal(a,b)
 if type(a)~=type(b) then return false end
 if type(a)~='table' then return a==b end
 for k,v in pairs(a) do if not equal(v,b[k]) then return false end end
 for k in pairs(b) do if a[k]==nil then return false end end return true
end
local function fails(f,label) check(not pcall(f),label) end
function TEST.run()
 local realPmem=pmem local memory={} local writes=0 local abortAt=nil
 pmem=function(index,value)
  local old=memory[index] or 0
  if value~=nil then
   if abortAt and writes==abortAt then error('Simulierter Abbruch') end
   writes=writes+1 memory[index]=value
  end
  return old
 end
 local start,expanded=STATE.new(false),STATE.new(true)
 check(SAVE.crc('123456789')==0xcbf43926,'CRC32 Referenz')
 for _,s in ipairs({start,expanded}) do
  local b=SAVE.encode(s,123) check(#b==432,'Bytebudget')
  local restored,g=SAVE.decode(b) check(equal(s,restored) and g==123,'Roundtrip')
 end
 local b=SAVE.encode(start,1)
 fails(function() SAVE.decode(b:sub(1,50)) end,'Verkuerzter Zustand')
 fails(function() SAVE.decode(b:sub(1,4)..string.pack('<I2',99)..b:sub(7)) end,'Unbekannte Version')
 fails(function() SAVE.decode(b:sub(1,100)..string.char(b:byte(101)~1)..b:sub(102)) end,'CRC Fehler')
 fails(function() SAVE.decode(b:sub(1,8)..string.pack('<I4',77)..b:sub(13)) end,'Generation muss CRC-geschuetzt sein')
 local g=SAVE.save(start) check(g==1 and equal(SAVE.load(),start),'Erste Speicherung')
 check(SAVE.save(expanded)==2 and equal(SAVE.load(),expanded),'Zweite Speicherung')
 memory[128+30]=memory[128+30]~1
 check(equal(SAVE.load(),start),'Rueckfall bei defekter Sicherung')
 memory={} writes=0 SAVE.save(start)
 local initial=STATE.copy(memory)
 for n=0,128 do
  memory=STATE.copy(initial) writes=0 abortAt=n
  check(not pcall(SAVE.save,expanded),'Abbruch '..n)
  abortAt=nil check(equal(SAVE.load(),start),'Alte Sicherung erhalten '..n)
 end
 memory=STATE.copy(initial) writes=0 check(SAVE.save(expanded)==2 and writes==129,'Vollstaendiges Schreiben')
 -- Modulo-32-bit generation ordering also works across rollover.
 local function insert(slot,state,generation)
  local encoded=SAVE.encode(state,generation)
  for i=0,SAVE.size//4-1 do memory[slot*128+i]=(string.unpack('<I4',encoded,1+i*4)) end
 end
 memory={} insert(0,start,0xffffffff) insert(1,expanded,0)
 check(equal(SAVE.load(),expanded),'Generation rollover')
 memory={} fails(SAVE.load,'Leerer Speicher')
 for _,value in ipairs({math.mininteger,-1,0,math.maxinteger}) do
  local s=STATE.copy(start) s.money=value
  check(SAVE.decode(SAVE.encode(s)).money==value,'64-bit Geld')
 end
 local s=STATE.copy(expanded) s.round=0xffffffff s.year=65535 s.nextId=0xffffffff s.stock[1]=65535
 check(equal(s,SAVE.decode(SAVE.encode(s))),'Zahlenobergrenzen')
 for _,change in ipairs({
  function(t) t.stock[1]=65536 end,function(t) t.market[2]=601 end,
  function(t) t.offices[1]=0 end,function(t) t.ships[2].id=t.ships[1].id end,
  function(t) t.ships[33]=STATE.copy(t.ships[1]) end,function(t) t.round=0 end,
  function(t) t.rng=0 end,function(t) t.ships[1].salt=1 end,
  function(t) t.ships[2].amount=300 end,function(t) t.ships[2].season=0 end,
  function(t) t.ships[2].good=1 end,function(t) t.offices[t.ships[2].target]=0 end,
  function(t) t.money=1.5 end,function(t) t.bankrupt=1 end}) do
  local state=STATE.copy(expanded) change(state) local before=STATE.copy(memory)
  fails(function() SAVE.save(state) end,'Ungueltige Werte')
  check(equal(memory,before),'Keine Mutation bei Fehler')
 end
 for _,ship in ipairs(expanded.ships) do if ship.status==1 then
  local risk,share=STATE.weather(ship)
  local restored=SAVE.decode(SAVE.encode(expanded))
  local r2,s2=STATE.weather(restored.ships[ship.id])
  check(risk==r2 and share==s2,'Abfahrtswetter bleibt erhalten')
 end end
 local spring={status=1,target=2,season=1}
 local r,p=STATE.weather(spring) check(r==0.04 and p==0.6,'Fruehlingswetter Referenz')
 spring.season=2 r,p=STATE.weather(spring)
 check(math.abs(r-0.0304)<1e-12 and math.abs(p-0.0144/0.0304)<1e-12,'Sommerwetter Referenz')
 local bad=SAVE.encode(start):sub(1,42)..string.pack('<I4',DATA.fingerprint~1)..SAVE.encode(start):sub(47)
 local meta=bad:sub(5,12) bad=bad:sub(1,12)..string.pack('<I4',SAVE.crc(meta..bad:sub(17)))..bad:sub(17)
 fails(function() SAVE.decode(bad) end,'Andere Stammdaten')
 -- Exercise the same event handlers used by TIC(), with real UI hitboxes.
 local function land(x,y)
  local row=MAP.land[y-MAP.y+1] or ''
  for p=1,#row,4 do
   local a=tonumber(row:sub(p,p+1),16)+MAP.x
   local b=tonumber(row:sub(p+2,p+3),16)+MAP.x
   if x>=a and x<=b then return true end
  end
  return false
 end
 local function geoLand(lon,lat)
  local x=MAP.x+math.floor((lon-MAP.west)/(MAP.east-MAP.west)*MAP.width)
  local y=MAP.y+math.floor((MAP.north-lat)/(MAP.north-MAP.south)*MAP.height)
  return land(x,y)
 end
 check(geoLand(9.2,56.2),'Jutland ist Land')
 check(geoLand(15,58),'Schweden ist Land')
 check(geoLand(12,52),'Deutschland ist Land')
 check(not geoLand(4,56),'Nordsee ist Wasser')
 check(not geoLand(20,57),'Ostsee ist Wasser')
 check(not geoLand(26,59.7),'Finnischer Meerbusen ist Wasser')
 check(not geoLand(9,58),'Skagerrak ist Wasser')
 check(#MAP.land==MAP.height and #MAP.coast==MAP.height,'Kartenhoehe')
 check(MAP.y==12 and MAP.height==112,'Karte nutzt volle Inhaltshoehe')
 local positions={}
 for i=1,8 do
  local x,y=UI.portPosition(i)
  check(x>=MAP.x and x<MAP.x+MAP.width and y>=MAP.y and y<MAP.y+MAP.height,'Hafen innerhalb Karte '..i)
  check(not positions[x..':'..y],'Hafenposition eindeutig '..i)
  positions[x..':'..y]=true
 end
 local lx,ly=UI.portPosition(1) local hx,hy=UI.portPosition(2)
 check(lx>hx and ly<hy,'Luebeck nordoestlich von Hamburg')
 local sx,sy=UI.portPosition(4) local dx,dy=UI.portPosition(3)
 check(sy<dy and sx<dx,'Stockholm nordwestlich von Danzig')
 GAME=STATE.copy(expanded) UI.reset() UI.render()
 for i,c in ipairs(DATA.cities) do
  local x,y=UI.portPosition(i)
  UI.step({click=true,x=x,y=y}) check(UI.port==i and UI.page=='map','Direkte Hafendetails '..i)
 end
 UI.reset()
 for i=2,8 do UI.step({right=true}) check(UI.port==i,'Tastatur Hafen '..i) end
 UI.step({right=true}) check(UI.port==8,'Auswahl am Rand')
 check(UI.page=='map' and not UI.dialog,'Hafendetails ohne Oeffnen')
 UI.step({confirm=true}) check(UI.page=='fleet' and not UI.dialog,'Hafen oeffnet Flottenauswahl')
 UI.step({back=true}) check(UI.page=='map' and not UI.dialog,'Zur Karte')
 local original=STATE.copy(GAME)
 for _,page in ipairs({'fleet','stock'}) do
  UI.action('page',page) UI.render()
  local n=UI.count()
  for i=1,n do
   check(UI.cursor()==i,page..' Tastatur Eintrag '..i)
   UI.step({mark=true}) UI.step({down=true})
  end
  for i=1,n do check(UI.marks[page][i],page..' Markierung '..i) end
  UI.action('page','map') UI.action('page',page)
  check(UI.marks[page][1] and UI.cursor()==n,'Seitenwechsel erhaelt Auswahl')
  UI.step({wheel=1}) check(UI.cursor()==n-1,'Mausrad')
  UI.cursors[page]=1
  for i=1,n do
   UI.action('select',i) UI.render()
   local startRow=UI.visible() local y=35+(i-startRow)*10+4
   UI.step({click=true,x=170,y=y}) check(UI.cursor()==i,page..' Maus Eintrag '..i)
   UI.step({click=true,x=145,y=y}) check(not UI.marks[page][i],page..' Maus Markierung '..i)
  end
  UI.step({confirm=true}) check(UI.dialog~=nil,'Aktionsvorschau ohne Buchung') UI.step({back=true})
 end
 UI.render() UI.step({click=true,x=190,y=16}) check(UI.page=='fleet','Flottenreiter')
 UI.render() UI.step({click=true,x=224,y=16}) check(UI.page=='stock','Lagerreiter')
 UI.marks.stock[3]=true
 local px,py=UI.portPosition(2) UI.step({click=true,x=px,y=py})
 check(UI.port==2 and UI.page=='map' and UI.marks.stock[3],'Karte bleibt bei Listen erreichbar')
 UI.render() UI.step({click=true,x=190,y=16})
 px,py=UI.portPosition(1)
 UI.step({click=true,x=px+4,y=py}) check(UI.port==1,'Naechster Hafen bei nahen Punkten')
 check(equal(GAME,original),'Bedienung aendert keine Spieldaten')
 -- Input adapter: held mouse buttons must not repeatedly confirm or mark.
 local originalMouse,originalBtnp=mouse,btnp
 local left=false
 mouse=function() return 145,38,left,false,false,0,0 end
 btnp=function() return false end
 UI.action('page','stock') UI.cursors.stock=1 UI.marks.stock[1]=false UI.left=false UI.render()
 left=true inputTick() check(UI.marks.stock[1],'Erster Mausklick markiert')
 inputTick() check(UI.marks.stock[1],'Gehaltene Maustaste wiederholt nicht')
 left=false inputTick() left=true inputTick()
 check(not UI.marks.stock[1],'Zweiter Mausklick entfernt Markierung')
 local confirmed=false
 btnp=function(id,hold,period)
  if id<=3 then check(hold==20 and period==5,'Navigation mit Wiederholung')
  else check(hold==nil and period==nil,'Bestaetigung ohne Wiederholung') end
  return id==4 and not confirmed
 end
 left=false inputTick() confirmed=true check(UI.dialog~=nil,'Taste oeffnet Beispieldialog')
 mouse,btnp=originalMouse,originalBtnp UI.left=false UI.dialog=nil
 GAME.money=math.mininteger UI.render() UI.step({click=true,x=180,y=5})
 check(UI.dialog and UI.dialog[2]==tostring(math.mininteger)..' Mark','Vollstaendiger grosser Geldwert')
 UI.step({back=true}) GAME.money=original.money
 -- Failed loading must not replace the running game.
 memory={} UI.action('page','menu') UI.cursors.menu=7 UI.step({confirm=true})
 check(equal(GAME,original) and UI.dialog~=nil,'Ladefehler bewahrt Spiel')
 UI.step({back=true}) UI.action('page','help') UI.render()
 UI.reset() GAME=STATE.copy(start)
 pmem=realPmem
 return TEST.count
end
