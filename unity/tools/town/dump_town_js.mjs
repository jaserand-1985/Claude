// Prints the town's layout and ground from town.js, the three.js game's own code, in the same lines as the C# port
// (TrackCheck --town, TownCheck.cs). Compare the two outputs with diff, from the repository root:
//   node unity/tools/town/dump_town_js.mjs > town_js.txt
//   dotnet run --no-build --project unity/tools/TrackCheck/TrackCheck.csproj -- --town > town_cs.txt
//   diff town_js.txt town_cs.txt
//
// town.js and util.js are copied to a temporary folder. The imports of three.js, the plush and chunk builders and the fabric
// are swapped for stand-ins, as drive_trace.mjs does, since the layout and the ground never use them.
import { copyFile, mkdtemp, readFile, rm, writeFile } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import path from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const here = path.dirname(fileURLToPath(import.meta.url));
const srcDir = path.resolve(process.argv[2] ?? path.join(here, '..', '..', '..', 'wacky-town-rampage', 'www', 'js'));

const STUBS = {
  'stub_three.js': 'export const unused = null;\n',
  'stub_plushgeo.js': 'export class PlushBuilder {}\nexport const style = () => ({});\nexport const TRS = () => null;\nexport const col = () => [];\n',
  'stub_plushchunks.js': 'const noop = () => {};\nexport const Pieces = new Proxy(function () {}, { get: () => noop });\nexport class PieceSet {}\nexport class DualBuilder {}\n',
  'stub_fabric.js': 'export const FAB = {};\nexport const PAT = {};\nexport const SEAM = {};\nexport const SHOP_NAMES = [];\n',
};

const PATCHES = [
  ["import * as THREE from 'three';", "import * as THREE from './stub_three.js';"],
  ["import { PlushBuilder, style, TRS, col } from './plushgeo.js';", "import { PlushBuilder, style, TRS, col } from './stub_plushgeo.js';"],
  ["import { Pieces, PieceSet, DualBuilder } from './plushchunks.js';", "import { Pieces, PieceSet, DualBuilder } from './stub_plushchunks.js';"],
  ["import { FAB, PAT, SEAM, SHOP_NAMES } from './fabric.js';", "import { FAB, PAT, SEAM, SHOP_NAMES } from './stub_fabric.js';"],
];

const work = await mkdtemp(path.join(tmpdir(), 'wtr-town-'));
try {
  await run(work);
} finally {
  await rm(work, { recursive: true, force: true });
}

