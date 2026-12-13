// Writes the three.js car geometry for one model (vehicles.js buildCarGeometry with the body and no wheels, and wheelGeometry),
// as JSON in the shape CarCheck.cs writes, so compare_car.mjs can check the C# port against it.
//
// The game's modules are copied into a temporary folder first, with three.js taken from the vendored build and town.js
// replaced by a one-line stub (vehicles.js only needs WATER_Y from it), so nothing in the repo changes.
//
// Usage (from the repo root):  node unity/tools/plush/dump_car_js.mjs jumper /tmp/car_jumper_js.json
import { cp, mkdtemp, readFile, rm, writeFile } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
const repo = resolve(here, '..', '..', '..');
const gameJs = join(repo, 'wacky-town-rampage', 'www', 'js');
const vendoredThree = join(repo, 'wacky-town-rampage', 'www', 'lib', 'three.module.min.js');

const model = process.argv[2] ?? 'jumper';
const outFile = resolve(process.argv[3] ?? join(tmpdir(), `car_${model}_js.json`));
// The colour is vehicles.js CARS[model].color, the one CarModels.DefaultColour gives for the same model.

const work = await mkdtemp(join(tmpdir(), 'wt-car-'));
try {
  for (const file of ['plushgeo.js', 'vehicles.js', 'fabric.js', 'util.js']) {
    const source = await readFile(join(gameJs, file), 'utf8');
    await writeFile(join(work, file), source.replaceAll("from 'three'", "from './three.js'"));
  }
  await cp(vendoredThree, join(work, 'three.js'));
  await writeFile(join(work, 'town.js'), 'export const WATER_Y = 0;\n');
  await writeFile(join(work, 'package.json'), '{"type":"module"}\n');

  const vehicles = await import(pathToFileURL(join(work, 'vehicles.js')).href);
  const built = vehicles.buildCarGeometry(model, vehicles.CARS[model].color, { tint: true, wheels: false, taxi: false });
  const wheel = vehicles.wheelGeometry();

  // The colour attribute is 8-bit sRGB with four bytes a vertex; keep the first three (r, g, b).
  const dump = (geo) => ({
    pos: Array.from(geo.attributes.position.array),
    nrm: Array.from(geo.attributes.normal.array),
    col: Array.from(geo.attributes.color.array).filter((_, i) => i % 4 !== 3),
    idx: Array.from(geo.index.array),
    st: Array.from(geo.attributes.aST.array),
    pan: Array.from(geo.attributes.aPanel.array),
    fab: Array.from(geo.attributes.aFab.array),
    pat: Array.from(geo.attributes.aPat.array),
    tint: geo.attributes.aTint ? Array.from(geo.attributes.aTint.array) : null,   // the wheel has no tint attribute
  });
  const out = {
    model,
    body: dump(built.geo),
    wheel: dump(wheel),
    L: built.L,
    W: built.W,
    wheelZ: built.wheelZ,
    wheelX: built.wheelX,
    wr: built.wr,
  };
  await writeFile(outFile, JSON.stringify(out));
  console.log(`${model}: body ${built.geo.attributes.position.count} vertices, ${built.geo.index.count / 3} triangles; wheel ${wheel.attributes.position.count} vertices -> ${outFile}`);
} finally {
  await rm(work, { recursive: true, force: true });
}
