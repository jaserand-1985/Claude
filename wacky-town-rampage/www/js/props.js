// Breakable street furniture (lamp posts, hydrants, mailboxes, fences...) and the particle effects
// that go with smashing plush things: cotton stuffing puffs, felt scraps and splashes.
import * as THREE from 'three';
import { PlushBuilder, style, TRS, col } from './plushgeo.js';
import { FAB, PAT, SEAM } from './fabric.js';
import { SpatialHash, clamp, RNG } from './util.js';
import { shadowPrefix, modelRadius } from './cull.js';

const felt = (c, o = {}) => style({ color: c, fab: FAB.FELT, seam: SEAM.STITCHED, ...o });
export const PROP_TYPES = {
  lamp: { r: 0.35, mass: 0.45, pts: 10, build(b) {
    b.cyl({ r: 0.16, h: 5.2, rr: 0.06, n: 8, style: style({ color: '#3a3f55', fab: FAB.CORD, seam: SEAM.NONE }), m: TRS(0, 2.6, 0) });
    b.cyl({ r: 0.32, h: 0.4, rr: 0.15, n: 8, style: felt('#3a3f55'), m: TRS(0, 0.2, 0) });
    b.sphere({ r: 0.55, w: 10, h: 7, style: style({ color: '#fff4cf', fab: FAB.FLEECE, pat: PAT.LAMP, pp: [0.05, 2.2, 0, 0], seam: SEAM.NONE }), m: TRS(0, 5.5, 0) });
    b.sphere({ r: 0.62, sy: 0.45, w: 10, h: 4, topOnly: true, style: felt('#3a3f55'), m: TRS(0, 5.75, 0) });
  } },
  hydrant: { r: 0.35, mass: 0.3, pts: 15, spray: true, build(b) {
    b.cyl({ r: 0.3, h: 0.9, rr: 0.12, n: 10, style: felt('#e84a5f'), m: TRS(0, 0.45, 0) });
    b.sphere({ r: 0.31, w: 10, h: 5, topOnly: true, style: felt('#e84a5f'), m: TRS(0, 0.9, 0) });
    b.cyl({ r: 0.12, h: 0.85, rr: 0.05, n: 6, style: felt('#f2c14e'), m: TRS(0, 0.62, 0, 0, 0, Math.PI / 2) });
  } },
  mailbox: { r: 0.35, mass: 0.25, pts: 10, build(b) {
    b.cyl({ r: 0.08, h: 1.0, rr: 0, n: 6, style: style({ color: '#6d4c41', fab: FAB.CORD, seam: SEAM.NONE }), m: TRS(0, 0.5, 0) });
    b.box({ w: 0.5, h: 0.45, d: 0.8, r: 0.2, puff: 0.04, seg: 1, style: felt('#3d7fd9'), m: TRS(0, 1.2, 0) });
    b.box({ w: 0.05, h: 0.3, d: 0.08, r: 0.02, puff: 0, seg: 1, style: felt('#e84a5f', { seam: SEAM.NONE }), m: TRS(0.28, 1.45, -0.2) });
  } },
  bin: { r: 0.4, mass: 0.3, pts: 10, build(b) {
    b.cyl({ r: 0.4, h: 1.0, rr: 0.12, n: 10, seamAround: true, style: style({ color: '#4caf6d', fab: FAB.KNIT, seam: SEAM.STITCHED }), m: TRS(0, 0.5, 0) });
    b.sphere({ r: 0.44, sy: 0.35, w: 10, h: 4, topOnly: true, style: felt('#3a8a55'), m: TRS(0, 1.0, 0) });
  } },
  news: { r: 0.45, mass: 0.3, pts: 10, build(b) {
    b.box({ w: 0.7, h: 1.1, d: 0.6, r: 0.15, puff: 0.04, seg: 1, style: felt('#f2c14e'), faces: { pz: style({ color: '#f2c14e', fab: FAB.FELT, pat: PAT.CARWIN, pp: [0.1, 0.45, 0.12, 0.08], seam: SEAM.STITCHED }) }, m: TRS(0, 0.55, 0) });
  } },
  bench: { r: 0.9, mass: 0.6, pts: 15, build(b) {
    for (const z of [-0.2, 0.15]) b.box({ w: 2.0, h: 0.12, d: 0.3, r: 0.05, puff: 0.02, seg: 1, style: style({ color: '#c98b5e', fab: FAB.CORD, seam: SEAM.NONE }), m: TRS(0, 0.5, z) });
    b.box({ w: 2.0, h: 0.45, d: 0.1, r: 0.04, puff: 0.02, seg: 1, style: style({ color: '#c98b5e', fab: FAB.CORD, seam: SEAM.NONE }), m: TRS(0, 0.85, -0.32) });
    for (const x of [-0.85, 0.85]) b.box({ w: 0.12, h: 0.5, d: 0.5, r: 0.04, puff: 0, seg: 1, style: felt('#3a3f55'), m: TRS(x, 0.25, 0) });
  } },
  fence: { r: 0.6, mass: 0.15, pts: 3, build(b) {
    for (const x of [-0.65, 0, 0.65]) {
      b.box({ w: 0.24, h: 1.0, d: 0.1, r: 0.05, puff: 0, seg: 1, style: felt('#fffaf0', { seam: SEAM.NONE }), m: TRS(x, 0.5, 0) });
      b.sphere({ r: 0.13, w: 5, h: 3, topOnly: true, style: felt('#fffaf0', { seam: SEAM.NONE }), m: TRS(x, 1.0, 0) });
    }
    b.box({ w: 2.0, h: 0.12, d: 0.08, r: 0.03, puff: 0, seg: 2, style: felt('#fffaf0', { seam: SEAM.NONE }), m: TRS(0, 0.7, -0.08) });
  } },
  rail: { r: 0.6, mass: 0.2, pts: 3, build(b) {
    b.cyl({ r: 0.09, h: 1.1, rr: 0.03, n: 6, style: felt('#2a9d8f', { seam: SEAM.NONE }), m: TRS(-0.9, 0.55, 0) });
    b.box({ w: 2.2, h: 0.14, d: 0.14, r: 0.06, puff: 0, seg: 2, style: felt('#f2c14e', { seam: SEAM.NONE }), m: TRS(0, 1.05, 0) });
    b.box({ w: 2.2, h: 0.1, d: 0.1, r: 0.04, puff: 0, seg: 2, style: felt('#f2c14e', { seam: SEAM.NONE }), m: TRS(0, 0.6, 0) });
  } },
  planter: { r: 0.7, mass: 0.5, pts: 8, build(b) {
    b.cyl({ r: 0.75, h: 0.6, rr: 0.2, n: 12, style: style({ color: '#c96a4a', fab: FAB.FELT, pat: PAT.BRICKS, pp: [0.45, 0.22, 0.2, 0], seam: SEAM.NONE }), m: TRS(0, 0.3, 0) });
    for (let k = 0; k < 5; k++) { const a = k * 1.256; b.sphere({ r: 0.28, w: 6, h: 4, style: style({ color: ['#f7a1c4', '#ffd166', '#e84a5f', '#b39ddb', '#fff3dc'][k], fab: FAB.TERRY, seam: SEAM.NONE }), m: TRS(Math.cos(a) * 0.4, 0.78, Math.sin(a) * 0.4) }); }
  } },
  flower: { r: 0.6, mass: 0.1, pts: 2, build(b) {
    for (let k = 0; k < 6; k++) { const a = k * 1.05; b.cyl({ r: 0.03, h: 0.6, rr: 0, n: 4, style: felt('#3f8f5a', { seam: SEAM.NONE }), m: TRS(Math.cos(a) * 0.45, 0.3, Math.sin(a) * 0.45) }); b.sphere({ r: 0.2, w: 6, h: 4, style: style({ color: ['#f7a1c4', '#ffd166', '#e84a5f', '#b39ddb', '#fff3dc', '#7fc8f0'][k], fab: FAB.TERRY, seam: SEAM.NONE }), m: TRS(Math.cos(a) * 0.45, 0.65, Math.sin(a) * 0.45) }); }
  } },
  cone: { r: 0.35, mass: 0.08, pts: 4, build(b) {
    b.geometry(new THREE.ConeGeometry(0.32, 0.9, 10, 1, true), style({ color: '#ff8a3d', fab: FAB.FELT, pat: PAT.STRIPES, pp: [0.12, ...col('#fff3dc')], seam: SEAM.NONE }), TRS(0, 0.5, 0), 2);
    b.box({ w: 0.7, h: 0.08, d: 0.7, r: 0.03, puff: 0, seg: 1, style: felt('#ff8a3d', { seam: SEAM.NONE }), m: TRS(0, 0.04, 0) });
  } }
};

