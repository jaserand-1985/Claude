// Prints the townsfolk's plush bodies (peds.js SPECIES: bear, bunny, cat, frog, pig) and three cylinders that test the cone and
// cylinder generator on their own, from the three.js game's own code, in the same lines as the C# port (TrackCheck --species,
// SpeciesCheck.cs). Compare the two outputs with diff, from the repository root:
//   node unity/tools/plush/dump_species_js.mjs > species_js.txt
//   dotnet run --no-build --project unity/tools/TrackCheck/TrackCheck.csproj -- --species > species_cs.txt
//   diff species_js.txt species_cs.txt
//
// The species block of peds.js (from `const CLOTHES` up to `const _m4`) is copied out unchanged, so the game's own code builds
// the bodies. The modules are copied into a temporary folder with three.js from the vendored build, so nothing in the repo changes.
import { cp, mkdtemp, readFile, rm, writeFile } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
const repo = resolve(here, '..', '..', '..');
const gameJs = join(repo, 'wacky-town-rampage', 'www', 'js');
const vendoredThree = join(repo, 'wacky-town-rampage', 'www', 'lib', 'three.module.min.js');

const work = await mkdtemp(join(tmpdir(), 'wt-species-'));
try {
  for (const file of ['plushgeo.js', 'plushchunks.js', 'fabric.js', 'util.js', 'cull.js']) {
    const source = await readFile(join(gameJs, file), 'utf8');
    await writeFile(join(work, file), source.replaceAll("from 'three'", "from './three.js'"));
  }
  await cp(vendoredThree, join(work, 'three.js'));
  await writeFile(join(work, 'package.json'), '{"type":"module"}\n');

  // The species block of peds.js: the clothes, vinyl(), dollBase() and SPECIES (which it exports).
  const peds = await readFile(join(gameJs, 'peds.js'), 'utf8');
  const from = peds.indexOf('const CLOTHES');
  const to = peds.indexOf('const _m4');
  if (from < 0 || to < from) throw new Error('peds.js: the species block is not where this dump expects it');
  await writeFile(join(work, 'species.js'), [
    "import * as THREE from './three.js';",
    "import { style, TRS } from './plushgeo.js';",
    "import { FAB, PAT, SEAM } from './fabric.js';",
    peds.slice(from, to),
    '',
  ].join('\n'));

  const THREE = await import(pathToFileURL(join(work, 'three.js')).href);
  const { PlushBuilder, style, TRS } = await import(pathToFileURL(join(work, 'plushgeo.js')).href);
  const { FAB, SEAM } = await import(pathToFileURL(join(work, 'fabric.js')).href);
  const { SPECIES } = await import(pathToFileURL(join(work, 'species.js')).href);

  const out = [];
  // Numbers under half a micro-unit are written as zero, on both sides: a sine of pi or a cosine of pi/2 leaves a noise term
  // whose sign the two maths libraries can disagree on.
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

  // Each body is built the way Peds does: a new builder, then the species' build with the builder as its argument.
  for (const S of SPECIES) {
    const b = new PlushBuilder();
    S.build(b);
    scene(S.name, b);
  }

  // The cylinder generator on its own: both caps, no caps, and a cone with its uvs scaled (geometry's stScale).
  const style1 = style({ color: '#3d7fd9', fab: FAB.KNIT, seam: SEAM.CREASE });
  const m = TRS(0.5, 1, -0.25, 0.4, 0.2, -0.1);
  const capped = new PlushBuilder();
  capped.geometry(new THREE.CylinderGeometry(0.5, 0.3, 1.2, 7, 3, false), style1, m, 1);
  scene('cylinder-capped', capped);
  const open = new PlushBuilder();
  open.geometry(new THREE.CylinderGeometry(0.5, 0.5, 1, 5, 2, true), style1, m, 0.5);
  scene('cylinder-open', open);
  const cone = new PlushBuilder();
  cone.geometry(new THREE.ConeGeometry(0.4, 0.9, 9, 2, false), style1, null, 2);
  scene('cone-plain', cone);

  console.log(out.join('\n'));
} finally {
  await rm(work, { recursive: true, force: true });
}
