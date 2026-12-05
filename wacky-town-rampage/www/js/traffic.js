// Fluffington's traffic: plush sedans, taxis, vans and buses that keep to the right, stop at red
// lights, queue behind each other, honk when you're in the way, and go spinning when shoved.
import * as THREE from 'three';
import { buildCarGeometry, CARS, Car } from './vehicles.js';
import { HR, WATER_Y } from './town.js';
import { clamp, wrapAngle, DynamicGrid } from './util.js';
import { shadowPrefix, modelRadius } from './cull.js';

export const KINDS = [
  { model: 'sedan', weight: 5, colors: ['#7fc8f0', '#f7a1c4', '#8fd6b4', '#b39ddb', '#ffb38a', '#f2c14e', '#e8735a', '#9ad0ec', '#fff1d6', '#6fb98f', '#c3aed6'] },
  { model: 'sedan', taxi: true, weight: 1.4, colors: ['#ffd23f'] },
  { model: 'van', weight: 2, colors: ['#f2c14e', '#e84a5f', '#7fc8f0', '#fff3dc', '#90be6d', '#f4978e'] },
  { model: 'bus', weight: 0.7, colors: ['#f2a541', '#e84a5f', '#2a9d8f'] }
];
const LANE = 3;
const _m4 = new THREE.Matrix4(), _q = new THREE.Quaternion(), _e = new THREE.Euler(0, 0, 0, 'YXZ'), _v = new THREE.Vector3(), _s = new THREE.Vector3(1, 1, 1);

class TCar {
  constructor(kind, built, town) {
    this.kind = kind; this.town = town;
    this.spec = CARS[KINDS[kind].model];
    this.L = built.L; this.W = built.W;
    this.r = this.W * 0.5; this.half = Math.max(0.2, this.L * 0.5 - this.r * 0.9);
    this.mass = this.spec.mass;
    this.pos = new THREE.Vector3(); this.vel = new THREE.Vector3();
    this.heading = 0; this.yawRate = 0; this.squashV = 0; this.rollV = 0; this.pitch = 0; this.roll = 0;
    this.events = []; this.color = new THREE.Color();
    this.state = 'off'; this.speed = 0; this.cruise = 12;
    this.A = null; this.B = null; this.C = null; this.phase = 'lane'; this.s = 0; this.u = 0;
    this.E = { x: 0, z: 0 }; this.Q = { x: 0, z: 0 }; this.X = { x: 0, z: 0 }; this.turn = 'straight';
    this.t = 0; this.waitT = 0; this.ghostT = 0; this.honkT = 0; this.blockedBy = null; this.onGround = true;
  }
  circles() {
    const fx = Math.sin(this.heading), fz = Math.cos(this.heading);
    return [[this.pos.x + fx * this.half, this.pos.z + fz * this.half], [this.pos.x - fx * this.half, this.pos.z - fz * this.half]];
  }
}
// knocked-loose traffic slides and bounces off walls just like the player's car
TCar.prototype.collideStatic = Car.prototype.collideStatic;
TCar.prototype.hitStatic = Car.prototype.hitStatic;

function dir(A, B) { const dx = B.x - A.x, dz = B.z - A.z, l = Math.hypot(dx, dz) || 1; return { x: dx / l, z: dz / l, l }; }

export class Traffic {
  constructor(town, scene, mats, count) {
    this.town = town; this.count = count;
    this.cars = [];
    this.meshes = KINDS.map((K) => {
      const built = buildCarGeometry(K.model, '#ffffff', { tint: true, wheels: true, taxi: !!K.taxi });
      const m = new THREE.InstancedMesh(built.geo, mats.tint, count);
      m.name = 'traffic:' + K.model;
      m.count = 0; m.castShadow = true; m.receiveShadow = true; m.frustumCulled = false;
      m.instanceMatrix.setUsage(THREE.DynamicDrawUsage);
      m.setColorAt(0, new THREE.Color()); m.instanceColor.setUsage(THREE.DynamicDrawUsage);
      shadowPrefix(m); m.userData.r = modelRadius(m.geometry);
      scene.add(m);
      return { m, built };
    });
    const wsum = KINDS.reduce((a, k) => a + k.weight, 0);
    for (let i = 0; i < count; i++) {
      let r = ((i * 0.6180339887) % 1) * wsum, k = 0;
      while (r > KINDS[k].weight) { r -= KINDS[k].weight; k++; }
      const c = new TCar(k, this.meshes[k].built, town);
      c.color.set(KINDS[k].colors[i % KINDS[k].colors.length]);
      this.cars.push(c);
    }
    this.segs = town.segs;
    this.grid = new DynamicGrid(14);
    this.events = [];
    this.frustum = new THREE.Frustum(); this._pm = new THREE.Matrix4();
    this._near = [];
  }

