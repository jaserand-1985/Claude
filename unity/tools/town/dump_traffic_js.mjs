// Prints the traffic (traffic.js) through the same seeded drive as the C# port: five minutes at 1/60 s, the high tier's 34 cars on
// Town(7), five cars shoved loose at fixed steps, the cars' state once a second, and every event as it happens. The C# port
// prints the same lines (TrackCheck --town-traffic, TrafficCheck.cs). Compare them with compare_traffic.mjs:
//   node unity/tools/town/dump_traffic_js.mjs > /tmp/traffic_js.txt
//   dotnet run --project unity/tools/TrackCheck/TrackCheck.csproj -- --town-traffic > /tmp/traffic_cs.txt
//   node unity/tools/town/compare_traffic.mjs /tmp/traffic_js.txt /tmp/traffic_cs.txt
// Math.random is replaced by util.js's mulberry32 once the town is built, so both sides draw the same numbers in the same order.
// The game's modules are copied into a temporary folder with three.js from the vendored build, so nothing in the repo changes.
import { cp, mkdtemp, readdir, readFile, rm, writeFile } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
const repo = resolve(here, '..', '..', '..');
const gameJs = join(repo, 'wacky-town-rampage', 'www', 'js');
const vendoredThree = join(repo, 'wacky-town-rampage', 'www', 'lib', 'three.module.min.js');

const SEED = 4242, CARS = 34, STEPS = 60 * 300, DT = 1 / 60, PX = 30, PZ = -20;
// the shoves: at each step, the first car from SHOVE_FROM on that is driving is knocked loose with this velocity and yaw rate
const SHOVE_STEPS = [900, 1800, 2700, 3600, 4500, 5400, 6300, 7200, 8100, 9000, 9900, 10800, 11700, 12600, 13500, 14400, 15300, 16200, 17100];
const SHOVE_FROM = [0, 7, 14, 21, 28, 1, 8, 15, 22, 29, 2, 9, 16, 23, 30, 3, 10, 17, 24];
const SHOVE_VX = [24, 0, -18, 14, -28, 8, 20, -12, 26, -6, 16, -24, 10, 0, -14, 22, -20, 12, 4];
const SHOVE_VZ = [0, -24, 18, -22, 4, 26, 20, -24, -6, 28, -12, 8, -26, 20, 24, -10, 18, 16, -28];
const RIVALS = 40;
const SHOVE_W = [1.2, -0.8, 2.4, -1.9, 0.3, 0, -2.6, 1.0, -0.4, 2.2, -1.1, 0.6, 1.8, -2.0, 0.9, -0.2, 1.4, -1.6, 2.7];

const num = (v) => (v ?? 0).toFixed(9);
const tok = (v) => (typeof v === 'string' ? v : num(v));

const work = await mkdtemp(join(tmpdir(), 'wt-traffic-'));
try {
  // every module of the game but the two that touch the page when they load
  for (const file of await readdir(gameJs)) {
    if (!file.endsWith('.js') || file === 'main.js' || file === 'render.js') continue;
    const source = (await readFile(join(gameJs, file), 'utf8')).replaceAll("from 'three'", "from './three.js'");
    await writeFile(join(work, file), source);
  }
  await cp(vendoredThree, join(work, 'three.js'));
  await writeFile(join(work, 'package.json'), '{"type":"module"}\n');
  const THREE = await import(pathToFileURL(join(work, 'three.js')).href);
  const { Town } = await import(pathToFileURL(join(work, 'town.js')).href);
  const { Traffic } = await import(pathToFileURL(join(work, 'traffic.js')).href);
  const { mulberry32 } = await import(pathToFileURL(join(work, 'util.js')).href);

  // the whole town, built as main.js builds it, then the traffic on it
  const town = new Town(7);
  town.build(new THREE.Scene(), new THREE.MeshStandardMaterial(), 'high');
  const traffic = new Traffic(town, new THREE.Scene(), { tint: new THREE.MeshStandardMaterial() }, CARS);

  // a parked rival in the right-hand lane of each of the first roads, 20 m from its start: the traffic behind it queues and honks
  const rivals = town.segs.slice(0, RIVALS).map((seg) => {
    const dl = Math.hypot(seg.b.x - seg.a.x, seg.b.z - seg.a.z);
    const ux = (seg.b.x - seg.a.x) / dl, uz = (seg.b.z - seg.a.z) / dl;
    return { pos: { x: seg.a.x + ux * 6 - uz * 3 + ux * 20, y: 0, z: seg.a.z + uz * 6 + ux * 3 + uz * 20 }, L: 4.4, W: 2.15 };
  });

  Math.random = mulberry32(SEED);
  traffic.reset(PX, PZ, null);

  const out = [`traffic seed ${SEED} cars ${CARS} steps ${STEPS}`];
  const shove = (step, from, vx, vz, w) => {
    for (let i = from; i < traffic.cars.length; i++) {
      const c = traffic.cars[i];
      if (c.state !== 'drive') continue;
      traffic.knock(c);
      c.vel.set(vx, 0, vz);
      c.yawRate = w;
      out.push(`shove ${step} ${i}`);
      return;
    }
    out.push(`shove ${step} none`);
  };
  const carLine = (i, c) => ['car', i, c.state, c.phase, c.turn,
    c.B ? c.B.i : -1, c.B ? c.B.j : -1, c.C ? c.C.i : -1, c.C ? c.C.j : -1,
    c.pos.x, c.pos.y, c.pos.z, c.heading, c.speed, c.cruise, c.yawRate, c.roll, c.pitch,
    c.vel.x, c.vel.z, c.s, c.u, c.laneLen, c.squashV, c.rollV,
    c.t, c.waitT, c.ghostT, c.honkT].map(tok).join(' ');
  const eventLine = (s, e) => ['ev', s, e.t, e.x, e.z, e.t === 'honk' ? e.kind : e.t === 'thud' ? e.s : 0].map(tok).join(' ');

  let t = 0;
  for (let s = 1; s <= STEPS; s++) {
    t += DT;
    SHOVE_STEPS.forEach((at, k) => { if (at === s) shove(s, SHOVE_FROM[k], SHOVE_VX[k], SHOVE_VZ[k], SHOVE_W[k]); });
    traffic.update(DT, t, PX, PZ, null, rivals);
    for (const e of traffic.events) out.push(eventLine(s, e));
    traffic.events.length = 0;
    if (s % 60 === 0) {
      out.push(`t ${num(s / 60)} ${num(t)}`);
      traffic.cars.forEach((c, i) => out.push(carLine(i, c)));
    }
  }
  console.log(out.join('\n'));
} finally {
  await rm(work, { recursive: true, force: true });
}
