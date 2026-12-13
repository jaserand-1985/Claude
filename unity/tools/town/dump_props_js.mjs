// Prints the town's breakable props (props.js) through a seeded run: 40 cars drive at props, one car just brushes a prop below the speed
// that knocks it over, and every prop that is knocked over puffs out stuffing and scraps (main.js smash). Each step runs the cars
// (they move, then knock props over), then the props, then the particles. The C# port prints the same lines (TrackCheck --props,
// PropsCheck.cs). Compare them with diff, from the repository root:
//   node unity/tools/town/dump_props_js.mjs > /tmp/props_js.txt
//   dotnet run --no-build --project unity/tools/TrackCheck/TrackCheck.csproj -- --props > /tmp/props_cs.txt
//   diff /tmp/props_js.txt /tmp/props_cs.txt
// Math.random is replaced by util.js's mulberry32 after the town, the props and the particles are made, so both sides draw the same
// numbers in the same order: the launches and the spins first, then each smash's particles. The game's modules are copied into a
// temporary folder with three.js from the vendored build, so nothing in the repo changes.
import { mkdtemp, readdir, readFile, rm, writeFile } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
const repo = resolve(here, '..', '..', '..');
const gameJs = join(repo, 'wacky-town-rampage', 'www', 'js');
const vendoredThree = join(repo, 'wacky-town-rampage', 'www', 'lib', 'three.module.min.js');

const SEED = 99, STEPS = 3600, DT = 1 / 60, CAM_X = -1000, CAM_Z = -1000, CARS = 40;
const SNAP_FX = 120, SNAP_ALL = 300;

const num = (v) => (v ?? 0).toFixed(9);

