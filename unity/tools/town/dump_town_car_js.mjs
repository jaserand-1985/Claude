// Prints three cars (vehicles.js's Car) driven through the town for 90 s with the same schedule as the C# port: the jumper goes down the
// road, straight for two seconds so the sundae meets it head-on, then a wave of steering, a hard turn and a handbrake. The sundae comes
// back up the same road at it. The hotdog splashes through the park's pond, then goes off the road into the river at ten seconds. Each
// car uses its ability once, the jumper's damage is set and heals, the cars push each other (collideCars), and a car that sinks is
// respawned at its safe spot. The state is printed every quarter second and each event as it happens. The C# port prints the same
// lines (TrackCheck --town-car, TownCarCheck.cs). Compare them with compare_traffic.mjs:
//   node unity/tools/town/dump_town_car_js.mjs > /tmp/car_js.txt
//   dotnet run --project unity/tools/TrackCheck/TrackCheck.csproj -- --town-car > /tmp/car_cs.txt
//   node unity/tools/town/compare_traffic.mjs /tmp/car_js.txt /tmp/car_cs.txt
// Math.random is replaced by util.js's mulberry32 just before the cars are made. three.js's uuids are fixed in the copy (see
// dump_people_js.mjs), so the cars' wobble phases are the first numbers of the seeded stream, as they are in the C# port.
// Math.pow is fdlibm's here, as in the C# port (fdlibm_pow.mjs says why).
import { pow as fdlibmPow } from './fdlibm_pow.mjs';
Math.pow = fdlibmPow;
import { mkdtemp, readdir, readFile, rm, writeFile } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
const repo = resolve(here, '..', '..', '..');
const gameJs = join(repo, 'wacky-town-rampage', 'www', 'js');
const vendoredThree = join(repo, 'wacky-town-rampage', 'www', 'lib', 'three.module.min.js');

const SEED = 4242, STEPS = 60 * 90, DT = 1 / 60, ROOF = 1.2;

const num = (v) => (v ?? 0).toFixed(9);
const tok = (v) => (typeof v === 'string' ? v : num(v));

