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

function legacySave(data, version) {
  const finance = Buffer.alloc(245);
  data.copy(finance, 0, 0, 28);
  finance[4] = 4; finance.writeUInt16LE(finance.length, 5);
  for (let i = 0; i < 4; i++) {
    const from = 28 + i * 50, to = 28 + i * 47;
    data.copy(finance, to, from, from + 20);
    data.copy(finance, to + 20, from + 23, from + 50);
  }
  data.copy(finance, 216, 228, 255);
  if (version === 4) return finance;
  const old = Buffer.alloc(version === 3 ? 237 : 210);
  finance.copy(old, 0, 0, 28);
  old[4] = version; old.writeUInt16LE(old.length, 5);
  for (let i = 0; i < 4; i++) {
    const from = 28 + i * 47, to = 28 + i * 45;
    finance.copy(old, to, from, from + 8);
    old.writeUInt16LE(Math.min(60000, finance.readUInt32LE(from + 8)), to + 8);
    finance.copy(old, to + 12, from + 14, from + 47);
  }
  if (version === 3) finance.copy(old, 208, 216, 243);
  return old;
}

function editState(engine, change) {
  assert.equal(engine.load(rewriteSave(engine, change)), true);
}

const playerStart = index => 28 + index * 50;

test('Sieben Gebäude behalten ihre Kosten, Flächen und Verkaufindizes über Save und Bridge', async () => {
  const engine = await create();
  engine.newGame(1, 1);
  assert.deepEqual(engine.world().player[0].building, [0, 0, 0, 0, 0, 0, 0]);
  assert.deepEqual([4, 5, 6].map(b => engine.buildCost(0, b)), [300, 600, 240]);
  assert.deepEqual([4, 5, 6].map(b => engine.buildingLandCost(0, b)), [25, 30, 15]);
  editState(engine, data => { data[playerStart(0) + 20] = 2; data[playerStart(0) + 21] = 3; data[playerStart(0) + 22] = 1; });
  assert.deepEqual(engine.world().player[0].building, [0, 0, 0, 0, 2, 3, 1]);
  assert.equal(engine.world().player[0].buildingLand, 155);
  assert.deepEqual([4, 5, 6].map(b => engine.saleValue(0, b)), [720, 3240, 144]);
  const sold = engine.preview(0, { ...engine.defaultOrder(), sell: 7 });
  assert.equal(sold.report.sold, 6);
  assert.equal(sold.report.saleIncome, 144);
  assert.equal(sold.player.building[6], 0);
  assert.equal(sold.report.churchHappy, 0, 'A voluntary sale removes this year’s effect');
  assert.equal(engine.buildCost(0, 7), 0);
  assert.throws(() => engine.buildCost(0, 8), RangeError);
});

test('Dorf, Kirche und Palast berichten tatsächliche Wirkungen mit getrenntem Normalbedarf', async () => {
  const engine = await create(); engine.newGame(1, 1);
  editState(engine, data => {
    data[playerStart(0) + 20] = 2; data[playerStart(0) + 21] = 3; data[playerStart(0) + 22] = 2;
  });
  const before = engine.save();
  const result = engine.preview(0, engine.defaultOrder());
  assert.equal(result.report.normalNeed, 900);
  assert.equal(result.report.villageFood, 100);
  assert.equal(result.report.need, 900);
  assert.equal(result.report.food, 900);
  assert.equal(result.report.coverage, 100);
  assert.equal(result.report.villagePeople, 20);
  assert.equal(result.report.population, 50);
  assert.equal(result.player.people, 1050);
  assert.equal(result.report.churchHappy, 2);
  assert.equal(result.player.happy, 63);
  assert.equal(result.report.palacePoints, 15);
  assert.equal(result.report.cost, 264);
  assert.equal(result.report.forcedBuildings.length, 7);
  assert.equal(engine.save(), before);
  const ration = engine.preview(0, { ...engine.defaultOrder(), ration: 80 });
  assert.equal(ration.report.need, 720);
  assert.equal(ration.report.coverage, 80);
  assert.equal(ration.report.villagePeople, 0, 'Underfeeding never receives extra births');
  const settled = engine.settle([0, 1, 2, 3].map(() => engine.defaultOrder()))[0];
  for (const field of ['normalNeed', 'villageFood', 'villagePeople', 'churchHappy', 'palacePoints']) {
    assert.equal(settled[field], result.report[field], field);
  }
  assert.equal(engine.world().player[0].ratings[4], 56, 'The palace is included once in the annual council score');
});