const work = await mkdtemp(join(tmpdir(), 'wt-props-'));
try {
  // every module of the game but the two that touch the page when they load
  for (const file of await readdir(gameJs)) {
    if (!file.endsWith('.js') || file === 'main.js' || file === 'render.js') continue;
    const source = (await readFile(join(gameJs, file), 'utf8')).replaceAll("from 'three'", "from './three.js'");
    await writeFile(join(work, file), source);
  }
  await writeFile(join(work, 'three.js'), await readFile(vendoredThree, 'utf8'));
  await writeFile(join(work, 'package.json'), '{"type":"module"}\n');
  const THREE = await import(pathToFileURL(join(work, 'three.js')).href);
  const { Town } = await import(pathToFileURL(join(work, 'town.js')).href);
  const { Props, FX } = await import(pathToFileURL(join(work, 'props.js')).href);
  const { mulberry32 } = await import(pathToFileURL(join(work, 'util.js')).href);

  // the whole town, built as main.js builds it, then the props and the particles (which draw no random numbers when they are made)
  const town = new Town(7);
  town.build(new THREE.Scene(), new THREE.MeshStandardMaterial(), 'high');
  const scene = new THREE.Scene();
  const mats = { plain: new THREE.MeshStandardMaterial(), tint: new THREE.MeshStandardMaterial() };
  const props = new Props(town, scene, mats);
  const fx = new FX(scene, mats);
  Math.random = mulberry32(SEED);

  const out = [];
  const list = props.list;
  out.push(`props ${list.length} cars ${CARS + 1} steps ${STEPS}`);
  for (let i = 0; i < Math.min(10, list.length); i++) {
    const p = list[i];
    out.push(`prop ${i} ${p.type} ${num(p.x)} ${num(p.z)} ${num(p.rot)}`);
  }

  // The cars. Each drives straight at one prop from 14 m away, at its own speed; every fifth one flies over what it reaches.
  // The last one brushes a prop at 0.7 m/s, which is too slow to knock it over, so it only nudges it.
  let step = 0;
  const cars = [];
  for (let j = 0; j < CARS; j++) {
    const p = list[(j * 9 + 3) % list.length];
    const th = j * 0.7, hx = Math.cos(th), hz = Math.sin(th);
    const v = 6 + ((j * 5) % 15), y = j % 5 === 4 ? 3.5 : 0.3;
    cars.push({
      r: 1.1, mass: 1 + (j % 3) * 0.5, hx, hz, squashV: 0,
      pos: { x: p.x - hx * 14, y, z: p.z - hz * 14 },
      vel: { x: hx * v, y: 0, z: hz * v },
      circles() { return [[this.pos.x + this.hx * 1.2, this.pos.z + this.hz * 1.2], [this.pos.x - this.hx * 1.2, this.pos.z - this.hz * 1.2]]; },
    });
  }
  const p0 = list[1];
  cars.push({
    r: 1.1, mass: 1.2, hx: Math.cos(0.7), hz: Math.sin(0.7), squashV: 0,
    pos: { x: p0.x + 0.9, y: 0.3, z: p0.z + 0.2 },
    vel: { x: 0.5, y: 0, z: 0.5 },
    circles() { return [[this.pos.x + this.hx * 1.2, this.pos.z + this.hz * 1.2], [this.pos.x - this.hx * 1.2, this.pos.z - this.hz * 1.2]]; },
  });

  // main.js smash(p, car, sp): the stuffing and the scraps, after the launch
  const onSmash = (p, car, sp) => {
    out.push(`smash ${step} ${p.i} ${p.type} ${num(sp)} ${num(p.vx)} ${num(p.vy)} ${num(p.vz)} ${num(p.w.x)} ${num(p.w.y)} ${num(p.w.z)}`);
    fx.stuffing(p.x, p.y + 1, p.z, 8 + Math.round(p.def.mass * 8), 0.8 + sp / 40);
    fx.scraps(p.x, p.y + 1, p.z, 5, p.type === 'lamp' ? '#3a3f55' : p.type === 'hydrant' ? '#e84a5f' : p.type === 'mailbox' ? '#3d7fd9' : '#fff3dc');
  };

  // a particle's scale this frame (props.js update, the same formula, read from its age and size)
  const scaleOf = (p) => {
    const f = p.t / p.life;
    let sc = p.size;
    if (p.kind === 'puff') sc *= Math.min(1, f * 6) * (1 - f * f) * (1 + f * 0.8);
    else if (p.kind === 'star') sc *= (1 - f) * (1 + Math.sin(p.t * 20) * 0.2);
    else sc *= f > 0.8 ? (1 - f) * 5 : 1;
    return sc;
  };

  for (step = 1; step <= STEPS; step++) {
    for (const car of cars) { car.pos.x += car.vel.x * DT; car.pos.z += car.vel.z * DT; }
    for (const car of cars) props.collide(car, onSmash);
    props.update(DT, { x: CAM_X, z: CAM_Z });
    fx.update(DT);

    if (step % SNAP_FX === 0) {
      out.push(`fx ${step} count ${fx.parts.length}`);
      for (const p of fx.parts) {
        out.push(`p ${p.kind} ${num(p.x)} ${num(p.y)} ${num(p.z)} ${num(p.vx)} ${num(p.vy)} ${num(p.vz)} ${num(p.t)} ${num(p.rx)} ${num(p.ry)} ${num(scaleOf(p))}`);
      }
    }
    if (step % SNAP_ALL === 0) {
      let s0 = 0, s1 = 0, s2 = 0, displaced = 0;
      for (const p of list) {
        if (p.state === 0) s0++; else if (p.state === 1) s1++; else s2++;
        if (p.x !== p.ox || p.z !== p.oz) displaced++;
      }
      out.push(`state ${step} standing ${s0} flying ${s1} down ${s2} displaced ${displaced} particles ${fx.parts.length}`);
      for (const p of props.flying) {
        out.push(`fly ${p.i} ${p.state} ${num(p.x)} ${num(p.y)} ${num(p.z)} ${num(p.vx)} ${num(p.vy)} ${num(p.vz)} ${num(p.q.x)} ${num(p.q.y)} ${num(p.q.z)} ${num(p.q.w)} ${num(p.t)}`);
      }
      cars.forEach((car, k) => out.push(`car ${k} ${num(car.pos.x)} ${num(car.pos.y)} ${num(car.pos.z)} ${num(car.vel.x)} ${num(car.vel.z)} ${num(car.squashV)}`));
    }
  }
  out.push(`next ${num(Math.random())}`);
  console.log(out.join('\n'));
} finally {
  await rm(work, { recursive: true, force: true });
}
