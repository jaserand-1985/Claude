// Runs the three.js driving code (trackride.js and vehicles.js) headless over every stunt track and prints a trace in
// the same format as the C# port (TrackCheck --drive). compare_traces.mjs then checks the two number for number.
//
// The game's modules are copied to a temporary folder with only their imports changed: the three.js, plush, fabric and
// town imports become small stand-ins, since the driving code never uses them. The driving code itself is the game's.
//
// Usage, from the repository root:
//   node unity/tools/drive/drive_trace.mjs [path/to/wacky-town-rampage/www/js] > trace_js.tsv
import { copyFile, mkdtemp, readFile, rm, writeFile } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import path from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const here = path.dirname(fileURLToPath(import.meta.url));
const srcDir = path.resolve(process.argv[2] ?? path.join(here, '..', '..', '..', 'wacky-town-rampage', 'www', 'js'));

const DT = 1 / 60;   // the fixed step
const STEPS = 2400;  // 40 seconds of driving
const EVERY = 6;     // a line every tenth of a second
const GRAV = 15;
const HEIGHT = 2.0;  // the roof height both harnesses use
const TYPES = ['jumper', 'zippy', 'sundae', 'hotdog'];
const ARMOR = { jumper: 1.1, zippy: 0.85, sundae: 1.5, hotdog: 1.0, police: 1.0 };

const STUBS = {
  'stub_three.js': `
export class Vector3 {
  constructor(x = 0, y = 0, z = 0) { this.x = x; this.y = y; this.z = z; }
  set(x, y, z) { this.x = x; this.y = y; this.z = z; return this; }
  multiplyScalar(k) { this.x *= k; this.y *= k; this.z *= k; return this; }
}
export class Quaternion {}
export class Matrix4 {}
export class Color {}
`,
  'stub_plushgeo.js': 'export class PlushBuilder {}\nexport const style = () => ({});\nexport const TRS = () => null;\nexport const col = () => [];\n',
  'stub_fabric.js': 'export const FAB = {};\nexport const PAT = {};\nexport const SEAM = {};\n',
  'stub_town.js': 'export const WATER_Y = -1.5;\n',
};

const PATCHES = [
  ["import * as THREE from 'three';", "import * as THREE from './stub_three.js';"],
  ["import { PlushBuilder, style, TRS, col } from './plushgeo.js';", "import { PlushBuilder, style, TRS, col } from './stub_plushgeo.js';"],
  ["import { FAB, PAT, SEAM } from './fabric.js';", "import { FAB, PAT, SEAM } from './stub_fabric.js';"],
  ["import { WATER_Y } from './town.js';", "import { WATER_Y } from './stub_town.js';"],
];

const work = await mkdtemp(path.join(tmpdir(), 'wtr-drive-'));
try {
  await run(work);
} finally {
  await rm(work, { recursive: true, force: true });
}

