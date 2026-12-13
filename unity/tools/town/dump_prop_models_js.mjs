// Prints the breakable props' models (props.js PROP_TYPES, each kind's build) from the three.js game's own code, one scene a kind,
// in the same lines as the C# port (TrackCheck --prop-models, PropModelsCheck.cs). Compare the two outputs with diff, from the
// repository root:
//   node unity/tools/town/dump_prop_models_js.mjs > /tmp/species/prop_models_js.txt
//   dotnet run --no-build --project unity/tools/TrackCheck/TrackCheck.csproj -- --prop-models > /tmp/species/prop_models_cs.txt
//   diff /tmp/species/prop_models_js.txt /tmp/species/prop_models_cs.txt
// The modules are copied into a temporary folder with three.js from the vendored build, so nothing in the repo changes.
import { mkdtemp, readdir, readFile, rm, writeFile } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
const repo = resolve(here, '..', '..', '..');
const gameJs = join(repo, 'wacky-town-rampage', 'www', 'js');
const vendoredThree = join(repo, 'wacky-town-rampage', 'www', 'lib', 'three.module.min.js');

// props.js's order
const KINDS = ['lamp', 'hydrant', 'mailbox', 'bin', 'news', 'bench', 'fence', 'rail', 'planter', 'flower', 'cone'];

const work = await mkdtemp(join(tmpdir(), 'wt-prop-models-'));
try {
  // every module of the game but the two that touch the page when they load
  for (const file of await readdir(gameJs)) {
    if (!file.endsWith('.js') || file === 'main.js' || file === 'render.js') continue;
    const source = (await readFile(join(gameJs, file), 'utf8')).replaceAll("from 'three'", "from './three.js'");
    await writeFile(join(work, file), source);
  }
  await writeFile(join(work, 'three.js'), await readFile(vendoredThree, 'utf8'));
  await writeFile(join(work, 'package.json'), '{"type":"module"}\n');
  const { PROP_TYPES } = await import(pathToFileURL(join(work, 'props.js')).href);
  const { PlushBuilder } = await import(pathToFileURL(join(work, 'plushgeo.js')).href);

  const out = [];
  // Numbers under half a micro-unit are written as zero, on both sides (as in tools/plush/dump_species_js.mjs).
  const f = (x) => (Math.abs(x) < 5e-7 ? (0).toFixed(6) : x.toFixed(6));
  const n = (x) => String(x);
  function scene(name, b) {
    out.push(`scene ${name} vertices ${b.vcount} triangles ${b.idx.length / 3}`);
    for (let v = 0; v < b.vcount; v++) {
      const p = b.pos, nr = b.nrm, c = b.col, st = b.st, pan = b.pan, F = b.fab, P = b.pat, T = b.tint;
      out.push([
        'v', v,
        f(p[3 * v]), f(p[3 * v + 1]), f(p[3 * v + 2]),
        f(nr[3 * v]), f(nr[3 * v + 1]), f(nr[3 * v + 2]),
        f(c[3 * v]), f(c[3 * v + 1]), f(c[3 * v + 2]),
        f(st[2 * v]), f(st[2 * v + 1]),
        f(pan[2 * v]), f(pan[2 * v + 1]),
        n(F[4 * v]), n(F[4 * v + 1]), n(F[4 * v + 2]), n(F[4 * v + 3]),
        f(P[4 * v]), f(P[4 * v + 1]), f(P[4 * v + 2]), f(P[4 * v + 3]),
        n(T[v]),
      ].join(' '));
    }
    for (let t = 0; t < b.idx.length; t += 3) out.push(`t ${n(b.idx[t])} ${n(b.idx[t + 1])} ${n(b.idx[t + 2])}`);
  }

  // Each kind is built the way Props does: a new builder, then the kind's build with the builder as its argument.
  for (const kind of KINDS) {
    const b = new PlushBuilder();
    PROP_TYPES[kind].build(b);
    scene(kind, b);
  }

  console.log(out.join('\n'));
} finally {
  await rm(work, { recursive: true, force: true });
}
