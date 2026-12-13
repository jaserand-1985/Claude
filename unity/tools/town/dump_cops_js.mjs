// Prints the Fuzz (cops.js) through the town for two minutes against a fake game: the player drives about, is heated up, stops for half a
// minute so the cruisers can bust it, and runs for the escape. The player, the chase and each cruiser are printed every quarter second,
// and the messages, stuffing and chase endings as they happen. The C# port prints the same lines (TrackCheck --town-cops, CopsCheck.cs).
// Compare them with compare_traffic.mjs:
//   node unity/tools/town/dump_cops_js.mjs > /tmp/cops_js.txt
//   dotnet run --project unity/tools/TrackCheck/TrackCheck.csproj -- --town-cops > /tmp/cops_cs.txt
//   node unity/tools/town/compare_traffic.mjs /tmp/cops_js.txt /tmp/cops_cs.txt
// Math.random is replaced by util.js's mulberry32 just before the player's car is made, and three.js's uuids are fixed in the copy (see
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

const SEED = 4242, STEPS = 60 * 120, DT = 1 / 60, ROOF = 1.2;

const num = (v) => (v ?? 0).toFixed(9);
const tok = (v) => (typeof v === 'string' ? v : num(v));

const work = await mkdtemp(join(tmpdir(), 'wt-cops-'));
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
  const { Nav } = await import(pathToFileURL(join(work, 'nav.js')).href);
  const { Cops } = await import(pathToFileURL(join(work, 'cops.js')).href);
  const { mulberry32 } = await import(pathToFileURL(join(work, 'util.js')).href);

  // the whole town, built as main.js builds it, and the navigation made from it
  const town = new Town(7);
  town.build(new THREE.Scene(), new THREE.MeshStandardMaterial(), 'high');
  const nav = new Nav(town);

  const out = [`cops seed ${SEED} steps ${STEPS}`];
  const parked = [{ pos: { x: 0, y: 0, z: -150 }, vel: null }, { pos: { x: 0, y: 0, z: 40 }, vel: null },
    { pos: { x: -120, y: 0, z: 120 }, vel: null }];
  const materials = () => ({ tint: new THREE.MeshStandardMaterial(), plain: new THREE.MeshStandardMaterial() });

  // the player's car is made first, so its wobble phase is the first number of the seeded stream
  Math.random = mulberry32(SEED);
  const player = new Car('jumper', town, materials(), undefined, undefined);
  player.H = ROOF;
  player.place(0, -250, 0);

  // the game the cops are in: its cars, its messages, and the view (x > 60 is in view)
  const game = {
    player,
    town,
    nav,
    obstacles: parked,
    cars: [],
    traffic: { frustum: { containsPoint: (p) => p.x > 60 } },
    addCar(type) {
      const c = new Car(type, town, materials(), undefined, undefined);
      c.H = ROOF;
      this.cars.push(c);
      return c;
    },
    removeCar(c) {
      const i = this.cars.indexOf(c);
      if (i >= 0) this.cars.splice(i, 1);
    },
    ui: { big(text, tone) { out.push(`big ${text} ${tone}`); } },
    fx: { stuffing(x, y, z, n, s) { out.push(['stuffing', x, y, z, n, s].map(tok).join(' ')); } },
    mode: { onBusted() { out.push('busted'); }, onEscaped(lvl) { out.push(`escaped ${num(lvl)}`); } },
  };

  const cops = new Cops(game);
  cops.enabled = true;

  // The player: a steady throttle and a wave of steering for a minute, then a stop for half a minute, then a run for the escape.
  const drive = (car, t) => {
    const ph = (t * 0.15) % 1;
    car.steer = 0.3 * (ph < 0.5 ? ph * 2 - 0.5 : 1.5 - ph * 2);
    car.handbrake = false;
    if (t < 60) {
      car.throttle = 0.8;
      car.brake = 0;
    } else if (t < 90) {
      car.steer = 0;
      car.throttle = 0;
      car.brake = 0.6;
    } else {
      car.throttle = 1;
      car.brake = 0;
    }
  };

  let t = 0;
  for (let s = 1; s <= STEPS; s++) {
    t += DT;
    drive(player, t);
    if (s === 1) cops.addHeat(20);
    if (s === 60 * 60) cops.addHeat(30);
    cops.update(DT);
    player.step(DT);
    player.events.length = 0;
    for (const c of [...game.cars]) {
      c.step(DT);
      c.events.length = 0;
    }
    if (s % 15 === 0) {
      out.push(['car', s, player.pos.x, player.pos.y, player.pos.z, player.heading, player.speed, player.vel.x, player.vel.z, player.yawRate,
        player.onGround ? 1 : 0, player.steer, player.throttle, player.brake].map(tok).join(' '));
      out.push(['cops', s, cops.heat, cops.level(), cops.chasing ? 1 : 0, cops.peak, cops.bustT, cops.escapeT, cops.list.length,
        cops.nearest ?? NaN, cops.siren(), cops.bustProgress, cops.fieldT, cops.spawnT].map(tok).join(' '));
      cops.list.forEach((c, i) => {
        const car = c.car;
        out.push(['cop', s, i, car.pos.x, car.pos.y, car.pos.z, car.heading, car.speed, car.vel.x, car.vel.z, car.sunk ? 1 : 0,
          car.wreckT, car.topMul, car.accMul].map(tok).join(' '));
        out.push(['copdrv', s, i, c.driver.ri, c.driver.stucks, c.driver.avoid, c.driver.tx, c.driver.tz, c.driver.revT, c.driver.stuckT,
          c.driver.direct ? 1 : 0, c.t].map(tok).join(' '));
      });
    }
  }
  console.log(out.join('\n'));
} finally {
  await rm(work, { recursive: true, force: true });
}
