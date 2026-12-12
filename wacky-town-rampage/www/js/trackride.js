// Driving on a stunt track. On the road a car's place is kept in road terms: how far along it is (s) and how
// far left of the centre line (d), with the speeds split into along (vt) and across (vb), so banked turns,
// hills and loops (upside down at the top) all drive like a flat road whose frame turns under the car.
// The road presses up on the tyres with what it takes to bend the car's path plus gravity; when that would
// have to pull instead of push (a fast crest, too slow at the top of a loop) the car leaves the road and
// flies until it meets the road again. Cushion rails keep it on the road, but a car in the air higher than they
// stand can sail over them: then it is off the track, tumbling, and once it comes down on the park floor or
// another stretch of road it is put back at its last checkpoint. (A track can also leave its edges open.)
// Also here: collisions between cars on the track, and the rivals' driver.
import { frameAt, locate, DS, F_SURF, F_RAIL, F_LOOP, F_PAD } from './trackgeo.js';
import { TYRE } from './vehicles.js';

const clamp = (v, a, b) => (v < a ? a : v > b ? b : v);
const wrap = (a) => Math.atan2(Math.sin(a), Math.cos(a));
const damp = (a, b, k, dt) => b + (a - b) * Math.exp(-k * dt);
const FLOOR = 0.6; // the park floor (car origin height when lying on it)
const RAIL_GIVE = 0.6; // the cushioned rails soak up part of a knock (so it dents and rips less)
const RAIL_TOP = 2; // the rails stand a metre high: a car in the air clear above them (its wheels this high) goes over
const LIE = 0.9; // seconds a car that fell lies where it came down before it is put back on the road
const FALL_MAX = 3.2; // ... or seconds of falling, off the track, before it is put back anyway

export class TrackRider {
  constructor(car, tr, grav, park) {
    this.car = car; this.tr = tr; this.G = grav; this.park = park;
    car.trk = this;
    this.s = 0; this.d = 0; this.alpha = 0; this.grounded = true;
    this.hint = 0; this.prevH = 0; this.padT = 0;
    this.fell = false; this.fallT = 0; this.respawned = false;
    this.off = false; this.wentOff = false; this.over = false; this.tumble = 0; this.lieY = FLOOR; this.U = {};
    this.safeS = 0; this.lastS = 0;
    this.f = [0, 0, 1]; this.n = [0, 1, 0];
    this.F = {}; this.L = {};
  }

  // put the car on the road at s, d (left of centre), facing along it at `speed`
  place(s, d, speed = 0) {
    const c = this.car, F = frameAt(this.tr, s, this.F);
    this.s = s; this.d = d; this.alpha = 0; this.grounded = true; this.fell = false; this.fallT = 0; this.padT = 0;
    this.off = false; this.over = false; this.tumble = 0;
    c.vel.set(F.Tx * speed, F.Ty * speed, F.Tz * speed);
    c.yawRate = 0; c.vy = 0; c.onGround = true; c.air = 0; c.slip = 0; c.sunk = false;
    c.pitch = c.pitchV = c.roll = c.rollV = c.squash = c.squashV = 0;
    this.pose(F, speed, 0);
    c.sync(0);
  }
  respawn(speed = 20) { this.place(this.safeS, 0, speed); this.respawned = true; }

  // world position, orientation and the numbers the rest of the game reads (heading, speed, onGround)
  pose(F, vt, vb) {
    const c = this.car, d = this.d, ca = Math.cos(this.alpha), sa = Math.sin(this.alpha);
    c.pos.set(F.x + F.Bx * d, F.y + F.By * d, F.z + F.Bz * d);
    c.vel.set(F.Tx * vt + F.Bx * vb, F.Ty * vt + F.By * vb, F.Tz * vt + F.Bz * vb);
    const f = this.f, n = this.n;
    f[0] = F.Tx * ca + F.Bx * sa; f[1] = F.Ty * ca + F.By * sa; f[2] = F.Tz * ca + F.Bz * sa;
    n[0] = F.Nx; n[1] = F.Ny; n[2] = F.Nz;
    this.heading();
    c.speed = vt * ca + vb * sa;
    c.vy = c.vel.y; c.onGround = true;
  }
  heading() {
    const f = this.f;
    if (f[0] * f[0] + f[2] * f[2] > 0.04) this.car.heading = Math.atan2(f[0], f[2]);
  }

