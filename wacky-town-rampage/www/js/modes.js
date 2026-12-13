// Game modes: Checkpoint Race (you vs three rivals), Beat the Clock, and Joyride (free roam with a
// chaos score, golden buttons to find and the plush cops to shake off). Plus the things the modes
// put in the world: checkpoint gates with balloons, the pointer arrow and the golden buttons.
import * as THREE from 'three';
import { PlushBuilder, style, TRS, col } from './plushgeo.js';
import { FAB, PAT, SEAM, SHOP_NAMES, createPlushMaterial } from './fabric.js';
import { LX } from './town.js';
import { PLAYER_CARS, CARS, collideCars, GRAV } from './vehicles.js';
import { Driver } from './nav.js';
import { clamp, wrapAngle, store, fmtTime } from './util.js';
import { earn, payout, tunedSpec, rivalLevels } from './garage.js';
import { frameAt } from './trackgeo.js';
import { TrackRider, TrackDriver } from './trackride.js';
import { stuntPark, cullPark, hidePark } from './stuntpark.js';
import { skyOf } from './stunthemes.js';
import { STUNT_TRACKS } from './stunttracks.js';

// Courses: checkpoints are mid-road points given in junction-grid units (one of i/j is x.5).
export const COURSES = [
  { id: 'dash', name: 'Button Dash', blurb: 'A quick loop round downtown and the park.', start: { i: 5.35, j: 5, h: Math.PI / 2 }, clock: 52,
    cps: [[7.5, 5], [8, 3.5], [5.5, 2], [3, 3.5], [4.5, 5]] },
  { id: 'river', name: 'Riverside Rumble', blurb: 'Over the bridges and back. Brave drivers take the river jump.', start: { i: 2.6, j: 5, h: Math.PI / 2 }, clock: 95,
    cps: [[2.5, 6], [2, 7.5], [5.5, 9], [9, 7.5], [8, 5.5], [4.5, 6], [4, 8.5]] },
  { id: 'tour', name: 'Grand Fluff Tour', blurb: 'The whole town, edge to edge. Bring snacks.', start: { i: 0.6, j: 0, h: Math.PI / 2 }, clock: 150,
    cps: [[5.5, 0], [9, 1.5], [10, 4.5], [8, 7.5], [9.5, 10], [5.5, 9], [1, 8.5], [2, 5.5], [0, 3.5], [3.5, 4]] },
  // the stunt park (stunt: which track; tier: how well it pays, as the town courses by their order)
  { id: 'loom', stunt: 'loom', tier: 1, name: 'Loop-de-Loom', blurb: 'A banked sweeper, a hill to fly off, a loop, a gap to jump and a hairpin.', clock: 45 },
  { id: 'bobbin', stunt: 'bobbin', tier: 2, name: 'Bobbin Twister', blurb: 'Spiral up round a giant cotton reel, plunge, loop twice, ride the wall and jump two gaps.', clock: 55 },
  { id: 'thimble', stunt: 'thimble', tier: 3, name: 'Thimble Thunder', blurb: 'A ski jump past a giant thimble, a huge loop, a slalom, stepping-stone jumps and a wall ride.', clock: 55 },
  { id: 'button', stunt: 'button', tier: 3, name: 'Button Bounce', blurb: 'Camel humps, zigzag hairpins up a hill, islands on stacks of giant buttons, a wall ride and a loop.', clock: 55 },
  { id: 'pincushion', stunt: 'pincushion', tier: 4, name: 'Pincushion Peak', blurb: 'A narrow ridge high over the mat, a corkscrew down round a giant pincushion, a loop and a jump.', clock: 60 },
  { id: 'zipper', stunt: 'zipper', tier: 1, name: 'Zipper Zoom', blurb: 'Two zips of little humps, a stacked crossing over itself, a loop, a building tunnel and two speed-gated jumps.', clock: 85 },
  { id: 'slalom', stunt: 'slalom', tier: 2, name: 'Needle Slalom', blurb: 'Two slaloms of tight banked bends between giant needles, a corkscrew, a wall ride, a loop and a jump.', clock: 75 },
  { id: 'rolling', stunt: 'rolling', tier: 2, name: 'Rolling Pin Hops', blurb: 'Six big humps to fly over, a loop with a speed pad, and three jumps, two of them with an island between.', clock: 70 },
  { id: 'yoyo', stunt: 'yoyo', tier: 3, name: 'Yo-Yo Drop', blurb: 'A steep plunge off the top, a big loop, a banked hairpin, a jump, an open sweeper and a double jump.', clock: 70 },
  { id: 'thread', stunt: 'thread', tier: 4, name: 'Thread Walk', blurb: 'A stacked ring over the start, a narrow thread of road, a corkscrew round a giant pompom, a loop, two jumps and bends with open edges.', clock: 100 },
  { id: 'gate', stunt: 'gate', tier: 3, name: 'Speed Gate', blurb: 'Five speed gates on a snowy plateau, each needing its own speed, with a long straight between to build up. Then a U-turn, an open sweep, a speed pad and a loop.', clock: 90 },
  { id: 'double', stunt: 'double', tier: 3, name: 'Double Trouble', blurb: 'A double jump (a medium speed clears both gaps), a stacked ring over the start, a tunnel, a loop, a second double jump and a sweeper with open edges and humps.', clock: 90 },
  { id: 'crest', stunt: 'crest', tier: 3, name: 'Crest Control', blurb: 'A stacked ring over the start, then two steep climbs over crests: take each top at a controlled speed or fly off the far side. A tunnel, a loop and a sweeper with open edges.', clock: 90 },
  { id: 'twin', stunt: 'twin', tier: 4, name: 'Twin Gaps', blurb: 'A stacked ring over the start, two double jumps back to back, the second with a faster window, a tunnel, a loop and a sweeper with open edges.', clock: 100 },
  { id: 'summit', stunt: 'summit', tier: 4, name: 'Summit Control', blurb: 'A stacked ring over the start, a steep climb over a tight crest, a double jump, a loop and a sweeper with open edges.', clock: 100 },
  { id: 'triple', stunt: 'triple', tier: 4, name: 'Triple Trouble', blurb: 'A stacked ring over the start, then two rows of three gaps with short islands between them, a tunnel, a loop and an open sweeper. The speed has to stay in a narrow window all the way through.', clock: 75 },
  { id: 'gatekeep', stunt: 'gatekeep', tier: 4, name: 'Gate Keeper', blurb: 'A stacked ring over the start, then five gaps that need 44 to 48 m/s, with speed pads, a loop, a sweeper with open edges and a rock tunnel.', clock: 100 },
  { id: 'climbdrop', stunt: 'climbdrop', tier: 4, name: 'Summit Drop', blurb: 'A stacked ring over the start, a long steep climb over a tight crest, a drop, then a gap that needs 46 m/s. After a loop, an open sweeper, humps and a tunnel, a last gap needs 44 m/s.', clock: 100 },
  { id: 'loopline', stunt: 'loopline', tier: 4, name: 'Loop Relay', blurb: 'A stacked ring over the start, then three loops and two double jumps, with an open sweeper before the finish.', clock: 85 },
  { id: 'finale', stunt: 'finale', tier: 4, name: 'Grand Finale', blurb: 'A stacked ring over the start, then a crest, a tunnel, a double jump, a controlled crest, two gaps, a loop and an open sweeper.', clock: 105 }
];
for (const c of COURSES) if (c.stunt) c.gates = STUNT_TRACKS[c.stunt].pieces.filter((p) => p.t === 'CP').length + 1;
export const RIVAL_NAMES = { jumper: 'Bun Bun', zippy: 'Whiskers', sundae: 'Sprinkles', hotdog: 'Ribbit' };
const CP_R = 10.5;

