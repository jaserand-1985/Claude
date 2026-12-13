// Compares two traffic dumps (dump_traffic_js.mjs and TrackCheck --town-traffic) line by line: words must match exactly, numbers
// to within 1e-6. Prints the first mismatches and the largest numeric difference. Exits 1 if anything differs.
//   node unity/tools/town/compare_traffic.mjs /tmp/traffic_js.txt /tmp/traffic_cs.txt
import { readFile } from 'node:fs/promises';

const TOL = 1e-6;
const [pathA, pathB] = process.argv.slice(2);
if (!pathA || !pathB) {
  console.error('usage: compare_traffic.mjs <js dump> <cs dump>');
  process.exit(2);
}
const linesA = (await readFile(pathA, 'utf8')).split('\n').filter(Boolean);
const linesB = (await readFile(pathB, 'utf8')).split('\n').filter(Boolean);
const n = Math.min(linesA.length, linesB.length);
let mismatches = 0, shown = 0, worst = 0;
if (linesA.length !== linesB.length) console.log(`line counts differ: ${linesA.length} and ${linesB.length}`);
for (let i = 0; i < n; i++) {
  const ta = linesA[i].split(' '), tb = linesB[i].split(' ');
  let bad = ta.length !== tb.length;
  for (let k = 0; !bad && k < ta.length; k++) {
    if (ta[k] === tb[k]) continue;
    const x = Number(ta[k]), y = Number(tb[k]);
    if (!Number.isFinite(x) || !Number.isFinite(y)) { bad = true; break; }
    const d = Math.abs(x - y);
    worst = Math.max(worst, d);
    if (d > TOL) bad = true;
  }
  if (!bad) continue;
  mismatches++;
  if (shown++ < 10) console.log(`line ${i + 1} differs:\n  js: ${linesA[i]}\n  cs: ${linesB[i]}`);
}
console.log(`${n} lines compared, ${mismatches} differ, largest numeric difference ${worst.toExponential(2)}`);
process.exitCode = mismatches > 0 || linesA.length !== linesB.length ? 1 : 0;
