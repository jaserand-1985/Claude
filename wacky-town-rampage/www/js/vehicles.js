// Plush cars: their stitched-together models and the arcade driving physics shared by the player,
// rival racers, cops and (once bumped) traffic.
import * as THREE from 'three';
import { PlushBuilder, style, TRS, col } from './plushgeo.js';
import { FAB, PAT, SEAM } from './fabric.js';
import { clamp, damp, wrapAngle, lerp } from './util.js';
import { WATER_Y } from './town.js';

export const GRAV = 15;
// Every car's tyres hold half as much again sideways as its grip figure below says (so less sliding about); how
// fast it can turn at speed still goes by the figure itself, so the steering feels the same.
export const TYRE = 1.5;

// Driving specs. accel = m/s^2 off the line, top = top speed in m/s (x 2.237 for mph), pow = how long the pull
// lasts (higher keeps pulling close to top speed), grip = lateral grip (g), steer = yaw rate at full lock (rad/s),
// gears = gearbox (for the engine sound), ability = the car's special (ABILITIES below).
// Stock top speeds run from 120 mph (Sundae Supreme) to 145 mph (Zippity); Engine upgrades take any car to 180.
export const MPH = 2.237;
export const TOP_MAX = 180 / MPH;
export const CARS = {
  jumper: { name: 'Puddle Jumper', blurb: 'Bouncy little all-rounder, quickest off the line', color: '#3fb8af', accel: 17, pow: 2.2, top: 128 / MPH, reverse: 10, brake: 31, grip: 1.65, steer: 2.3, steerFall: 0.012, drag: 0.012, roll: 0.6, mass: 1.0, length: 4.2, width: 2.1, bounce: 0.5, model: 'jumper', gears: 7, ability: 'jump' },
  zippy: { name: 'Zippity', blurb: 'The fastest of the lot, and slippery with it', color: '#e84a5f', accel: 15.5, pow: 3.4, top: 145 / MPH, reverse: 10, brake: 32, grip: 1.38, steer: 2.15, steerFall: 0.014, drag: 0.01, roll: 0.5, mass: 0.85, length: 4.4, width: 2.2, bounce: 0.4, model: 'zippy', gears: 10, ability: 'nitro' },
  sundae: { name: 'Sundae Supreme', blurb: 'Heavy ice-cream truck: shoves everything', color: '#f7a1c4', accel: 12, pow: 2.6, top: 120 / MPH, reverse: 8, brake: 27, grip: 1.55, steer: 1.85, steerFall: 0.01, drag: 0.014, roll: 0.7, mass: 2.2, length: 5.4, width: 2.4, bounce: 0.35, model: 'sundae', gears: 6, ability: 'shock' },
  hotdog: { name: 'Hot Dogger', blurb: 'A sausage on wheels. Drifts like a dream', color: '#f2a541', accel: 15.5, pow: 2.8, top: 135 / MPH, reverse: 9, brake: 29, grip: 1.25, steer: 2.45, steerFall: 0.012, drag: 0.011, roll: 0.55, mass: 1.1, length: 4.8, width: 2.1, bounce: 0.5, model: 'hotdog', gears: 8, ability: 'grip' },
  police: { name: 'Fuzz Cruiser', color: '#ffffff', accel: 15.5, pow: 2.8, top: 130 / MPH, reverse: 9, brake: 30, grip: 1.6, steer: 2.2, steerFall: 0.012, drag: 0.012, roll: 0.6, mass: 1.3, length: 4.5, width: 2.15, bounce: 0.4, model: 'police', gears: 6 },
  sedan: { name: 'Sedan', color: '#7fc8f0', accel: 9, top: 26, reverse: 7, brake: 22, grip: 1.4, steer: 1.9, steerFall: 0.01, drag: 0.015, roll: 0.7, mass: 1.1, length: 4.4, width: 2.1, bounce: 0.4, model: 'sedan' },
  van: { name: 'Van', color: '#f2c14e', accel: 8, top: 24, reverse: 7, brake: 20, grip: 1.3, steer: 1.7, steerFall: 0.01, drag: 0.016, roll: 0.8, mass: 1.5, length: 4.8, width: 2.2, bounce: 0.35, model: 'van' },
  bus: { name: 'Bus', color: '#f2a541', accel: 6, top: 21, reverse: 6, brake: 18, grip: 1.3, steer: 1.4, steerFall: 0.01, drag: 0.018, roll: 0.9, mass: 3.2, length: 8.4, width: 2.5, bounce: 0.3, model: 'bus' }
};

// Specials. Each recharges over `cool` seconds once used; Special upgrades make them stronger and quicker to refill.
export const ABILITIES = {
  jump: { name: 'Spring Jump', short: 'Jump', blurb: 'Suspension jacks pop the car into the air, over traffic, cops and even the river.', cool: 4.5 },
  nitro: { name: 'Nitro', short: 'Nitro', blurb: 'A blast of extra speed for a few seconds.', cool: 9 },
  grip: { name: 'Super Grip', short: 'Grip', blurb: 'Sticky tyres for a few seconds: take corners flat out.', cool: 10 },
  shock: { name: 'Sprinkle Blast', short: 'Blast', blurb: 'A shockwave that knocks cars, cops and props flying.', cool: 11 }
};
export const PLAYER_CARS = ['jumper', 'zippy', 'sundae', 'hotdog'];
const ABIL_MIN = 0.05; // a special this empty does nothing yet

// ---------------------------------------------------------------- models
const WHEEL_R = 0.46;
const fleece = (c, extra = {}) => style({ color: c, fab: FAB.FLEECE, seam: SEAM.STITCHED, ...extra });
const tintFleece = (extra = {}) => style({ color: '#ffffff', fab: FAB.FLEECE, seam: SEAM.STITCHED, tint: 1, ...extra });
const winSide = (tint, c = '#ffffff', mx = 0.24) => style({ color: c, fab: FAB.FLEECE, pat: PAT.CARWIN, pp: [mx, 0.14, 0.12, 0.22], seam: SEAM.STITCHED, tint });
const lamp = (c, glow, night) => style({ color: c, fab: FAB.VINYL, pat: PAT.LAMP, pp: [glow, night, 0, 0], seam: SEAM.NONE });