const SCRAP_COLORS = { lamp: '#3a3f55', hydrant: '#e84a5f', mailbox: '#3d7fd9', bin: '#4caf6d', news: '#f2c14e', bench: '#c98b5e', fence: '#fffaf0', rail: '#f2c14e', planter: '#c96a4a', flower: '#f7a1c4', cone: '#ff8a3d' };

export class Props {
  constructor(town, scene, mats) {
    this.town = town;
    this.list = town.props.map((p, i) => ({ ...p, i, ox: p.x, oz: p.z, orot: p.rot, state: 0, y: 0, vx: 0, vy: 0, vz: 0, q: new THREE.Quaternion().setFromEuler(new THREE.Euler(0, p.rot, 0)), w: new THREE.Vector3(), t: 0, def: PROP_TYPES[p.type] }));
    for (const p of this.list) p.y = town.groundAt(p.x, p.z).h;
    this.hash = new SpatialHash(12);
    for (const p of this.list) { const r = p.def.r; this.hash.insert(p, p.x - r, p.z - r, p.x + r, p.z + r); }
    this.meshes = {};
    for (const [type, def] of Object.entries(PROP_TYPES)) {
      const n = this.list.filter((p) => p.type === type).length;
      if (!n) continue;
      const b = new PlushBuilder(); def.build(b);
      const cap = Math.min(n, 420);
      const m = new THREE.InstancedMesh(b.build(true), mats.plain, cap);
      m.name = 'prop:' + type;
      m.count = 0; m.castShadow = true; m.receiveShadow = true; m.frustumCulled = false;
      m.instanceMatrix.setUsage(THREE.DynamicDrawUsage);
      shadowPrefix(m); m.userData.r = modelRadius(m.geometry);
      scene.add(m); this.meshes[type] = m;
    }
    this.radius = 150;     // drawn within this many metres of the camera (the level's LOD0 radius, set by the game)
    this.dirty = true;     // something moved: rebuild the instance buffers even if the view did not change
    this._ver = -1; this._runs = {};
    this.flying = [];
    this.m4 = new THREE.Matrix4(); this.v3 = new THREE.Vector3(); this.s3 = new THREE.Vector3(1, 1, 1);
    this._q = [];
  }

