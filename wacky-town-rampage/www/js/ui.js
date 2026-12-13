// Menus and HUD: felt-and-stitches DOM screens on top of the 3D view.
import { UPGRADES, MAX_LVL, bank, levels, price, buy, describe, tunedSpec, fmtPts } from './garage.js';
import { ABILITIES, MPH } from './vehicles.js';
import { feltSwatchURL } from './fabric.js';
import { CARS, PLAYER_CARS } from './vehicles.js';
import { COURSES } from './modes.js';
import { TIERS } from './tiers.js';
import { $, store, fmtTime, clamp } from './util.js';

export const CAR_COLORS = {
  jumper: ['#3fb8af', '#f2c14e', '#e84a5f', '#7fc8f0', '#c3aed6'],
  zippy: ['#e84a5f', '#3d7fd9', '#2a2d43', '#90be6d', '#ff8a3d'],
  sundae: ['#f7a1c4', '#a8e6cf', '#fff3dc', '#7fc8f0', '#ffd166'],
  hotdog: ['#f2a541', '#e84a5f', '#8a5a3c', '#90be6d', '#6a4c93']
};

// Is this some app's built-in browser (Messenger, Instagram, an Android web view)? Returns what to tell the player.
function inAppBrowser() {
  const ua = navigator.userAgent || '';
  const apps = [[/Orca-Android|Messenger/, 'Messenger'], [/Instagram/, 'Instagram'], [/FBAN|FBAV|FB_IAB|FB4A|FBIOS/, 'Facebook'],
    [/Snapchat/, 'Snapchat'], [/ Line\//, 'LINE'], [/musical_ly|BytedanceWebview|TikTok/, 'TikTok'], [/LinkedInApp/, 'LinkedIn'], [/Pinterest/, 'Pinterest']];
  const hit = apps.find(([re]) => re.test(ua));
  if (!hit && !/; wv\)/.test(ua)) return null;
  const ios = /iPhone|iPad|iPod/.test(ua);
  const who = hit ? `${hit[1]}'s built-in browser` : "This app's built-in browser";
  return {
    browser: ios ? 'Safari' : 'Chrome',
    tip: ios ? `${who} can't go full screen. For the best ride, open this page in Safari.` : `${who} can't go full screen. Tap \u22ee and pick Open in Chrome.`
  };
}

// "Load 3.4 s to the title (interface 0.3, fabrics 0.4, town 1.3, game 0.2, shaders 0.9, first frame 0.1);
// earlier starts 5.1, 3.3 s": each step's own time, then the starts before this one, newest first.
function loadText(L) {
  const s = (ms) => (ms / 1000).toFixed(1);
  const parts = L.steps.map(([name, t], i) => `${name} ${s(t - (i ? L.steps[i - 1][1] : 0))}`);
  return `Load ${s(L.ms)} s to the title (${parts.join(', ')})` + (L.earlier.length ? `; earlier starts ${L.earlier.map(s).join(', ')} s` : '; first start of this install');
}

export class UI {
  constructor(game) {
    this.g = game;
    this.cur = null; this.stack = [];
    const felts = { red: '#e84a5f', blue: '#3d7fd9', yellow: '#f2c14e', green: '#2a9d8f', cream: '#fff3dc', ink: '#2a2d43', sky: '#7fc8f0' };
    for (const [k, c] of Object.entries(felts)) document.documentElement.style.setProperty(`--felt-${k}`, `url(${feltSwatchURL(c, 128)})`);
    document.querySelectorAll('[data-go]').forEach((b) => b.addEventListener('click', () => { this.g.sfx.init(); this.g.sfx.click(); this.g.go(b.dataset.go); }));
    document.querySelectorAll('[data-act]').forEach((b) => b.addEventListener('click', () => { this.g.sfx.click(); this.g.act(b.dataset.act); }));
    $('carPrev').addEventListener('click', () => { this.g.sfx.click(); this.g.cycleCar(-1); });
    $('carNext').addEventListener('click', () => { this.g.sfx.click(); this.g.cycleCar(1); });
    $('carGo').addEventListener('click', () => { this.g.sfx.init(); this.g.sfx.click(); this.g.launch(); });
    // garage tabs: the car (stats, special, colours) and its upgrades
    this.gTab = 'car';
    document.querySelectorAll('#gTabs b').forEach((b) => b.addEventListener('click', () => { this.g.sfx.click(); this.gTab = b.dataset.tab; this.garageTab(); }));
    // course tabs: the town's courses or the stunt park's tracks
    this.cTab = store.get('courseTab', 'town');
    document.querySelectorAll('#cTabs b').forEach((b) => b.addEventListener('click', () => { this.g.sfx.click(); this.cTab = b.dataset.tab; store.set('courseTab', this.cTab); this.courses(this.cKind); }));
    $('bPause').addEventListener('click', () => this.g.act('pause'));
    $('bCam').addEventListener('click', () => this.g.act('camera'));
    // settings segments
    document.querySelectorAll('.seg').forEach((seg) => {
      seg.querySelectorAll('b').forEach((b) => b.addEventListener('click', () => {
        const key = seg.dataset.key; let v = b.dataset.v;
        if (v === 'true') v = true; else if (v === 'false') v = false;
        this.g.sfx.click();
        this.g.setSetting(key, v);
        this.syncSettings();
      }));
    });
    // the bench: five quick taps on the version label in Settings
    $('ver').addEventListener('click', () => {
      const now = performance.now();
      this.verTaps = now - (this.verT || 0) < 900 ? (this.verTaps || 0) + 1 : 1;
      this.verT = now;
      if (this.verTaps >= 5) { this.verTaps = 0; this.g.sfx.click(); this.openBench(); }
    });
    $('benchShort').addEventListener('click', () => { this.g.sfx.click(); this.g.bench.start('short'); });
    $('benchLong').addEventListener('click', () => { this.g.sfx.click(); this.g.bench.start('long'); });
    $('benchPerf').addEventListener('click', () => { this.g.sfx.click(); this.g.overlay.set(!this.g.overlay.on); this.openBench(); });
    $('benchBack').addEventListener('click', () => { this.g.sfx.click(); this.show('settings'); });
    $('benchCopy').addEventListener('click', () => { this.g.sfx.click(); if (this.g.bench.last) this.copyText(JSON.stringify(this.g.bench.last, null, 1), () => this.toast('Results copied.', 2000)); });
    $('benchDone').addEventListener('click', () => { this.g.sfx.click(); this.show('title'); });
    this.lastHud = 0; this.popN = 0;
    this.touch = matchMedia('(pointer: coarse)').matches || 'ontouchstart' in window;
    // full screen, in browsers only: the Android app already hides the system bars. Browsers allow it only from a
    // tap, so on touch screens any button tap asks for it (not in apps' built-in browsers, which refuse it); the
    // corner and HUD buttons and the F key switch it.
    const d = document, cap = window.Capacitor;
    const native = !!(cap && cap.isNativePlatform && cap.isNativePlatform());
    this.canFull = !native && !!(d.fullscreenEnabled || d.webkitFullscreenEnabled);
    this.fsBtns = [$('bFull'), $('bFull2')];
    for (const b of this.fsBtns) {
      b.hidden = native;
      b.addEventListener('click', () => { this.g.sfx.click(); this.full(!this.isFull(), true); });
    }
    if (!native) {
      d.addEventListener('click', (e) => { const b = e.target.closest && e.target.closest('button'); if (this.touch && !this.inApp && b && !this.fsBtns.includes(b)) this.full(true, false); }, true);
      addEventListener('keydown', (e) => { if (e.code === 'KeyF' && !e.repeat) this.full(!this.isFull(), true); });
      const sync = () => { for (const b of this.fsBtns) b.classList.toggle('on', this.isFull()); };
      d.addEventListener('fullscreenchange', sync); d.addEventListener('webkitfullscreenchange', sync);
    }
    // Links tapped in Messenger, Instagram and the like open in that app's own browser, which can't go full screen.
    this.inApp = native ? null : inAppBrowser();
    if (this.inApp) {
      $('appTipText').textContent = this.inApp.tip;
      $('appTip').hidden = false; $('footNote').hidden = true;
      $('appTipCopy').addEventListener('click', () => this.copyLink());
    }
  }

  isFull() { return !!(document.fullscreenElement || document.webkitFullscreenElement); }
  // asked: the player pressed a full-screen control, so always say when it did not work (otherwise say it once)
  full(on, asked) {
    if (on === this.isFull()) return;
    const fail = (why) => {
      if (!asked && this._fsSaid) return;
      this._fsSaid = true;
      this.toast(this.inApp ? this.inApp.tip : this.canFull ? `This browser blocked full screen${why ? ` (${why})` : ''}.` : "Full screen isn't allowed in this view.", 5000);
    };
    if (!this.canFull) { if (on && asked) fail(); return; }
    const d = document, el = d.documentElement;
    try {
      const p = on ? (el.requestFullscreen ? el.requestFullscreen({ navigationUI: 'hide' }) : el.webkitRequestFullscreen())
        : (d.exitFullscreen ? d.exitFullscreen() : d.webkitExitFullscreen());
      if (p && p.then) p.then(() => { if (on) this.lockLandscape(); }, (e) => { if (on) fail(e && (e.message || e.name)); });
    } catch (e) { if (on) fail(e && (e.message || e.name)); }
  }
  // copy the page address so it can be pasted into the phone's real browser
  copyLink() {
    this.g.sfx.click();
    const url = location.origin + location.pathname;
    this.copyText(url, () => this.toast(`Link copied. Paste it into ${this.inApp.browser}${this.inApp.browser === 'Chrome' ? ' to play full screen' : ''}.`, 4500));
  }
  copyText(text, done) {
    const fallback = () => {
      const t = document.createElement('textarea');
      t.value = text; t.setAttribute('readonly', '');
      t.style.cssText = 'position:fixed;left:0;top:0;opacity:0;user-select:text;-webkit-user-select:text;';
      document.body.appendChild(t); t.select();
      let ok = false;
      try { ok = document.execCommand('copy'); } catch (e) { /* copying not allowed */ }
      t.remove();
      if (ok) done(); else this.toast(text.length > 300 ? "Couldn't copy here: take a screenshot instead." : text, 9000);
    };
    if (navigator.clipboard && navigator.clipboard.writeText) navigator.clipboard.writeText(text).then(done, fallback);
    else fallback();
  }
  lockLandscape() {
    try { const o = screen.orientation, q = o && o.lock && o.lock('landscape'); if (q && q.catch) q.catch(() => {}); } catch (e) { /* not supported */ }
  }

  show(id) {
    for (const el of document.querySelectorAll('.screen')) el.classList.toggle('show', el.id === id);
    this.cur = id;
  }
  hud(on) {
    $('hud').classList.toggle('hidden', !on);
    $('touch').classList.toggle('hidden', !(on && this.touch));
  }
  loading(p, msg) { $('loadFill').style.width = `${Math.round(p * 100)}%`; if (msg) $('loadMsg').textContent = msg; }

  syncSettings() {
    const s = this.g.settings;
    document.querySelectorAll('.seg').forEach((seg) => {
      const v = String(s[seg.dataset.key]);
      seg.querySelectorAll('b').forEach((b) => b.classList.toggle('on', b.dataset.v === v));
    });
    const G = this.g.gfx, T = TIERS[G.quality];
    const notes = { high: 'High: soft shadows, glow and tilt-shift blur.', medium: 'Medium: crisp and smooth, without the glow and blur.', low: 'Low: smoother on older phones.' };
    const edges = !G.aa && !T.composer ? ' Smoother edges after a restart.' : '';
    $('qualNote').textContent = (s.quality === 'auto' ? `Auto picked ${T.name.toUpperCase()} for this device.` : notes[s.quality] || '') + edges;
    $('spdU').textContent = s.units === 'kmh' ? 'KM/H' : 'MPH';
  }

  // ---- version label and the bench
  // a numbered release is stamped "1.2 abc1234" (see the Release workflow), a test build from any push just
  // "abc1234", and the web game keeps "dev"
  setVersion(build) {
    const rel = /^(\d+(?:\.\d+){0,2}) (\w+)$/.exec(build || '');
    $('ver').textContent = rel ? `Version ${rel[1]} \u00b7 build ${rel[2]}` : build && build !== 'dev' ? `Test build ${build}` : 'Web version';
  }
  device() {
    const G = this.g.gfx;
    return `${this.g.gpu || 'GPU name hidden'} \u00b7 ${TIERS[G.quality].name} \u00b7 pixel ratio ${G.dpr.toFixed(2)} \u00b7 ${innerWidth}x${innerHeight} at ${+(window.devicePixelRatio || 1).toFixed(3)} \u00b7 build ${this.g.build}`;
  }
  openBench() {
    $('benchPerf').textContent = `Perf overlay: ${this.g.overlay.on ? 'On' : 'Off'}`;
    $('benchDev').textContent = this.device();
    this.show('benchMenu');
  }
  benchTag(text) { const el = $('benchTag'); el.hidden = !text; if (text) el.textContent = text; }
  benchResult(r) {
    $('benchResTitle').textContent = r.bench === 'long' ? 'Long run results' : 'Bench drive results';
    $('benchResDev').textContent = `${r.gpu || 'GPU name hidden'} \u00b7 ${TIERS[r.tier] ? TIERS[r.tier].name : r.tier}${r.tierEnd !== r.tier ? ` to ${TIERS[r.tierEnd] ? TIERS[r.tierEnd].name : r.tierEnd}` : ''} (${r.setting}) \u00b7 ${r.screen} \u00b7 screen ${r.screenHz} Hz, cap ${r.cap || 'off'} \u00b7 build ${r.build}`;
    const cell = (v, max) => `<td class="${max == null ? '' : v > max ? 'over' : 'ok'}">${v.toFixed(1)}</td>`;
    const row = (w, cls = '') => `<tr class="${cls}"><td>${w.name}</td>${cell(w.median, 17.2)}${cell(w.p95, null)}${cell(w.p99, 25)}<td class="${w.hitches ? 'over' : 'ok'}">${w.hitches}</td><td>${w.dpr.toFixed(2)}</td><td>${w.fps.toFixed(1)}</td><td>${(w.cpu || 0).toFixed(1)}</td></tr>`;
    const nm = (t) => (TIERS[t] ? TIERS[t].name : t);
    const changes = r.tierChanges.length ? r.tierChanges.map((c) => `${nm(c.from)} to ${nm(c.to)} (${c.at}, ${c.seconds} s)`).join('; ') : 'none';
    $('benchResBody').innerHTML = `<table><tr><th></th><th>Median ms</th><th>95% ms</th><th>99% ms</th><th>Hitches</th><th>Pixel ratio</th><th>FPS</th><th>CPU ms</th></tr>` +
      r.windows.map((w) => row(w)).join('') + row(r.all, 'all') + '</table>' +
      `<p>Targets: median 16.7 ms, 99% 25 ms, no hitches over 50 ms. Level changes: ${changes}. ${r.laps} laps.</p>` +
      `<p>CPU ms is the game's own work in a frame (median). If frames are slower than the target and CPU ms is close to the median, the processor holds it back; if it is well under, the graphics card does.</p>` +
      (r.load ? `<p>${loadText(r.load)}</p>` : '');
    this.show('benchRes');
  }

  // ---- course list
  courses(kind) {
    this.cKind = kind;
    $('courseTitle').textContent = kind === 'race' ? 'Checkpoint Race' : 'Beat the Clock';
    document.querySelectorAll('#cTabs b').forEach((b) => b.classList.toggle('on', b.dataset.tab === this.cTab));
    const list = $('courseList'); list.innerHTML = ''; list.scrollTop = 0;
    list.classList.toggle('many', this.cTab === 'stunt'); // the Stunt Park has more courses than fit: they wrap, and the list scrolls
    COURSES.filter((c) => !!c.stunt === (this.cTab === 'stunt')).forEach((c) => {
      const best = store.get(`best.${c.id}.${kind}`, null);
      const won = store.get(`win.${c.id}`, false);
      const el = document.createElement('button');
      el.className = 'card stitch';
      el.innerHTML = `<h3>${c.name}</h3><p>${c.blurb}</p><div class="meta">${c.stunt ? c.gates : c.cps.length} checkpoints${kind === 'clock' ? ` &middot; ${c.clock}s on the clock` : ''}</div>` +
        `<div class="medal">${best != null ? `Best ${fmtTime(best)}` : 'Not driven yet'}${kind === 'race' && won ? ' &middot; Won!' : ''}</div>`;
      el.addEventListener('click', () => { this.g.sfx.init(); this.g.sfx.click(); this.g.pickCourse(c); });
      list.appendChild(el);
    });
  }

  // ---- garage
  garage(type, color) {
    const base = CARS[type], s = tunedSpec(type), A = ABILITIES[base.ability];
    this.gType = type;
    $('carName').textContent = base.name;
    $('carIdx').textContent = `${PLAYER_CARS.indexOf(type) + 1} / ${PLAYER_CARS.length}`;
    $('carBlurb').textContent = base.blurb;
    $('carSpecial').innerHTML = A ? `<b>Special: ${A.name}.</b> ${A.blurb} (${this.touch ? 'the yellow button' : 'Q'}: use it any time, and half full does half as much)` : '';
    const mph = Math.round(s.top * MPH);
    const stats = [[`Speed <small>${mph} mph</small>`, (mph - 100) / 80], ['Pickup', s.accel / 26], ['Handling', (s.grip * 0.55 + s.steer * 0.2) / 1.75], ['Heft', s.mass / 2.3]];
    $('carStats').innerHTML = stats.map(([k, v]) => `<div class="stat"><span>${k}</span><div class="meter"><i style="width:${Math.round(clamp(v, 0.12, 1) * 100)}%"></i></div></div>`).join('');
    const cols = $('carColors'); cols.innerHTML = '';
    CAR_COLORS[type].forEach((c) => {
      const b = document.createElement('b');
      b.style.background = `url(${feltSwatchURL(c, 64)}) center/64px, ${c}`;
      b.classList.toggle('on', c.toLowerCase() === color.toLowerCase());
      b.addEventListener('click', () => { this.g.sfx.click(); this.g.pickColor(c); });
      cols.appendChild(b);
    });
    this.upgrades(type);
    this.garageTab();
  }
  garageTab() {
    document.querySelectorAll('#gTabs b').forEach((b) => b.classList.toggle('on', b.dataset.tab === this.gTab));
    $('tabCar').hidden = this.gTab !== 'car';
    $('tabUpg').hidden = this.gTab !== 'upg';
  }
  // the upgrade list: level pips, what the next level does, and a buy button with its price
  upgrades(type) {
    const L = levels(type), have = bank();
    $('bankAmt').textContent = fmtPts(have);
    let any = false;
    $('upgList').innerHTML = UPGRADES.map((u) => {
      const cost = price(L[u.id]), can = cost != null && have >= cost;
      any = any || can;
      const pips = Array.from({ length: MAX_LVL }, (_, k) => `<i class="${k < L[u.id] ? 'on' : ''}"></i>`).join('');
      const what = u.id === 'special' && ABILITIES[CARS[type].ability] ? ABILITIES[CARS[type].ability].name : u.what;
      return `<div class="upg"><div><span class="nm">${u.name}</span><span class="pips">${pips}</span></div>` +
        `<div class="val">${what}: ${describe(type, u.id, L)}</div>` +
        `<button data-up="${u.id}" ${can ? '' : 'disabled'}>${cost == null ? 'Maxed' : `${fmtPts(cost)} pts`}</button></div>`;
    }).join('');
    $('upgDot').hidden = !any;
    $('upgList').querySelectorAll('button[data-up]').forEach((b) => b.addEventListener('click', () => {
      if (buy(type, b.dataset.up)) { this.g.sfx.coin(); this.garage(type, this.g.carColor(type)); }
      else this.g.sfx.click();
    }));
  }

  // ---- in-game messages
  big(text, kind = '') {
    const el = $('big');
    el.className = ''; void el.offsetWidth;
    el.textContent = text; el.className = `on ${kind}`;
  }
  popup(text, color = '#ffd23f') {
    const box = $('popups');
    const d = document.createElement('div');
    d.textContent = text; d.style.color = color;
    box.appendChild(d);
    while (box.children.length > 4) box.firstChild.remove();
    setTimeout(() => d.remove(), 1500);
  }
  toast(text, ms = 3200) {
    const el = $('toast'); el.textContent = text; el.classList.add('on');
    clearTimeout(this._tt); this._tt = setTimeout(() => el.classList.remove('on'), ms);
  }

  // ---- HUD numbers (DOM writes throttled)
  updateHud(now, data, speed, cops) {
    const units = this.g.settings.units;
    const sp = Math.round(Math.abs(speed) * (units === 'kmh' ? 3.6 : 2.237));
    if (this._sp !== sp) { $('spd').textContent = sp; this._sp = sp; }
    if (now - this.lastHud < 100) return;
    this.lastHud = now;
    let html = '';
    if (!data) html = '';
    else if (data.kind === 'joyride') {
      html = `<div><span class="k">Score</span><span class="v">${data.score}${data.combo > 1.01 ? ` <small class="red">x${data.combo.toFixed(1)}</small>` : ''}</span></div>` +
        `<div><span class="k">Buttons</span><span class="v">${data.buttons}<small>/${data.of}</small></span></div>` +
        `<div><span class="k">Best</span><span class="v"><small>${data.best}</small></span></div>`;
    } else {
      const t = data.kind === 'clock' ? fmtTime(data.left) : fmtTime(data.t);
      html = (data.kind === 'race' ? `<div><span class="k">Place</span><span class="v red">${data.pos}<small>/${data.of}</small></span></div>` : '') +
        `<div><span class="k">Checkpoint</span><span class="v">${data.cp}<small>/${data.cps}</small></span></div>` +
        `<div><span class="k">${data.kind === 'clock' ? 'Time left' : 'Time'}</span><span class="v ${data.kind === 'clock' && data.left < 10 ? 'red' : ''}">${t}</span></div>`;
    }
    if (html !== this._hh) { $('hudTL').innerHTML = html; this._hh = html; }
    $('hudTL').style.display = html ? '' : 'none';
    const heat = data && data.kind === 'joyride' ? data.heat : 0;
    const hs = cops && cops.chasing ? '&#9733;'.repeat(Math.max(1, cops.peak)) : '';
    if (hs !== this._heat) { $('heat').innerHTML = hs ? `<span style="color:#e84a5f">FUZZ</span> ${hs}` : ''; this._heat = hs; }
    const bp = cops ? cops.bustProgress : 0;
    $('bust').classList.toggle('on', bp > 0.05);
    $('bustFill').style.width = `${Math.round(bp * 100)}%`;
    this.abilityHud();
    this.damageHud();
  }
  // how much stuffing is left: shown once the car has taken a knock, until it fluffs back up
  damageHud() {
    const P = this.g.player, el = $('dmgBar'), d = P ? P.dmg : 0, show = d > 0.02 && !(P && P.wreckT > 0);
    if (el.hidden === show) el.hidden = !show;
    if (!show) return;
    const left = Math.round((1 - d) * 100);
    if (left === this._dmgL) return;
    this._dmgL = left;
    $('dmgFill').style.width = `${left}%`;
    el.classList.toggle('mid', left <= 60 && left > 30); el.classList.toggle('low', left <= 30);
  }
  abilityHud() {
    const P = this.g.player, A = P && P.abil, el = $('abil'), pad = $('abilPad');
    el.hidden = !A; pad.hidden = !A;
    if (!A) return;
    const def = ABILITIES[A.kind], live = A.active > 0, ready = !live && A.charge >= 1;
    const name = (this.touch ? '' : 'Q \u00b7 ') + def.short;
    if (this._abName !== name) { $('abilName').textContent = name; $('abilTouch').textContent = def.short; this._abName = name; }
    const c = live ? 1 : A.charge;
    $('abilFill').style.width = `${Math.round(c * 100)}%`;
    el.classList.toggle('ready', ready); el.classList.toggle('live', live);
    pad.style.setProperty('--c', c.toFixed(3));
    pad.classList.toggle('ready', ready); pad.classList.toggle('live', live);
  }

  results(r) {
    $('resTitle').textContent = r.title;
    $('resSub').textContent = r.sub;
    let html = `<div class="bigt">${r.time}</div>`;
    if (r.left) html += `<div>${r.left} to spare</div>`;
    html += `<div class="${r.isBest ? 'best' : ''}">${r.isBest ? 'New best time!' : `Best: ${r.best}`}</div>`;
    if (r.rows) html += '<table>' + r.rows.map((x) => `<tr class="${x.me ? 'me' : ''}"><td>${x.pos}.</td><td>${x.name}</td><td>${x.time}</td></tr>`).join('') + '</table>';
    if (r.earned) html += `<div class="earned">+${fmtPts(r.earned)} points for upgrades${r.bonus ? ` (with a ${fmtPts(r.bonus)} first-win bonus)` : ''}</div>`;
    $('resBody').innerHTML = html;
    this.show('results');
  }
}
