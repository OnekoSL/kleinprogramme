pico-8 cartridge // http://www.pico-8.com
version 42
__lua__
-- lichter
-- connected lights, one to four layers
pack=split([[00000000000000ba01
00000000000000c302
000000000000006503
000000000000160703
000000000000117103
0000000000005f6c04
000000000000b98104
000000000000c47105
00000000000080f105
000000000000d21f06
000000000000546b06
000000000000184a07
0000000000009c6b07
000000000000936d07
000000000000e3dd07
000000000000bbc707
000000000000a68907
000000000000521807
000000000000ad8e07
000000000000e8da07
00000000000071b507
000000000000b6c907
00000000000067fc07
0000000000003fe607
0000000000001e2702
000000000000262402
00000000000077cb03
00000000000069a803
0000000000000ac304
000000000000aab104
000000000000de5805
000000000001c3a405
000000000003d33006
000000000003fc1b06
000000009b96c98404
00000000314315d404
0000000009299d7d05
0000000020f876ef05
00000000289072d806
00000000012a51d906
00000000215027db07
000000001d4edc0307
000000007fd6750208
0000000055aab19f08
000000007cfee6ed08
00000000b0d706c708
00000000f112254408
00000000b2e5ee3408
00000000fb5b62ad08
00000000078191e003
00000000016c2e5b03
0000000004644e1704
000000000611a85404
0000000002aa530805
00000000070162f105
0000000003f50f5606
0000000006313a8a06
00000000075cd97107
000000000578a84b07
00000000039e28d608
000000000695ddeb08
0000000007b402f309
0000000002d25bdc09
000000000358fdcf10
00005c6121113c5306
000006f62662036d06
00004c607407f44f07
0000f1371ead091507
00000039c0d3710008
00000659079c250208
000007433be1156209
0000435e5d0d070f09
000081b8603d453f10
000033b47fb724eb10
0000561b93c5821e11
0000b037e7e69f7411
00007fbcc70fb55112
0000d731cc0e48a112
0000e1f4103f77c013
00000766f91e740a13
0000d58d99ac9bcd14
000004ddc329c83914
00001ca9d24155c214
0000aa3e198dbb7b14
00000003b6e4be0805
0000000da5c2881c05
0000000484aa2e0f06
0000000b1c0d3e8a06
000000012142a30c07
000000014d9a01c707
0000000b4886a4c108
00000006cbcbb95b08
00000006d89e302209
0000000f88478ab809
0000000cb7678c7010
000000072c8a0e7810
0000000d04515b2b11
00000001cc4a28c011
0000000c321ac41812
0000000f31e56bdf12
0000000035ff459613
00000004db11995913
000000014bfff19714
00000007eb4dcb7e14
cc83a4863132d73008
003808c741cff70708
69535132220c008c09
308d036bd3b6414109
ec7a929a2100ad8010
28c81320aff264f910
e920e064502b39a411
e2e97a643ae116a611
35c09a4c2e62897512
dd7b0fd9d034f24d12
305600a73b13f55313
dd76db4a6e99e58c13
25dcd0ed4487ba9514
222a6ef15321519314
2df74126f894d22315
50bc5d3067bbecfd15
ae4e980f427bad2416
8f3a63c53b4c046716
003a0795b86f3e8b17
317ea0943b1595c217
36d90961f2b1615a18
0f33b4bda7c1560918
fb7b69d904d20ca319
60b65a758b0db0bb19
893e86a9566f293920
0f6ce058f2d74f9420
a3532f745cd23a6c21
fa17f4f6466f26a821
181b4c0807f7ca8022
cfcec1db748a1b3822
233fe934a3dc8c6623
74fa9059dadd01d123
9d6a0cc9a2c81bd124
b1449f7d85cbdf4524
9c08fcdcf588c1a424
93daa6dcd569ea7524
2470691aa981333f24
ed799b1fcab6f0b224
607f67cdb3bd0bbb24
c977170910bce4cc24
b75f41f3836f47b024
0b3f8a7c1741b87d24
e7607dee7467d5c424
9d80728a6ce4e24824
54f690f086899f8a24
4a534df9b9e2643724
f1b2479f38b1685024
9b9557568315306724
21971c0ec0086ae924
05928c2d1d98f79824
80c55c5aaaba934024
016759638500156224
d318349dcaf4785124
666d590cdd91bc1b24
8c94c0f80f5e536424
bc25be92ab54d1e724]],"\n",false)
-- lichter
-- a small puzzle with connected layers
-- bundled puzzle pack is prepended by build.js

function setup(r)
 round=r
 n=4 layers=1
 if r<=3 then n=3 end
 if r>=25 then n=3 layers=2 end
 if r>=35 then n=4 end
 if r>=50 then n=3 layers=3 end
 if r>=65 then n=4 end
 if r>=85 then n=3 layers=4 end
 if r>=105 then n=4 end
 area=n*n cells=area*layers