  // Cars knocking things over. Returns the props hit this step.
  collide(car, onSmash) {
    const r = car.r;
    for (const [cx, cz] of car.circles()) {
      const q = this._q; q.length = 0;
      this.hash.query(cx - r - 1, cz - r - 1, cx + r + 1, cz + r + 1, q);
      for (const p of q) {
        if (p.state !== 0) continue;
        const rs = r + p.def.r, dx = p.x - cx, dz = p.z - cz;
        if (dx * dx + dz * dz > rs * rs) continue;
        if (car.pos.y > p.y + 2.2) continue;
        const sp = Math.hypot(car.vel.x, car.vel.z);
        if (sp < 1.5) { // a gentle nudge just wobbles it; push the car back a touch
          const d = Math.hypot(dx, dz) || 1; car.pos.x -= (dx / d) * 0.05; car.pos.z -= (dz / d) * 0.05; continue;
        }
        this.launch(p, car, sp);
        if (onSmash) onSmash(p, car, sp);
      }
    }
  }

  launch(p, car, sp) {
    p.state = 1; p.t = 0;
    const k = 1.05 + Math.random() * 0.35;
    p.vx = car.vel.x * k + (Math.random() - 0.5) * sp * 0.4;
    p.vz = car.vel.z * k + (Math.random() - 0.5) * sp * 0.4;
    p.vy = 3 + sp * 0.3 + Math.random() * 3;
    p.w.set((Math.random() - 0.5) * sp, (Math.random() - 0.5) * sp * 0.6, (Math.random() - 0.5) * sp);
    const slow = 1 - clamp(p.def.mass / car.mass * 0.12, 0, 0.3);
    car.vel.x *= slow; car.vel.z *= slow;
    car.squashV -= 0.6;
    this.flying.push(p); this.dirty = true;
  }

