// Compares the CSV from dump_pillars_js.mjs (three.js) with the one from PillarCheck (C#), row by row. Names, counts, thread
// colours and triangles must match exactly. Positions of the pillars and the cushion get small tolerances, because the track's
// frames carry the float32 noise that compare_chevrons.mjs allows for; the geometry of one reel, from fixed numbers, must match
// to 1e-9. Exit code 0 when every row agrees, 1 otherwise.
//
// Usage: node unity/tools/pillars/compare_pillars.mjs js.csv cs.csv
import { readFile } from 'node:fs/promises';

const [jsFile, csFile] = process.argv.slice(2);
if (!jsFile || !csFile) {
  console.error('usage: node compare_pillars.mjs js.csv cs.csv');
  process.exit(2);
}

const read = async (file) => (await readFile(file, 'utf8')).split('\n').filter((line) => line.length > 0).map((line) => line.split(','));
const a = await read(jsFile);
const b = await read(csFile);

// The tolerance for field f of a row of this kind: null means the field must match exactly.
const RULES = {
  palette: () => null,                                               // kind, track, side, rail, rail2, pipe, thread x5
  reel: (f) => (f === 2 || f === 3 || f === 4 ? 1e-3 : null),         // kind, ordinal, x, z, top, thread, vertices, triangles
  cushion: () => null,                                               // kind, vertices, triangles
  cv: (f) => (f <= 1 ? null : f <= 4 ? 2e-3 : f <= 7 ? 1e-5 : 1e-9), // kind, index, position x3, normal x3, colour x3
  ct: () => null,                                                    // kind, index, three vertex indices
  reelfixed: () => null,                                             // kind, reel, vertices, triangles
  rv: (f) => (f <= 2 ? null : 1e-9),                                  // kind, reel, vertex, position x3, normal x3, colour x3
  rt: () => null,                                                    // kind, reel, triangle, three vertex indices
};

const problems = [];
const largest = {};
const counts = {};
if (a.length !== b.length) problems.push(`row counts differ: ${a.length} from three.js, ${b.length} from C#`);

for (let r = 0; r < Math.min(a.length, b.length); r++) {
  const ra = a[r], rb = b[r], kind = ra[0];
  counts[kind] = (counts[kind] ?? 0) + 1;
  if (ra[0] !== rb[0] || ra.length !== rb.length) {
    problems.push(`row ${r + 1}: ${kind} (${ra.length} fields) against ${rb[0]} (${rb.length} fields)`);
    continue;
  }
  const rule = RULES[kind];
  if (!rule) {
    problems.push(`row ${r + 1}: unknown kind ${kind}`);
    continue;
  }
  for (let f = 1; f < ra.length; f++) {
    const tol = rule(f);
    if (tol === null) {
      if (ra[f] !== rb[f]) problems.push(`row ${r + 1} (${kind}) field ${f}: ${ra[f]} against ${rb[f]}`);
      continue;
    }
    const err = Math.abs(Number(ra[f]) - Number(rb[f]));
    const key = `${kind} field ${f}`;
    largest[key] = Math.max(largest[key] ?? 0, Number.isFinite(err) ? err : Infinity);
    if (!(err <= tol)) problems.push(`row ${r + 1} (${kind}) field ${f}: ${ra[f]} against ${rb[f]}, off by ${err}`);
  }
}

console.log('rows: ' + Object.entries(counts).map(([k, n]) => `${k} ${n}`).join(', '));
for (const [key, err] of Object.entries(largest).sort()) console.log(`  largest difference, ${key}: ${err.toExponential(2)}`);
if (problems.length > 0) {
  console.log(`${problems.length} differences:`);
  for (const p of problems.slice(0, 20)) console.log(`  ${p}`);
  process.exit(1);
}
console.log('all rows agree');
