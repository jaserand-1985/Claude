// Getting around Fluffington: road distances over the junction graph, routes, and the AI driver
// used by rival racers and the plush cops.
import { LX, P, N, HR, nodeKey } from './town.js';
import { clamp, wrapAngle, lerp } from './util.js';

export class Nav {
  constructor(town) {
    this.town = town;
    this.list = [...town.nodes.values()];
    this.list.forEach((n, i) => { n.idx = i; });
  }

  // The junctions that bound a position: one inside a junction, two along a road, else the block corners.
  anchors(x, z) {
    if (!Number.isFinite(x + z)) return []; // nowhere (a bad number): no junctions, rather than a crash
    const T = this.town;
    const fx = x / P + N / 2, fz = z / P + N / 2;
    const ri = Math.round(fx), rj = Math.round(fz);
    const onX = Math.abs(z - LX(rj)) < HR + 1.5, onZ = Math.abs(x - LX(ri)) < HR + 1.5;
    if (onX && onZ) { const n = T.nodes.get(nodeKey(ri, rj)); if (n) return [n]; }
    if (onX) { const i0 = Math.floor(fx); const s = T.segBetween(i0, rj, i0 + 1, rj); if (s) return [s.a, s.b]; }
    if (onZ) { const j0 = Math.floor(fz); const s = T.segBetween(ri, j0, ri, j0 + 1); if (s) return [s.a, s.b]; }
    const out = [];
    const bi = Math.floor(fx), bj = Math.floor(fz);
    for (const [i, j] of [[bi, bj], [bi + 1, bj], [bi, bj + 1], [bi + 1, bj + 1]]) { const n = T.nodes.get(nodeKey(i, j)); if (n) out.push(n); }
    if (!out.length) { const n = T.nearestNode(x, z); if (n) out.push(n); }
    return out;
  }

  // both points on the same straight stretch of road?
  sameRoad(x0, z0, x1, z1) {
    const fx0 = x0 / P + N / 2, fz0 = z0 / P + N / 2;
    const ri = Math.round(fx0), rj = Math.round(fz0);
    if (Math.abs(x0 - LX(ri)) < HR && Math.abs(x1 - LX(ri)) < HR) {
      const za = Math.min(z0, z1), zb = Math.max(z0, z1);
      for (let z = za; z < zb; z += 10) if (!this.town.roadAlongZ(ri, z)) return false;
      return true;
    }
    if (Math.abs(z0 - LX(rj)) < HR && Math.abs(z1 - LX(rj)) < HR) {
      const xa = Math.min(x0, x1), xb = Math.max(x0, x1);
      for (let x = xa; x < xb; x += 10) if (!this.town.roadAlongX(rj, x)) return false;
      return true;
    }
    return false;
  }

  // Road distances from every junction to (x, z) (Dijkstra; the graph is tiny).
  field(x, z) {
    const n = this.list.length, D = new Float32Array(n).fill(1e9), done = new Uint8Array(n);
    const anchors = this.anchors(x, z);
    for (const a of anchors) D[a.idx] = Math.min(D[a.idx], Math.hypot(a.x - x, a.z - z));
    for (let it = 0; it < n; it++) {
      let bi = -1, bd = 1e9;
      for (let i = 0; i < n; i++) if (!done[i] && D[i] < bd) { bd = D[i]; bi = i; }
      if (bi < 0) break;
      done[bi] = 1;
      const a = this.list[bi];
      for (const s of a.segs) { const b = s.a === a ? s.b : s.a; const nd = bd + s.len; if (nd < D[b.idx]) D[b.idx] = nd; }
    }
    return { D, x, z, anchors: new Set(anchors) };
  }

  dist(F, x, z) {
    let best = 1e9;
    for (const a of this.anchors(x, z)) best = Math.min(best, Math.hypot(a.x - x, a.z - z) + F.D[a.idx]);
    const direct = Math.hypot(F.x - x, F.z - z);
    if (direct < best && (direct < 14 || this.sameRoad(x, z, F.x, F.z))) best = direct;
    return best;
  }

  // Waypoints from (x, z) to the field's target along the roads.
  route(F, x, z, fx, fz, out = []) {
    out.length = 0;
    let best = null, bv = 1e9;
    for (const a of this.anchors(x, z)) {
      const dx = a.x - x, dz = a.z - z, d = Math.hypot(dx, dz);
      let v = d + F.D[a.idx];
      if (d > 4 && dx * fx + dz * fz < 0) v += 30; // behind us: only when clearly better
      if (v < bv) { bv = v; best = a; }
    }
    const direct = Math.hypot(F.x - x, F.z - z);
    if (!best || (direct <= bv + 2 && (direct < 14 || this.sameRoad(x, z, F.x, F.z)))) { out.push({ x: F.x, z: F.z }); return out; }
    let n = best; out.push({ x: n.x, z: n.z, n });
    for (let guard = 0; !F.anchors.has(n) && guard < 200; guard++) {
      let nx = null, nv = 1e9;
      for (const s of n.segs) { const b = s.a === n ? s.b : s.a; const v = s.len + F.D[b.idx]; if (v < nv) { nv = v; nx = b; } }
      if (!nx) break;
      n = nx; out.push({ x: n.x, z: n.z, n });
    }
    out.push({ x: F.x, z: F.z });
    return out;
  }

