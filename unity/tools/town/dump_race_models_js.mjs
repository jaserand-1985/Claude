// Prints the town race's marks as models (modes.js buildGate, buildBalloon and buildArrow), in the same lines as the C# port (TrackCheck --race-models,
// RaceModelsCheck.cs and Plush/RaceModels.cs), so that the two can be compared with diff, from the repository root:
//   node unity/tools/town/dump_race_models_js.mjs > /tmp/species/race_models_js.txt
//   dotnet run --no-build --project unity/tools/TrackCheck/TrackCheck.csproj -- --race-models > /tmp/species/race_models_cs.txt
//   diff /tmp/species/race_models_js.txt /tmp/species/race_models_cs.txt
// The pointer is last: its bevelled extrusion (three.js ExtrudeGeometry) is checked vertex by vertex, as the other models are.
// The modules are copied into a temporary folder with three.js from the vendored build, so nothing in the repo changes.
import { mkdtemp, readdir, readFile, rm, writeFile } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
const repo = resolve(here, '..', '..', '..');
const gameJs = join(repo, 'wacky-town-rampage', 'www', 'js');
const vendoredThree = join(repo, 'wacky-town-rampage', 'www', 'lib', 'three.module.min.js');

const work = await mkdtemp(join(tmpdir(), 'wt-race-models-'));
try {
  // every module of the game but the two that touch the page when they load
  for (const file of await readdir(gameJs)) {
    if (!file.endsWith('.js') || file === 'main.js' || file === 'render.js') continue;
    const source = (await readFile(join(gameJs, file), 'utf8')).replaceAll("from 'three'", "from './three.js'");
    await writeFile(join(work, file), source);
  }
  await writeFile(join(work, 'three.js'), await readFile(vendoredThree, 'utf8'));
  await writeFile(join(work, 'package.json'), '{"type":"module"}\n');
  const { buildGate, buildBalloon, buildArrow, buildButton, WorldMarks } = await import(pathToFileURL(join(work, 'modes.js')).href);
  const THREE = await import(pathToFileURL(join(work, 'three.js')).href);
  const { PlushBuilder } = await import(pathToFileURL(join(work, 'plushgeo.js')).href);

  // buildGate and buildBalloon make their own builder and return its geometry, which holds the vertices as 32-bit floats. The builder is
  // kept instead, so that its arrays are read in doubles as the prop models' dump reads them.
  let last = null;
  const build = PlushBuilder.prototype.build;
  PlushBuilder.prototype.build = function (...args) {
    last = this;
    return build.apply(this, args);
  };

  const out = [];
  // Numbers under half a micro-unit are written as zero, on both sides (as in dump_prop_models_js.mjs).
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

  buildGate('CHECKPOINT');
  scene('checkpoint', last);
  buildGate('FINISH', true);
  scene('finish', last);
  buildGate('START', true);
  scene('start', last);
  buildBalloon();
  scene('balloon', last);
  buildArrow();
  scene('arrow', last);
  buildButton();
  scene('button', last);

  // WorldMarks.setButtons: the places the joyride draws its golden buttons at (the buttons not yet found), at three times. The marks' object
  // is a stand-in with the three fields setButtons uses, so the method itself is what runs.
  const placed = [];
  const marks = {
    buttons: { count: 0, instanceMatrix: {}, setMatrixAt(i, m) { placed[i] = m.elements.slice(); } },
    _v: new THREE.Vector3(), _e: new THREE.Euler(), _q: new THREE.Quaternion(), _m: new THREE.Matrix4(), _s: new THREE.Vector3(1, 1, 1),
  };
  const list = [{ x: 3.5, y: 1.2, z: -40.25, got: false }, { x: -12, y: 0.5, z: 18, got: true }, { x: 60.75, y: 4.4, z: 9.5, got: false }, { x: 0, y: 2, z: 0, got: false }];
  for (const t of [0, 1.5, 7.25]) {
    placed.length = 0;
    WorldMarks.prototype.setButtons.call(marks, list, t);
    out.push(`buttons ${t} count ${marks.buttons.count}`);
    placed.forEach((e, i) => out.push(`button ${t} ${i} ${e.map(f).join(' ')}`));
  }

  console.log(out.join('\n'));
} finally {
  await rm(work, { recursive: true, force: true });
}
