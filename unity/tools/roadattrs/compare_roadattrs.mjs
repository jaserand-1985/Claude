// Compares two outputs of the road attribute checks line by line: the same lines, the same track ids and vertex counts, and
// every number within a small tolerance. The JS build keeps positions and panel values in 32-bit floats and the C# check
// keeps them in 64-bit, so the numbers may differ in the last digits; anything larger than that is reported.
//
// Usage: node unity/tools/roadattrs/compare_roadattrs.mjs js.txt cs.txt
import { readFile } from 'node:fs/promises';

const [a, b] = process.argv.slice(2);
if (!a || !b) {
  console.error('usage: node compare_roadattrs.mjs js.txt cs.txt');
  process.exit(2);
}
const la = (await readFile(a, 'utf8')).trim().split('\n');
const lb = (await readFile(b, 'utf8')).trim().split('\n');
if (la.length !== lb.length) {
  console.log(`line counts differ: ${la.length} against ${lb.length}`);
  process.exit(1);
}

let values = 0, bad = 0, worst = { diff: 0, line: 0, field: 0 };
for (let i = 0; i < la.length; i++) {
  const ta = la[i].trim().split(/\s+/), tb = lb[i].trim().split(/\s+/);
  if (ta.length !== tb.length) {
    bad++;
    if (bad <= 10) console.log(`line ${i + 1}: ${ta.length} fields against ${tb.length}`);
    continue;
  }
  for (let k = 0; k < ta.length; k++) {
    const x = Number(ta[k]), y = Number(tb[k]);
    if (Number.isNaN(x) || Number.isNaN(y)) {
      if (ta[k] !== tb[k]) {
        bad++;
        if (bad <= 10) console.log(`line ${i + 1} field ${k + 1}: "${ta[k]}" against "${tb[k]}"`);
      }
      continue;
    }
    values++;
    const diff = Math.abs(x - y), tol = 1e-6 * Math.max(1, Math.abs(x), Math.abs(y));
    if (diff > worst.diff) worst = { diff, line: i + 1, field: k + 1 };
    if (diff > tol) {
      bad++;
      if (bad <= 10) console.log(`line ${i + 1} field ${k + 1}: ${x} against ${y}`);
    }
  }
}
console.log(`${la.length} lines, ${values} numbers: ${bad} differ beyond tolerance; largest difference ${worst.diff} at line ${worst.line} field ${worst.field}`);
process.exit(bad === 0 ? 0 : 1);
