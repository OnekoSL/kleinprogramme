EXPTEST={}
function EXPTEST.run()
 local count=0 local function check(ok,msg) count=count+1 assert(ok,msg) end
 local function fresh() local s=STATE.new(false) s.money=1000000 return s end
 local function reject(s,action,args)
  local before=SAVE.encode(s) local ok=pcall(ECON.invest,s,action,args)
  check(not ok and SAVE.encode(s)==before,'Abgewiesen ohne Teilbuchung: '..action)
 end
 for _,r in ipairs(REFERENCE.upgrades) do
  local s=fresh() if r[1]>1 then s=ECON.build(s,r[1]) end
  while s.offices[r[1]]<r[2] do s=ECON.invest(s,'upgrade',{target=r[1]}) end
  local value=ECON.possessions(s)
  if r[2]<3 then local before=SAVE.encode(s) local q=ECON.investQuote(s,'upgrade',{target=r[1]})
   check(-q.delta==r[3] and SAVE.encode(s)==before,'Referenz Ausbaukosten und Vorschau')
  end
  if r[1]>1 then local q=ECON.investQuote(s,'officeSell',{target=r[1]}) check(q.delta==r[4],'Referenz Kontorrestwert') end
  check(DATA.capacity[r[2]]==r[5] and value>=6000,'Referenz Lagerkapazitaet')
 end
 for _,r in ipairs(REFERENCE.purchases) do
  local s=fresh() while s.offices[1]<r[1] do s=ECON.invest(s,'upgrade',{target=1}) end
  local before=s.money local ok,a=pcall(ECON.invest,s,'buy',{kind=r[2]})
  check(ok==r[3] and (not ok or (before-a.money==r[4] and DATA.types[a.ships[#a.ships].kind].Ladung==r[5])),'Referenz Schiffkauf')
 end
 for _,r in ipairs(REFERENCE.assets) do
  local s=fresh() s.ships[1].kind=r[1] s.ships[1].guns=r[2]
  check(ECON.investQuote(s,'shipSell',{ids={1}}).delta==r[3] and ECON.possessions(s)==r[4],'Referenz Schiffrestwert')
 end
 for _,r in ipairs(REFERENCE.advancedTrips) do
  local s=fresh() s.month=r[1] s=ECON.build(s,r[2])
  while s.offices[r[2]]<r[4] do s=ECON.invest(s,'upgrade',{target=r[2]}) end
  s.ships[1].kind=r[3] local cap=DATA.types[r[3]].Ladung
  local q=ECON.fleetQuote(s,{1},r[2],cap,r[5])
  check(q.cost==r[6] and q.amount==r[7] and q.good==r[8] and q.today==r[9],'Referenz Manufaktur/Schiff/Rabatt/Saison')
 end
 for _,r in ipairs(REFERENCE.advancedEvents) do
  local s=fresh() s.ships[1].kind=r[1] s.ships[1].guns=r[2] s=ECON.build(s,5)
  s=ECON.dispatch(s,{1},5,DATA.types[r[1]].Ladung)
  local previous=ECON.random local draws={0,0.9,r[3]} local n=0
  ECON.random=function() n=n+1 return draws[math.min(n,3)] end
  local ok,a=pcall(ECON.month,s,function() end) ECON.random=previous
  check(ok and a.stock[4]==r[4] and n==r[5],'Referenz Piratenabwehr einschliesslich Restgefahr')
 end
 for _,r in ipairs(REFERENCE.ranks) do
  local s=fresh() s.money=r[1]-ECON.possessions(s)
  check(ECON.rank(s)==r[2],'Referenz Ranggrenze')
 end
 if EXP_CONTROL==false then return count end
 local s=fresh()
 for i=4,32 do s=ECON.invest(s,'buy',{kind=1}) end
 check(#s.ships==32 and s.nextId==33,'32 Schiffe kaufbar') reject(s,'buy',{kind=1})
 local before=SAVE.encode(s) local encoded=SAVE.encode(s)
 check(#encoded==432 and SAVE.encode(SAVE.decode(encoded))==encoded,'Neues Format vollstaendig')
 s=ECON.invest(s,'shipSell',{ids={5,10,32}}) s=ECON.invest(s,'buy',{kind=1})
 check(s.ships[#s.ships].id==33 and s.nextId==34,'Kennungen werden nicht wiederverwendet')
 s=ECON.invest(s,'gunsBuy',{ids={1,2,3}}) check(s.ships[1].guns==1 and s.ships[3].guns==1,'Sammelausruestung')
 s.ships[2].guns=3 reject(s,'gunsBuy',{ids={1,2}})
 s.ships[2].guns=0 reject(s,'gunsSell',{ids={1,2}})
 s=ECON.build(s,2) s=ECON.dispatch(s,{2},2,100)
 reject(s,'shipSell',{ids={1,2}}) reject(s,'gunsBuy',{ids={1,2}}) reject(s,'officeSell',{target=2})
 reject(s,'officeSell',{target=1})
 local amount=s.ships[2].amount local ware=s.ships[2].good
 s=ECON.invest(s,'upgrade',{target=2}) check(s.ships[2].amount==amount and s.ships[2].good==ware,'Ausbau aendert Reise nicht')
 s=fresh() local ids={1,2,3} s=ECON.invest(s,'shipSell',{ids=ids}) check(#s.ships==0,'Letztes Schiff verkaufbar')
 s=ECON.invest(s,'buy',{kind=1}) check(s.ships[1].id==4,'Neustart leerer Flotte')
 s.nextId=0xffffffff reject(s,'buy',{kind=1})
 s=fresh() s.money=math.mininteger reject(s,'buy',{kind=1})
 s=fresh() s.money=-5000
 local q=ECON.investQuote(s,'upgrade',{target=1}) check(q.bankrupt,'Vorschau warnt vor Bankrott')
 s=ECON.invest(s,'upgrade',{target=1}) check(s.bankrupt and s.offices[1]==2,'Gueltiger Ausbau kann Firma beenden')
 -- Check compact flags with valid CRC, rather than merely causing CRC failures.
 local function corrupt(offset,value)
  local b=SAVE.encode(STATE.new(false)) b=b:sub(1,offset-1)..string.char(value)..b:sub(offset+1)
  return b:sub(1,12)..string.pack('<I4',SAVE.crc(b:sub(5,12)..b:sub(17)))..b:sub(17)
 end
 for _,r in ipairs({{117,128},{117,3},{118,128},{117,32},{118,1},{143,1}}) do
  check(not pcall(SAVE.decode,corrupt(r[1],r[2])),'Ungueltige/reservierte Schiffbits')
 end
 s=fresh() s.ships[33]=STATE.copy(s.ships[1]) check(not pcall(SAVE.encode,s),'33 Schiffe abgewiesen')
 local b=SAVE.encode(STATE.new(false))
 check(not pcall(SAVE.decode,b:sub(1,4)..string.pack('<I2',1)..b:sub(7)),'Etappe-2-Format nicht importiert')
 s=STATE.new(true) check(#s.ships==32 and SAVE.encode(SAVE.decode(SAVE.encode(s)))==SAVE.encode(s),'32 gemischte Schiffe mit Reisen')
 -- Half storm damage of the robust ship, with the same draw count.
 s=fresh() s.ships[1].kind=3 s=ECON.build(s,5) s=ECON.dispatch(s,{1},5,120)
 local expected=s.ships[1].amount local random=ECON.random ECON.random=function() return 0 end
 local result=ECON.month(s,function() end) ECON.random=random
 check(result.stock[4]==expected-math.floor(expected*0.15+0.5),'Fernschiff halber Sturmverlust')
 s=fresh() s.money=14500 s=ECON.build(s,2) s=ECON.dispatch(s,{1},2,100)
 random=ECON.random ECON.random=function() return 0.99 end
 local rankResult,report=ECON.month(s,function() end) ECON.random=random
 local announced=false for _,line in ipairs(report) do if line=='Neuer Rang: Kaufmann' then announced=true end end
 check(ECON.rank(rankResult)=='Kaufmann' and announced,'Rangwechsel im Monatsbericht')
 -- UI investments through real hitboxes and shared action handlers.
 GAME=fresh() UI.reset() UI.render() UI.step({click=true,x=212,y=115}) check(UI.page=='firm','Firma per Maus erreichbar')
 UI.render() UI.step({click=true,x=170,y=115}) check(UI.dialog.kind=='investment','Heimtausbau per Maus')
 UI.step({confirm=true}) UI.action('close') check(GAME.offices[1]==2,'Heimtausbau bestaetigt')
 UI.action('purchase') UI.step({down=true}) UI.step({confirm=true}) UI.step({confirm=true}) UI.action('close')
 check(GAME.ships[4].kind==2,'Frachtschiff kaufen per Tastatur')
 UI.step({down=true}) UI.step({confirm=true})
 check(UI.dialog.kind=='investment','Heimtausbau per Tastatur erreichbar')
 UI.step({confirm=true}) UI.action('close') check(GAME.offices[1]==3,'Heimtausbau per Tastatur bestaetigt')
 UI.page='fleet' UI.cursors.fleet=2 UI.action('mark') UI.cursors.fleet=4 UI.action('mark')
 UI.investment('shipSell',{ids={1}}) UI.action('confirm') UI.action('close')
 check(UI.marks.fleet[2] and UI.marks.fleet[4] and GAME.ships[1].id==2,'Markierungen bleiben an Kennungen')
 UI.action('confirm') UI.step({down=true}) UI.step({confirm=true}) check(UI.dialog.kind=='investment','Sammelausruestung Vorschau')
 UI.step({confirm=true}) UI.action('close') check(GAME.ships[1].guns==1 and GAME.ships[3].guns==1,'Sammelausruestung UI')
 GAME=STATE.new(true) UI.reset() UI.port=2 UI.step({mark=true}) check(UI.manufacture,'Manufakturwahl per Tastatur')
 UI.page='fleet' UI.cursors.fleet=1 UI.action('confirm') UI.action('confirm')
 check(UI.dialog.kind=='trip' and UI.dialog.manufacture and UI.dialog.quote.good==8,'Manufakturware in Fahrtvorschau')
 UI.step({mark=true}) check(UI.dialog.quote.good==1,'Warenwahl in Fahrtvorschau per Tastatur')
 UI.step({mark=true}) check(UI.dialog.quote.good==8,'Warenwahl zurueck zur Manufaktur')
 UI.render() UI.step({click=true,x=205,y=96}) check(UI.dialog.quote.good==1,'Warenwahl per Maus in Vorschau')
 UI.render() UI.step({click=true,x=205,y=96}) check(UI.dialog.quote.good==8,'Manufaktur per Maus in Vorschau')
 UI.action('confirm') UI.action('close') check(GAME.ships[1].good==8,'Manufakturfahrt bestaetigt')
 UI.action('portselect',3) check(not UI.manufacture,'Neuer Hafen setzt Grundware')
 UI.page='firm' UI.step({back=true}) check(UI.page=='map' and not UI.dialog,'X Firma kehrt zur Karte zurueck')
 GAME=fresh() GAME.ships={} UI.reset() UI.page='fleet' UI.render() UI.action('confirm') UI.action('confirm')
 check(UI.dialog.kind=='info','Leere Flotte bedienbar') UI.action('close')
 GAME=fresh() GAME.money=math.maxinteger UI.page='firm'
 check(pcall(UI.render),'Firmenanzeige bei Vermoegensueberlauf bleibt bedienbar')
 UI.action('firmDetail') check(UI.dialog.kind=='info','Firmenueberlauf wird gemeldet') UI.action('close')
 GAME=STATE.new(false) UI.reset()
 return count
end