  // ------------------------------------------------------------ lanes
  laneStart(A, B) { const d = dir(A, B); return { x: A.x + d.x * HR - d.z * LANE, z: A.z + d.z * HR + d.x * LANE, d }; }
  pickNext(c) {
    const A = c.A, B = c.B, opts = B.adj.filter((n) => n !== A);
    if (!opts.length) return A;
    const d = dir(A, B);
    // prefer going straight on
    const straight = opts.find((n) => { const e = dir(B, n); return e.x * d.x + e.z * d.z > 0.9; });
    if (straight && Math.random() < 0.5) return straight;
    return opts[Math.floor(Math.random() * opts.length)];
  }
  enterLane(c, A, B) {
    c.A = A; c.B = B; c.C = this.pickNext(c); c.phase = 'lane'; c.s = 0;
    const d = dir(A, B), e = dir(B, c.C);
    const cr = d.x * e.z - d.z * e.x; // >0: the new direction is to the driver's right
    c.turn = d.x * e.x + d.z * e.z > 0.9 ? 'straight' : d.x * e.x + d.z * e.z < -0.9 ? 'uturn' : cr > 0 ? 'right' : 'left';
    c.laneLen = d.l - 2 * HR;
  }
  startTurn(c) {
    const B = c.B, d = dir(c.A, B), e = dir(B, c.C);
    // entry and exit points on the right-hand lanes, control point where the lanes cross
    c.E = { x: B.x - d.x * HR - d.z * LANE, z: B.z - d.z * HR + d.x * LANE };
    c.X = { x: B.x + e.x * HR - e.z * LANE, z: B.z + e.z * HR + e.x * LANE };
    if (c.turn === 'uturn') c.Q = { x: B.x + d.x * 2, z: B.z + d.z * 2 };
    else if (c.turn === 'straight') c.Q = { x: (c.E.x + c.X.x) / 2, z: (c.E.z + c.X.z) / 2 };
    else c.Q = { x: B.x - d.z * LANE - e.z * LANE, z: B.z + d.x * LANE + e.x * LANE };
    c.phase = 'turn'; c.u = 0;
  }
  // position/tangent on the junction curve
  bez(c, u, out) {
    const a = (1 - u) * (1 - u), b = 2 * (1 - u) * u, d = u * u;
    out.x = a * c.E.x + b * c.Q.x + d * c.X.x; out.z = a * c.E.z + b * c.Q.z + d * c.X.z;
    out.tx = 2 * (1 - u) * (c.Q.x - c.E.x) + 2 * u * (c.X.x - c.Q.x);
    out.tz = 2 * (1 - u) * (c.Q.z - c.E.z) + 2 * u * (c.X.z - c.Q.z);
    return out;
  }

  // ------------------------------------------------------------ spawning
  spawn(c, px, pz, minR, maxR, cam) {
    for (let tries = 0; tries < 40; tries++) {
      const seg = this.segs[Math.floor(Math.random() * this.segs.length)];
      const fwd = Math.random() < 0.5;
      const A = fwd ? seg.a : seg.b, B = fwd ? seg.b : seg.a;
      const st = this.laneStart(A, B);
      const s = 3 + Math.random() * (seg.len - 2 * HR - 12);
      const x = st.x + st.d.x * s, z = st.z + st.d.z * s;
      const d = Math.hypot(x - px, z - pz);
      if (d < minR || d > maxR) continue;
      if (cam && d < 150 && this.frustum.containsPoint(_v.set(x, 1, z))) continue;
      let clash = false;
      for (const o of this.cars) if (o !== c && o.state !== 'off' && (o.pos.x - x) ** 2 + (o.pos.z - z) ** 2 < 15 * 15) { clash = true; break; }
      if (clash) continue;
      this.enterLane(c, A, B); c.s = s;
      c.state = 'drive'; c.speed = 6 + Math.random() * 4; c.cruise = (c.kind === 3 ? 10 : 11.5) + Math.random() * 2.5;
      c.yawRate = 0; c.pitch = 0; c.roll = 0; c.t = 0; c.waitT = 0; c.ghostT = 0;
      c.color.set(KINDS[c.kind].colors[Math.floor(Math.random() * KINDS[c.kind].colors.length)]);
      this.placeOnLane(c, 0);
      return true;
    }
    return false;
  }
  placeOnLane(c, dt) {
    let x, z, hx, hz;
    if (c.phase === 'lane') {
      const st = this.laneStart(c.A, c.B);
      x = st.x + st.d.x * c.s; z = st.z + st.d.z * c.s; hx = st.d.x; hz = st.d.z;
    } else {
      const o = this.bez(c, c.u, this._b || (this._b = {}));
      x = o.x; z = o.z; hx = o.tx; hz = o.tz;
    }
    const h = Math.atan2(hx, hz);
    c.yawRate = c._lh !== undefined && dt > 0 ? wrapAngle(h - c._lh) / dt : 0;
    c.heading = h; c._lh = h;
    c.pos.set(x, this.town.groundAt(x, z).h, z);
    c.vel.set(Math.sin(h) * c.speed, 0, Math.cos(h) * c.speed);
  }

