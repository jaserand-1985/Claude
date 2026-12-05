// The townsfolk: plush bears, bunnies, cats, frogs and pigs who waddle round the sidewalks and
// leap out of the way of reckless drivers. Get one anyway and it just tumbles, sees stars and
// gets back up: everyone in Fluffington is stuffed with cotton.
import * as THREE from 'three';
import { PlushBuilder, style, TRS } from './plushgeo.js';
import { FAB, PAT, SEAM } from './fabric.js';
import { LX } from './town.js';
import { clamp, wrapAngle } from './util.js';
import { shadowPrefix, modelRadius } from './cull.js';

const CLOTHES = ['#e84a5f', '#3d7fd9', '#2a9d8f', '#f2c14e', '#6a4c93', '#ff8a3d', '#90be6d', '#f7a1c4', '#7fc8f0', '#c3aed6', '#fff3dc'];
const vinyl = (c) => style({ color: c, fab: FAB.VINYL, seam: SEAM.NONE });

function dollBase(b, skin, fab, shirtPat) {
  const fur = style({ color: skin, fab, seam: SEAM.STITCHED, scale: 0.45 });
  const furPlain = style({ color: skin, fab, seam: SEAM.NONE, scale: 0.45 });
  const shirt = style({ color: '#ffffff', fab: FAB.FLEECE, seam: SEAM.STITCHED, tint: 1, scale: 0.45, pat: shirtPat ? PAT.STRIPES : PAT.NONE, pp: shirtPat ? [0.16, 1, 1, 1] : [0, 0, 0, 0] });
  b.sphere({ r: 0.42, sy: 1.12, w: 12, h: 8, gores: 6, style: shirt, m: TRS(0, 0.66, 0) });
  for (const sx of [-1, 1]) {
    b.sphere({ r: 0.15, sz: 1.45, w: 8, h: 5, style: furPlain, m: TRS(sx * 0.17, 0.11, 0.05) });
    b.sphere({ r: 0.12, sy: 2.3, w: 8, h: 5, style: shirt, m: TRS(sx * 0.43, 0.74, 0.02, 0, 0, sx * 0.45) });
    b.sphere({ r: 0.11, w: 6, h: 4, style: furPlain, m: TRS(sx * 0.55, 0.5, 0.04) });
  }
  b.sphere({ r: 0.37, w: 12, h: 9, gores: 6, style: fur, m: TRS(0, 1.33, 0) });
  for (const sx of [-1, 1]) b.sphere({ r: 0.062, sz: 0.5, w: 6, h: 4, style: vinyl('#1c1a24'), m: TRS(sx * 0.13, 1.4, 0.335) });
  return { fur, furPlain };
}

