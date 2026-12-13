// Prints a town race (modes.js RaceMode) through the real town, against a fake game. The player is steered along the course by a nav
// driver, so that the race runs to its end, and the rivals are driven by the race itself. Every half second the state of each racer is
// printed, and the banners, the sparks and the results as they happen. The C# port prints the same lines (TrackCheck --town-race for a
// checkpoint race, or --town-clock for Beat the Clock), and the two are compared with diff from the repository root:
//   node unity/tools/town/dump_race_js.mjs race > /tmp/species/race_js.txt
//   dotnet run --no-build --project unity/tools/TrackCheck/TrackCheck.csproj -- --town-race > /tmp/species/race_cs.txt
//   diff /tmp/species/race_js.txt /tmp/species/race_cs.txt
// Math.random is replaced by util.js's mulberry32 just before the player's car is made, and three.js's uuids are fixed in the copy (as in
// dump_cops_js.mjs). Math.pow is fdlibm's, as in the C# port. util.js's store is kept in memory.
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

const SEED = 4242, DT = 1 / 60, ROOF = 2, PRINT_EVERY = 30, MAX_STEPS = 60 * 300;

// util.js's store keeps its values in localStorage as JSON; here it is a map in memory, so that the best times and the bank are kept
const kept = new Map();
globalThis.localStorage = {
  getItem: (k) => (kept.has(k) ? kept.get(k) : null),
  setItem: (k, v) => { kept.set(k, String(v)); },
  removeItem: (k) => { kept.delete(k); },
};

// race: a checkpoint race on Button Dash; clock: Beat the Clock on Riverside Rumble; timeout: Beat the Clock on Button Dash with 20 s on the clock
const mode = process.argv[2] ?? 'race';
const kindName = mode === 'race' ? 'race' : 'clock';
const courseId = mode === 'clock' ? 'river' : 'dash';
const clockOverride = mode === 'timeout' ? 20 : 0;

const num = (v) => (v ?? 0).toFixed(9);
// One line of the output: words as they are, and numbers (and yes or no, as 1 or 0) in toFixed(9).
const line = (...parts) => parts.map((p) => (typeof p === 'string' ? p : num(typeof p === 'boolean' ? (p ? 1 : 0) : p))).join(' ');

const work = await mkdtemp(join(tmpdir(), 'wt-race-'));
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
  const { Nav, Driver } = await import(pathToFileURL(join(work, 'nav.js')).href);
  const { RaceMode, COURSES } = await import(pathToFileURL(join(work, 'modes.js')).href);
  const { bank, tunedSpec } = await import(pathToFileURL(join(work, 'garage.js')).href);
  const { store, mulberry32 } = await import(pathToFileURL(join(work, 'util.js')).href);

  // the whole town, built as main.js builds it, and the navigation made from it
  const town = new Town(7);
  town.build(new THREE.Scene(), new THREE.MeshStandardMaterial(), 'high');
  const nav = new Nav(town);
  const materials = () => ({ tint: new THREE.MeshStandardMaterial(), plain: new THREE.MeshStandardMaterial() });
  const course = COURSES.find((c) => c.id === courseId);
  if (clockOverride) course.clock = clockOverride;
  const bestKey = `best.${course.id}.${kindName}`;
  const winKey = `win.${course.id}`;

  const out = [];
  let resultsShown = false;
  let race = null;

  // the player's car is made first, so its wobble is the first number of the seeded stream; it has the stock garage levels, as the game's does
  Math.random = mulberry32(SEED);
  const player = new Car('jumper', town, materials(), undefined, tunedSpec('jumper'));
  player.H = ROOF;

  // the game the race runs in: its cars, and the banners, sparks and results that it is given
  const game = {
    town, nav, player, cars: [player], obstacles: [],
    input: { enabled: true },
    chase: { reset() {} },
    time: 0,
    gfx: { camera: { position: { x: 0, y: 0, z: 0 } } },
    marks: {
      gate: { visible: false }, gate2: { visible: false }, finish: { visible: false }, start: { visible: false },
      arrow: { visible: false }, balloons: { count: 0 },
      placeGate() {}, setBalloons() {}, updateArrow() {}, hideAll() {},
    },
    sfx: { beep() {}, chime() {}, fanfare() {}, fail() {}, click() {} },
    ui: { big(text, tone) { out.push(`big ${text} ${tone}`); } },
    fx: { sparkle(x, y, z, n, colour) { out.push(line('sparkle', x, y, z, n, colour)); } },
    addCar(type, color, spec) {
      const c = new Car(type, town, materials(), color, spec);
      c.H = ROOF;
      this.cars.push(c);
      return c;
    },
    removeCar(c) {
      const i = this.cars.indexOf(c);
      if (i >= 0) this.cars.splice(i, 1);
    },
    showResults(r) {
      out.push(line('results', r.earned, r.bonus, r.isBest, `${r.title} | ${r.sub}`));
      for (const row of r.rows ?? []) out.push(line('row', row.pos, row.name, row.me));
      const me = race.racers[0];
      const left = kindName === 'clock' && !race.failed ? course.clock - me.time : -1;
      out.push(line('raw', 'time', me.done ? me.time : -1, 'best', store.get(bestKey, -1), 'left', left));
      resultsShown = true;
    },
  };

  race = new RaceMode(game, course, kindName);
  race.start();
  out.push(line('course', course.id, kindName, 'length', race.length, 'checkpoints', race.cps.length));
  race.cps.forEach((c, k) => out.push(line('cp', k, c.x, c.y, c.z, c.yaw)));

  const printState = (s) => {
    out.push(line('state', s, race.t, race.count, race.started, race.over, race.failed ?? false, race.finished));
    race.racers.forEach((r, i) => {
      const c = r.car;
      out.push(line('racer', i, r.cp, r.done, r.time, r.prog, r.pos ?? 0, c.pos.x, c.pos.y, c.pos.z, c.heading, c.speed,
        c.topMul, c.throttle, c.brake, c.steer));
    });
  };

  // the scripted player: the nav driver takes the player to each checkpoint in turn, once the race has started
  const pilot = new Driver(player, nav, { skill: 1 });
  let lastField = -1, steps = 0;
  for (let s = 1; s <= MAX_STEPS && !resultsShown; s++) {
    steps = s;
    const mine = race.racers[0];
    if (race.started && !race.over) {
      if (mine.cp < race.cps.length && mine.cp !== lastField) {
        pilot.setField(race.F[mine.cp]);
        lastField = mine.cp;
      }
      pilot.update(DT, game.obstacles);
      if (pilot.hopeless) pilot.unstick();
    } else {
      player.throttle = 0;
      player.brake = 0;
      player.steer = 0;
    }
    race.update(DT);
    for (const c of [...game.cars]) c.step(DT);
    for (let i = 0; i < game.cars.length; i++) {
      for (let j = i + 1; j < game.cars.length; j++) collideCars(game.cars[i], game.cars[j]);
    }
    for (const c of game.cars) c.events.length = 0;
    if (s % PRINT_EVERY === 0) printState(s);
  }

  race.cleanup();
  out.push(line('end', 'steps', steps, 'cars', game.cars.length, 'failed', race.failed ?? false, 'finished', race.finished,
    'bank', bank(), 'best', store.get(bestKey, -1), 'win', store.get(winKey, false)));
  console.log(out.join('\n'));
} finally {
  await rm(work, { recursive: true, force: true });
}