end

function affected(i)
 local z=flr((i-1)/area)
 local y=flr(((i-1)%area)/n)
 local x=(i-1)%n
 local a={i}
 if x>0 then add(a,i-1) end
 if x<n-1 then add(a,i+1) end
 if y>0 then add(a,i-n) end
 if y<n-1 then add(a,i+n) end
 if z>0 then add(a,i-area) end
 if z<layers-1 then add(a,i+area) end
 return a
end

function toggle(i)
 for j in all(affected(i)) do
  board[j]=not board[j]
 end
end

function refresh()
 left=0 counts={}
 for z=1,layers do counts[z]=0 end
 for i=1,cells do
  if board[i] then
   left=left+1
   local z=flr((i-1)/area)+1
   counts[z]=counts[z]+1
  end
 end
 solved=left==0
 age=0
end

function decode()
 local entry=pack[pack_id]
 minimum=tonum(sub(entry,17,18))
 initial={}
 for i=0,cells-1 do
  local p=16-flr(i/4)
  local value=tonum("0x"..sub(entry,p,p))
  local on=flr(value/(2^(i%4)))%2==1
  local z=flr(i/area)
  local y=flr((i%area)/n)
  local x=i%n
  if flr(sym/4)%2==1 then x=n-1-x end
  for turn=1,sym%4 do x,y=n-1-y,x end
  if sym>=8 then z=layers-1-z end
  initial[z*area+y*n+x+1]=on
 end
end

function reset_board()
 board={} parity={} history={}
 moves=0 cursor=flr(area/2)+1
 for i=1,cells do
  board[i]=initial[i]
  parity[i]=false
 end
 flash=0 last=0
 refresh()
end

function checksum()
 local check=0
 for i=1,63 do
  if i~=7 then check=(check*5+dget(i)%4093)%4093 end
 end
 return check
end

