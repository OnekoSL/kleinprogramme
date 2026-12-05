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

function buildingSave(data, version) {
  const old = Buffer.alloc(257);
  data.copy(old, 0, 0, 255);
  old[4] = version; old.writeUInt16LE(old.length, 5);
  return old;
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

async function actionScenario(year = 3, cash = [1000, 1000, 1000, 1000]) {
  const engine = await create(); engine.newGame(4, 1);
  editState(engine, data => {
    data[11] = year; data[229] = year - 1;
    cash.forEach((value, i) => data.writeUInt16LE(value, playerStart(i) + 6));
  });
  return engine;
}

test('Aktionsaufträge normalisieren Jahr, Selbstziele und alte fehlende Felder ohne Vorschauverrat', async () => {
  const engine = await actionScenario();
  const order = { ...engine.defaultOrder(), tactic: 1, target: 1 };
  assert.deepEqual(engine.normalize(0, order), order);
  for (const change of [{target: 0}, {target: 255}, {tactic: 4}, {tactic: 0}]) {
    const n = engine.normalize(0, {...order, ...change});
    assert.equal(n.tactic, 0); assert.equal(n.target, 255);
  }
  const before = engine.save();
  assert.deepEqual(engine.preview(0, order), engine.preview(0, engine.defaultOrder()), 'Economic preview must not include action fees or predict opponents');
  assert.equal(engine.save(), before);
  const normalYear = await actionScenario(4);
  assert.equal(normalYear.normalize(0, order).tactic, 0);
  assert.equal(normalYear.normalize(0, order).target, 255);
});

test('Private Aktionszufallsquelle fehlt in öffentlichen Weltdaten und verändert keine Wirtschaftsvorschau', async () => {
  const engine=await actionScenario();
  editState(engine,data=>{
    for(let i=0;i<4;i++) {
      data.writeUInt16LE(1000,playerStart(i)+2);
      data.writeUInt16LE(5000,playerStart(i)+4);
      data.writeUInt16LE(8000,playerStart(i)+6);
    }
  });
  const publicState=engine.world();const choices=new Set();
  assert.equal(Object.hasOwn(publicState,'actionSeed'),false);
  assert.equal(Object.hasOwn(publicState,'action_seed'),false);
  const expectedPreview=engine.preview(0,engine.defaultOrder());
  for(let nonce=1;nonce<=128;nonce++) {
    editState(engine,data=>data.writeUInt32LE(nonce,259));
    assert.deepEqual(engine.world(),publicState);
    const saved=engine.save();const order=engine.aiOrder(0);
    choices.add(`${order.tactic}:${order.target}`);
    assert.deepEqual(engine.aiOrder(0),order);
    assert.equal(engine.save(),saved,'Planning cannot consume the private nonce');
    assert.deepEqual(engine.preview(0,engine.defaultOrder()),expectedPreview);
  }
  assert.ok(choices.size>1,'Identical public state must not determine a unique AI tactic');
  const nonce=Buffer.from(engine.save(),'base64').readUInt32LE(259);
  engine.settle(Array.from({length:4},()=>engine.defaultOrder()));
  const afterPhase=Buffer.from(engine.save(),'base64').readUInt32LE(259);
  assert.notEqual(afterPhase,nonce);
  engine.settle(Array.from({length:4},()=>engine.defaultOrder()));
  assert.equal(Buffer.from(engine.save(),'base64').readUInt32LE(259),afterPhase);
});

test('Drei finanzierte Taktiken wirken gleichzeitig im Kreis und berichten echte Schäden genau einmal', async () => {
  const engine = await actionScenario();
  const orders = [[1,1],[2,2],[3,0],[0,255]].map(([tactic,target]) => ({...engine.defaultOrder(),tax:0,tactic,target}));
  const reports = engine.settle(orders);
  assert.deepEqual(engine.world().lastTactic,[1,2,3,0]);
  for (let i=0;i<3;i++) {
    assert.equal(reports[i].actionResult,2); assert.equal(reports[i].actionCost,40);
    assert.equal(reports[i].actionDamage,80); assert.equal(reports[i].actionLoss,80);
    assert.equal(reports[i].actionAttacker,[2,0,1][i]);
    assert.equal(reports[i].cost,160); assert.equal(engine.world().player[i].cash,840);
  }
  const save = engine.save(); const restored = await create();
  assert.equal(restored.load(save),true); assert.deepEqual(restored.world().lastTactic,[1,2,3,0]);
  restored.settle(Array.from({length:4},()=>restored.defaultOrder()));
  assert.deepEqual(restored.world().lastTactic,[1,2,3,0], 'Ordinary years retain the previous public tactics');
});

test('Zielobergrenze rotiert, erstattet weitere überlegene Angriffe und begrenzt auf vorhandene Kasse', async () => {
  for (const [year,winner,refund] of [[3,0,1],[6,0,1],[9,1,0]]) {
    const engine = await actionScenario(year,[1000,1000,75,1000]);
    const reports=engine.settle([0,1,2,3].map(i=>({...engine.defaultOrder(),tax:0,tactic:i<2?1:0,target:i<2?2:255})));
    assert.equal(reports[winner].actionResult,2); assert.equal(reports[winner].actionDamage,35);
    assert.equal(reports[refund].actionResult,3); assert.equal(reports[refund].actionCost,0);
    assert.equal(reports[refund].cost,40); assert.equal(engine.world().player[refund].cash,960);
    assert.equal(reports[2].actionLoss,35); assert.equal(reports[2].actionAttacker,winner);
    assert.equal(engine.world().player[2].cash,0); assert.equal(engine.world().player[2].debt,0);
    assert.deepEqual(engine.world().lastTactic,[1,1,0,0]);
  }
});

test('Unfinanzierte Taktik bietet keine Abwehr; gleicher finanzierter Typ bezahlt ohne Treffer', async () => {
  const engine=await actionScenario(3,[1000,79,1000,1000]);
  let reports=engine.settle([[2,1],[1,0],[3,3],[3,2]].map(([tactic,target])=>({...engine.defaultOrder(),tax:0,tactic,target})));
  assert.equal(reports[1].actionResult,4); assert.equal(reports[1].actionCost,0);
  assert.equal(reports[0].actionResult,2); assert.equal(reports[0].actionDamage,39);
  assert.equal(engine.world().lastTactic[1],0);
  for(const i of [2,3]) {assert.equal(reports[i].actionResult,1);assert.equal(reports[i].actionCost,40);assert.equal(reports[i].actionDamage,0);}
  const empty=await actionScenario(3,[1000,40,1000,1000]);
  reports=empty.settle([0,1,2,3].map(i=>({...empty.defaultOrder(),tax:0,tactic:i===0?1:0,target:i===0?1:255})));
  assert.equal(reports[0].actionResult,2);assert.equal(reports[0].actionDamage,0);
});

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
  assert.equal(result.report.normalNeed, 840);
  assert.equal(result.report.villageFood, 160);
  assert.equal(result.report.need, 840);
  assert.equal(result.report.food, 840);
  assert.equal(result.report.coverage, 100);
  assert.equal(result.report.villagePeople, 10);
  assert.equal(result.report.population, 40);
  assert.equal(result.player.people, 1040);
  assert.equal(result.report.churchHappy, 2);
  assert.equal(result.player.happy, 63);
  assert.equal(result.report.palacePoints, 15);
  assert.equal(result.report.cost, 264);
  assert.equal(result.report.forcedBuildings.length, 7);
  assert.equal(engine.save(), before);
  const ration = engine.preview(0, { ...engine.defaultOrder(), ration: 80 });
  assert.equal(ration.report.need, 672);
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
    assert.equal(Buffer.from(engine.save(), 'base64')[4], 8);
  }
});

