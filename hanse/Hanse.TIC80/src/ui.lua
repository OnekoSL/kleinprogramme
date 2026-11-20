UI={page='map',port=1,cursors={fleet=1,stock=1,menu=1,firm=1},marks={fleet={},stock={}},
 hits={},left=false}
local months={'Jan','Feb','Maerz','Apr','Mai','Jun','Jul','Aug','Sep','Okt','Nov','Dez'}
local menu={'Seekarte','Flotte','Lager','Monatswechsel','Monatsbericht','Speichern','Laden','Neues Spiel','Hilfe','Firma'}
local startMenu={'Fortsetzen','Neues Spiel','Hilfe'}
local function text(s,x,y,c) return print(tostring(s),x,y,c or 4,false,1,true) end
local function fit(s,width)
 s=tostring(s) local original=s
 while #s>0 and text(s,0,-20)>width do s=s:sub(1,-2) end
 if s~=original then s=s:sub(1,math.max(0,#s-2))..'..' end
 return s
end
local function compact(n)
 local s=tostring(n) if #s<=11 then return s end
 return s:sub(1,8)..'..'
end
function UI.reset()
 UI.page='map' UI.port=1 UI.cursors={fleet=1,stock=1,menu=1,firm=1}
 UI.manufacture=false UI.marks={fleet={},stock={}} UI.dialog=nil UI.report=nil UI.reportOffset=1 UI.started=true
end
function UI.count()
 if UI.page=='fleet' then return #GAME.ships end
 if UI.page=='stock' then return 14 end
 if UI.page=='firm' then return 2 end
 if UI.page=='menu' then return #menu end
 if UI.page=='start' then return #startMenu end
 return 8
end
function UI.cursor()
 return (UI.page=='map' or UI.page=='port') and UI.port or UI.cursors[UI.page] or 1
end
function UI.visible()
 local cursor=UI.cursor() local count=UI.count()
 return math.max(1,math.min(cursor-5,math.max(1,count-5)))
end
local function info(title,message) UI.dialog={title,message,kind='info',offset=1} end
local function protect(fn)
 local ok,err=pcall(fn)
 if not ok then info('Aktion nicht moeglich',tostring(err):gsub('^.-:%d+: ','')) end
end
local function selected(page)
 local ids={}
 for i=1,(page=='fleet' and #GAME.ships or 14) do
  if UI.marks[page][page=='fleet' and GAME.ships[i].id or i] then ids[#ids+1]=i end
 end
 if #ids==0 and (page~='fleet' or #GAME.ships>0) then ids={UI.cursors[page]} end return ids
end
UI.selected=selected
local function preview()
 local d=UI.dialog
 if d.kind=='trip' then
  local q=ECON.fleetQuote(GAME,d.ids,d.target,d.quantity,d.manufacture) d.quote=q
  d.lines={DATA.cities[d.target].name..': '..#d.ids..' Schiff(e)',
   'Salz je Schiff: '..d.quantity,'Kosten gesamt: '..q.cost..' M',
   'Rueckware: '..q.amount..' '..DATA.goods[q.good].name,
   'Risiko: '..math.floor(q.risk*100+0.5)..' Prozent',
   'Erloes heute: '..q.today..' M (ungesichert)'}
 elseif d.kind=='sale' then
  local orders=d.orders or {{good=d.good,amount=d.quantity}}
  local q=ECON.salesQuote(GAME,orders) d.quote=q
  d.lines={}
  for _,o in ipairs(q.items) do d.lines[#d.lines+1]=o.amount..' '..DATA.goods[o.good].name..': '..o.revenue..' M' end
  table.insert(d.lines,1,'Erloes gesamt: '..q.total..' M')
 end
end
UI.preview=preview
function UI.load()
 local state=SAVE.load()
 if ECON.insolvent(state) then state.bankrupt=true end
 GAME=state UI.reset()
end
function UI.fresh()
 UI.seedCounter=(UI.seedCounter or 0)+1
 local seed=(((tstamp and tstamp() or 2463534242)~math.floor(time and time() or 0)) + UI.seedCounter)&0xffffffff
 if seed==0 then seed=1 end
 GAME=STATE.new(false,seed) UI.reset()
end
local function monthQuestion()
 assert(not GAME.bankrupt,'BANKROTT: kein Monatswechsel')
 UI.dialog={'Monat abschliessen?','Vorher wird automatisch gespeichert.',kind='month'}
end
function UI.action(action,value)
 if action=='close' or action=='back' and UI.dialog then UI.dialog=nil return end
 if UI.dialog then
  local d=UI.dialog
  if action=='choose' and d.kind=='choice' then d.choice=value action='confirm' end
  if action=='mark' and d.kind=='trip' and GAME.offices[d.target]==3 then
   d.manufacture=not d.manufacture UI.manufacture=d.manufacture preview()
  elseif action=='adjust' and d.maximum then
   local quantity=math.max(1,math.min(d.maximum,d.quantity+value))
   local before=d.quantity d.quantity=quantity
   local ok=pcall(preview) if not ok then d.quantity=before preview() end
  elseif action=='maximum' and d.maximum then d.quantity=d.maximum preview()
  elseif action=='scroll' and d.kind=='choice' then d.choice=math.max(1,math.min(#d.options,d.choice+value))
  elseif action=='scroll' then d.offset=math.max(1,math.min(math.max(1,#(d.lines or {})-5),(d.offset or 1)+value))
  elseif action=='confirm' then protect(function()
   if d.kind=='choice' then d.run(d.choice)
   elseif d.kind=='investment' then GAME=ECON.invest(GAME,d.operation,d.args) UI.pruneFleet() info('Firmenaktion ausgefuehrt',d.lines[1])
   elseif d.kind=='build' then GAME=ECON.build(GAME,d.target) info('Kontor errichtet',DATA.cities[d.target].name)
   elseif d.kind=='trip' then GAME=ECON.dispatch(GAME,d.ids,d.target,d.quantity,d.manufacture) UI.marks.fleet={} info('Auf Fahrt','Rueckkehr beim naechsten Monatswechsel.')
   elseif d.kind=='sale' then GAME=ECON.sell(GAME,d.orders or {{good=d.good,amount=d.quantity}}) UI.marks.stock={} info('Ware verkauft',d.quote.total..' Mark Erloes')
   elseif d.kind=='month' then
    local nextState,report=ECON.month(GAME) GAME=nextState UI.report=report
    UI.dialog={'Monatsbericht','',kind='report',lines=report,offset=1}
   elseif d.kind=='new' then UI.fresh()
   else UI.dialog=nil end
   if GAME.bankrupt and UI.dialog and UI.dialog.kind=='info' then UI.dialog[2]=UI.dialog[2]..' / '..ECON.reason(GAME) end
  end) end
  return
 end
 if action=='company' then UI.page='firm' return end
 if action=='office' then protect(UI.officeMenu) return end
 if action=='purchase' then UI.cursors.firm=1 protect(UI.purchaseMenu) return end
 if action=='upgradeHome' then UI.cursors.firm=2 protect(function() UI.investment('upgrade',{target=1}) end) return end
 if action=='firmDetail' then protect(function() info('Firmenwerte','Besitz '..ECON.possessions(GAME)..' / Vermoegen '..ECON.netWorth(GAME)) end) return end
 if action=='wareMode' then
  if UI.port>1 and GAME.offices[UI.port]==3 then UI.manufacture=not UI.manufacture end return
 end
 if action=='cash' then info('Bargeld',tostring(GAME.money)..' Mark') return end
 if action=='menu' then UI.page=UI.started and 'menu' or 'start' return end
 if action=='back' then
  if UI.started and (UI.page=='map' or UI.page=='port') then protect(monthQuestion)
  else UI.page=UI.started and 'map' or 'start' end
  return
 end
 if action=='page' then if UI.started then UI.page=(value=='port') and 'map' or value end return end
 if action=='portselect' then if UI.started then if UI.port~=value then UI.manufacture=false end UI.port=value UI.page='map' end return end
 if action=='select' then
  if UI.page=='map' or UI.page=='port' then if UI.port~=value then UI.manufacture=false end UI.port=value else UI.cursors[UI.page]=value end return
 end
 if action=='move' then
  if UI.page=='help' then return end
  local n=UI.count() if n==0 then return end
  local cur=math.max(1,math.min(n,UI.cursor()+value))
  if UI.page=='map' or UI.page=='port' then if UI.port~=cur then UI.manufacture=false end UI.port=cur else UI.cursors[UI.page]=cur end return
 end
 if action=='mark' and (UI.page=='map' or UI.page=='port') then UI.action('wareMode') return end
 if action=='mark' and (UI.page=='fleet' or UI.page=='stock') then
  local cur=value or UI.cursor()
  if cur>=1 and cur<=UI.count() then local id=UI.page=='fleet' and GAME.ships[cur].id or cur UI.marks[UI.page][id]=not UI.marks[UI.page][id] end return
 end
 if action~='confirm' then return end
 protect(function()
  if UI.page=='map' or UI.page=='port' then
   if UI.port==1 then UI.page='stock'
   elseif GAME.offices[UI.port]==0 then
    local cost=ECON.buildQuote(GAME,UI.port)
    UI.dialog={'Kontor bauen?',cost..' Mark / '..DATA.cities[UI.port].name,kind='build',target=UI.port}
   else UI.page='fleet' end
  elseif UI.page=='fleet' then UI.fleetActions()
  elseif UI.page=='firm' then if UI.cursors.firm==2 then UI.investment('upgrade',{target=1}) else UI.purchaseMenu() end
  elseif UI.page=='stock' then
   local marks=false for _,v in pairs(UI.marks.stock) do if v then marks=true end end
   local d={'Verkauf bestaetigen','',kind='sale',offset=1}
   if marks then d.orders={} for _,i in ipairs(selected('stock')) do
    if GAME.stock[i]>0 then d.orders[#d.orders+1]={good=i,amount=GAME.stock[i]} end
   end
   else d.good=UI.cursor() d.maximum=GAME.stock[d.good] d.quantity=d.maximum end
   UI.dialog=d preview()
  elseif UI.page=='help' then UI.action('back')
  elseif UI.page=='start' then
   local cur=UI.cursors.start or 1
   if cur==1 then assert(SAVE.latest(),'Keine gueltige Sicherung. Neues Spiel waehlen.') UI.load()
   elseif cur==2 then UI.fresh() else UI.page='help' end
  elseif UI.page=='menu' then
   local cur=UI.cursors.menu
   if cur<=3 then UI.page=({'map','fleet','stock'})[cur]
   elseif cur==4 then monthQuestion()
   elseif cur==5 then assert(UI.report,'Noch kein Monatsbericht') UI.dialog={'Monatsbericht','',kind='report',lines=UI.report,offset=1}
   elseif cur==6 then SAVE.save(GAME) info('Gespeichert','Manuell und automatisch: gleiche Sicherungsfolge.')
   elseif cur==7 then UI.load() info('Geladen','Die letzte gueltige Sicherung wurde geladen.')
   elseif cur==8 then UI.dialog={'Neues Spiel?','Die laufende Partie wird ersetzt.',kind='new'}
   elseif cur==9 then UI.page='help' else UI.page='firm' end
  end
 end)
end
function UI.step(input)
 if UI.dialog then
  if input.back then UI.action('back')
  elseif input.confirm then UI.action('confirm')
  elseif input.mark then UI.action('mark')
  elseif input.left then UI.action(UI.dialog.maximum and 'adjust' or 'scroll',-1)
  elseif input.right then UI.action(UI.dialog.maximum and 'adjust' or 'scroll',1)
  elseif input.up then UI.action(UI.dialog.maximum and 'adjust' or 'scroll',UI.dialog.maximum and 10 or -1)
  elseif input.down then UI.action(UI.dialog.maximum and 'adjust' or 'scroll',UI.dialog.maximum and -10 or 1) end
 elseif input.menu then UI.action('menu')
 elseif input.back then UI.action('back')
 elseif input.confirm then UI.action('confirm')
 elseif input.mark then UI.action('mark')
 elseif input.up or input.left then UI.action('move',-1)
 elseif input.down or input.right then UI.action('move',1) end
 if input.wheel and input.wheel~=0 then
  UI.action(UI.dialog and 'scroll' or 'move',input.wheel>0 and -1 or 1)
 end
 if input.click then
  if UI.started and not UI.dialog and input.x>=0 and input.x<139 and input.y>=12 and input.y<124 then
   local best,distance=nil,50
   for i=1,8 do local x,y=UI.portPosition(i) local d=(input.x-x)^2+(input.y-y)^2
    if d<distance then best,distance=i,d end
   end
   if best then UI.action('portselect',best) return end
  end
  for i=#UI.hits,1,-1 do
   local h=UI.hits[i]
   if input.x>=h.x and input.x<h.x+h.w and input.y>=h.y and input.y<h.y+h.h then
    if h.select then UI.action('select',h.select) end
    UI.action(h.action,h.value) break
   end
  end
 end
end
local function hit(x,y,w,h,action,value,select)
 UI.hits[#UI.hits+1]={x=x,y=y,w=w,h=h,action=action,value=value,select=select}
end
local function button(label,x,y,w,action,value)
 rect(x,y,w,11,5) rectb(x,y,w,11,4) text(label,x+3,y+2,12) hit(x,y,w,11,action,value)
end
function UI.portPosition(i)
 local p=MAP.ports[DATA.cities[i].id]
 return p[1],p[2]
end
local function map_panel()
 rect(0,12,139,112,1)
 clip(0,12,139,112)
 local function draw(rows,color)
  for y,row in ipairs(rows) do for p=1,#row,4 do
   local a=tonumber(row:sub(p,p+1),16) local b=tonumber(row:sub(p+2,p+3),16)
   rect(MAP.x+a,MAP.y+y-1,b-a+1,1,color)
  end end
 end
 draw(MAP.land,7) draw(MAP.coast,9)
 for i=1,8 do local x,y=UI.portPosition(i)
  circ(x,y,1,GAME.offices[i]>0 and 10 or 12)
 end
 local sx,sy=UI.portPosition(UI.port) circb(sx,sy,3,12)
 clip()
 line(139,12,139,123,4)
end
local function pane_title(label) text(fit(label,94),143,26,4) end
local function tabs()
 button('Hafen',142,12,31,'page','map')
 button('Flotte',175,12,33,'page','fleet')
 button('Lager',210,12,29,'page','stock')
end
local function port_panel()
 local c=DATA.cities[UI.port] pane_title(c.name)
 text('Kontor '..GAME.offices[UI.port],143,37)
 if c.heimatmarkt then
  text('Heimatlager',143,50)
  text(DATA.capacity[GAME.offices[1]]..' je Ware',143,61)
  text('Waren verkaufen',143,78)
  text('im Lager',143,88)
 else
  local function name(id) for _,w in ipairs(DATA.goods) do if w.id==id then return w.name end end end
  if GAME.offices[UI.port]==3 then button(UI.manufacture and 'Manufaktur A' or 'Grundware A',143,46,95,'wareMode') else text('Grundware:',143,48) end
  text(fit(name(UI.manufacture and c.manufaktur.ware or c.tauschware),94),143,59)
  if GAME.offices[UI.port]==3 then
   text(fit(c.manufaktur.name,94),143,69) text('Hafenrabatt 10%',143,78)
  else text('Manufaktur ab St.3',143,69) text(fit(name(c.manufaktur.ware),94),143,78) end
  text('Bau '..c.kontor_baukosten..' M',143,90)
  text('Fahrt '..c.fahrtkosten..' M',143,100)
 end
 if UI.port==1 then button('Lager',143,111,46,'confirm') button('Firma',192,111,46,'company')
 elseif GAME.offices[UI.port]==0 then button('Kontor bauen',143,111,95,'confirm')
 else button('Fahrt',143,111,46,'confirm') button('Kontor',192,111,46,'office') end
end
local function list_panel()
 local fleet=UI.page=='fleet' local cur=UI.cursor() local n=UI.count() local first=UI.visible()
 pane_title((fleet and 'Flotte ' or 'Lager ')..(n==0 and 0 or cur)..'/'..n)
 for row=0,5 do
  local i=first+row if i>n then break end local y=35+row*10
  rect(142,y,96,9,i==cur and 6 or 13)
  local color=i==cur and 12 or 4
  text(UI.marks[UI.page][fleet and GAME.ships[i].id or i] and '[x]' or '[ ]',143,y+1,color)
  hit(142,y,14,9,'mark',i,i)
  local label
  if fleet then
   local s=GAME.ships[i]
   label='#'..s.id..' '..({'Handel','Fracht','Fern'})[s.kind]..' '..(s.status==1 and 'S' or 'H')
  else label=DATA.goods[i].name end
  text(fit(label,80),158,y+1,color) hit(157,y,81,9,'select',i)
 end
 if n>0 then
  if fleet then
   text('Geschuetze '..GAME.ships[cur].guns..' / '..DATA.types[GAME.ships[cur].kind].Ladung,143,95)
   text(fit(UI.port==1 and 'Ziel auf Karte waehlen' or DATA.cities[UI.port].name,94),143,104)
  else text(fit(GAME.stock[cur]..' St. / '..STATE.price(GAME,cur)..' M',94),143,99) end
 end
 button('^',142,111,18,'move',-1) button('v',162,111,18,'move',1)
 button('Mark',182,111,29,'mark') button('Tun',213,111,25,'confirm')
end
local function menu_panel()
 local entries=UI.page=='start' and startMenu or menu
 pane_title(UI.page=='start' and 'Hanse / Start' or 'Menue')
 local cur=UI.cursor() local first=UI.visible()
 for row=0,5 do local i=first+row if i>#entries then break end local y=35+row*10
  rect(142,y,96,9,i==cur and 6 or 13)
  text(fit(entries[i],88),145,y+1,UI.page=='start' and i==1 and not UI.canContinue and 14 or i==cur and 12 or 4) hit(142,y,96,9,'confirm',nil,i)
 end
 button('^',142,111,22,'move',-1) button('v',166,111,22,'move',1)
 if UI.started then button('Hafen',192,111,46,'back') else text(fit(UI.startMessage or '',94),143,99,2) end
end
local function firm_panel()
 pane_title('Firma / '..ECON.rank(GAME))
 text('Kasse '..compact(GAME.money),143,38)
 local ok,worth=pcall(ECON.netWorth,GAME)
 text(fit('Besitz '..ECON.possessions(GAME),94),143,49)
 text(fit(ok and ('Vermoegen '..compact(worth)) or 'Wert zu gross!',94),143,60,ok and 4 or 2)
 hit(142,37,96,30,'firmDetail')
 text('Kontor Stufe '..GAME.offices[1],143,72) text('Schiffe '..#GAME.ships..'/32',143,83)
 button((UI.cursors.firm==1 and '> ' or '')..'Schiff kaufen',143,97,95,'purchase')
 button((UI.cursors.firm==2 and '> ' or '')..'Kontor ausbauen',143,111,95,'upgradeHome')
end
local function help_panel()
 pane_title('Hilfe')
 local lines={'Pfeile: Auswahl','Z: Aktion','X: Zurueck/Monat','A: Mark./Warenwahl','S: Menue',
  'Klick: Auswaehlen','Rad: Liste bewegen','Menge: +/-1, +/-10'}
 for i,s in ipairs(lines) do text(fit(s,94),143,27+i*9) end
 button('Hafen',143,111,95,'back')
end
function UI.render()
 UI.hits={} cls(0)
 rect(140,12,100,112,13)
 map_panel() tabs()
 if UI.page=='map' or UI.page=='port' then port_panel()
 elseif UI.page=='fleet' or UI.page=='stock' then list_panel()
 elseif UI.page=='firm' then firm_panel()
 elseif UI.page=='menu' or UI.page=='start' then menu_panel()
 else help_panel() end
 rect(0,0,240,12,5)
 local year,month=STATE.date(GAME)
 text(months[month]..' '..year,4,3,12) text(GAME.bankrupt and 'PLEITE' or 'HANSE',92,3,GAME.bankrupt and 2 or 10)
 local money=compact(GAME.money)..' M' local width=text(money,0,-20)
 text(money,236-width,3,GAME.money<0 and 2 or 12) hit(125,0,115,12,'cash')
 rect(0,124,240,12,5)
 button('Z OK',0,124,46,'confirm')
 button(UI.started and not UI.dialog and (UI.page=='map' or UI.page=='port') and 'X Monat' or 'X Zurueck',48,124,67,'back')
 button('A Mark.',117,124,55,'mark') button('S Menue',174,124,66,'menu')
 if UI.dialog then
  local d=UI.dialog UI.hits={}
  rect(7,16,226,107,13) rectb(7,16,226,107,4)
  text(fit(d[1],214),13,22,2)
  local lines={}
  for _,value in ipairs(d.lines or {d[2]}) do
   local rest=tostring(value)
   while #rest>0 do
    local n=#rest while n>1 and text(rest:sub(1,n),0,-20)>210 do n=n-1 end
    lines[#lines+1]=rest:sub(1,n) rest=rest:sub(n+1)
   end
  end
  if d.kind=='choice' then
   for i,label in ipairs(d.options) do
    local y=35+(i-1)*10 rect(12,y,216,9,i==d.choice and 6 or 13)
    text(fit(label,210),15,y+1,i==d.choice and 12 or 4) hit(12,y,216,9,'choose',i)
   end
  else
   local offset=math.min(d.offset or 1,math.max(1,#lines-5))
   for i=0,5 do if lines[offset+i] then text(lines[offset+i],13,35+i*8) end end
   if #lines>6 then text(offset..'/'..#lines,13,84,4) end
  end
  if d.maximum then
   button('-10',13,91,34,'adjust',-10) button('-1',50,91,30,'adjust',-1)
   button('+1',83,91,30,'adjust',1) button('+10',116,91,34,'adjust',10) button('Max',153,91,34,'maximum')
   if d.kind=='trip' and GAME.offices[d.target]==3 then button('Ware A',190,91,35,'mark') end
  elseif #lines>6 then button('^',13,91,30,'scroll',-1) button('v',46,91,30,'scroll',1) end
  local confirmation=d.kind~='info' and d.kind~='report'
  if confirmation then button('Bestaetigen Z',13,108,104,'confirm') end
  button(confirmation and 'Abbrechen X' or 'Schliessen',123,108,102,'close')
 end
end
