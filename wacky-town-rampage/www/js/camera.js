// Cameras: the chase camera that follows your car (and ducks under awnings rather than going
// through walls), and a slow orbit used behind the menus.
import * as THREE from 'three';
import { clamp, damp, wrapAngle, lerp } from './util.js';
import { frameAt } from './trackgeo.js';

const MODES = [
  { dist: 9.2, h: 3.5, look: 1.5, ahead: 4 },
  { dist: 14.5, h: 6.2, look: 1.2, ahead: 6 },
  { dist: 5.6, h: 2.3, look: 1.6, ahead: 8 }
];

export class ChaseCam {
  constructor(camera, town) {
    this.cam = camera; this.town = town;
    this.mode = 0;
    this.yaw = 0; this.y = 0; this.d = MODES[0].dist; this.fovAdd = 0;
    this.shake = 0; this.t = 0;
    this.look = new THREE.Vector3();
    this._q = [];
  }
  cycle() { this.mode = (this.mode + 1) % MODES.length; return this.mode; }
  reset(car) {
    this.yaw = car.heading; this.y = car.pos.y; this.d = MODES[this.mode].dist; this.trkOn = false; this.watch = null;
    this.update(0, car, 1);
  }
  bump(s) { this.shake = Math.min(1.2, this.shake + s); }

  // Is (x, y, z) inside something tall? (simple test against the town's solid boxes)
  blocked(x, y, z) {
    const q = this._q; q.length = 0;
    this.town.solid.query(x - 0.6, z - 0.6, x + 0.6, z + 0.6, q);
    for (const o of q) {
      if (o.top < y) continue;
      if (o.shape === 'box') { if (x > o.minX - 0.6 && x < o.maxX + 0.6 && z > o.minZ - 0.6 && z < o.maxZ + 0.6) return true; }
      else if ((x - o.x) ** 2 + (z - o.z) ** 2 < (o.r + 0.6) ** 2 && o.kind !== 'pole' && o.kind !== 'tree') return true;
    }
    return false;
  }

  update(dt, car, baseFov) {
    if (car.trk) return this.updateTrack(dt, car, baseFov);
    this.cam.up.set(0, 1, 0);
    const M = MODES[this.mode];
    const sp = Math.hypot(car.vel.x, car.vel.z);
    this.t += dt;
    // follow a blend of where the car points and where it is actually going (drifts look great)
    let yaw = car.heading;
    if (sp > 4 && car.speed > 1) yaw = car.heading + wrapAngle(Math.atan2(car.vel.x, car.vel.z) - car.heading) * 0.45;
    const k = dt > 0 ? 1 - Math.exp(-(car.onGround ? 5.5 : 2.5) * dt) : 1;
    this.yaw = wrapAngle(this.yaw + wrapAngle(yaw - this.yaw) * k);
    this.y = dt > 0 ? damp(this.y, car.pos.y, car.onGround ? 7 : 3.5, dt) : car.pos.y;
    let want = M.dist + clamp(sp, 0, 45) * 0.045 + clamp(sp - 45, 0, 40) * 0.03;
    // pull in when a building is in the way
    const fx = Math.sin(this.yaw), fz = Math.cos(this.yaw);
    const h = M.h + clamp(sp, 0, 80) * 0.012;
    for (let s = 2.5; s <= want; s += 1.0) {
      const t = s / want;
      if (this.blocked(car.pos.x - fx * s, this.y + 0.8 + (h - 0.8) * t, car.pos.z - fz * s)) { want = Math.max(3.2, s - 1.2); break; }
    }
    this.d = dt > 0 ? (want < this.d ? damp(this.d, want, 14, dt) : damp(this.d, want, 2.2, dt)) : want;
    const cam = this.cam;
    const close = clamp((M.dist - this.d) / M.dist, 0, 1);
    cam.position.set(car.pos.x - fx * this.d, this.y + h + close * 1.6, car.pos.z - fz * this.d);
    // never dip below the felt
    const gh = this.town.groundAt(cam.position.x, cam.position.z).h;
    if (cam.position.y < gh + 1) cam.position.y = gh + 1;
    this.look.set(car.pos.x + fx * M.ahead, this.y + M.look, car.pos.z + fz * M.ahead);
    if (this.shake > 0.001) {
      const s = this.shake * 0.35;
      cam.position.x += Math.sin(this.t * 47) * s; cam.position.y += Math.sin(this.t * 61 + 1) * s * 0.7;
      this.shake = Math.max(0, this.shake - dt * 2.5);
    }
    cam.lookAt(this.look);
    this.fov(dt, sp, car, baseFov);
  }
  fov(dt, sp, car, baseFov) {
    const cam = this.cam;
    const fovT = clamp((sp - 8) / 30, 0, 1) * 9 + clamp((sp - 38) / 42, 0, 1) * 6 + (car.boost > 1 ? 6 : 0);
    this.fovAdd = dt > 0 ? damp(this.fovAdd, fovT, 3, dt) : fovT;
    cam.fov = baseFov + this.fovAdd;
    cam.updateProjectionMatrix();
  }