const work = await mkdtemp(join(tmpdir(), 'wt-car-'));
try {
  // every module of the game but the two that touch the page when they load
  for (const file of await readdir(gameJs)) {
    if (!file.endsWith('.js') || file === 'main.js' || file === 'render.js') continue;
    const source = (await readFile(join(gameJs, file), 'utf8')).replaceAll("from 'three'", "from './three.js'");
    await writeFile(join(work, file), source);
  }
  // three.js gives every object a uuid from Math.random; the copy gives fixed uuids instead (nothing in the game reads them)
  const uuidDraws = 'const t=4294967295*Math.random()|0,e=4294967295*Math.random()|0,n=4294967295*Math.random()|0,i=4294967295*Math.random()|0;';
  const three = await readFile(vendoredThree, 'utf8');
  if (!three.includes(uuidDraws)) throw new Error('three.js uuid code not found: the vendored build has changed');
  await writeFile(join(work, 'three.js'), three.replace(uuidDraws, 'const t=0,e=0,n=0,i=0;'));
  await writeFile(join(work, 'package.json'), '{"type":"module"}\n');
  const THREE = await import(pathToFileURL(join(work, 'three.js')).href);
  const { Town } = await import(pathToFileURL(join(work, 'town.js')).href);
  const { Car, collideCars } = await import(pathToFileURL(join(work, 'vehicles.js')).href);
  const { mulberry32 } = await import(pathToFileURL(join(work, 'util.js')).href);

  // the whole town, built as main.js builds it
  const town = new Town(7);
  town.build(new THREE.Scene(), new THREE.MeshStandardMaterial(), 'high');

  // the three cars share one random stream, drawn in the order they are made and stepped
  Math.random = mulberry32(SEED);
  const materials = () => ({ tint: new THREE.MeshStandardMaterial(), plain: new THREE.MeshStandardMaterial() });
  const jumper = new Car('jumper', town, materials(), undefined, undefined);
  const sundae = new Car('sundae', town, materials(), undefined, undefined);
  const hotdog = new Car('hotdog', town, materials(), undefined, undefined);
  for (const car of [jumper, sundae, hotdog]) car.H = ROOF;
  jumper.place(0, -250, 0);       // the road along x = 0, heading towards +z
  sundae.place(0, -200, Math.PI); // the same road, coming back at the jumper
  hotdog.place(144, -96, 0);      // the middle of the park's pond

  const out = [`town car seed ${SEED} steps ${STEPS}`];
  const drive = (c, t) => {
    const ph = (t * 0.15) % 1;
    c.steer = t < 2 ? 0 : 0.4 * (ph < 0.5 ? ph * 2 - 0.5 : 1.5 - ph * 2) + (t >= 40 && t < 48 ? 0.9 : 0);
    c.throttle = t < 70 ? 1 : 0.7;
    c.brake = t >= 30 && t < 32 ? 1 : 0;
    c.handbrake = t >= 55 && t < 57;
  };
  const straight = (c) => { c.steer = 0; c.throttle = 1; c.brake = 0; c.handbrake = false; };
  // the body's world matrix as vehicles.js draws it: sync() sets the group and the body, and their product is the body's place (sixteen numbers)
  const bodyWorld = (c) => {
    c.sync(DT);
    c.group.updateMatrix(); c.body.updateMatrix();
    return new THREE.Matrix4().multiplyMatrices(c.group.matrix, c.body.matrix).elements;
  };
  const stateLine = (label, s, c) => [label, s, c.pos.x, c.pos.y, c.pos.z, c.heading, c.speed, c.vel.x, c.vel.z,
    c.yawRate, c.vy, c.onGround ? 1 : 0, c.air, c.pitch, c.roll, c.squash, c.squashV, c.rollV, c.pitchV, c.dmg,
    c.sunk ? 1 : 0, c.surface, c.safe.x, c.safe.z, c.safe.t, c.slip, c.slopeVy, c.steer, c.throttle, c.brake, c.topMul, ...bodyWorld(c)].map(tok).join(' ');
  // the cars' events, a respawn for a car that sank, and its state every quarter second. name: '' for the jumper, 'B', 'C'.
  const report = (s, c, name) => {
    for (const e of c.events) {
      out.push(['ev' + name, s, e.t, e.s ?? 0, e.x ?? 0, e.z ?? 0, e.kind ?? '-', e.air ?? 0, e.small ? 1 : 0].map(tok).join(' '));
    }
    c.events.length = 0;
    if (c.sunk) {
      c.respawn();
      out.push(`respawn${name} ${num(s)}`);
    }
    if (s % 15 === 0) out.push(stateLine('car' + name, s, c));
  };
  // two cars that touch push each other; the knock is printed when there is one
  const pair = (s, names, a, b) => {
    const J = collideCars(a, b);
    if (J !== 0) out.push(['pair', s, names, J].map(tok).join(' '));
  };

  let t = 0;
  for (let s = 1; s <= STEPS; s++) {
    t += DT;
    drive(jumper, t);
    straight(sundae);
    straight(hotdog);
    if (s === 600) hotdog.place(20, 50, 0);                   // off the bridge, heading into the river, ten seconds in
    if (s === 120) hotdog.useAbility();                       // grip, two seconds in
    if (s === 360) sundae.useAbility();                       // shock, six seconds in
    if (s === 720) jumper.useAbility();                       // jump, twelve seconds in
    if (s === 1200) { jumper.dmg = 0.6; jumper.setDmgMul(); } // battered, then it heals
    jumper.step(DT);
    sundae.step(DT);
    hotdog.step(DT);
    pair(s, 'AB', jumper, sundae);
    pair(s, 'AC', jumper, hotdog);
    pair(s, 'BC', sundae, hotdog);
    report(s, jumper, '');
    report(s, sundae, 'B');
    report(s, hotdog, 'C');
  }
  console.log(out.join('\n'));
} finally {
  await rm(work, { recursive: true, force: true });
}
