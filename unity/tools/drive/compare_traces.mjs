// Compares two driving traces line by line: the three.js run (drive_trace.mjs) and the C# run (TrackCheck --drive).
// Each numeric column may differ by TOL relative to its size (1 for numbers under 1); the flags must match exactly.
//
// Usage: node unity/tools/drive/compare_traces.mjs trace_js.tsv trace_cs.tsv
// Exit code 0 when every line agrees, 1 when any line does not.
import { readFile } from 'node:fs/promises';

const TOL = 1e-6;
const COLUMNS = ['x', 'y', 'z', 'vx', 'vy', 'vz', 's', 'd', 'alpha', 'grounded', 'fell', 'off',
  'speed', 'heading', 'yawRate', 'throttle', 'steer', 'dmg'];
const KEYS = 4; // scenario, track, car, step

const [fileA, fileB] = process.argv.slice(2);
if (!fileA || !fileB) {
  console.error('usage: node compare_traces.mjs trace_js.tsv trace_cs.tsv');
  process.exit(2);
}

const load = async (f) => (await readFile(f, 'utf8')).split('\n').filter((l) => l && !l.startsWith('#'));
const A = await load(fileA);
const B = await load(fileB);
if (A.length !== B.length) console.log(`line counts differ: ${A.length} against ${B.length}`);

const worst = Object.fromEntries(COLUMNS.map((c) => [c, { diff: 0, at: '' }]));
let compared = 0, beyond = 0, first = null;
const n = Math.min(A.length, B.length);
for (let i = 0; i < n; i++) {
  const p = A[i].split('\t'), q = B[i].split('\t');
  const keyA = p.slice(0, KEYS).join(' '), keyB = q.slice(0, KEYS).join(' ');
  if (keyA !== keyB) {
    console.log(`lines ${i + 1} are for different runs: "${keyA}" against "${keyB}"`);
    process.exit(1);
  }
  compared++;
  let off = false;
  const diffs = [];
  COLUMNS.forEach((name, j) => {
    const x = Number(p[KEYS + j]), y = Number(q[KEYS + j]);
    if (Number.isNaN(x) && Number.isNaN(y)) return;
    const d = Math.abs(x - y);
    if (!(d <= worst[name].diff)) worst[name] = { diff: d, at: keyA };
    const allowed = name === 'grounded' || name === 'fell' || name === 'off' ? 0 : TOL * Math.max(1, Math.abs(x));
    if (!(d <= allowed)) {
      off = true;
      diffs.push(`${name} ${p[KEYS + j]} against ${q[KEYS + j]}`);
    }
  });
  if (off) {
    beyond++;
    if (!first) first = { line: i + 1, key: keyA, diffs };
  }
}

console.log(`compared ${compared} lines, ${beyond} beyond tolerance`);
console.log('largest difference per column:');
for (const name of COLUMNS) console.log(`  ${name.padEnd(9)} ${worst[name].diff.toExponential(2)}  at ${worst[name].at}`);
if (first) {
  console.log(`first line beyond tolerance: line ${first.line} (${first.key})`);
  for (const d of first.diffs) console.log(`  ${d}`);
}
process.exit(beyond === 0 && A.length === B.length ? 0 : 1);
