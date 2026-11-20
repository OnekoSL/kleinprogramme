(function(root){
  'use strict';
  const SIZE=8;
  const TYPES={
    house:{name:'Waldhäuschen',icon:'⌂',cost:25,nature:-4,magic:-4,description:'+4 Material / Tag · −1 je Kraft / Tag'},
    grove:{name:'Lebenshain',icon:'♣',cost:20,nature:12,magic:0,description:'+3 Natur / Tag'},
    tower:{name:'Kristallturm',icon:'♢',cost:20,nature:0,magic:12,description:'+3 Magie / Tag'},
    shrine:{name:'Quellenschrein',icon:'☯',cost:35,nature:5,magic:5,description:'+1 zu beiden Kräften / Tag'}
  };
  const WATER=new Set([6,7,14,15,23,31,39,47]);
  const clamp=n=>Math.max(0,Math.min(100,n));
  function create(){const tiles=Array(64).fill(null);for(const i of WATER)tiles[i]='water';tiles[27]='house';tiles[34]='grove';tiles[20]='tower';return {version:1,day:1,nature:55,magic:55,wood:100,tiles,stable:0,won:false,seed:7721,event:0};}
  function counts(s){const c={house:0,grove:0,tower:0,shrine:0};s.tiles.forEach(t=>{if(t in c)c[t]++;});return c;}
  function rates(s){const c=counts(s);return {nature:c.grove*3+c.shrine-c.house,magic:c.tower*3+c.shrine-c.house,wood:8+c.house*(Math.min(s.nature,s.magic)<15?1:4)};}
  function build(s,index,type){const t=TYPES[type];if(!t||!Number.isInteger(index)||index<0||index>=64)return {ok:false,message:'Wähle ein Feld im Tal.'};if(s.tiles[index])return {ok:false,message:s.tiles[index]==='water'?'Auf dem Wasser kannst du nicht bauen.':'Dieses Feld ist schon belegt.'};if(s.wood<t.cost)return {ok:false,message:'Noch zu wenig Baumaterial. Lass einen Tag vergehen.'};s.wood-=t.cost;s.tiles[index]=type;s.nature=clamp(s.nature+t.nature);s.magic=clamp(s.magic+t.magic);s.stable=0;return {ok:true,message:t.name+' gebaut. Dein Dorf wächst.'};}
  function tick(s){s.day++;s.seed=(Math.imul(s.seed,1664525)+1013904223)>>>0;s.event=s.day%5===0?(1+s.seed%3):0;const r=rates(s);s.wood=Math.min(9999,s.wood+r.wood);s.nature=clamp(s.nature+r.nature);s.magic=clamp(s.magic+r.magic);if(s.event===1)s.nature=clamp(s.nature+6);if(s.event===2)s.magic=clamp(s.magic+6);if(s.event===3){s.nature=clamp(s.nature-4);s.magic=clamp(s.magic-4);}if(Math.abs(s.nature-s.magic)>25){if(s.nature<s.magic)s.nature=clamp(s.nature-5);else s.magic=clamp(s.magic-5);}const balanced=counts(s).house>=8&&Math.min(s.nature,s.magic)>=30&&Math.abs(s.nature-s.magic)<=15;s.stable=balanced?Math.min(3,s.stable+1):0;const victory=!s.won&&s.stable===3;if(victory)s.won=true;return {victory};}
  function restoreBalance(s){s.stable=0;tick(s);if(s.nature<=s.magic)s.nature=clamp(s.nature+12);else s.magic=clamp(s.magic+12);s.stable=0;}
  function restore(raw){if(!raw||raw.version!==1||!Array.isArray(raw.tiles)||raw.tiles.length!==64)return null;for(const k of ['day','nature','magic','wood','stable','seed','event'])if(!Number.isSafeInteger(raw[k]))return null;if(raw.day<1||raw.day>10000000||raw.nature<0||raw.nature>100||raw.magic<0||raw.magic>100||raw.wood<0||raw.wood>9999||raw.stable<0||raw.stable>3||raw.event<0||raw.event>3||typeof raw.won!=='boolean')return null;if(raw.tiles.some((t,i)=>WATER.has(i)?t!=='water':t!==null&&!Object.hasOwn(TYPES,t)))return null;return {...raw,tiles:[...raw.tiles]};}
  const api={SIZE,TYPES,WATER,create,counts,rates,build,tick,restoreBalance,restore};
  if(typeof module!=='undefined'&&module.exports)module.exports=api;else root.Valley=api;
})(typeof globalThis!=='undefined'?globalThis:this);
