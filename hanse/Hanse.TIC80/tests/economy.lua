ECONTEST={}
function ECONTEST.run()
 local count=0
 local function check(ok,msg) count=count+1 assert(ok,msg) end
 local function same(a,b) return SAVE.encode(a)==SAVE.encode(b) end
 local function rejects(s,fn,msg)
  local before=SAVE.encode(s) local ok=pcall(fn)
  check(not ok and SAVE.encode(s)==before,msg)
 end
 local function fresh(month,seed) local s=STATE.new(false,seed) s.month=month or 3 return s end
 for _,r in ipairs(REFERENCE.prices) do local s=fresh(r[1]) check(ECON.price(s,r[2],r[3])==r[4],'Referenzpreis') end
 for _,r in ipairs(REFERENCE.trips) do
  local s=fresh(r[1]) s.money=100000 s=ECON.build(s,r[2]) local before=SAVE.encode(s)
  local q=ECON.fleetQuote(s,{1},r[2],r[3])
  check(q.cost==r[4] and q.amount==r[5] and q.good==r[6] and q.today==r[7] and math.abs(q.risk-r[8])<1e-12,'Referenzfahrt')
  check(SAVE.encode(s)==before,'Fahrtvorschau ohne Mutation')
 end
 for _,r in ipairs(REFERENCE.sales) do
  local s=fresh(r[1]) s.stock[r[2]]=850
  local a=ECON.sell(s,{{good=r[2],amount=850}}) local b=STATE.copy(s)
  for _,n in ipairs({1,49,100,500,200}) do b=ECON.sell(b,{{good=r[2],amount=n}}) end
  check(a.money==r[4] and a.market[r[2]]==r[5] and a.money-10000==r[3],'Referenzverkauf')
  check(same(a,b),'Teilverkauf gleich Gesamtverkauf')
 end
 local eventTypes={}
 for _,r in ipairs(REFERENCE.months) do
  local s=fresh(r[1],r[2]) s.money=100000 s=ECON.build(s,5) s.stock[4]=1035
  s=ECON.dispatch(s,{1,2,3},5,100)
  local saved local a,report=ECON.month(s,function(v) saved=SAVE.encode(v) end)
  for _,line in ipairs(report) do if line:find('Sturm') then eventTypes.storm=true elseif line:find('Piraten') then eventTypes.pirates=true end end
  check(a.money==r[3] and a.round==r[4] and a.rng==r[5] and a.stock[4]==r[6] and ECON.possessions(a)==r[7] and a.bankrupt==r[8],'Referenzmonat und Zufallsfolge')
  check(saved==SAVE.encode(s),'Autosave ist Ausgangszustand')
  local loaded=SAVE.decode(SAVE.encode(s)) local b=ECON.month(loaded,function() end)
  check(same(a,b),'Reise nach Laden identisch')
  check(a.stock[4]>1000,'Ruecklieferung bleibt ueber Kapazitaet')
 end
 for _,r in ipairs(REFERENCE.events) do
  local s=fresh() s.money=100000 s=ECON.build(s,5) s=ECON.dispatch(s,{1},5,100)
  local original=ECON.random local index=0
  ECON.random=function() index=index+1 return r[1][math.min(index,#r[1])] end
  local ok,a=pcall(ECON.month,s,function() end) ECON.random=original
  check(ok and a.stock[4]==r[2] and index==r[3],'Referenz Ereigniszweig')
 end
 if ECON_CONTROL==false then return count end
 local s=fresh() s=ECON.build(s,2)
 rejects(s,function() ECON.dispatch(s,{1,1},2,100) end,'Doppelte Schiffe')
 rejects(s,function() ECON.dispatch(s,{1,2},3,100) end,'Ziel ohne Kontor')
 rejects(s,function() ECON.dispatch(s,{1},2,101) end,'Kapazitaet')
 s=ECON.dispatch(s,{2},2,100)
 rejects(s,function() ECON.dispatch(s,{1,2},2,100) end,'Sammelfahrt ohne Teilbuchung')
 s.stock[1]=10
 rejects(s,function() ECON.sell(s,{{good=1,amount=5},{good=2,amount=1}}) end,'Sammelverkauf ohne Teilbuchung')
 rejects(s,function() ECON.month(s,function() error('Speicherfehler') end) end,'Autosavefehler ohne Mutation')
 s=fresh() s.stock[1]=1 s.money=math.maxinteger
 rejects(s,function() ECON.sell(s,{{good=1,amount=1}}) end,'Geldueberlauf')
 s=fresh() s.money=-1
 s=ECON.month(s,function() end) check(s.minus==1 and s.round==2,'Erster Minusmonat')
 s=ECON.month(s,function() end) local before=s.round
 s=ECON.month(s,function() end) check(s.bankrupt and s.minus==3 and s.round==before,'Dritter Minusmonat stoppt Kalender')
 rejects(s,function() ECON.build(s,2) end,'Bankrott sperrt Handel')
 s=fresh() s.money=-1 s.minus=2 s=ECON.sell((function() local c=STATE.copy(s) c.stock[1]=1 return c end)(),{{good=1,amount=1}})
 s=ECON.month(s,function() end) check(s.minus==0 and not s.bankrupt,'Verkauf beendet Minusfolge')
 s=fresh() s.money=-6000 s.ships[1].status=1 s.ships[1].target=2 s.offices[2]=1
 s.ships[1].salt=100 s.ships[1].good=1 s.ships[1].season=1 s.ships[1].amount=100
 s.money=-7000 local rng=s.rng s=ECON.month(s,function() end)
 check(s.bankrupt and s.round==1 and s.ships[1].status==1 and s.rng==rng,'Sofortpleite stoppt Rueckkehr')
 s=fresh(12) s=ECON.month(s,function() end) local year,month=STATE.date(s)
 check(year==1401 and month==1,'Jahreswechsel')
 s=fresh(5) s.money=100000 s=ECON.build(s,6) s=ECON.dispatch(s,{1},6,100)
 local amount=s.ships[1].amount local season=s.ships[1].season
 check(season==1 and amount==100,'Abfahrtssaison und Ladungsbegrenzung')
 local tick=ECON.random ECON.random=function() return 0.99 end
 local a=ECON.month(s,function() end) ECON.random=tick
 check(a.stock[5]==amount and STATE.season(a)==2,'Saisonwechsel aendert Auftrag nicht')
 s=fresh() s.money=100000 s=ECON.build(s,5)
 for month=1,120 do
  s=ECON.dispatch(s,{1},5,100) s=ECON.month(s,function() end)
  if s.stock[4]>0 then s=ECON.sell(s,{{good=4,amount=s.stock[4]}}) end
  if month%12==0 then s=SAVE.decode(SAVE.encode(s)) end
  check(not s.bankrupt and s.ships[1].status==0 and s.stock[4]==0,'Zehn Jahre manueller Handel')
 end
 -- The UI follows the same transaction paths for both input methods.
 local savedPmem=pmem local memory={}
 pmem=function(i,v) if v~=nil then memory[i]=v end return memory[i] or 0 end
 GAME=fresh() UI.reset() UI.port=2 UI.render() UI.step({confirm=true})
 check(UI.dialog.kind=='build' and GAME.money==10000,'Bauvorschau ohne Buchung')
 UI.step({confirm=true}) check(GAME.offices[2]==1 and GAME.money==8000,'Kontor bestaetigt')
 UI.step({back=true}) UI.step({confirm=true}) check(UI.page=='fleet','Hafen oeffnet Flotte')
 UI.step({confirm=true}) UI.step({confirm=true}) check(UI.dialog.kind=='trip' and UI.dialog.quantity==100,'Fahrtvorschau')
 UI.step({left=true}) check(UI.dialog.quantity==99,'Menge -1') UI.step({down=true}) check(UI.dialog.quantity==89,'Menge -10')
 UI.action('maximum') UI.step({confirm=true}) check(GAME.ships[1].status==1 and GAME.money==6900,'Fahrt bezahlt')
 UI.step({back=true}) UI.page='menu' UI.cursors.menu=4 UI.step({confirm=true})
 UI.step({confirm=true}) check(GAME.round==2 and GAME.stock[1]>0 and UI.dialog.kind=='report','Monatswechsel mit Bericht')
 local pre=SAVE.load() check(pre.round==1 and pre.ships[1].status==1,'UI Autosave vor Monat')
 UI.step({back=true}) UI.page='stock' UI.cursors.stock=1 UI.render()
 UI.step({click=true,x=220,y=115}) check(UI.dialog.kind=='sale','Verkauf per Maus')
 UI.render() UI.step({click=true,x=65,y=96}) check(UI.dialog.quantity==GAME.stock[1]-1,'Menge per Maus')
 UI.render() UI.step({click=true,x=30,y=113}) check(GAME.stock[1]==1 and UI.dialog.kind=='info','Teilverkauf per Maus')
 UI.action('close') GAME.stock[2]=5 UI.marks.stock[1]=true UI.marks.stock[2]=true UI.marks.stock[3]=true
 UI.action('confirm') check(#UI.dialog.orders==2,'Sammelverkauf ignoriert Nullbestand')
 UI.action('confirm') check(GAME.stock[1]==0 and GAME.stock[2]==0,'Sammelverkauf bestaetigt')
 UI.action('close') UI.load() check(GAME.round==1 and UI.report==nil and GAME.ships[1].status==1,'Laden setzt Bericht zurueck')
 GAME.bankrupt=true UI.page='menu' UI.cursors.menu=4 UI.action('confirm')
 check(UI.dialog.kind=='info' and GAME.round==1,'Bankrott sperrt Monatswechsel in UI') UI.action('close')
 UI.report={} for i=1,16 do UI.report[i]='Berichtszeile '..i end
 UI.page='menu' UI.cursors.menu=5 UI.action('confirm') UI.step({down=true})
 check(UI.dialog.offset==2,'Bericht per Tastatur blaettern')
 UI.step({wheel=-1}) check(UI.dialog.offset==3,'Bericht per Mausrad blaettern') UI.action('close')
 local noMemory={} pmem=function(i,v) if v~=nil then noMemory[i]=v end return noMemory[i] or 0 end
 local previous=SAVE.encode(GAME) UI.started=false UI.page='start' UI.cursors.start=1 UI.action('confirm')
 check(UI.dialog.kind=='info' and SAVE.encode(GAME)==previous,'Leeres Fortsetzen ersetzt Partie nicht') UI.action('close')
 -- Old data fingerprints are rejected even if a buffer is placed in this save namespace.
 local current=DATA.fingerprint DATA.fingerprint=current~1 local old=SAVE.encode(STATE.new(false)) DATA.fingerprint=current
 check(not pcall(SAVE.decode,old),'Etappe-1-Daten werden nicht als Partie geladen')
 UI.started=false UI.page='start' UI.cursors.start=2 UI.action('confirm') local first=GAME.rng
 UI.fresh() check(GAME.rng~=first and GAME.rng~=0,'Neues Spiel mit neuem Seed')
 GAME=fresh() UI.reset() UI.page='fleet' UI.step({back=true})
 check(UI.page=='map' and not UI.dialog,'X in Liste fuehrt nur zum Hauptbildschirm')
 UI.step({back=true}) check(UI.dialog.kind=='month' and GAME.round==1,'X im Hauptbildschirm fragt Monatswechsel an')
 UI.step({back=true}) check(not UI.dialog and GAME.round==1,'X bricht Monatswechsel ab')
 UI.render() UI.step({click=true,x=75,y=129})
 check(UI.dialog.kind=='month' and GAME.round==1,'X-Monat-Schaltflaeche verwendet gleiche Aktion')
 UI.step({confirm=true}) check(GAME.round==2 and UI.dialog.kind=='report','X-Monatswechsel nach Bestaetigung')
 UI.step({back=true}) check(not UI.dialog and GAME.round==2,'X schliesst Bericht ohne weiteren Monat')
 GAME.bankrupt=true UI.step({back=true})
 check(UI.dialog.kind=='info' and GAME.round==2,'Bankrott sperrt auch X-Monatswechsel')
 pmem=savedPmem UI.reset() GAME=fresh()
 return count
end
