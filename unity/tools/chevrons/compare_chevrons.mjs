// Compares the chevrons from dump_chevrons_js.mjs (three.js) with TrackCheck --chevrons (C#). Each file lists the triangles of
// each chevron, 20 per chevron. Two triangulations of the same quads can split them differently, so each chevron is compared
// by its distinct corner points, matched one to one within the tolerance, and by its total area.
//
// The tolerance is 0.1 mm. The three.js frames are partly float32, so a few points on the thread, twin and gatekeep tracks
// differ by up to about 0.06 mm. That is the same float32 noise the driving parity check reports.
//
// Usage:  node unity/tools/chevrons/compare_chevrons.mjs js.csv cs.csv
import { readFile } from 'node:fs/promises';

const POINT_TOL = 1e-4; // metres
const AREA_TOL = 1e-4;  // square metres

const [jsFile, csFile] = process.argv.slice(2);
if (!jsFile || !csFile) {
  console.error('usage: node compare_chevrons.mjs js.csv cs.csv');
  process.exit(2);
}

function dist(p, q) {
  return Math.hypot(p[0] - q[0], p[1] - q[1], p[2] - q[2]);
}

async function load(file) {
  const lines = (await readFile(file, 'utf8')).trim().split('\n').slice(1);
  const chevrons = new Map(); // "kind#ordinal" -> triangles, each [[x, y, z], [x, y, z], [x, y, z]]
  for (const line of lines) {
    const f = line.split(',');
    const key = `${f[0]}#${f[1]}`;
    const tri = [[+f[2], +f[3], +f[4]], [+f[5], +f[6], +f[7]], [+f[8], +f[9], +f[10]]];
    if (!chevrons.has(key)) chevrons.set(key, []);
    chevrons.get(key).push(tri);
  }
  return chevrons;
}

// the distinct corner points of a chevron, merging any two within the tolerance
function distinctPoints(tris) {
  const pts = [];
  for (const tri of tris) {
    for (const p of tri) {
      if (!pts.some((q) => dist(q, p) < POINT_TOL)) pts.push(p);
    }
  }
  return pts;
}

// the two point lists match when each point of one has a distinct partner in the other within the tolerance
function samePoints(a, b) {
  if (a.length !== b.length) return { ok: false, worst: Infinity };
  const used = new Array(b.length).fill(false);
  let worst = 0;
  for (const p of a) {
    let best = -1, bestD = Infinity;
    b.forEach((q, j) => {
      if (used[j]) return;
      const d = dist(p, q);
      if (d < bestD) { bestD = d; best = j; }
    });
    if (best < 0 || bestD > POINT_TOL) return { ok: false, worst: bestD };
    used[best] = true;
    worst = Math.max(worst, bestD);
  }
  return { ok: true, worst };
}

function area(tris) {
  let sum = 0;
  for (const [a, b, c] of tris) {
    const u = [b[0] - a[0], b[1] - a[1], b[2] - a[2]];
    const w = [c[0] - a[0], c[1] - a[1], c[2] - a[2]];
    const x = u[1] * w[2] - u[2] * w[1];
    const y = u[2] * w[0] - u[0] * w[2];
    const z = u[0] * w[1] - u[1] * w[0];
    sum += 0.5 * Math.hypot(x, y, z);
  }
  return sum;
}

const js = await load(jsFile);
const cs = await load(csFile);
const keys = [...new Set([...js.keys(), ...cs.keys()])].sort();
let bad = 0, worstPoint = 0, worstArea = 0;
for (const key of keys) {
  const a = js.get(key), b = cs.get(key);
  if (!a || !b) {
    bad++;
    if (bad <= 10) console.log(`${key}: only in ${a ? 'three.js' : 'C#'}`);
    continue;
  }
  const points = samePoints(distinctPoints(a), distinctPoints(b));
  const areaDiff = Math.abs(area(a) - area(b));
  worstArea = Math.max(worstArea, areaDiff);
  if (points.ok) worstPoint = Math.max(worstPoint, points.worst);
  if (!points.ok || areaDiff > AREA_TOL) {
    bad++;
    if (bad <= 10) console.log(`${key}: points ${distinctPoints(a).length}/${distinctPoints(b).length}, worst ${points.worst}, area difference ${areaDiff}`);
  }
}
if (bad === 0) {
  console.log(`ok: ${keys.length} chevrons match (largest point error ${worstPoint.toExponential(2)} m, largest area error ${worstArea.toExponential(2)} m2)`);
} else {
  console.log(`${bad} of ${keys.length} chevrons differ`);
  process.exitCode = 1;
}
