'use strict';
// Rebuild the self-contained cart and an independently verifiable puzzle manifest.
const fs = require('node:fs');
const path = require('node:path');
const P = require('../puzzle.js');
let seed = 0x4c494348;
const random = () => { seed = (Math.imul(seed, 1664525) + 1013904223) >>> 0; return seed / 4294967296; };
const puzzles = [];
let previous = -1n;
for (let round = 1; round <= 160; round++) {
  const puzzle = P.create(round, previous, random);
  const solution = P.solve(P.model(puzzle.size, puzzle.layers), puzzle.initial);
  if (!solution || solution.minimum !== puzzle.minimum) throw new Error(`Invalid round ${round}`);
  puzzles.push({ round, size: puzzle.size, layers: puzzle.layers, initial: puzzle.initial.toString(16).padStart(16, '0'), minimum: solution.minimum, solution: solution.moves.map(i => i + 1) });
  previous = puzzle.initial;
}
const data = puzzles.map(p => p.initial + String(p.minimum).padStart(2, '0')).join('\n');
const source = fs.readFileSync(path.join(__dirname, 'game.lua'), 'utf8');
const code = `-- lichter\n-- connected lights, one to four layers\npack=split([[${data}]],"\\n",false)\n${source}`;
// Conservative lexical upper bound: even punctuation is counted.
const stripped = code.replace(/\[\[[\s\S]*?\]\]/g, '"data"').replace(/--[^\n]*/g, '').replace(/"(?:\\.|[^"\\])*"|'(?:\\.|[^'\\])*'/g, '"s"');
const upperBound = (stripped.match(/[a-zA-Z_][\w]*|\d+(?:\.\d+)?|[^\s]/g) || []).length;
if (upperBound >= 8192 || code.length >= 65535) throw new Error('Cartridge code budget exceeded');
fs.writeFileSync(path.join(__dirname, 'lichter.p8'), `pico-8 cartridge // http://www.pico-8.com\nversion 42\n__lua__\n${code}`, 'utf8');
fs.writeFileSync(path.join(__dirname, 'puzzles.json'), JSON.stringify(puzzles, null, 2) + '\n');
console.log(`lichter.p8: ${puzzles.length} verified puzzles, ${code.length} source characters, <= ${upperBound} tokens (conservative bound).`);