test('v5- bis v7-Spielstände werden mit leerer Aktionshistorie in v8 übernommen', async () => {
  const engine = await create(); engine.newGame(2, 0xabcdef01);
  editState(engine, data => {
    data[playerStart(0) + 20] = 2; data[playerStart(0) + 21] = 1; data[playerStart(0) + 22] = 3;
    data.writeUInt32LE(321, playerStart(0) + 8); data.writeUInt16LE(678, playerStart(0) + 12);
  });
  const before = engine.world();
  const current = Buffer.from(engine.save(), 'base64');
  assert.equal(current[4], 8);
  const old = rewriteSave(engine, data => buildingSave(data, 5));
  assert.equal(Buffer.from(old, 'base64').length, 257);
  assert.equal(engine.load(old), true);
  assert.deepEqual(engine.world(), before);
  const migrated = Buffer.from(engine.save(), 'base64');
  assert.deepEqual(migrated.subarray(0,259), current.subarray(0,259), 'Public state and empty action history survive migration');
  assert.equal(migrated.readUInt32LE(259), ((current.readUInt32LE(12) ^ 0xa53c9e17) >>> 0) || 1, 'Legacy saves derive their new private nonce from the preserved RNG');
  for (const version of [6, 7]) assert.equal(engine.load(rewriteSave(engine, data => buildingSave(data, version))), true);
  assert.deepEqual(engine.world(), before);
  assert.equal(engine.save(), migrated.toString('base64'));
  for (const invalid of [
    rewriteSave(engine, data => { data[4] = 9; }),
    rewriteSave(engine, data => { data.writeUInt16LE(245, 5); }),
    Buffer.from(old, 'base64').subarray(0, 245).toString('base64')
  ]) {
    assert.equal(engine.load(invalid), false);
    assert.equal(engine.save(), migrated.toString('base64'));
  }
});