function cabin(b, w, h, d, y, z, tint, c) {
  const W = winSide(tint, c);
  b.box({ w, h, d, r: Math.min(0.4, h * 0.45), puff: 0.08, seg: 0.8, style: W, faces: { py: tint ? tintFleece() : fleece(c) }, m: TRS(0, y, z) });
}
function lightsAndBumpers(b, L, W, y, tintBody) {
  for (const sx of [-1, 1]) {
    b.sphere({ r: 0.23, sz: 0.62, w: 12, h: 8, style: lamp('#fff8dc', 0.35, 2.5), m: TRS(sx * (W / 2 - 0.45), y + 0.12, L / 2 + 0.03) });
    b.geometry(new THREE.TorusGeometry(0.235, 0.055, 6, 18), style({ color: '#cfd2dc', fab: FAB.VINYL, seam: SEAM.NONE }), TRS(sx * (W / 2 - 0.45), y + 0.12, L / 2 + 0.03), 1);
    b.sphere({ r: 0.15, sz: 0.6, w: 8, h: 6, style: lamp('#ff4a3a', 0.6, 1.2), m: TRS(sx * (W / 2 - 0.35), y + 0.12, -L / 2 + 0.05) });
  }
  const bump = style({ color: '#f4efe6', fab: FAB.CORD, seam: SEAM.CREASE });
  for (const sz of [-1, 1]) b.cyl({ r: 0.2, h: W - 0.2, rr: 0.1, n: 8, style: bump, capBottom: bump, m: TRS(0, y - 0.22, sz * (L / 2 + 0.02), 0, 0, Math.PI / 2) });
}

export function buildCarGeometry(model, color, opts = {}) {
  const b = new PlushBuilder();
  const tint = opts.tint ? 1 : 0;
  const body = tint ? tintFleece() : fleece(color);
  const wheels = opts.wheels !== false; // merged (non-turning) wheels for traffic
  let L = 4.2, W = 2.1, wheelZ = 1.35, wheelX = 0.98, wr = WHEEL_R;
  switch (model) {
    case 'jumper': {
      b.box({ w: W, h: 0.78, d: L, r: 0.36, puff: 0.14, seg: 0.8, style: body, m: TRS(0, 0.82, 0) });
      cabin(b, 1.84, 0.86, 2.3, 1.62, -0.25, tint, color);
      b.cyl({ r: 0.035, h: 1.1, rr: 0, n: 5, style: style({ color: '#2a2d43', fab: FAB.VINYL, seam: SEAM.NONE }), m: TRS(-0.6, 2.4, -1.1) });
      b.sphere({ r: 0.22, w: 8, h: 6, style: style({ color: '#f2c14e', fab: FAB.TERRY, seam: SEAM.NONE }), m: TRS(-0.6, 2.98, -1.1) });
      lightsAndBumpers(b, L, W, 0.82, body);
      break;
    }
    case 'zippy': {
      L = 4.4; W = 2.2; wheelZ = 1.42; wheelX = 1.02;
      b.box({ w: W, h: 0.62, d: L, r: 0.3, puff: 0.1, seg: 0.8, style: body, faces: { py: tint ? tintFleece({ pat: PAT.STRIPES, pp: [0.32, ...col('#fff6e0')] }) : fleece(color, { pat: PAT.STRIPES, pp: [0.32, ...col('#fff6e0')] }) }, m: TRS(0, 0.72, 0) });
      cabin(b, 1.7, 0.62, 1.7, 1.33, -0.35, tint, color);
      b.box({ w: 2.1, h: 0.14, d: 0.55, r: 0.06, puff: 0.03, seg: 1, style: style({ color: '#2a2d43', fab: FAB.FELT, seam: SEAM.STITCHED }), m: TRS(0, 1.55, -2.0) });
      for (const sx of [-0.6, 0.6]) b.box({ w: 0.12, h: 0.5, d: 0.2, r: 0.05, puff: 0, seg: 1, style: style({ color: '#2a2d43', fab: FAB.FELT, seam: SEAM.NONE }), m: TRS(sx, 1.25, -2.0) });
      lightsAndBumpers(b, L, W, 0.72, body);
      wr = 0.48;
      break;
    }
    case 'police': case 'sedan': {
      L = model === 'police' ? 4.5 : 4.4; W = 2.15;
      const lowerC = model === 'police' ? '#2a2d43' : null;
      b.box({ w: W, h: 0.8, d: L, r: 0.34, puff: 0.12, seg: 0.8, style: lowerC ? fleece('#ffffff') : body, faces: lowerC ? { px: fleece(lowerC), nx: fleece(lowerC) } : undefined, m: TRS(0, 0.82, 0) });
      cabin(b, 1.86, 0.8, 2.2, 1.62, -0.2, model === 'police' ? 0 : tint, model === 'police' ? '#ffffff' : color);
      if (model === 'police') {
        b.box({ w: 1.5, h: 0.3, d: 0.5, r: 0.12, puff: 0.05, seg: 1, style: style({ color: '#2a2d43', fab: FAB.FELT, seam: SEAM.NONE }), m: TRS(0, 2.15, -0.2) });
        b.sphere({ r: 0.28, w: 8, h: 6, style: style({ color: '#ff3020', fab: FAB.VINYL, pat: PAT.SIREN, pp: [0, 1, 0, 0], seam: SEAM.NONE }), m: TRS(-0.45, 2.4, -0.2) });
        b.sphere({ r: 0.28, w: 8, h: 6, style: style({ color: '#3050ff', fab: FAB.VINYL, pat: PAT.SIREN, pp: [1, 1, 0, 0], seam: SEAM.NONE }), m: TRS(0.45, 2.4, -0.2) });
        // a felt star badge on each door
        for (const sx of [-1, 1]) b.cyl({ r: 0.34, h: 0.06, rr: 0, n: 5, style: style({ color: '#f2c14e', fab: FAB.FELT, seam: SEAM.STITCH_ONLY }), m: TRS(sx * (W / 2 + 0.02), 0.95, 0.2, 0, 0, sx * Math.PI / 2) });
      }
      if (model === 'sedan' && opts.taxi) {
        b.box({ w: 0.9, h: 0.38, d: 0.5, r: 0.12, puff: 0.04, seg: 1, style: lamp('#fff1a0', 0.4, 1.5), m: TRS(0, 2.2, -0.2) });
      }
      lightsAndBumpers(b, L, W, 0.82, body);
      break;
    }
    case 'van': {
      L = 4.8; W = 2.2; wheelZ = 1.6;
      b.box({ w: W, h: 1.9, d: L, r: 0.45, puff: 0.14, seg: 0.9, style: body, faces: { px: winSide(tint, color, 0.3), nx: winSide(tint, color, 0.3) }, m: TRS(0, 1.45, 0) });
      b.box({ w: W - 0.1, h: 0.9, d: 0.5, r: 0.2, puff: 0.05, seg: 1, style: winSide(tint, color, 0.15), m: TRS(0, 1.9, L / 2 - 0.2) });
      lightsAndBumpers(b, L, W, 0.82, body);
      break;
    }
    case 'bus': {
      L = 8.4; W = 2.5; wheelZ = 2.9; wheelX = 1.15;
      b.box({ w: W, h: 2.6, d: L, r: 0.5, puff: 0.18, seg: 1.2, style: body, faces: { px: style({ color: '#ffffff', fab: FAB.FLEECE, pat: PAT.WINDOWS, pp: [1.6, 1.3, 0.72, 0.6], seam: SEAM.STITCHED, tint }), nx: style({ color: '#ffffff', fab: FAB.FLEECE, pat: PAT.WINDOWS, pp: [1.6, 1.3, 0.72, 0.6], seam: SEAM.STITCHED, tint }), pz: winSide(tint, color, 0.2) }, m: TRS(0, 1.8, 0) });
      lightsAndBumpers(b, L, W, 0.82, body);
      break;
    }
    case 'sundae': {
      L = 5.4; W = 2.4; wheelZ = 1.8; wheelX = 1.1;
      b.box({ w: W, h: 0.8, d: L, r: 0.34, puff: 0.12, seg: 0.9, style: fleece('#fff3dc'), m: TRS(0, 0.82, 0) });
      cabin(b, 2.2, 1.0, 1.5, 1.7, 1.6, 0, '#fff3dc');
      b.box({ w: W, h: 2.0, d: 3.4, r: 0.4, puff: 0.15, seg: 0.9, style: style({ color: color, fab: FAB.FLEECE, pat: PAT.DOTS, pp: [0.7, 0.12, 0, 0], seam: SEAM.STITCHED, tint }), faces: { px: style({ color, fab: FAB.FLEECE, pat: PAT.CARWIN, pp: [0.5, 0.4, 0.5, 0.2], seam: SEAM.STITCHED, tint }) }, m: TRS(0, 2.1, -0.8) });
      // the giant cone on the roof: knit waffle cone, three scoops and a cherry
      b.geometry(new THREE.ConeGeometry(0.75, 1.9, 12, 1, true), style({ color: '#d9a066', fab: FAB.KNIT, seam: SEAM.NONE, scale: 0.5 }), TRS(0, 3.75, -0.8, 0, Math.PI), 1.5);
      b.sphere({ r: 0.72, w: 10, h: 7, style: style({ color: '#f7a1c4', fab: FAB.TERRY, seam: SEAM.NONE, scale: 0.5 }), m: TRS(0, 4.85, -0.8) });
      b.sphere({ r: 0.6, w: 10, h: 7, style: style({ color: '#a8e6cf', fab: FAB.TERRY, seam: SEAM.NONE, scale: 0.5 }), m: TRS(0, 5.6, -0.8) });
      b.sphere({ r: 0.48, w: 10, h: 7, style: style({ color: '#8a5a3c', fab: FAB.TERRY, seam: SEAM.NONE, scale: 0.5 }), m: TRS(0, 6.22, -0.8) });
      b.sphere({ r: 0.2, w: 8, h: 6, style: style({ color: '#e0202f', fab: FAB.VINYL, seam: SEAM.NONE }), m: TRS(0, 6.75, -0.8) });
      lightsAndBumpers(b, L, W, 0.82, body);
      break;
    }
    case 'hotdog': {
      L = 4.8; W = 2.1; wheelZ = 1.55;
      // bun (two long puffy halves) and the sausage
      for (const sx of [-1, 1]) b.box({ w: 0.95, h: 0.95, d: L, r: 0.44, puff: 0.12, seg: 0.9, style: style({ color: '#e8b673', fab: FAB.FLEECE, seam: SEAM.STITCHED }), m: TRS(sx * 0.55, 0.9, 0) });
      b.sphere({ r: 0.62, sz: 4.0, w: 12, h: 8, style: style({ color: color, fab: FAB.FLEECE, seam: SEAM.STITCHED, tint }), m: TRS(0, 1.35, 0) });
      // a mustard zigzag of yarn
      for (let k = 0; k < 7; k++) b.box({ w: 0.7, h: 0.1, d: 0.12, r: 0.04, puff: 0, seg: 1, style: style({ color: '#ffd23f', fab: FAB.KNIT, seam: SEAM.NONE }), m: TRS(0, 1.94, -1.6 + k * 0.53, k % 2 ? 0.6 : -0.6) });
      cabin(b, 1.4, 0.6, 0.9, 1.85, -1.35, 0, '#fff3dc');
      lightsAndBumpers(b, L, W, 0.82, body);
      break;
    }
  }
  if (wheels) for (const [sx, sz] of [[1, 1], [-1, 1], [1, -1], [-1, -1]]) addWheel(b, TRS(sx * wheelX, wr, sz * wheelZ, 0, 0, sx * Math.PI / 2), wr);
  const g = b.build(true);
  return { geo: g, L, W, wheelZ, wheelX, wr };
}

