// The Fuzz: plush police cruisers. Cause enough chaos and they come after you, sirens wailing.
// Stop with one on your bumper and you're busted; leave them all far behind and you got away.
import { Driver } from './nav.js';
import { clamp } from './util.js';

export class Cops {
  constructor(game) {
    this.g = game;
    this.list = [];
    this.heat = 0; this.enabled = false; this.chasing = false;
    this.bustT = 0; this.escapeT = 0; this.fieldT = 0; this.spawnT = 0; this.peak = 0;
    this.F = null;
  }
  addHeat(h) { if (this.enabled) this.heat = Math.min(100, this.heat + h); }
  level() { return this.heat >= 70 ? 3 : this.heat >= 40 ? 2 : this.heat >= 16 ? 1 : 0; }

  spawn() {
    const g = this.g, P = g.player, T = g.town;
    const cand = [];
    for (const n of T.nodes.values()) {
      const d = Math.hypot(n.x - P.pos.x, n.z - P.pos.z);
      if (d < 90 || d > 190) continue;
      if (g.traffic.frustum.containsPoint({ x: n.x, y: 1, z: n.z })) continue;
      cand.push(n);
    }
    if (!cand.length) return;
    const n = cand[Math.floor(Math.random() * cand.length)];
    const car = g.addCar('police', '#ffffff');
    // the Fuzz keep up with however fast (and upgraded) your car is
    car.topMul = Math.max(1, (P.spec.top * 0.98) / car.spec.top);
    car.accMul = Math.max(1, P.spec.accel / car.spec.accel);
    const nb = n.adj.reduce((b, a) => (Math.hypot(a.x - P.pos.x, a.z - P.pos.z) < Math.hypot(b.x - P.pos.x, b.z - P.pos.z) ? a : b), n.adj[0]);
    car.place(n.x, n.z, Math.atan2(nb.x - n.x, nb.z - n.z));
    const d = new Driver(car, g.nav, { skill: 1.06 });
    d.target = P;
    if (this.F) d.setField(this.F);
    this.list.push({ car, driver: d, t: 0 });
  }

  clear() { for (const c of this.list) this.g.removeCar(c.car); this.list.length = 0; this.chasing = false; this.heat = 0; this.bustT = 0; this.escapeT = 0; }

  update(dt) {
    const g = this.g, P = g.player;
    if (!this.enabled || !P) return;
    const lvl = this.level();
    if (!this.chasing) {
      this.heat = Math.max(0, this.heat - dt * 2.5);
      if (lvl > 0) { this.chasing = true; this.peak = lvl; this.spawnT = 0; g.ui.big('Uh oh, the Fuzz!', 'bad'); }
    }
    if (!this.chasing) return;
    this.peak = Math.max(this.peak, lvl);
    this.heat = Math.max(16, this.heat - dt * 0.6);
    this.spawnT -= dt;
    if (this.list.length < this.peak && this.spawnT <= 0) { this.spawn(); this.spawnT = 4; }
    this.fieldT -= dt;
    if (this.fieldT <= 0) { this.F = g.nav.field(P.pos.x, P.pos.z); this.fieldT = 0.8; for (const c of this.list) c.driver.setField(this.F); }
    let nearest = 1e9, close = false;
    for (const c of this.list) {
      c.t += dt;
      if (c.car.wreckT) continue; // burst: gone in a moment
      const car = c.car, d = Math.hypot(car.pos.x - P.pos.x, car.pos.z - P.pos.z);
      nearest = Math.min(nearest, d);
      // in sight and close: drive straight at you
      c.driver.direct = d < 80 && g.nav.los(car.pos.x, car.pos.z, P.pos.x, P.pos.z) ? { x: P.pos.x + P.vel.x * 0.5, z: P.pos.z + P.vel.z * 0.5 } : null;
      c.driver.update(dt, g.obstacles);
      if (c.driver.hopeless) c.driver.unstick();
      if (d < 7.5) close = true;
    }
    // busted?
    if (close && Math.abs(P.speed) < 3.5 && !P.wreckT) this.bustT += dt; else this.bustT = Math.max(0, this.bustT - dt * 1.5);
    if (this.bustT > 2.0) { this.endChase(false); return; }
    // got away?
    if (this.list.length && nearest > 130) this.escapeT += dt; else this.escapeT = Math.max(0, this.escapeT - dt * 2);
    if (this.escapeT > 7) this.endChase(true);
    this.nearest = nearest;
  }

  endChase(escaped) {
    const lvl = this.peak;
    if (this.g.mode && this.g.mode.onBusted) { if (escaped) this.g.mode.onEscaped(lvl); else this.g.mode.onBusted(); }
    for (const c of this.list) {
      this.g.fx.stuffing(c.car.pos.x, c.car.pos.y + 1, c.car.pos.z, 14, 1.2);
      this.g.removeCar(c.car);
    }
    this.list.length = 0; this.chasing = false; this.heat = 0; this.bustT = 0; this.escapeT = 0; this.peak = 0;
  }

  // 0..1 for the siren volume
  siren() { return this.chasing && this.list.length ? clamp(1 - (this.nearest - 10) / 120, 0, 1) : 0; }
  get bustProgress() { return clamp(this.bustT / 2, 0, 1); }
}
