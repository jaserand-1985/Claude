// Prints the townsfolk (peds.js) with the traffic (traffic.js) through the same seeded drive as the C# port: five minutes at 1/60 s on
// Town(7), the high tier's 34 cars and 60 people, cars shoved loose at fixed steps, and a parked rival on each of the first 40 roads.
// Six runners (straight cars that cross the town) and the loose cars put the people in danger, and the player drifts east after 150 s.
// The C# port prints the same lines (TrackCheck --town-people, PeopleCheck.cs).
// Compare them with compare_traffic.mjs:
//   node unity/tools/town/dump_people_js.mjs > /tmp/people_js.txt
//   dotnet run --project unity/tools/TrackCheck/TrackCheck.csproj -- --town-people > /tmp/people_cs.txt
//   node unity/tools/town/compare_traffic.mjs /tmp/people_js.txt /tmp/people_cs.txt
// Math.random is replaced by util.js's mulberry32 just before the people are made, so both sides draw the same numbers in the same
// order: the people's walk phases, then the traffic and the people are reset, then each step runs the traffic and then the people.
// The game's modules are copied into a temporary folder with three.js from the vendored build, so nothing in the repo changes.
import { mkdtemp, readdir, readFile, rm, writeFile } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
const repo = resolve(here, '..', '..', '..');
const gameJs = join(repo, 'wacky-town-rampage', 'www', 'js');
const vendoredThree = join(repo, 'wacky-town-rampage', 'www', 'lib', 'three.module.min.js');

const SEED = 4242, CARS = 34, PEOPLE = 60, STEPS = 60 * 300, DT = 1 / 60, PX = 30, PZ = -20;
// the shoves: at each step, the first car from SHOVE_FROM on that is driving is knocked loose with this velocity and yaw rate
const SHOVE_STEPS = [900, 1800, 2700, 3600, 4500, 5400, 6300, 7200, 8100, 9000, 9900, 10800, 11700, 12600, 13500, 14400, 15300, 16200, 17100];
const SHOVE_FROM = [0, 7, 14, 21, 28, 1, 8, 15, 22, 29, 2, 9, 16, 23, 30, 3, 10, 17, 24];
const SHOVE_VX = [24, 0, -18, 14, -28, 8, 20, -12, 26, -6, 16, -24, 10, 0, -14, 22, -20, 12, 4];
const SHOVE_VZ = [0, -24, 18, -22, 4, 26, 20, -24, -6, 28, -12, 8, -26, 20, 24, -10, 18, 16, -28];
const SHOVE_W = [1.2, -0.8, 2.4, -1.9, 0.3, 0, -2.6, 1.0, -0.4, 2.2, -1.1, 0.6, 1.8, -2.0, 0.9, -0.2, 1.4, -1.6, 2.7];
const RIVALS = 40;
const FOCUS_FROM = 150, FOCUS_SPEED = 1.5; // the player drifts east from this time, at this speed (m/s)

const num = (v) => (v ?? 0).toFixed(9);
const tok = (v) => (typeof v === 'string' ? v : num(v));