async function run(dir) {
  await writeFile(path.join(dir, 'package.json'), '{"type":"module"}\n');
  for (const [name, text] of Object.entries(STUBS)) await writeFile(path.join(dir, name), text);
  for (const f of ['trackgeo.js', 'trackride.js', 'util.js', 'stunttracks.js']) {
    await copyFile(path.join(srcDir, f), path.join(dir, f));
  }
  let vehicles = await readFile(path.join(srcDir, 'vehicles.js'), 'utf8');
  for (const [from, to] of PATCHES) {
    if (!vehicles.includes(from)) throw new Error(`vehicles.js no longer has the import: ${from}`);
    vehicles = vehicles.replace(from, to);
  }
  await writeFile(path.join(dir, 'vehicles.js'), vehicles);

  const url = (f) => pathToFileURL(path.join(dir, f)).href;
  const { STUNT_TRACKS } = await import(url('stunttracks.js'));
  const { buildTrack } = await import(url('trackgeo.js'));
  const { Car, CARS, collideCars } = await import(url('vehicles.js'));
  const { TrackRider, TrackDriver } = await import(url('trackride.js'));
  const { Vector3 } = await import(url('stub_three.js'));

  // the rivals' driver draws its first special's delay from Math.random: fix it, as the C# run does
  Math.random = () => 0.5;

  // A car built the way Car's constructor builds the physics fields (its body is not needed on a track)
  function makeCar(type) {
    const spec = CARS[type];
    const car = Object.create(Car.prototype);
    car.type = type;
    car.spec = spec;
    car.town = null;
    car.L = spec.length;
    car.W = spec.width;
    car.H = HEIGHT;
    car.r = car.W * 0.5;
    car.half = Math.max(0.2, car.L * 0.5 - car.r * 0.9);
    car.mass = spec.mass;
    car.pos = new Vector3();
    car.vel = new Vector3();
    car.heading = 0; car.yawRate = 0; car.vy = 0; car.onGround = true; car.air = 0; car.slopeVy = 0;
    car.steer = 0; car.throttle = 0; car.brake = 0; car.handbrake = false;
    car.speed = 0; car.slip = 0; car.boost = 1; car.topMul = 1; car.accMul = 1;
    car.boostAcc = 1; car.gripBoost = 1; car.yawBoost = 1;
    car.abil = spec.ability ? { kind: spec.ability, charge: 1, active: 0, lvl: spec.abilityLvl || 0 } : null;
    car.pitch = 0; car.pitchV = 0; car.roll = 0; car.rollV = 0; car.squash = 0; car.squashV = 0;
    car.spin = 0; car.steerVis = 0;
    car.surface = 'road'; car.events = []; car.sunk = false;
    car.safe = { x: 0, z: 0, h: 0, t: 0 };
    car.armor = ARMOR[type] ?? 1.2;
    car.dmg = 0; car.dmgMul = 1; car.hitT = 99; car.wreckT = 0; car.wobT = 0.5 * 10; car.dentT = 0;
    car.tuftList = [];
    car.sync = () => {}; // the body is drawn by three.js; the physics never needs it
    return car;
  }

  const line = (scn, id, name, k, car, rider) => {
    const p = car.pos, v = car.vel;
    return [scn, id, name, k, p.x, p.y, p.z, v.x, v.y, v.z, rider.s, rider.d, rider.alpha,
      rider.grounded ? 1 : 0, rider.fell ? 1 : 0, rider.off ? 1 : 0,
      car.speed, car.heading, car.yawRate, car.throttle, car.steer, car.dmg].join('\t');
  };

  const out = ['# scenario\ttrack\tcar\tstep\tx\ty\tz\tvx\tvy\tvz\ts\td\talpha\tgrounded\tfell\toff\tspeed\theading\tyawRate\tthrottle\tsteer\tdmg'];
  for (const id of Object.keys(STUNT_TRACKS)) {
    const tr = buildTrack(STUNT_TRACKS[id], GRAV);

    for (const type of TYPES) {
      const car = makeCar(type);
      const rider = new TrackRider(car, tr, GRAV);
      rider.place(20, 0, 0);
      rider.safeS = 20;
      const driver = new TrackDriver(car, rider, { skill: 0.95, lane: 0 });
      for (let k = 1; k <= STEPS; k++) {
        driver.update(DT);
        car.step(DT);
        car.events.length = 0;
        if (k % EVERY === 0) out.push(line('single', id, type, k, car, rider));
      }
    }

    const A = makeCar('jumper'), B = makeCar('zippy');
    const ra = new TrackRider(A, tr, GRAV), rb = new TrackRider(B, tr, GRAV);
    ra.place(20, 0, 0);
    ra.safeS = 20;
    rb.place(45, 0, 0);
    rb.safeS = 45;
    const da = new TrackDriver(A, ra, { skill: 0.97, lane: 0 });
    const db = new TrackDriver(B, rb, { skill: 0.85, lane: 0 });
    for (let k = 1; k <= STEPS; k++) {
      da.update(DT);
      db.update(DT);
      A.step(DT);
      B.step(DT);
      collideCars(A, B);
      A.events.length = 0;
      B.events.length = 0;
      if (k % EVERY === 0) {
        out.push(line('pair', id, 'jumper', k, A, ra));
        out.push(line('pair', id, 'zippy', k, B, rb));
      }
    }
  }
  process.stdout.write(out.join('\n') + '\n');
}