export const SPECIES = [
  { name: 'bear', skin: '#a0704a', fab: FAB.TERRY, voice: 1.0, build(b) {
    const { furPlain } = dollBase(b, this.skin, this.fab);
    for (const sx of [-1, 1]) b.sphere({ r: 0.13, sz: 0.55, w: 8, h: 5, style: furPlain, m: TRS(sx * 0.27, 1.62, -0.02) });
    b.sphere({ r: 0.15, sz: 0.7, w: 8, h: 5, style: style({ color: '#e8cfa8', fab: FAB.FELT, seam: SEAM.NONE }), m: TRS(0, 1.26, 0.31) });
    b.sphere({ r: 0.055, w: 6, h: 4, style: vinyl('#1c1a24'), m: TRS(0, 1.3, 0.41) });
  } },
  { name: 'bunny', skin: '#f4efe6', fab: FAB.FLEECE, voice: 1.5, build(b) {
    const { furPlain } = dollBase(b, this.skin, this.fab, true);
    for (const sx of [-1, 1]) {
      b.sphere({ r: 0.095, sy: 3.2, sz: 0.6, w: 8, h: 6, style: furPlain, m: TRS(sx * 0.13, 1.86, -0.02, 0, -0.1, sx * -0.18) });
      b.sphere({ r: 0.06, sy: 3.0, sz: 0.4, w: 6, h: 5, style: style({ color: '#f7a1c4', fab: FAB.FELT, seam: SEAM.NONE }), m: TRS(sx * 0.135, 1.86, 0.02, 0, -0.1, sx * -0.18) });
    }
    b.sphere({ r: 0.05, w: 6, h: 4, style: vinyl('#f08ca8'), m: TRS(0, 1.3, 0.36) });
  } },
  { name: 'cat', skin: '#f2a541', fab: FAB.FELT, voice: 1.3, build(b) {
    const { furPlain } = dollBase(b, this.skin, this.fab);
    for (const sx of [-1, 1]) b.geometry(new THREE.ConeGeometry(0.13, 0.26, 6, 1, false), furPlain, TRS(sx * 0.2, 1.68, 0, 0, 0, sx * -0.3), 1);
    b.sphere({ r: 0.05, w: 6, h: 4, style: vinyl('#f08ca8'), m: TRS(0, 1.3, 0.36) });
    // a stripy tail
    b.sphere({ r: 0.08, sy: 3.2, w: 6, h: 5, style: style({ color: this.skin, fab: FAB.FELT, pat: PAT.STRIPES, pp: [0.08, 0.85, 0.5, 0.2], seam: SEAM.NONE }), m: TRS(0, 0.62, -0.5, 0, -0.7) });
  } },
  { name: 'frog', skin: '#7cc46e', fab: FAB.FELT, voice: 0.8, build(b) {
    const { furPlain } = dollBase(b, this.skin, this.fab);
    for (const sx of [-1, 1]) {
      b.sphere({ r: 0.14, w: 8, h: 6, style: furPlain, m: TRS(sx * 0.17, 1.62, 0.12) });
      b.sphere({ r: 0.07, sz: 0.5, w: 6, h: 4, style: vinyl('#1c1a24'), m: TRS(sx * 0.17, 1.65, 0.25) });
    }
    b.box({ w: 0.36, h: 0.05, d: 0.05, r: 0.02, puff: 0, seg: 1, style: style({ color: '#e84a5f', fab: FAB.FELT, seam: SEAM.NONE }), m: TRS(0, 1.24, 0.34) });
  } },
  { name: 'pig', skin: '#f7b5c4', fab: FAB.FLEECE, voice: 1.15, build(b) {
    const { furPlain } = dollBase(b, this.skin, this.fab, true);
    for (const sx of [-1, 1]) b.geometry(new THREE.ConeGeometry(0.11, 0.2, 5, 1, false), furPlain, TRS(sx * 0.22, 1.64, 0, 0, 0.3, sx * -0.5), 1);
    b.cyl({ r: 0.12, h: 0.1, rr: 0.04, n: 10, style: style({ color: '#f08ca8', fab: FAB.FLEECE, seam: SEAM.NONE }), cap: style({ color: '#f08ca8', fab: FAB.VINYL, pat: PAT.BUTTON, pp: [0.03, 0.018, 0.08, 0], seam: SEAM.NONE }), m: TRS(0, 1.27, 0.36, 0, Math.PI / 2) });
  } }
];

const _m4 = new THREE.Matrix4(), _q = new THREE.Quaternion(), _e = new THREE.Euler(0, 0, 0, 'YXZ'), _v = new THREE.Vector3(), _s = new THREE.Vector3();

export class Peds {
  constructor(town, scene, mats, count) {
    this.town = town;
    this.rings = [];
    for (const row of town.cells) for (const c of row) {
      if (c.type === 'river' || c.type === 'park') continue;
      const x0 = LX(c.bi) + 8.4, x1 = LX(c.bi + 1) - 8.4, z0 = LX(c.bj) + 8.4, z1 = LX(c.bj + 1) - 8.4;
      this.rings.push({ x0, x1, z0, z1, cx: (x0 + x1) / 2, cz: (z0 + z1) / 2, per: 2 * (x1 - x0 + z1 - z0) });
    }
    const cap = Math.ceil(count / SPECIES.length) + 1;
    this.meshes = SPECIES.map((S) => {
      const b = new PlushBuilder(); S.build(b);
      const m = new THREE.InstancedMesh(b.build(true), mats.tint, cap);
      m.name = 'townsfolk:' + S.name;
      m.count = 0; m.castShadow = true; m.receiveShadow = true; m.frustumCulled = false;
      m.instanceMatrix.setUsage(THREE.DynamicDrawUsage);
      m.setColorAt(0, new THREE.Color()); m.instanceColor.setUsage(THREE.DynamicDrawUsage);
      shadowPrefix(m); m.userData.r = modelRadius(m.geometry) * 1.4; // room for squash and tumbles
      scene.add(m);
      return m;
    });
    this.list = [];
    for (let i = 0; i < count; i++) {
      this.list.push({ sp: i % SPECIES.length, color: new THREE.Color(CLOTHES[(i * 7) % CLOTHES.length]), x: 0, y: 0, z: 0, yaw: 0, pitch: 0, roll: 0, vx: 0, vy: 0, vz: 0, wp: 0, wr: 0, state: 'off', t: 0, ring: null, s: 0, dir: 1, speed: 1.3, phase: Math.random() * 6, squash: 0, tx: 0, tz: 0, landed: false });
    }
    this.events = [];
    this._p = { x: 0, z: 0, hx: 0, hz: 0 };
    this._q = [];
  }