  step(dt) {
    const c = this.car;
    // a bad number must never strand a car: put it back at the last checkpoint
    if (!Number.isFinite(this.s + this.d + this.alpha + c.pos.x + c.pos.y + c.pos.z + c.vel.x + c.vel.y + c.vel.z + c.yawRate)) this.respawn();
    c.abilityTick(dt);
    if (this.padT > 0) { this.padT -= dt; c.boost = Math.max(c.boost, 1.12); c.boostAcc = Math.max(c.boostAcc, 2.4); }
    if (this.fell) this.lying(dt);
    else {
      if (this.grounded && !c.onGround) this.leave(c.vy); // a Spring Jump or a Sprinkle Blast threw it up
      if (this.grounded) this.ground(dt); else this.air(dt);
    }
    c.springs(dt, c.speed);
  }

  // ---- on the road
  ground(dt) {
    const c = this.car, G = this.G, tr = this.tr;
    let F = frameAt(tr, this.s, this.F);
    let vt = c.vel.x * F.Tx + c.vel.y * F.Ty + c.vel.z * F.Tz;
    let vb = c.vel.x * F.Bx + c.vel.y * F.By + c.vel.z * F.Bz;
    // how hard the road presses on the tyres, in g: bending the path towards the road's up takes vt^2 kn
    const load = (vt * vt * F.kn + G * F.Ny) / G;
    if (load < 0) { this.leave(0); this.air(dt); return; }
    // gravity along and across the road (down hills, down a banked turn's slope)
    vt -= G * F.Ty * dt; vb -= G * F.By * dt;
    const ca = Math.cos(this.alpha), sa = Math.sin(this.alpha);
    c.drive(dt, vt * ca + vb * sa, vt * sa - vb * ca, clamp(load, 0.45, 1.6), 0);
    const vf = c._vf, vl = c._vl;
    vt = vf * ca + vl * sa; vb = vf * sa - vl * ca;
    if (F.fl & F_LOOP) { // loops hold the car in line (it can't see where it's going up there)
      vb *= 1 - Math.min(1, 3 * dt);
      c.yawRate += (-this.alpha * 5 - c.yawRate) * Math.min(1, 6 * dt);
    }
    // along the road: the centre line moves faster than the car on the inside of a turn
    const ds = (vt * dt) / Math.max(0.3, 1 - this.d * F.kg), turn = F.kg * ds;
    const ct = Math.cos(turn), st = Math.sin(turn);
    const vt2 = vt * ct + vb * st; vb = vb * ct - vt * st; vt = vt2; // the road turns under the car
    this.alpha = wrap(this.alpha + c.yawRate * dt - turn);
    this.d += vb * dt;
    this.s += ds;
    if (this.s < 0) { this.s = 0; if (vt < 0) vt = -vt * 0.3; }
    if (this.s > tr.len - 1) { this.s = tr.len - 1; if (vt > 0) { this.bump(vt, 'wall', F.Tx, F.Ty, F.Tz); vt = -vt * 0.3; } }
    F = frameAt(tr, this.s, this.F);
    if (!(F.fl & F_SURF)) { this.pose(F, vt, vb); this.leave(0); return; } // off the lip of a gap
    // the edges: cushioned rails, or off the side
    const ext = c.W * 0.5 * Math.abs(Math.cos(this.alpha)) + c.L * 0.5 * Math.abs(Math.sin(this.alpha));
    const lim = F.hw - ext, sd = Math.sign(this.d);
    // running along a rail turns the nose to run with it
    if (F.fl & F_RAIL && Math.abs(this.d) > lim - 0.5 && this.alpha * sd > 0) this.alpha -= sd * Math.min(Math.abs(this.alpha), dt * (0.6 + Math.abs(vt) * 0.05));
    if (Math.abs(this.d) > lim) {
      if (F.fl & F_RAIL) {
        this.d = sd * lim;
        const out = vb * sd;
        if (out > 0) {
          vb -= sd * out * 1.3; vt *= 1 - Math.min(0.25, out * 0.012);
          c.yawRate += -sd * Math.sign(vt) * Math.min(2, out * 0.25); // the rail turns the nose back in
          c.rollV -= sd * out * 0.04; c.squashV -= out * 0.1;
          if (out > 2.5) this.bump(out * RAIL_GIVE, 'rail', F.Bx * sd, F.By * sd, F.Bz * sd);
        }
      } else if (Math.abs(this.d) > F.hw + 0.4) { // over the edge, and clear of it
        this.pose(F, vt, vb + sd * 1.5); this.leave(0); this.goOff(sd, vb * sd);
        return;
      }
    }
    if (F.fl & F_PAD && !this.padT) { this.padT = 1.3; c.events.push({ t: 'pad' }); }
    this.pose(F, vt, vb);
    c.surface = 'road'; c.air = 0;
    this.lastS = this.s; this.hint = this.s;
  }
  // a knock of s m/s; (dx, dy, dz) points from the car's middle to where it was hit
  bump(s, kind, dx, dy, dz) {
    const c = this.car, r = kind === 'rail' ? c.W * 0.5 : c.L * 0.5;
    c.events.push({ t: 'hit', s, x: c.pos.x + dx * r, y: c.pos.y + dy * r + 0.6, z: c.pos.z + dz * r, kind });
  }