  update(dt, cam) {
    const T = this.town;
    // fly, bounce, settle; then quietly put things back when nobody is looking
    for (let i = this.flying.length - 1; i >= 0; i--) {
      const p = this.flying[i];
      p.t += dt;
      if (p.state === 1) {
        p.vy -= 18 * dt;
        p.x += p.vx * dt; p.y += p.vy * dt; p.z += p.vz * dt;
        const ang = p.w.length();
        if (ang > 1e-4) { const dq = new THREE.Quaternion().setFromAxisAngle(this.v3.copy(p.w).divideScalar(ang), ang * dt); p.q.premultiply(dq); }
        const gh = T.groundAt(p.x, p.z).h;
        if (p.y < gh) {
          p.y = gh;
          if (p.vy < -2.5) { p.vy *= -0.32; p.vx *= 0.7; p.vz *= 0.7; p.w.multiplyScalar(0.6); }
          else { p.vy = 0; p.vx *= 0.85; p.vz *= 0.85; p.w.multiplyScalar(0.85); }
          if (Math.abs(p.vx) + Math.abs(p.vz) < 0.4 && p.vy === 0) { p.state = 2; p.t = 0; }
        }
        if (p.y < -6) { p.state = 2; p.t = 0; }
      } else if (p.state === 2) {
        const d2 = (p.x - cam.x) ** 2 + (p.z - cam.z) ** 2, o2 = (p.ox - cam.x) ** 2 + (p.oz - cam.z) ** 2;
        if (p.t > 25 && d2 > 70 * 70 && o2 > 70 * 70) {
          p.x = p.ox; p.z = p.oz; p.y = T.groundAt(p.x, p.z).h; p.q.setFromEuler(new THREE.Euler(0, p.orot, 0)); p.state = 0;
          this.flying.splice(i, 1); this.dirty = true;
        }
      }
    }
  }

  // Low level: only lamp posts cast shadows (the rest are small and the shadow pass is the cost to cut).
  smallShadows(on) {
    if (on === this._small) return;
    this._small = on;
    for (const [type, m] of Object.entries(this.meshes)) m.castShadow = on || type === 'lamp';
  }

  // Fill the instance buffers with the props near the camera that are on screen or in the shadow box
  // (cull.js), shadow box first. Standing props only change when the view does, so the buffers are left
  // alone while the camera is still and nothing is flying.
  render(cam, cull) {
    let moving = false;
    for (const p of this.flying) if (p.state === 1) { moving = true; break; }
    if (cull && cull.version === this._ver && !moving && !this.dirty) return;
    this._ver = cull ? cull.version : -1; this.dirty = false;
    const R = this.radius, R2 = R * R;
    const runs = this._runs;
    for (const k in this.meshes) { const r = runs[k] || (runs[k] = [[], []]); r[0].length = 0; r[1].length = 0; }
    const near = this._near || (this._near = []); near.length = 0;
    this.hash.query(cam.x - R, cam.z - R, cam.x + R, cam.z + R, near);
    const add = (p) => {
      const m = this.meshes[p.type]; if (!m) return;
      const r = m.userData.r;
      const inS = !cull || cull.shadow(p.x, p.y, p.z, r);
      if (!inS && !cull.view(p.x, p.y, p.z, r)) return;
      runs[p.type][inS ? 0 : 1].push(p);
    };
    for (const p of near) { if (p.state !== 0) continue; const d2 = (p.x - cam.x) ** 2 + (p.z - cam.z) ** 2; if (d2 < R2) add(p); }
    for (const p of this.flying) add(p);
    for (const [type, m] of Object.entries(this.meshes)) {
      const cap = m.instanceMatrix.count;
      let i = 0;
      for (const run of runs[type]) {
        for (const p of run) {
          if (i >= cap) break;
          this.v3.set(p.x, p.y, p.z);
          this.m4.compose(this.v3, p.q, this.s3);
          m.setMatrixAt(i++, this.m4);
        }
        if (run === runs[type][0]) m.userData.shadowCount = i;
      }
      m.count = i;
      m.instanceMatrix.clearUpdateRanges();
      if (i) { m.instanceMatrix.addUpdateRange(0, i * 16); m.instanceMatrix.needsUpdate = true; }
    }
  }