test('Gebäudebeiträge beachten tatsächliche Grenzen und bleiben trotz Verwertung nachvollziehbar', async () => {
  const engine = await create(); engine.newGame(1, 1);
  editState(engine, data => {
    data[playerStart(0) + 20] = 3; data[playerStart(0) + 21] = 3; data[playerStart(0) + 22] = 3;
    data[playerStart(0) + 14] = 99;
    data.writeUInt16LE(1500, playerStart(0));
  });
  let result = engine.preview(0, engine.defaultOrder());
  assert.equal(result.report.churchHappy, 0, 'Ordinary happiness already reaches 100');
  assert.equal(result.report.villagePeople, 0, 'Population capacity leaves no room for extra births');
  editState(engine, data => {
    data.writeUInt16LE(0, playerStart(0) + 6);
    data.writeUInt32LE(600, playerStart(0) + 8);
  });
  result = engine.preview(0, { ...engine.defaultOrder(), tax: 0 });
  assert.equal(result.report.villagePeople, 0, 'Excess debt blocks growth before compulsory sales');
  assert.equal(result.report.forcedBuildings[5], 1);
  assert.equal(result.player.building[5], 2);
  assert.equal(result.report.palacePoints, 15, 'The report records the effective level before year-end sale');
});

test('v4- und v3-Spielstände erhalten bestehende Gebäude und Historie, neue Gebäude starten bei null', async () => {
  const engine = await create(); engine.newGame(2, 17);
  editState(engine, data => {
    data[playerStart(0) + 16] = 2; data[playerStart(0) + 19] = 1;
    data.writeUInt32LE(321, playerStart(0) + 8); data.writeUInt16LE(678, playerStart(0) + 12);
    data[playerStart(0) + 25] = 42;
  });
  const original = engine.world();
  for (const version of [4, 3]) {
    const snapshot = rewriteSave(engine, data => legacySave(data, version));
    assert.equal(Buffer.from(snapshot, 'base64').length, version === 4 ? 245 : 237);
    assert.equal(engine.load(snapshot), true);
    const migrated = engine.world();
    assert.deepEqual(migrated.player[0].building, [2, 0, 0, 1, 0, 0, 0]);
    assert.equal(migrated.player[0].debt, 321);
    assert.equal(migrated.player[0].savings, version === 4 ? 678 : 0);
    assert.deepEqual(migrated.player.map(p => p.human), [1, 1, 0, 0]);
    assert.deepEqual(migrated.player[0].ratings, original.player[0].ratings);
    assert.equal(Buffer.from(engine.save(), 'base64')[4], 5);
  }
});

test('Bankanlage wird mit 5 Prozent verzinst; Kreditzins ist 10 Prozent und im Aufwand enthalten', async () => {
  const engine = await create();
  engine.newGame(1, 1);
  const before = engine.save();
  const result = engine.preview(0, {...engine.defaultOrder(), loan: 400, deposit: 1000});
  assert.equal(result.player.savings, 1050);
  assert.equal(result.report.savingsInterest, 50);
  assert.equal(result.report.income, 250);
  assert.equal(result.report.creditInterest, 40);
  assert.equal(result.report.cost, 80);
  assert.equal(result.player.cash, 1020);
  assert.equal(result.player.debt, 400);
  assert.equal(result.report.deposit, 1000);
  assert.equal(engine.save(), before);
  editState(engine, data => {
    data.writeUInt16LE(0, playerStart(0)+6);
    data.writeUInt16LE(1000, playerStart(0)+12);
  });
  const withdrawal=engine.normalize(0,{...engine.defaultOrder(),deposit:-500,grain:200});
  assert.equal(withdrawal.deposit,-500);
  assert.equal(withdrawal.grain,200,'Withdrawal is available for purchases this turn');
  const minimum=engine.normalize(0,{...engine.defaultOrder(),deposit:-32768});
  assert.equal(minimum.deposit,-1000);
  assert.equal(engine.normalize(0,{...engine.defaultOrder(),deposit:32767}).deposit,0);
  editState(engine,data=>data.writeUInt16LE(60000,playerStart(0)+6));
  const capped=engine.preview(0,engine.defaultOrder());
  assert.equal(capped.report.tax,0);
  assert.equal(capped.report.income,capped.report.savingsInterest);
  assert.equal(capped.player.cash,59960);
});

