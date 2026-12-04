// Checks look.json against the plan's color and budget rules and lists color pairs to avoid.
// Usage: node docs/wacky-town-graphics/reference/check_look.mjs [path/to/look.json]
// Exit code 1 if a hard rule fails (bad hex, a color outside its luminance band, a streamer that would
// vanish into its car, inconsistent tiers or device settings).
import { readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { dirname, join } from 'node:path';

const here = dirname(fileURLToPath(import.meta.url));
const look = JSON.parse(readFileSync(process.argv[2] || join(here, 'look.json'), 'utf8'));
const errors = [], warnings = [], info = [];

// ---- color math (sRGB, D65)
const HEX = /^#[0-9a-f]{6}$/i;
const lin = (c) => (c <= 0.04045 ? c / 12.92 : ((c + 0.055) / 1.055) ** 2.4);
const rgb = (h) => [1, 3, 5].map((i) => parseInt(h.slice(i, i + 2), 16) / 255);
const luminance = (h) => { const [r, g, b] = rgb(h).map(lin); return 0.2126 * r + 0.7152 * g + 0.0722 * b; };
function lab(h) {
  const [r, g, b] = rgb(h).map(lin);
  const X = (0.4124 * r + 0.3576 * g + 0.1805 * b) / 0.95047;
  const Y = 0.2126 * r + 0.7152 * g + 0.0722 * b;
  const Z = (0.0193 * r + 0.1192 * g + 0.9505 * b) / 1.08883;
  const f = (t) => (t > 216 / 24389 ? Math.cbrt(t) : (24389 / 27 * t + 16) / 116);
  return [116 * f(Y) - 16, 500 * (f(X) - f(Y)), 200 * (f(Y) - f(Z))];
}
const deltaE = (a, b) => { const p = lab(a), q = lab(b); return Math.hypot(p[0] - q[0], p[1] - q[1], p[2] - q[2]); };
const fmt = (x) => x.toFixed(3);

// ---- 1. every string that looks like a color must be a 6-digit hex
(function walk(v, path) {
  if (typeof v === 'string' && v.startsWith('#') && !HEX.test(v)) errors.push(`${path}: "${v}" is not a 6-digit hex color`);
  else if (Array.isArray(v)) v.forEach((x, i) => walk(x, `${path}[${i}]`));
  else if (v && typeof v === 'object') for (const [k, x] of Object.entries(v)) walk(x, path ? `${path}.${k}` : k);
})(look, '');

// ---- 2. luminance bands
const bands = look.rules.luminanceBands;
const inBand = (h, [lo, hi]) => { const L = luminance(h); return L >= lo && L <= hi; };
function checkBand(list, band, label) {
  for (const h of list) if (!inBand(h, band)) errors.push(`${label} ${h}: luminance ${fmt(luminance(h))} outside [${band.join(', ')}]`);
}
for (const [name, d] of Object.entries(look.districts)) {
  if (d.walls && !d.bandExempt) checkBand(d.walls, bands.wall, `districts.${name} wall`);
  if (d.roofs) checkBand(d.roofs, bands.roof, `districts.${name} roof`);
  if (d.sidewalk) checkBand([d.sidewalk], bands.sidewalk, `districts.${name} sidewalk`);
}
checkBand([look.road.base], bands.road, 'road base');
for (const [name, c] of Object.entries(look.cars)) checkBand(c.colors, bands.carBody, `cars.${name} body`);

// ---- 3. pitched roofs must be darker than the walls under them: list pairs to avoid
const roofAvoid = [];
for (const name of ['cottonHollow', 'buttonSquare']) {
  const d = look.districts[name];
  for (const w of d.walls) for (const r of d.roofs) if (luminance(r) >= luminance(w)) roofAvoid.push([name, w, r]);
}

// ---- 4. townsfolk: fur against outfit colors
const furAvoid = {};
const minFur = look.rules.furOutfitMinDeltaE;
for (const [sp, s] of Object.entries(look.townsfolk.species)) {
  const furs = [s.fur, s.face].filter(Boolean);
  for (const o of look.townsfolk.outfitColors) {
    const dE = Math.min(...furs.map((f) => deltaE(f, o)));
    if (dE < minFur) (furAvoid[sp] ||= []).push(`${o} (${dE.toFixed(1)})`);
  }
}
// every species must keep at least 6 usable outfit colors
for (const sp of Object.keys(look.townsfolk.species)) {
  const usable = look.townsfolk.outfitColors.length - (furAvoid[sp] || []).length;
  if (usable < 6) errors.push(`townsfolk.${sp}: only ${usable} outfit colors differ enough from the fur`);
}

// ---- 5. car bodies against the road (warning only: piping, lights and the streamer also separate them)
for (const [name, c] of Object.entries(look.cars)) for (const h of c.colors) {
  const dE = deltaE(h, look.road.base);
  if (dE < look.rules.carRoadMinDeltaE) warnings.push(`cars.${name} ${h} is close to the road (deltaE ${dE.toFixed(1)}): keep its piping cream and its lights bright`);
}

// ---- 5b. streamers: the best of the streamer colors must stand out from every body color of its car
let weakest = null;
for (const [name, c] of Object.entries(look.cars)) {
  if (!c.streamer) continue;
  for (const h of c.colors) {
    const best = Math.max(...look.rules.streamerColors.map((s) => deltaE(h, s)));
    if (best < look.rules.streamerMinDeltaE) errors.push(`cars.${name} ${h}: no streamer color differs enough (best deltaE ${best.toFixed(1)})`);
    if (!weakest || best < weakest[2]) weakest = [name, h, best];
  }
}
if (weakest) info.push(`streamers: weakest contrast is ${weakest[0]} ${weakest[1]} at deltaE ${weakest[2].toFixed(1)} (minimum ${look.rules.streamerMinDeltaE})`);

// ---- 6. light rigs: report sun elevation
for (const [name, r] of Object.entries(look.lightRigs)) {
  const [x, y, z] = r.sun.direction, n = Math.hypot(x, y, z);
  info.push(`${name}: sun elevation ${(Math.asin(y / n) * 180 / Math.PI).toFixed(1)} degrees, exposure ${r.exposure}`);
}

// ---- 7. tiers must step down from High to Low
const T = look.tiers, order = ['high', 'medium', 'low'];
for (const key of ['drawCalls', 'triangles', 'gpuMB']) {
  for (let i = 1; i < order.length; i++) if (T[order[i]].budgets[key] > T[order[i - 1]].budgets[key]) errors.push(`tiers.${order[i]}.budgets.${key} is larger than ${order[i - 1]}'s`);
}
for (const key of ['townsfolk', 'traffic', 'lod0Radius', 'far']) {
  for (let i = 1; i < order.length; i++) if (T[order[i]][key] > T[order[i - 1]][key]) errors.push(`tiers.${order[i]}.${key} is larger than ${order[i - 1]}'s`);
}

// ---- 7b. the owner's phone: its tier exists and the long-run pixel ratio floor fits that tier
const own = look.devices && look.devices.ownerPhone;
if (own) {
  const t = look.tiers[own.tier], run = look.devices.longRun;
  if (!t) errors.push(`devices.ownerPhone.tier "${own.tier}" is not a tier`);
  else if (run.minAvgPixelRatio < t.dpr[0] || run.minAvgPixelRatio > t.dpr[1]) errors.push(`devices.longRun.minAvgPixelRatio ${run.minAvgPixelRatio} is outside ${own.tier}'s pixel ratio range`);
  else info.push(`owner's phone: ${own.name} on ${own.tier}, judged on minutes ${run.minutes - run.windowMinutes} to ${run.minutes} of the long run`);
}

// ---- 8. fabrics: ids 0..n-1 in order
look.fabrics.forEach((f, i) => { if (f.id !== i) errors.push(`fabrics[${i}] has id ${f.id}`); });

// ---- report
console.log('Wacky Town Rampage look check\n');
for (const l of info) console.log('  ' + l);
console.log('\nPitched roof and wall pairs to avoid (roof not darker than wall):');
if (!roofAvoid.length) console.log('  none');
for (const [d, w, r] of roofAvoid) console.log(`  ${d}: wall ${w} with roof ${r}`);
console.log(`\nOutfit colors to skip per species (CIE76 deltaE under ${minFur} from the fur):`);
for (const sp of Object.keys(look.townsfolk.species)) console.log(`  ${sp}: ${(furAvoid[sp] || ['none']).join(', ')}`);
if (warnings.length) { console.log('\nWarnings:'); for (const w of warnings) console.log('  ' + w); }
if (errors.length) { console.log('\nErrors:'); for (const e of errors) console.log('  ' + e); }
console.log(`\n${errors.length} errors, ${warnings.length} warnings`);
process.exit(errors.length ? 1 : 0);
