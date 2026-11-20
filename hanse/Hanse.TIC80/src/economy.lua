ECON={}
local function requireValue(ok,msg) assert(ok,msg) end
local function integer(v,a,b,msg)
 requireValue(math.type(v)=='integer' and v>=a and v<=b,msg)
end
function ECON.add(a,b)
 requireValue((b>=0 and a<=math.maxinteger-b) or (b<0 and a>=math.mininteger-b),'Geldueberlauf')
 return a+b
end
local function multiply(a,b)
 requireValue(a>=0 and b>=0 and (b==0 or a<=math.maxinteger//b),'Zahlenueberlauf')
 return a*b
end
local function ratio(n,d) return n//d+((n%d)*2>=d and 1 or 0) end
-- JSON factors have at most three decimal places. Integer ratios avoid float money.
local function factor(v)
 local n=math.floor(v*1000+0.5)
 requireValue(math.abs(v*1000-n)<0.000001,'Faktor nicht exakt darstellbar') return n
end
local function good(id)
 for i,w in ipairs(DATA.goods) do if w.id==id then return i end end
 error('Unbekannte Ware')
end
local function ship(s,id)
 for _,v in ipairs(s.ships) do if v.id==id then return v end end
 error('Unbekanntes Schiff')
end
function ECON.price(s,g,saturation)
 integer(g,1,14,'Unbekannte Ware')
 local e=DATA.economy local w=DATA.goods[g]
 local season=DATA.calendar.Jahreszeiten[STATE.season(s)]
 local sat=math.max(0,math.min(e.SaettigungMax,saturation or s.market[g]))
 local market=math.max(factor(e.PreisMinimum)*1000,1000000-sat*factor(e.PreisSchritt*1000))
 return ratio(multiply(multiply(w.vk_luebeck_basis,factor(season.Preisfaktoren[w.id] or 1)),market),1000000000)
end
function ECON.saleQuote(s,g,amount)
 integer(amount,0,65535,'Ungueltige Verkaufsmenge')
 local total=0 local cap=DATA.economy.SaettigungMax
 for i=0,math.min(amount,cap-s.market[g])-1 do total=ECON.add(total,ECON.price(s,g,s.market[g]+i)) end
 local rest=amount-math.min(amount,cap-s.market[g])
 return ECON.add(total,multiply(rest,ECON.price(s,g,cap)))
end
function ECON.possessions(s)
 local total=0 local e=DATA.economy
 for g,n in ipairs(s.stock) do total=ECON.add(total,multiply(n,ECON.price(s,g))) end
 for _,v in ipairs(s.ships) do
  total=ECON.add(total,DATA.types[v.kind].Kaufpreis//2+v.guns*(e.guns.kosten_pro_stufe//2))
 end
 for i,level in ipairs(s.offices) do if level>0 then
  local cost=DATA.cities[i].kontor_baukosten
  for l=2,level do cost=ECON.add(cost,i==1 and e.HeimatKosten[l] or ratio(DATA.cities[i].kontor_baukosten*factor(e.AuslandKosten[l]),1000)) end
  total=ECON.add(total,cost//2)
 end end
 return total
end
function ECON.insolvent(s)
 -- Comparison avoids negating the smallest signed 64-bit value.
 return s.money<0 and s.money<=-ECON.possessions(s)
end
function ECON.reason(s)
 return ECON.insolvent(s) and 'BANKROTT: Schulden >= Besitzwert' or 'BANKROTT: drei Minusmonate'
end
local function active(s)
 requireValue(not s.bankrupt and not ECON.insolvent(s),'BANKROTT: kein Handel mehr moeglich')
end
function ECON.buildQuote(s,target)
 active(s) integer(target,2,8,'Auslandshafen waehlen')
 requireValue(s.offices[target]==0,'Kontor ist bereits vorhanden')
 return DATA.cities[target].kontor_baukosten
end
function ECON.fleetQuote(s,ids,target,salt,manufacture)
 active(s) integer(target,2,8,'Auslandshafen waehlen')
 requireValue(s.offices[target]>0,'Zuerst ein Kontor errichten')
 requireValue(type(ids)=='table' and #ids>0,'Mindestens ein Schiff waehlen')
 local c=DATA.cities[target]
 requireValue(not manufacture or s.offices[target]==3,'Manufaktur benoetigt Kontor Stufe 3')
 local ware=manufacture and c.manufaktur.ware or c.tauschware
 local yield=manufacture and c.manufaktur.ausbeute_pro_100_salz or c.ausbeute_pro_100_salz
 local seen={} local out={items={},cost=0,amount=0,target=target,good=good(ware)}
 local season=STATE.season(s) local f=DATA.calendar.Jahreszeiten[season].Warenfaktoren[ware] or 1
 for _,id in ipairs(ids) do
  requireValue(not seen[id],'Schiff doppelt ausgewaehlt') seen[id]=true
  local v=ship(s,id) local t=DATA.types[v.kind]
  requireValue(v.status==0,'Schiff '..id..' ist auf See')
  integer(salt,1,t.Ladung,'Salzmenge ausserhalb der Kapazitaet')
  local fare=ratio(multiply(multiply(c.fahrtkosten,factor(t.Fahrtfaktor)),1000-factor(DATA.economy.HafenRabatt[s.offices[target]])),1000000)
  local amount=math.min(t.Ladung,ratio(yield*salt*factor(f),100000))
  requireValue(amount>0,'Salzmenge fuer diese Saison zu klein')
  local cost=ECON.add(multiply(salt,DATA.economy.saltPrice),fare)
  out.cost=ECON.add(out.cost,cost) out.amount=out.amount+amount
  out.items[#out.items+1]={id=id,amount=amount,salt=salt,season=season}
 end
 out.risk=STATE.weather({status=1,target=target,season=season})
 out.today=ECON.saleQuote(s,out.good,out.amount)
 return out
end
function ECON.salesQuote(s,orders)
 active(s) local out={items={},total=0} local seen={}
 for _,o in ipairs(orders) do
  integer(o.good,1,14,'Unbekannte Ware') requireValue(not seen[o.good],'Ware doppelt') seen[o.good]=true
  integer(o.amount,1,s.stock[o.good],'Menge uebersteigt Bestand oder ist null')
  local revenue=ECON.saleQuote(s,o.good,o.amount)
  out.total=ECON.add(out.total,revenue) out.items[#out.items+1]={good=o.good,amount=o.amount,revenue=revenue}
 end
 requireValue(#out.items>0,'Keine Waren mit Bestand ausgewaehlt') return out
end
local function transaction(s,fn)
 active(s) local copy=STATE.copy(s) local result=fn(copy)
 if ECON.insolvent(copy) then copy.bankrupt=true end
 SAVE.validate(copy) return copy,result
end
function ECON.build(s,target)
 return transaction(s,function(c) local cost=ECON.buildQuote(c,target)
  c.money=ECON.add(c.money,-cost) c.offices[target]=1 return cost end)
end
function ECON.dispatch(s,ids,target,salt,manufacture)
 return transaction(s,function(c) local q=ECON.fleetQuote(c,ids,target,salt,manufacture)
  c.money=ECON.add(c.money,-q.cost)
  for _,o in ipairs(q.items) do local v=ship(c,o.id)
   v.status=1 v.target=target v.salt=o.salt v.good=q.good v.season=o.season v.amount=o.amount
  end return q end)
end
function ECON.sell(s,orders)
 return transaction(s,function(c) local q=ECON.salesQuote(c,orders)
  c.money=ECON.add(c.money,q.total)
  for _,o in ipairs(q.items) do c.stock[o.good]=c.stock[o.good]-o.amount
   c.market[o.good]=math.min(DATA.economy.SaettigungMax,c.market[o.good]+o.amount)
  end return q end)
end
function ECON.random(s)
 local x=s.rng x=(x~(x<<13))&0xffffffff x=(x~(x>>17))&0xffffffff x=(x~(x<<5))&0xffffffff
 s.rng=x return x/4294967296.0
end
function ECON.month(s,save)
 requireValue(not s.bankrupt,'BANKROTT: kein Monatswechsel')
 local c=STATE.copy(s) local log={} local e=DATA.economy local previousRank=ECON.rank(s)
 for g,n in ipairs(c.stock) do local cap=DATA.capacity[c.offices[1]]
  if n>cap then log[#log+1]=DATA.goods[g].name..': '..(n-cap)..' Lagerueberschuss entfernt' c.stock[g]=cap end
 end
 c.minus=c.money<0 and math.min(3,c.minus+1) or 0
 c.bankrupt=ECON.insolvent(c) or c.minus>e.minusTolerance
 if c.minus>0 then log[#log+1]='Minus-Monat '..c.minus..' von '..(e.minusTolerance+1) end
 if not c.bankrupt then
  requireValue(c.round<0xffffffff,'Rundengrenze erreicht') c.round=c.round+1
  for g,n in ipairs(c.market) do c.market[g]=math.max(0,n-e.Erholung) end
  for _,v in ipairs(c.ships) do if v.status==1 then
   local amount=v.amount local risk,share=STATE.weather(v)
   if ECON.random(c)<risk then
    local loss=0
    if ECON.random(c)<share then
     loss=ratio(amount*factor(DATA.events.verlust_sturm)*factor(DATA.types[v.kind].Sturmfaktor),1000000)
     log[#log+1]='#'..v.id..': Sturm, Verlust '..loss
    elseif ECON.random(c)>=math.min(1,v.guns*e.guns.piraten_reduktion_pro_stufe) then
     loss=ratio(amount*factor(DATA.events.verlust_piraten),1000)
     log[#log+1]='#'..v.id..': Piraten, Verlust '..loss
    else log[#log+1]='#'..v.id..': Piraten abgewehrt' end
    amount=math.max(0,amount-loss)
   end
   c.stock[v.good]=c.stock[v.good]+amount
   log[#log+1]='#'..v.id..' aus '..DATA.cities[v.target].name..': '..amount..' '..DATA.goods[v.good].name
   for _,key in ipairs({'status','target','salt','good','season','amount'}) do v[key]=0 end
  end end
  c.bankrupt=ECON.insolvent(c)
 end
 if c.bankrupt then log[#log+1]=ECON.reason(c) end
 if not c.bankrupt and ECON.rank(c)~=previousRank then log[#log+1]='Neuer Rang: '..ECON.rank(c) end
 log[#log+1]='Kasse: '..c.money..' Mark'
 SAVE.validate(c)
 -- Compute and validate everything before writing the pre-month snapshot.
 local persist=save or SAVE.save persist(s)
 return c,log
end
function ECON.netWorth(s) return ECON.add(s.money,ECON.possessions(s)) end
function ECON.rank(s)
 -- Very large positive cash already meets the highest threshold without summing.
 local value=s.money>=1000000 and 1000000 or ECON.netWorth(s)
 local thresholds={1000000,500000,200000,75000,20000}
 local names={'Buergermeister','Ratsherr','Patrizier','Fernhaendler','Kaufmann'}
 for i,n in ipairs(thresholds) do if value>=n then return names[i] end end
 return 'Kraemer'
end
local function officeValue(s,target)
 local cost=DATA.cities[target].kontor_baukosten
 for level=2,s.offices[target] do cost=ECON.add(cost,target==1 and DATA.economy.HeimatKosten[level] or ratio(DATA.cities[target].kontor_baukosten*factor(DATA.economy.AuslandKosten[level]),1000)) end
 return cost//2
end
local function shipValue(v) return DATA.types[v.kind].Kaufpreis//2+v.guns*(DATA.economy.guns.kosten_pro_stufe//2) end
-- One shared quote/commit path for all investments and asset sales.
local function investment(c,action,args)
 local q={delta=0,lines={}} local e=DATA.economy
 if action=='upgrade' or action=='officeSell' then
  local target=args.target integer(target,1,8,'Unbekanntes Kontor')
  local level=c.offices[target] requireValue(level>0,'Kontor fehlt')
  if action=='upgrade' then
   requireValue(level<3,'Kontor bereits Stufe 3')
   local cost=target==1 and e.HeimatKosten[level+1] or ratio(DATA.cities[target].kontor_baukosten*factor(e.AuslandKosten[level+1]),1000)
   q.delta=-cost c.offices[target]=level+1
   q.lines={'Kontor '..DATA.cities[target].name..' auf Stufe '..(level+1),target==1 and ('Lager je Ware: '..DATA.capacity[level+1]) or ('Hafenrabatt: '..math.floor(e.HafenRabatt[level+1]*100)..'%')}
   if target~=1 and level+1==3 then q.lines[#q.lines+1]='Manufaktur: '..DATA.cities[target].manufaktur.name end
  else
   requireValue(target~=1,'Luebeck kann nicht verkauft werden')
   for _,v in ipairs(c.ships) do requireValue(v.status==0 or v.target~=target,'Es laufen Fahrten zu diesem Kontor') end
   q.delta=officeValue(c,target) c.offices[target]=0 q.lines={'Kontor '..DATA.cities[target].name..' verkaufen'}
  end
 elseif action=='buy' then
  integer(args.kind,1,3,'Unbekannter Schiffstyp') local t=DATA.types[args.kind]
  requireValue(c.offices[1]>=t.Stufe,'Stammkontor Stufe '..t.Stufe..' erforderlich')
  requireValue(#c.ships<32,'Flotte voll: hoechstens 32 Schiffe') requireValue(c.nextId<0xffffffff,'Schiffskennungen erschoepft')
  c.ships[#c.ships+1]={id=c.nextId,kind=args.kind,guns=0,status=0,target=0,salt=0,good=0,season=0,amount=0}
  c.nextId=c.nextId+1 q.delta=-t.Kaufpreis q.lines={t.Name,'Ladung '..t.Ladung..', Fahrtfaktor '..t.Fahrtfaktor,'Sturmverlust-Faktor '..t.Sturmfaktor}
 else
  requireValue(action=='gunsBuy' or action=='gunsSell' or action=='shipSell','Unbekannte Firmenaktion')
  requireValue(type(args.ids)=='table' and #args.ids>0,'Mindestens ein Schiff waehlen')
  local seen={} local remove={}
  for _,id in ipairs(args.ids) do
   requireValue(not seen[id],'Schiff doppelt ausgewaehlt') seen[id]=true local v=ship(c,id)
   requireValue(v.status==0,'Schiff '..id..' ist auf See')
   if action=='gunsBuy' then
    requireValue(v.guns<e.guns.max_stufe,'Schiff '..id..': maximale Geschuetzstufe')
    v.guns=v.guns+1 q.delta=ECON.add(q.delta,-e.guns.kosten_pro_stufe)
    q.lines[#q.lines+1]='#'..id..': Geschuetze auf '..v.guns
   elseif action=='gunsSell' then
    requireValue(v.guns>0,'Schiff '..id..': keine Geschuetze') v.guns=v.guns-1
    q.delta=ECON.add(q.delta,e.guns.kosten_pro_stufe//2) q.lines[#q.lines+1]='#'..id..': Geschuetze auf '..v.guns
   else q.delta=ECON.add(q.delta,shipValue(v)) remove[id]=true q.lines[#q.lines+1]='#'..id..': Schiff samt Geschuetzen verkaufen' end
  end
  if action=='shipSell' then for i=#c.ships,1,-1 do if remove[c.ships[i].id] then table.remove(c.ships,i) end end end
 end
 c.money=ECON.add(c.money,q.delta) return q
end
function ECON.investQuote(s,action,args)
 local copy,q=transaction(s,function(c) return investment(c,action,args) end)
 q.money=copy.money q.bankrupt=copy.bankrupt return q
end
function ECON.invest(s,action,args)
 return transaction(s,function(c) return investment(c,action,args) end)
end
