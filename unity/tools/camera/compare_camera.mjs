// Compares the stunt-track camera from CameraCheck.cs (C#) with the one camera.js gives (dump_camera_js.mjs), frame by frame.
// Exit code 0 when every column of every frame is within its tolerance, 1 when anything is not.
//
// Usage:  node unity/tools/camera/compare_camera.mjs /tmp/camera_js.csv /tmp/camera_cs.csv
import { readFile } from 'node:fs/promises';

const [jsFile, csFile] = process.argv.slice(2);
if (!jsFile || !csFile) {
  console.error('usage: compare_camera.mjs js.csv cs.csv');
  process.exit(2);
}

// metres for positions and look targets, unit length for the up, degrees for the field of view
const columns = [
  ['px', 1, 1e-3], ['py', 2, 1e-3], ['pz', 3, 1e-3],
  ['ux', 4, 1e-6], ['uy', 5, 1e-6], ['uz', 6, 1e-6],
  ['lx', 7, 1e-3], ['ly', 8, 1e-3], ['lz', 9, 1e-3],
  ['fov', 10, 1e-4],
];

const parse = (text) => text.trim().split('\n').slice(1).map((line) => line.split(',').map(Number));
const a = parse(await readFile(jsFile, 'utf8'));
const b = parse(await readFile(csFile, 'utf8'));

let failed = false;
if (a.length !== b.length) {
  console.log(`frame counts differ: three.js ${a.length}, C# ${b.length}`);
  failed = true;
}

for (const [name, col, tol] of columns) {
  let worst = 0, worstAt = -1, bad = 0;
  for (let i = 0; i < Math.min(a.length, b.length); i++) {
    const err = Math.abs(a[i][col] - b[i][col]);
    if (!(err <= tol)) bad++; // NaN counts as bad
    if (!(err <= worst)) { worst = err; worstAt = i; }
  }
  if (bad > 0) failed = true;
  console.log(`${name.padEnd(4)} max error ${worst.toExponential(2)} (frame ${worstAt}), tolerance ${tol}, frames out of tolerance ${bad}`);
}

console.log(failed ? 'MISMATCH' : `ok: ${a.length} frames match`);
process.exit(failed ? 1 : 0);