// ---------------------------------------------------------------- world bits
export function buildGate(signName, finish) {
  const b = new PlushBuilder();
  const cane = style({ color: finish ? '#2a2d43' : '#e84a5f', fab: FAB.FELT, pat: PAT.STRIPES, pp: [0.5, ...col('#fff6e0')], seam: SEAM.NONE });
  for (const sx of [-1, 1]) {
    b.cyl({ r: 0.32, h: 8.2, rr: 0.1, n: 10, style: cane, m: TRS(sx * 7.1, 4.1, 0) });
    b.sphere({ r: 0.62, w: 10, h: 7, style: style({ color: '#f2c14e', fab: FAB.TERRY, seam: SEAM.NONE }), m: TRS(sx * 7.1, 8.45, 0) });
  }
  const idx = SHOP_NAMES.indexOf(signName);
  const face = finish
    ? style({ color: '#ffffff', fab: FAB.FELT, pat: PAT.CHECKER, pp: [0.7, 0, 0, 0], seam: SEAM.STITCHED })
    : style({ color: '#3d7fd9', fab: FAB.FELT, pat: PAT.SIGN, pp: [idx, 0, 0, 0], seam: SEAM.NONE });
  const sign = style({ color: '#3d7fd9', fab: FAB.FELT, pat: PAT.SIGN, pp: [idx, 0, 0, 0], seam: SEAM.NONE });
  b.box({ w: 13.4, h: 1.7, d: 0.4, r: 0.3, puff: 0.12, seg: 2, style: style({ color: finish ? '#2a2d43' : '#3d7fd9', fab: FAB.FELT, seam: SEAM.STITCHED }), faces: { pz: finish ? face : sign, nz: finish ? face : sign }, m: TRS(0, 7.4, 0) });
  if (finish) b.box({ w: 6, h: 1.3, d: 0.5, r: 0.25, puff: 0.1, seg: 2, style: style({ color: '#e84a5f', fab: FAB.FELT, seam: SEAM.STITCHED }), faces: { pz: sign, nz: sign }, m: TRS(0, 8.9, 0) });
  // bunting
  const cols = ['#e84a5f', '#f2c14e', '#2a9d8f', '#7fc8f0', '#f7a1c4', '#90be6d'];
  for (let k = 0; k < 13; k++) {
    const x = -6.3 + k * 1.05, sag = 0.45 * (1 - ((x / 6.6) ** 2));
    b.geometry(new THREE.ConeGeometry(0.34, 0.75, 3, 1), style({ color: cols[k % cols.length], fab: FAB.FELT, seam: SEAM.NONE }), TRS(x, 6.05 - sag, 0, 0, Math.PI), 1);
  }
  b.cyl({ r: 0.03, h: 13.4, rr: 0, n: 4, style: style({ color: '#fff6e0', fab: FAB.KNIT, seam: SEAM.NONE }), m: TRS(0, 6.45, 0, 0, 0, Math.PI / 2) });
  return b.build(true);
}
export function buildBalloon() {
  const b = new PlushBuilder();
  b.sphere({ r: 2.4, sy: 1.15, w: 16, h: 12, gores: 8, style: style({ color: '#ffffff', fab: FAB.SATIN, seam: SEAM.STITCHED, tint: 1 }), m: TRS(0, 0, 0) });
  b.geometry(new THREE.ConeGeometry(0.4, 0.7, 8, 1), style({ color: '#ffffff', fab: FAB.SATIN, seam: SEAM.NONE, tint: 1 }), TRS(0, -2.85, 0, 0, Math.PI), 1);
  b.cyl({ r: 0.04, h: 17, rr: 0, n: 4, style: style({ color: '#fff6e0', fab: FAB.KNIT, seam: SEAM.NONE }), m: TRS(0, -11.7, 0) });
  return b.build(true);
}
export function buildArrow() {
  const b = new PlushBuilder();
  const sh = new THREE.Shape();
  sh.moveTo(-0.34, -0.9); sh.lineTo(0.34, -0.9); sh.lineTo(0.34, 0.15); sh.lineTo(0.85, 0.15); sh.lineTo(0, 1.1); sh.lineTo(-0.85, 0.15); sh.lineTo(-0.34, 0.15); sh.closePath();
  const g = new THREE.ExtrudeGeometry(sh, { depth: 0.32, bevelEnabled: true, bevelThickness: 0.12, bevelSize: 0.1, bevelSegments: 2, curveSegments: 1 });
  g.translate(0, 0, -0.16);
  // lie flat, pointing along +z
  b.geometry(g, style({ color: '#ffad1f', fab: FAB.FELT, seam: SEAM.NONE, scale: 0.6 }), TRS(0, 0, 0, 0, Math.PI / 2), 1);
  return b.build(true);
}
export function buildButton() {
  const b = new PlushBuilder();
  const face = style({ color: '#ffc928', fab: FAB.VINYL, pat: PAT.BUTTON, pp: [0.26, 0.13, 0.95, 0], seam: SEAM.NONE });
  b.cyl({ r: 1.25, h: 0.34, rr: 0.15, n: 20, style: style({ color: '#ffc928', fab: FAB.VINYL, seam: SEAM.NONE }), cap: face, capBottom: face, m: TRS(0, 0, 0, 0, Math.PI / 2) });
  return b.build(true);
}

