// Compares the C# car geometry (unity/tools/TrackCheck, --car) with the three.js one (dump_car_js.mjs).
// Positions and normals must agree within 1e-5, colours within one 8-bit step, and the indices exactly.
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

for (const part of ['body', 'wheel']) {
  const a = js[part];
  const b = cs[part];
  const sameSizes = ['pos', 'nrm', 'col', 'idx'].every((k) => a[k].length === b[k].length);
  let maxPos = 0;
  let maxNrm = 0;
  let colourOff = 0;
  let indexOff = 0;
  if (sameSizes) {
    for (let i = 0; i < a.pos.length; i++) maxPos = Math.max(maxPos, Math.abs(a.pos[i] - b.pos[i]));
    for (let i = 0; i < a.nrm.length; i++) maxNrm = Math.max(maxNrm, Math.abs(a.nrm[i] - b.nrm[i]));
    for (let i = 0; i < a.col.length; i++) if (Math.abs(a.col[i] - b.col[i]) > 1) colourOff++;
    for (let i = 0; i < a.idx.length; i++) if (a.idx[i] !== b.idx[i]) indexOff++;
  }
  const ok = sameSizes && maxPos <= 1e-5 && maxNrm <= 1e-5 && colourOff === 0 && indexOff === 0;
  failed ||= !ok;
  console.log(
    `${part}: three.js ${a.pos.length / 3} vertices, ${a.idx.length / 3} triangles; C# ${b.pos.length / 3}, ${b.idx.length / 3}. ` +
    (sameSizes
      ? `max position error ${maxPos.toExponential(2)}, max normal error ${maxNrm.toExponential(2)}, ` +
        `colours more than one step off ${colourOff}, indices different ${indexOff}`
      : 'the arrays have different lengths') +
    `: ${ok ? 'ok' : 'DIFFERENT'}`,
  );
}
process.exitCode = failed ? 1 : 0;
