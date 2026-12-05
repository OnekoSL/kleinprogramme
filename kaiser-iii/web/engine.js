(() => {
  'use strict';

  const commonJS = typeof module === 'object' && module.exports;
  const wasm = commonJS ? require('./engine-data.js') : globalThis.KAISER_CORE_WASM;
  const YEARS = 60;
  const PLAYERS = 4;
  const SAVE_SIZE = 265;
  const PLAYER_WIDTH = 25;
  const PACKED_WIDTH = 96;
  const BUILDING_LAND = Object.freeze([10, 20, 15, 10, 25, 30, 15]);
  let compiled;

  function decodeBase64(text) {
    return Uint8Array.from(atob(text), character => character.charCodeAt(0));
  }

  function checkedIndex(index, limit) {
    if (!Number.isInteger(index) || index < 0 || index >= limit) throw new RangeError('Invalid index');
    return index;
  }

  function checkedInteger(value, min, max) {
    if (!Number.isSafeInteger(value)) throw new TypeError('Expected an integer');
    return Math.min(max, Math.max(min, value));
  }

  function orderArguments(order) {
    return [
      checkedInteger(order.tax, 0, 255),
      checkedInteger(order.ration, 0, 255),
      checkedInteger(order.build, 0, 255),
      checkedInteger(order.grain, -32768, 32767),
      checkedInteger(order.land, -32768, 32767),
      checkedInteger(order.loan, -32768, 32767),
      checkedInteger(order.deposit ?? 0, -32768, 32767),
      checkedInteger(order.sell ?? 0, 0, 255),
      checkedInteger(order.tactic ?? 0, 0, 255),
      checkedInteger(order.target ?? 255, 0, 255)
    ];
  }

  function wrap(bindings) {
    const packed = new DataView(bindings.memory.buffer, bindings.result_buffer(), PACKED_WIDTH * 4);
    const saveBytes = new Uint8Array(bindings.memory.buffer, bindings.save_buffer(), SAVE_SIZE);
    const read = (index) => packed.getInt32(index * 4, true);
    const range = (start, count) => Array.from({ length: count }, (_, index) => read(start + index));
    const who = (index) => checkedIndex(index, PLAYERS);

    function readOrder() {
      return { tax: read(0), ration: read(1), build: read(2), grain: read(3), land: read(4), loan: read(5), deposit: read(6), sell: read(7), tactic: read(8), target: read(9) };
    }

    function readPlayer() {
      const building = range(8, 7);
      const buildingLand = building.reduce((sum, level, index) => sum + level * BUILDING_LAND[index], 0);
      return {
        people: read(0), land: read(1), grain: read(2), cash: read(3), debt: read(4), savings: read(5),
        happy: read(6), title: read(7), building, buildingLand, farmland: Math.max(0, read(1) - buildingLand), human: read(15), persona: read(16),
        ratings: range(17, 5), totalRating: read(22), creditLimit: read(23), upkeep: read(24)
      };
    }

    function readReport(start = 0) {
      const item = (index) => read(start + index);
      return {
        tax: item(0), income: item(1), cost: item(2), harvest: item(3), food: item(4), need: item(5),
        seed: item(6), loss: item(7), traded: range(start + 8, 2), population: item(10), event: item(11),
        coverage: item(12), built: item(13), weather: item(14), promotion: item(15),
        imperialEvent: item(16), imperialIncome: item(17), courtCost: item(18),
        eventCash: item(19), eventGrain: item(20), eventPeople: item(21), eventHappy: item(22),
        imperialCash: item(23), imperialGrain: item(24), imperialPeople: item(25), imperialHappy: item(26),
        creditInterest: item(27), savingsInterest: item(28), sold: item(29), saleIncome: item(30),
        forcedSavings: item(31), forcedBuildings: range(start + 32, 7), forcedGrain: item(39), forcedLand: item(40),
        forcedIncome: item(41), repaid: item(42), loan: item(43), deposit: item(44),
        normalNeed: item(45), villageFood: item(46), villagePeople: item(47), churchHappy: item(48), palacePoints: item(49),
        tactic: item(50), target: item(51), actionResult: item(52), actionCost: item(53),
        actionDamage: item(54), actionLoss: item(55), actionAttacker: item(56)
      };
    }

    function newGame(humans, seed = 1) {
      bindings.new_game(checkedIndex(humans, PLAYERS + 1), checkedInteger(seed, 0, 0xffffffff));
      return world();
    }

    function world() {
      bindings.campaign();
      const campaignYears = read(0), lastEventYear = read(1), emperorMask = read(2);
      const lastTactic = range(25, 4);
      const firstElection = read(3) ? { ...readElection(4), totals: range(21, 4) } : null;
      bindings.market();
      const price = range(0, 2);
      const supply = range(2, 2);
      const demand = range(4, 2);
      const player = Array.from({ length: PLAYERS }, (_, index) => {
        bindings.player(index);
        return readPlayer();
      });
      const year = bindings.year();
      return { year, campaignYears, generation: Math.min(year, campaignYears) <= 30 ? 1 : 2,
        lastEventYear, emperorMask, firstElection, lastTactic, player, price, supply, demand };
    }

    function defaultOrder() {
      bindings.default_order();
      return readOrder();
    }

    function normalize(index, order) {
      bindings.normalize(who(index), ...orderArguments(order));
      return readOrder();
    }

    function preview(index, order, weather = 100) {
      bindings.preview(who(index), ...orderArguments(order), checkedInteger(weather, 0, 255));
      return { player: readPlayer(), report: readReport(PLAYER_WIDTH) };
    }

    function aiOrder(index) {
      bindings.ai_order(who(index));
      return readOrder();
    }

    function settle(orders) {
      if (bindings.year() > bindings.campaign_years()) return [];
      if (!Array.isArray(orders) || orders.length !== PLAYERS) throw new RangeError('Expected four orders');
      for (let index = 0; index < PLAYERS; index++) {
        bindings.set_order(index, ...orderArguments(orders[index]));
      }
      bindings.settle();
      return Array.from({ length: PLAYERS }, (_, index) => {
        bindings.report(index);
        return readReport();
      });
    }

    function readElection(start = 0) {
      return {
        first: range(start, 5), final: range(start + 5, 5), votes: range(start + 10, 4),
        candidates: read(start + 14), winners: read(start + 15), runoff: read(start + 16)
      };
    }

    function election() {
      bindings.election();
      return readElection();
    }

    function save() {
      bindings.save();
      return btoa(String.fromCharCode(...saveBytes));
    }

    function load(text) {
      if (typeof text !== 'string') return false;
      let decoded;
      try { decoded = decodeBase64(text); }
      catch { return false; }
      if (({1:210, 2:210, 3:237, 4:245, 5:257, 6:257, 7:257, 8:SAVE_SIZE})[decoded[4]] !== decoded.length || (decoded[5] | (decoded[6] << 8)) !== decoded.length) return false;
      saveBytes.fill(0);
      saveBytes.set(decoded);
      return bindings.load() === 0;
    }

    function buildCost(index, building) {
      return bindings.build_cost(who(index), checkedIndex(building, 8));
    }

    function buildingLandCost(index, building) {
      const cost = buildCost(index, building);
      return cost ? BUILDING_LAND[building] : 0;
    }
    function saleValue(index, building) {
      return bindings.sale_value(who(index), checkedIndex(building, 8));
    }

    newGame(1);
    return { newGame, world, defaultOrder, normalize, preview, aiOrder, settle, election, save, load, buildCost, buildingLandCost, saleValue };
  }

  async function create() {
    if (!compiled) compiled = WebAssembly.compile(decodeBase64(wasm));
    const { exports } = await WebAssembly.instantiate(await compiled);
    return wrap(exports);
  }

  const api = { create, BUILDING_LAND, YEARS };
  if (commonJS) module.exports = api;
  else globalThis.KaiserEngine = api;
})();