  // Off the track: over an open edge (sd: 1 left, -1 right; out: how fast it went over) or down past the road. It
  // rolls over as it falls, the way it went.
  goOff(sd, out) {
    if (this.off) return;
    this.off = true; this.wentOff = true;
    this.tumble = -sd * clamp(1.2 + out * 0.35, 1.2, 4.5);
  }

  // leave the road with the current velocity, plus a pop up off it (a jump, a blast)
  leave(pop) {
    const c = this.car, n = this.n;
    this.grounded = false; this.prevH = 0.02; this.hint = this.s;
    if (pop > 0) { c.vel.x += n[0] * pop; c.vel.y += n[1] * pop; c.vel.z += n[2] * pop; }
    c.onGround = false; c.air = 0; c.vy = c.vel.y;
  }

  // ---- in the air
  air(dt) {
    const c = this.car, G = this.G, f = this.f, n = this.n, L = this.L;
    c.air += dt;
    c.vel.y -= G * dt;
    c.vel.multiplyScalar(1 - 0.01 * dt);
    c.pos.x += c.vel.x * dt; c.pos.y += c.vel.y * dt; c.pos.z += c.vel.z * dt;
    c.vy = c.vel.y; c.slip = 0;
    // a little air control: the nose turns round the car's up
    c.yawRate = damp(c.yawRate, c.steer * 1.4, 3, dt);
    rot(f, n, c.yawRate * dt);
    // find the road under (or around) the car, and turn the car to meet it
    locate(this.tr, c.pos.x, c.pos.y, c.pos.z, this.hint, 40, 90, L);
    let ux = 0, uy = 1, uz = 0;
    if (L.s >= 0 && L.dist < 45) {
      this.hint = L.s; this.s = L.s;
      if (L.h > -1) { ux = L.Nx; uy = L.Ny; uz = L.Nz; }
      // well below the road (beside it, or under the far side of a gap it fell short of): off the track
      if (!this.off && L.h < -3 && L.fl & F_SURF) this.goOff(Math.sign(L.d) || 1, Math.abs(c.vel.x * L.Bx + c.vel.y * L.By + c.vel.z * L.Bz));
      // the rails: a car flung sideways into them bounces back in, unless it gets to them higher in the air than
      // they stand: then over it goes (and stays over, even once it drops below their top)
      const lim = L.hw - 1.1;
      if (Math.abs(L.d) <= lim) this.over = false;
      else if (!this.off && !this.over && L.fl & F_RAIL && L.h >= RAIL_TOP) this.over = true;
      if (!this.off && !this.over && L.fl & F_RAIL && L.h > -0.5 && L.h < RAIL_TOP && Math.abs(L.d) > lim) {
        const sd = Math.sign(L.d), back = Math.abs(L.d) - lim;
        c.pos.x -= L.Bx * back * sd; c.pos.y -= L.By * back * sd; c.pos.z -= L.Bz * back * sd;
        const out = (c.vel.x * L.Bx + c.vel.y * L.By + c.vel.z * L.Bz) * sd;
        if (out > 0) { c.vel.x -= L.Bx * out * sd * 1.3; c.vel.y -= L.By * out * sd * 1.3; c.vel.z -= L.Bz * out * sd * 1.3; if (out > 2.5) this.bump(out * RAIL_GIVE, 'rail', L.Bx * sd, L.By * sd, L.Bz * sd); }
        L.d = sd * lim;
      }
      if (L.h <= 0 && L.h > -2.5 && Math.abs(L.d) < (this.over ? lim : L.hw + 0.3) && (L.fl & F_SURF)) {
        const vn = c.vel.x * L.Nx + c.vel.y * L.Ny + c.vel.z * L.Nz;
        if (this.prevH > -0.6) {
          if (vn < 0.5) {
            if (this.off) this.downOn(c.pos.x - L.Nx * L.h, c.pos.y - L.Ny * L.h, c.pos.z - L.Nz * L.h); // off the track is off: no landing back on it
            else this.land(L, -vn);
            return;
          }
        }
        else if (L.h > -2) { // came up short: off the front of the slab and down
          const vt = c.vel.x * L.Tx + c.vel.y * L.Ty + c.vel.z * L.Tz;
          if (vt > 0) { c.vel.x -= L.Tx * vt * 1.3; c.vel.y -= L.Ty * vt * 1.3; c.vel.z -= L.Tz * vt * 1.3; this.bump(vt, 'wall', L.Tx, L.Ty, L.Tz); }
        }
      }
      this.prevH = L.h;
    }
    if (this.off) {
      rot(n, f, this.tumble * dt); // tumbling over and over
      // another stretch of road right under it: it comes down on that
      const U = roadBeneath(this.tr, c.pos.x, c.pos.y, c.pos.z, this.hint, this.U);
      if (U) { this.downOn(U.x, U.y, U.z); return; }
      if (c.air > FALL_MAX) { this.respawn(); return; }
    } else turnTo(n, ux, uy, uz, 2.6 * dt);
    // keep the nose square to the up
    const fd = f[0] * n[0] + f[1] * n[1] + f[2] * n[2];
    f[0] -= n[0] * fd; f[1] -= n[1] * fd; f[2] -= n[2] * fd; norm(f);
    this.heading();
    c.speed = c.vel.x * f[0] + c.vel.y * f[1] + c.vel.z * f[2];
    c.onGround = false;
    if (c.pos.y < FLOOR) { // down on the park floor
      const impact = -c.vel.y;
      c.pos.y = FLOOR; c.vel.y = 0; c.vel.multiplyScalar(0.35);
      c.squashV -= Math.min(12, impact) * 0.5;
      c.events.push({ t: 'land', s: Math.min(impact, 14), air: 0 });
      this.fell = true; this.fallT = 0; this.lieY = FLOOR;
    }
  }
  // a car off the track comes down on a stretch of road (x, y, z on its surface): it lies there till it's put back
  downOn(x, y, z) {
    const c = this.car;
    c.pos.set(x, y, z); c.vel.set(0, 0, 0); // (on the road a car's origin is the road surface)
    c.squashV -= 5; c.events.push({ t: 'land', s: 10, air: 0 });
    this.fell = true; this.fallT = 0; this.lieY = y;
  }
  land(L, impact) {
    const c = this.car;
    this.s = L.s; this.d = clamp(L.d, -L.hw + 1, L.hw - 1);
    const vt = c.vel.x * L.Tx + c.vel.y * L.Ty + c.vel.z * L.Tz, vb = c.vel.x * L.Bx + c.vel.y * L.By + c.vel.z * L.Bz;
    const f = this.f;
    this.alpha = Math.atan2(f[0] * L.Bx + f[1] * L.By + f[2] * L.Bz, f[0] * L.Tx + f[1] * L.Ty + f[2] * L.Tz);
    c.squashV -= impact * 0.55; c.pitchV += impact * 0.15;
    c.events.push({ t: 'land', s: impact, air: c.air });
    this.grounded = true; this.prevH = 0;
    frameAt(this.tr, this.s, this.F);
    this.pose(this.F, vt, vb);
    if (impact > 7) this.leave(impact * 0.22); // plush bounce
    else c.air = 0;
  }
  // lying on the park floor until put back on the road
  lying(dt) {
    const c = this.car;
    this.fallT += dt;
    c.vel.multiplyScalar(Math.exp(-3 * dt)); c.vel.y = 0;
    c.pos.x += c.vel.x * dt; c.pos.z += c.vel.z * dt; c.pos.y = this.lieY + (1 - this.n[1]) * c.H * 0.5; // on its side or roof: higher
    c.speed = 0; c.onGround = false; c.yawRate = 0;
    turnTo(this.n, 0, 1, 0, 4 * dt); // flops back onto its wheels
    const f = this.f, fd = f[0] * this.n[0] + f[1] * this.n[1] + f[2] * this.n[2];
    f[0] -= this.n[0] * fd; f[1] -= this.n[1] * fd; f[2] -= this.n[2] * fd; norm(f);
    if (this.fallT > LIE) this.respawn();
  }