export class WorldMarks {
  constructor(scene, mats) {
    this.scene = scene;
    const mk = (geo, mat) => { const m = new THREE.Mesh(geo, mat); m.visible = false; m.castShadow = true; scene.add(m); return m; };
    this.gate = mk(buildGate('CHECKPOINT'), mats.plain);
    this.gate2 = mk(buildGate('CHECKPOINT'), mats.plain);
    this.finish = mk(buildGate('FINISH', true), mats.plain);
    this.start = mk(buildGate('START', true), mats.plain);
    const bal = buildBalloon();
    this.balloons = new THREE.InstancedMesh(bal, mats.tint, 2);
    this.balloons.count = 0; this.balloons.frustumCulled = false; this.balloons.castShadow = false;
    this.balloons.setColorAt(0, new THREE.Color('#ffd23f')); this.balloons.setColorAt(1, new THREE.Color('#ffffff'));
    scene.add(this.balloons);
    // the pointer floats between the camera and the road ahead, so it is small and see-through, and drawn
    // over everything (on the Sundae Supreme it sits in front of the ice-cream cone)
    const arrowMat = createPlushMaterial();
    arrowMat.transparent = true; arrowMat.opacity = 0.7; arrowMat.depthWrite = false; arrowMat.depthTest = false;
    this.arrow = mk(buildArrow(), arrowMat); this.arrow.castShadow = false; this.arrow.renderOrder = 2;
    this.arrowYaw = 0;
    this.buttons = new THREE.InstancedMesh(buildButton(), mats.plain, 32);
    this.buttons.count = 0; this.buttons.castShadow = true; this.buttons.frustumCulled = false;
    scene.add(this.buttons);
    this._m = new THREE.Matrix4(); this._q = new THREE.Quaternion(); this._e = new THREE.Euler(); this._v = new THREE.Vector3(); this._s = new THREE.Vector3(1, 1, 1);
    this._q2 = new THREE.Quaternion();
  }
  hideAll() { this.gate.visible = this.gate2.visible = this.finish.visible = this.start.visible = this.arrow.visible = false; this.balloons.count = 0; this.buttons.count = 0; }
  placeGate(mesh, cp) { mesh.visible = true; mesh.position.set(cp.x, cp.y, cp.z); mesh.rotation.set(0, cp.yaw, 0); }
  setBalloons(list, t) {
    this.balloons.count = list.length;
    list.forEach((cp, k) => {
      const s = k === 0 ? 1 : 0.6;
      this._v.set(cp.x, cp.y + 24 * (k === 0 ? 1 : 0.8) + Math.sin(t * 1.3 + k) * 0.6, cp.z);
      this._e.set(Math.sin(t * 0.9 + k) * 0.06, t * 0.2, Math.cos(t * 1.1) * 0.06); this._q.setFromEuler(this._e);
      this._m.compose(this._v, this._q, this._s.set(s, s, s));
      this.balloons.setMatrixAt(k, this._m);
    });
    this.balloons.instanceMatrix.needsUpdate = true;
  }
  // cam: the camera position. The arrow turns on a dial that leans towards the camera, so even pointing
  // sideways it shows its face instead of a thin edge.
  updateArrow(dt, car, tx, tz, t, cam) {
    const a = this.arrow; a.visible = true;
    const want = Math.atan2(tx - car.pos.x, tz - car.pos.z);
    this.arrowYaw = wrapAngle(this.arrowYaw + wrapAngle(want - this.arrowYaw) * Math.min(1, dt * 8));
    a.position.set(car.pos.x, car.pos.y + Math.min(car.H || 2.4, 2.6) + 0.8 + Math.sin(t * 3) * 0.12, car.pos.z);
    const view = cam ? Math.atan2(car.pos.x - cam.x, car.pos.z - cam.z) : car.heading;
    this._e.set(0, view, 0); a.quaternion.setFromEuler(this._e);
    this._e.set(-0.6, 0, 0); a.quaternion.multiply(this._q2.setFromEuler(this._e)); // far edge up: faces the camera
    this._e.set(0, wrapAngle(this.arrowYaw - view), 0); a.quaternion.multiply(this._q2.setFromEuler(this._e));
    a.scale.set(0.6, 0.42, 0.82); // narrow, flat and short (it was 1.25 all round)
  }
  setButtons(list, t) {
    let n = 0;
    for (const b of list) {
      if (b.got) continue;
      this._v.set(b.x, b.y + Math.sin(t * 2 + b.x) * 0.25, b.z);
      this._e.set(0, t * 1.6 + b.z, 0); this._q.setFromEuler(this._e);
      this._m.compose(this._v, this._q, this._s.set(1, 1, 1));
      this.buttons.setMatrixAt(n++, this._m);
    }
    this.buttons.count = n; this.buttons.instanceMatrix.needsUpdate = true;
  }
}

