// The bench drive (?bench=1, or five taps on the version label in Settings): the AI driver takes the
// Puddle Jumper round a fixed loop (Bobbin Heights, over the middle bridge, Patchwork Row, back over the
// east bridge through Cotton Hollow, past the park) for 60 s by day and 60 s by night, and measures every
// frame. The long run (?bench=long) drives the same loop by day for 20 minutes and reports each 5-minute
// window, to show how the phone holds up once it warms up. Nothing is saved while it runs.
import { Driver } from './nav.js';
import { LX } from './town.js';
import { percentile } from './perf.js';
import { store } from './util.js';

// the loop, in junction units: (i, j) is the junction at x = LX(i), z = LX(j); halves are mid-block
const ROUTE = [[3.5, 5], [5.5, 5], [5, 6.5], [5.5, 8], [8, 7.5], [8, 6.5], [8, 4.5], [7.5, 2], [5.5, 2], [3.5, 3], [3, 5]];
const START = { x: -30, z: 3, h: Math.PI / 2, wp: 1 };   // where Joyride starts, on the way to ROUTE[1]

class Autopilot {
  constructor(game) {
    this.g = game;
    this.driver = new Driver(game.player, game.nav, { skill: 0.95 });
    this.i = START.wp; this.laps = 0; this.dist = 0;
    this.aim();
  }
  aim() {
    const [a, b] = ROUTE[this.i];
    this.tx = LX(a); this.tz = LX(b);
    this.driver.setField(this.g.nav.field(this.tx, this.tz));
  }
  update(dt, obstacles) {
    const c = this.g.player;
    if (!c) return;
    if (Math.hypot(c.pos.x - this.tx, c.pos.z - this.tz) < 16) {
      this.i = (this.i + 1) % ROUTE.length;
      if (this.i === START.wp) this.laps++;
      this.aim();
    }
    if (this.driver.hopeless) this.driver.unstick();
    this.driver.update(dt, obstacles);
    this.dist += Math.abs(c.speed) * dt;
  }
}

// one measured stretch: frame intervals, pixel ratios, and the game's own main-thread time per frame (update and
// render calls: near the frame interval, the processor is the limit; far under it, the graphics card)
class Window {
  constructor(name, sec, tod) { this.name = name; this.sec = sec; this.tod = tod; this.ms = []; this.cpu = []; this.dprSum = 0; this.t = 0; }
  add(ms, dpr, cpu) { this.ms.push(ms); this.dprSum += dpr; if (cpu != null) this.cpu.push(cpu); }
  result() {
    const a = this.ms.slice().sort((x, y) => x - y), n = a.length, c = this.cpu.slice().sort((x, y) => x - y);
    let sum = 0; for (const v of a) sum += v;
    const r2 = (v) => Math.round(v * 100) / 100;
    return {
      name: this.name, tod: this.tod, frames: n, seconds: r2(sum / 1000),
      fps: r2(n ? n / (sum / 1000) : 0), median: r2(percentile(a, 0.5)), p95: r2(percentile(a, 0.95)), p99: r2(percentile(a, 0.99)),
      worst: r2(n ? a[n - 1] : 0), hitches: a.filter((v) => v > 50).length, dpr: r2(n ? this.dprSum / n : 0),
      cpu: r2(percentile(c, 0.5)), cpu95: r2(percentile(c, 0.95))
    };
  }
}

export class Bench {
  constructor(game) { this.g = game; this.running = false; this.last = null; }

  // kind: 'short' (60 s day, 60 s night) or 'long' (four 5-minute windows by day). sec shortens each window (tests).
  start(kind = 'short', sec = 0) {
    const g = this.g;
    if (this.running) this.abort();
    this.kind = kind;
    const len = sec || (kind === 'long' ? 300 : 60);
    this.windows = kind === 'long'
      ? [0, 1, 2, 3].map((k) => new Window(`${k * 5} to ${k * 5 + 5} min`, len, 'day'))
      : [new Window('Day', len, 'day'), new Window('Night', len, 'night')];
    this.wi = 0;
    // a sandbox: nothing the bench does (scores, golden buttons, settings) is saved
    this.saved = { set: store.set, tod: g.settings.tod, car: g.settings.car, quality: g.gfx.quality, dpr0: g.gfx.dpr };
    store.set = () => {};
    g.settings.car = 'jumper';
    g.settings.tod = this.windows[0].tod; g.applyTod();
    g.startMode('joyride');
    g.cops.enabled = false;                 // the Fuzz would chase the autopilot after its first bump
    this.mode = g.mode;
    this.pilot = new Autopilot(g);
    g.autopilot = this.pilot;
    this.tierLog = [];
    this.skip = 1.0;                        // seconds not measured after the start and after each switch
    this.running = true;
    this.t0 = performance.now();
    g.ui.benchTag(this.label());
    this.lock();
  }

