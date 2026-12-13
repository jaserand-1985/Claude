// For every loop on every stunt track, puts the car's wheels on the road (the chord between the two wheel contacts)
// and measures how far the road rises above the car's ground plane at the nose and tail. Prints one line per track:
// id, the worst rise in metres, and the distance along the track where it happens. The C# port prints the same
// numbers with TrackCheck --pose, so the two can be compared.
// Run from the repo root:  node unity/tools/drive/pose_check.mjs
import { readFile, writeFile, mkdtemp } from 'node:fs/promises';
import { fileURLToPath, pathToFileURL } from 'node:url';
import path from 'node:path';
import os from 'node:os';

const here = path.dirname(fileURLToPath(import.meta.url));
const repo = path.resolve(here, '..', '..', '..');
const jsDir = path.join(repo, 'wacky-town-rampage', 'www', 'js');

// The game's modules are ES modules, but the repo has no "type": "module", so each is loaded from a .mjs copy.
async function loadModule(name) {
  const dir = await mkdtemp(path.join(os.tmpdir(), 'wt-pose-'));
  const copy = path.join(dir, name.replace(/\.js$/, '.mjs'));
  await writeFile(copy, await readFile(path.join(jsDir, name), 'utf8'));
  return import(pathToFileURL(copy).href);
}

const { STUNT_TRACKS } = await loadModule('stunttracks.js');
const { buildTrack, frameAt, F_LOOP, DS } = await loadModule('trackgeo.js');

const HALF_BASE = 1.42;  // wheel contacts this far either side of the car's middle (sedan)
const HALF_LENGTH = 2.2; // nose and tail

const dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2];
const A = {}, B = {}, C = {}, D = {};

for (const [key, def] of Object.entries(STUNT_TRACKS)) {
  const tr = buildTrack(def, 15);
  let worst = -Infinity, at = -1;
  for (let i = 1; i < tr.n - 1; i++) {
    if (!(tr.fl[i] & F_LOOP)) continue;
    const s = i * DS;
    frameAt(tr, s, A);
    const N0 = [A.Nx, A.Ny, A.Nz];
    frameAt(tr, s + HALF_BASE, B);
    frameAt(tr, s - HALF_BASE, C);
    const M = [(B.x + C.x) / 2, (B.y + C.y) / 2, (B.z + C.z) / 2];
    let fx = B.x - C.x, fy = B.y - C.y, fz = B.z - C.z;
    const fl = Math.hypot(fx, fy, fz);
    fx /= fl; fy /= fl; fz /= fl;
    const F = [fx, fy, fz];
    const d = dot(N0, F);
    let ux = N0[0] - F[0] * d, uy = N0[1] - F[1] * d, uz = N0[2] - F[2] * d;
    const ul = Math.hypot(ux, uy, uz);
    ux /= ul; uy /= ul; uz /= ul;
    for (const sg of [-1, 1]) {
      frameAt(tr, s + sg * HALF_LENGTH, D);
      const h = (D.x - M[0]) * ux + (D.y - M[1]) * uy + (D.z - M[2]) * uz;
      if (h > worst) { worst = h; at = s; }
    }
  }
  if (worst === -Infinity) continue; // no loop on this track
  console.log([key, String(worst), String(at)].join('\t'));
}