  ringAt(R, s, out) {
    const w = R.x1 - R.x0, h = R.z1 - R.z0;
    s = ((s % R.per) + R.per) % R.per;
    if (s < w) { out.x = R.x0 + s; out.z = R.z0; out.hx = 1; out.hz = 0; }
    else if (s < w + h) { out.x = R.x1; out.z = R.z0 + (s - w); out.hx = 0; out.hz = 1; }
    else if (s < 2 * w + h) { out.x = R.x1 - (s - w - h); out.z = R.z1; out.hx = -1; out.hz = 0; }
    else { out.x = R.x0; out.z = R.z1 - (s - 2 * w - h); out.hx = 0; out.hz = -1; }
    return out;
  }
  // nearest point (as a perimeter distance) on a ring to (x, z)
  ringS(R, x, z) {
    const w = R.x1 - R.x0, h = R.z1 - R.z0;
    const c = [
      [Math.abs(z - R.z0), clamp(x - R.x0, 0, w)],
      [Math.abs(x - R.x1), w + clamp(z - R.z0, 0, h)],
      [Math.abs(z - R.z1), w + h + clamp(R.x1 - x, 0, w)],
      [Math.abs(x - R.x0), 2 * w + h + clamp(R.z1 - z, 0, h)]
    ];
    c.sort((a, b) => a[0] - b[0]);
    return c[0][1];
  }

  place(p, px, pz, minR, maxR) {
    const ok = this.rings.filter((R) => { const d = Math.hypot(R.cx - px, R.cz - pz); return d > minR - 30 && d < maxR; });
    if (!ok.length) return false;
    for (let tries = 0; tries < 8; tries++) {
      const R = ok[Math.floor(Math.random() * ok.length)];
      const s = Math.random() * R.per;
      const q = this.ringAt(R, s, this._p);
      const d = Math.hypot(q.x - px, q.z - pz);
      if (d < minR || d > maxR) continue;
      p.ring = R; p.s = s; p.dir = Math.random() < 0.5 ? 1 : -1; p.speed = 1.05 + Math.random() * 0.6;
      p.state = 'walk'; p.t = 0; p.pitch = 0; p.roll = 0; p.squash = 0;
      p.x = q.x; p.z = q.z; p.y = this.town.groundAt(q.x, q.z).h;
      return true;
    }
    return false;
  }
  reset(px, pz) { for (const p of this.list) { p.state = 'off'; this.place(p, px, pz, 8, 150); } }

  blockedAt(x, z) {
    const q = this._q; q.length = 0;
    this.town.solid.query(x, z, x, z, q);
    for (const o of q) if (o.shape === 'box' ? x > o.minX && x < o.maxX && z > o.minZ && z < o.maxZ : (x - o.x) ** 2 + (z - o.z) ** 2 < o.r * o.r) return true;
    return this.town.groundAt(x, z).type === 'water';
  }

