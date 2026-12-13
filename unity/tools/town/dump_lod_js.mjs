// Prints which chunks show their full detail, and which ferris wheels their near shape, after each step of a walk of cameras, as
// town.js's updateLOD decides them. The walk and the values are the high tier's (tiers.js): lod0 160, and a shadow span of 75
// times 1.5 (main.js). Compare with the C# port (TrackCheck --town-lod, TownLodCheck.cs):
//   node unity/tools/town/dump_lod_js.mjs > lod_js.txt
//   dotnet run --no-build --project unity/tools/TrackCheck/TrackCheck.csproj -- --town-lod > lod_cs.txt
//   diff lod_js.txt lod_cs.txt
// The game's modules are copied into a temporary folder with three.js from the vendored build, so nothing in the repo changes.
import { cp, mkdtemp, readFile, rm, writeFile } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
const repo = resolve(here, '..', '..', '..');
const gameJs = join(repo, 'wacky-town-rampage', 'www', 'js');
const vendoredThree = join(repo, 'wacky-town-rampage', 'www', 'lib', 'three.module.min.js');

const R0 = 160;
const SPAN = 75 * 1.5;
// the walk: the camera's x and z, then the focus's x and z, at each step
const STEPS = [
  [-330, -330, -330, -330],
  [0, 0, 0, 0],
  [120, -40, 150, -40],
  [-40, 90, -40, 120],
  [250, 200, 250, 200],
  [250.5, 200, 250.5, 200],
  [-250, 250, -250, 230],
  [0, 0, 0, 0],
  [320, -320, 300, -300],
  [318, -322, 318, -322],
];

const work = await mkdtemp(join(tmpdir(), 'wt-lod-'));
try {
  for (const file of ['town.js', 'plushgeo.js', 'plushchunks.js', 'fabric.js', 'util.js', 'cull.js']) {
    const source = (await readFile(join(gameJs, file), 'utf8')).replaceAll("from 'three'", "from './three.js'");
    await writeFile(join(work, file), source);
  }
  await cp(vendoredThree, join(work, 'three.js'));
  await writeFile(join(work, 'package.json'), '{"type":"module"}\n');
  const THREE = await import(pathToFileURL(join(work, 'three.js')).href);
  const { Town } = await import(pathToFileURL(join(work, 'town.js')).href);

  // the whole town, built as town.js's build builds it, so every chunk has its box
  const t = new Town(7);
  t.build(new THREE.Scene(), new THREE.MeshStandardMaterial(), 'high');

  const out = [];
  STEPS.forEach(([cx, cz, fx, fz], s) => {
    const changed = t.updateLOD({ x: cx, z: cz }, { x: fx, z: fz }, R0, SPAN, null);
    out.push(`step ${s} changed ${changed ? 1 : 0}`);
    const near = t.chunks.filter((c) => c.lod === 0).map((c) => c.key).sort((a, b) => a - b);
    out.push(`near ${near.length ? near.join(' ') : '-'}`);
    t.animObjs.forEach((o, w) => out.push(`wheel ${w} near ${o.wheel.visible ? 1 : 0} far ${o.wheelFar.visible ? 1 : 0}`));
  });
  console.log(out.join('\n'));
} finally {
  await rm(work, { recursive: true, force: true });
}
