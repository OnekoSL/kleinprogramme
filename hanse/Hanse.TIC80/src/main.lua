GAME=STATE.new(false)
UI.started=false UI.page='start' UI.cursors.start=1
UI.canContinue=SAVE.latest()~=nil
local used=false for i=0,255 do if pmem(i)~=0 then used=true break end end
UI.startMessage=not UI.canContinue and (used and 'Sicherung beschaedigt' or 'Noch keine Sicherung') or nil
function BOOT()
 local palette={'17212b','244c59','ab493c','b29265','493c30','44392f','74634a','987c53',
  'b6a17d','cfbe9a','e4c86a','82b0a3','fff3d3','eadbb7','738781','b08b63'}
 for i,color in ipairs(palette) do
  for channel=0,2 do poke(0x3fc0+(i-1)*3+channel,tonumber(color:sub(channel*2+1,channel*2+2),16)) end
 end
end
function TIC()
 local x,y,left,_,_,_,wheel=mouse()
 local input={up=btnp(0,20,5),down=btnp(1,20,5),left=btnp(2,20,5),right=btnp(3,20,5),
  confirm=btnp(4),back=btnp(5),mark=btnp(6),menu=btnp(7),
  x=x,y=y,click=left and not UI.left,wheel=wheel}
 UI.left=left UI.step(input) UI.render()
end
