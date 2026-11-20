'use strict';
const fs=require('node:fs'), path=require('node:path');
const {build,command,carts,root}=require('./build');
const game=fs.readFileSync(path.join(root,'game.lua'),'utf8').replace('sludzuweit-reaktor-tic80-v2','sludzuweit-reaktor-validation-v2');
function run(name,source,marker) {
 build(source,name);
 const out=command(`load ${name}.tic & run & exit`);
 fs.writeFileSync(path.join(root,name+'-output.txt'),out);
 if(!out.includes(marker)) throw new Error(out.slice(-3000));
 return out;
}
const name='reaktor-validation';
try {
 const out=run(name,game+'\n'+fs.readFileSync(path.join(root,'native-tests.lua'),'utf8'),'ALL REAKTOR NATIVE TESTS PASSED');
 console.log((out.match(/(?:PASS|BALANCE) .*?(?=PASS |BALANCE |PALETTE |ALL REAKTOR)/g)||[]).join('\n'));
 const disk='reaktor-disk-validation';
 const source=game.replace('sludzuweit-reaktor-validation-v2','sludzuweit-reaktor-disk-validation-v2')+`
function TIC()
 if pmem(200)==0 then
  R.best=12345 R.sound=false R.save() pmem(200,1) trace('DISK SAVE PASS')
 else
  assert(R.best==12345 and not R.sound,'disk reload')
  pmem(200,0) trace('DISK RELOAD PASS')
 end
 exit()
end
`;
 build(source,disk);
 for(const marker of ['DISK SAVE PASS','DISK RELOAD PASS']) {
  const log=command(`load ${disk}.tic & run & exit`);
  if(!log.includes(marker)) throw new Error(log);
  console.log(marker);
 }
} finally {
 for(const base of [name,'reaktor-disk-validation']) {
  const p=path.join(carts,base+'.tic'); if(fs.existsSync(p)) fs.unlinkSync(p);
 }
}