  label() {
    const w = this.windows[this.wi], fmt = (s) => `${Math.floor(s / 60)}:${String(Math.floor(s % 60)).padStart(2, '0')}`;
    return `Bench ${this.kind === 'long' ? 'long run' : 'drive'} · ${w.name} · ${fmt(w.t)} of ${fmt(w.sec)} · hands off`;
  }

  // a graphics level change made by Auto while the bench runs
  noteTier(from, to, why) { if (this.running) this.tierLog.push({ at: this.windows[this.wi].name, seconds: Math.round(this.windows[this.wi].t), from, to, why }); }

  // every drawn frame: ms since the previous drawn frame, and the main-thread ms of its update and render
  frame(ms, cpu) {
    if (!this.running) return;
    const g = this.g;
    if (g.mode !== this.mode) { this.abort(); return; }       // quit or restarted from the pause menu
    if (g.state !== 'play') return;
    const s = ms / 1000;
    if (this.skip > 0) { this.skip -= s; return; }
    const w = this.windows[this.wi];
    w.add(ms, g.gfx.dpr, cpu);
    w.t += s;
    if ((this.tagT = (this.tagT || 0) + s) > 0.5) { this.tagT = 0; g.ui.benchTag(this.label()); }
    if (w.t < w.sec) return;
    if (++this.wi >= this.windows.length) { this.finish(); return; }
    const next = this.windows[this.wi];
    if (next.tod !== w.tod) {
      // the same stretch of road again, at the new time of day
      g.settings.tod = next.tod; g.applyTod();
      g.player.place(START.x, START.z, START.h); g.chase.reset(g.player);
      g.traffic.reset(START.x, START.z, null); g.peds.reset(START.x, START.z); g.clearNearStart();
      this.pilot = new Autopilot(g); g.autopilot = this.pilot;
    }
    this.skip = next.tod !== w.tod ? 1.0 : 0;
  }

  result() {
    const g = this.g, G = g.gfx;
    const windows = this.windows.map((w) => w.result());
    const all = new Window('All', 0, '');
    for (const w of this.windows) { for (const v of w.ms) all.ms.push(v); for (const v of w.cpu) all.cpu.push(v); all.dprSum += w.dprSum; }
    return {
      bench: this.kind, build: g.build, gpu: g.gpu, tier: this.saved.quality, tierEnd: G.quality,
      setting: g.settings.quality, cap: g.pacer.fps, screenHz: Math.round(1000 / g.pacer.raw),
      screen: `${innerWidth}x${innerHeight}@${Math.round((window.devicePixelRatio || 1) * 1000) / 1000}`,
      dprRange: [Math.round(G.dprMin * 100) / 100, Math.round(G.dprMax * 100) / 100],
      mem: navigator.deviceMemory || null, cores: navigator.hardwareConcurrency || null,
      laps: this.pilot ? this.pilot.laps : 0,
      minutes: Math.round((performance.now() - this.t0) / 600) / 100,
      tierChanges: this.tierLog, load: g.load || null, all: all.result(), windows
    };
  }

  finish() {
    const res = this.result();
    this.last = res;
    this.restore();
    console.log('LOG bench ' + JSON.stringify(res));
    this.g.toTitle();
    this.g.ui.benchResult(res);
  }

  abort() { this.restore(); this.g.ui.toast('Bench stopped.', 2000); }

  restore() {
    const g = this.g, S = this.saved;
    this.running = false;
    if (g.autopilot === this.pilot) g.autopilot = null;
    store.set = S.set;
    g.settings.car = S.car;
    if (g.settings.tod !== S.tod) { g.settings.tod = S.tod; g.applyTod(); }
    g.ui.benchTag(null);
    this.unlock();
  }

  // keep the screen on in browsers (the Android app already does)
  lock() { try { if (navigator.wakeLock) navigator.wakeLock.request('screen').then((l) => { this.wake = l; }, () => {}); } catch (e) { /* not supported */ } }
  unlock() { try { if (this.wake) this.wake.release(); } catch (e) { /* already released */ } this.wake = null; }
}