  // On a stunt track: on the road the camera sits behind the car and looks where the car points (with a little
  // of its slide, as in town), turning as the car turns rather than as the road does. It keeps to the shape of
  // the road behind the car, though (so it stays inside a loop and turns over with it), and rolls with the
  // road's banking. In the air it trails the flight path and eases back to level. Its offset from the car is
  // smoothed, never its position, so it keeps up at any speed.
  updateTrack(dt, car, baseFov) {
    const M = MODES[this.mode], R = car.trk, cam = this.cam;
    if ((R.off || R.fell) && this.trkOn) return this.watchFall(dt, car, baseFov); // (paused too, so it holds still)
    this.watch = null;
    const O = this.toff || (this.toff = new THREE.Vector3()), U = this.tu || (this.tu = new THREE.Vector3());
    const Fc = this._fc || (this._fc = {});
    const sp = car.vel.length();
    const want = M.dist + clamp(sp, 0, 45) * 0.045 + clamp(sp - 45, 0, 40) * 0.03;
    const h = M.h + clamp(sp, 0, 80) * 0.012;
    let tx, ty, tz, ux, uy, uz, lx, ly, lz;
    if (R.grounded) {
      // the way the car points, measured from the road's own direction (0: straight along it, + to the left)
      const F = R.F;
      let rel = R.alpha;
      if (sp > 4 && car.speed > 1) {
        const vt = car.vel.x * F.Tx + car.vel.y * F.Ty + car.vel.z * F.Tz, vb = car.vel.x * F.Bx + car.vel.y * F.By + car.vel.z * F.Bz;
        rel += wrapAngle(Math.atan2(vb, vt) - R.alpha) * 0.45;
      }
      this.rel = dt === 0 || !this.trkOn || !this.wasGrounded ? rel : wrapAngle(this.rel + wrapAngle(rel - this.rel) * (1 - Math.exp(-5.5 * dt)));
      const cr = Math.cos(this.rel), sr = Math.sin(this.rel);
      // straight behind the car along that way, on the road's curve (back along it, and across it)
      frameAt(R.tr, Math.max(0, R.s - this.d * cr), Fc);
      const dd = R.d - this.d * sr;
      tx = Fc.x + Fc.Bx * dd + Fc.Nx * h - car.pos.x; ty = Fc.y + Fc.By * dd + Fc.Ny * h - car.pos.y; tz = Fc.z + Fc.Bz * dd + Fc.Nz * h - car.pos.z;
      ux = Fc.Nx; uy = Fc.Ny; uz = Fc.Nz;
      lx = F.Tx * cr + F.Bx * sr; ly = F.Ty * cr + F.By * sr; lz = F.Tz * cr + F.Bz * sr;
    } else {
      // the flight path's direction, levelled a little, and the car's up easing to the sky's
      const l = Math.max(1, sp);
      let dx = car.vel.x / l * 0.6 + R.f[0] * 0.4, dy = car.vel.y / l * 0.3 + R.f[1] * 0.4, dz = car.vel.z / l * 0.6 + R.f[2] * 0.4;
      const dl = Math.hypot(dx, dy, dz) || 1; dx /= dl; dy /= dl; dz /= dl;
      ux = R.n[0] * 0.3; uy = R.n[1] * 0.3 + 0.7; uz = R.n[2] * 0.3;
      const ul = Math.hypot(ux, uy, uz) || 1; ux /= ul; uy /= ul; uz /= ul;
      tx = -dx * this.d + ux * h; ty = -dy * this.d + uy * h; tz = -dz * this.d + uz * h;
      lx = dx; ly = dy; lz = dz;
    }
    this.wasGrounded = R.grounded;
    if (dt === 0 || !this.trkOn) { O.set(tx, ty, tz); U.set(ux, uy, uz); this.d = want; this.trkOn = true; }
    else {
      this.d = damp(this.d, want, 2.2, dt);
      const ko = 1 - Math.exp(-(R.grounded ? 9 : 3) * dt), ku = 1 - Math.exp(-(R.grounded ? 7 : 2.5) * dt);
      O.x += (tx - O.x) * ko; O.y += (ty - O.y) * ko; O.z += (tz - O.z) * ko;
      U.x += (ux - U.x) * ku; U.y += (uy - U.y) * ku; U.z += (uz - U.z) * ku; U.normalize();
    }
    cam.position.set(car.pos.x + O.x, car.pos.y + O.y, car.pos.z + O.z);
    if (cam.position.y < 1.5) cam.position.y = 1.5; // the park floor
    this.look.set(car.pos.x + lx * M.ahead + U.x * M.look, car.pos.y + ly * M.ahead + U.y * M.look, car.pos.z + lz * M.ahead + U.z * M.look);
    this.t += dt;
    if (this.shake > 0.001) {
      const s = this.shake * 0.35;
      cam.position.x += Math.sin(this.t * 47) * s; cam.position.y += Math.sin(this.t * 61 + 1) * s * 0.7;
      this.shake = Math.max(0, this.shake - dt * 2.5);
    }
    this.yaw = car.heading; this.y = car.pos.y;
    cam.up.copy(U);
    cam.lookAt(this.look);
    this.fov(dt, sp, car, baseFov);
  }
  // Off the edge of a stunt track: the camera stays where the car went over, level, and watches it fall,
  // zooming in as it gets further away. Back on the track, reset() puts it behind the car again.
  watchFall(dt, car, baseFov) {
    const cam = this.cam;
    if (!this.watch) this.watch = cam.position.clone();
    cam.position.copy(this.watch);
    this.look.lerp(car.pos, 1 - Math.exp(-8 * dt));
    cam.up.set(0, 1, 0);
    cam.lookAt(this.look);
    const zoom = THREE.MathUtils.radToDeg(2 * Math.atan(11 / Math.max(1, cam.position.distanceTo(car.pos))));
    cam.fov = damp(cam.fov, clamp(zoom, 14, baseFov + this.fovAdd), 3, dt);
    cam.updateProjectionMatrix();
  }
}

// A lazy drone shot for the title screen and the garage.
export class OrbitCam {
  constructor(camera) { this.cam = camera; this.a = 0; this.target = new THREE.Vector3(); this.r = 60; this.h = 34; this.speed = 0.05; }
  set(x, y, z, r, h, speed = 0.05) { this.target.set(x, y, z); this.r = r; this.h = h; this.speed = speed; }
  update(dt, baseFov) {
    this.a += dt * this.speed;
    const c = this.cam;
    c.up.set(0, 1, 0);
    c.position.set(this.target.x + Math.sin(this.a) * this.r, this.target.y + this.h, this.target.z + Math.cos(this.a) * this.r);
    c.lookAt(this.target);
    c.fov = baseFov; c.updateProjectionMatrix();
  }
}

export { lerp };