  reset(px, pz, cam) {
    this.updateFrustum(cam);
    for (const c of this.cars) { c.state = 'off'; }
    for (const c of this.cars) this.spawn(c, px, pz, 30, 200, null);
  }
  updateFrustum(cam) {
    if (!cam) return;
    cam.updateMatrixWorld();
    this._pm.multiplyMatrices(cam.projectionMatrix, cam.matrixWorldInverse);
    this.frustum.setFromProjectionMatrix(this._pm);
  }

  // ------------------------------------------------------------ simulation
  // dyn: the player's car, rivals and cops (things traffic should stop for)
  update(dt, t, px, pz, cam, dyn) {
    const T = this.town, G = this.grid;
    this.updateFrustum(cam);
    G.clear();
    for (const c of this.cars) if (c.state !== 'off') G.add(c, c.pos.x, c.pos.z);
    for (const d of dyn) G.add(d, d.pos.x, d.pos.z);
    const near = this._near;
    let spawns = 0;
    for (const c of this.cars) {
      if (c.state === 'off') { if (spawns++ < 2) this.spawn(c, px, pz, 90, 210, cam); continue; }
      c.t += dt;
      const dist2 = (c.pos.x - px) ** 2 + (c.pos.z - pz) ** 2;
      // recycle cars that are far away (or long-parked wrecks out of sight)
      if (dist2 > 235 * 235 || ((c.state === 'parked') && dist2 > 70 * 70 && !this.frustum.containsPoint(c.pos))) { c.state = 'off'; continue; }
      if (c.state === 'drive') this.drive(c, dt, t, G, near);
      else this.loose(c, dt);
    }
  }

  drive(c, dt, t, G, near) {
    const T = this.town;
    let vt = c.cruise;
    const turnV = c.turn === 'straight' ? c.cruise : c.turn === 'right' ? 5 : c.turn === 'left' ? 6.5 : 3.5;
    if (c.phase === 'lane') {
      const rem = c.laneLen - c.s;
      vt = Math.min(vt, Math.sqrt(turnV * turnV + 2 * 3.5 * Math.max(0, rem)));
      if (c.B.deg >= 3) {
        const sig = T.signal(c.B, c.A.i === c.B.i ? 'z' : 'x', t);
        if (sig === 'r' || (sig === 'a' && rem > 7)) {
          if (rem > -0.5) vt = Math.min(vt, rem < 0.6 ? 0 : Math.sqrt(2 * 4.5 * Math.max(0, rem - 0.6)));
        }
      }
    } else vt = turnV;
    // queue behind whatever is ahead
    const fx = Math.sin(c.heading), fz = Math.cos(c.heading);
    const look = 7 + c.speed * 1.3 + c.L * 0.5;
    near.length = 0; G.query(c.pos.x + fx * look * 0.5, c.pos.z + fz * look * 0.5, look * 0.6 + 3, near);
    let block = 1e9, by = null;
    if (c.ghostT > 0) c.ghostT -= dt;
    for (const o of near) {
      if (o === c) continue;
      const isTraffic = o instanceof TCar;
      if (isTraffic && c.ghostT > 0) continue;
      const dx = o.pos.x - c.pos.x, dz = o.pos.z - c.pos.z;
      const along = dx * fx + dz * fz;
      if (along <= 0 || along > look) continue;
      const lat = Math.abs(dx * fz - dz * fx);
      if (lat > (o.W || 2.2) * 0.5 + 1.4) continue;
      const gap = along - c.L * 0.5 - (o.L || 4.4) * 0.5;
      if (gap < block) { block = gap; by = o; }
    }
    if (by) vt = Math.min(vt, Math.max(0, (block - 2.2) * 1.1));
    // stuck behind something for ages (a jam in a junction): squeeze through
    if (c.speed < 0.4 && by) {
      c.waitT += dt;
      if (!(by instanceof TCar)) {
        c.honkT -= dt;
        if (c.waitT > 1.2 && c.honkT <= 0) { this.events.push({ t: 'honk', x: c.pos.x, z: c.pos.z, kind: c.kind }); c.honkT = 3 + Math.random() * 2; }
      } else if (c.waitT > 5) { c.ghostT = 2.5; c.waitT = 0; }
    } else c.waitT = 0;
    const acc = vt > c.speed ? 3.2 : (by && block < 6 ? 14 : 7.5);
    c.speed = vt > c.speed ? Math.min(vt, c.speed + acc * dt) : Math.max(vt, c.speed - acc * dt);
    let adv = c.speed * dt;
    if (c.phase === 'lane') {
      c.s += adv;
      if (c.s >= c.laneLen) { adv = c.s - c.laneLen; this.startTurn(c); }
      else adv = 0;
    }
    if (c.phase === 'turn' && adv > 0) {
      const o = this.bez(c, c.u, this._b || (this._b = {}));
      c.u += adv / (Math.hypot(o.tx, o.tz) || 1);
      if (c.u >= 1) {
        const A = c.B, B = c.C;
        this.enterLane(c, A, B);
        c.s = 0;
      }
    }
    this.placeOnLane(c, dt);
    c.roll = clamp(-c.yawRate * c.speed * 0.004, -0.08, 0.08);
    c.pitch = 0;
  }

