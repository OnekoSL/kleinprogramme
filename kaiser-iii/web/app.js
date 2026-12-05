(() => {
  'use strict';
  const names = ['Adlerfels', 'Lindenau', 'Falkenmark', 'Rosenheim'];
  const titles = ['Freiherr', 'Graf', 'Fürst', 'Herzog'];
  const personas = ['Verwalter', 'Kaufmann', 'Reformer'];
  const tactics = ['Nichts tun', 'Intrige', 'Geleitschutz', 'Handelsboykott'];
  const buildings = ['Kornspeicher', 'Mühle', 'Markthalle', 'Hospital', 'Dorf', 'Palast', 'Kirche'];
  const buildingLand = KaiserEngine.BUILDING_LAND;
  const buildingBase = [180, 220, 260, 180, 300, 600, 240];
  const buildingUpkeep = [3, 5, 6, 4, 6, 20, 5];
  const electors = ['Schatzmeister', 'Landeshüter', 'Bürgervertreter', 'Baumeister', 'Reichsverwalter'];
  const events = ['Ruhiges Jahr', 'Krankheit', 'Unwetterschäden', 'Handelschance', 'Reiche Ernte', 'Dürre', 'Zuwanderung', 'Vorratsschädlinge', 'Schatzfund',
    'Rattenplage', 'Mühlenbrand', 'Marktkrise', 'Hospitalüberlastung', 'Pest im Dorf', 'Soziale Unruhen', 'Inquisition / Hexenverfolgung'];
  const eventStories = [
    'Keine besonderen Vorkommnisse in deinem Land.',
    'Eine Krankheit trifft die Bevölkerung. Ein Hospital verringert die Verluste.',
    'Ein Unwetter beschädigt Wege und Gebäude. Die Reparaturen müssen bezahlt werden.',
    'Eine günstige Handelsgelegenheit bringt zusätzliche Einnahmen.',
    'Eine besonders ertragreiche Ernte erhöht den Kornertrag um 10 %.',
    'Eine Dürre schmälert die Ernte um 20 %.',
    'Neue Familien ziehen zu, soweit dein Land noch Platz bietet. Sie müssen bereits in diesem Jahr versorgt werden.',
    'Schädlinge vernichten einen Teil der Kornvorräte. Kornspeicher verringern den Verlust.',
    'Ein Schatzfund bereichert die Landeskasse.',
    'Ratten befallen den Kornspeicher. Nach der Ernte gehen 10 % des vorhandenen Korns verloren, höchstens 600 Korn.',
    'Ein Brand an der Mühle mindert die Ernte um 10 %. Die Reparatur kostet 60 Taler je wirksamer Mühlenstufe. Die Gebäudestufe bleibt erhalten.',
    'Eine Krise an der Markthalle verursacht Kosten von 80 Talern je wirksamer Stufe.',
    'Bei mindestens 1.000 Einwohnern kann das Hospital überlastet werden. Die zusätzliche Versorgung kostet 50 Taler je wirksamer Hospitalstufe.',
    'Eine Pest trifft das Dorf. Sie kostet 3 % der Einwohner, mit Hospital ab Stufe 2 noch 2 %. Mindestens 100 Menschen bleiben; die Zufriedenheit sinkt um bis zu 2 Punkte.',
    'Bei einer Zufriedenheit unter 55 kommt es zu Unruhen am Palast. Sie kosten 80 Taler je wirksamer Palaststufe und bis zu 4 Zufriedenheitspunkte.',
    'Inquisition und Hexenverfolgung erschüttern das Land mit seiner Kirche. Die Bevölkerung verliert 1 % ihrer Einwohner, höchstens 20; mindestens 100 bleiben. Die Zufriedenheit sinkt um bis zu 4 Punkte.'
  ];
  const buildingRisks = [
    'Rattenplage: Verlust von 10 % des Korns nach der Ernte, höchstens 600 Korn.',
    'Mühlenbrand: 10 % weniger Ernte und 60 Taler Reparatur je wirksamer Stufe.',
    'Marktkrise: Kosten von 80 Talern je wirksamer Stufe.',
    'Hospitalüberlastung ab 1.000 Einwohnern: Kosten von 50 Talern je wirksamer Stufe.',
    'Pest im Dorf: 3 % Einwohnerverlust, mit Hospital ab Stufe 2 noch 2 %; mindestens 100 Einwohner bleiben. Bis zu 2 Zufriedenheitspunkte gehen verloren.',
    'Soziale Unruhen bei Zufriedenheit unter 55: Kosten von 80 Talern je wirksamer Stufe und bis zu 4 Zufriedenheitspunkten.',
    'Inquisition / Hexenverfolgung: Verlust von 1 % der Einwohner, höchstens 20; mindestens 100 bleiben. Bis zu 4 Zufriedenheitspunkte gehen verloren.'
  ];
  const imperialEvents = ['', 'Grenzkrieg', 'Reichstribut', 'Hofintrige', 'Reichstag', 'Kaiserhochzeit', 'Friedensvertrag'];
  const imperialStories = ['',
    'Ein Grenzkrieg kostet Taler, Korn und Menschenleben. Die Verluste belasten die Zufriedenheit.',
    'Die Reichsstände zahlen deinem Kaiserhaus einen zusätzlichen Tribut.',
    'Eine Intrige am Hof verursacht Kosten und erschüttert das Vertrauen in die Regierung.',
    'Ein erfolgreicher Reichstag bringt Einnahmen und stärkt die Zufriedenheit.',
    'Eine prächtige Kaiserhochzeit kostet Geld und erfreut die Bevölkerung.',
    'Ein Friedensvertrag bringt zusätzliche Einnahmen und neue Zuversicht.'
  ];
  const noBuild = 7;
  const years = 60;
  const electionInterval = 30;
  const number = new Intl.NumberFormat('de-DE');
  const format = value => number.format(value);
  const signed = value => value > 0 ? '+' + format(value) : format(value);
  const get = id => document.getElementById(id);
  const screen = get('screen');
  const modal = get('modal');
  const modalContent = get('modal-content');

  if (new URLSearchParams(location.search).get('lang') === 'en') {
    const portfolio = get('portfolio-link');
    if (portfolio) portfolio.href = '../../en/index.html#spiele';
    const privacy = get('privacy-link');
    if (privacy) {
      privacy.href = '../../en/privacy.html#kaiser-iii-spielstand';
      privacy.lang = 'en';
      privacy.textContent = 'Privacy policy';
    }
  }

  let engine;
  let phase = 'home';
  let view = 'countries';
  let world;
  let humanSeats = [];
  let preferences = [];
  let submitted = [];
  let draft = null;
  let approved = null;
  let active = 0;
  let reports = [];
  let reportPage = 0;
  let ranked;
  let freeBackup = null;

  const campaignYears = () => world.campaignYears || years;
  const generation = () => world.generation || (world.year <= electionInterval ? 1 : 2);
  const isEmperor = index => Boolean(world.emperorMask & (1 << index));
  const role = index => isEmperor(index) ? 'Kaiserhaus' : 'Fürstenhaus';
  const houses = mask => names.filter((_, index) => mask & (1 << index));
  const afterYearPhase = () => world.year > campaignYears() ? 'election'
    : world.year === electionInterval + 1 && world.firstElection ? 'succession' : 'overview';

  function action(label, name, primary = false, extra = '') {
    return `<button type="button" data-action="${name}"${primary ? ' class="primary"' : ''} ${extra}>${label}</button>`;
  }

  function stats(items, extra = '') {
    return `<dl class="stats ${extra}">${items.map(([label, value]) => `<div><dt>${label}</dt><dd>${value}</dd></div>`).join('')}</dl>`;
  }

  function holdings(player, extra) {
    return stats([
      ['Taler', format(player.cash)], ['Korn', format(player.grain)],
      ['Einwohner', format(player.people)], ['Land', format(player.land)],
      ['Durch Gebäude belegt', format(player.buildingLand)], ['Für Korn frei', format(player.farmland)],
      ['Zufriedenheit', player.happy + ' / 100'],
      ['Kredit / Limit', format(player.debt) + ' / ' + format(player.creditLimit)],
      ['Geldanlage', format(player.savings || 0)]
    ], extra);
  }

  function yearHeading(title, detail, control = '') {
    return `<header class="heading-row"><div><p class="overline">${detail}</p><h1 tabindex="-1">${title}</h1></div>${control}</header>`;
  }

  function changePhase(next) {
    phase = next;
    render();
    screen.querySelector('h1').focus();
  }

  function renderHome() {
    return `<header class="title-block">
      <h1 tabindex="-1">Vier Länder. Eine Krone.</h1>
      <p>Führe dein Haus durch zwei Generationen und 60 Jahre. Gewinne nach 30 Jahren die Kaiserkrone und verteidige sie bei der Nachfolgewahl.</p>
    </header>
    <div class="home-grid">
      <section class="panel" aria-labelledby="new-game-title">
        <h2 id="new-game-title">Neue Partie</h2>
        <p class="muted">Spielt nacheinander am selben Gerät. Freie Plätze übernimmt der Computer.</p>
        <form id="new-game">
          <fieldset class="player-count"><legend>Menschliche Spieler</legend>
            <div class="segmented">${names.map((_, index) => `<label><input type="radio" name="humans" value="${index + 1}" ${index === 0 ? 'checked' : ''}><span>${index + 1}</span></label>`).join('')}</div>
          </fieldset>
          <div class="actions"><button type="submit" class="primary">Partie beginnen</button></div>
        </form>
      </section>
      <section class="panel" aria-labelledby="observe-title">
        <h2 id="observe-title">Computer beobachten</h2>
        <p class="muted">Vier Computerfürsten regieren. Du verfolgst ihre Entscheidungen in den Jahresberichten.</p>
        <div class="actions">${action('Beobachtung starten', 'observe')}</div>
      </section>
    </div>`;
  }

  function partyLabel(player, index) {
    return player.human ? `Spieler ${humanSeats.indexOf(index) + 1}` : `KI · ${personas[player.persona]}`;
  }

  function countryCards() {
    return `<div class="countries">${world.player.map((player, index) => `<section class="panel country">
      <h2>${names[index]}</h2>
      <p class="muted small">${titles[player.title]} · ${role(index)} · ${partyLabel(player, index)}</p>
      ${holdings(player)}
      <details class="details"><summary>Gebäude</summary>
        <ul>${buildings.map((name, b) => `<li>${name} · Stufe ${player.building[b]}<small class="building-effect">${buildingEffect(b, player.building[b])} · ${player.building[b] * buildingLand[b]} Land</small></li>`).join('')}</ul>
        ${action('Gebäudeinfo', 'inspect-buildings', false, `class="building-info-link" data-value="${index}"`)}
      </details>
    </section>`).join('')}</div>`;
  }

  function marketPanel() {
    return `<section class="panel" aria-label="Markt">
      <div class="table-wrap"><table>
        <thead><tr><th scope="col">Ware</th><th scope="col" class="numeric">Taler / Einheit</th><th scope="col" class="numeric">Außenmarkt bietet</th><th scope="col" class="numeric">Außenmarkt kauft</th></tr></thead>
        <tbody>${['Korn', 'Land'].map((name, i) => `<tr><th scope="row">${name}</th><td class="numeric">${format(world.price[i])}</td><td class="numeric">${format(world.supply[i])}</td><td class="numeric">${format(world.demand[i])}</td></tr>`).join('')}</tbody>
      </table></div>
      <p class="muted small">Angebot und Nachfrage wechseln jedes Jahr: jeweils 600–1.800 Korn und 30–90 Land. Die angezeigten Mengen gelten gemeinsam für alle Länder. Die Handelsgebühr beträgt 5 %. Bei Knappheit werden Aufträge anteilig ausgeführt.</p>
    </section>`;
  }

  function voteName(index) {
    return names[index] || 'Enthaltung';
  }

  function councilPanel() {
    const poll = engine.election();
    return `<section class="panel" aria-label="Kurfürsten">
      <div class="table-wrap"><table>
        <thead><tr><th scope="col">Kurfürst</th>${names.map(name => `<th scope="col" class="numeric">${name}</th>`).join('')}<th scope="col">Derzeitige Stimme</th></tr></thead>
        <tbody>${electors.map((name, i) => `<tr><th scope="row">${name}</th>${world.player.map(player => `<td class="numeric">${player.ratings[i]}</td>`).join('')}<td>${voteName(poll.first[i])}</td></tr>`).join('')}
        <tr><th scope="row">Gesamtpunkte</th>${world.player.map(player => `<td class="numeric">${player.totalRating}</td>`).join('')}<td></td></tr></tbody>
      </table></div>
      <p class="muted small">Die Punkte stammen aus den letzten fünf abgeschlossenen Jahren. ${campaignYears() === electionInterval ? 'Diese frühere Partie endet mit der Wahl nach 30 Jahren.' : 'Nach Jahr 30 wird das Kaiserhaus gewählt, nach Jahr 60 entscheidet die Nachfolgewahl über die Krone.'}</p>
    </section>`;
  }

  function dynastyPanel() {
    const crowned = houses(world.emperorMask);
    return `<section class="panel" aria-label="Dynastie und Hofstaat">
      <h2>Generation ${generation()} · ${campaignYears()} Jahre</h2>
      <p>${campaignYears() === electionInterval ? 'Diese abgeschlossene Partie wurde nach den früheren Regeln über 30 Jahre gespielt.'
        : crowned.length ? `${crowned.length === 1 ? 'Das Kaiserhaus' : 'Die Kaiserhäuser'} ${crowned.join(' und ')} ${crowned.length === 1 ? 'regiert' : 'regieren'} seit der ersten Wahl. Die Söhne führen ihre Häuser mit allen Einwohnern, Vorräten, Gebäuden und Schulden weiter.`
        : 'Nach 30 Jahren wählen die Kurfürsten das Kaiserhaus. Die zweite Generation übernimmt alle Einwohner, Vorräte, Gebäude und Schulden; nach weiteren 30 Jahren folgt die Nachfolgewahl.'}</p>
      ${crowned.length > 1 ? '<p class="notice small">Die Krone wird geteilt. Jedes Kaiserhaus erhält die vollen Einnahmen, trägt seinen eigenen Hofstaat und erlebt eigene Reichsereignisse.</p>' : ''}
      ${campaignYears() > electionInterval ? `<dl class="help-list">
        <div><dt>Kaiserliches Einkommen</dt><dd>In den Jahren 31–60 erhält jedes Kaiserhaus jährlich bis zu 180 zusätzliche Taler. Die Kasse kann höchstens 60.000 Taler halten.</dd></div>
        <div><dt>Hofstaat</dt><dd>Jährlich 120 Taler plus 1 Taler je 25 Einwohner (abgerundet). Maßgeblich ist die Bevölkerung nach den Ereignissen. Der normale Unterhalt kommt hinzu; fehlendes Geld erhöht den Kredit.</dd></div>
        <div><dt>Ereignisse</dt><dd>Alle zwei oder drei Jahre tritt in jedem Land ein Ereignis auf: Krankheit, Unwetterschäden, Handelschance, reiche Ernte, Dürre, Zuwanderung, Vorratsschädlinge oder Schatzfund. Das sind ungefähr 13–15 Ereignisjahre je Generation.</dd></div>
        <div><dt>Reichsereignisse</dt><dd>An denselben Ereignisjahren erlebt jedes Kaiserhaus zusätzlich Grenzkrieg, Reichstribut, Hofintrige, Reichstag, Kaiserhochzeit oder Friedensvertrag. Die tatsächlichen Gewinne und Verluste stehen im Jahresbericht.</dd></div>
        <div><dt>Dynastiewertung</dt><dd>Die Punkte beider Wahlen zählen zusammen: bis zu 500 nach Jahr 30 und bis zu 500 nach Jahr 60, insgesamt höchstens 1.000 Punkte.</dd></div>
      </dl>` : ''}
    </section>`;
  }

  function overviewContent() {
    if (view === 'market') return marketPanel();
    if (view === 'council') return councilPanel();
    if (view === 'dynasty') return dynastyPanel();
    return countryCards();
  }

  function renderOverview() {
    const tabs = [['countries', 'Länder'], ['market', 'Markt'], ['council', 'Kurfürsten'], ['dynasty', 'Dynastie']];
    return yearHeading(`Regierungsjahr ${world.year}`, `Generation ${generation()} · ${world.year - 1} von ${campaignYears()} Jahren abgeschlossen`,
      action(humanSeats.length ? 'Planung beginnen' : 'Jahr auswerten', 'begin', true))
      + `<nav class="tabs" aria-label="Jahresübersicht">${tabs.map(([id, label]) => action(label, 'view', false, `data-value="${id}" aria-pressed="${id === view}"`)).join('')}</nav>
        <div id="overview-content">${overviewContent()}</div>`;
  }

  function renderHandoff() {
    return yearHeading(`Spielerwechsel`, `Regierungsjahr ${world.year} · Generation ${generation()}`)
      + `<section class="panel">
        <h2>${names[active]} übernimmt</h2>
        <p class="muted">Gib das Gerät an ${partyLabel(world.player[active], active)} weiter. Bestätigte Aufträge bleiben verdeckt.</p>
        <div class="actions">${action('Meine Planung öffnen', 'take-seat', true)}</div>
      </section>`;
  }

  function numericField(name, label, min, max, hint) {
    return `<label class="field">
      <span>${label}</span>
      <input type="number" name="${name}" min="${min}" max="${max}" step="1" value="${draft[name]}" required aria-describedby="${name}-hint">
      <small id="${name}-hint">${hint}</small>
    </label>`;
  }

  function financeSummary(order) {
    const changes = [];
    if (order.loan) changes.push(`${order.loan > 0 ? 'Kredit' : 'Tilgung'} ${format(Math.abs(order.loan))}`);
    if (order.deposit) changes.push(`${order.deposit > 0 ? 'Anlegen' : 'Abheben'} ${format(Math.abs(order.deposit))}`);
    return changes.length ? changes.join(' · ') + ' Taler' : 'Anlage 5 % · Kredit 10 %';
  }

  const actionYear = () => world.year <= campaignYears() && world.year % 3 === 0;
  const tacticName = value => tactics[value] || 'Unbekannte Taktik';
  const tacticSummary = order => order.tactic ? `${tacticName(order.tactic)} → ${names[order.target] || 'Ziel wählen'} · 40 Taler` : 'Nichts tun · 0 Taler';

  function publicTactics() {
    const lastYear = Math.floor((world.year - 1) / 3) * 3;
    if (!lastYear) return '<p class="muted small">Noch keine abgeschlossene Aktionsphase.</p>';
    if (!Array.isArray(world.lastTactic)) return '<p class="muted small">Für diesen älteren Stand sind keine öffentlichen Taktiken gespeichert.</p>';
    return `<details class="details"><summary>Öffentliche Taktiken · letzte Aktionsphase</summary>
      ${stats(names.map((name, i) => [name, tacticName(world.lastTactic[i])]))}
      <p class="muted small">Nur ausgeführte, finanzierte Taktiken der letzten Phase. Bei alten Spielständen kann diese Historie fehlen und als „Nichts tun“ erscheinen. Aktuelle gegnerische Aufträge bleiben verdeckt.</p></details>`;
  }

  function openTactics() {
    draft = collectDraft();
    openModal('Aktionen zwischen den Häusern', `<p>Alle drei Jahre wählen die Häuser gleichzeitig und verdeckt. Intrige schlägt Geleitschutz, Geleitschutz schlägt Handelsboykott, Handelsboykott schlägt Intrige. Jede aktive Taktik schlägt „Nichts tun“.</p>
      <p class="small">Die eigene Taktik greift ein anderes Haus an und verteidigt zugleich. Nach allen Jahreskosten und Pflichtverkäufen werden zuerst die finanzierbaren Gebühren von je 40 Talern bezahlt. Mit weniger Kasse entfällt die Aktion einschließlich ihrer Abwehr. Gleichstand oder Unterlegenheit kosten ebenfalls 40 Taler.</p>
      <p class="small">Pro Ziel wirkt höchstens ein überlegener Angriff: Für jedes Ziel wechselt der Vorrang von Phase zu Phase unter seinen drei Gegnern. Weitere überlegene Angriffe erhalten ihre 40 Taler zurück, behalten aber ihre Abwehr. Ein Treffer vernichtet höchstens 80 Taler der verbliebenen Zielkasse, ohne Geldtransfer oder neue Schulden.</p>
      ${publicTactics()}
      ${actionYear() ? `<form id="tactic-orders"><div class="fields">
        <label class="field"><span>Deine verdeckte Taktik</span><select name="tactic">${tactics.map((name, i) => option(i, `${name} · ${i ? 40 : 0} Taler`, 'tactic')).join('')}</select></label>
        <label class="field"><span>Gegen welches Haus?</span><select name="target">${option(255, 'Ziel wählen', 'target')}${names.map((name, i) => i === active ? '' : option(i, name, 'target')).join('')}</select><small>Bei „Nichts tun“ entfällt das Ziel.</small></label>
      </div><div class="actions">${action('Abbrechen', 'close-dialog')}<button type="submit" class="primary">Übernehmen</button></div></form>`
      : `<p class="notice">Nächste Aktionsphase: Jahr ${Math.ceil(world.year / 3) * 3}.</p><div class="actions">${action('Schließen', 'close-dialog')}</div>`}`);
  }

  function applyTactic() {
    const fields = new FormData(get('tactic-orders'));
    draft.tactic = Number(fields.get('tactic'));
    draft.target = draft.tactic ? Number(fields.get('target')) : 255;
    modal.close(); render(); get('tactic-trigger').focus();
  }

  function openFinance() {
    draft = collectDraft();
    const player = world.player[active];
    openModal('Bank und Kredit', `${stats([
      ['Kasse', format(player.cash) + ' Taler'],
      ['Kredit / Limit', format(player.debt) + ' / ' + format(player.creditLimit) + ' Taler'],
      ['Geldanlage', format(player.savings || 0) + ' Taler']
    ])}
      <form id="finance-orders"><div class="fields">
        ${numericField('loan', 'Kredit / Tilgung', -4000, 4000, '+ aufnehmen / − tilgen · 10 % Kreditzins pro Jahr')}
        ${numericField('deposit', 'Anlage / Abhebung', -4000, 4000, '+ anlegen / − abheben · 5 % Anlagezins pro Jahr')}
      </div>
      <p class="muted small">Anlagezinsen werden nach den Aufträgen auf die Geldanlage gutgeschrieben. Je Bankauftrag sind bis zu 4.000 Taler möglich. Kasse und Anlage sind jeweils auf 60.000 Taler begrenzt; an dieser Grenze endet die Zinsgutschrift.</p>
      <details class="details"><summary>Wenn der Kredit das Limit übersteigt</summary>
        <p>Am Jahresende wird nur der über dem Limit liegende Kredit automatisch getilgt: zuerst aus der Kasse, dann aus der Geldanlage. Danach folgen Gebäude, Korn und freies Land.</p>
        <p>Gebäude bringen 60 % des Baupreises der verkauften Stufe. Die wertvollste Stufe wird zuerst verkauft; bei Gleichstand gilt Kornspeicher, Mühle, Markthalle, Hospital, Dorf, Palast, Kirche. Korn und Land bringen den Marktpreis abzüglich 5 % Gebühr, unabhängig von der Nachfrage. Ungedeckte Schulden bleiben bestehen.</p>
      </details>
      <div class="actions">${action('Abbrechen', 'close-dialog')}<button type="submit" class="primary">Übernehmen</button></div></form>`);
  }

  function applyFinance() {
    const form = get('finance-orders');
    if (!form.reportValidity()) return;
    const fields = new FormData(form);
    draft.loan = Number(fields.get('loan'));
    draft.deposit = Number(fields.get('deposit'));
    modal.close();
    render();
    get('finance-trigger').focus();
  }

  function option(value, label, field, disabled = false, selected = draft[field]) {
    return `<option value="${value}"${Number(value) === selected ? ' selected' : ''}${disabled ? ' disabled' : ''}>${label}</option>`;
  }

  function buildHint(index) {
    const player = world.player[active];
    if (index > noBuild) {
      const building = index - noBuild - 1;
      if (player.cash + engine.saleValue(active, building) > 60000) return 'Kasse voll – zuerst Geld anlegen/ausgeben.';
      return `+${format(engine.saleValue(active, building))} Taler · ${buildingLand[building]} Land sofort frei`;
    }
    if (index === noBuild) return 'Gebäude belegen Ackerland.';
    return `${buildingLand[index]} Land · ${buildingEffect(index, player.building[index] + 1)}${player.debt > player.creditLimit ? ' · Kredit zuerst ins Limit tilgen' : ''}`;
  }

  function buildingEffect(index, level) {
    return [
      `Lager ${format(1000 + level * 1200)} Korn, Verderb ${10 - level * 3} %`,
      `Ernte +${level * 15} %`,
      `Einkommen +${level * 65} Taler/Jahr`,
      `Krankheitsverlust ${4 - level} % statt 4 %`,
      `Normalbedarf −${level * 8} %, gesundes Wachstum +${format(level / 2)} ${level === 2 ? 'Prozentpunkt' : 'Prozentpunkte'}`,
      `Reichsverwalter +${level * 5} Jahrespunkte, höchstens 100`,
      `Zufriedenheit +${level}/Jahr, höchstens 100`
    ][index];
  }

  function buildingPanel(who = active) {
    const player = world.player[who];
    const effects = [
      'Jede Stufe erhöht die Lagerkapazität um 1.200 Korn und senkt den jährlichen Verderb um 3 Prozentpunkte. Ohne Speicher: 1.000 Korn Kapazität und 10 % Verderb. Überschüsse über der Kapazität gehen verloren.',
      'Jede Stufe erhöht die Ernte um 15 % des Grundertrags. Stufe 3 liefert damit 45 % mehr Korn. Arbeitskräfte, Saatgut, Wetter und freie Anbaufläche bestimmen weiterhin die Ernte.',
      'Jede Stufe bringt jährlich 65 Taler zusätzlich zu den Steuern. Stufe 3 liefert 195 Taler im Jahr.',
      'Bei einem Krankheitsereignis sinkt der Bevölkerungsverlust von 4 % ohne Hospital um 1 Prozentpunkt je Stufe: auf 3 %, 2 % oder 1 %. Das Hospital verhindert das Ereignis nicht.',
      'Jede Stufe senkt den normalen Nahrungsbedarf um 8 % der Einwohnerzahl. Auf Stufe 3 bleiben 76 % Normalbedarf. Die gewählte Ration bezieht sich auf diesen verringerten Bedarf. Bei gesunder, wachsender Bevölkerung kommen je Stufe 0,5 Prozentpunkte Geburtenwachstum hinzu, höchstens 1,5 Prozentpunkte; Schulden und die Bevölkerungskapazität begrenzen den Zuwachs weiterhin.',
      'Jede Stufe erhöht den Jahresbeitrag für den Reichsverwalter um bis zu 5 Punkte, insgesamt höchstens 100 Jahrespunkte. Die Kurfürstenwertung mittelt die letzten fünf abgeschlossenen Jahre; der Bonus erhöht sie deshalb nicht sofort um den ganzen Jahresbetrag.',
      'Jede Stufe erhöht die Zufriedenheit jährlich um 1 Punkt, höchstens auf 100. Die Gutschrift erfolgt vor der Bevölkerungsentwicklung. Der Jahresbericht zeigt nur die tatsächlich gutgeschriebenen Punkte.'
    ];
    return `<p class="muted small">${names[who]}: ${format(player.land)} Land insgesamt, ${format(player.buildingLand)} bebaut, ${format(player.farmland)} für Korn frei. Für die Ernte müssen außerdem Arbeitskräfte und Saatgut reichen.</p>
      <p class="small">Ein Ausbau oder ein Verkauf pro Jahr, höchstens Stufe 3. Ein Ausbau belegt sofort Fläche; Wirkung und Unterhalt beginnen im Folgejahr. Gebaut wird nach dem Handel, wenn Geld und freie Fläche reichen und der Kredit das Limit nicht übersteigt. Beim Verkauf geht die höchste Stufe für 60 % ihres Baupreises zurück; ihr Land wird sofort frei. Der Verkauf findet vor den Bankaufträgen und dem Handel statt. Die Kasse muss bereits zu Jahresbeginn Platz für den ganzen Erlös haben (höchstens 60.000 Taler). Sonst erst Geld anlegen oder ausgeben und im Folgejahr verkaufen. Bebautes Land kann nicht verkauft werden; mindestens 50 Land bleiben erhalten.</p>
      <p class="small">In Ereignisjahren können selten gebäudeabhängige Risiken das gewöhnliche Landesereignis ersetzen. Höhere Gebäudestufen erhöhen die Wahrscheinlichkeit. Ein Neubau zählt dafür erst im Folgejahr; ein freiwilliger Verkauf senkt das Risiko sofort. Die Ereignisse zerstören keine Gebäudestufen.</p>
      <div class="building-guide">${buildings.map((name, index) => `<section aria-labelledby="building-${index}-title">
        <h3 id="building-${index}-title">${name} <span class="muted small">Aktuell Stufe ${player.building[index]}</span></h3>
        <p>${effects[index]}</p>
        <p class="small"><strong>Seltenes Risiko:</strong> ${buildingRisks[index]}</p>
        <p><strong>Jeder Ausbau benötigt ${buildingLand[index]} zusätzliches Land.</strong></p>
        <div class="table-wrap"><table aria-label="${name}: Ausbaukosten und Landbedarf">
          <thead><tr><th scope="col">Stufe</th><th scope="col" class="numeric">Bau / Verkauf<br><small>Taler</small></th><th scope="col" class="numeric">Unterhalt<br><small>Taler/Jahr</small></th><th scope="col" class="numeric">Belegt<br><small>Land gesamt</small></th></tr></thead>
          <tbody>${[1, 2, 3].map(level => `<tr><th scope="row">${level}</th><td class="numeric">${format(buildingBase[index] * level * level)} / ${format(Math.floor(buildingBase[index] * level * level * 60 / 100))}</td><td class="numeric">${buildingUpkeep[index] * level * level}</td><td class="numeric">${buildingLand[index] * level}</td></tr>`).join('')}</tbody>
        </table></div>
      </section>`).join('')}</div>`;
  }

  function renderOrders() {
    const player = world.player[active];
    const selected = draft.sell ? noBuild + draft.sell : draft.build;
    const buildOptions = buildings.map((name, i) => {
      const cost = engine.buildCost(active, i);
      const level = player.building[i] + 1;
      const label = cost ? `${name} · Stufe ${level} · ${format(cost)} Taler · ${buildingLand[i]} Land` : `${name} · Höchststufe`;
      return option(i, label, 'build', !cost, selected);
    }).join('');
    const saleOptions = buildings.flatMap((name, i) => {
      if (!player.building[i]) return [];
      const value = engine.saleValue(active, i);
      const full = player.cash + value > 60000;
      return [option(noBuild + i + 1, `${name} · ${player.building[i]} → ${player.building[i] - 1} · +${format(value)} Taler${full ? ' · Kasse voll' : ''}`, 'build', full, selected)];
    }).join('');
    return yearHeading(names[active], `Jahr ${world.year} · Gen. ${generation()} · ${role(active)}`)
      + `<div class="plan-grid">
        <section class="panel plan-form" aria-labelledby="orders-title">
          <h2 id="orders-title">Jahresaufträge</h2>
          <form id="orders">
            <input type="hidden" name="tactic" value="${draft.tactic || 0}"><input type="hidden" name="target" value="${draft.target ?? 255}">
            <div class="fields">
              ${numericField('tax', 'Steuern (%)', 0, 40, '0–40 %')}
              <label class="field"><span>Versorgung</span>
                <select name="ration">${[80, 100, 120].map(value => option(value, value + ' %', 'ration')).join('')}</select>
                <small>100 % = Normalbedarf</small>
              </label>
              ${numericField('grain', 'Korn handeln', -4000, 4000, `${format(world.price[0])} Taler · Angebot ${format(world.supply[0])} · + Kauf / − Verkauf`)}
              ${numericField('land', 'Land handeln', -200, 200, `${format(world.price[1])} Taler · Angebot ${format(world.supply[1])} · + Kauf / − Verkauf`)}
              <div class="field"><div class="field-label"><label for="build-select">Gebäude</label>${action('Gebäudeinfo', 'inspect-buildings', false, 'class="building-info-link"')}</div>
                <select id="build-select" name="build" aria-label="Gebäudeauftrag" aria-describedby="build-hint">${option(noBuild, 'Keine Änderung', 'build', false, selected)}<optgroup label="Ausbauen">${buildOptions}</optgroup>${saleOptions ? `<optgroup label="Verkaufen">${saleOptions}</optgroup>` : ''}</select>
                <small id="build-hint" aria-live="polite">${buildHint(selected)}</small>
              </div>
              <div class="field"><span>Finanzen</span>
                ${action('Bank & Kredit', 'finance', false, 'id="finance-trigger" aria-describedby="finance-hint"')}
                <input type="hidden" name="loan" value="${draft.loan || 0}"><input type="hidden" name="deposit" value="${draft.deposit || 0}">
                <small id="finance-hint">${financeSummary(draft)}</small>
              </div>
            </div>
            ${actionYear() ? `<small id="tactic-hint">Verdeckt: ${tacticSummary(draft)}</small>` : ''}
            <div class="plan-actions">
              <div class="actions" role="group" aria-label="Planungshilfen">
                ${action('Bestand', 'inspect-stock', false, 'class="plan-stock-trigger"')}
                ${action('Markt', 'inspect-market')}
                ${action('Reich & Wahl', 'inspect-council')}
                ${action('Aktion', 'tactics', false, `id="tactic-trigger"${actionYear() ? ' aria-describedby="tactic-hint"' : ''}`)}
              </div>
              <div class="actions">
                ${ranked?.run ? '' : action('Vorschau', 'preview')}
                <button type="submit" class="primary">Aufträge prüfen</button>
              </div>
            </div>
          </form>
        </section>
        <section class="panel plan-stock" aria-labelledby="plan-stock-title">
          <h2 id="plan-stock-title">Zu Jahresbeginn</h2>
          ${holdings(player)}
        </section>
      </div>`;
  }

  function reportStats(report) {
    return stats([
      ['Steuern', format(report.tax) + ' Taler'], ['Einnahmen gesamt', format(report.income) + ' Taler'], ['Jahreskosten gesamt', format(report.cost) + ' Taler'],
      ['Ernte', format(report.harvest) + ' Korn'], ['Saatgut', format(report.seed) + ' Korn'], ['Nahrung · ausgegeben / geplant', format(report.food) + ' / ' + format(report.need) + ' Korn'],
      ['Lagerverlust', format(report.loss) + ' Korn'], ['Versorgung · Normalbedarf', report.coverage + ' %'], ['Einwohneränderung gesamt', signed(report.population)]
    ], 'report-stats');
  }

  function populationReport(report, player) {
    const rows = [['Einwohner zu Jahresbeginn', format(player.people - report.population)]];
    const detailed = Number.isFinite(report.eventPeople) && Number.isFinite(report.imperialPeople);
    if (detailed) {
      if (report.eventPeople) rows.push([events[report.event] || 'Landesereignis', signed(report.eventPeople)]);
      if (report.imperialPeople) rows.push(['Reichsereignis · ' + (imperialEvents[report.imperialEvent] || 'Bevölkerungsänderung'), signed(report.imperialPeople)]);
      // Separate recorded village births from the remaining annual change.
      const villagePeople = Number.isFinite(report.villagePeople) ? report.villagePeople : 0;
      if (villagePeople) rows.push(['Zusätzliche Geburten durch das Dorf', signed(villagePeople)]);
      const development = report.population - report.eventPeople - report.imperialPeople - villagePeople;
      const reason = development < 0
        ? report.coverage < 95 ? 'Abwanderung durch Unterversorgung' : 'Abwanderung durch Unzufriedenheit'
        : development > 0 ? 'Bevölkerungswachstum' : 'Übrige Bevölkerungsentwicklung';
      rows.push([reason, signed(development)]);
    }
    rows.push(['Einwohner zum Jahresende', format(player.people)]);
    return `<section class="event-report" aria-label="Einwohnerbilanz">
      <h3>So ändert sich die Einwohnerzahl</h3>
      ${stats(rows, 'report-stats')}
      <p class="muted small">${detailed
        ? 'Die Einwohneränderung gesamt ist die Summe aller Zu- und Abgänge dieses Jahres.'
        : 'Dieser ältere Bericht enthält keine getrennten Einwohnerwirkungen der Ereignisse. Angezeigt werden der Anfangs- und Endbestand; die Einzelursachen lassen sich daraus nicht sicher aufschlüsseln.'}</p>
      ${detailed && report.event === 6 && report.eventPeople > 0 && report.coverage < 95
        ? '<p class="notice small">Die Zuwanderung wird vor der Versorgung eingerechnet. Bei weniger als 95 % des Normalbedarfs wandern Einwohner ab. Dieser Verlust kann größer sein als der Zuzug.</p>' : ''}
    </section>`;
  }

  function buildingReport(report) {
    const detailed = ['normalNeed', 'villageFood', 'villagePeople', 'churchHappy', 'palacePoints']
      .every(field => Number.isFinite(report[field]));
    if (!detailed) return `<section class="event-report" aria-label="Gebäudewirkungen"><h3>Gebäudewirkungen dieses Jahres</h3>
      <p class="muted small">Dieser ältere Bericht enthält keine getrennten Wirkungen von Dorf, Palast und Kirche. Sie lassen sich aus dem heutigen Gebäudebestand nicht sicher bestimmen.</p></section>`;
    return `<section class="event-report" aria-label="Gebäudewirkungen"><h3>Gebäudewirkungen dieses Jahres</h3>
      ${stats([
        ['Normalbedarf nach Dorfentlastung', format(report.normalNeed) + ' Korn'],
        ['Durch das Dorf gesparter Normalbedarf', format(report.villageFood) + ' Korn'],
        ['Zusätzliche Geburten durch das Dorf', signed(report.villagePeople)],
        ['Kirche · Zufriedenheit', signed(report.churchHappy)],
        ['Palast · Reichsverwalter-Jahrespunkte', signed(report.palacePoints)]
      ], 'report-stats')}
      <p class="muted small">Die gewählte Ration wird aus dem Normalbedarf berechnet; die Versorgung vergleicht das ausgegebene Korn mit diesem Bedarf. Dorfgeburten und Kirchenwirkung sind in Einwohnerzahl und Zufriedenheit bereits enthalten.</p>
      <p class="muted small">Der Palastbeitrag gehört zum Jahreswert des Reichsverwalters (höchstens 100). Seine sichtbare Kurfürstenwertung mittelt die letzten fünf abgeschlossenen Jahre. Neue Ausbauten wirken erst im Folgejahr; angezeigt werden die tatsächlichen Beiträge dieses Jahres.</p>
    </section>`;
  }

  function financeReport(report, player) {
    const balances = [
      ['Kasse zum Jahresende', format(player.cash) + ' Taler'],
      ['Kredit zum Jahresende', format(player.debt) + ' Taler'],
      ['Geldanlage zum Jahresende', format(player.savings || 0) + ' Taler']
    ];
    const detailed = ['creditInterest', 'savingsInterest', 'loan', 'deposit', 'sold', 'saleIncome',
      'forcedSavings', 'forcedGrain', 'forcedLand', 'forcedIncome', 'repaid'].every(field => Number.isFinite(report[field]))
      && Array.isArray(report.forcedBuildings) && report.forcedBuildings.length === buildings.length
      && report.forcedBuildings.every(Number.isFinite);
    if (!detailed) return `<section class="event-report" aria-label="Finanzbilanz"><h3>Bank und Kredit</h3>
      ${stats(balances, 'report-stats')}
      <p class="muted small">Dieser ältere Bericht enthält keine getrennten Finanzbewegungen. Angezeigt werden die Bestände zum Jahresende.</p></section>`;
    const rows = [];
    if (report.loan) rows.push([report.loan > 0 ? 'Kredit aufgenommen' : 'Kredit getilgt', format(Math.abs(report.loan)) + ' Taler']);
    if (report.deposit) rows.push([report.deposit > 0 ? 'In die Anlage eingezahlt' : 'Aus der Anlage abgehoben', format(Math.abs(report.deposit)) + ' Taler']);
    rows.push(['Kreditzinsen · 10 %', format(report.creditInterest) + ' Taler'],
      ['Anlagezinsen · 5 %', signed(report.savingsInterest) + ' Taler']);
    if (report.sold < noBuild) rows.push(['Verkauf · ' + buildings[report.sold], signed(report.saleIncome) + ' Taler']);
    const forced = report.forcedSavings || report.forcedIncome || report.repaid || report.forcedGrain || report.forcedLand || report.forcedBuildings.some(Boolean);
    const liquidation = [];
    if (report.forcedSavings) liquidation.push(['Automatisch aus der Anlage entnommen', format(report.forcedSavings) + ' Taler']);
    report.forcedBuildings.forEach((levels, index) => {
      if (levels) liquidation.push(['Zwangsverkauf · ' + buildings[index], `${levels} ${levels === 1 ? 'Stufe' : 'Stufen'}`]);
    });
    if (report.forcedGrain) liquidation.push(['Zwangsverkauf · Korn', format(report.forcedGrain)]);
    if (report.forcedLand) liquidation.push(['Zwangsverkauf · Land', format(report.forcedLand)]);
    if (report.forcedIncome) liquidation.push(['Erlös aus Zwangsverkäufen', format(report.forcedIncome) + ' Taler']);
    if (report.repaid) liquidation.push(['Automatisch getilgter Kredit', format(report.repaid) + ' Taler']);
    return `<section class="event-report" aria-label="Finanzbilanz"><h3>Bank und Kredit</h3>
      ${stats(rows, 'report-stats')}
      <p class="muted small">Kreditzinsen gehören zu den Jahreskosten. Anlagezinsen sind in den Einnahmen enthalten, werden aber auf die Geldanlage gutgeschrieben. Verkaufserlöse, Einzahlungen, Abhebungen und Tilgungen sind Kapitalumschichtungen und gehören nicht zu diesen Einnahmen oder Kosten.</p>
      ${forced ? `<section aria-label="Automatische Kredittilgung"><h3>Kreditlimit am Jahresende</h3>
        <p>Der über dem Limit liegende Kredit wurde mit vorhandener Kasse, danach Geldanlage, Gebäuden, Korn und freiem Land abgetragen, soweit diese Bestände reichten.</p>
        ${stats(liquidation, 'report-stats')}</section>` : ''}
      ${stats(balances, 'report-stats')}
      ${player.debt > player.creditLimit ? `<p class="notice small">Der Kredit liegt noch ${format(player.debt - player.creditLimit)} Taler über dem Limit von ${format(player.creditLimit)} Talern. Die ungedeckten Schulden bleiben bestehen.</p>` : ''}
    </section>`;
  }

  function eventEffects(report, prefix) {
    if (!['Cash', 'Grain', 'People', 'Happy'].some(field => Object.hasOwn(report, prefix + field))) {
      return 'Die Einzelwirkung wurde in diesem älteren Jahresbericht noch nicht getrennt erfasst.';
    }
    const changes = [];
    const cash = report[prefix + 'Cash'] || 0;
    if (cash) changes.push(cash > 0 ? `Einnahmen: ${signed(cash)} Taler` : `Kosten: ${format(-cash)} Taler`);
    for (const [field, unit] of [['Grain', 'Korn'], ['People', 'Einwohner'], ['Happy', 'Zufriedenheit']]) {
      const amount = report[prefix + field] || 0;
      if (amount) changes.push(`${unit}: ${signed(amount)}`);
    }
    return changes.length ? changes.join(' · ') : 'Keine zusätzliche Bestandsänderung durch dieses Ereignis.';
  }

  function eventReport(report) {
    const regular = report.event || 0;
    const imperial = report.imperialEvent || 0;
    return `<div class="event-report">
      <section aria-label="Landesereignis"><h3>${events[regular] || 'Landesereignis'}</h3><p>${eventStories[regular] || 'Die erfassten Auswirkungen stehen in diesem Jahresbericht.'}</p>
        ${regular ? `<p class="event-effects">${eventEffects(report, 'event')}</p>` : ''}</section>
      ${imperial ? `<section aria-label="Reichsereignis"><h3>Reichsereignis · ${imperialEvents[imperial]}</h3><p>${imperialStories[imperial]}</p><p class="event-effects">${eventEffects(report, 'imperial')}</p></section>` : ''}
      ${report.courtCost || report.imperialIncome ? `<section aria-label="Kaiserliches Einkommen und Hofstaat"><h3>Kaiserhaus und Hofstaat</h3>
        ${stats([['Kaiserliches Einkommen', format(report.imperialIncome || 0) + ' Taler'], ['Hofstaat', format(report.courtCost || 0) + ' Taler']])}</section>` : ''}
      <p class="muted small">Ereignisse und Hofstaat sind in den Gesamtwerten enthalten und werden nicht erneut addiert. Fehlendes Geld erhöht den Kredit; Kornverluste stehen bereits im Lagerverlust, Ernteereignisse im Ertrag.</p>
    </div>`;
  }

  function imperialNews(who) {
    const news = reports.flatMap((report, index) => index !== who && report.imperialEvent ? [{ report, index }] : []);
    if (!news.length) return '';
    return `<details class="details imperial-news"><summary>Aus dem Kaiserhaus · ${news.map(({ report, index }) => `${names[index]}: ${imperialEvents[report.imperialEvent]}`).join(' · ')}</summary>
      <div class="event-report">${news.map(({ report, index }) => `<section><h3>${names[index]} · ${imperialEvents[report.imperialEvent]}</h3><p>${imperialStories[report.imperialEvent]}</p><p class="event-effects">${eventEffects(report, 'imperial')}</p></section>`).join('')}</div>
    </details>`;
  }

  function actionReport(report) {
    if ((world.year - 1) % 3 !== 0) return '';
    if (!Number.isInteger(report.actionResult)) return '<p class="muted small">Dieser ältere Bericht enthält keine Aktionsdetails.</p>';
    const results = ['Nichts unternommen', 'Abgewehrt: gleiche oder überlegene Gegentaktik', 'Durchgesetzt',
      'Ziel bereits getroffen · 40 Taler erstattet', 'Nicht ausgeführt: Kasse reicht nicht für 40 Taler'];
    return `<section aria-label="Aktionsphase"><h3>Verdeckte Aktionen · Ergebnis</h3>
      <p>${results[report.actionResult] || 'Ergebnis unbekannt'}</p>
      ${stats([['Deine Taktik', tacticName(report.tactic)], ['Dein Ziel', names[report.target] || 'Kein Ziel'],
        ['Aktionsgebühr · tatsächlich', format(report.actionCost) + ' Taler'],
        ['Schaden am Ziel · kein Geldgewinn', format(report.actionDamage) + ' Taler'],
        ['Eigener Schaden durch Angriffe', format(report.actionLoss) + ' Taler'],
        ['Angreifendes Haus', names[report.actionAttacker] || 'Keines']])}
      <p class="muted small">Gebühr und eigener Schaden sind bereits in den Jahreskosten enthalten. Ein durchgesetzter Angriff kann bei leerer Zielkasse 0 Taler Schaden verursachen.</p>
      <details class="details"><summary>Jetzt öffentliche Aktionen aller Häuser</summary>
        ${reports.map((r, i) => Number.isInteger(r.actionResult) ? `<p><strong>${names[i]}:</strong> ${tacticName(r.tactic)}${r.target < names.length ? ` → ${names[r.target]}` : ''} · ${results[r.actionResult] || 'Ergebnis unbekannt'} · Gebühr ${format(r.actionCost)} Taler · Schaden am Ziel ${format(r.actionDamage)} Taler</p>` : '').join('')}
      </details></section>`;
  }

  function renderReport() {
    const seats = humanSeats.length ? humanSeats : names.map((_, index) => index);
    const who = seats[reportPage];
    const report = reports[who];
    const player = world.player[who];
    const lastReport = reportPage === seats.length - 1;
    const nextPhase = afterYearPhase();
    const button = !lastReport ? 'Nächster Bericht' : nextPhase === 'succession' ? 'Zur ersten Kaiserwahl'
      : nextPhase === 'election' ? campaignYears() === electionInterval ? 'Zur Kaiserwahl' : 'Zur Nachfolgewahl' : 'Nächstes Jahr';
    return yearHeading(`Jahresbericht · ${names[who]}`, `Jahr ${world.year - 1} · Bericht ${reportPage + 1} von ${seats.length}`, action(button, 'report-next', true))
      + `<section class="panel">
        <div class="panel-head"><h2>Jahresergebnis</h2><strong>Erntewetter ${report.weather} %</strong></div>
        ${reportStats(report)}
        ${populationReport(report, player)}
        ${buildingReport(report)}
        ${financeReport(report, player)}
        ${actionReport(report)}
        ${eventReport(report)}
        ${imperialNews(who)}
        <p class="muted">Ausgeführter Handel · ${signed(report.traded[0])} Korn · ${signed(report.traded[1])} Land</p>
        <p class="muted">Ausbau · ${buildings[report.built] || 'Kein Ausbau'}${report.promotion ? ' · Neuer Titel: ' + titles[player.title] : ''}</p>
      </section>
      <section class="panel"><h2>Bestand nach dem Jahr</h2>
        <div class="section-gap">${holdings(player, 'report-stats')}</div>
      </section>`;
  }

  function electionBody(election, totals, dynastyTotals = null) {
    const winners = names.filter((_, index) => election.winners & (1 << index));
    const result = winners.length === 1 ? `${winners[0]} gewinnt die Krone` : `${winners.join(', ')} teilen die Krone`;
    return `<section class="panel">
        <h2>${result}</h2>
        <p class="muted">${election.runoff ? 'Die Entscheidung fiel in der Stichwahl.' : 'Die Entscheidung fiel im ersten Wahlgang.'}</p>
        ${stats(names.map((name, index) => [name, `${election.votes[index]} ${election.votes[index] === 1 ? 'Stimme' : 'Stimmen'} · ${totals[index]} Wahlpunkte${dynastyTotals ? `<small class="building-effect">${format(dynastyTotals[index])} / 1.000 Dynastiepunkte</small>` : ''}`]))}
      </section>
      <section class="panel"><div class="table-wrap"><table>
        <thead><tr><th scope="col">Kurfürst</th><th scope="col">Erster Wahlgang</th>${election.runoff ? '<th scope="col">Stichwahl</th>' : ''}</tr></thead>
        <tbody>${electors.map((name, i) => `<tr><th scope="row">${name}</th><td>${voteName(election.first[i])}</td>${election.runoff ? '<td>' + voteName(election.final[i]) + '</td>' : ''}</tr>`).join('')}</tbody>
      </table></div></section>`;
  }

  function renderSuccession() {
    const election = world.firstElection;
    return yearHeading('Die erste Kaiserwahl', '30 von 60 Jahren · Die zweite Generation übernimmt', action('Zweite Generation beginnen', 'continue-generation', true))
      + electionBody(election, election.totals)
      + `<section class="panel"><h2>Die Söhne führen die Häuser weiter</h2>
        <p>Alle Einwohner, Vorräte, Gebäude, Schulden und die Zufriedenheit bleiben erhalten. Die erste Wahl ist entschieden; ihr Ergebnis und ihre Punkte bleiben gespeichert.</p>
        <p>${houses(election.winners).join(' und ')} ${houses(election.winners).length === 1 ? 'stellt das Kaiserhaus' : 'teilen sich die Kaiserwürde'}. Von Jahr 31 bis 60 kommen kaiserliche Einnahmen, Hofstaatkosten und besondere Reichsereignisse hinzu. Nach Jahr 60 wird erneut gewählt.</p>
        ${houses(election.winners).length > 1 ? '<p class="notice small">Jedes Kaiserhaus erhält die vollen Einnahmen und trägt seinen eigenen Hofstaat.</p>' : ''}
      </section>`;
  }

  function renderElection() {
    const election = engine.election();
    const first = world.firstElection;
    const isDynasty = campaignYears() > electionInterval && first;
    const totals = world.player.map(player => player.totalRating);
    let succession = '';
    if (isDynasty) {
      const retained = election.winners & first.winners;
      const newcomers = election.winners & ~first.winners;
      if (election.winners === first.winners) succession = houses(election.winners).length === 1
        ? `Der Sohn aus Haus ${houses(election.winners)[0]} verteidigt die Kaiserkrone.`
        : `Die Söhne aus ${houses(election.winners).join(' und ')} behalten die geteilte Kaiserkrone.`;
      else if (!retained) succession = `Die Kaiserkrone wechselt von ${houses(first.winners).join(' und ')} zu ${houses(election.winners).join(' und ')}.`;
      else if (!newcomers) succession = houses(retained).length === 1
        ? `Der Sohn aus Haus ${houses(retained)[0]} regiert nun allein. ${houses(first.winners & ~election.winners).join(' und ')} ${houses(first.winners & ~election.winners).length === 1 ? 'verliert den Anteil' : 'verlieren ihre Anteile'} an der Kaiserkrone.`
        : `${houses(retained).join(' und ')} behalten die geteilte Kaiserkrone. ${houses(first.winners & ~election.winners).join(' und ')} ${houses(first.winners & ~election.winners).length === 1 ? 'scheidet' : 'scheiden'} aus der Kaiserwürde aus.`;
      else succession = `${houses(retained).join(' und ')} ${houses(retained).length === 1 ? 'behauptet' : 'behaupten'} sich. ${houses(newcomers).join(' und ')} ${houses(newcomers).length === 1 ? 'kommt' : 'kommen'} zur geteilten Kaiserkrone hinzu.`;
    }
    return yearHeading(isDynasty ? 'Die Nachfolgewahl' : 'Die Kaiserwahl', `${campaignYears()} Regierungsjahre abgeschlossen`, ranked?.run ? '' : action('Neue Partie', 'finish', true))
      + (succession ? `<p class="notice">${succession}</p>` : '')
      + electionBody(election, totals, isDynasty ? totals.map((value, index) => value + first.totals[index]) : null)
      + (isDynasty ? `<section class="panel"><h2>Wertung der beiden Generationen</h2>
        <p class="muted small">Die Dynastiewertung zählt die Punkte beider Wahlen zusammen. Die Krone wird mit den Stimmen der Nachfolgewahl vergeben.</p>
        <div class="table-wrap"><table><thead><tr><th scope="col">Haus</th><th scope="col" class="numeric">Wahl nach 30 Jahren</th><th scope="col" class="numeric">Wahl nach 60 Jahren</th><th scope="col" class="numeric">Gesamt</th></tr></thead>
        <tbody>${names.map((name, index) => `<tr><th scope="row">${name}</th><td class="numeric">${first.totals[index]}</td><td class="numeric">${totals[index]}</td><td class="numeric">${format(first.totals[index] + totals[index])}</td></tr>`).join('')}</tbody></table></div>
      </section>` : '');
  }

  const views = {home: renderHome, overview: renderOverview, handoff: renderHandoff,
    orders: renderOrders, report: renderReport, succession: renderSuccession, election: renderElection};

  function render() {
    get('menu-button').hidden = !!ranked?.run || phase === 'home' || phase === 'election';
    get('slots-button').disabled = !!ranked?.run || (phase !== 'home' && phase !== 'overview');
    screen.dataset.phase = phase;
    screen.innerHTML = views[phase]();
  }

  function startSession() {
    world = engine.world();
    humanSeats = world.player.flatMap((player, index) => player.human ? [index] : []);
    preferences = names.map(() => engine.defaultOrder());
    view = 'countries';
    changePhase(afterYearPhase());
  }

  function newGame(humans) {
    const seed = crypto.getRandomValues(new Uint32Array(1))[0];
    engine.newGame(humans, seed);
    startSession();
  }

  function startPlanning() {
    submitted = [];
    if (!humanSeats.length) {
      settle();
      return;
    }
    active = humanSeats[0];
    if (humanSeats.length > 1) changePhase('handoff');
    else takeSeat();
  }

  function collectDraft() {
    const fields = new FormData(get('orders'));
    const request = {...engine.defaultOrder(), ...Object.fromEntries([...fields].map(([field, value]) => [field, Number(value)]))};
    request.sell = request.build > noBuild ? request.build - noBuild : 0;
    if (request.sell) request.build = noBuild;
    return request;
  }

  function hasChanges(request, normalized) {
    return Object.keys(normalized).some(field => request[field] !== normalized[field]);
  }

  function previewOrder() {
    if (ranked?.run) return;
    const form = get('orders');
    if (!form.reportValidity()) return;
    const request = collectDraft();
    const normalized = engine.normalize(active, request);
    const {player, report} = engine.preview(active, normalized);
    openModal('Vorschau', `<p class="muted small">Normale Ernte, vollständiger Handel, keine Zufallsereignisse. Wirtschaftliche Vorschau ohne Aktionen: Aktionsgebühren, Abwehr und gegnerische Schäden sind nicht eingerechnet.</p>
      ${hasChanges(request, normalized) ? '<p class="notice small">Die Vorschau rechnet mit den zulässigen Auftragsmengen.</p>' : ''}
      ${stats([['Ernte', format(report.harvest) + ' Korn'], ['Nahrung · ausgegeben / geplant', format(report.food) + ' / ' + format(report.need) + ' Korn'], ['Versorgung · Normalbedarf', report.coverage + ' %'], ['Taler zum Jahresende', format(player.cash)], ['Korn zum Jahresende', format(player.grain)], ['Einwohneränderung gesamt', signed(report.population)], ['Zufriedenheit', player.happy + ' / 100']])}
      ${populationReport(report, player)}
      ${buildingReport(report)}
      ${financeReport(report, player)}
      <div class="actions">${action('Zur Planung', 'close-dialog')}</div>`);
  }

  function reviewOrder() {
    draft = collectDraft();
    const normalized = engine.normalize(active, draft);
    if (hasChanges(draft, normalized)) {
      const fields = {grain: 'Korn', land: 'Land', loan: 'Kredit / Tilgung', deposit: 'Anlage / Abhebung', build: 'Ausbau', sell: 'Gebäudeverkauf', tax: 'Steuern', ration: 'Versorgung', tactic: 'Taktik', target: 'Ziel'};
      const changes = Object.keys(normalized).filter(field => draft[field] !== normalized[field]).map(field => {
        const value = field === 'build' ? buildings[normalized[field]] || 'Kein Ausbau'
          : field === 'sell' ? buildings[normalized.sell - 1] || 'Kein Verkauf'
          : field === 'tactic' ? tacticName(normalized.tactic)
          : field === 'target' ? names[normalized.target] || 'Kein Ziel' : signed(normalized[field]);
        return fields[field] + ' ' + value;
      });
      draft = normalized;
      render();
      get('orders').querySelector('button[type="submit"]').focus({ preventScroll: true });
      openModal('Aufträge angepasst', `<p>Prüfe die angepassten Werte und bestätige erneut.</p>
        <ul>${changes.map(change => `<li>${change}</li>`).join('')}</ul>
        <div class="actions">${action('Zur Planung', 'close-dialog')}</div>`);
      return;
    }
    approved = normalized;
    openModal('Aufträge abgeben?', `<p>${names[active]} · Regierungsjahr ${world.year}</p>
      ${stats([
        ['Steuern', normalized.tax + ' %'], ['Versorgung', normalized.ration + ' %'],
        ...(actionYear() ? [['Verdeckte Aktion', tacticSummary(normalized)]] : []),
        ['Kornhandel', signed(normalized.grain)], ['Landhandel', signed(normalized.land)],
        ['Kredit / Tilgung', signed(normalized.loan) + ' Taler'], ['Anlage / Abhebung', signed(normalized.deposit) + ' Taler'],
        ['Gebäude', normalized.sell ? `${buildings[normalized.sell - 1]} verkaufen · +${format(engine.saleValue(active, normalized.sell - 1))} Taler`
          : normalized.build < noBuild ? `${buildings[normalized.build]} · ${buildingLand[normalized.build]} Land` : 'Keine Änderung']
      ])}
      ${normalized.build < noBuild ? '<p class="muted small">Der Ausbau belegt sofort Anbaufläche. Er gelingt nur mit genügend Geld und freiem Land nach dem tatsächlich ausgeführten Handel. Der Kredit muss bis dahin innerhalb des Limits liegen; eine Tilgung in diesem Auftrag kann den Ausbau ermöglichen. Seine Wirkung beginnt im Folgejahr.</p>' : ''}
      ${normalized.sell ? `<p class="muted small">Die höchste Stufe wird vor dem Handel verkauft. ${buildingLand[normalized.sell - 1]} Land werden sofort frei; der Erlös steht für die weiteren Aufträge bereit.</p>` : ''}
      <div class="actions">${action('Zur Planung', 'close-dialog')}${action('Verbindlich abgeben', 'submit-order', true)}</div>`);
  }

  function takeSeat() {
    draft = {...engine.defaultOrder(), tax: preferences[active].tax, ration: preferences[active].ration};
    changePhase('orders');
  }

  function submitOrder() {
    submitted[active] = approved;
    preferences[active] = {tax: approved.tax, ration: approved.ration};
    approved = null;
    draft = null;
    modal.close();
    modalContent.replaceChildren();
    const next = humanSeats[humanSeats.indexOf(active) + 1];
    if (next === undefined) settle();
    else {
      active = next;
      changePhase('handoff');
    }
  }

  async function settle() {
    if (ranked?.run) {
      await ranked.send({ type: 'year', order: { ...submitted[0], ruleVersion: 8 } });
      return;
    }
    const orders = world.player.map((player, index) => player.human ? submitted[index] : engine.aiOrder(index));
    reports = engine.settle(orders);
    world = engine.world();
    reportPage = 0;
    changePhase('report');
  }

  function nextReport() {
    if (reportPage + 1 < (humanSeats.length || names.length)) {
      reportPage++;
      changePhase('report');
    } else {
      view = 'countries';
      changePhase(afterYearPhase());
    }
  }

  function openModal(title, content) {
    modalContent.innerHTML = `<h2 id="dialog-title" tabindex="-1">${title}</h2>${content}`;
    if (!modal.open) modal.showModal();
    get('dialog-title').focus();
  }

  function slotKey(index) {
    return `kaiser-iii-web-save-${index}`;
  }

  function readSlot(index) {
    try {
      const value = JSON.parse(localStorage.getItem(slotKey(index)));
      if (!value || !Number.isInteger(value.year) || value.year < 1 || value.year > (value.campaignYears || years) + 1
          || (value.campaignYears !== undefined && ![electionInterval, years].includes(value.campaignYears))
          || !Number.isInteger(value.humans) || value.humans < 0 || value.humans > 4 || typeof value.data !== 'string') return null;
      return value;
    } catch {
      return null;
    }
  }

  function showSlots(message = '') {
    if (ranked?.run) return;
    const slots = [1, 2, 3].map(index => {
      const saved = readSlot(index);
      const description = saved ? `Jahr ${saved.year} · Generation ${saved.year <= electionInterval || saved.campaignYears === electionInterval ? 1 : 2} · ${saved.humans ? saved.humans + ' menschliche Spieler' : 'Beobachtung'}` : 'Frei';
      return `<div class="save-slot">
        <div class="slot-title"><strong>Platz ${index}</strong><small>${description}</small></div>
        ${phase === 'overview' ? action('Speichern', 'save', false, `data-value="${index}" aria-label="Auf Platz ${index} speichern"`) : ''}
        ${action('Laden', 'load', false, `data-value="${index}" aria-label="Platz ${index} laden"${saved ? '' : ' disabled'}`)}
      </div>`;
    }).join('');
    openModal('Spielstände', `<p class="muted small">Drei Speicherplätze in diesem Browser. Speichern ist am Jahresanfang möglich.</p>
      ${message ? `<p class="notice" role="status">${message}</p>` : ''}${slots}<div class="actions">${action('Schließen', 'close-dialog')}</div>`);
  }

  function saveSlot(index) {
    if (ranked?.run) return;
    if (readSlot(index) && !confirm(`Platz ${index} überschreiben?`)) return;
    try {
      localStorage.setItem(slotKey(index), JSON.stringify({year: world.year, campaignYears: campaignYears(), humans: humanSeats.length, data: engine.save()}));
      showSlots(`Auf Platz ${index} gespeichert.`);
    } catch {
      showSlots('Der Browser hat das Speichern abgelehnt.');
    }
  }

  function loadSlot(index) {
    if (ranked?.run) return;
    const saved = readSlot(index);
    if (!saved) return;
    if (phase === 'overview' && !confirm('Die laufende Partie durch den Spielstand ersetzen?')) return;
    if (!engine.load(saved.data)) {
      showSlots('Dieser Spielstand ist beschädigt oder stammt aus einer anderen Version.');
      return;
    }
    modal.close();
    startSession();
  }

  const actions = {
    observe: () => newGame(0),
    begin: startPlanning,
    'take-seat': takeSeat,
    finance: openFinance,
    tactics: openTactics,
    preview: previewOrder,
    'inspect-stock': () => openModal('Zu Jahresbeginn', holdings(world.player[active]) + `<div class="actions">${action('Schließen', 'close-dialog')}</div>`),
    'inspect-buildings': who => openModal('Gebäude und Landbedarf', buildingPanel(who === undefined ? active : Number(who)) + `<div class="actions">${action('Schließen', 'close-dialog')}</div>`),
    'submit-order': submitOrder,
    'report-next': nextReport,
    'continue-generation': () => { if (phase === 'succession' && afterYearPhase() === 'succession') changePhase('overview'); },
    'inspect-market': () => openModal('Markt', marketPanel() + `<div class="actions">${action('Schließen', 'close-dialog')}</div>`),
    'inspect-council': () => openModal('Reich und Kurfürsten', dynastyPanel() + councilPanel() + `<div class="actions">${action('Schließen', 'close-dialog')}</div>`),
    'close-dialog': () => modal.close(),
    slots: () => showSlots(),
    save: index => saveSlot(Number(index)),
    load: index => loadSlot(Number(index)),
    help: () => get('help').showModal(),
    menu: () => {
      if (confirm('Zum Hauptmenü zurückkehren? Ungespeicherter Fortschritt geht verloren.')) changePhase('home');
    },
    finish: () => changePhase('home'),
    view: next => {
      view = next;
      for (const button of screen.querySelectorAll('[data-action="view"]')) button.setAttribute('aria-pressed', String(button.dataset.value === view));
      get('overview-content').innerHTML = overviewContent();
    }
  };

  document.addEventListener('click', event => {
    const button = event.target.closest('button[data-action]');
    if (button && !button.disabled && !ranked?.locked) actions[button.dataset.action](button.dataset.value);
  });
  screen.addEventListener('submit', event => {
    event.preventDefault();
    if (ranked?.locked) return;
    if (event.target.id === 'new-game') newGame(Number(new FormData(event.target).get('humans')));
    if (event.target.id === 'orders') reviewOrder();
  });
  screen.addEventListener('change', event => {
    if (event.target.matches('#orders select[name="build"]')) get('build-hint').textContent = buildHint(Number(event.target.value));
  });
  modalContent.addEventListener('submit', event => {
    event.preventDefault();
    if (!ranked?.locked && event.target.id === 'finance-orders') applyFinance();
    if (!ranked?.locked && event.target.id === 'tactic-orders') applyTactic();
  });

  function serverReports(run) {
    let legacy = Number.isInteger(run.ruleVersion) && run.ruleVersion < 5;
    try {
      const header = atob(run.state.snapshot).slice(0, 5);
      legacy ||= header.startsWith('K3SV') && header.charCodeAt(4) >= 1 && header.charCodeAt(4) < 5;
    } catch { /* Older responses can also be identified by their rule version. */ }
    return run.state.reports.map(report => ({
      ...report,
      ...(legacy && report.built === 4 ? { built: noBuild } : {}),
      ...(legacy && report.sold === 4 ? { sold: noBuild } : {}),
      ...(Array.isArray(report.forcedBuildings) && report.forcedBuildings.length === 4
        ? { forcedBuildings: [...report.forcedBuildings, 0, 0, 0] } : {})
    }));
  }

  async function initialize() {
    try {
      engine = await KaiserEngine.create();
      render();
      if (typeof OnekoGameRun === 'undefined') return;
      ranked = OnekoGameRun.mount({
        game: 'kaiser-iii', ruleVersion: 8, host: get('ranked-controls'),
        description: 'Rangliste · 60 Jahre und zwei Generationen mit Adlerfels gegen drei Computerfürsten. Die Wahlpunkte nach Jahr 30 und 60 zählen zusammen, bis zu 1.000 Punkte.',
        onStart() {
          freeBackup = { snapshot: engine.save(), phase, view, world, humanSeats, preferences,
            submitted, draft, approved, active, reports, reportPage };
          modal.close();
        },
        onState(run) {
          if (!engine.load(run.state.snapshot)) throw new Error('Der Serverstand konnte nicht geladen werden.');
          world = engine.world();
          humanSeats = [0];
          preferences = names.map(() => engine.defaultOrder());
          reports = serverReports(run);
          reportPage = 0;
          active = 0;
          submitted = [];
          approved = null;
          draft = null;
          view = 'countries';
          changePhase(reports.length ? 'report' : afterYearPhase());
        },
        onFree() {
          if (freeBackup) {
            engine.load(freeBackup.snapshot);
            ({ phase, view, world, humanSeats, preferences, submitted, draft, approved, active, reports, reportPage } = freeBackup);
            freeBackup = null;
          } else phase = 'home';
          render();
        },
        onBusy(value) { screen.inert = value; if (value) modal.close(); }
      });
    } catch {
      screen.innerHTML = '<section class="panel"><h1>Kaiser III</h1><p role="alert">Der Regelkern konnte nicht geladen werden. Prüfe, ob alle Dateien der Browserfassung im selben Ordner liegen und dein Browser WebAssembly unterstützt.</p></section>';
    }
  }

  initialize();
})();
