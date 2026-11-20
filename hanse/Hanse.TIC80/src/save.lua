SAVE={size=432,version=2,magic=0x314e4148}
local function integer(v,lo,hi,name)
 assert(math.type(v)=='integer' and v>=lo and v<=hi,'Ungueltig: '..name)
end
local function sequence(t,n,name)
 assert(type(t)=='table' and #t==n,'Ungueltig: '..name)
 for k in pairs(t) do assert(math.type(k)=='integer' and k>=1 and k<=n,'Ungueltig: '..name) end
end
function SAVE.validate(s)
 assert(type(s)=='table','Zustand fehlt')
 integer(s.money,math.mininteger,math.maxinteger,'Geld')
 integer(s.round,1,0xffffffff,'Runde') integer(s.year,1,65535,'Startjahr')
 integer(s.month,1,12,'Startmonat') integer(s.minus,0,3,'Minuszaehler')
 assert(type(s.bankrupt)=='boolean','Bankrottstatus fehlt')
 assert(s.minus<3 or s.bankrupt,'Dritter Minusmonat ohne Bankrott')
 integer(s.rng,1,0xffffffff,'Zufall') integer(s.nextId,1,0xffffffff,'Naechste Kennung')
 sequence(s.offices,8,'Kontore') sequence(s.stock,14,'Lager') sequence(s.market,14,'Markt')
 for i,v in ipairs(s.offices) do integer(v,(i==1) and 1 or 0,3,'Kontorstufe') end
 for i,v in ipairs(s.stock) do integer(v,0,65535,'Bestand') integer(s.market[i],0,600,'Saettigung') end
 assert(type(s.ships)=='table' and #s.ships<=32,'Hoechstens 32 Schiffe')
 sequence(s.ships,#s.ships,'Schiffsliste')
 local ids={}
 for _,v in ipairs(s.ships) do
  integer(v.id,1,0xfffffffe,'Schiffskennung') assert(not ids[v.id] and v.id<s.nextId,'Schiffskennung doppelt/zu gross') ids[v.id]=true
  integer(v.kind,1,3,'Schiffstyp') integer(v.guns,0,3,'Geschuetze') integer(v.status,0,1,'Status')
  if v.status==0 then
   for _,k in ipairs({'target','salt','good','season','amount'}) do assert(v[k]==0,'Hafenschiff mit Auftrag') end
  else
   integer(v.target,2,8,'Ziel') assert(s.offices[v.target]>0,'Ziel ohne Kontor')
   local c=DATA.cities[v.target] integer(v.good,1,14,'Rueckware')
   local id=DATA.goods[v.good].id
   assert(id==c.tauschware or (s.offices[v.target]==3 and id==c.manufaktur.ware),'Unzulaessige Rueckware')
   integer(v.salt,1,DATA.types[v.kind].Ladung,'Salz') integer(v.amount,1,DATA.types[v.kind].Ladung,'Rueckmenge')
   integer(v.season,1,4,'Abfahrtsjahreszeit')
  end
 end
 return true
end
function SAVE.crc(bytes)
 local crc=0xffffffff
 for i=1,#bytes do
  crc=crc ~ bytes:byte(i)
  for _=1,8 do crc=(crc>>1) ~ ((crc&1)==1 and 0xedb88320 or 0) end
 end
 return (~crc)&0xffffffff
end
function SAVE.encode(s,generation)
 SAVE.validate(s) generation=generation or 0 integer(generation,0,0xffffffff,'Generation')
 local payload=string.pack('<i8I4I2BBI4I4BBI4I2',s.money,s.round,s.year,s.month,s.minus,
  s.rng,s.nextId,#s.ships,s.bankrupt and 1 or 0,DATA.fingerprint,0)
 for _,v in ipairs(s.offices) do payload=payload..string.pack('B',v) end
 for _,v in ipairs(s.market) do payload=payload..string.pack('<I2',v) end
 for _,v in ipairs(s.stock) do payload=payload..string.pack('<I2',v) end
 for i=1,32 do
  local v=s.ships[i]
  if v then
   local flags=(v.kind-1)|(v.guns<<2)|(v.status<<4)|((v.status==1 and v.season-1 or 0)<<5)
   local cargo=v.status==1 and ((v.target-1)|(v.good<<3)) or 0
   payload=payload..string.pack('<I4BBI2I2',v.id,flags,cargo,v.salt,v.amount)
  else payload=payload..string.rep('\0',10) end
 end
 assert(#payload==SAVE.size-16,'Falsche Formatgroesse')
 local meta=string.pack('<I2I2I4',SAVE.version,SAVE.size,generation)
 return string.pack('<I4',SAVE.magic)..meta..string.pack('<I4',SAVE.crc(meta..payload))..payload
end
function SAVE.decode(bytes)
 assert(type(bytes)=='string' and #bytes>=SAVE.size,'Speicher unvollstaendig')
 local magic,version,length,generation,crc=string.unpack('<I4I2I2I4I4',bytes)
 assert(magic==SAVE.magic,'Keine gueltige Sicherung') assert(version==SAVE.version,'Unbekannte Speicherversion')
 assert(length==SAVE.size,'Falsche Speicherlaenge')
 assert(crc==SAVE.crc(bytes:sub(5,12)..bytes:sub(17,length)),'Pruefsumme falsch')
 local money,round,year,month,minus,rng,nextId,count,bankrupt,fingerprint,reserved,pos=
  string.unpack('<i8I4I2BBI4I4BBI4I2',bytes,17)
 assert(fingerprint==DATA.fingerprint,'Spieldaten passen nicht') assert(reserved==0 and bankrupt<=1 and count<=32,'Format ungueltig')
 local s={money=money,round=round,year=year,month=month,minus=minus,rng=rng,nextId=nextId,
  bankrupt=bankrupt==1,offices={},market={},stock={},ships={}}
 for i=1,8 do s.offices[i],pos=string.unpack('B',bytes,pos) end
 for i=1,14 do s.market[i],pos=string.unpack('<I2',bytes,pos) end
 for i=1,14 do s.stock[i],pos=string.unpack('<I2',bytes,pos) end
 for i=1,32 do
  if i<=count then
   local id,flags,cargo,salt,amount
   id,flags,cargo,salt,amount,pos=string.unpack('<I4BBI2I2',bytes,pos)
   assert((flags&0x80)==0 and (cargo&0x80)==0 and (flags&3)<3,'Ungueltige Schiffbits')
   local status=(flags>>4)&1
   assert(status==1 or (cargo==0 and (flags&0x60)==0),'Hafenschiff mit Fahrtbits')
   s.ships[i]={id=id,kind=(flags&3)+1,guns=(flags>>2)&3,status=status,
    target=status==1 and (cargo&7)+1 or 0,salt=salt,good=(cargo>>3)&15,
    season=status==1 and ((flags>>5)&3)+1 or 0,amount=amount}
  else assert(bytes:sub(pos,pos+9)==string.rep('\0',10),'Unbenutzter Schiffseintrag') pos=pos+10 end
 end
 SAVE.validate(s) return s,generation
end
function SAVE.read(slot)
 local data={}
 for i=0,SAVE.size//4-1 do data[#data+1]=string.pack('<I4',pmem(slot*128+i)&0xffffffff) end
 local ok,s,g=pcall(SAVE.decode,table.concat(data))
 if ok then return {state=s,generation=g,slot=slot} end
end
function SAVE.latest()
 local a,b=SAVE.read(0),SAVE.read(1)
 if not a then return b end if not b then return a end
 local delta=(b.generation-a.generation)&0xffffffff
 return (delta>0 and delta<0x80000000) and b or a
end
function SAVE.save(s)
 -- Validate and encode completely before touching either slot.
 local previous=SAVE.latest()
 local generation=previous and ((previous.generation+1)&0xffffffff) or 1
 local bytes=SAVE.encode(s,generation)
 local slot=previous and (1-previous.slot) or 0 local base=slot*128
 pmem(base,0)
 for i=1,SAVE.size//4-1 do pmem(base+i,(string.unpack('<I4',bytes,1+i*4))) end
 for i=SAVE.size//4,127 do pmem(base+i,0) end
 pmem(base,SAVE.magic)
 local check=SAVE.read(slot)
 assert(check and check.generation==generation,'Schreibpruefung fehlgeschlagen')
 return generation
end
function SAVE.load()
 local v=SAVE.latest() assert(v,'Keine gueltige Sicherung vorhanden')
 return v.state,v.generation
end
