const assert = require('node:assert/strict');
const { createHash } = require('node:crypto');
const { test } = require('node:test');
const { create, BUILDING_LAND } = require('./engine.js');

function rewriteSave(engine, change) {
  let data = Buffer.from(engine.save(), 'base64');
  const replacement = change(data);
  if (Buffer.isBuffer(replacement)) data = replacement;
  let crc = 0xffff;
  for (const byte of data.subarray(0, -2)) {
    crc ^= byte << 8;
    for (let bit = 0; bit < 8; bit++) crc = ((crc << 1) ^ (crc & 0x8000 ? 0x1021 : 0)) & 0xffff;
  }
  data.writeUInt16LE(crc, data.length - 2);
  return data.toString('base64');
}

function editState(engine, change) {
  assert.equal(engine.load(rewriteSave(engine, change)), true);
}

const playerStart = index => 28 + index * 45;

test('Zwei Generationen bewahren die erste Wahl und alle Vermögenswerte über Jahr 30 hinaus', async () => {
  const engine = await create();
  engine.newGame(1, 17);
  assert.equal(engine.world().campaignYears, 60);
  assert.equal(engine.world().firstElection, null);
  for (let year = 1; year <= 30; year++) engine.settle([0, 1, 2, 3].map(engine.aiOrder));
  const succession = engine.world();
  assert.equal(succession.year, 31);
  assert.equal(succession.generation, 2);
  assert.deepEqual(succession.firstElection, { ...engine.election(), totals: succession.player.map(p => p.totalRating) });
  assert.equal(succession.emperorMask, succession.firstElection.winners);
  const saved = engine.save();
  assert.equal(engine.load(saved), true);
  assert.deepEqual(engine.world(), succession);
  for (let year = 31; year <= 60; year++) {
    engine.settle([0, 1, 2, 3].map(engine.aiOrder));
    assert.deepEqual(engine.world().firstElection, succession.firstElection);
  }
  assert.equal(engine.world().year, 61);
  const ended = engine.save();
  assert.deepEqual(engine.settle([]), []);
  assert.equal(engine.save(), ended);
});

test('Hofstaat und Kaiserzulage gelten in der Vorschau ohne Ereignisse und ohne Zustandsänderung', async () => {
  const engine = await create();
  engine.newGame(1, 1);
  editState(engine, data => {
    data[11] = 31; data[209] = 30;
    data[220] = 5; data[224] = 15; data[225] = 1;
  });
  const before = engine.save();
  const royal = engine.preview(0, engine.defaultOrder());
  const ordinary = engine.preview(1, engine.defaultOrder());
  assert.equal(royal.report.imperialIncome, 180);
  assert.equal(royal.report.courtCost, 160);
  assert.equal(royal.report.income, ordinary.report.income + 180);
  assert.equal(royal.report.cost, ordinary.report.cost + 160);
  assert.equal(royal.player.cash, ordinary.player.cash + 20);
  assert.equal(royal.report.event, 0);
  assert.equal(royal.report.imperialEvent, 0);
  assert.equal(engine.save(), before);
  editState(engine, data => data.writeUInt16LE(60000, playerStart(0) + 6));
  assert.equal(engine.preview(0, engine.defaultOrder()).report.imperialIncome, 0);
});