  // ---- bumping into another car on the track (each car two balls along its nose)
  collide(a, b) {
    const ra = a.trk, rb = b.trk;
    if (!ra || !rb || ra.fell || rb.fell) return 0;
    const dx0 = a.pos.x - b.pos.x, dy0 = a.pos.y - b.pos.y, dz0 = a.pos.z - b.pos.z;
    if (dx0 * dx0 + dy0 * dy0 + dz0 * dz0 > 100) return 0;
    let best = null;
    const rs = a.r + b.r;
    for (const sa of [-1, 1]) for (const sb of [-1, 1]) {
      const px = a.pos.x + ra.f[0] * a.half * sa - b.pos.x - rb.f[0] * b.half * sb;
      const py = a.pos.y + ra.f[1] * a.half * sa - b.pos.y - rb.f[1] * b.half * sb;
      const pz = a.pos.z + ra.f[2] * a.half * sa - b.pos.z - rb.f[2] * b.half * sb;
      const d2 = px * px + py * py + pz * pz;
      if (d2 < rs * rs && (!best || d2 < best.d2)) best = { d2, px, py, pz, sa, sb };
    }
    if (!best) return 0;
    // push apart in the plane of the road (no shoving each other into it)
    let nx = best.px, ny = best.py, nz = best.pz;
    const un = ra.n, nd = nx * un[0] + ny * un[1] + nz * un[2];
    if (ra.grounded || rb.grounded) { nx -= un[0] * nd; ny -= un[1] * nd; nz -= un[2] * nd; }
    const l = Math.hypot(nx, ny, nz);
    if (l < 1e-4) return 0;
    nx /= l; ny /= l; nz /= l;
    const pen = rs - Math.sqrt(best.d2);
    const ia = 1 / a.mass, ib = 1 / b.mass, it = ia + ib;
    shove(ra, nx, ny, nz, pen * (ia / it));
    shove(rb, -nx, -ny, -nz, pen * (ib / it));
    const vn = (a.vel.x - b.vel.x) * nx + (a.vel.y - b.vel.y) * ny + (a.vel.z - b.vel.z) * nz;
    if (vn >= 0) return 0;
    const J = (-(1 + 0.45) * vn) / it;
    a.vel.x += nx * J * ia; a.vel.y += ny * J * ia; a.vel.z += nz * J * ia;
    b.vel.x -= nx * J * ib; b.vel.y -= ny * J * ib; b.vel.z -= nz * J * ib;
    // a knock on the nose or tail turns the car a little
    a.yawRate += best.sa * side(ra, nx, ny, nz) * J * ia * 0.05 * a.half;
    b.yawRate -= best.sb * side(rb, nx, ny, nz) * J * ib * 0.05 * b.half;
    a.squashV -= J * ia * 0.2; b.squashV -= J * ib * 0.2;
    return J;
  }
}