function addWheel(b, m, r = WHEEL_R) {
  // a corduroy tyre with a big sewing button for a hubcap; local axis = Y (outward)
  b.cyl({ r, h: 0.4, rr: 0.14, n: 14, style: style({ color: '#2f3040', fab: FAB.CORD, seam: SEAM.CREASE, scale: 0.35 }), cap: style({ color: '#f2c14e', fab: FAB.VINYL, pat: PAT.BUTTON, pp: [0.1, 0.055, r - 0.14, 0], seam: SEAM.NONE }), capBottom: style({ color: '#2f3040', fab: FAB.CORD, seam: SEAM.NONE }), m });
}
let _wheelGeo = null;
export function wheelGeometry() {
  if (_wheelGeo) return _wheelGeo;
  const b = new PlushBuilder();
  addWheel(b, TRS(0, 0, 0, 0, 0, -Math.PI / 2)); // axis along +x (outward for the right side)
  return (_wheelGeo = b.build(true));
}

// ---------------------------------------------------------------- damage
// Knocks dent the body; harder ones split a seam so stuffing pokes out and make the car slower and wobblier;
// a huge one, or one too many, wrecks it: it bursts into stuffing and comes back fixed. Left alone for a while,
// a car fluffs back up.
// min: knocks below this (m/s of speed change) only dent; per: damage per m/s over it; wreck: one knock this
// hard wrecks outright; slow: damage where the car starts to lose speed; heal: per second, after rest seconds.
export const DMG = { min: 6, per: 1 / 100, wreck: 65, slow: 0.3, heal: 0.035, rest: 5 };
// how hard each car is to hurt: the ice-cream truck shrugs knocks off, Zippity crumples
const ARMOR = { jumper: 1.1, zippy: 0.85, sundae: 1.5, hotdog: 1.0, police: 1.0 };
const MAX_TUFTS = 6;
const DENT_SHADE = 2.4; // how much more a dent's slope tilts the light than it really would
let _tuftGeo = null;
// a split seam: a dark rip with puffs of stuffing bulging out of it (local +y = out of the body)
function tuftGeometry() {
  if (_tuftGeo) return _tuftGeo;
  const b = new PlushBuilder();
  const fluff = style({ color: '#fffdf6', fab: FAB.TERRY, seam: SEAM.NONE, scale: 0.4 });
  b.sphere({ r: 0.34, sz: 0.16, w: 10, h: 5, style: style({ color: '#3a3346', fab: FAB.FELT, seam: SEAM.NONE }), m: TRS(0, 0, 0, 0, Math.PI / 2) });
  for (const [x, y, z, r] of [[0, 0.1, 0, 0.2], [0.17, 0.05, 0.12, 0.15], [-0.15, 0.06, -0.13, 0.16], [0.05, 0.2, -0.04, 0.12]]) b.sphere({ r, w: 8, h: 6, style: fluff, m: TRS(x, y, z) });
  return (_tuftGeo = b.build());
}
const _v = new THREE.Vector3(), _q = new THREE.Quaternion(), _q2 = new THREE.Quaternion(), _up = new THREE.Vector3(0, 1, 0), _s = new THREE.Vector3(), _sc = new THREE.Vector3(), _mt = new THREE.Matrix4();