test('Ereignisjahre liegen strikt zwei oder drei Jahre auseinander; Kaiserereignisse betreffen nur die Krone', async () => {
  const engine = await create();
  const ordinary = new Set(), imperial = new Set();
  for (const seed of [1, 17, 2147483648, 4294967295]) {
    engine.newGame(4, seed);
    let previous = 0;
    for (let year = 1; year <= 60; year++) {
      const before = engine.world();
      const reports = engine.settle([0, 1, 2, 3].map(engine.aiOrder));
      const eventYear = reports[0].event !== 0;
      if (eventYear) {
        assert.ok([2, 3].includes(year - previous));
        previous = year;
      }
      assert.equal(engine.world().lastEventYear, previous);
      reports.forEach((report, index) => {
        assert.equal(report.event !== 0, eventYear);
        assert.equal(report.imperialEvent !== 0, eventYear && !!(before.emperorMask & (1 << index)));
        if (report.event) ordinary.add(report.event);
        if (report.imperialEvent) imperial.add(report.imperialEvent);
        if (report.imperialEvent === 1) {
          assert.equal(report.imperialCash, -300);
          assert.ok(report.imperialGrain >= -150 && report.imperialGrain <= 0);
          assert.ok(report.imperialPeople <= 0);
          assert.ok(report.loss >= -report.imperialGrain);
        }
        if (report.event === 7) assert.ok(report.loss >= -report.eventGrain);
      });
    }
  }
  assert.deepEqual([...ordinary].sort(), [1, 2, 3, 4, 5, 6, 7, 8]);
  assert.deepEqual([...imperial].sort(), [1, 2, 3, 4, 5, 6]);
});

test('Aktive Legacy-Partien werden erweitert, abgeschlossene bleiben beendet und ungültige v3-Daten werden abgelehnt', async () => {
  const engine = await create();
  for (const version of [1, 2]) for (const year of [30, 31]) {
    engine.newGame(1, 157);
    const rng = Buffer.from(engine.save(), 'base64').readUInt32LE(12);
    editState(engine, data => {
      data[4] = version; data[11] = year; data.writeUInt16LE(210, 5);
      return data.subarray(0, 210);
    });
    const world = engine.world();
    assert.equal(world.campaignYears, year === 31 ? 30 : 60);
    assert.equal(world.lastEventYear, year - 1);
    assert.equal(world.firstElection, null);
    assert.equal(world.generation, 1);
    assert.equal(world.emperorMask, 0);
    assert.equal(Buffer.from(engine.save(), 'base64').readUInt32LE(12), rng);
    if (year === 31) {
      const before = engine.save();
      assert.deepEqual(engine.settle([]), []);
      assert.equal(engine.save(), before);
    }
  }
  engine.newGame(1, 1);
  const before = engine.save();
  assert.equal(engine.load(rewriteSave(engine, data => { data[11] = 31; })), false, 'First election is required after year30');
  assert.equal(engine.load(rewriteSave(engine, data => { data[209] = 1; })), false, 'An event cannot occur in an unsettled year');
  assert.equal(engine.load(Buffer.from(before, 'base64').subarray(0, 210).toString('base64')), false);
  assert.equal(engine.save(), before);
});

test('Jede Gebäudestufe belegt sofort Ackerland; Wirkung und Unterhalt folgen nächstes Jahr', async () => {
  const engine = await create();
  for (let b = 0; b < 4; b++) {
    engine.newGame(1, 1);
    const before = engine.save();
    const order = { ...engine.defaultOrder(), build: b };
    const forecast = engine.preview(0, order);
    assert.equal(engine.buildingLandCost(0, b), BUILDING_LAND[b]);
    assert.equal(forecast.player.land, 300);
    assert.equal(forecast.player.buildingLand, BUILDING_LAND[b]);
    assert.equal(forecast.player.farmland, 300 - BUILDING_LAND[b]);
    assert.equal(forecast.report.harvest, 4 * (300 - BUILDING_LAND[b]));
    assert.equal(forecast.report.cost, 40);
    assert.equal(forecast.report.income, 200);
    assert.equal(engine.save(), before);
  }
  editState(engine, data => { data[playerStart(0) + 15] = 1; });
  const next = engine.preview(0, engine.defaultOrder());
  assert.equal(next.report.harvest, 1288);
  assert.equal(next.report.cost, 45);
});