  // nothing tall between two points?
  los(x0, z0, x1, z1, y = 1.5) {
    const T = this.town, d = Math.hypot(x1 - x0, z1 - z0), n = Math.ceil(d / 4), q = this._q || (this._q = []);
    for (let k = 1; k < n; k++) {
      const t = k / n, x = x0 + (x1 - x0) * t, z = z0 + (z1 - z0) * t;
      q.length = 0; T.solid.query(x, z, x, z, q);
      for (const o of q) if (o.shape === 'box' && o.top > y && o.kind !== 'rail' && x > o.minX && x < o.maxX && z > o.minZ && z < o.maxZ) return false;
    }
    return true;
  }
}

// Drives a Car along a route to a target: pure pursuit steering along the road path, corner
// braking, overtaking and getting unstuck. Used by the rival racers and the cops.
export class Driver {
  constructor(car, nav, opts = {}) {
    this.car = car; this.nav = nav;
    this.route = []; this._raw = []; this.ri = 0; this.F = null;
    this.skill = opts.skill ?? 1;        // corner speed multiplier
    this.stuckT = 0; this.revT = 0; this.replanT = 0; this.stucks = 0; this.stuckWin = 0;
    this.avoid = 0; this.direct = null; this.target = null;
    this.sx = 0; this.sz = 0; this.tx = 0; this.tz = 0;
  }
  setField(F) { this.F = F; this.replan(); }
  replan() {
    const c = this.car, R = this.route;
    R.length = 0; this.ri = 0; this.replanT = 0;
    this.sx = c.pos.x; this.sz = c.pos.z;
    if (!this.F) return;
    const raw = this.nav.route(this.F, c.pos.x, c.pos.z, Math.sin(c.heading), Math.cos(c.heading), this._raw);
    // round each corner: two points inside the junction square instead of its centre
    let px = c.pos.x, pz = c.pos.z;
    for (let k = 0; k < raw.length; k++) {
      const w = raw[k], n2 = raw[k + 1];
      if (w.n && n2) {
        const ax = w.x - px, az = w.z - pz, al = Math.hypot(ax, az);
        const bx = n2.x - w.x, bz = n2.z - w.z, bl = Math.hypot(bx, bz);
        if (al > 7 && bl > 7) {
          const turn = Math.abs(wrapAngle(Math.atan2(bx, bz) - Math.atan2(ax, az)));
          if (turn > 0.3) {
            R.push({ x: w.x - (ax / al) * 4.5, z: w.z - (az / al) * 4.5, corner: turn });
            R.push({ x: w.x + (bx / bl) * 4.5, z: w.z + (bz / bl) * 4.5 });
            px = w.x; pz = w.z;
            continue;
          }
        }
      }
      R.push({ x: w.x, z: w.z });
      px = w.x; pz = w.z;
    }
  }