// The road surface right under (x, y, z), if the point is just reaching it from above (any stretch of the track
// that faces up, other than the one round sample `hint` it went off): o gets the surface point x, y, z. A car
// falling off the track stops there.
function roadBeneath(tr, x, y, z, hint, o) {
  const P = tr.P, T = tr.T, N = tr.N, B = tr.B;
  for (let i = 0; i < tr.n; i++) {
    const a = i * 3, vx = x - P[a], vz = z - P[a + 2], r = tr.hw[i] + 1.2;
    if (vx * vx + vz * vz > r * r || !(tr.fl[i] & F_SURF) || N[a + 1] < 0.35 || Math.abs(i - hint) < 50) continue; // not the stretch it went off
    const vy = y - P[a + 1], t = vx * T[a] + vy * T[a + 1] + vz * T[a + 2];
    if (t < -0.75 * DS || t > 0.75 * DS) continue;
    const d = vx * B[a] + vy * B[a + 1] + vz * B[a + 2];
    if (Math.abs(d) > tr.hw[i] + 0.75) continue;
    const h = vx * N[a] + vy * N[a + 1] + vz * N[a + 2];
    if (h > 0.4 || h < -1.6) continue;
    o.x = P[a] + B[a] * d + T[a] * t; o.y = P[a + 1] + B[a + 1] * d + T[a + 1] * t; o.z = P[a + 2] + B[a + 2] * d + T[a + 2] * t;
    return o;
  }
  return null;
}