function cpFrom(town, [i, j]) {
  const x = LX(i), z = LX(j);
  const alongX = !Number.isInteger(i); // the road runs along x here
  return { x, z, y: town.groundAt(x, z).h, yaw: alongX ? Math.PI / 2 : 0 };
}

// ---------------------------------------------------------------- races
export class RaceMode {
  // a race on a town course, or on a stunt park track
  static make(game, course, kind) { return course && course.stunt ? new StuntRace(game, course, kind) : new RaceMode(game, course, kind); }
  constructor(game, course, kind) {
    this.g = game; this.course = course; this.kind = kind; // 'race' | 'clock'
    this.racers = [];
    this.t = 0; this.count = 3.6; this.started = false; this.finished = 0; this.over = false; this.lastCount = 4;
    this.endT = 0;
    this.setup();
  }
  setup() {
    const game = this.g, course = this.course, T = game.town;
    this.cps = course.cps.map((c) => cpFrom(T, c));
    this.F = this.cps.map((c) => game.nav.field(c.x, c.z));
    const s0 = { x: LX(course.start.i), z: LX(course.start.j) };
    // course length along the roads, leg by leg (for positions and rubber-banding)
    this.cum = [0]; let acc = 0, px = s0.x, pz = s0.z;
    this.cps.forEach((c, k) => { acc += game.nav.dist(this.F[k], px, pz); this.cum.push(acc); px = c.x; pz = c.z; });
    this.length = acc;
  }
  get title() { return this.kind === 'race' ? 'Checkpoint Race' : 'Beat the Clock'; }
  // has car c got to checkpoint cp? / racer r passed one (point its driver at the next) / how far along r is
  reached(c, cp) { return (c.pos.x - cp.x) ** 2 + (c.pos.z - cp.z) ** 2 < CP_R * CP_R && Math.abs(c.pos.y - cp.y) < 7; }
  passed(r) { if (r.driver) r.driver.setField(this.F[r.cp]); }
  progress(r) { const c = r.car; return this.cum[r.cp] + (this.cum[r.cp + 1] - this.cum[r.cp]) - this.g.nav.dist(this.F[r.cp], c.pos.x, c.pos.z); }
  drive(r, dt) { r.driver.update(dt, this.g.obstacles); if (r.driver.hopeless) r.driver.unstick(); }

