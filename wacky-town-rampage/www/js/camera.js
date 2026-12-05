// Cameras: the chase camera that follows your car (and ducks under awnings rather than going
// through walls), and a slow orbit used behind the menus.
import * as THREE from 'three';
import { clamp, damp, wrapAngle, lerp } from './util.js';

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
    this.yaw = car.heading; this.y = car.pos.y; this.d = MODES[this.mode].dist;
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
    const fovT = clamp((sp - 8) / 30, 0, 1) * 9 + clamp((sp - 38) / 42, 0, 1) * 6 + (car.boost > 1 ? 6 : 0);
    this.fovAdd = dt > 0 ? damp(this.fovAdd, fovT, 3, dt) : fovT;
    cam.fov = baseFov + this.fovAdd;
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
    c.position.set(this.target.x + Math.sin(this.a) * this.r, this.target.y + this.h, this.target.z + Math.cos(this.a) * this.r);
    c.lookAt(this.target);
    c.fov = baseFov; c.updateProjectionMatrix();
  }
}

export { lerp };