test('Freiwilliger Verkauf einer obersten Gebäudestufe erlöst 60 Prozent und gibt Land sofort frei', async () => {
  const engine=await create(); engine.newGame(1,1);
  editState(engine,data=>{
    data[playerStart(0)+17]=2;
    data.writeUInt16LE(0,playerStart(0)+6);
  });
  assert.equal(engine.saleValue(0,1),528);
  const order=engine.normalize(0,{...engine.defaultOrder(),sell:2,build:2,grain:100});
  assert.equal(order.build,7);
  assert.equal(order.grain,100);
  const result=engine.preview(0,order);
  assert.equal(result.player.building[1],1);
  assert.equal(result.player.farmland,280);
  assert.equal(result.report.saleIncome,528);
  assert.equal(result.report.sold,1);
  assert.equal(result.report.harvest,1288,'Only the retained mill level produces this year');
  assert.equal(result.report.cost,45);
  assert.equal(result.report.income,200,'Asset sales are not recurring income');
  assert.equal(result.player.cash,473);
  assert.equal(engine.normalize(0,{...engine.defaultOrder(),sell:4}).sell,0);
  editState(engine,data=>data.writeUInt16LE(59900,playerStart(0)+6));
  const full=engine.preview(0,{...engine.defaultOrder(),sell:2,deposit:1000});
  assert.equal(full.report.sold,7,'Reject the sale if its full price cannot be paid');
  assert.equal(full.report.saleIncome,0);
  assert.equal(full.player.building[1],2);
});

test('Kreditüberschreitung nutzt erst Anlage, danach Gebäudestufen, Korn und freies Land', async () => {
  const engine=await create();
  function fixture({savings=0,buildings=[0,0,0,0],grain=1000,land=300,debt=400,people=1000}={}) {
    engine.newGame(1,1);
    editState(engine,data=>{
      const start=playerStart(0);
      data.writeUInt16LE(people,start); data.writeUInt16LE(land,start+2);
      data.writeUInt16LE(grain,start+4); data.writeUInt16LE(0,start+6);
      data.writeUInt32LE(debt,start+8); data.writeUInt16LE(savings,start+12);
      buildings.forEach((value,i)=>data[start+16+i]=value);
    });
    return engine.preview(0,{...engine.defaultOrder(),tax:0});
  }
  let result=fixture({savings:1000,buildings:[0,2,1,1]});
  assert.equal(result.report.forcedSavings,45);
  assert.deepEqual(result.report.forcedBuildings,[0,0,0,0,0,0,0]);
  assert.equal(result.player.savings,1005);
  assert.equal(result.report.repaid,45);
  result=fixture({buildings:[0,2,1,1]});
  assert.deepEqual(result.report.forcedBuildings,[0,1,0,0,0,0,0]);
  assert.equal(result.report.forcedIncome,528);
  assert.equal(result.report.forcedGrain,0);
  assert.equal(result.report.forcedLand,0);
  assert.equal(result.player.cash,483);
  result=fixture();
  assert.equal(result.report.forcedGrain,43);
  assert.equal(result.report.forcedIncome,81);
  assert.equal(result.report.forcedLand,0);
  assert.equal(result.player.debt,400);
  result=fixture({grain:0});
  assert.ok(result.report.forcedLand>0);
  assert.equal(result.report.forcedGrain,0);
  assert.equal(result.player.debt,result.player.creditLimit,'Population loss also lowers the credit limit');
  result=fixture({grain:0,land:50,debt:1000,people:100});
  assert.equal(result.player.land,50);
  assert.equal(result.player.debt,1104,'Unsecured debt is retained');
  assert.equal(result.report.repaid,0);
});

test('Alte v3-Schulden werden verlustfrei zusammengeführt und hohe Zinsen bleiben auch nach 60 Jahren korrekt', async () => {
  const engine=await create(); engine.newGame(1,1);
  editState(engine,data=>{
    const old=legacySave(data,3);
    old.writeUInt16LE(60000,36); old.writeUInt16LE(60000,38);
    old.writeUInt16LE(100,28); old.writeUInt16LE(50,30);
    old.writeUInt16LE(0,32); old.writeUInt16LE(0,34);
    return old;
  });
  assert.equal(engine.world().player[0].debt,120000);
  assert.equal(engine.world().player[0].savings,0);
  let previous=120000;
  for(let year=1;year<=60;year++) {
    const report=engine.settle([0,1,2,3].map(()=>({...engine.defaultOrder(),tax:0})))[0];
    assert.ok(report.creditInterest>=Math.ceil(previous/10)-60);
    assert.ok(report.cost>=report.creditInterest);
    previous=engine.world().player[0].debt;
    assert.ok(previous>120000);
    assert.equal(engine.load(engine.save()),true);
  }
  assert.ok(previous>30000000);
  assert.equal(engine.world().player[0].ratings[0],0);
});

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
    data[11] = 31; data[229] = 30;
    data[240] = 5; data[244] = 15; data[245] = 1;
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
      return legacySave(data, data[4]);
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
  assert.equal(engine.load(rewriteSave(engine, data => { data[229] = 1; })), false, 'An event cannot occur in an unsettled year');
  assert.equal(engine.load(Buffer.from(before, 'base64').subarray(0, 210).toString('base64')), false);
  assert.equal(engine.save(), before);
});

