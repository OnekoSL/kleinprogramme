'use strict';
const fs=require('node:fs'), path=require('node:path'), {spawnSync}=require('node:child_process');
const root = __dirname;
const carts = path.join(root, 'carts');
const exe = process.env.TIC80_EXE || (process.platform === 'win32' ? 'tic80.exe' : 'tic80');
function command(cmd) {
 const r=spawnSync(exe,['--cli','--skip','--fs='+carts,'--cmd='+cmd],{encoding:'utf8',timeout:30000,maxBuffer:2*1024*1024});
 if(r.error||r.status!==0||/\[string .*?:\d+:|syntax error/i.test(r.stdout+r.stderr)) throw r.error||new Error(r.stdout+r.stderr);
 return r.stdout;
}
function chunk(type,data) {
 const h=Buffer.alloc(4); h[0]=type; h.writeUInt16LE(data.length & 65535,1); return Buffer.concat([h,data]);
}
function build(source,name) {
 const code = Buffer.from(source);
 if (code.length > 65536) throw new Error('Lua source exceeds 64KB');
 // TIC-80 1.3.1 tic_sample: 30 two-byte steps, two flags, four loops.
 // Volume is attenuation: 0 loud, 15 silent. A short triangle envelope.
 const waves=Buffer.alloc(256), samples=Buffer.alloc(4224);
 for(let i=0;i<32;i++) {const v=i<16?i:31-i; waves[i>>1]|=v<<((i%2)*4);}
 for(let i=0;i<30;i++) samples[i*2]=Math.min(15,Math.floor(i/2));
 samples[60]=3;
 for(let i=0;i<30;i++) {
  samples[66+i*2]=Math.min(15,Math.floor(i/2));
  samples[67+i*2]=((16-Math.min(7,Math.floor(i/4)))%16)<<4;
 }
 samples[126]=3;
 // The default chunk selects the runtime's palette. Code, wave and samples are game data.
 const cartridge = Buffer.concat([chunk(17, Buffer.alloc(0)), chunk(5, code), chunk(10, waves), chunk(9, samples)]);
 fs.mkdirSync(carts, { recursive: true });
 fs.writeFileSync(path.join(carts, name + '.tic'), cartridge);
}
if(require.main===module) {build(fs.readFileSync(path.join(root,'game.lua'),'utf8'),'reaktor'); console.log('Built reaktor.tic with waveform and SFX assets.');}
module.exports={build,command,carts,root};
