STATE={}
function STATE.copy(value)
 if type(value)~='table' then return value end
 local out={} for k,v in pairs(value) do out[k]=STATE.copy(v) end return out
end
function STATE.new(expanded,seed)
 local s={money=10000,round=1,year=1400,month=3,minus=0,bankrupt=false,
  rng=seed or 2463534242,nextId=4,offices={},stock={},market={},ships={}}
 for i=1,8 do s.offices[i]=(i==1) and 1 or 0 end
 for i=1,14 do s.stock[i]=0 s.market[i]=0 end
 for i=1,(expanded and 32 or 3) do
  local t=expanded and ((i-1)%3+1) or 1
  local ship={id=i,kind=t,guns=expanded and i%4 or 0,status=0,target=0,salt=0,good=0,season=0,amount=0}
  if expanded and i%2==0 then
   ship.status=1 ship.target=(i%7)+2 ship.salt=DATA.types[t].Ladung
   local id=DATA.cities[ship.target].tauschware
   if i%4==0 then id=DATA.cities[ship.target].manufaktur.ware end
   for g,w in ipairs(DATA.goods) do if w.id==id then ship.good=g end end
   ship.season=(i%4)+1 ship.amount=math.floor(ship.salt*0.7)
  end
  s.ships[i]=ship
 end
 if expanded then
  s.money=123456789 s.round=22 s.nextId=33
  for i=1,8 do s.offices[i]=3 end
  for i=1,14 do s.stock[i]=2000 s.market[i]=600 end
 end
 return s
end
function STATE.date(s)
 local m=s.month-1+s.round-1
 return s.year+m//12,m%12+1
end
function STATE.season(s)
 local _,m=STATE.date(s)
 for i,v in ipairs(DATA.calendar.Jahreszeiten) do
  for _,n in ipairs(v.Monate) do if n==m then return i end end
 end
end
function STATE.price(s,g)
 return ECON.price(s,g)
end
function STATE.weather(ship)
 if ship.status==0 then return nil end
 local basis=DATA.cities[ship.target].ereignisrisiko
 local share=DATA.events.anteil_sturm
 local factor=DATA.calendar.Jahreszeiten[ship.season].Sturmfaktor
 if factor==1 then return basis,share end
 local pirates=basis*(1-share)
 local storm=math.min(1-pirates,basis*share*factor)
 return storm+pirates,storm/(storm+pirates)
end