test('Bebautes Land bleibt beim Verkauf erhalten, auch in alten Spielständen mit zu wenig Land', async () => {
  const engine = await create();
  engine.newGame(1, 1);
  editState(engine, data => data.fill(3, playerStart(0) + 14, playerStart(0) + 18));
  assert.equal(engine.world().player[0].buildingLand, 165);
  assert.equal(engine.world().player[0].farmland, 135);
  assert.equal(engine.normalize(0, { ...engine.defaultOrder(), land: -200 }).land, -135);
  assert.equal(engine.buildingLandCost(0, 0), 0);
  editState(engine, data => {
    data[4] = 1;
    data.writeUInt16LE(50, playerStart(0) + 2);
    data.writeUInt16LE(1200, 18); data.writeUInt16LE(1200, 20);
    data.writeUInt16LE(60, 24); data.writeUInt16LE(60, 26);
    data.writeUInt16LE(210, 5);
    return data.subarray(0, 210);
  });
  assert.equal(engine.world().player[0].farmland, 0);
  assert.equal(engine.normalize(0, { ...engine.defaultOrder(), land: -200 }).land, 0);
  const preview = engine.preview(0, engine.defaultOrder());
  assert.equal(preview.report.seed, 0);
  assert.equal(preview.report.harvest, 0);
  assert.equal(Buffer.from(engine.save(), 'base64')[4], 3);
});

test('Ein Bau benötigt die tatsächlich gekaufte Fläche und entfällt bei Marktknappheit ohne Baukosten', async () => {
  const engine = await create();
  engine.newGame(4, 1);
  editState(engine, data => {
    data.writeUInt16LE(30, 24);
    for (let index = 0; index < 4; index++) data.writeUInt16LE(10000, playerStart(index) + 6);
    data.writeUInt16LE(50, playerStart(0) + 2);
    data[playerStart(0) + 15] = 2;
  });
  const noLand = { ...engine.defaultOrder(), build: 1 };
  assert.equal(engine.preview(0, noLand).report.built, 4);
  const order = { ...noLand, land: 10 };
  assert.equal(engine.preview(0, order).report.built, 1);
  const start = engine.save();
  const reports = engine.settle([order, ...[1, 2, 3].map(() => ({ ...engine.defaultOrder(), land: 200 }))]);
  assert.ok(reports[0].traded[1] < 10);
  assert.equal(reports[0].built, 4);
  assert.equal(engine.world().player[0].building[1], 2);
  const builtCash = engine.world().player[0].cash;
  assert.equal(engine.load(start), true);
  engine.settle([{ ...order, build: 4 }, ...[1, 2, 3].map(() => ({ ...engine.defaultOrder(), land: 200 }))]);
  assert.equal(engine.world().player[0].cash, builtCash);
});

test('Außenmärkte schwanken schon beim Start und jährlich innerhalb ihrer Grenzen', async () => {
  const engine = await create();
  const seen = [new Set(), new Set(), new Set(), new Set()];
  for (let seed = 1; seed <= 30; seed++) {
    const world = engine.newGame(4, seed);
    const quantities = [world.supply[0], world.demand[0], world.supply[1], world.demand[1]];
    quantities.forEach((value, i) => {
      assert.ok(value >= (i < 2 ? 600 : 30) && value <= (i < 2 ? 1800 : 90));
      assert.equal(value % (i < 2 ? 100 : 5), 0);
      seen[i].add(value);
    });
  }
  seen.forEach(values => assert.ok(values.size > 5));
  const first = engine.world();
  const save = engine.save();
  engine.preview(0, engine.defaultOrder()); engine.aiOrder(0);
  assert.equal(engine.save(), save, 'Planning must not reroll markets');
  engine.settle([0, 1, 2, 3].map(() => engine.defaultOrder()));
  assert.notDeepEqual([engine.world().supply, engine.world().demand], [first.supply, first.demand]);
  const next = engine.save();
  assert.equal(engine.load(save), true);
  engine.settle([0, 1, 2, 3].map(() => engine.defaultOrder()));
  assert.equal(engine.save(), next, 'Reloading must reproduce next year exactly');
});