// A drivable car: model group + physics state.
export class Car {
  // spec: the stats to drive with (the garage's upgraded copy for the player and rivals), else stock
  constructor(type, town, mats, color, spec) {
    this.type = type;
    this.spec = spec || CARS[type];
    this.town = town;
    this.color = new THREE.Color(color || this.spec.color);
    const built = buildCarGeometry(this.spec.model, color || this.spec.color, { tint: true, wheels: false, taxi: false });
    this.L = built.L; this.W = built.W;
    built.geo.computeBoundingBox(); this.H = built.geo.boundingBox.max.y; // roof (or ice-cream cone) height
    this.group = new THREE.Group();
    this.body = new THREE.Group();
    // per-car colour: a one-instance instanced mesh so the tint attribute applies
    const im = new THREE.InstancedMesh(built.geo, mats.tint, 1);
    im.setMatrixAt(0, new THREE.Matrix4()); im.setColorAt(0, this.color);
    im.castShadow = true; im.receiveShadow = true; im.frustumCulled = false;
    this.body.add(im);
    this.group.add(this.body);
    this.wheels = [];
    const wg = wheelGeometry();
    for (const [sx, sz] of [[1, 1], [-1, 1], [1, -1], [-1, -1]]) {
      const w = new THREE.Mesh(wg, mats.plain);
      w.position.set(sx * built.wheelX, built.wr, sz * built.wheelZ);
      w.rotation.order = 'YXZ';
      if (sx < 0) w.scale.x = -1;
      w.castShadow = true;
      w.userData = { sx, sz, front: sz > 0 };
      this.group.add(w); this.wheels.push(w);
    }
    // a soft blob shadow helps it sit on the felt even where the shadow map is coarse
    this.pos = new THREE.Vector3();
    this.vel = new THREE.Vector3();
    this.heading = 0; this.yawRate = 0;
    this.vy = 0; this.onGround = true; this.air = 0; this.slopeVy = 0;
    this.steer = 0; this.throttle = 0; this.brake = 0; this.handbrake = false;
    this.speed = 0; this.slip = 0; this.boost = 1; this.topMul = 1; this.accMul = 1;
    this.boostAcc = 1; this.gripBoost = 1; this.yawBoost = 1;
    // the special: charge 0..1 (ready at 1), how long its effect still runs, and its upgrade level
    const ab = this.spec.ability;
    this.abil = ab ? { kind: ab, charge: 1, active: 0, lvl: this.spec.abilityLvl || 0 } : null;
    this.pitch = 0; this.pitchV = 0; this.roll = 0; this.rollV = 0; this.squash = 0; this.squashV = 0;
    this.spin = 0; this.steerVis = 0;
    this.r = this.W * 0.5;
    this.half = Math.max(0.2, this.L * 0.5 - this.r * 0.9);
    this.mass = this.spec.mass;
    this.surface = 'road';
    this.events = [];          // collision / landing / splash events for sound and effects
    this.safe = { x: 0, z: 0, h: 0, t: 0 };
    this._g = { h: 0, type: 'road' };
    // damage: 0..1, the speed it leaves (dmgMul), seconds since the last knock, and the wreck countdown
    this.mats = mats; this.bodyGeo = built.geo;
    this.armor = ARMOR[type] ?? 1.2;
    this.dmg = 0; this.dmgMul = 1; this.hitT = 99; this.wreckT = 0; this.wobT = Math.random() * 10; this.dentT = 0;
    this.dentD = null; this.tufts = null; this.tuftList = [];
  }

  place(x, z, heading) {
    this.pos.set(x, this.town.groundAt(x, z).h, z);
    this.heading = heading; this.vel.set(0, 0, 0); this.yawRate = 0; this.vy = 0; this.onGround = true; this.air = 0; this.slopeVy = 0;
    this.safe = { x, z, h: heading, t: 0 };
    this.sync(0);
  }

  get fwd() { return { x: Math.sin(this.heading), z: Math.cos(this.heading) }; }

  // every number the physics and the body's springs carry still a real number?
  finite() {
    return Number.isFinite(this.pos.x + this.pos.y + this.pos.z + this.vel.x + this.vel.y + this.vel.z + this.vy + this.heading + this.yawRate +
      this.slopeVy + this.pitch + this.pitchV + this.roll + this.rollV + this.squash + this.squashV + this.spin + this.dmg);
  }
  // A bad number (NaN, Infinity) must never strand a car or stop the game: settle the body and put the car back at
  // its last safe road spot (on a stunt track, its last checkpoint).
  recover() {
    this.pitch = this.pitchV = this.roll = this.rollV = this.squash = this.squashV = this.spin = this.steerVis = 0;
    this._lvf = undefined;
    if (!Number.isFinite(this.dmg)) { this.dmg = 0; this.setDmgMul(); }
    if (this.trk) { this.trk.respawn(); return; }
    if (!Number.isFinite(this.safe.x + this.safe.z + this.safe.h)) this.safe = { x: 0, z: 0, h: 0, t: 0 };
    this.respawn();
  }

