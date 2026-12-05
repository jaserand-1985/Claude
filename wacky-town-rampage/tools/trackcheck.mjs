// Checks a stunt track's layout outside the browser: length, height, places where the road would run
// into itself, how fast a car may go over each crest before it takes off, how fast it must enter each
// loop, and where cars land after each gap at a range of speeds. Writes a JSON dump for plotting.
//   node tools/trackcheck.mjs [trackId] [out.json]
import { buildTrack, frameAt, locate, F_SURF, F_GAP, F_LOOP, DS } from '../www/js/trackgeo.js';
import { STUNT_TRACKS } from '../www/js/stunttracks.js';
import { writeFileSync } from 'node:fs';

const G = 15;
const id = process.argv[2] || Object.keys(STUNT_TRACKS)[0];
const tr = buildTrack(STUNT_TRACKS[id], G);
const n = tr.n, P = tr.P;
let lo = [1e9, 1e9, 1e9], hi = [-1e9, -1e9, -1e9];
for (let i = 0; i < n; i++) for (let k = 0; k < 3; k++) { lo[k] = Math.min(lo[k], P[i * 3 + k]); hi[k] = Math.max(hi[k], P[i * 3 + k]); }
console.log(`${tr.name}: ${tr.len.toFixed(0)} m, ${n} samples, finish at ${tr.finish.toFixed(0)}, checkpoints at ${tr.cps.map((s) => s.toFixed(0)).join(', ')}`);
console.log(`x ${lo[0].toFixed(0)}..${hi[0].toFixed(0)}  y ${lo[1].toFixed(1)}..${hi[1].toFixed(1)}  z ${lo[2].toFixed(0)}..${hi[2].toFixed(0)}  centre ${((lo[0] + hi[0]) / 2).toFixed(0)}, ${((lo[2] + hi[2]) / 2).toFixed(0)}`);

// the road running into itself: samples far apart along the road but close in space
let clashes = 0;
for (let i = 0; i < n; i += 2) for (let j = i + 40; j < n; j += 2) {
  if (!(tr.fl[i] & F_SURF) || !(tr.fl[j] & F_SURF)) continue;
  const dx = P[i * 3] - P[j * 3], dy = P[i * 3 + 1] - P[j * 3 + 1], dz = P[i * 3 + 2] - P[j * 3 + 2];
  const hd = Math.hypot(dx, dz), need = tr.hw[i] + tr.hw[j] + 1.5;
  if (hd < need && Math.abs(dy) < 7 && !((tr.fl[i] & F_LOOP) && (tr.fl[j] & F_LOOP))) {
    if (clashes++ < 12) console.log(`  CLASH s=${i} and s=${j}: ${hd.toFixed(1)} m apart, ${dy.toFixed(1)} m up/down`);
  }
}
console.log(clashes ? `${clashes} clashes` : 'no clashes');

// crests: the speed at which a car leaves the road (normal force reaches zero)
const crests = [];
for (let i = 1; i < n - 1; i++) {
  if (!(tr.fl[i] & F_SURF) || tr.kn[i] >= -1e-4) continue;
  const ny = tr.N[i * 3 + 1];
  if (ny <= 0) continue;
  const v = Math.sqrt((G * ny) / -tr.kn[i]);
  if (v < 70 && (!crests.length || i - crests[crests.length - 1].i > 15 || v < crests[crests.length - 1].v)) {
    if (crests.length && i - crests[crests.length - 1].i <= 15) crests[crests.length - 1] = { i, v }; else crests.push({ i, v });
  }
}
console.log('crests (takes off above):', crests.map((c) => `s=${c.i} ${c.v.toFixed(0)} m/s`).join(', ') || 'none under 70 m/s');

// loops: the slowest entry that keeps the wheels on the road all the way round
for (let i = 0; i < n; i++) {
  if (!(tr.fl[i] & F_LOOP) || (i > 0 && tr.fl[i - 1] & F_LOOP)) continue;
  let j = i; while (j < n && tr.fl[j] & F_LOOP) j++;
  const y0 = P[i * 3 + 1];
  let top = -1e9; for (let k = i; k < j; k++) top = Math.max(top, P[k * 3 + 1]);
  let need = 0;
  for (let k = i; k < j; k++) {
    // v^2 kn + g Ny >= 0 with v^2 = v0^2 - 2 g (y - y0)
    const dy = P[k * 3 + 1] - y0, kn = tr.kn[k], ny = tr.N[k * 3 + 1];
    if (kn <= 1e-5) { if (ny < 0) need = Infinity; continue; }
    const v2 = (-G * ny) / kn + 2 * G * dy;
    need = Math.max(need, v2);
  }
  let minR = 1e9; for (let k = i; k < j; k++) if (tr.kn[k] > 0) minR = Math.min(minR, 1 / tr.kn[k]);
  console.log(`loop s=${i}..${j}: ${(top - y0).toFixed(1)} m tall, tightest radius ${minR.toFixed(1)} m, enter at ${Math.sqrt(need).toFixed(1)} m/s or more (${(Math.sqrt(need) * 2.237).toFixed(0)} mph)`);
  i = j;
}

// gaps: fly from the lip at a range of speeds and see where each lands
const o = {};
for (let i = 1; i < n; i++) {
  if (!(tr.fl[i] & F_GAP) || tr.fl[i - 1] & F_GAP) continue;
  const lip = i - 1;
  let j = i; while (j < n && tr.fl[j] & F_GAP) j++;
  const out = [];
  for (const v of [25, 30, 35, 40, 45, 50, 60, 70, 80]) {
    frameAt(tr, lip, o);
    let x = o.x, y = o.y, z = o.z, vx = o.Tx * v, vy = o.Ty * v, vz = o.Tz * v, hint = lip, prevH = 0, res = null;
    for (let t = 0; t < 8; t += 1 / 120) {
      vy -= G / 120; x += vx / 120; y += vy / 120; z += vz / 120;
      locate(tr, x, y, z, hint, 20, 60, o);
      if (o.s < 0) continue;
      hint = o.s;
      if (o.s < j) { prevH = o.h; continue; } // over the gap (its "surface" is the design flight path)
      if (o.h <= 0 && Math.abs(o.d) < o.hw) {
        if (prevH < -0.3 || o.h < -2) { res = `falls short (${(-o.h).toFixed(1)} m low at the far side)`; break; }
        const vn = -(vx * o.Nx + vy * o.Ny + vz * o.Nz);
        res = `lands ${(o.s - j).toFixed(0)} m past the gap after ${t.toFixed(2)} s, hits at ${vn.toFixed(1)} m/s`;
        break;
      }
      prevH = o.h;
      if (y < 0) { res = 'hits the ground'; break; }
    }
    out.push(`  ${v} m/s: ${res || 'still flying'}`);
  }
  console.log(`gap s=${i}..${j} (${j - i} m):\n${out.join('\n')}`);
  i = j;
}

if (process.argv[3]) {
  const dump = { name: tr.name, n, P: Array.from(P, (v) => +v.toFixed(2)), hw: Array.from(tr.hw), fl: Array.from(tr.fl), cps: tr.cps, finish: tr.finish, N: Array.from(tr.N, (v) => +v.toFixed(3)), B: Array.from(tr.B, (v) => +v.toFixed(3)) };
  writeFileSync(process.argv[3], JSON.stringify(dump));
}