  // obstacles: other cars (pos, vel)
  update(dt, obstacles) {
    const c = this.car, R = this.route;
    this.replanT += dt;
    if (!this.F || !R.length) { c.throttle = 0; c.brake = c.speed > 0.5 ? 1 : 0; c.steer = 0; c.handbrake = false; return; }
    if (this.replanT > 3) this.replan();
    const px = c.pos.x, pz = c.pos.z;
    const fx = Math.sin(c.heading), fz = Math.cos(c.heading), rx = -fz, rz = fx;
    const sp = Math.max(0, c.speed);
    // where are we along the path? advance past finished legs
    let ax = 0, az = 0, bx = 0, bz = 0, t = 0;
    for (;;) {
      const a = this.ri > 0 ? R[this.ri - 1] : null;
      ax = a ? a.x : this.sx; az = a ? a.z : this.sz;
      bx = R[this.ri].x; bz = R[this.ri].z;
      const lx = bx - ax, lz = bz - az, L2 = lx * lx + lz * lz;
      t = L2 > 1e-6 ? ((px - ax) * lx + (pz - az) * lz) / L2 : 1;
      if (t >= 1 && this.ri < R.length - 1) { this.ri++; continue; }
      break;
    }
    t = clamp(t, 0, 1);
    let qx = ax + (bx - ax) * t, qz = az + (bz - az) * t;
    if ((qx - px) ** 2 + (qz - pz) ** 2 > 14 * 14 && this.replanT > 0.5) { this.replan(); return this.update(0, obstacles); }
    // look-ahead point along the path from there
    let L = 6 + sp * 0.36, cx = qx, cz = qz, tx = bx, tz = bz;
    for (let k = this.ri; k < R.length; k++) {
      const w = R[k], d = Math.hypot(w.x - cx, w.z - cz);
      if (d >= L || k === R.length - 1) { const f = Math.min(1, L / (d || 1)); tx = cx + (w.x - cx) * f; tz = cz + (w.z - cz) * f; break; }
      L -= d; cx = w.x; cz = w.z;
    }
    if (this.direct) { tx = this.direct.x; tz = this.direct.z; }
    // dodge slower things ahead by shifting sideways
    let lane = 0, blockD = 1e9;
    for (const o of obstacles) {
      if (o === c || o === this.target) continue;
      const dx = o.pos.x - px, dz = o.pos.z - pz;
      const along = dx * fx + dz * fz;
      if (along < 1 || along > 10 + sp * 1.3) continue;
      const lat = dx * rx + dz * rz;
      if (Math.abs(lat) > 3.6) continue;
      const ov = o.vel ? o.vel.x * fx + o.vel.z * fz : 0;
      if (ov > sp - 2) continue;
      lane = lat > 0 ? -3.8 : 3.8;
      blockD = Math.min(blockD, along);
    }
    this.avoid = lerp(this.avoid, lane, 1 - Math.exp(-3 * dt));
    const ddx = tx - px, ddz = tz - pz, dl = Math.hypot(ddx, ddz) || 1;
    tx += (-ddz / dl) * this.avoid; tz += (ddx / dl) * this.avoid; // the right of (dx, dz) is (-dz, dx)
    this.tx = tx; this.tz = tz;
    const ang = wrapAngle(Math.atan2(tx - px, tz - pz) - c.heading);
    let steer = clamp(ang * 2.4, -1, 1);

    // speed: brake in time for the corners coming up
    let target = c.spec.top * (c.topMul || 1);
    let dist = Math.hypot(bx - px, bz - pz);
    const look = 40 + sp * sp / 24; // far enough ahead to brake from top speed in time
    for (let k = this.ri; k < R.length && dist < look; k++) {
      const w = R[k];
      if (w.corner) {
        const vc = (w.corner > 1.9 ? 7 : lerp(25, 12.5, clamp((w.corner - 0.3) / 1.27, 0, 1))) * this.skill;
        target = Math.min(target, Math.sqrt(vc * vc + 2 * 16 * Math.max(0, dist - 3)));
      }
      if (k + 1 < R.length) dist += Math.hypot(R[k + 1].x - w.x, R[k + 1].z - w.z);
    }
    if (Math.abs(ang) > 1.1 && sp > 8) target = Math.min(target, 8);
    if (blockD < 1e9 && Math.abs(this.avoid) < 2) target = Math.min(target, Math.max(4, blockD * 0.8));

    let thr = 0, brk = 0;
    const v = c.speed;
    if (v < target - 0.5) thr = 1; else if (v > target + 1.5) brk = clamp((v - target) / 5, 0.25, 1); else thr = 0.35;
    // stuck? back up a little, then try again
    if (this.revT > 0) {
      this.revT -= dt; thr = 0; brk = 1; steer = -this.revSteer;
    } else if (thr > 0.5 && Math.abs(v) < 1.6 && c.onGround) {
      this.stuckT += dt;
      if (this.stuckT > 1.1) { this.revT = 0.9; this.revSteer = steer || 1; this.stuckT = 0; this.stucks++; }
    } else this.stuckT = Math.max(0, this.stuckT - dt);
    this.stuckWin += dt;
    if (this.stuckWin > 12) { this.stuckWin = 0; this.stucks = 0; }
    c.steer = steer; c.throttle = thr; c.brake = brk; c.handbrake = false;
  }

  // stuck too often: the caller puts the car back on the road
  get hopeless() { return this.stucks >= 3 || this.car.sunk; }
  unstick() {
    const c = this.car;
    const n = this.nav.town.nearestNode(c.pos.x, c.pos.z);
    if (!n) return;
    // face along the road that leads towards the target
    let best = n.adj[0], bv = 1e9;
    if (this.F) for (const a of n.adj) { const v = this.F.D[a.idx]; if (v < bv) { bv = v; best = a; } }
    c.place(n.x, n.z, Math.atan2(best.x - n.x, best.z - n.z));
    c.sunk = false; this.stucks = 0; this.stuckT = 0; this.revT = 0;
    this.replan();
  }
}