  // fixed-step physics
  step(dt) {
    if (!(dt > 0)) return; // a frame that took no time (browsers do hand those over): nothing moves, and the physics divides by dt
    if (!this.finite()) this.recover(); // a bad number from a knock or a special: put right before it spreads
    this.wear(dt);
    if (this.trk) { this.trk.step(dt); if (!this.finite()) this.recover(); return; } // on a stunt track: its own physics (trackride.js)
    const s = this.spec, T = this.town;
    const fx = Math.sin(this.heading), fz = Math.cos(this.heading), rx = -fz, rz = fx;
    let vf = this.vel.x * fx + this.vel.z * fz;
    let vl = this.vel.x * rx + this.vel.z * rz;
    const g = T.groundAt(this.pos.x, this.pos.z, this._g);
    this.surface = g.type;
    this.abilityTick(dt);
    if (this.onGround) {
      let gripMul = 1, drag = 0;
      if (g.type === 'grass') { drag = 0.35; gripMul = 0.85; }
      else if (g.type === 'pond') { drag = 1.6; gripMul = 0.6; if (Math.abs(vf) > 4 && Math.random() < 0.5) this.events.push({ t: 'splash', s: Math.abs(vf), small: true }); }
      this.drive(dt, vf, vl, gripMul, drag);
      vf = this._vf; vl = this._vl;
    } else {
      this.vy -= GRAV * dt;
      this.yawRate *= 1 - 0.6 * dt;
      vf *= 1 - 0.02 * dt;
      this.slip = 0;
    }
    this.vel.x = fx * vf + rx * vl;
    this.vel.z = fz * vf + rz * vl;
    this.heading = wrapAngle(this.heading + this.yawRate * dt);
    this.speed = vf;

    // move and follow the ground
    const px = this.pos.x, pz = this.pos.z;
    let nx = px + this.vel.x * dt, nz = pz + this.vel.z * dt;
    const gN = T.groundAt(nx, nz, this._g);
    if (this.onGround) {
      if (gN.h > this.pos.y + 0.75) {
        // a wall-like step (the back of a ramp, a hedge): bounce off it
        const d = Math.hypot(this.vel.x, this.vel.z) || 1;
        this.hitStatic(-this.vel.x / d, -this.vel.z / d, 0.01, nx, nz);
        nx = px; nz = pz;
      } else {
        const ballistic = this.pos.y + this.slopeVy * dt - 0.5 * GRAV * dt * dt;
        if (gN.h < ballistic - 0.08 && (this.slopeVy > 1.5 || gN.h < this.pos.y - 0.6)) {
          // off a ramp: at 180 mph a ramp would throw the car out of town, so the climb is capped
          this.onGround = false; this.vy = Math.min(this.slopeVy, 16); this.air = 0;
        } else {
          const dy = gN.h - this.pos.y;
          if (Math.abs(dy) < 0.2) this.slopeVy = damp(this.slopeVy, dy / dt, 20, dt);
          else if (dy > 0) { this.squashV -= dy * 6; this.pitchV -= dy * 4; } // curb bump
          this.pos.y = gN.h;
        }
      }
    }
    if (!this.onGround) {
      this.air += dt;
      this.pos.y += this.vy * dt;
      if (this.pos.y <= gN.h) {
        const impact = -this.vy;
        this.pos.y = gN.h;
        if (gN.type === 'water') { /* sinking: handled below */ }
        else {
          this.onGround = true; this.slopeVy = 0;
          this.squashV -= impact * 0.55; this.pitchV += impact * 0.15;
          if (impact > 7) { this.vy = impact * 0.22; this.onGround = false; } // plush bounce
          this.events.push({ t: 'land', s: impact, air: this.air });
          this.air = 0;
        }
      }
    }
    this.pos.x = nx; this.pos.z = nz;
    if (this._g.type === 'water' || this.pos.y < WATER_Y + 0.2) {
      if (this.pos.y < WATER_Y + 0.4) { this.events.push({ t: 'splash', s: 10 }); this.sunk = true; }
    }
    // static colliders
    this.collideStatic();
    // remember a safe spot on the road to come back to after a dunk
    this.safe.t += dt;
    if (this.onGround && this.surface === 'road' && this.safe.t > 1 && Number.isFinite(this.pos.x + this.pos.z + this.heading)) this.safe = { x: this.pos.x, z: this.pos.z, h: this.heading, t: 0 };
    this.springs(dt, vf);
    if (!this.finite()) this.recover(); // never let a bad number out of the physics
  }

  // Engine, brakes, drag, tyres and steering on the ground. vf, vl: speed forward and to the right; gripMul: how
  // well this surface (or, on a stunt track, how hard the road presses) holds the tyres; drag: extra drag
  // (grass, ponds). Leaves the new speeds in _vf and _vl, and sets yawRate and slip.
  drive(dt, vf, vl, gripMul, drag) {
    const s = this.spec;
    let a = 0;
    const top = s.top * this.boost * this.topMul * this.dmgMul;
    if (this.throttle > 0) {
      if (vf < -0.5) a += s.brake * this.throttle;
      else {
        // full pull off the line, fading towards top speed (pow sets how late it fades)
        const x = Math.max(vf, 0) / top;
        a += s.accel * this.accMul * this.dmgMul * this.throttle * clamp(1 - Math.pow(x, s.pow || 3), 0, 1) * this.boostAcc;
        if (x > 1) a -= (vf - top) * 1.2; // faster than this car can go (after a nitro, downhill): ease back
      }
    }
    if (this.brake > 0) {
      if (vf > 0.6) a -= s.brake * this.brake;
      else a -= s.accel * 0.7 * this.brake * clamp(1 + vf / s.reverse, 0, 1);
    }
    // air drag and engine braking when off the throttle (the drive curve above already tops out at top speed)
    a -= (vf * Math.abs(vf) * s.drag * 0.08 + vf * s.drag) * (1 - this.throttle);
    if (this.throttle === 0 && this.brake === 0) a -= Math.sign(vf) * Math.min(Math.abs(vf) / dt, s.roll * 3);
    a -= vf * drag;
    vf += a * dt;
    const surfGrip = gripMul * this.yawBoost;
    gripMul *= this.gripBoost; // Super Grip: the tyres hold far more sideways force than the nose can ask of them
    if (this.handbrake) { vf -= vf * 0.9 * dt; gripMul *= 0.28; }
    const maxLat = s.grip * TYRE * gripMul * 9.8 * dt * (1 + Math.max(0, 6 - Math.abs(vf)) * 0.3);
    const dl = clamp(-vl, -maxLat, maxLat);
    vl += dl;
    this.slip = Math.abs(vl);
    const spd = Math.abs(vf);
    const steerScale = clamp(spd / 4, 0, 1) / (1 + spd * s.steerFall);
    // at speed the tyres can only turn the car as fast as their grip allows (with some arcade slack)
    const yawMax = Math.min(s.steer * steerScale * this.yawBoost, spd > 1 ? 3.2 * s.grip * surfGrip * 9.8 / spd : 99);
    let target = this.steer * yawMax * (vf < -0.3 ? -1 : 1);
    if (this.handbrake && spd > 5) target *= 1.55;
    // a battered car pulls one way and then the other
    const wob = clamp((this.dmg - 0.5) * 2, 0, 1);
    if (wob > 0 && spd > 3) target += Math.sin(this.wobT * 2.1) * Math.sin(this.wobT * 0.37 + 1) * wob * 0.22 * s.steer * steerScale;
    this.yawRate = damp(this.yawRate, target, this.handbrake ? 6 : 11, dt);
    this._vf = vf; this._vl = vl;
  }

