// Compares the C# car geometry (unity/tools/TrackCheck, --car) with the three.js one (dump_car_js.mjs).
// Positions, normals, panel coordinates (aST, aPanel) and pattern parameters (aPat) must agree within 1e-5, colours within
// one 8-bit step, and the indices, fabric (aFab) and tint (aTint) exactly.
// Usage: node unity/tools/plush/compare_car.mjs <three.js json> <C# json>
// Exit code 0 when everything agrees, 1 when anything differs.
import { readFile } from 'node:fs/promises';

const [jsFile, csFile] = process.argv.slice(2);
if (!jsFile || !csFile) {
  console.error('usage: node compare_car.mjs <three.js json> <C# json>');
  process.exit(2);
}
const js = JSON.parse(await readFile(jsFile, 'utf8'));
const cs = JSON.parse(await readFile(csFile, 'utf8'));
let failed = false;

// the largest difference between two arrays of the same length
const maxDiff = (a, b) => a.reduce((m, x, i) => Math.max(m, Math.abs(x - b[i])), 0);
// how many entries differ by more than tol
const countDiff = (a, b, tol) => a.reduce((n, x, i) => n + (Math.abs(x - b[i]) > tol ? 1 : 0), 0);

for (const part of ['body', 'wheel']) {
  const a = js[part];
  const b = cs[part];
  const keys = ['pos', 'nrm', 'col', 'idx', 'st', 'pan', 'fab', 'pat'];
  const sameSizes = keys.every((k) => a[k].length === b[k].length) && (a.tint === null || a.tint.length === b.tint.length);
  const r = sameSizes
    ? {
        pos: maxDiff(a.pos, b.pos),
        nrm: maxDiff(a.nrm, b.nrm),
        st: maxDiff(a.st, b.st),
        pan: maxDiff(a.pan, b.pan),
        pat: maxDiff(a.pat, b.pat),
        col: countDiff(a.col, b.col, 1),   // more than one 8-bit step
        idx: countDiff(a.idx, b.idx, 0),
        fab: countDiff(a.fab, b.fab, 0),
        tint: a.tint === null ? 0 : countDiff(a.tint, b.tint, 0),
      }
    : null;
  const ok = r !== null && r.pos <= 1e-5 && r.nrm <= 1e-5 && r.st <= 1e-5 && r.pan <= 1e-5 && r.pat <= 1e-5
    && r.col === 0 && r.idx === 0 && r.fab === 0 && r.tint === 0;
  failed ||= !ok;
  console.log(
    `${part}: three.js ${a.pos.length / 3} vertices, ${a.idx.length / 3} triangles; C# ${b.pos.length / 3}, ${b.idx.length / 3}. ` +
    (r
      ? `max position error ${r.pos.toExponential(2)}, max normal error ${r.nrm.toExponential(2)}, ` +
        `panel coordinates ${r.st.toExponential(2)} and ${r.pan.toExponential(2)}, pattern parameters ${r.pat.toExponential(2)}; ` +
        `colours more than one step off ${r.col}, indices different ${r.idx}, fabric different ${r.fab}, tint different ${r.tint}`
      : 'the arrays have different lengths') +
    `: ${ok ? 'ok' : 'DIFFERENT'}`,
  );
}
process.exitCode = failed ? 1 : 0;