test('Dorfstufen sparen 8 Prozent und erhöhen gesundes Wachstum um halbe Prozentpunkte', async () => {
  const engine = await create();
  for (const [level, need, saved, births] of [[1, 920, 80, 5], [2, 840, 160, 10], [3, 760, 240, 15]]) {
    engine.newGame(1, 1);
    editState(engine, data => { data[playerStart(0) + 20] = level; });
    const result = engine.preview(0, engine.defaultOrder());
    assert.equal(result.report.normalNeed, need);
    assert.equal(result.report.villageFood, saved);
    assert.equal(result.report.villagePeople, births);
    assert.equal(result.report.population, 30 + births);
    assert.equal(result.report.coverage, 100);
  }
  engine.newGame(1, 1);
  editState(engine, data => {
    data.writeUInt16LE(103, playerStart(0));
    data[playerStart(0) + 20] = 1;
  });
  const small = engine.preview(0, engine.defaultOrder());
  assert.equal(small.report.normalNeed, 94);
  assert.equal(small.report.population, 3, 'Fractional total growth is truncated once');
  assert.equal(small.report.villagePeople, 0, 'A theoretical fractional birth is not reported as an actual resident');
});

test('Vollständig gelieferte 120-Prozent-Rationen erreichen trotz ganzzahligem Normalbedarf die Schwelle', async () => {
  const engine = await create();
  for (const [people, village, normalNeed, need] of [[1000, 0, 1000, 1200], [1001, 0, 1001, 1202],
    [1002, 0, 1002, 1203], [1003, 0, 1003, 1204], [1004, 0, 1004, 1205], [1002, 1, 921, 1106], [1001, 3, 760, 912]]) {
    engine.newGame(1, 1);
    editState(engine, data => { data.writeUInt16LE(people, playerStart(0)); data[playerStart(0) + 20] = village; });
    const before = engine.save();
    const result = engine.preview(0, { ...engine.defaultOrder(), ration: 120 });
    assert.equal(result.report.normalNeed, normalNeed);
    assert.equal(result.report.need, need);
    assert.equal(result.report.food, need);
    assert.equal(result.report.coverage, 120);
    assert.equal(engine.save(), before);
  }
  engine.newGame(1, 1);
  editState(engine, data => { data.writeUInt16LE(1001, playerStart(0)); data.writeUInt16LE(31, playerStart(0) + 4); });
  const short = engine.preview(0, { ...engine.defaultOrder(), ration: 120 });
  assert.equal(short.report.need, 1202);
  assert.equal(short.report.food, 1201);
  assert.equal(short.report.coverage, 119, 'Requested ration is not counted as delivered food');
});