  // dangers: cars that might run someone over (pos, vel, r, onGround)
  update(dt, px, pz, dangers) {
    const T = this.town;
    let respawns = 0;
    for (const p of this.list) {
      if (p.state === 'off') { if (respawns++ < 3) this.place(p, px, pz, 70, 150); continue; }
      p.t += dt;
      const d2 = (p.x - px) ** 2 + (p.z - pz) ** 2;
      if (d2 > 175 * 175 && (p.state === 'walk')) { p.state = 'off'; continue; }
      if (p.state === 'walk' || p.state === 'return') {
        if (d2 < 60 * 60) this.lookOut(p, dangers);
        if (p.state !== 'walk' && p.state !== 'return') continue;
        p.phase += dt * p.speed * 5.2;
        if (p.state === 'walk') {
          p.s += p.dir * p.speed * dt;
          const q = this.ringAt(p.ring, p.s, this._p);
          p.x = q.x; p.z = q.z;
          const want = Math.atan2(q.hx * p.dir, q.hz * p.dir);
          p.yaw += wrapAngle(want - p.yaw) * Math.min(1, dt * 8);
          if (Math.random() < dt * 0.02) p.dir = -p.dir;
        } else {
          const dx = p.tx - p.x, dz = p.tz - p.z, d = Math.hypot(dx, dz);
          if (d < 0.3) { p.state = 'walk'; p.s = this.ringS(p.ring, p.x, p.z); }
          else { p.x += (dx / d) * p.speed * 1.3 * dt; p.z += (dz / d) * p.speed * 1.3 * dt; p.yaw += wrapAngle(Math.atan2(dx, dz) - p.yaw) * Math.min(1, dt * 8); }
        }
        p.y = T.groundAt(p.x, p.z).h;
        p.roll = Math.sin(p.phase) * 0.13; p.pitch = 0.05;
        p.bob = Math.abs(Math.sin(p.phase)) * 0.09;
        p.squash *= Math.exp(-8 * dt);
      } else if (p.state === 'dive' || p.state === 'bonk') {
        p.vy -= 16 * dt;
        p.x += p.vx * dt; p.y += p.vy * dt; p.z += p.vz * dt;
        if (p.state === 'dive') { p.pitch += (1.45 - p.pitch) * Math.min(1, dt * 7); p.roll *= Math.exp(-6 * dt); }
        else { p.pitch += p.wp * dt; p.roll += p.wr * dt; }
        const g = T.groundAt(p.x, p.z);
        if (this.blockedAt(p.x, p.z)) { p.x -= p.vx * dt; p.z -= p.vz * dt; p.vx *= -0.3; p.vz *= -0.3; }
        if (p.y <= g.h && p.vy < 0) {
          p.y = g.h;
          if (p.state === 'bonk' && p.vy < -4) { p.vy *= -0.35; p.vx *= 0.6; p.vz *= 0.6; p.wp *= 0.5; p.wr *= 0.5; p.squash = 0.3; this.events.push({ t: 'flop', x: p.x, z: p.z }); }
          else {
            p.state = p.state === 'bonk' ? 'dizzy' : 'down'; p.t = 0;
            p.vx = p.vy = p.vz = 0; p.squash = 0.25;
            p.landPitch = p.state === 'dizzy' ? -1.5 : 1.45;
            if (p.state === 'dizzy') this.events.push({ t: 'flop', x: p.x, z: p.z });
          }
        }
        p.bob = 0;
      } else if (p.state === 'down' || p.state === 'dizzy') {
        const lie = p.state === 'dizzy' ? 2.6 : 0.9;
        p.pitch += (p.landPitch - p.pitch) * Math.min(1, dt * 10);
        p.roll *= Math.exp(-10 * dt);
        p.squash *= Math.exp(-6 * dt);
        if (p.t > lie) { p.state = 'getup'; p.t = 0; }
      } else if (p.state === 'getup') {
        p.pitch *= Math.exp(-7 * dt); p.roll = 0;
        if (p.t > 0.55) {
          p.state = 'return'; p.t = 0; p.pitch = 0;
          const s = this.ringS(p.ring, p.x, p.z);
          const q = this.ringAt(p.ring, s, this._p);
          p.tx = q.x; p.tz = q.z;
        }
      }
    }
  }

