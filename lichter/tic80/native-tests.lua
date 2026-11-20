-- Executed by the real TIC-80 Lua VM. Persistence/input are isolated.
local storage={}
pmem=function(i,v) if v~=nil then storage[i]=v end return storage[i] or 0 end
local real_btn,real_btnp=btn,btnp
local game_tick=TIC
local held,pressed,keys={}, {}, {}
local mx,my,left=-1,-1,false
btn=function(i) return held[i] or false end
btnp=function(i) return pressed[i] or false end
keyp=function(i) return keys[i] or false end
mouse=function() return mx,my,left end

local function state()
 local s=''
 for i=1,cells do s=s..(board[i] and '1' or '0') end
 return s
end
local function snapshot()
 local s={}
 for i=0,63 do s[i]=pmem(i) end
 return s
end
local function same(a,b)
 for i=0,63 do assert(a[i]==b[i],'persistent slot '..i) end
end

function tests()
 practice=true
 for r=1,160 do
  new_round(r)
  local initial_state=state()
  for _,i in ipairs(solutions[r]) do play(i) end
  assert(solved and moves==minimum,'solution round '..r)
  for _=1,#solutions[r] do undo_move() end
  assert(state()==initial_state and moves==0,'undo round '..r)
 end
 trace('PASS 160 solutions and undo')
 for _,r in ipairs({1,4,25,35,50,65,85,105}) do
  new_round(r)
  for i=1,cells do
   local before=state()
   local z=math.floor((i-1)/area)
   local y=math.floor(((i-1)%area)/n)
   local x=(i-1)%n
   toggle(i)
   for j=1,cells do
    local zz=math.floor((j-1)/area)
    local yy=math.floor(((j-1)%area)/n)
    local xx=(j-1)%n
    local expected=math.abs(x-xx)+math.abs(y-yy)+math.abs(z-zz)<=1
    assert((before:sub(j,j)~=(board[j] and '1' or '0'))==expected,'neighbor boundary')
   end
   toggle(i)
   for _,dir in ipairs({{-1,0},{1,0},{0,-1},{0,1}}) do
    cursor=i navigate(dir[1],dir[2])
    assert(cursor>=1 and cursor<=cells,'navigation bounds')
   end
   local gx,gy,step,w=geometry(z)
   assert(hit(gx+x*step+w/2,gy+y*step+w/2)==i,'mouse hit')
  end
  _draw()
 end
 trace('PASS all fields, neighbors, directions and mouse geometry')
 for variant=0,15 do
  new_round(145) sym=variant decode() reset_board()
  for _,i in ipairs(solutions[145]) do
   local z=math.floor((i-1)/area)
   local y=math.floor(((i-1)%area)/n)
   local x=(i-1)%n
   if math.floor(variant/4)%2==1 then x=n-1-x end
   for turn=1,variant%4 do x,y=n-1-y,x end
   if variant>=8 then z=layers-1-z end
   play(z*area+y*n+x+1)
  end
  assert(solved,'symmetry')
 end
 trace('PASS 16 late-game symmetries')
 practice=false new_round(105)
 for i=1,109 do play(64) end
 local saved_state=state()
 assert(load_game() and state()==saved_state and moves==109 and #history==96,'reload')
 undo_move() assert(moves==108,'undo after reload')
 restart_round() assert(moves==0 and state()~=saved_state,'restart')
 local saved=snapshot()
 for _,r in ipairs({25,50,85}) do trial(r) play(1) same(saved,snapshot()) end
 resume_game() assert(round==105 and not practice,'resume practice')
 pmem(56,(pmem(56)+1)%256)
 resume_game() assert(round==1,'corrupt save fallback')
 trace('PASS persistence, highest field, 96 undo steps, trials, corruption')
 practice=true new_round(1)
 held={[4]=true} _update() assert(solved and moves==1,'first action')
 for i=1,30 do _update() end
 assert(round==1,'held action skipped round')
 held={} _update() held={[4]=true} _update() assert(round==2,'round advance')
 held={} pressed={} new_round(1) previous_left=false
 local gx,gy,step,w=geometry(0)
 mx,my,left=gx+step+w/2,gy+step+w/2,true
 game_tick() assert(solved and moves==1,'mouse click')
 for i=1,30 do game_tick() end
 assert(round==1,'held mouse skipped round')
 left=false game_tick() left=true game_tick() assert(round==2,'mouse next round')
 left=false keys={[29]=true} game_tick() assert(round==25 and practice,'trial shortcut')
 keys={}
 trace('PASS input edges, mouse action, round advance and trial shortcuts')
 for _,r in ipairs({161,1000,32000}) do new_round(r) assert(minimum==24 and pack_id>=137 and pack_id<=160) end
 -- Capture pixels rendered by the native TIC-80 drawing API and font.
 local palette=''
 for i=0,47 do palette=palette..string.format('%02x',peek(0x3fc0+i)) end
 trace('PALETTE '..palette)
 for _,r in ipairs({1,25,50,105}) do
  new_round(r) frame=80 _draw()
  trace('FRAME '..r)
  for y=0,135 do
   local row=''
   for x=0,239 do row=row..string.format('%x',pix(x,y)) end
   trace('PIX '..row)
  end
 end
 trace('ALL NATIVE TESTS PASSED')
end

function TIC()
 tests()
 exit()
end