  // a shove turns a driver into a passenger: slide, spin, bump walls, then sit there dazed
  knock(c) {
    if (c.state === 'drive') { c.state = 'loose'; c._lh = undefined; c.events.push({ t: 'knock' }); }
    else if (c.state === 'dazed' || c.state === 'parked') c.state = 'loose';
    c.t = 0;
  }
  loose(c, dt) {
    if (c.state === 'loose') {
      const sp = Math.hypot(c.vel.x, c.vel.z);
      const ns = Math.max(0, sp - 7 * dt);
      if (sp > 1e-4) { c.vel.x *= ns / sp; c.vel.z *= ns / sp; }
      c.yawRate *= Math.exp(-2.2 * dt);
      c.heading = wrapAngle(c.heading + c.yawRate * dt);
      c.pos.x += c.vel.x * dt; c.pos.z += c.vel.z * dt;
      const g = this.town.groundAt(c.pos.x, c.pos.z);
      c.pos.y = Math.max(g.h, c.pos.y - 9 * dt);
      if (g.type === 'water' && c.pos.y < WATER_Y + 0.5) { this.events.push({ t: 'splash', x: c.pos.x, z: c.pos.z }); c.state = 'off'; return; }
      c.collideStatic();
      c.roll = Math.sin(c.t * 9) * 0.1 * Math.min(1, ns / 6); c.pitch = Math.cos(c.t * 7) * 0.06 * Math.min(1, ns / 6);
      if (ns < 0.25 && Math.abs(c.yawRate) < 0.2) { c.state = 'dazed'; c.t = 0; c.vel.set(0, 0, 0); c.yawRate = 0; }
      c.speed = ns;
    } else if (c.state === 'dazed') {
      c.roll = 0; c.pitch = 0;
      if (c.t > 6) c.state = 'parked';
    }
    for (const e of c.events) if (e.t === 'hit') this.events.push({ t: 'thud', x: e.x, z: e.z, s: e.s });
    c.events.length = 0;
  }
  // cars currently on the road (for collisions)
  active() { return this.cars.filter((c) => c.state !== 'off'); }

  // Cars within 260 m that are on screen or in the shadow box (cull.js), shadow box first.
  render(camPos, cull) {
    const runs = this._runs || (this._runs = this.meshes.map(() => [[], []]));
    for (const r of runs) { r[0].length = 0; r[1].length = 0; }
    for (const c of this.cars) {
      if (c.state === 'off') continue;
      if ((c.pos.x - camPos.x) ** 2 + (c.pos.z - camPos.z) ** 2 > 260 * 260) continue;
      const r = this.meshes[c.kind].m.userData.r;
      const inS = !cull || cull.shadow(c.pos.x, c.pos.y, c.pos.z, r);
      if (!inS && !cull.view(c.pos.x, c.pos.y, c.pos.z, r)) continue;
      runs[c.kind][inS ? 0 : 1].push(c);
    }
    this.meshes.forEach((o, k) => {
      const M = o.m;
      let i = 0;
      for (const run of runs[k]) {
        for (const c of run) {
          _e.set(c.pitch, c.heading, c.roll, 'YXZ'); _q.setFromEuler(_e);
          _m4.compose(c.pos, _q, _s);
          M.setMatrixAt(i, _m4); M.setColorAt(i, c.color); i++;
        }
        if (run === runs[k][0]) M.userData.shadowCount = i;
      }
      M.count = i;
      if (i) {
        M.instanceMatrix.clearUpdateRanges(); M.instanceMatrix.addUpdateRange(0, i * 16); M.instanceMatrix.needsUpdate = true;
        M.instanceColor.clearUpdateRanges(); M.instanceColor.addUpdateRange(0, i * 3); M.instanceColor.needsUpdate = true;
      }
    });
  }

  // dazed cars get little spinning stars over them (positions for the FX system)
  dazed() { return this.cars.filter((c) => c.state === 'dazed'); }
}

export { TCar };