// move a rider by (x, y, z): on the road that is along and across it
function shove(r, x, y, z, k) {
  const c = r.car;
  if (r.grounded) {
    const F = r.F;
    r.s += (x * F.Tx + y * F.Ty + z * F.Tz) * k; r.d += (x * F.Bx + y * F.By + z * F.Bz) * k;
  }
  c.pos.x += x * k; c.pos.y += y * k; c.pos.z += z * k;
}
// how much a push along n turns this car (sideways part of the push, relative to the nose)
function side(r, nx, ny, nz) {
  const f = r.f, u = r.n;
  const lx = u[1] * f[2] - u[2] * f[1], ly = u[2] * f[0] - u[0] * f[2], lz = u[0] * f[1] - u[1] * f[0];
  return nx * lx + ny * ly + nz * lz;
}
function norm(v) { const l = Math.hypot(v[0], v[1], v[2]) || 1; v[0] /= l; v[1] /= l; v[2] /= l; return v; }
// turn unit vector v towards (x, y, z) by at most `step` radians
function turnTo(v, x, y, z, step) {
  const d = clamp(v[0] * x + v[1] * y + v[2] * z, -1, 1), ang = Math.acos(d);
  if (ang < 1e-5) return;
  const k = Math.min(1, step / ang);
  v[0] += (x - v[0]) * k; v[1] += (y - v[1]) * k; v[2] += (z - v[2]) * k;
  if (v[0] * v[0] + v[1] * v[1] + v[2] * v[2] < 1e-6) { v[0] += 0.01; } // exactly opposite: nudge
  norm(v);
}
// rotate f about the unit axis u by angle a (Rodrigues; f is square to u)
function rot(f, u, a) {
  if (Math.abs(a) < 1e-7) return;
  const c = Math.cos(a), s = Math.sin(a);
  const cx = u[1] * f[2] - u[2] * f[1], cy = u[2] * f[0] - u[0] * f[2], cz = u[0] * f[1] - u[1] * f[0];
  f[0] = f[0] * c + cx * s; f[1] = f[1] * c + cy * s; f[2] = f[2] * c + cz * s;
}