const work = await mkdtemp(join(tmpdir(), 'wt-people-'));
try {
  // every module of the game but the two that touch the page when they load
  for (const file of await readdir(gameJs)) {
    if (!file.endsWith('.js') || file === 'main.js' || file === 'render.js') continue;
    const source = (await readFile(join(gameJs, file), 'utf8')).replaceAll("from 'three'", "from './three.js'");
    await writeFile(join(work, file), source);
  }
  // three.js gives every object a uuid from Math.random (the local generateUUID in the build), so each mesh made below would use up
  // numbers of the seeded stream. The copy gives every uuid fixed digits instead; nothing in the game reads them.
  const uuidDraws = 'const t=4294967295*Math.random()|0,e=4294967295*Math.random()|0,n=4294967295*Math.random()|0,i=4294967295*Math.random()|0;';
  const three = await readFile(vendoredThree, 'utf8');
  if (!three.includes(uuidDraws)) throw new Error('three.js uuid code not found: the vendored build has changed');
  await writeFile(join(work, 'three.js'), three.replace(uuidDraws, 'const t=0,e=0,n=0,i=0;'));
  await writeFile(join(work, 'package.json'), '{"type":"module"}\n');
  const THREE = await import(pathToFileURL(join(work, 'three.js')).href);
  const { Town } = await import(pathToFileURL(join(work, 'town.js')).href);
  const { Traffic } = await import(pathToFileURL(join(work, 'traffic.js')).href);
  const { Peds } = await import(pathToFileURL(join(work, 'peds.js')).href);
  const { mulberry32 } = await import(pathToFileURL(join(work, 'util.js')).href);

  // the whole town, built as main.js builds it, then the traffic (which draws no random numbers when it is made)
  const town = new Town(7);
  town.build(new THREE.Scene(), new THREE.MeshStandardMaterial(), 'high');
  const traffic = new Traffic(town, new THREE.Scene(), { tint: new THREE.MeshStandardMaterial() }, CARS);

  // a parked rival in the right-hand lane of each of the first roads, 20 m from its start: the traffic behind it queues and honks
  const rivals = town.segs.slice(0, RIVALS).map((seg) => {
    const dl = Math.hypot(seg.b.x - seg.a.x, seg.b.z - seg.a.z);
    const ux = (seg.b.x - seg.a.x) / dl, uz = (seg.b.z - seg.a.z) / dl;
    return { pos: { x: seg.a.x + ux * 6 - uz * 3 + ux * 20, y: 0, z: seg.a.z + uz * 6 + ux * 3 + uz * 20 }, L: 4.4, W: 2.15 };
  });

  // the people are made first, as main.js makes them: each draws its walk phase
  Math.random = mulberry32(SEED);
  const people = new Peds(town, new THREE.Scene(), { tint: new THREE.MeshStandardMaterial() }, PEOPLE);
  traffic.reset(PX, PZ, null);
  people.reset(PX, PZ);

  const out = [`people seed ${SEED} people ${PEOPLE} cars ${CARS} steps ${STEPS}`];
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
  const pedLine = (i, p) => ['ped', i, p.state, p.t, p.x, p.y, p.z, p.yaw, p.pitch, p.roll,
    p.vx, p.vy, p.vz, p.wp, p.wr, p.bob ?? 0, p.squash, p.s, p.dir, p.speed,
    p.phase, p.tx, p.tz, p.landPitch ?? 0, people.rings.indexOf(p.ring), p.sp].map(tok).join(' ');
  const pevLine = (s, e) => ['pev', s, e.t, e.x, e.z, e.t === 'eek' ? e.voice : e.t === 'bonk' ? e.s : 0,
    e.car ? traffic.cars.indexOf(e.car) : -1].map(tok).join(' ');

  // the runners: straight cars that cross the town for a minute each from their start time T0, for the people to meet (see
  // PeopleCheck.cs). Each is [x0, z0, vx, vz, t0]; its position is the start plus the speed times the time since t0.
  const RUNNERS = [[-340, -54.7, 14, 0, 30], [340, -8.4, -12, 0, 60], [8.4, -340, 0, 16, 120],
    [54.7, -340, 0, 15, 170], [340, -8.4, -12, 0, 200], [340, 5.3, -11, 0, 230]];
  const runners = RUNNERS.map((r) => r.slice());
  const runnerDangers = (now) => runners.filter(([, , , , t0]) => now >= t0 && now < t0 + 60).map(([x0, z0, vx, vz, t0]) => {
    const x = x0 + vx * (now - t0), z = z0 + vz * (now - t0);
    return { pos: { x, y: 0, z }, vel: { x: vx, y: 0, z: vz }, r: 1.075, circles: () => [[x, z], [x, z]] };
  });

  let t = 0;
  for (let s = 1; s <= STEPS; s++) {
    t += DT;
    // the player stays put for 150 s, then drifts east: people left behind go off and are placed again
    const fx = t < FOCUS_FROM ? PX : PX + FOCUS_SPEED * (t - FOCUS_FROM), fz = PZ;
    SHOVE_STEPS.forEach((at, k) => { if (at === s) shove(s, SHOVE_FROM[k], SHOVE_VX[k], SHOVE_VZ[k], SHOVE_W[k]); });
    traffic.update(DT, t, fx, fz, null, rivals);
    for (const e of traffic.events) out.push(eventLine(s, e));
    traffic.events.length = 0;
    if (s % 900 === 0) {
      // a bonk on demand, every 15 s: a runner starts on the first person walking near the player (PeopleCheck.cs)
      const walker = people.list.find((p) => p.state === 'walk' && (p.x - fx) ** 2 + (p.z - fz) ** 2 < 40 * 40);
      if (walker) runners.push([walker.x, walker.z, 14, 0, t]);
    }
    // main.js's dangers: the player's cars (none in this drive), then the traffic that is loose, then the runners
    const dangers = [...traffic.cars.filter((c) => c.state === 'loose'), ...runnerDangers(t)];
    people.update(DT, fx, fz, dangers);
    for (const e of people.events) out.push(pevLine(s, e));
    people.events.length = 0;
    if (s % 60 === 0) {
      out.push(`t ${num(s / 60)} ${num(t)}`);
      traffic.cars.forEach((c, i) => out.push(carLine(i, c)));
      people.list.forEach((p, i) => out.push(pedLine(i, p)));
    }
  }
  console.log(out.join('\n'));
} finally {
  await rm(work, { recursive: true, force: true });
}