  // see a car coming? jump!
  lookOut(p, dangers) {
    for (const c of dangers) {
      const vx = c.vel.x, vz = c.vel.z, sp2 = vx * vx + vz * vz;
      const rx = p.x - c.pos.x, rz = p.z - c.pos.z;
      const r2 = rx * rx + rz * rz;
      if (r2 > 900) continue;
      if (Math.abs(c.pos.y - p.y) > 2.2) continue;
      const touch = c.r + 0.45;
      // contact (from any circle of the car)
      for (const [cx, cz] of c.circles()) {
        if ((p.x - cx) ** 2 + (p.z - cz) ** 2 < touch * touch && sp2 > 2) { this.bonk(p, c); return; }
      }
      if (sp2 < 16) continue;
      const tStar = clamp((rx * vx + rz * vz) / sp2, 0, 1.15);
      const cx = rx - vx * tStar, cz = rz - vz * tStar;
      if (cx * cx + cz * cz < 3.2 * 3.2 && tStar > 0) { this.dive(p, c); return; }
    }
  }

  dive(p, c) {
    const sp = Math.hypot(c.vel.x, c.vel.z) || 1;
    const ux = c.vel.x / sp, uz = c.vel.z / sp;
    const rx = p.x - c.pos.x, rz = p.z - c.pos.z;
    let side = (ux * rz - uz * rx) >= 0 ? 1 : -1; // which side of the car's path we're on
    let dx = -uz * side, dz = ux * side;
    if (this.blockedAt(p.x + dx * 3.5, p.z + dz * 3.5)) { dx = -dx; dz = -dz; }
    p.state = 'dive'; p.t = 0;
    const power = 6.2 + Math.random() * 1.5;
    p.vx = dx * power + ux * 1.5; p.vz = dz * power + uz * 1.5; p.vy = 5.2;
    p.yaw = Math.atan2(dx, dz);
    this.events.push({ t: 'eek', x: p.x, z: p.z, voice: SPECIES[p.sp].voice });
  }

  bonk(p, c) {
    p.state = 'bonk'; p.t = 0;
    const sp = Math.hypot(c.vel.x, c.vel.z);
    p.vx = c.vel.x * 0.9 + (Math.random() - 0.5) * 3; p.vz = c.vel.z * 0.9 + (Math.random() - 0.5) * 3;
    p.vy = 5 + Math.min(sp, 30) * 0.22;
    p.wp = -(6 + Math.random() * 6); p.wr = (Math.random() - 0.5) * 8;
    this.events.push({ t: 'bonk', x: p.x, z: p.z, s: sp, voice: SPECIES[p.sp].voice, car: c });
  }

  dizzy() { return this.list.filter((p) => p.state === 'dizzy'); }

  // Townsfolk within 130 m that are on screen or in the shadow box (cull.js), shadow box first.
  render(cam, cull) {
    const runs = this._runs || (this._runs = this.meshes.map(() => [[], []]));
    for (const r of runs) { r[0].length = 0; r[1].length = 0; }
    for (const p of this.list) {
      if (p.state === 'off') continue;
      const dx = p.x - cam.x, dz = p.z - cam.z;
      if (dx * dx + dz * dz > 130 * 130) continue;
      const r = this.meshes[p.sp].userData.r;
      const inS = !cull || cull.shadow(p.x, p.y, p.z, r);
      if (!inS && !cull.view(p.x, p.y, p.z, r)) continue;
      runs[p.sp][inS ? 0 : 1].push(p);
    }
    this.meshes.forEach((m, k) => {
      const cap = m.instanceMatrix.count;
      let i = 0;
      for (const run of runs[k]) {
        for (const p of run) {
          if (i >= cap) break;
          const lying = Math.min(1, Math.abs(p.pitch) / 1.4);
          _e.set(p.pitch, p.yaw, p.roll, 'YXZ'); _q.setFromEuler(_e);
          const sq = p.squash || 0;
          _s.set(1 + sq * 0.4, 1 - sq, 1 + sq * 0.4);
          _v.set(p.x, p.y + (p.bob || 0) + lying * 0.42, p.z);
          _m4.compose(_v, _q, _s);
          m.setMatrixAt(i, _m4); m.setColorAt(i, p.color); i++;
        }
        if (run === runs[k][0]) m.userData.shadowCount = i;
      }
      m.count = i;
      if (i) {
        m.instanceMatrix.clearUpdateRanges(); m.instanceMatrix.addUpdateRange(0, i * 16); m.instanceMatrix.needsUpdate = true;
        m.instanceColor.clearUpdateRanges(); m.instanceColor.addUpdateRange(0, i * 3); m.instanceColor.needsUpdate = true;
      }
    });
  }
}
