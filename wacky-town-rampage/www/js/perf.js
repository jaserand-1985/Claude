// Frame pacing and measuring: the frame cap, the resolution controller and the perf overlay (?perf=1).
import { TIERS } from './tiers.js';

// Frame cap. 90 and 120 Hz screens call requestAnimationFrame 90 or 120 times a second; drawing every one
// of them doubles the heat for little gain, so frames are drawn on a fixed 60 (or 30) per second schedule.
// The schedule is an accumulator rather than "16 ms since the last frame", so a 90 Hz screen still gets 60
// (two frames out of every three) instead of falling to 45.
export class Pacer {
  constructor(fps = 60) { this.setFps(fps); this.next = 0; this.raw = 16.7; this.lastRaw = 0; }
  setFps(fps) { this.fps = fps; this.T = fps > 0 ? 1000 / fps : 0; this.next = 0; }
  due(now) {
    if (this.lastRaw) this.raw += (Math.min(now - this.lastRaw, 100) - this.raw) * 0.05; // the screen's own frame interval
    this.lastRaw = now;
    if (!this.T) return true;
    if (!this.next) this.next = now;
    if (now < this.next - 4) return false;          // 4 ms early is close enough: timestamps jitter
    this.next += this.T;
    if (this.next < now - this.T) this.next = now;  // fell far behind (a hitch or a pause): start over
    return true;
  }
}

// Dynamic resolution. Frames arrive in whole screen refreshes and never faster than the cap, so a fast
// frame can't show how much time is spare. The controller lowers the pixel ratio when frames run late,
// and tries a step up after a smooth spell: if frames run late within the next 2 s it goes back down and
// waits longer before trying again (5 s, doubling up to 60 s).
export class DynRes {
  constructor(gfx) { this.g = gfx; this.target = 1000 / 60; this.reset(); this.onTierDown = null; this.onCap30 = null; this.changes = 0; this.enabled = true; }
  reset() {
    this.ema = this.target; this.warm = 3; this.lateT = 0; this.smoothT = 0; this.cool = 0;
    this.probe = 0; this.probeFrom = 0; this.wait = 0; this.backoff = 5; this.minT = 0; this.slowT = 0;
  }
  // ms: interval since the last drawn frame; dt: the same in seconds; active: driving (not menus or pause).
  // At the 60 cap: late is over 17.5 ms, smooth under 17.0, struggling over 18.5 (scaled for the 30 cap).
  update(ms, dt, active) {
    const T = this.target;
    if (!active) { this.warm = Math.max(this.warm, 1.5); return; }
    if (this.warm > 0) { this.warm -= dt; this.ema = T; this.lateT = this.smoothT = 0; return; }
    this.ema += (Math.min(ms, 100) - this.ema) * 0.1;
    const G = this.g, late = this.ema > T * 1.05;
    this.lateT = late ? this.lateT + dt : 0;
    this.smoothT = this.ema < T * 1.02 ? this.smoothT + dt : 0;
    this.cool -= dt; this.wait -= dt;
    if (this.probe > 0) {
      this.probe -= dt;
      if (this.lateT > 0.3) {               // the step up was too much
        this.set(this.probeFrom);
        this.probe = 0; this.wait = this.backoff; this.backoff = Math.min(60, this.backoff * 2);
      } else if (this.probe <= 0) this.backoff = 5;
      return;
    }
    const atMin = G.dpr <= G.dprMin + 0.001;
    // the ratio is as low as this level goes and frames are still late: a lower level, or 30 fps on Low
    this.minT = atMin && this.ema > T * 1.11 ? this.minT + dt : 0;
    this.slowT = atMin && T < 20 && this.ema > 25 ? this.slowT + dt : 0;
    if (this.minT > 6) { this.minT = 0; if (this.onTierDown && this.onTierDown()) { this.reset(); return; } }
    if (this.slowT > 4 && G.quality === 'low' && this.onCap30) { this.onCap30(); this.slowT = 0; this.reset(); return; }
    if (this.cool > 0) return;
    if (this.lateT > 0.5 && !atMin) { this.set(G.dpr - 0.1); this.lateT = 0; return; }
    if (this.smoothT > 3 && this.wait <= 0 && G.dpr < G.dprMax - 0.001) {
      this.probeFrom = G.dpr; this.set(G.dpr + 0.1); this.probe = 2; this.smoothT = 0;
    }
  }
  set(d) { if (this.g.setPixelRatio(d)) { this.changes++; this.cool = 1.5; } }
}

export function percentile(sorted, p) {
  if (!sorted.length) return 0;
  const i = Math.min(sorted.length - 1, Math.max(0, Math.round(p * (sorted.length - 1))));
  return sorted[i];
}

// The perf overlay: ?perf=1, or the switch on the bench card. Text only, refreshed four times a second.
export class PerfOverlay {
  constructor(game) {
    this.g = game; this.on = false; this.t = 0;
    this.ring = new Float32Array(240); this.n = 0; this.upd = 0; this.rnd = 0;
    const el = this.el = document.createElement('pre');
    el.id = 'perf';
    el.hidden = true;
    document.body.appendChild(el);
  }
  set(on) { this.on = on; this.el.hidden = true; }
  // one drawn frame: its interval and the main-thread time spent updating and rendering it
  frame(ms, updMs, rndMs, now) {
    if (!this.on) return;
    this.ring[this.n++ % this.ring.length] = ms;
    this.upd += (updMs - this.upd) * 0.1; this.rnd += (rndMs - this.rnd) * 0.1;
    const info = this.g.gfx.r.info;
    this.calls = info.render.calls; this.tris = info.render.triangles;
    if (now - this.t < 250) return;
    this.t = now;
    this.el.hidden = this.g.ui.cur != null;      // over the driving view only, not over menus
    const k = Math.min(this.n, this.ring.length), a = Array.from(this.ring.subarray(0, k)).sort((x, y) => x - y);
    let sum = 0; for (const v of a) sum += v;
    const avg = sum / (k || 1), p95 = percentile(a, 0.95);
    const g = this.g, G = g.gfx, T = TIERS[G.quality];
    const live = (list, off = 'off') => list.reduce((s, o) => s + (o.state !== off ? 1 : 0), 0);
    const mem = info.memory;
    this.el.textContent = [
      `${(1000 / avg).toFixed(0)} fps  avg ${avg.toFixed(1)} ms  p95 ${p95.toFixed(1)} ms  screen ${g.pacer.raw.toFixed(1)} ms  cap ${g.pacer.fps || 'off'}`,
      `cpu update ${this.upd.toFixed(1)} ms  render ${this.rnd.toFixed(1)} ms`,
      `calls ${this.calls}  tris ${(this.tris / 1e6).toFixed(2)}M  programs ${info.programs ? info.programs.length : 0}  geo ${mem.geometries}  tex ${mem.textures}`,
      `${T.name}  pixel ratio ${G.dpr.toFixed(2)} (${G.dprMin.toFixed(2)} to ${G.dprMax.toFixed(2)})  ${Math.round(G.r.domElement.width)}x${Math.round(G.r.domElement.height)}  msaa ${G.aa || T.composer ? 'on' : 'off'}`,
      `townsfolk ${live(g.peds.list)}  traffic ${live(g.traffic.cars)}  particles ${g.fx.parts.length}  dyn ${g.dyn.enabled ? `${g.dyn.ema.toFixed(1)} ms` : 'off'}`,
      g.gpu || 'GPU name hidden'
    ].join('\n');
  }
}