  // body springs (visual squash, pitch and roll) and wheel spin, after each physics step
  springs(dt, vf) {
    const accelVis = (vf - (this._lvf ?? vf)) / dt; this._lvf = vf;
    this.pitchV += (-this.pitch * 90 - this.pitchV * 9 - accelVis * 0.06) * dt;
    this.rollV += (-this.roll * 90 - this.rollV * 9 + this.yawRate * vf * 0.012) * dt;
    this.squashV += (-this.squash * 140 - this.squashV * 10) * dt;
    this.pitch += this.pitchV * dt; this.roll += this.rollV * dt; this.squash += this.squashV * dt;
    this.pitch = clamp(this.pitch, -0.3, 0.3); this.roll = clamp(this.roll, -0.25, 0.25); this.squash = clamp(this.squash, -0.4, 0.4);
    this.spin += vf * dt / WHEEL_R;
    this.steerVis = damp(this.steerVis, this.steer * 0.5, 14, dt);
  }

  // The special: use it any time it has some charge. Full, it does it all; part-filled, it does that share of it
  // (a shorter Nitro or Super Grip, a lower Spring Jump, a smaller Sprinkle Blast). Returns true if it went off;
  // the game turns its event into effects.
  useAbility() {
    const A = this.abil;
    if (!A || A.active > 0 || A.charge < ABIL_MIN || this.sunk || this.wreckT > 0) return false;
    const k = 1 + 0.1 * A.lvl, p = A.charge; // Special upgrades: stronger; p: how full it was
    switch (A.kind) {
      case 'jump':
        if (!this.onGround) return false;
        this.onGround = false; this.vy = 11.5 * Math.sqrt(k * Math.max(p, 0.15)); this.air = 0; this.slopeVy = 0; // height x k x p
        this.squashV += 5; this.pitchV -= 2;
        break;
      case 'nitro': A.active = 2.6 * k * p; break;
      case 'grip': A.active = 4 * k * p; break;
      case 'shock': this.squashV -= 6 * Math.max(p, 0.3); break;
      default: return false;
    }
    A.charge = 0;
    this.events.push({ t: 'ability', kind: A.kind, k, p });
    return true;
  }
  abilityTick(dt) {
    const A = this.abil;
    this.boost = 1; this.boostAcc = 1; this.gripBoost = 1; this.yawBoost = 1;
    if (!A) return;
    if (A.active > 0) {
      A.active = Math.max(0, A.active - dt);
      const k = 1 + 0.1 * A.lvl;
      // Nitro: 20% over the car's top speed (upgrades make it last longer and pull harder, not go faster)
      if (A.kind === 'nitro') { this.boost = 1.2; this.boostAcc = 1.9 * k; }
      else if (A.kind === 'grip') { this.gripBoost = 4 * k; this.yawBoost = 1.3; }
    } else if (A.charge < 1) A.charge = Math.min(1, A.charge + dt / (ABILITIES[A.kind].cool * (1 - 0.08 * A.lvl)));
  }

  circles() {
    const fx = Math.sin(this.heading), fz = Math.cos(this.heading);
    return [[this.pos.x + fx * this.half, this.pos.z + fz * this.half], [this.pos.x - fx * this.half, this.pos.z - fz * this.half]];
  }

  collideStatic() {
    const T = this.town, r = this.r;
    const cs = this.circles();
    const q = this._q || (this._q = []);
    for (const [cx, cz] of cs) {
      q.length = 0;
      T.solid.query(cx - r, cz - r, cx + r, cz + r, q);
      for (const o of q) {
        if (o.top < this.pos.y - 0.2) continue; // flying over it
        let nx, nz, pen;
        if (o.shape === 'box') {
          const qx = clamp(cx, o.minX, o.maxX), qz = clamp(cz, o.minZ, o.maxZ);
          let dx = cx - qx, dz = cz - qz;
          const d2 = dx * dx + dz * dz;
          if (d2 > r * r) continue;
          if (d2 < 1e-6) { // centre inside the box: push out the shortest way
            const l = cx - o.minX, rr = o.maxX - cx, t = cz - o.minZ, bb = o.maxZ - cz;
            const m = Math.min(l, rr, t, bb);
            if (m === l) { nx = -1; nz = 0; pen = l + r; } else if (m === rr) { nx = 1; nz = 0; pen = rr + r; } else if (m === t) { nx = 0; nz = -1; pen = t + r; } else { nx = 0; nz = 1; pen = bb + r; }
          } else { const d = Math.sqrt(d2); nx = dx / d; nz = dz / d; pen = r - d; }
          this.hitStatic(nx, nz, pen, cx - nx * r, cz - nz * r, o);
        } else {
          const dx = cx - o.x, dz = cz - o.z, d2 = dx * dx + dz * dz, rs = r + o.r;
          if (d2 > rs * rs || d2 < 1e-8) continue;
          const d = Math.sqrt(d2);
          this.hitStatic(dx / d, dz / d, rs - d, o.x + (dx / d) * o.r, o.z + (dz / d) * o.r, o);
        }
      }
    }
  }

