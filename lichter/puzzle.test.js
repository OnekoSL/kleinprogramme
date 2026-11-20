const test = require('node:test');
const assert = require('node:assert/strict');
const { graph, create, model, solve, restore, serialize, stage, bit } = require('./puzzle.js');

test('corners and edges never wrap around the grid', () => {
  const { masks } = graph(3);
  assert.equal(masks[0], (1 << 0) | (1 << 1) | (1 << 3));
  assert.equal(masks[2], (1 << 2) | (1 << 1) | (1 << 5));
  assert.equal(masks[4], (1 << 4) | (1 << 1) | (1 << 3) | (1 << 5) | (1 << 7));
});

test('every reachable board has a solution of the reported minimum length', () => {
  for (const size of [3, 4]) {
    const { masks, distances, buckets } = graph(size);
    for (let state = 1; state < distances.length; state++) {
      if (distances[state] === -1) continue;
      assert.ok(masks.some(mask => distances[state ^ mask] === distances[state] - 1));
      for (const mask of masks) assert.ok(Math.abs(distances[state] - distances[state ^ mask]) <= 1);
    }
    assert.equal(buckets.flat().length, size === 3 ? 512 : 4096);
  }
});

test('onboarding is solved by pressing the center once', () => {
  const puzzle = create(1);
  assert.equal(puzzle.initial ^ BigInt(graph(3).masks[4]), 0n);
  assert.equal(puzzle.minimum, 1);
});

test('classic difficulty grows gradually until layers are introduced', () => {
  let previous = -1n, previousDepth = 0;
  for (let round = 1; round < 25; round++) {
    const puzzle = create(round, previous, () => 0.42);
    assert.ok(puzzle.initial > 0);
    assert.equal(graph(puzzle.size).distances[puzzle.initial], puzzle.minimum);
    assert.ok(puzzle.minimum >= previousDepth && puzzle.minimum <= previousDepth + 1);
    assert.notEqual(puzzle.initial, previous);
    previous = puzzle.initial;
    previousDepth = puzzle.minimum;
  }
});

function seeded(seed) {
  return () => { seed = (Math.imul(seed, 1664525) + 1013904223) >>> 0; return seed / 4294967296; };
}

test('a move crosses only to the same cell on directly adjacent planes', () => {
  const data = model(3, 4);
  assert.equal(data.masks[4], BigInt(graph(3).masks[4]) | bit(13));
  assert.equal(data.masks[13], (BigInt(graph(3).masks[4]) << 9n) | bit(4) | bit(22));
  assert.equal(data.masks[31], (BigInt(graph(3).masks[4]) << 27n) | bit(22));
  const large = model(4, 4);
  assert.equal(large.masks[63], bit(63) | bit(62) | bit(59) | bit(47));
  assert.equal((large.masks[63] ^ large.masks[63]), 0n);
});

test('exact layered solver agrees with an independent breadth-first search', () => {
  const size = 3, area = 9, data = model(size, 2);
  const masks = Array.from({ length: 18 }, (_, i) => {
    const plane = Math.floor(i / area), cell = i % area;
    return (graph(size).masks[cell] << (plane * area)) | (1 << ((1 - plane) * area + cell));
  });
  const distances = new Int8Array(1 << 18).fill(-1), queue = [0];
  distances[0] = 0;
  for (let head = 0; head < queue.length; head++) {
    const state = queue[head];
    for (const mask of masks) {
      const next = state ^ mask;
      if (distances[next] >= 0) continue;
      distances[next] = distances[state] + 1;
      queue.push(next);
    }
  }
  assert.equal(queue.length, 8192);
  for (const state of queue) {
    const solution = solve(data, BigInt(state));
    assert.equal(solution.minimum, distances[state]);
    assert.equal(solution.moves.reduce((value, i) => value ^ data.masks[i], BigInt(state)), 0n);
  }
  const unreachable = distances.findIndex(distance => distance < 0);
  assert.equal(solve(data, BigInt(unreachable)), null);
});

test('every progression stage generates solvable, distinct puzzles at its target depth', () => {
  const random = seeded(41377);
  let previous = -1n;
  for (let round = 25; round <= 145; round++) {
    const puzzle = create(round, previous, random), data = model(puzzle.size, puzzle.layers);
    const solution = solve(data, puzzle.initial);
    assert.equal(solution.moves.reduce((value, i) => value ^ data.masks[i], puzzle.initial), 0n);
    assert.equal(puzzle.minimum, solution.minimum);
    assert.equal(puzzle.minimum, stage(round).depth, `round ${round}`);
    assert.notEqual(puzzle.initial, previous);
    for (let z = 0; z < puzzle.layers; z++) assert.notEqual((puzzle.initial >> BigInt(z * data.area)) & (bit(data.area) - 1n), 0n);
    previous = puzzle.initial;
  }
  assert.equal(create(25).layers, 2);
  assert.equal(create(50).layers, 3);
  assert.equal(create(85).layers, 4);
});

test('legacy progress survives migration, including a classic round above 25', () => {
  const initial = graph(4).buckets[5][0];
  const saved = restore({ round: 27, initial, history: [0, 9, 15] });
  assert.equal(saved.round, 27);
  assert.equal(saved.puzzle.layers, 1);
  assert.equal(saved.state, BigInt(initial ^ graph(4).masks[0] ^ graph(4).masks[9] ^ graph(4).masks[15]));
  assert.deepEqual(restore(JSON.parse(JSON.stringify(serialize(saved.round, saved.puzzle, saved.history)))), saved);
  assert.equal(create(saved.round + 1).layers, 2);
});

test('64-cell state, history and solved progress round-trip without losing high bits', () => {
  const puzzle = create(120, -1n, seeded(4)), data = model(4, 4), history = [63, 47, 17];
  const saved = restore(JSON.parse(JSON.stringify(serialize(120, puzzle, history))));
  assert.equal(saved.state, history.reduce((value, i) => value ^ data.masks[i], puzzle.initial));
  assert.deepEqual(saved.history, history);
  const solution = solve(data, puzzle.initial);
  assert.equal(restore(serialize(120, puzzle, solution.moves)).state, 0n);
});

test('malformed or impossible stored progress is rejected', () => {
  const valid = serialize(50, create(50), []);
  for (const patch of [{ initial: '-1' }, { initial: 'not-a-number' }, { initial: '99999999999999999999999999' }, { history: [99] }, { history: [0.2] }, { size: 5 }, { layers: 0 }, { version: 3 }, { round: 0 }]) {
    assert.equal(restore({ ...valid, ...patch }), null);
  }
  assert.equal(restore({ round: 25, initial: 1, history: [] }), null);
});