test('Originalaufträge normalisieren und eine Vorschau ohne Zustandsänderung anzeigen', async () => {
  const engine = await create();
  const world = engine.newGame(2, 157);
  assert.deepEqual(world.player.map(player => player.human), [1, 1, 0, 0]);
  assert.deepEqual(world.price, [2, 20]);
  assert.equal(engine.buildCost(0, 1), 220);

  const order = engine.defaultOrder();
  assert.deepEqual(order, { tax: 20, ration: 100, build: 4, grain: 0, land: 0, loan: 0 });
  const normalized = engine.normalize(0, { tax: 90, ration: 95, build: 4, grain: 4000, land: 200, loan: 700 });
  assert.deepEqual(normalized, { tax: 40, ration: 100, build: 4, grain: 904, land: 0, loan: 400 });

  const start = engine.save();
  const projection = engine.preview(0, order);
  assert.equal(projection.player.people, 1030);
  assert.equal(projection.report.harvest, 1200);
  assert.equal(projection.report.coverage, 100);
  assert.equal(projection.report.food, 1000);
  assert.equal(engine.save(), start);
});

test('Spielstände zwischen Instanzen fortsetzen und beschädigte Daten ablehnen', async () => {
  const engine = await create();
  const restored = await create();
  engine.newGame(4, 0x80000001);
  engine.settle([0, 1, 2, 3].map(engine.aiOrder));
  const save = engine.save();
  assert.equal(Buffer.from(save, 'base64').length, 237);
  assert.equal(restored.load(save), true);
  assert.deepEqual(restored.world(), engine.world());

  const damaged = Buffer.from(save, 'base64');
  damaged[48] ^= 1;
  assert.equal(restored.load(damaged.toString('base64')), false);
  assert.equal(restored.save(), save);

  for (let year = 2; year <= 60; year++) {
    const orders = [0, 1, 2, 3].map(engine.aiOrder);
    assert.deepEqual(restored.settle(orders), engine.settle(orders));
  }
  assert.equal(restored.save(), engine.save());
  assert.equal(engine.world().year, 61);
  assert.deepEqual(engine.settle([]), []);
});

const words = (values) => values.map(value => (value & 0xffff).toString(16).padStart(4, '0')).join('');

async function campaign(humans, seed) {
  const engine = await create();
  engine.newGame(humans, seed);
  const saveHex = () => Buffer.from(engine.save(), 'base64').toString('hex');
  const lines = [saveHex()];

  for (let year = 1; year <= 60; year++) {
    const orders = [0, 1, 2, 3].map(index => {
      if (index >= humans) return engine.aiOrder(index);
      return engine.normalize(index, {
        tax: (year * 13 + index * 7) % 52,
        ration: 80 + ((year + index) % 3) * 20,
        build: (year + index) % 5,
        grain: year % 2 ? year * 37 : -year * 13,
        land: year % 3 ? 15 + index : -40,
        loan: year % 4 ? -160 : 950
      });
    });
    for (const order of orders) lines.push(words([order.tax, order.ration, order.build, order.grain, order.land, order.loan]));
    for (const report of engine.settle(orders)) {
      lines.push(words([
        report.tax, report.income, report.cost, report.harvest, report.food, report.need, report.seed, report.loss,
        ...report.traded, report.population, report.event, report.coverage, report.built, report.weather, report.promotion,
        report.imperialEvent, report.imperialIncome, report.courtCost,
        report.eventCash, report.eventGrain, report.eventPeople, report.eventHappy,
        report.imperialCash, report.imperialGrain, report.imperialPeople, report.imperialHappy
      ]));
    }
    lines.push(saveHex());
  }

  const { first, final, votes, candidates, winners, runoff } = engine.election();
  lines.push(words([...first, ...final, ...votes, candidates, winners, runoff]));
  return lines.join('\n') + '\n';
}

test('Zwei vollständige Partien stimmen mit der separat kompilierten C-Referenz überein', async () => {
  const transcript = await campaign(0, 1) + await campaign(2, 0xc0ffee);
  const actual = createHash('sha256').update(transcript).digest('hex');
  // engine-parity.c, Zig 0.14.1 cc -std=c99 -O2 (Windows x64), stdout normalized to LF.
  assert.equal(actual, 'e4e79e0f225c1d68d6956d4c6f6de6c00893133e33cd044db434d923227c2dec');
});
