// Compares two town contact-shadow maps written as raw bytes, one from dump_ao_js.mjs and one from TrackCheck --town-ao: the
// largest and mean difference in levels, how many texels differ by more than two levels, and the first of those.
// The browser shadows snap their edges to whole texels, which the C# port does not copy, so the pass mark is a mean difference
// of at most one level, with under 5% of texels more than two levels apart.
// Usage: node compare_ao.mjs <three.js raw> <C# raw>. The exit code is 0 when the map passes that mark.
import { readFile } from 'node:fs/promises';

const [jsFile, csFile] = process.argv.slice(2);
if (!jsFile || !csFile) {
  console.error('usage: node compare_ao.mjs <three.js raw> <C# raw>');
  process.exit(2);
}
const a = await readFile(jsFile);
const b = await readFile(csFile);
if (a.length !== b.length) {
  console.log(`different sizes: ${a.length} and ${b.length} bytes`);
  process.exit(1);
}
const size = Math.round(Math.sqrt(a.length));
let max = 0;
let sum = 0;
let over = 0;
let first = -1;
const histogram = new Map();
for (let i = 0; i < a.length; i++) {
  const d = Math.abs(a[i] - b[i]);
  sum += d;
  if (d > max) max = d;
  if (d > 2) {
    over++;
    if (first < 0) first = i;
  }
  histogram.set(d, (histogram.get(d) ?? 0) + 1);
}
console.log(`texels ${a.length} (${size} x ${size}); largest difference ${max} levels; mean ${(sum / a.length).toFixed(4)} levels; over 2 levels: ${over}`);
if (first >= 0) {
  console.log(`first texel over 2 levels: column ${first % size}, row ${Math.floor(first / size)}: three.js ${a[first]}, C# ${b[first]}`);
}
console.log('differences (levels:texels): ' + [...histogram.keys()].sort((x, y) => x - y).map((k) => `${k}:${histogram.get(k)}`).join(' '));
process.exit(sum / a.length <= 1 && over / a.length < 0.05 ? 0 : 1);