async function run(dir) {
  await writeFile(path.join(dir, 'package.json'), '{"type":"module"}\n');
  for (const [name, text] of Object.entries(STUBS)) await writeFile(path.join(dir, name), text);
  await copyFile(path.join(srcDir, 'util.js'), path.join(dir, 'util.js'));
  let town = await readFile(path.join(srcDir, 'town.js'), 'utf8');
  for (const [from, to] of PATCHES) {
    if (!town.includes(from)) throw new Error(`town.js no longer has the import: ${from}`);
    town = town.replace(from, to);
  }
  await writeFile(path.join(dir, 'town.js'), town);

  const url = (f) => pathToFileURL(path.join(dir, f)).href;
  const { Town, N, LX, EDGE, HR } = await import(url('town.js'));
  const { RNG } = await import(url('util.js'));
  const t = new Town(7);

  for (let bi = 0; bi < N; bi++) {
    for (let bj = 0; bj < N; bj++) console.log(`cell ${bi} ${bj} ${t.cells[bi][bj].type}`);
  }
  const nodes = [...t.nodes.values()];
  for (const n of nodes) {
    console.log(`node ${n.k} ${n.i} ${n.j} ${n.x.toFixed(6)} ${n.z.toFixed(6)} ${n.phase.toFixed(12)} ${n.deg}`);
  }
  t.segs.forEach((s, index) => {
    console.log(`seg ${index} ${s.axis} ${s.a.k} ${s.b.k} ${s.len.toFixed(6)} ${s.bridge}`);
  });

  // the same sample values as TownCheck.cs: every grid line with offsets, then the edges and the river's banks
  const offsets = [-6.5, -2, 0, 2, 6.5, 12, 25];
  const samples = [];
  for (let i = 0; i <= N; i++) for (const d of offsets) samples.push(LX(i) + d);
  samples.push(EDGE - 1, EDGE + 1, -EDGE + 1, -EDGE - 1, 69.5, 70.5, 109.5, 110.5, 0.5, -0.5);
  for (const x of samples) {
    for (const z of samples) {
      const g = t.groundAt(x, z);
      console.log(`ground ${x.toFixed(6)} ${z.toFixed(6)} ${g.h.toFixed(6)} ${g.type}`);
    }
  }

  for (const p of [0, 10, 40, 77]) {
    const n = nodes[p];
    for (const axis of ['x', 'z']) {
      for (let k = 0; k <= 72; k++) {
        const time = k * 0.5;
        console.log(`light ${n.k} ${axis} ${time.toFixed(1)} ${t.signal(n, axis, time)}`);
      }
    }
  }

  // the features that stand on the ground, added as build() adds them: the bridges with the roads, the park's pond and jump hill
  // with the park's first block, and the ramps last. Only those three steps run, and the geometry they ask for goes to a stand-in
  // that accepts any call. Each feature's box is printed, then the ground at a grid of points across it and 2 m around it.
  const added = [];
  const addFeature = t.addFeature.bind(t);
  t.addFeature = (f) => { added.push(f); return addFeature(f); };
  const sink = () => new Proxy(function () {}, { get: () => sink(), apply: () => sink(), set: () => true });
  const chunk = { ground: sink(), solid: sink(), pieces: sink(), lod1: sink() };
  const get = () => chunk;
  t.buildRoads(get);
  t.buildParkPiece(t.cells[6][2], get, new RNG(7 * 977 + 6 * 31 + 2 * 7));
  t.buildRamps(get);
  added.forEach((f, index) => {
    console.log(`feature ${index} ${f.type} ${f.minX.toFixed(6)} ${f.maxX.toFixed(6)} ${f.minZ.toFixed(6)} ${f.maxZ.toFixed(6)}`);
  });
  added.forEach((f, index) => {
    for (let x = f.minX - 2; x <= f.maxX + 2; x += 0.75) {
      for (let z = f.minZ - 2; z <= f.maxZ + 2; z += 0.75) {
        const g = t.groundAt(x, z);
        console.log(`probe ${index} ${x.toFixed(6)} ${z.toFixed(6)} ${g.h.toFixed(6)} ${g.type}`);
      }
    }
  });

  // the random numbers the placing uses, from one seed: range, int, chance, pick and sign, then the first raw numbers
  const check = new RNG(12345);
  const names = ['a', 'b', 'c', 'd', 'e'];
  for (let k = 0; k < 30; k++) {
    console.log(`rng ${k} ${check.range(-3, 7).toFixed(9)} ${check.int(2, 9)} ${check.chance(0.3) ? 1 : 0} ${names.indexOf(check.pick(names))} ${check.sign()}`);
  }
  const raw = new RNG(12345);
  for (let k = 0; k < 3; k++) console.log(`next ${k} ${raw.next().toFixed(12)}`);

  // the sidewalk props of each block that has sidewalks (not the river or the park), each from the block's own numbers
  t.props.length = 0;
  for (let bi = 0; bi < N; bi++) for (let bj = 0; bj < N; bj++) {
    const block = t.cells[bi][bj];
    if (block.type === 'river' || block.type === 'park') continue;
    const x0 = LX(bi), z0 = LX(bj), x1 = LX(bi + 1), z1 = LX(bj + 1);
    t.sidewalkProps(block, x0 + HR, z0 + HR, x1 - HR, z1 - HR, new RNG(7 * 977 + bi * 31 + bj * 7));
  }
  for (const p of t.props) console.log(`sidewalk ${p.type} ${p.x.toFixed(6)} ${p.z.toFixed(6)} ${p.rot.toFixed(6)}`);
}
