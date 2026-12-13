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
  'stub_plushchunks.js': 'export class Pieces {}\nexport class PieceSet {}\nexport class DualBuilder {}\n',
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
  const { Town, N, LX, EDGE } = await import(url('town.js'));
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
}