  hitStatic(nx, nz, pen, cpx, cpz, o) {
    this.pos.x += nx * pen; this.pos.z += nz * pen;
    const vn = this.vel.x * nx + this.vel.z * nz;
    if (vn >= 0) return;
    const e = this.spec.bounce;
    const J = -(1 + e) * vn;
    this.vel.x += nx * J; this.vel.z += nz * J;
    const tx = -nz, tz = nx, vt = this.vel.x * tx + this.vel.z * tz;
    this.vel.x -= tx * vt * 0.12; this.vel.z -= tz * vt * 0.12;
    const rx = cpx - this.pos.x, rz = cpz - this.pos.z;
    this.yawRate += (rz * nx - rx * nz) * J * 0.05;
    this.squashV -= J * 0.25; this.rollV += (rx * nz - rz * nx) * J * 0.02;
    if (J > 2) this.events.push({ t: 'hit', s: J, x: cpx, z: cpz, kind: o ? o.kind : 'wall' });
  }

  // A knock of s m/s (speed change) at world point (wx, wz). Light ones only dent; past DMG.min they hurt, and
  // a hard one splits a seam. o: { mul: damage scale, noDent, y: the point's height if not the car's }. Returns true
  // if this knock wrecked the car.
  takeHit(s, wx, wz, o) {
    if (this.wreckT > 0 || !(s > DMG.min * 0.6)) return false;
    const mul = o && o.mul != null ? o.mul : 1, k = s / this.armor;
    this.hitT = 0;
    const over = Math.max(0, k - DMG.min) * mul;
    // where on the body: the point in the car's own frame (any way up on a stunt track), at body height
    this.group.updateMatrixWorld();
    _v.set(wx, o && o.y != null ? o.y : this.pos.y, wz); this.group.worldToLocal(_v);
    // onto the body's skin in that direction (a box the car's size is near enough); dead centre counts as the nose
    let lx = _v.x, lz = _v.z; const l = Math.hypot(lx, lz), ux = l > 1e-3 ? lx / l : 0, uz = l > 1e-3 ? lz / l : 1;
    const skin = Math.min(Math.abs(ux) > 1e-3 ? this.W * 0.5 / Math.abs(ux) : 99, Math.abs(uz) > 1e-3 ? this.L * 0.5 / Math.abs(uz) : 99);
    lx = ux * skin; lz = uz * skin;
    const ly = clamp(this.H * 0.4, 0.6, 1.1);
    if (!(o && o.noDent)) this.dent(lx, ly, lz, clamp(k / 30, 0.12, 1));
    if (over <= 0) return false;
    const was = this.dmg;
    this.dmg = Math.min(1, this.dmg + over * DMG.per);
    if (this.dmg > 0.25 && over > 7 && this.tuftList.length < MAX_TUFTS) { this.addTuft(lx, ly, lz, clamp(over / 20, 0.8, 1.4)); this.events.push({ t: 'rip', s: over }); }
    this.setDmgMul();
    if (k * mul >= DMG.wreck || (this.dmg >= 1 && was < 1)) { this.wreck(); return true; }
    return false;
  }
  setDmgMul() { this.dmgMul = 1 - 0.16 * clamp((this.dmg - DMG.slow) / (1 - DMG.slow), 0, 1); }
  // push the body in around a local point (lx, ly, lz), deeper for harder knocks (k 0..1)
  dent(lx, ly, lz, k) {
    const geo = this.bodyGeo, P = geo.attributes.position, n = P.count;
    if (!this.dentD) {
      if (!this.dentP0) { this.dentP0 = P.array.slice(); this.dentN0 = geo.attributes.normal.array.slice(); }
      this.dentD = new Float32Array(n * 3); this.dentG = new Float32Array(n * 3);
    }
    const D = this.dentD, G = this.dentG, P0 = this.dentP0, N0 = this.dentN0;
    // in towards the middle of the car, level
    let ix = -lx, iz = -lz; const il = Math.hypot(ix, iz) || 1; ix /= il; iz /= il;
    const R = 0.8 + 0.6 * k, R2 = R * R, depth = 0.08 + 0.26 * k;
    for (let i = 0; i < n; i++) {
      const j = i * 3, x = P0[j], y = P0[j + 1], z = P0[j + 2];
      const dx = x - lx, dy = y - ly, dz = z - lz, d2 = dx * dx + dy * dy * 0.64 + dz * dz;
      if (d2 >= R2) continue;
      if (x * ix + z * iz > 0) continue; // only the side facing the knock
      const f = 1 - d2 / R2, w = f * f * depth;
      let ex = D[j] + ix * w, ey = D[j + 1] - w * 0.25, ez = D[j + 2] + iz * w;
      const el = Math.hypot(ex, ey, ez);
      if (el > 0.42) { ex *= 0.42 / el; ey *= 0.42 / el; ez *= 0.42 / el; }
      D[j] = ex; D[j + 1] = ey; D[j + 2] = ez;
      // the dent's slope: skin that faces the knock tilts in towards the middle of the dent and catches the light
      const face = -(N0[j] * ix + N0[j + 2] * iz);
      if (face > 0) { const gs = 4 * f * depth / R2 * face; G[j] -= gs * dx; G[j + 1] -= gs * dy * 0.64; G[j + 2] -= gs * dz; }
    }
    this.applyDents();
  }
  // positions = undamaged + dents; normals tilt with the dents' slopes (exaggerated a little so they read)
  applyDents() {
    const geo = this.bodyGeo, P = geo.attributes.position, N = geo.attributes.normal, A = P.array, NA = N.array, P0 = this.dentP0, N0 = this.dentN0, D = this.dentD, G = this.dentG;
    if (!D) { A.set(P0); NA.set(N0); } else {
      for (let i = 0, n = A.length; i < n; i += 3) {
        A[i] = P0[i] + D[i]; A[i + 1] = P0[i + 1] + D[i + 1]; A[i + 2] = P0[i + 2] + D[i + 2];
        const ax = N0[i], ay = N0[i + 1], az = N0[i + 2];
        let gx = G[i] * DENT_SHADE, gy = G[i + 1] * DENT_SHADE, gz = G[i + 2] * DENT_SHADE;
        if (gx === 0 && gy === 0 && gz === 0) { NA[i] = ax; NA[i + 1] = ay; NA[i + 2] = az; continue; }
        const gn = gx * ax + gy * ay + gz * az; gx -= gn * ax; gy -= gn * ay; gz -= gn * az; // along the skin only
        const gl = Math.hypot(gx, gy, gz); if (gl > 1.2) { gx *= 1.2 / gl; gy *= 1.2 / gl; gz *= 1.2 / gl; }
        const nx = ax + gx, ny = ay + gy, nz = az + gz, l = Math.hypot(nx, ny, nz) || 1;
        NA[i] = nx / l; NA[i + 1] = ny / l; NA[i + 2] = nz / l;
      }
    }
    P.needsUpdate = true; N.needsUpdate = true;
  }
  // a split seam with stuffing bulging out, at a local point on the body's skin
  addTuft(lx, ly, lz, sc) {
    if (!this.tufts) {
      this.tufts = new THREE.InstancedMesh(tuftGeometry(), this.mats.plain, MAX_TUFTS);
      this.tufts.count = 0; this.tufts.castShadow = false; this.tufts.frustumCulled = false;
      this.body.add(this.tufts);
    }
    _s.set(lx, 0, lz); const l = _s.length() || 1; _s.divideScalar(l);
    const out = l * 0.97 - 0.06; // (lx, lz) is on the skin; sit just inside it so the puffs bulge out
    _v.set(_s.x * out, ly, _s.z * out);
    _q.setFromUnitVectors(_up, _s).multiply(_q2.setFromAxisAngle(_up, Math.random() * Math.PI));
    _mt.compose(_v, _q, _sc.set(sc, sc, sc));
    this.tuftList.push({ at: this.dmg });
    this.tufts.setMatrixAt(this.tuftList.length - 1, _mt);
    this.tufts.count = this.tuftList.length; this.tufts.instanceMatrix.needsUpdate = true;
  }
  wreck() {
    this.dmg = 1; this.wreckT = 1.8; this.setDmgMul();
    this.vel.set(0, 0, 0); this.speed = 0; this.yawRate = 0;
    this.events.push({ t: 'wreck' });
  }
  // good as new
  repair() {
    this.dmg = 0; this.dmgMul = 1; this.wreckT = 0; this.hitT = 99;
    if (this.dentD) { this.dentD = this.dentG = null; this.applyDents(); }
    this.tuftList.length = 0; if (this.tufts) this.tufts.count = 0;
  }
  // every step: the wobble clock, and fluffing back up once left alone for a while
  wear(dt) {
    this.wobT += dt; this.hitT += dt;
    if (this.hitT < DMG.rest || this.wreckT > 0) return;
    if (this.dmg > 0) {
      this.dmg = Math.max(0, this.dmg - DMG.heal * dt); this.setDmgMul();
      while (this.tuftList.length && this.tuftList[this.tuftList.length - 1].at - 0.2 > this.dmg) { this.tuftList.pop(); this.tufts.count = this.tuftList.length; }
    }
    if (this.dentD && (this.dentT += dt) > 0.4) {
      this.dentT = 0;
      const D = this.dentD, G = this.dentG; let big = 0;
      for (let i = 0; i < D.length; i++) { D[i] *= 0.88; G[i] *= 0.88; const a = Math.abs(D[i]); if (a > big) big = a; }
      if (big < 0.004) this.dentD = this.dentG = null;
      this.applyDents();
    }
  }

