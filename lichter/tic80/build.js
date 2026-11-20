'use strict';
const fs = require('node:fs');
const path = require('node:path');
const root = __dirname;
const puzzles = JSON.parse(fs.readFileSync(path.join(root, '../pico8/puzzles.json'), 'utf8'));
const pack = puzzles.map(p => JSON.stringify(p.initial + String(p.minimum).padStart(2, '0'))).join(',\n');
const code = '-- title: Lichter\n-- author: sludzuweit\n-- script: lua\n-- saveid: sludzuweit-lichter-tic80-v1\npack={\n' + pack + '\n}\n' + fs.readFileSync(path.join(root, 'game.lua'), 'utf8');
const source = Buffer.from(code);
if (source.length > 65536) throw new Error('TIC-80 code limit exceeded');
const carts = path.join(root, 'carts');
fs.mkdirSync(carts, { recursive: true });
// The default chunk selects the runtime's palette. The cartridge stores only our Lua code.
const defaults = Buffer.from([17, 0, 0, 0]);
const codeHeader = Buffer.from([5, source.length & 255, (source.length >> 8) & 255, 0]);
fs.writeFileSync(path.join(carts, 'lichter.lua'), source);
fs.writeFileSync(path.join(carts, 'lichter.tic'), Buffer.concat([defaults, codeHeader, source]));
console.log(`Built lichter.tic: ${puzzles.length} puzzles, ${source.length} bytes of Lua.`);