  start() {
    const g = this.g, c = this.course;
    const h = c.start.h, fx = Math.sin(h), fz = Math.cos(h), rx = -fz, rz = fx;
    const x0 = LX(c.start.i), z0 = LX(c.start.j);
    const slots = [[0, -2.9], [0, 2.9], [-9, -2.9], [-9, 2.9]];
    const player = g.player;
    const pSlot = this.kind === 'race' ? 2 : 0;
    const put = (car, k) => { const [a, l] = slots[k]; car.place(x0 + fx * a + rx * l, z0 + fz * a + rz * l, h); };
    put(player, this.kind === 'race' ? pSlot : 0);
    if (this.kind === 'clock') player.place(x0 - fx * 4, z0 - fz * 4, h);
    this.racers.push({ car: player, name: 'You', cp: 0, done: false, time: 0, prog: 0, me: true });
    if (this.kind === 'race') {
      const types = PLAYER_CARS.filter((t) => t !== player.type);
      const skills = [0.93, 0.97, 0.9], bases = [0.92, 0.95, 0.9];
      types.forEach((type, k) => {
        const car = g.addCar(type, CARS[type].color, tunedSpec(type, rivalLevels(player.type))); // as upgraded as yours
        put(car, [0, 1, 3][k]);
        const d = new Driver(car, g.nav, { skill: skills[k] });
        this.racers.push({ car, driver: d, name: RIVAL_NAMES[type], cp: 0, done: false, time: 0, prog: 0, base: bases[k] });
      });
    }
    // start gate just ahead of the grid
    const sg = { x: x0 + fx * 7, z: z0 + fz * 7, y: g.town.groundAt(x0 + fx * 7, z0 + fz * 7).h, yaw: Math.abs(fx) > 0.5 ? Math.PI / 2 : 0 };
    g.marks.placeGate(g.marks.start, sg);
    this.updateMarks(0);
    g.input.enabled = false;
    g.chase.reset(player);
  }

  myRacer() { return this.racers[0]; }

  update(dt) {
    const g = this.g, me = this.myRacer();
    if (!this.started) {
      this.count -= dt;
      const n = Math.ceil(this.count);
      if (n !== this.lastCount && n <= 3 && n >= 1) { g.ui.big(String(n), 'count'); g.sfx.beep(false); }
      this.lastCount = n;
      for (const r of this.racers) if (r.driver) { r.car.throttle = 0; r.car.brake = 0; r.car.steer = 0; }
      if (this.count <= 0) {
        this.started = true; g.input.enabled = true;
        g.ui.big('GO!', 'go'); g.sfx.beep(true);
        this.racers.forEach((r) => this.passed(r));
      }
      return;
    }
    if (!this.over) this.t += dt;
    if (this.t > 4) this.g.marks.start.visible = false;
    for (const r of this.racers) {
      if (r.done) continue;
      const cp = this.cps[r.cp], c = r.car;
      if (this.reached(c, cp)) {
        r.cp++;
        if (r.cp >= this.cps.length) {
          r.done = true; r.time = this.t; r.place = ++this.finished;
          if (r.me) this.finishMe();
          else if (r.driver) r.driver.F = null;
        } else {
          this.passed(r);
          if (r.me) {
            g.sfx.chime();
            const left = this.cps.length - r.cp;
            g.ui.big(left === 1 ? 'Last one!' : `Checkpoint ${r.cp}/${this.cps.length}`, 'cp');
          }
        }
      }
      r.prog = r.done ? 1e6 - r.time : this.progress(r);
    }
    // rubber band the rivals a little so races stay close
    for (const r of this.racers) {
      if (!r.driver) continue;
      if (r.done) { r.car.throttle = 0; r.car.brake = r.car.speed > 0.5 ? 0.6 : 0; r.car.steer = 0; continue; }
      const diff = r.prog - me.prog;
      r.car.topMul = clamp(r.base - diff * 0.0011, 0.7, 1.06);
      this.drive(r, dt);
    }
    const order = [...this.racers].sort((a, b) => (a.done && b.done ? a.time - b.time : b.prog - a.prog));
    order.forEach((r, k) => { r.pos = k + 1; });
    if (this.kind === 'clock' && !this.over && this.course.clock - this.t <= 0) {
      this.over = true; this.failed = true;
      g.ui.big("Time's up!", 'bad'); g.sfx.fail();
      this.endT = 2.2;
    }
    if (this.over) { this.endT -= dt; if (this.endT <= 0 && !this.shown) { this.shown = true; g.showResults(this.results()); } }
    this.updateMarks(dt);
  }

