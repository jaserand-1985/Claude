// Prints the town's plush primitives from the three.js game's own code (plushgeo.js quad, flat and roof, the lean and far-detail
// modes, the ground darkening, and plushchunks.js DualBuilder and append), in the same lines as the C# port
// (TrackCheck --primitives, PrimitivesCheck.cs). Compare the two outputs with diff, from the repository root:
//   node unity/tools/plush/dump_primitives_js.mjs > prim_js.txt
//   dotnet run --no-build --project unity/tools/TrackCheck/TrackCheck.csproj -- --primitives > prim_cs.txt
//   diff prim_js.txt prim_cs.txt
//
// The game's modules are copied into a temporary folder with three.js from the vendored build, so nothing in the repo changes.
import { cp, mkdtemp, readFile, rm, writeFile } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
const repo = resolve(here, '..', '..', '..');
const gameJs = join(repo, 'wacky-town-rampage', 'www', 'js');
const vendoredThree = join(repo, 'wacky-town-rampage', 'www', 'lib', 'three.module.min.js');

const work = await mkdtemp(join(tmpdir(), 'wt-prim-'));
try {
  for (const file of ['plushgeo.js', 'plushchunks.js', 'fabric.js', 'util.js', 'cull.js']) {
    const source = await readFile(join(gameJs, file), 'utf8');
    await writeFile(join(work, file), source.replaceAll("from 'three'", "from './three.js'"));
  }
  await cp(vendoredThree, join(work, 'three.js'));
  await writeFile(join(work, 'package.json'), '{"type":"module"}\n');

  const { PlushBuilder, style, TRS } = await import(pathToFileURL(join(work, 'plushgeo.js')).href);
  const { FAB, PAT, SEAM } = await import(pathToFileURL(join(work, 'fabric.js')).href);
  const { DualBuilder } = await import(pathToFileURL(join(work, 'plushchunks.js')).href);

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

  // The styles, as the town makes them (town.js and fabric.js constants).
  const wall = style({ color: '#e8735a', fab: FAB.FELT, pat: PAT.BRICKS, pp: [1.1, 0.55, 0.2, 0], seam: SEAM.STITCHED });
  const roofS = style({ color: '#3d5a80', fab: FAB.FELT, pat: PAT.SHINGLES, pp: [0.9, 0.55, 0.22, 0], seam: SEAM.CREASE });
  const gableS = style({ color: '#fff1d6', fab: FAB.FELT, seam: SEAM.NONE });
  const ridgeS = style({ color: '#3d5a80', fab: FAB.KNIT, seam: SEAM.NONE });
  const pole = style({ color: '#3a3f55', fab: FAB.CORD, seam: SEAM.NONE });
  const yellow = style({ color: '#f2c14e', fab: FAB.FELT, seam: SEAM.STITCHED });
  const water = style({ color: '#4fa3d8', fab: FAB.SATIN, pat: PAT.WATER, seam: SEAM.NONE });
  const sign = style({ color: '#2a2d43', fab: FAB.FELT, pat: PAT.SIGN, pp: [3, 0, 0, 0], seam: SEAM.NONE });
  const bulb = style({ color: '#ffffff', fab: FAB.VINYL, pat: PAT.SIGNAL, pp: [0, 1, 0.25, 0], seam: SEAM.NONE });
  const asphalt = (pp) => style({ color: '#5e5b66', fab: FAB.CORD, pat: PAT.ROAD, pp, seam: SEAM.NONE, scale: 1.4 });

  function leanScene(b) {
    b.box({ w: 6, h: 4, d: 6, r: 0.35, puff: 0.2, seg: 6, style: wall, faces: { py: false }, m: TRS(3, 2, -4, 0.3) });
    b.box({ w: 0.5, h: 3, d: 4, r: 0.3, puff: 0.05, seg: 3, style: wall, m: TRS(0, 1.5, 0) });
    b.box({ w: 2, h: 0.4, d: 2, r: 0.1, puff: 0, seg: 2, style: yellow, bottom: true });
    b.box({ w: 2.5, h: 1, d: 1.5, r: 0.25, puff: 0.1, seg: 2, style: ridgeS, faces: { pz: sign }, m: TRS(-4, 0.5, 2, 0.7) });
    b.cyl({ r: 1.7, h: 2.4, rr: 0.4, n: 14, style: wall, cap: roofS, seamAround: true, m: TRS(1, 3, 2) });
    b.cyl({ r: 0.14, h: 6, rr: 0.05, n: 6, style: pole, capBottom: ridgeS, m: TRS(0, 3, 0) });
    b.cyl({ r: 0.9, h: 1.6, rr: 0.3, n: 12, style: water, seg: 0.5, m: TRS(-8, 0, 8) });
    b.sphere({ r: 5.6, sy: 0.55, w: 20, h: 7, topOnly: true, gores: 8, style: roofS, m: TRS(0, 20.2, 0) });
    b.sphere({ r: 0.7, w: 10, h: 7, style: yellow, m: TRS(0, 23.5, 0) });
    b.sphere({ r: 0.4, sx: 1.5, sy: 0.6, sz: 0.8, w: 7, h: 4, gores: 3, style: wall, m: TRS(5, 1, 5) });
  }

  function roofScene(b) {
    b.roof({ w: 6, d: 5, h: 2.6, t: 0.45, over: 0.55, style: wall, gable: gableS, ridge: ridgeS, m: TRS(10, 2, 3, 0.2) });
    b.roof({ w: 27, d: 5.4, h: 2.6, t: 0.4, over: 0.1, style: roofS, gable: gableS, ridge: false, m: TRS(0, 5, 0, Math.PI / 2) });
    b.roof({ w: 3.6, d: 3.6, h: 2, t: 0.35, over: 0.3, style: roofS, gable: style({ color: '#e84a5f' }), ridge: false, m: TRS(20, 4, 20) });
    b.roof({ w: 4, d: 4, h: 2.2, style: roofS });
  }

  function flatScene(b) {
    b.flat({ x0: 0, z0: 0, x1: 16, z1: 12, y: 0, seg: 16, along: 'x', flipAcross: true, style: asphalt([1, 0, 1, 0]) });
    b.flat({ x0: 20, z0: -6, x1: 26, z1: 30, y: 0.3, seg: 16, along: 'z', flipAcross: true, style: asphalt([0, 1, 1, 1]) });
    b.flat({ x0: -40, z0: 70, x1: 20, z1: 110, y: -1.5, seg: 15, st: 'world', style: water });
    b.flat({ x0: 30, z0: 40, x1: 58, z1: 52, y: 0.1, seg: 12, panel: false, style: wall, jit: (x, z) => 1 - 0.1 * ((Math.abs(x) + Math.abs(z)) % 1) });
    b.flat({ x0: -3, z0: -3, x1: 3, z1: 3, y: 0, seg: 2, style: wall });
    b.flat({ x0: 60, z0: 0, x1: 70, z1: 5, style: yellow });
  }

  function quadScene(b) {
    b.quad({ pts: [[6, 0.02, 0], [-6, 0.02, 0], [-6, 0.02, 20], [6, 0.02, 20]], st: [[0, 12], [0, 0], [20, 0], [20, 12]], panel: [20, 12], n: [0, 1, 0], style: asphalt([0, 0, 0, 0]) });
    b.quad({ pts: [[0, 0, 0], [1, 0, 0], [1, 1, 0], [0, 1, 0]], style: wall, m: TRS(3, 2, 1, 0.5) });
    b.quad({ pts: [[-0.5, -0.5, 0], [0.5, -0.5, 0], [0.5, 0.5, 0], [-0.5, 0.5, 0]], panel: [1, 1], n: [0, 0, 1], style: sign, m: TRS(0, 3, 0.4) });
    b.quad({ pts: [[0.58, -0.26, 0.26], [0.58, -0.26, -0.26], [0.58, 0.26, -0.26], [0.58, 0.26, 0.26]], n: [1, 0, 0], panel: [0.52, 0.52], style: bulb });
    b.quad({ pts: [[0, 0.2, 0], [1, 0.3, 0], [1, 0.3, 1], [0, 0.2, 1]], style: wall, st: [[0, 0], [1, 0], [1, 1], [0, 1]] });
  }

  function groundScene(b) {
    b.groundY = 0.25;
    b.cyl({ r: 0.18, h: 4.6, rr: 0.06, n: 8, style: pole, m: TRS(0, 0.25 + 2.3, 0) });
    b.box({ w: 1, h: 2.4, d: 1, r: 0.25, puff: 0.08, seg: 2, style: yellow, m: TRS(0, 0.25 + 5.4, 0) });
    b.flat({ x0: -3, z0: -3, x1: 3, z1: 3, y: 0, seg: 2, style: wall });
    b.flat({ x0: 4, z0: -3, x1: 8, z1: 3, y: 1.5, seg: 2, style: wall });
    b.quad({ pts: [[0, 0.2, 0], [1, 0.3, 0], [1, 0.3, 1], [0, 0.2, 1]], style: wall, m: TRS(0, 0, 0) });
  }

  const lean = new PlushBuilder(); lean.lean = true; leanScene(lean); scene('lean', lean);
  const leanFar = new PlushBuilder(); leanFar.lean = true; leanFar.far = true; leanScene(leanFar); scene('lean-far', leanFar);

  const roofsPlain = new PlushBuilder(); roofScene(roofsPlain); scene('roofs-plain', roofsPlain);
  const roofsLean = new PlushBuilder(); roofsLean.lean = true; roofScene(roofsLean); scene('roofs-lean', roofsLean);
  const roofsFar = new PlushBuilder(); roofsFar.lean = true; roofsFar.far = true; roofScene(roofsFar); scene('roofs-far', roofsFar);

  const flatsPlain = new PlushBuilder(); flatScene(flatsPlain); scene('flats-plain', flatsPlain);
  const flatsLean = new PlushBuilder(); flatsLean.lean = true; flatScene(flatsLean); scene('flats-lean', flatsLean);
  const flatsFar = new PlushBuilder(); flatsFar.lean = true; flatsFar.far = true; flatScene(flatsFar); scene('flats-far', flatsFar);

  const quads = new PlushBuilder(); quadScene(quads); scene('quads', quads);

  const ground = new PlushBuilder(); groundScene(ground); scene('ground', ground);

  const dual = new DualBuilder(0.25);
  dual.box({ w: 6, h: 4, d: 6, r: 0.35, puff: 0.2, seg: 6, style: wall, m: TRS(10, 2, 0) });
  dual.box({ w: 0.4, h: 0.3, d: 0.4, r: 0.1, style: yellow, m: TRS(0, 0.1, 10) });
  dual.cyl({ r: 0.25, h: 0.5, rr: 0.05, n: 8, style: pole, m: TRS(3, 0.5, 3) });
  dual.cyl({ r: 0.5, h: 2, rr: 0.2, n: 10, style: pole, m: TRS(-3, 0.5, 3) });
  dual.sphere({ r: 0.2, w: 6, h: 4, style: wall, m: TRS(0, 3, -6) });
  dual.sphere({ r: 1.5, w: 10, h: 6, style: wall, m: TRS(0, 3, -10) });
  dual.flat({ x0: -20, z0: -20, x1: 20, z1: 20, y: 0, seg: 12, style: asphalt([0, 0, 0, 0]) });
  dual.quad({ pts: [[0, 0, 0], [1, 0, 0], [1, 0, 1], [0, 0, 1]], style: sign, m: TRS(0, 2, 0) });
  dual.roof({ w: 6, d: 5, h: 2.6, style: roofS, gable: gableS, m: TRS(0, 4, 4) });
  scene('dual-lod0', dual.lod0);
  scene('dual-lod1', dual.lod1);

  const a1 = new PlushBuilder();
  a1.box({ w: 2, h: 1, d: 3, r: 0.3, puff: 0.1, seg: 2, style: wall, m: TRS(1, 1, 1) });
  const a2 = new PlushBuilder();
  a2.cyl({ r: 0.5, h: 1, rr: 0.1, n: 6, style: pole, m: TRS(-2, 0, 0) });
  a1.append(a2);
  scene('append', a1);
  out.push(`extent ${f(a1.halfExtent())}`);

  console.log(out.join('\n'));
} finally {
  await rm(work, { recursive: true, force: true });
}
