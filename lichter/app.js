(() => {
  'use strict';
  const $ = id => document.getElementById(id);
  const P = LichterPuzzle, storageKey = 'lichter-v2';
  const requested = Number(new URLSearchParams(location.search).get('runde'));
  const practice = Number.isSafeInteger(requested) && requested >= 1 && requested < 1000000;
  let round = practice ? requested : 1, puzzle = P.create(round), state = puzzle.initial, history = [];
  let completionTimer, feedbackTimer, tiles = [], planes = [];
  if (!practice) {
    for (const key of [storageKey, 'lichter-v1']) {
      try {
        const saved = P.restore(JSON.parse(localStorage.getItem(key)));
        if (saved) { ({ round, puzzle, state, history } = saved); break; }
      } catch { /* Storage is optional; try the legacy save if needed. */ }
    }
  }
  const persist = () => {
    if (practice) return;
    try { localStorage.setItem(storageKey, JSON.stringify(P.serialize(round, puzzle, history))); } catch {}
  };
  function preview(index) {
    const data = P.model(puzzle.size, puzzle.layers);
    const mask = index < 0 || state === 0n ? 0n : data.masks[index];
    const source = index < 0 ? -1 : Math.floor(index / data.area);
    tiles.forEach((tile, i) => {
      tile.classList.toggle('preview', !!(mask & P.bit(i)));
      tile.classList.toggle('linked', !!(mask & P.bit(i)) && Math.floor(i / data.area) !== source);
    });
    planes.forEach((plane, z) => plane.classList.toggle('connected', !!(mask & ((P.bit(data.area) - 1n) << BigInt(z * data.area)))));
  }
  function build() {
    clearTimeout(feedbackTimer);
    $('board').replaceChildren();
    $('game').classList.toggle('layered', puzzle.layers > 1);
    $('game').classList.toggle('four-layers', puzzle.layers === 4);
    $('game').dataset.layers = puzzle.layers;
    $('board').style.setProperty('--layers', puzzle.layers);
    $('board').style.setProperty('--size', puzzle.size);
    $('board').setAttribute('aria-label', puzzle.layers > 1 ? `Alle Lichter auf ${puzzle.layers} verbundenen Ebenen ausschalten` : 'Alle Lichter ausschalten');
    $('layer-count').hidden = puzzle.layers === 1;
    $('layer-count').textContent = `${puzzle.layers} Ebenen`;
    tiles = []; planes = [];
    const data = P.model(puzzle.size, puzzle.layers);
    for (let z = 0; z < puzzle.layers; z++) {
      const plane = document.createElement('section');
      plane.className = 'plane';
      plane.dataset.layer = z;
      plane.setAttribute('aria-label', `Ebene ${z + 1}`);
      const header = document.createElement('div');
      header.className = 'plane-header';
      header.innerHTML = `<span class="plane-number">${['I', 'II', 'III', 'IV'][z]}</span><span class="plane-count"></span>`;
      header.hidden = puzzle.layers === 1;
      const grid = document.createElement('div');
      grid.className = 'plane-grid';
      for (let cell = 0; cell < data.area; cell++) {
        const i = z * data.area + cell;
        const tile = document.createElement('button');
        tile.className = 'tile';
        tile.type = 'button';
        tile.dataset.index = i;
        tile.addEventListener('click', () => move(i));
        tile.addEventListener('pointerenter', event => { if (event.pointerType !== 'touch') preview(i); });
        tile.addEventListener('pointerdown', () => preview(i));
        tile.addEventListener('pointerleave', () => preview(-1));
        tile.addEventListener('pointercancel', () => preview(-1));
        tile.addEventListener('focus', () => preview(i));
        tile.addEventListener('blur', () => preview(-1));
        tile.addEventListener('keydown', event => {
          const offsets = { ArrowLeft: -1, ArrowRight: 1, ArrowUp: -puzzle.size, ArrowDown: puzzle.size };
          if (!(event.key in offsets)) return;
          event.preventDefault();
          const next = i + offsets[event.key];
          if (next >= z * data.area && next < (z + 1) * data.area && (event.key === 'ArrowUp' || event.key === 'ArrowDown' || Math.floor(i / puzzle.size) === Math.floor(next / puzzle.size))) tiles[next].focus();
        });
        grid.append(tile);
        tiles.push(tile);
      }
      plane.append(header, grid);
      planes.push(plane);
      $('board').append(plane);
    }
    render();
  }
  function render() {
    clearTimeout(completionTimer);
    $('completion').hidden = true;
    $('board').inert = state === 0n;
    $('round-label').textContent = `${practice ? 'Proberunde' : 'Runde'} ${String(round).padStart(2, '0')}`;
    $('moves').textContent = history.length;
    $('move-unit').textContent = history.length === 1 ? 'Zug' : 'Züge';
    const data = P.model(puzzle.size, puzzle.layers), counts = Array(puzzle.layers).fill(0);
    tiles.forEach((tile, i) => {
      const on = !!(state & P.bit(i)), layer = Math.floor(i / data.area);
      counts[layer] += Number(on);
      tile.classList.toggle('on', on);
      tile.classList.toggle('hint', round === 1 && history.length === 0 && i === 4);
      tile.setAttribute('aria-pressed', String(on));
      tile.setAttribute('aria-label', `${puzzle.layers > 1 ? `Ebene ${layer + 1}, ` : ''}Zeile ${Math.floor(i % data.area / puzzle.size) + 1}, Spalte ${i % puzzle.size + 1}: ${on ? 'an' : 'aus'}`);
    });
    planes.forEach((plane, z) => {
      plane.querySelector('.plane-count').textContent = counts[z] === 0 ? '✓' : counts[z];
      plane.classList.toggle('clear', counts[z] === 0);
    });
    const count = counts.reduce((a, b) => a + b, 0);
    $('lights').replaceChildren(...counts.map((lit, z) => {
      const group = document.createElement('span');
      group.className = 'meter-plane';
      group.dataset.layer = z;
      for (let i = 0; i < data.area; i++) {
        const dot = document.createElement('i');
        dot.className = i < lit ? 'lit' : '';
        group.append(dot);
      }
      group.setAttribute('aria-hidden', 'true');
      return group;
    }));
    $('lights').setAttribute('aria-label', `${count} Lichter an`);
    $('undo-button').disabled = history.length === 0;
    $('reset-button').disabled = history.length === 0;
    $('announcement').textContent = state ? `${count} Lichter an. ${history.length} ${history.length === 1 ? 'Zug' : 'Züge'}.` : `Gelöst in ${history.length} ${history.length === 1 ? 'Zug' : 'Zügen'}.`;
    if (state === 0n) {
      preview(-1);
      $('result').textContent = `${history.length} ${history.length === 1 ? 'Zug' : 'Züge'}${history.length === puzzle.minimum ? ' · Perfekt.' : ''}`;
      completionTimer = setTimeout(() => { $('completion').hidden = false; $('next').focus({ preventScroll: true }); }, 550);
    }
    persist();
  }
  function clearFeedback() {
    clearTimeout(feedbackTimer);
    tiles.forEach(tile => tile.classList.remove('changed'));
  }
  function move(index) {
    if (state === 0n) return;
    clearFeedback();
    const mask = P.model(puzzle.size, puzzle.layers).masks[index];
    history.push(index);
    state ^= mask;
    render();
    tiles.forEach((tile, i) => tile.classList.toggle('changed', !!(mask & P.bit(i))));
    feedbackTimer = setTimeout(clearFeedback, 480);
  }
  $('undo-button').addEventListener('click', () => {
    if (!history.length) return;
    clearFeedback();
    state ^= P.model(puzzle.size, puzzle.layers).masks[history.pop()];
    preview(-1);
    render();
  });
  $('reset-button').addEventListener('click', () => {
    clearFeedback(); state = puzzle.initial; history = []; preview(-1); render();
  });
  $('next').addEventListener('click', () => {
    round = Math.min(round + 1, 999999);
    puzzle = P.create(round, puzzle.initial);
    state = puzzle.initial;
    history = [];
    build();
    tiles[0].focus({ preventScroll: true });
    $('board-top').scrollIntoView({ block: 'nearest', behavior: 'instant' });
  });
  build();
})();