  finishMe() {
    const g = this.g, me = this.myRacer();
    this.over = true; this.endT = 2.6;
    g.input.enabled = false;
    const won = this.kind === 'clock' || me.place === 1;
    g.ui.big(this.kind === 'race' ? ['1st!', '2nd!', '3rd!', '4th'][me.place - 1] : 'Made it!', won ? 'go' : 'cp');
    g.sfx.fanfare(won);
    g.fx.sparkle(me.car.pos.x, me.car.pos.y + 2, me.car.pos.z, 24, '#ffd23f');
  }

  results() {
    const me = this.myRacer(), key = `best.${this.course.id}.${this.kind}`;
    const prev = store.get(key, null);
    let isBest = false;
    if (!this.failed && me.done && (prev == null || me.time < prev)) { store.set(key, me.time); isBest = true; }
    const rows = this.kind === 'race' ? [...this.racers].sort((a, b) => (a.done && b.done ? a.time - b.time : a.done ? -1 : b.done ? 1 : b.prog - a.prog)).map((r, k) => ({ pos: k + 1, name: r.name, time: r.done ? fmtTime(r.time) : '--', me: !!r.me })) : null;
    // points for the garage: by finishing place (or for beating the clock), a bonus for a first ever win
    const ci = this.course.tier ?? Math.max(0, COURSES.indexOf(this.course)), ok = !this.failed && me.done;
    let earned = payout(this.kind, ci, me.place || 4, ok), bonus = 0;
    if (this.kind === 'race' && me.done && me.place === 1) {
      if (!store.get(`win.${this.course.id}`, false)) bonus = 1000 * (ci + 1);
      store.set(`win.${this.course.id}`, true);
    }
    if (isBest && this.kind === 'clock') earned += 300;
    earned += bonus;
    earn(earned);
    return {
      earned, bonus,
      title: this.failed ? "Time's up!" : this.kind === 'race' ? (me.place === 1 ? 'You won!' : `You came ${['1st', '2nd', '3rd', '4th'][me.place - 1]}`) : 'Beat the clock!',
      sub: this.course.name,
      time: me.done ? fmtTime(me.time) : '--', best: fmtTime(store.get(key, Infinity)), isBest, rows,
      left: this.kind === 'clock' && !this.failed ? fmtTime(this.course.clock - me.time) : null
    };
  }

  updateMarks(dt) {
    const g = this.g, m = g.marks, me = this.myRacer();
    const i = Math.min(me.cp, this.cps.length - 1);
    const cur = this.cps[i], nxt = this.cps[i + 1];
    const last = i === this.cps.length - 1;
    m.gate.visible = false; m.gate2.visible = false; m.finish.visible = false;
    if (!me.done) {
      m.placeGate(last ? m.finish : m.gate, cur);
      if (nxt) m.placeGate(nxt === this.cps[this.cps.length - 1] ? m.finish : m.gate2, nxt);
      m.setBalloons(nxt ? [cur, nxt] : [cur], g.time);
      if (this.arrow !== false) m.updateArrow(dt, me.car, cur.x, cur.z, g.time, g.gfx.camera.position);
    } else { m.arrow.visible = false; m.balloons.count = 0; }
  }

  hud() {
    const me = this.myRacer();
    const left = this.kind === 'clock' ? Math.max(0, this.course.clock - this.t) : null;
    return { kind: this.kind, pos: me.pos || this.racers.length, of: this.racers.length, cp: Math.min(me.cp + (me.done ? 0 : 1), this.cps.length), cps: this.cps.length, t: this.t, left, counting: !this.started };
  }

  mapMarks() {
    const me = this.myRacer(), out = [];
    if (!me.done) { const c = this.cps[me.cp]; out.push({ x: c.x, z: c.z, kind: 'cp' }); const n = this.cps[me.cp + 1]; if (n) out.push({ x: n.x, z: n.z, kind: 'cp2' }); }
    for (const r of this.racers) if (!r.me) out.push({ x: r.car.pos.x, z: r.car.pos.z, kind: 'rival', color: '#' + r.car.color.getHexString() });
    return out;
  }

  cleanup() {
    for (const r of this.racers) if (!r.me) this.g.removeCar(r.car);
    this.g.marks.hideAll();
  }
}