  // after a dunk in the river: back to the last safe road spot
  respawn() {
    this.place(this.safe.x, this.safe.z, this.safe.h);
    this.sunk = false;
  }

  sync(dt) {
    const g = this.group, R = this.trk;
    g.position.copy(this.pos);
    if (R) { // on a stunt track the car can face any way, upside down in a loop included
      _m.makeBasis(_x.set(R.n[1] * R.f[2] - R.n[2] * R.f[1], R.n[2] * R.f[0] - R.n[0] * R.f[2], R.n[0] * R.f[1] - R.n[1] * R.f[0]), _y.fromArray(R.n), _z.fromArray(R.f));
      g.quaternion.setFromRotationMatrix(_m);
    } else g.rotation.set(0, this.heading, 0);
    const b = this.body;
    const jig = this.dmg > 0.5 ? (this.dmg - 0.5) * 0.06 * Math.min(1, Math.abs(this.speed) / 8) : 0; // a battered body rattles
    b.rotation.set(this.pitch + (this.onGround || R ? 0 : clamp(-this.vy * 0.015, -0.25, 0.25)) + jig * Math.sin(this.wobT * 13), 0, this.roll + jig * Math.sin(this.wobT * 9.3), 'YXZ');
    const sq = this.squash;
    b.scale.set(1 - sq * 0.25, 1 + sq, 1 - sq * 0.25);
    b.position.y = Math.min(0, sq * 0.4);
    for (const w of this.wheels) {
      w.rotation.set(this.spin, w.userData.front ? this.steerVis : 0, 0, 'YXZ');
    }
  }
}

const _m = new THREE.Matrix4(), _x = new THREE.Vector3(), _y = new THREE.Vector3(), _z = new THREE.Vector3();

// Shared collision response between two cars (each approximated by two circles).
export function collideCars(a, b) {
  if (a.trk || b.trk) return (a.trk || b.trk).collide(a, b); // stunt track cars (trackride.js)
  const ca = a.circles(), cb = b.circles();
  let best = null;
  const rs = a.r + b.r;
  for (const p of ca) for (const q of cb) {
    const dx = p[0] - q[0], dz = p[1] - q[1], d2 = dx * dx + dz * dz;
    if (d2 < rs * rs && (!best || d2 < best.d2)) best = { d2, dx, dz, p, q };
  }
  if (!best) return 0;
  if (Math.abs(a.pos.y - b.pos.y) > 1.6) return 0;
  const d = Math.sqrt(best.d2) || 0.01, nx = best.dx / d, nz = best.dz / d, pen = rs - d;
  const ia = 1 / a.mass, ib = 1 / b.mass, it = ia + ib;
  a.pos.x += nx * pen * (ia / it); a.pos.z += nz * pen * (ia / it);
  b.pos.x -= nx * pen * (ib / it); b.pos.z -= nz * pen * (ib / it);
  const rvx = a.vel.x - b.vel.x, rvz = a.vel.z - b.vel.z;
  const vn = rvx * nx + rvz * nz;
  if (vn >= 0) return 0;
  const e = 0.45;
  const J = (-(1 + e) * vn) / it;
  a.vel.x += nx * J * ia; a.vel.z += nz * J * ia;
  b.vel.x -= nx * J * ib; b.vel.z -= nz * J * ib;
  const cpx = (best.p[0] + best.q[0]) / 2, cpz = (best.p[1] + best.q[1]) / 2;
  a.yawRate += ((cpz - a.pos.z) * nx - (cpx - a.pos.x) * nz) * J * ia * 0.05;
  b.yawRate -= ((cpz - b.pos.z) * nx - (cpx - b.pos.x) * nz) * J * ib * 0.05;
  a.squashV -= J * ia * 0.2; b.squashV -= J * ib * 0.2;
  return J;
}