test('Alle sieben Gebäudeereignisse übertragen ihre tatsächlichen Verluste durch die Bridge', async () => {
  const engine = await create();
  const found = new Map();
  for (let seed = 1; seed <= 256 && found.size < 7; seed++) {
    engine.newGame(4, seed);
    editState(engine, data => {
      data[11] = 3;
      for (let i = 0; i < 4; i++) {
        const start = playerStart(i);
        data.writeUInt16LE(1001, start); data.writeUInt16LE(600, start + 2);
        data.writeUInt16LE(6000, start + 4); data.writeUInt16LE(30000, start + 6);
        data[start + 14] = 40;
        data.fill(3, start + 16, start + 23);
      }
    });
    const reports = engine.settle([0, 1, 2, 3].map(() => engine.defaultOrder()));
    for (const [index, report] of reports.entries()) if (report.event >= 9) {
      found.set(report.event, report);
      assert.deepEqual(engine.world().player[index].building, Array(7).fill(3), 'The event does not destroy a building');
      assert.equal(report.forcedBuildings.reduce((a, b) => a + b, 0), 0);
    }
  }
  assert.deepEqual([...found.keys()].sort((a, b) => a - b), [9, 10, 11, 12, 13, 14, 15]);
  assert.equal(found.get(9).eventGrain, -600);
  assert.equal(found.get(10).eventCash, -180);
  assert.ok(found.get(10).eventGrain < 0);
  assert.equal(found.get(11).eventCash, -240);
  assert.equal(found.get(12).eventCash, -150);
  assert.equal(found.get(13).eventPeople, -20);
  assert.equal(found.get(13).eventHappy, -2);
  assert.equal(found.get(14).eventCash, -240);
  assert.equal(found.get(14).eventHappy, -4);
  assert.equal(found.get(15).eventPeople, -10);
  assert.equal(found.get(15).eventHappy, -4);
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
        assert.ok(report.event >= 0 && report.event <= 15);
        if ([7, 9].includes(report.event)) assert.ok(report.loss >= -report.eventGrain);
        if (report.event >= 9) assert.ok(before.player[index].building[report.event - 9] > 0);
      });
    }
  }
  for (let event = 1; event <= 8; event++) assert.ok(ordinary.has(event));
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
  assert.equal(Buffer.from(engine.save(), 'base64')[4], 8);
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
  assert.deepEqual(order, { tax: 20, ration: 100, build: 7, grain: 0, land: 0, loan: 0, deposit: 0, sell: 0, tactic: 0, target: 255 });
  const normalized = engine.normalize(0, { tax: 90, ration: 95, build: 7, grain: 4000, land: 200, loan: 700 });
  assert.deepEqual(normalized, { tax: 40, ration: 100, build: 7, grain: 904, land: 0, loan: 400, deposit: 0, sell: 0, tactic: 0, target: 255 });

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
  assert.equal(Buffer.from(save, 'base64').length, 265);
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
        sell: year % 7 ? 0 : (year + index) % 7 + 1,
        tactic: (year + index) % 4, target: (index + 1) % 4
      });
    });
    for (const order of orders) lines.push(words([order.tax, order.ration, order.build, order.grain, order.land, order.loan, order.deposit, order.sell, order.tactic, order.target]));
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
        report.normalNeed, report.villageFood, report.villagePeople, report.churchHappy, report.palacePoints,
        report.tactic, report.target, report.actionResult, report.actionCost, report.actionDamage, report.actionLoss, report.actionAttacker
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
  assert.equal(actual, '37d9c9b87a53e262fbf5b57cdeefb2639466d7c901f66d3e7e5cc9c641135ed0');
});