// ---------------------------------------------------------------- stunt park races
// The same races on a stunt track: checkpoints are distances along it, everyone rides it with a TrackRider,
// and a car that falls off is put back at its last checkpoint.
export class StuntRace extends RaceMode {
  setup() {
    const g = this.g;
    this.park = stuntPark(g.scene, g.mats, this.course.stunt, GRAV);
    g.gfx.setSkyTint(this.park.info ? skyOf(this.park.info.theme) : null);
    const tr = this.tr = this.park.track;
    this.cps = [...tr.cps, tr.finish].map((s) => this.gateAt(s));
    this.length = tr.finish;
    this.s0 = 34; // the front of the starting grid
    this.arrow = false; // one road: no pointer needed
  }
  gateAt(s) { const F = frameAt(this.tr, s, {}); return { s, x: F.x, y: F.y, z: F.z, yaw: Math.atan2(F.Tx, F.Tz) }; }
  start() {
    const g = this.g, tr = this.tr, player = g.player;
    const slots = [[0, -2.9], [0, 2.9], [-9, -2.9], [-9, 2.9]];
    const put = (car, s, d) => { const r = new TrackRider(car, tr, GRAV); r.place(s, d); r.safeS = s; return r; };
    if (this.kind === 'race') put(player, this.s0 + slots[2][0], -slots[2][1]); else put(player, this.s0 - 4, 0);
    this.racers.push({ car: player, name: 'You', cp: 0, done: false, time: 0, prog: 0, me: true });
    if (this.kind === 'race') {
      const types = PLAYER_CARS.filter((t) => t !== player.type);
      const skills = [0.93, 0.97, 0.9], bases = [0.92, 0.95, 0.9], lanes = [-2.2, 0.4, 2.6];
      types.forEach((type, k) => {
        const car = g.addCar(type, CARS[type].color, tunedSpec(type, rivalLevels(player.type)));
        const [a, l] = slots[[0, 1, 3][k]];
        const r = put(car, this.s0 + a, -l);
        this.racers.push({ car, driver: new TrackDriver(car, r, { skill: skills[k], lane: lanes[k] }), name: RIVAL_NAMES[type], cp: 0, done: false, time: 0, prog: 0, base: bases[k] });
      });
    }
    g.marks.placeGate(g.marks.start, this.gateAt(this.s0 + 7));
    this.updateMarks(0);
    g.input.enabled = false;
    g.chase.reset(player);
    const M = this.park.map;
    g.minimap.setBase(M.canvas, M.ox, M.oz);
  }
  reached(c, cp) { const R = c.trk; return !!R && !R.fell && !R.off && R.s >= cp.s; } // (not flying past it off the track)
  passed(r) { if (r.cp > 0) r.car.trk.safeS = this.cps[r.cp - 1].s; }
  progress(r) { return r.car.trk.s; }
  drive(r, dt) {
    const p = this.g.player;
    r.driver.near = p ? r.car.pos.distanceTo(p.pos) : 99;
    r.driver.update(dt);
  }
  update(dt) {
    super.update(dt);
    const g = this.g, me = this.myRacer();
    cullPark(g.gfx.camera, g.gfx.quality === 'low' ? g.scene.fog.far : Infinity); // Low skips road past the fog
    if (me.done) { me.car.throttle = 0; me.car.brake = me.car.speed > 0.5 ? 0.7 : 0; } // pull up after the line
    for (const r of this.racers) {
      const R = r.car.trk;
      if (R && R.wentOff) { R.wentOff = false; if (r.me && !r.done) { g.ui.big('Off the track!', 'bad'); g.sfx.fall(); } }
      if (!R || !R.respawned) continue;
      R.respawned = false;
      g.fx.stuffing(r.car.pos.x, r.car.pos.y + 1, r.car.pos.z, 10, 0.6);
      if (r.me) { g.chase.reset(r.car); g.ui.big('Back on track!', 'cp'); }
    }
  }
  // the reset button: back to the last checkpoint
  respawnMe() { const R = this.g.player && this.g.player.trk; if (R && !this.over) R.respawn(); }
  onLand(car, e) { if (car === this.g.player && e.air > 1.1) this.g.ui.popup(e.air > 2 ? 'HUGE AIR!' : 'BIG AIR!', '#8fd6b4'); }
  cleanup() { super.cleanup(); hidePark(); this.g.gfx.setSkyTint(null); this.g.minimap.useTown(); }
}

