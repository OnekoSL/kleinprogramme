/* Classic boards use a state graph. Layered boards use GF(2) elimination,
   followed by exhaustive nullspace search for an exact shortest solution. */
(function (root) {
  'use strict';
  const cache = new Map();
  function graph(size) {
    if (size !== 3 && size !== 4) throw new RangeError('Unsupported board size');
    if (cache.has(size)) return cache.get(size);
    const cells = size * size;
    const masks = Array.from({ length: cells }, (_, index) => {
      const row = Math.floor(index / size), col = index % size;
      return [[row, col], [row - 1, col], [row + 1, col], [row, col - 1], [row, col + 1]]
        .filter(([r, c]) => r >= 0 && r < size && c >= 0 && c < size)
        .reduce((mask, [r, c]) => mask | (1 << (r * size + c)), 0);
    });
    const distances = new Int8Array(1 << cells).fill(-1);
    const queue = new Uint16Array(1 << cells), buckets = [[0]];
    let head = 0, tail = 1;
    distances[0] = 0;
    while (head < tail) {
      const state = queue[head++];
      for (const mask of masks) {
        const next = state ^ mask;
        if (distances[next] !== -1) continue;
        const distance = distances[state] + 1;
        distances[next] = distance;
        (buckets[distance] ??= []).push(next);
        queue[tail++] = next;
      }
    }
    const result = { size, cells, masks, distances, buckets };
    cache.set(size, result);
    return result;
  }
  function classic(round, previous = -1, random = Math.random) {
    const size = round <= 3 ? 3 : 4;
    const data = graph(size);
    const depth = Math.min(round <= 3 ? round : 3 + Math.floor((round - 4) / 2), data.buckets.length - 1);
    const choices = data.buckets[depth];
    let index = Math.floor(random() * choices.length);
    if (choices[index] === previous) index = (index + 1) % choices.length;
    return { size, initial: round === 1 ? data.masks[4] : choices[index], minimum: depth };
  }
  const models = new Map();
  const bit = index => 1n << BigInt(index);
  function countOn(value) {
    let count = 0;
    while (value) { value &= value - 1n; count++; }
    return count;
  }
  function model(size, layers = 1) {
    if (![3, 4].includes(size) || !Number.isInteger(layers) || layers < 1 || layers > 4) throw new RangeError('Unsupported board');
    const key = `${size}:${layers}`;
    if (models.has(key)) return models.get(key);
    const area = size * size, cells = area * layers;
    const masks = Array.from({ length: cells }, (_, index) => {
      const layer = Math.floor(index / area), row = Math.floor(index % area / size), col = index % size;
      return [[layer, row, col], [layer, row - 1, col], [layer, row + 1, col], [layer, row, col - 1], [layer, row, col + 1], [layer - 1, row, col], [layer + 1, row, col]]
        .filter(([z, r, c]) => z >= 0 && z < layers && r >= 0 && r < size && c >= 0 && c < size)
        .reduce((mask, [z, r, c]) => mask | bit(z * area + r * size + c), 0n);
    });
    const basis = [], kernel = [];
    masks.forEach((mask, index) => {
      let value = mask, moves = bit(index);
      for (let pivot = cells - 1; pivot >= 0; pivot--) {
        if (!(value & bit(pivot))) continue;
        if (basis[pivot]) { value ^= basis[pivot].value; moves ^= basis[pivot].moves; }
        else { basis[pivot] = { value, moves }; break; }
      }
      if (value === 0n) kernel.push(moves);
    });
    const data = { size, layers, area, cells, masks, basis, kernel, limit: bit(cells) };
    models.set(key, data);
    return data;
  }
  function solve(data, state) {
    if (typeof state !== 'bigint' || state < 0n || state >= data.limit) return null;
    let value = state, moves = 0n;
    for (let pivot = data.cells - 1; pivot >= 0; pivot--) {
      if (!(value & bit(pivot))) continue;
      if (!data.basis[pivot]) return null;
      value ^= data.basis[pivot].value;
      moves ^= data.basis[pivot].moves;
    }
    let best = moves, minimum = countOn(moves), gray = 0;
    for (let i = 1; i < 2 ** data.kernel.length; i++) {
      const nextGray = i ^ (i >> 1), changed = gray ^ nextGray;
      moves ^= data.kernel[31 - Math.clz32(changed)];
      gray = nextGray;
      const weight = countOn(moves);
      if (weight < minimum) { best = moves; minimum = weight; }
    }
    return { minimum, moves: Array.from({ length: data.cells }, (_, i) => i).filter(i => !!(best & bit(i))) };
  }
  function stage(round) {
    const stages = [
      { start: 105, size: 4, layers: 4, first: 8, cap: 24 },
      { start: 85, size: 3, layers: 4, first: 5, cap: 14 },
      { start: 65, size: 4, layers: 3, first: 6, cap: 14 },
      { start: 50, size: 3, layers: 3, first: 3, cap: 10 },
      { start: 35, size: 4, layers: 2, first: 4, cap: 8 },
      { start: 25, size: 3, layers: 2, first: 2, cap: 6 },
    ];
    const current = stages.find(entry => round >= entry.start);
    return current ? { ...current, depth: Math.min(current.cap, current.first + Math.floor((round - current.start) / 2)) } : null;
  }
  function create(round, previous = -1n, random = Math.random) {
    if (!Number.isSafeInteger(round) || round < 1 || round >= 1000000) throw new RangeError('Invalid round');
    const settings = stage(round);
    if (!settings) {
      const puzzle = classic(round, Number(previous), random);
      return { ...puzzle, layers: 1, initial: BigInt(puzzle.initial) };
    }
    const data = model(settings.size, settings.layers);
    let best = null;
    for (let attempt = 0; attempt < 180; attempt++) {
      const choices = Array.from({ length: data.cells }, (_, i) => (i + attempt) % data.cells);
      const selected = [];
      for (let i = 0; i < settings.depth; i++) {
        const index = i + Math.floor(random() * (choices.length - i));
        [choices[i], choices[index]] = [choices[index], choices[i]];
        selected.push(choices[i]);
      }
      let initial = selected.reduce((value, index) => value ^ data.masks[index], 0n);
      if (initial === 0n || initial === BigInt(previous)) continue;
      // Every plane must participate, rather than starting with empty planes.
      if (Array.from({ length: data.layers }, (_, z) => (initial >> BigInt(z * data.area)) & (bit(data.area) - 1n)).some(value => value === 0n)) continue;
      const solution = solve(data, initial);
      const puzzle = { size: data.size, layers: data.layers, initial, minimum: solution.minimum };
      if (!best || puzzle.minimum > best.minimum) best = puzzle;
      if (puzzle.minimum === settings.depth) return puzzle;
    }
    if (best) return best;
    // Deterministic fallback also handles a degenerate supplied random source.
    for (let i = 0; i < data.cells; i++) {
      const initial = data.masks[i];
      if (initial !== BigInt(previous)) return { size: data.size, layers: data.layers, initial, minimum: 1 };
    }
  }
  function restore(saved) {
    if (!saved || !Number.isSafeInteger(saved.round) || saved.round < 1 || saved.round >= 1000000) return null;
    const legacy = saved.version === undefined;
    if (!legacy && saved.version !== 2) return null;
    const size = legacy ? (saved.round <= 3 ? 3 : 4) : saved.size;
    const layers = legacy ? 1 : saved.layers;
    if (![3, 4].includes(size) || !Number.isInteger(layers) || layers < 1 || layers > 4) return null;
    if (legacy ? !Number.isInteger(saved.initial) : typeof saved.initial !== 'string' || !/^\d{1,20}$/.test(saved.initial)) return null;
    const data = model(size, layers), initial = BigInt(saved.initial);
    if (initial <= 0n || initial >= data.limit || !Array.isArray(saved.history) || saved.history.length > 10000 || !saved.history.every(i => Number.isInteger(i) && i >= 0 && i < data.cells)) return null;
    const solution = solve(data, initial);
    if (!solution) return null;
    const history = [];
    let state = initial;
    for (const index of saved.history) {
      if (state === 0n) break;
      history.push(index);
      state ^= data.masks[index];
    }
    return { round: saved.round, puzzle: { size, layers, initial, minimum: solution.minimum }, state, history };
  }
  function serialize(round, puzzle, history) {
    return { version: 2, round, size: puzzle.size, layers: puzzle.layers, initial: puzzle.initial.toString(), history: [...history] };
  }
  const api = { graph, model, solve, stage, create, countOn, restore, serialize, bit };
  if (typeof module !== 'undefined' && module.exports) module.exports = api;
  else root.LichterPuzzle = api;
})(globalThis);