// ---------------------------------------------------------------- the rivals' driver
// Follows a speed plan worked out from the road's bends (with banking) and braking distances, a racing
// line a little to the inside of each bend, and its own lane so the rivals don't stack up.
export class TrackDriver {
  constructor(car, rider, opt = {}) {
    this.car = car; this.r = rider; this.skill = opt.skill ?? 0.95; this.lane = opt.lane ?? 0;
    this.hopeless = false;
    this.plan = speedPlan(rider.tr, car.spec, rider.G);
    // up to each jump at no less than it was built for (whatever the rubber band says), so it never falls short,
    // and not so much faster that it sails past the landing
    const tr = rider.tr;
    this.need = new Float32Array(tr.n); this.cap = new Float32Array(tr.n).fill(1e9);
    for (const gp of tr.gaps) {
      for (let i = Math.max(0, Math.floor(gp.s) - 160); i <= gp.s; i++) this.need[i] = Math.max(this.need[i], gp.v * 1.06);
      // a jump's landing window is only a few m/s wide, and the throttle band holds the car about 1.5 m/s above its
      // target, so aim a metre under the design speed: it then arrives close to it (1.22 times it sailed past the far side)
      for (let i = Math.max(0, Math.floor(gp.s) - 70); i <= gp.s; i++) this.cap[i] = Math.min(this.cap[i], gp.v - 1);
    }
    // straight and square at each take-off (a jump's lip, or a crest it will fly off): in the air it can't steer, so
    // any sideways drift would carry it on, maybe over the rails
    this.fly = new Uint8Array(tr.n);
    const takeOff = (e) => this.fly.fill(1, Math.max(0, e - 70), e + 1);
    for (const gp of tr.gaps) takeOff(Math.floor(gp.s));
    for (let i = 0; i < tr.n; i++) {
      const kn = tr.kn[i];
      if (kn < -1e-4 && tr.fl[i] & F_SURF && !(tr.fl[i] & F_LOOP) && this.plan[i] * 1.06 > Math.sqrt((rider.G * Math.max(0.1, tr.N[i * 3 + 1])) / -kn)) takeOff(i);
    }
    this.abT = 1 + Math.random() * 2;
  }
  setField() {}
  unstick() { this.r.respawn(18); }
  update(dt) {
    const c = this.car, r = this.r, tr = r.tr;
    if (r.fell) { c.throttle = 0; c.brake = 0; c.steer = 0; return; }
    if (!r.grounded) { c.throttle = 1; c.brake = 0; c.steer = clamp(-r.alpha * 2, -1, 1); return; }
    const F = r.F, vt = c.speed;
    const i = Math.min(tr.n - 1, Math.floor(r.s / DS + 2 + Math.max(0, vt) * 0.12));
    const want = Math.min(Math.max(this.plan[i] * this.skill * c.topMul, this.need[i]), this.cap[i]);
    // racing line: a little inside each bend coming up, plus this driver's lane
    const k = tr.kg[Math.min(tr.n - 1, Math.floor(r.s / DS + Math.max(8, vt * 0.8)))];
    const hw = F.hw - 2.2;
    const dWant = clamp(this.lane + clamp(k * 260, -1, 1) * hw * 0.6, -hw, hw);
    const look = Math.max(8, Math.abs(vt) * 0.7);
    const aWant = this.fly[i] ? 0 : clamp(Math.atan2(dWant - r.d, look), -0.3, 0.3);
    const yawNeed = F.kg * vt + (aWant - r.alpha) * 3.2;
    c.steer = clamp(yawNeed / yawCap(c, Math.abs(vt)), -1, 1);
    if (vt < want - 0.5) { c.throttle = 1; c.brake = 0; }
    else if (vt > want + 1.5) { c.throttle = 0; c.brake = clamp((vt - want) / 8, 0.15, 1); }
    else { c.throttle = 0.5; c.brake = 0; }
    c.handbrake = false;
    // specials: nitro on a long fast stretch, grip in a bend, a blast when someone is close
    this.abT -= dt;
    const A = c.abil;
    if (A && A.charge >= 1 && this.abT <= 0) {
      this.abT = 0.5;
      const ahead = this.plan[Math.min(tr.n - 1, i + 60)];
      if (A.kind === 'nitro' && want >= c.spec.top * 0.98 && ahead >= c.spec.top * 0.98 && vt < c.spec.top * 0.9) c.useAbility();
      else if (A.kind === 'grip' && Math.abs(F.kg) > 1 / 120 && vt > want - 2) c.useAbility();
      else if (A.kind === 'shock' && this.near && this.near < 9) c.useAbility();
    }
  }
}

