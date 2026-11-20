'use strict';
const fs = require('node:fs');
const path = require('node:path');
const { spawnSync } = require('node:child_process');
const root = __dirname;
for (const name of ['native-validation.lua','native-validation.tic','disk-validation.lua','disk-validation.tic']) {
 const target=path.join(root,'carts',name);
 if (fs.existsSync(target)) fs.unlinkSync(target);
}
const puzzles = JSON.parse(fs.readFileSync(path.join(root, '../pico8/puzzles.json'), 'utf8'));
const solutions = 'solutions={' + puzzles.map(p => '{' + p.solution.join(',') + '}').join(',') + '}\n';
let source = fs.readFileSync(path.join(root, 'carts/lichter.lua'), 'utf8').replace('sludzuweit-lichter-tic80-v1', 'sludzuweit-lichter-tic80-validation');
source += '\n' + solutions + fs.readFileSync(path.join(root, 'native-tests.lua'), 'utf8');
fs.writeFileSync(path.join(root, 'carts/native-validation.lua'), source);
const exe = process.env.TIC80_EXE || (process.platform === 'win32' ? 'tic80.exe' : 'tic80');
const args = ['--cli', '--skip', '--fs=' + path.join(root, 'carts')];
const build = spawnSync(exe, [...args, '--cmd=new lua & import code native-validation.lua & save native-validation.tic & exit'], {encoding:'utf8',timeout:20000});
if (build.error) throw build.error;
if (build.status !== 0 || !/saved/.test(build.stdout)) throw new Error(build.stdout + build.stderr);
const test = spawnSync(exe, [...args, '--cmd=load native-validation.tic & run & exit'], {encoding:'utf8',timeout:60000,maxBuffer:1024*1024});
fs.writeFileSync(path.join(root, 'native-test-output.txt'), (test.stdout || '') + (test.stderr || ''));
console.log(((test.stdout || '').match(/PASS .*?(?=PASS |PALETTE |ALL NATIVE)/g) || []).join('\n'));
if (test.error || test.status !== 0 || !/ALL NATIVE TESTS PASSED/.test(test.stdout)) throw test.error || new Error('Native tests failed; see native-test-output.txt');
for (const name of ['native-validation.lua','native-validation.tic']) fs.unlinkSync(path.join(root,'carts',name));
// Real pmem disk persistence across two independent TIC-80 processes.
const persistSource = fs.readFileSync(path.join(root,'carts/lichter.lua'),'utf8').replace('sludzuweit-lichter-tic80-v1','sludzuweit-lichter-tic80-disk-test') + `
function TIC()
 if pmem(200)==0 then
  practice=false new_round(105)
  for i=1,109 do play(64) end
  pmem(200,1) trace('DISK SAVE PASS')
 else
  assert(round==105 and moves==109 and #history==96,'disk reload')
  undo_move() assert(moves==108,'disk undo')
  pmem(200,0) trace('DISK RELOAD PASS')
 end
 exit()
end
`;
fs.writeFileSync(path.join(root,'carts/disk-validation.lua'),persistSource);
const diskBuild=spawnSync(exe,[...args,'--cmd=new lua & import code disk-validation.lua & save disk-validation.tic & exit'],{encoding:'utf8',timeout:20000});
if (diskBuild.status!==0 || !/saved/.test(diskBuild.stdout)) throw new Error('Disk test build failed');
for (const marker of ['DISK SAVE PASS','DISK RELOAD PASS']) {
 const disk=spawnSync(exe,[...args,'--cmd=load disk-validation.tic & run & exit'],{encoding:'utf8',timeout:20000});
 if (disk.status!==0 || !disk.stdout.includes(marker)) throw new Error(disk.stdout+disk.stderr);
 console.log(marker);
}
for (const name of ['disk-validation.lua','disk-validation.tic']) fs.unlinkSync(path.join(root,'carts',name));