// ---------------------------------------------------------------- joyride
const BUTTON_SPOTS = [
  [0, 90], [-60, 96, 6.2], [120, -120], [-240, 212], [240, 150], [300, -300], [-300, 300], [-300, -300], [300, 300],
  [0, -326], [328, 0], [-303, -138, 5.2], [303, 132, 5.2], [60, -60], [-120, -90], [-150, -60], [90, 240], [180, 90], [-180, 90], [0, 0]
];
export class JoyrideMode {
  constructor(game) {
    this.g = game; this.kind = 'joyride';
    this.score = 0; this.best = store.get('best.joyride', 0);
    this.combo = 1; this.comboT = 0; this.driftT = 0; this.driftPts = 0;
    this.smashed = 0;
    const got = new Set(store.get('buttons', []));
    this.buttons = BUTTON_SPOTS.map(([x, z, y], i) => ({ i, x, z, y: y ?? game.town.groundAt(x, z).h + 1.4, got: got.has(i) }));
    this.t = 0;
  }
  get title() { return 'Joyride'; }
  start() {
    const g = this.g;
    g.player.place(-30, 3, Math.PI / 2);
    g.chase.reset(g.player);
    g.input.enabled = true;
    g.cops.enabled = true;
    g.ui.big('Joyride!', 'go');
    setTimeout(() => g.ui.toast('Smash stuff for points, find the golden buttons, and keep away from the Fuzz!'), 1600);
  }
  add(pts, label, color = '#ffd23f') {
    const p = Math.round(pts * this.combo);
    this.score += p;
    earn(p); // every point also goes to the garage bank
    this.g.ui.popup(`+${p} ${label}`, color);
    this.comboT = 3.2; this.combo = Math.min(5, this.combo + 0.25);
    if (this.score > this.best) { this.best = this.score; store.set('best.joyride', this.best); }
  }
  onSmash(prop, car) { if (car !== this.g.player) return; this.smashed++; this.add(prop.def.pts, prop.type === 'lamp' ? 'LAMP' : prop.type.toUpperCase()); this.g.cops.addHeat(3); }
  onKnock(tc, car) { if (car !== this.g.player) return; this.add(20, 'BUMP!', '#7fc8f0'); this.g.cops.addHeat(8); }
  onBonk(p, car) { if (car !== this.g.player) return; this.g.ui.popup('Oops! Sorry!', '#f7a1c4'); this.g.cops.addHeat(p.blast ? 5 : 14); }
  onLand(car, e) { if (car !== this.g.player || e.air < 0.9) return; this.add(Math.round(e.air * 45), e.air > 2 ? 'HUGE AIR!' : 'BIG AIR', '#8fd6b4'); }
  onBusted() {
    const lose = Math.max(50, Math.round(this.score * 0.2));
    this.score = Math.max(0, this.score - lose); this.combo = 1;
    this.g.ui.big('BUSTED!', 'bad'); this.g.ui.popup(`-${lose} fine`, '#e84a5f');
  }
  // a car burst (by: the car that knocked it to bits, if one did): wrecking yourself costs the combo; wrecking a cop
  // pays, and brings more of them
  onWreck(car, by) {
    const g = this.g;
    if (car === g.player) { this.combo = 1; this.comboT = 0; return true; }
    if (by === g.player && g.cops.list.some((k) => k.car === car)) { this.add(250, 'COP WRECKED!', '#ff8a3d'); g.cops.addHeat(20); return true; }
    return false;
  }
  onEscaped(level) { this.g.ui.big('Got away!', 'go'); this.add(150 * level, 'ESCAPE', '#8fd6b4'); }
  update(dt) {
    const g = this.g, P = g.player;
    this.t += dt;
    if (this.comboT > 0) { this.comboT -= dt; if (this.comboT <= 0) this.combo = 1; }
    // drifting
    if (P.onGround && P.slip > 4.5 && Math.abs(P.speed) > 9) { this.driftT += dt; this.driftPts += dt * Math.abs(P.speed) * 1.2; }
    else { if (this.driftT > 0.9) this.add(Math.round(this.driftPts), 'DRIFT', '#c3aed6'); this.driftT = 0; this.driftPts = 0; }
    // golden buttons
    for (const b of this.buttons) {
      if (b.got) continue;
      if ((P.pos.x - b.x) ** 2 + (P.pos.z - b.z) ** 2 < 3.6 * 3.6 && Math.abs(P.pos.y + 1 - b.y) < 3.2) {
        b.got = true;
        store.set('buttons', this.buttons.filter((x) => x.got).map((x) => x.i));
        g.fx.sparkle(b.x, b.y, b.z, 30, '#ffd23f');
        g.sfx.coin();
        const n = this.buttons.filter((x) => x.got).length;
        g.ui.big(n === this.buttons.length ? 'All the buttons!' : `Golden button ${n}/${this.buttons.length}`, 'cp');
        this.add(n === this.buttons.length ? 2000 : 100, 'BUTTON', '#ffd23f');
      }
    }
    g.marks.setButtons(this.buttons, g.time);
  }
  hud() { return { kind: 'joyride', score: this.score, best: this.best, combo: this.combo, buttons: this.buttons.filter((b) => b.got).length, of: this.buttons.length, heat: this.g.cops.level() }; }
  mapMarks() {
    const out = [];
    for (const b of this.buttons) if (!b.got) out.push({ x: b.x, z: b.z, kind: 'button' });
    for (const c of this.g.cops.list) out.push({ x: c.car.pos.x, z: c.car.pos.z, kind: 'cop' });
    return out;
  }
  cleanup() { this.g.cops.clear(); this.g.cops.enabled = false; this.g.marks.hideAll(); }
}