// the car's yaw rate at full lock at this speed (same sums as Car.drive)
function yawCap(c, spd) {
  const s = c.spec, steerScale = clamp(spd / 4, 0, 1) / (1 + spd * s.steerFall);
  return Math.max(0.2, Math.min(s.steer * steerScale, spd > 1 ? (3.2 * s.grip * 9.8) / spd : 99));
}

// fastest sensible speed at each metre: what the tyres (and banking) hold in each bend, then braked for in time
export function speedPlan(tr, spec, G) {
  const n = tr.n, v = new Float32Array(n), mu = (spec.grip * TYRE * 9.8 * 0.8) / G, top = spec.top * 1.3;
  for (let i = 0; i < n; i++) {
    const kg = Math.abs(tr.kg[i]), kn = tr.kn[i], ny = tr.N[i * 3 + 1];
    let lim = top;
    if (kg > 1e-4 && !(tr.fl[i] & F_LOOP)) {
      // the tyres hold mu times the road's push (at most 1.6 g of it), less the pull down a banked slope:
      // v^2 kg + G by <= mu (v^2 kn + G ny)
      const by = tr.B[i * 3 + 1] * Math.sign(tr.kg[i]);
      const den = kg - mu * kn;
      if (den > 1e-5) lim = Math.sqrt(Math.max(25, (mu * G * ny - G * by) / den));
      lim = Math.min(lim, top, Math.sqrt(Math.max(25, (mu * 1.6 * G - G * by) / kg)));
    }
    v[i] = lim;
  }
  // a crest that would throw the car into the air just before it has to slow down: in the air it can't brake, so
  // over the top no faster than it stays on the road (or than it wants to be going once it's down)
  for (let i = 0; i < n; i++) {
    const kn = tr.kn[i];
    if (kn >= -1e-4 || !(tr.fl[i] & F_SURF) || tr.fl[i] & F_LOOP) continue;
    const vc = Math.sqrt((G * Math.max(0.1, tr.N[i * 3 + 1])) / -kn);
    if (v[i] <= vc) continue;
    let need = v[i];
    for (let j = i, e = Math.min(n - 1, i + Math.ceil(v[i] * 1.3) + 30); j <= e; j++) need = Math.min(need, v[j]);
    if (need < v[i] - 3) v[i] = Math.max(vc * 0.97, need);
  }
  const dec = spec.brake * 0.6;
  for (let i = n - 2; i >= 0; i--) v[i] = Math.min(v[i], Math.sqrt(v[i + 1] * v[i + 1] + 2 * dec * DS));
  return v;
}
