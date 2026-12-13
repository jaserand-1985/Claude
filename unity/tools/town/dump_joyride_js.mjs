// Prints the joyride mode (modes.js JoyrideMode) through a scripted drive, with a fake game that records what the mode asks of it.
// The C# port prints the same lines (TrackCheck --joyride, JoyrideCheck.cs). Compare the two outputs with diff, from the repository
// root:
//   node unity/tools/town/dump_joyride_js.mjs > /tmp/species/joyride_js.txt
//   dotnet run --no-build --project unity/tools/TrackCheck/TrackCheck.csproj -- --joyride > /tmp/species/joyride_cs.txt
//   diff /tmp/species/joyride_js.txt /tmp/species/joyride_cs.txt
// util.js's store is kept in memory (a stand-in for localStorage). The modules are copied into a temporary folder with three.js
// from the vendored build, so nothing in the repo changes.
import { mkdtemp, readdir, readFile, rm, writeFile } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
const repo = resolve(here, '..', '..', '..');
const gameJs = join(repo, 'wacky-town-rampage', 'www', 'js');
const vendoredThree = join(repo, 'wacky-town-rampage', 'www', 'lib', 'three.module.min.js');

const STEPS = 1800, DT = 1 / 60;

// util.js's store keeps its values in localStorage as JSON; here it is a map in memory
const kept = new Map();
globalThis.localStorage = {
  getItem: (k) => (kept.has(k) ? kept.get(k) : null),
  setItem: (k, v) => { kept.set(k, String(v)); },
  removeItem: (k) => { kept.delete(k); },
};
// the game's timers: a callback waits until step 96 (1.6 s), when the scenario runs it
const waiting = [];
globalThis.setTimeout = (fn) => { waiting.push(fn); return waiting.length; };

const work = await mkdtemp(join(tmpdir(), 'wt-joyride-'));
try {
  for (const file of await readdir(gameJs)) {
    if (!file.endsWith('.js') || file === 'main.js' || file === 'render.js') continue;
    const source = (await readFile(join(gameJs, file), 'utf8')).replaceAll("from 'three'", "from './three.js'");
    await writeFile(join(work, file), source);
  }
  await writeFile(join(work, 'three.js'), await readFile(vendoredThree, 'utf8'));
  await writeFile(join(work, 'package.json'), '{"type":"module"}\n');
  const THREE = await import(pathToFileURL(join(work, 'three.js')).href);
  const { Town } = await import(pathToFileURL(join(work, 'town.js')).href);
  const { JoyrideMode } = await import(pathToFileURL(join(work, 'modes.js')).href);
  const { store } = await import(pathToFileURL(join(work, 'util.js')).href);

  const out = [];
  const log = (s) => out.push(s);
  // numbers as the C# check writes them: nine decimals
  const N = (x) => (x + 0).toFixed(9);

  // the town, built as main.js builds it, for the ground under the buttons
  const town = new Town(7);
  town.build(new THREE.Scene(), new THREE.MeshStandardMaterial(), 'high');

  let lastButtons = [];
  const player = {
    pos: { x: 0, y: 0, z: 0 }, onGround: true, slip: 0, speed: 0, heading: 0,
    place(x, z, h) { this.pos.x = x; this.pos.z = z; this.heading = h; },
  };
  let time = 0;
  const g = {
    town, player, time: 0,
    input: { enabled: false },
    chase: { reset(c) { log(`chase reset ${c === player}`); } },
    cops: {
      enabled: false, list: [],
      addHeat(h) { log(`heat ${h}`); },
      level() { return 0; },
      clear() { log('cops clear'); },
    },
    ui: {
      big(t, k) { log(`big ${t} ${k}`); },
      toast(t) { log(`toast ${t}`); },
      popup(t, c) { log(`popup ${t} ${c}`); },
    },
    fx: { sparkle(x, y, z, n, c) { log(`sparkle ${N(x)} ${N(y)} ${N(z)} ${n} ${c}`); } },
    sfx: { coin() { log('coin'); } },
    marks: {
      setButtons(list) { lastButtons = list; },
      hideAll() { log('hide marks'); },
    },
  };

  const mode = new JoyrideMode(g);
  log(`start buttons ${mode.buttons.length}`);
  mode.start();

  for (let step = 1; step <= STEPS; step++) {
    time = step * DT;
    g.time = time;
    // the car goes round the middle of the town at 40 m, with its speed, its slip and its air by the time
    player.pos.x = 40 * Math.cos(time * 0.2);
    player.pos.z = 40 * Math.sin(time * 0.2);
    player.pos.y = 0.3 + (player.onGround ? 0 : 0.6 * Math.sin(time * 5));
    player.speed = 10 + 5 * Math.sin(time / 3);
    player.slip = Math.sin(time * 1.7) > 0.6 ? 6 : 1;
    player.onGround = step % 90 < 80;

    if (step % 37 === 0) mode.onSmash({ def: { pts: 10 + (step % 7) }, type: step % 2 ? 'lamp' : 'hydrant' }, player);
    if (step % 53 === 0) mode.onKnock(null, player);
    if (step % 61 === 0) mode.onBonk({ blast: step % 2 === 0 }, player);
    if (step % 71 === 0) mode.onLand(player, { air: 1.2 + (step % 5) * 0.3 });
    if (step % 97 === 0) log(`wreck self ${mode.onWreck(player, null)}`);
    if (step % 113 === 0) log(`wreck other ${mode.onWreck(null, player)}`);
    if (step % 150 === 0) mode.onEscaped(1 + (step % 3));
    if (step % 300 === 0) mode.onBusted();
    if (step === 96) {
      log(`timers ${waiting.length}`);
      for (const fn of waiting.splice(0)) fn();
    }
    if (step % 400 === 0) {
      const b = mode.buttons[(step / 400) % mode.buttons.length];
      player.pos.x = b.x; player.pos.z = b.z; player.pos.y = b.y - 1;
      log(`teleport ${b.i}`);
    }

    mode.update(DT);

    if (step % 300 === 0) {
      const h = mode.hud();
      log(`hud ${step} score ${mode.score} best ${mode.best} combo ${N(mode.combo)} buttons ${h.buttons} of ${h.of} heat ${h.heat} ` +
        `comboT ${N(mode.comboT)} driftT ${N(mode.driftT)} driftPts ${N(mode.driftPts)} smashed ${mode.smashed} t ${N(mode.t)}`);
      const marks = mode.mapMarks();
      log(`map ${step} ${marks.length}`);
      for (const m of marks) log(`mark ${N(m.x)} ${N(m.z)} ${m.kind}`);
      log(`bank ${step} ${store.get('bank', 0)}`);
    }
  }

  for (const b of mode.buttons) log(`button ${b.i} ${N(b.x)} ${N(b.z)} ${N(b.y)} ${b.got ? 1 : 0}`);
  log(`end best ${store.get('best.joyride', 0)} buttons [${store.get('buttons', []).join(',')}] bank ${store.get('bank', 0)}`);
  console.log(out.join('\n'));
} finally {
  await rm(work, { recursive: true, force: true });
}