  reset() {
    for (const p of this.list) { p.x = p.ox; p.z = p.oz; p.y = this.town.groundAt(p.x, p.z).h; p.q.setFromEuler(new THREE.Euler(0, p.orot, 0)); p.state = 0; }
    this.flying.length = 0; this.dirty = true;
  }
}

// ---------------------------------------------------------------- particles
// puff: stuffing, smoke and spray; chip: felt scraps; star: sparkles
export const FX_MODELS = {
  puff(b) { b.sphere({ r: 0.5, w: 8, h: 6, style: style({ color: '#ffffff', fab: FAB.FLEECE, seam: SEAM.NONE, tint: 1, scale: 0.4 }) }); },
  chip(b) { b.box({ w: 0.5, h: 0.12, d: 0.4, r: 0.05, puff: 0, seg: 1, style: style({ color: '#ffffff', fab: FAB.FELT, seam: SEAM.STITCH_ONLY, tint: 1 }) }); },
  star(b) { b.geometry(new THREE.OctahedronGeometry(0.5, 0), style({ color: '#ffffff', fab: FAB.VINYL, pat: PAT.LAMP, pp: [0.8, 0.5, 0, 0], seam: SEAM.NONE, tint: 1 })); }
};

export class FX {
  constructor(scene, mats) {
    const pb = new PlushBuilder(); FX_MODELS.puff(pb);
    const cb = new PlushBuilder(); FX_MODELS.chip(cb);
    const sb = new PlushBuilder(); FX_MODELS.star(sb);
    const mk = (geo, cap) => { const m = new THREE.InstancedMesh(geo, mats.tint, cap); m.count = 0; m.frustumCulled = false; m.instanceMatrix.setUsage(THREE.DynamicDrawUsage); m.setColorAt(0, new THREE.Color()); m.instanceColor.setUsage(THREE.DynamicDrawUsage); scene.add(m); return m; };
    this.puffMesh = mk(pb.build(true), 320); this.puffMesh.castShadow = true;
    this.chipMesh = mk(cb.build(true), 220);
    this.starMesh = mk(sb.build(true), 80);
    this.parts = [];
    this.m4 = new THREE.Matrix4(); this.q = new THREE.Quaternion(); this.e = new THREE.Euler(); this.v = new THREE.Vector3(); this.s = new THREE.Vector3(); this.c = new THREE.Color();
  }
  // kinds: 'puff' (stuffing / smoke / spray), 'chip' (felt scraps), 'star' (sparkle)
  spawn(kind, x, y, z, vx, vy, vz, size, color, life, drag = 1.5, grav = 4) {
    if (this.parts.length > 600) return;
    this.parts.push({ kind, x, y, z, vx, vy, vz, size, color: typeof color === 'string' ? new THREE.Color(color) : color, life, t: 0, drag, grav, rx: Math.random() * 6, ry: Math.random() * 6, wr: (Math.random() - 0.5) * 10 });
  }
  stuffing(x, y, z, n, power = 1, color = '#fffdf6') {
    for (let k = 0; k < n; k++) {
      const a = Math.random() * Math.PI * 2, u = Math.random();
      this.spawn('puff', x, y, z, Math.cos(a) * (2 + u * 4) * power, 2 + Math.random() * 5 * power, Math.sin(a) * (2 + u * 4) * power, 0.35 + Math.random() * 0.4, color, 1.2 + Math.random() * 0.8, 2.2, 3);
    }
  }
  scraps(x, y, z, n, color, power = 1) {
    for (let k = 0; k < n; k++) {
      const a = Math.random() * Math.PI * 2;
      this.spawn('chip', x, y, z, Math.cos(a) * (2 + Math.random() * 5) * power, 3 + Math.random() * 6 * power, Math.sin(a) * (2 + Math.random() * 5) * power, 0.6 + Math.random() * 0.6, color, 1.6 + Math.random(), 0.6, 14);
    }
  }
  splash(x, y, z, n, power = 1) {
    for (let k = 0; k < n; k++) {
      const a = Math.random() * Math.PI * 2, u = Math.random();
      this.spawn('puff', x, y, z, Math.cos(a) * u * 5 * power, 4 + Math.random() * 7 * power, Math.sin(a) * u * 5 * power, 0.25 + Math.random() * 0.35, k % 3 ? '#8fd0f5' : '#ffffff', 0.9 + Math.random() * 0.5, 0.8, 16);
    }
  }
  smoke(x, y, z, color = '#e8e4dc') { this.spawn('puff', x, y, z, (Math.random() - 0.5) * 1.5, 0.8 + Math.random(), (Math.random() - 0.5) * 1.5, 0.35, color, 0.9, 2.5, -0.5); }
  sparkle(x, y, z, n, color = '#ffd23f') {
    for (let k = 0; k < n; k++) { const a = Math.random() * 6.28; this.spawn('star', x, y, z, Math.cos(a) * 4, 3 + Math.random() * 5, Math.sin(a) * 4, 0.45, color, 0.9, 1.2, 6); }
  }
  update(dt) {
    const counts = { puff: 0, chip: 0, star: 0 };
    const meshes = { puff: this.puffMesh, chip: this.chipMesh, star: this.starMesh };
    for (let i = this.parts.length - 1; i >= 0; i--) {
      const p = this.parts[i];
      p.t += dt;
      if (p.t >= p.life) { this.parts[i] = this.parts[this.parts.length - 1]; this.parts.pop(); continue; }
      const d = Math.exp(-p.drag * dt);
      p.vx *= d; p.vz *= d; p.vy = p.vy * d - p.grav * dt;
      p.x += p.vx * dt; p.y += p.vy * dt; p.z += p.vz * dt;
      if (p.y < 0.05 && p.kind === 'chip') { p.y = 0.05; p.vy = 0; p.vx *= 0.8; p.vz *= 0.8; p.wr *= 0.8; }
      p.rx += p.wr * dt; p.ry += p.wr * 0.7 * dt;
      const m = meshes[p.kind];
      const idx = counts[p.kind];
      if (idx >= m.instanceMatrix.count) continue;
      counts[p.kind]++;
      const f = p.t / p.life;
      let sc = p.size;
      if (p.kind === 'puff') sc *= Math.min(1, f * 6) * (1 - f * f) * (1 + f * 0.8);
      else if (p.kind === 'star') sc *= (1 - f) * (1 + Math.sin(p.t * 20) * 0.2);
      else sc *= f > 0.8 ? (1 - f) * 5 : 1;
      this.e.set(p.rx, p.ry, 0);
      this.q.setFromEuler(this.e);
      this.m4.compose(this.v.set(p.x, p.y, p.z), this.q, this.s.set(sc, sc, sc));
      m.setMatrixAt(idx, this.m4);
      m.setColorAt(idx, p.color);
    }
    for (const k of Object.keys(meshes)) { const m = meshes[k]; m.count = counts[k]; m.instanceMatrix.needsUpdate = true; if (m.instanceColor) m.instanceColor.needsUpdate = true; }
  }
  clear() { this.parts.length = 0; }
}