test('Jede Gebäudestufe belegt sofort Ackerland; Wirkung und Unterhalt folgen nächstes Jahr', async () => {
  const engine = await create();
  for (let b = 0; b < 7; b++) {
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
    assert.equal(forecast.report.normalNeed, 1000);
    assert.equal(forecast.report.villageFood, 0);
    assert.equal(forecast.report.villagePeople, 0);
    assert.equal(forecast.report.churchHappy, 0);
    assert.equal(forecast.report.palacePoints, 0);
    assert.equal(engine.save(), before);
  }
  editState(engine, data => { data[playerStart(0) + 17] = 1; });
  const next = engine.preview(0, engine.defaultOrder());
  assert.equal(next.report.harvest, 1288);
  assert.equal(next.report.cost, 45);
});

test('Bebautes Land bleibt beim Verkauf erhalten, auch in alten Spielständen mit zu wenig Land', async () => {
  const engine = await create();
  engine.newGame(1, 1);
  editState(engine, data => data.fill(3, playerStart(0) + 16, playerStart(0) + 20));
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
    return legacySave(data, data[4]);
  });
  assert.equal(engine.world().player[0].farmland, 0);
  assert.equal(engine.normalize(0, { ...engine.defaultOrder(), land: -200 }).land, 0);
  const preview = engine.preview(0, engine.defaultOrder());
  assert.equal(preview.report.seed, 0);
  assert.equal(preview.report.harvest, 0);
  assert.equal(Buffer.from(engine.save(), 'base64')[4], 5);
});

test('Ein Bau benötigt die tatsächlich gekaufte Fläche und entfällt bei Marktknappheit ohne Baukosten', async () => {
  const engine = await create();
  engine.newGame(4, 1);
  editState(engine, data => {
    data.writeUInt16LE(30, 24);
    for (let index = 0; index < 4; index++) data.writeUInt16LE(10000, playerStart(index) + 6);
    data.writeUInt16LE(50, playerStart(0) + 2);
    data[playerStart(0) + 17] = 2;
  });
  const noLand = { ...engine.defaultOrder(), build: 1 };
  assert.equal(engine.preview(0, noLand).report.built, 7);
  const order = { ...noLand, land: 10 };
  assert.equal(engine.preview(0, order).report.built, 1);
  const start = engine.save();
  const reports = engine.settle([order, ...[1, 2, 3].map(() => ({ ...engine.defaultOrder(), land: 200 }))]);
  assert.ok(reports[0].traded[1] < 10);
  assert.equal(reports[0].built, 7);
  assert.equal(engine.world().player[0].building[1], 2);
  const builtCash = engine.world().player[0].cash;
  assert.equal(engine.load(start), true);
  engine.settle([{ ...order, build: 7 }, ...[1, 2, 3].map(() => ({ ...engine.defaultOrder(), land: 200 }))]);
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
  assert.deepEqual(order, { tax: 20, ration: 100, build: 7, grain: 0, land: 0, loan: 0, deposit: 0, sell: 0 });
  const normalized = engine.normalize(0, { tax: 90, ration: 95, build: 7, grain: 4000, land: 200, loan: 700 });
  assert.deepEqual(normalized, { tax: 40, ration: 100, build: 7, grain: 904, land: 0, loan: 400, deposit: 0, sell: 0 });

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
  assert.equal(Buffer.from(save, 'base64').length, 257);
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
        build: (year + index) % 8,
        grain: year % 2 ? year * 37 : -year * 13,
        land: year % 3 ? 15 + index : -40,
        loan: year % 4 ? -160 : 950,
        deposit: year % 3 ? 250 : -400,
        sell: year % 7 ? 0 : (year + index) % 7 + 1
      });
    });
    for (const order of orders) lines.push(words([order.tax, order.ration, order.build, order.grain, order.land, order.loan, order.deposit, order.sell]));
    for (const report of engine.settle(orders)) {
      lines.push(words([
        report.tax, report.income, report.cost, report.cost >>> 16, report.harvest, report.food, report.need, report.seed, report.loss,
        ...report.traded, report.population, report.event, report.coverage, report.built, report.weather, report.promotion,
        report.imperialEvent, report.imperialIncome, report.courtCost,
        report.eventCash, report.eventGrain, report.eventPeople, report.eventHappy,
        report.imperialCash, report.imperialGrain, report.imperialPeople, report.imperialHappy,
        report.creditInterest, report.creditInterest >>> 16, report.savingsInterest, report.sold, report.saleIncome,
        report.forcedSavings, ...report.forcedBuildings, report.forcedGrain, report.forcedLand,
        report.forcedIncome, report.forcedIncome >>> 16, report.repaid, report.repaid >>> 16, report.loan, report.deposit,
        report.normalNeed, report.villageFood, report.villagePeople, report.churchHappy, report.palacePoints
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
  assert.equal(actual, '89dfe0640385bfda1f9020ace4815d977297df2d31211d16ad5cbd4c39069443');
});
