// Prints the town's navigation (nav.js): the junctions, the road distances from a few targets, the distances and routes from starting
// points, the lines of sight and the road tests, and a 40 s drive by the driver past a parked car, with the street car (vehicles.js).
// The C# port prints the same lines (TrackCheck --town-nav, TownNavCheck.cs). Compare them with compare_traffic.mjs:
//   node unity/tools/town/dump_nav_js.mjs > /tmp/nav_js.txt
//   dotnet run --project unity/tools/TrackCheck/TrackCheck.csproj -- --town-nav > /tmp/nav_cs.txt
//   node unity/tools/town/compare_traffic.mjs /tmp/nav_js.txt /tmp/nav_cs.txt
// Math.random is replaced by util.js's mulberry32 just before the car is made, and three.js's uuids are fixed in the copy (see
// dump_people_js.mjs), as in dump_town_car_js.mjs.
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

const SEED = 4242, DRIVE_STEPS = 60 * 40, DT = 1 / 60, ROOF = 1.2;
const TARGETS = [[0, -250], [-120, 120], [180, -180], [300, 300], [144, -96], [-60, 0], [60, 90], [-300, -300]];
const STARTS = [[0, -250], [-18, -175], [150, -150], [30, 85], [-120, 200], [299, -299], [7, 61], [-61, -61],
  [120, -120], [144, -96], [0, 0], [60, 60]];

const num = (v) => (v ?? 0).toFixed(9);
const tok = (v) => (typeof v === 'string' ? v : num(v));
const flag = (b) => (b ? 'true' : 'false');

const work = await mkdtemp(join(tmpdir(), 'wt-nav-'));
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
  const { Car } = await import(pathToFileURL(join(work, 'vehicles.js')).href);
  const { Nav, Driver } = await import(pathToFileURL(join(work, 'nav.js')).href);
  const { mulberry32 } = await import(pathToFileURL(join(work, 'util.js')).href);

  // the whole town, built as main.js builds it, and the navigation made from it
  const town = new Town(7);
  town.build(new THREE.Scene(), new THREE.MeshStandardMaterial(), 'high');
  const nav = new Nav(town);

  const out = ['town nav'];
  out.push(`nodes ${num(nav.list.length)}`);
  for (const n of nav.list) out.push(['node', n.idx, n.k, n.x, n.z, n.phase, n.adj.length, n.segs.length].map(tok).join(' '));

  for (let ti = 0; ti < TARGETS.length; ti++) {
    const [tx, tz] = TARGETS[ti];
    const F = nav.field(tx, tz);
    const keys = nav.anchors(tx, tz).map((a) => num(a.k));
    out.push(`field ${num(tx)} ${num(tz)} anchors ${keys.length ? keys.join(',') : '-'}`);
    out.push(`D ${Array.from(F.D, (v) => num(v)).join(' ')}`);
    for (let si = 0; si < STARTS.length; si++) {
      const [sx, sz] = STARTS[si];
      const heading = 0.5 * si;
      out.push(['dist', ti, sx, sz, nav.dist(F, sx, sz)].map(tok).join(' '));
      const route = nav.route(F, sx, sz, Math.sin(heading), Math.cos(heading), []);
      out.push(['route', ti, sx, sz, route.length].map(tok).join(' '));
      for (const p of route) out.push(['wp', p.x, p.z, p.n ? p.n.k : -1].map(tok).join(' '));
    }
  }

  for (let i = 0; i < STARTS.length; i++) {
    const j = (i + 5) % STARTS.length;
    const [x0, z0] = STARTS[i], [x1, z1] = STARTS[j];
    out.push(`los ${num(x0)} ${num(z0)} ${num(x1)} ${num(z1)} ${flag(nav.los(x0, z0, x1, z1))}`);
    out.push(`losLow ${num(x0)} ${num(z0)} ${num(x1)} ${num(z1)} ${flag(nav.los(x0, z0, x1, z1, 0.5))}`);
    out.push(`road ${num(x0)} ${num(z0)} ${num(x1)} ${num(z1)} ${flag(nav.sameRoad(x0, z0, x1, z1))}`);
  }

  // the street car, driven to (-120, 120) by the driver, past a parked car in the road at (0, -150); then a car wedged between a
  // building and the road, facing the building, that has to turn round to get to (0, -250)
  const drive = (name, c, driver, obstacles, steps, held) => {
    out.push(`drive ${name}`);
    for (let s = 1; s <= steps; s++) {
      if (held) {
        c.pos.x = -14;
        c.pos.z = -175;
        c.vel.x = 0;
        c.vel.z = 0;
        c.speed = 0;
      }
      driver.update(DT, obstacles);
      c.step(DT);
      for (const e of c.events) {
        out.push(['ev', s, e.t, e.s ?? 0, e.x ?? 0, e.z ?? 0, e.kind ?? '-', e.air ?? 0, e.small ? 1 : 0].map(tok).join(' '));
      }
      c.events.length = 0;
      if (driver.hopeless) {
        driver.unstick();
        out.push(`unstick ${num(s)}`);
      }
      if (s % 15 === 0) {
        out.push(['car', s, c.pos.x, c.pos.y, c.pos.z, c.heading, c.speed, c.vel.x, c.vel.z, c.yawRate,
          c.onGround ? 1 : 0, c.steer, c.throttle, c.brake, c.handbrake ? 1 : 0].map(tok).join(' '));
        out.push(['drv', s, driver.ri, driver.stucks, driver.avoid, driver.tx, driver.tz, driver.revT, driver.stuckT, driver.stuckWin,
          driver.replanT, driver.route.length].map(tok).join(' '));
      }
    }
  };
  Math.random = mulberry32(SEED);
  const car = new Car('jumper', town, { tint: new THREE.MeshStandardMaterial(), plain: new THREE.MeshStandardMaterial() }, undefined, undefined);
  car.H = ROOF;
  car.place(0, -250, 0);
  const driver = new Driver(car, nav, {});
  driver.setField(nav.field(-120, 120));
  drive('jumper to -120, 120 past a parked car at 0, -150', car, driver, [{ pos: { x: 0, y: 0, z: -150 }, vel: null }], DRIVE_STEPS);

  const wedged = new Car('hotdog', town, { tint: new THREE.MeshStandardMaterial(), plain: new THREE.MeshStandardMaterial() }, undefined, undefined);
  wedged.H = ROOF;
  wedged.place(-14, -175, -Math.PI / 2);
  const turning = new Driver(wedged, nav, {});
  turning.setField(nav.field(0, -250));
  drive('hotdog wedged at -14, -175 to 0, -250', wedged, turning, [], 60 * 20, false);

  const held = new Car('sundae', town, { tint: new THREE.MeshStandardMaterial(), plain: new THREE.MeshStandardMaterial() }, undefined, undefined);
  held.H = ROOF;
  held.place(-14, -175, 0);
  const holder = new Driver(held, nav, {});
  holder.setField(nav.field(0, -250));
  drive('sundae held at -14, -175 for 20 s', held, holder, [], 60 * 20, true);
  console.log(out.join('\n'));
} finally {
  await rm(work, { recursive: true, force: true });
}
