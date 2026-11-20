local function choice(title,options,run)
 UI.dialog={title,'',kind='choice',options=options,choice=1,run=run,offset=1}
end
function UI.investment(action,args)
 local q=ECON.investQuote(GAME,action,args)
 local lines={q.delta<0 and ('Kosten: '..(-q.delta)..' Mark') or ('Erloes: '..q.delta..' Mark'),'Kasse danach: '..q.money..' Mark'}
 if q.bankrupt then lines[#lines+1]='ACHTUNG: danach BANKROTT' end
 for _,line in ipairs(q.lines) do lines[#lines+1]=line end
 UI.dialog={'Firmenaktion bestaetigen','',kind='investment',operation=action,args=args,lines=lines,offset=1}
end
function UI.purchaseMenu()
 local options={}
 for i,t in ipairs(DATA.types) do options[i]=(GAME.offices[1]<t.Stufe and '[gesperrt] ' or '')..({'Handel','Fracht','Fernhandel'})[i]..': '..t.Kaufpreis..' M' end
 choice('Schiff kaufen (einzeln)',options,function(i) UI.investment('buy',{kind=i}) end)
end
function UI.officeMenu()
 local target=UI.port
 choice('Kontor '..DATA.cities[target].name,{'Ausbauen','Kontor verkaufen'},function(i)
  UI.investment(i==1 and 'upgrade' or 'officeSell',{target=target})
 end)
end
function UI.fleetActions()
 choice('Aktion fuer ausgewaehlte Schiffe',{'Fahrt vorbereiten','Geschuetze kaufen (+1)','Geschuetze verkaufen (-1)','Schiffe verkaufen'},function(i)
  local ids={}
  for _,row in ipairs(UI.selected('fleet')) do ids[#ids+1]=GAME.ships[row].id end
  if i==1 then
   assert(#ids>0,'Keine Schiffe vorhanden') local maximum=65535
   for _,v in ipairs(GAME.ships) do for _,id in ipairs(ids) do if v.id==id then maximum=math.min(maximum,DATA.types[v.kind].Ladung) end end end
   UI.dialog={'Fahrt bestaetigen','',kind='trip',ids=ids,target=UI.port,quantity=maximum,maximum=maximum,offset=1,manufacture=UI.manufacture}
   UI.preview()
  else UI.investment(({'','gunsBuy','gunsSell','shipSell'})[i],{ids=ids}) end
 end)
end
function UI.pruneFleet()
 local present={} for _,v in ipairs(GAME.ships) do present[v.id]=true end
 for id in pairs(UI.marks.fleet) do if not present[id] then UI.marks.fleet[id]=nil end end
 UI.cursors.fleet=math.max(1,math.min(UI.cursors.fleet,#GAME.ships))
end