function save_game()
 if practice then return end
 dset(0,0)
 dset(1,round) dset(2,pack_id)
 dset(3,sym) dset(4,moves)
 dset(5,cursor) dset(6,#history)
 for block=0,47 do
  local a=history[block*2+1] or 1
  local b=history[block*2+2] or 1
  dset(8+block,(a-1)+(b-1)*64)
 end
 for block=0,7 do
  local value=0
  for j=0,7 do
   if parity[block*8+j+1] then value=value+2^j end
  end
  dset(56+block,value)
 end
 dset(7,checksum())
 dset(0,2711)
end

function integer(v,lo,hi)
 return v==flr(v) and v>=lo and v<=hi
end

function load_game()
 if dget(0)~=2711 or dget(7)~=checksum() then return false end
 local r=dget(1) local id=dget(2)
 if not integer(r,1,32000) or not integer(id,1,160) then return false end
 if r<=160 and id~=r then return false end
 if r>160 and id<137 then return false end
 setup(r)
 if not integer(dget(3),0,15) or not integer(dget(4),0,32760) then return false end
 if not integer(dget(5),1,cells) or not integer(dget(6),0,96) then return false end
 if dget(6)>dget(4) then return false end
 pack_id=id sym=dget(3)
 decode() reset_board()
 moves=dget(4) cursor=dget(5)
 for i=0,7 do
  local v=dget(56+i)
  if not integer(v,0,255) then return false end
  for j=0,7 do
   local index=i*8+j+1
   if flr(v/(2^j))%2==1 then
    if index>cells then return false end
    parity[index]=true toggle(index)
   end
  end
 end
 for i=1,dget(6) do
  local v=dget(8+flr((i-1)/2))
  if not integer(v,0,4095) then return false end
  local index=flr(v/(64^((i-1)%2)))%64+1
  if index>cells then return false end
  add(history,index)
 end
 refresh()
 return true
end

function new_round(r)
 local old_id=pack_id local old_sym=sym
 setup(r)
 pack_id=r sym=0
 if r>160 then
  pack_id=137+flr(rnd(24))
  sym=flr(rnd(16))
  if pack_id==old_id and sym==old_sym then sym=(sym+1)%16 end
 end
 decode() reset_board() save_game()
end

function restart_round()
 reset_board() save_game()
end

function trial(r)
 practice=true
 new_round(r)
end

function resume_game()
 practice=false
 if not load_game() then new_round(1) end
end

function _init()
 colors={10,12,14,9}
 frame=0 flash=0 last=0 was4=false
 practice=false
 cartdata("sludzuweit_lichter_p8_v1")
 resume_game()
 menuitem(1,"runde neu",restart_round)
 menuitem(2,"2 ebenen testen",function() trial(25) end)
 menuitem(3,"3 ebenen testen",function() trial(50) end)
 menuitem(4,"4 ebenen testen",function() trial(85) end)
 menuitem(5,"fortsetzen",resume_game)
end

function play(i)
 if solved or moves>=32760 then return end
 toggle(i) parity[i]=not parity[i]
 add(history,i)
 if #history>96 then deli(history,1) end
 moves=moves+1 last=i flash=8
 refresh() save_game()
end

function undo_move()
 if #history==0 then return end
 local i=deli(history)
 toggle(i) parity[i]=not parity[i]
 moves=moves-1 cursor=i last=i flash=8
 refresh() save_game()
end

function navigate(dx,dy)
 local z=flr((cursor-1)/area)
 local x=(cursor-1)%n+dx
 local y=flr(((cursor-1)%area)/n)+dy
 if x<0 then z=(z-1)%layers end
 if x>=n then z=(z+1)%layers end
 if y<0 or y>=n then
  local target=z+dy*2
  if target>=0 and target<layers then z=target end
 end
 cursor=z*area+(y%n)*n+(x%n)+1
end

function _update()
 frame=(frame+1)%120
 flash=max(0,flash-1)
 age=min(60,age+1)
 local action=btn(4) and not was4
 was4=btn(4)
 if btnp(5) then undo_move() return end
 if solved then
  if age>=15 and action then new_round(min(32000,round+1)) end
  return
 end
 if btnp(0) then navigate(-1,0) end
 if btnp(1) then navigate(1,0) end
 if btnp(2) then navigate(0,-1) end
 if btnp(3) then navigate(0,1) end
 if action then play(cursor) end
end

function geometry(z)
 if layers==1 then
  local step=n==3 and 24 or 20
  return (128-n*step)/2,27,step,step-4
 end
 local step=n==3 and 13 or 10
 local w=n*step
 local x=flr((64-w)/2)+(z%2)*64
 local y=layers<=2 and 43 or 26+flr(z/2)*47
 return x,y,step,step-3
end

function center(text,y,col)
 print(text,64-#text*2,y,col)
end

function _draw()
 cls(1)
 print("lichter",4,4,10)
 local label=(practice and "test " or "r ")..round
 print(label,124-#label*4,4,6)
 line(4,13,123,13,5)
 local preview={}
 if not solved then
  for i in all(affected(cursor)) do preview[i]=true end
 end
 local changed={}
 if flash>0 and last>0 then
  for i in all(affected(last)) do changed[i]=true end
 end
 for z=0,layers-1 do
  local x0,y0,step,w=geometry(z)
  local col=colors[z+1]
  if layers>1 then
   print(({"i","ii","iii","iv"})[z+1],x0,y0-7,col)
   local c=counts[z+1]..""
   print(c,x0+n*step-#c*4-2,y0-7,counts[z+1]==0 and 11 or 5)
  end
  for cell=0,area-1 do
   local i=z*area+cell+1
   local x=x0+(cell%n)*step
   local y=y0+flr(cell/n)*step
   rectfill(x,y,x+w-1,y+w-1,board[i] and col or 5)
   local cx=flr(x+w/2) local cy=flr(y+w/2)
   pset(cx,cy,board[i] and 1 or 13)
   if preview[i] then
    local c=board[i] and 1 or col
    if flr((cursor-1)/area)~=z then circ(cx,cy,2,c)
    else pset(cx-1,cy,c) pset(cx+1,cy,c) pset(cx,cy-1,c) pset(cx,cy+1,c) end
   end
   if changed[i] then rect(x-1,y-1,x+w,y+w,7) end
   if i==cursor and not solved then
    local c=(round==1 and moves==0 and frame<60) and 10 or 7
    rect(x-2,y-2,x+w+1,y+w+1,c)
   end
  end
 end
 -- Button legends: O switches, X takes a move back.
 circ(8,120,3,6)
 pset(19,120,10) pset(20,119,10) pset(20,121,10) pset(21,120,10)
 local m=moves..""
 print(m,64-#m*2,118,6)
 line(103,118,107,122,6) line(103,122,107,118,6)
 local back=#history>0 and 6 or 5
 line(113,119,121,119,back) line(113,119,116,116,back)
 line(113,119,116,122,back) line(121,119,121,123,back)
 if solved and age>=15 then
  rectfill(19,39,108,94,1) rect(19,39,108,94,10)
  line(54,49,61,56,11) line(61,56,74,43,11)
  center("geloest",63,7)
  center(moves.." zuege",73,6)
  if moves==minimum then pset(89,74,10) line(87,74,91,74,10) line(89,72,89,76,10) end
  circ(55,86,3,10)
  line(65,86,74,86,10) line(71,83,74,86,10) line(71,89,74,86,10)
 end
end
