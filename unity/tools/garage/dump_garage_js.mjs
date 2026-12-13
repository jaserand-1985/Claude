// Prints the garage's numbers from garage.js, the three.js game's own code, in the same lines as the C# port
// (TrackCheck --garage, GarageCheck.cs). Compare the two outputs with diff, from the repository root:
//   node unity/tools/garage/dump_garage_js.mjs > garage_js.txt
//   dotnet run --no-build --project unity/tools/TrackCheck/TrackCheck.csproj -- --garage > garage_cs.txt
//   diff garage_js.txt garage_cs.txt
//
// garage.js, util.js and vehicles.js are copied to a temporary folder. The three.js, plush, fabric and town imports of
// vehicles.js are swapped for small stand-ins, as drive_trace.mjs does, since the garage's numbers never use them.
import { copyFile, mkdtemp, readFile, rm, writeFile } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import path from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const here = path.dirname(fileURLToPath(import.meta.url));
const srcDir = path.resolve(process.argv[2] ?? path.join(here, '..', '..', '..', 'wacky-town-rampage', 'www', 'js'));

const TYPES = ['jumper', 'zippy', 'sundae', 'hotdog', 'police', 'sedan', 'van', 'bus'];
const COMBOS = [[0, 0, 0, 0], [5, 5, 5, 5], [1, 2, 3, 4], [3, 0, 5, 1], [2, 4, 0, 5]];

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

// util.js's store reads and writes localStorage, as the browser does, so it is given a Map here
const saved = new Map();
globalThis.localStorage = {
  getItem: (key) => (saved.has(key) ? saved.get(key) : null),
  setItem: (key, value) => { saved.set(key, String(value)); },
};
const put = (key, value) => localStorage.setItem('wtr.' + key, JSON.stringify(value));

const work = await mkdtemp(path.join(tmpdir(), 'wtr-garage-'));
try {
  await run(work);
} finally {
  await rm(work, { recursive: true, force: true });
}

async function run(dir) {
  await writeFile(path.join(dir, 'package.json'), '{"type":"module"}\n');
  for (const [name, text] of Object.entries(STUBS)) await writeFile(path.join(dir, name), text);
  for (const f of ['util.js', 'garage.js']) await copyFile(path.join(srcDir, f), path.join(dir, f));
  let vehicles = await readFile(path.join(srcDir, 'vehicles.js'), 'utf8');
  for (const [from, to] of PATCHES) {
    if (!vehicles.includes(from)) throw new Error(`vehicles.js no longer has the import: ${from}`);
    vehicles = vehicles.replace(from, to);
  }
  await writeFile(path.join(dir, 'vehicles.js'), vehicles);

  const url = (f) => pathToFileURL(path.join(dir, f)).href;
  const { tunedSpec, rivalLevels, levels, bank, earn, buy, price } = await import(url('garage.js'));

  // each car at fixed levels, passed in explicitly
  for (const type of TYPES) {
    for (const [e, a, h, s] of COMBOS) {
      console.log(spec(`tuned ${type} ${e} ${a} ${h} ${s}`, tunedSpec(type, { engine: e, accel: a, handling: h, special: s })));
    }
  }

  // saved upgrades: the player's car at its saved levels (tunedSpec's default), and the rivals' levels
  put('upg', { jumper: { engine: 2, accel: 3, handling: 1, special: 4 } });
  console.log(spec('player jumper', tunedSpec('jumper')));
  console.log(four('rival', rivalLevels('jumper')));

  // the bank, buying and earning
  put('upg', {});
  put('bank', 500);
  console.log(`bank ${bank()}`);
  console.log(`buy ${buy('jumper', 'engine')} bank ${bank()}`);
  console.log(four('levels jumper', levels('jumper')));
  earn(800);
  console.log(`earn 800 bank ${bank()}`);
  console.log(`buy ${buy('jumper', 'engine')} bank ${bank()}`);
  console.log(four('levels jumper', levels('jumper')));
  console.log(`buy ${buy('jumper', 'engine')} bank ${bank()}`);
  // String() keeps the maxed level's null as text; join() alone would print it as an empty string
  console.log(`price ${[0, 1, 2, 3, 4, 5].map((lvl) => String(price(lvl))).join(' ')}`);

  // saved levels outside 0 to 5 are kept inside them
  put('upg', { zippy: { engine: 9, accel: -2, handling: 2, special: 5 } });
  console.log(four('levels zippy', levels('zippy')));
}

function spec(prefix, s) {
  return `${prefix} top=${s.top.toFixed(9)} accel=${s.accel.toFixed(9)} grip=${s.grip.toFixed(9)} steer=${s.steer.toFixed(9)} ability=${s.abilityLvl}`;
}

function four(prefix, L) {
  return `${prefix} ${L.engine} ${L.accel} ${L.handling} ${L.special}`;
}
