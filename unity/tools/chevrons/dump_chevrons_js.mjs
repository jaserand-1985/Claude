// Runs the three.js chevrons of buildRoad in stuntpark.js (the speed pad and gap warning loops, with frameMatrix and chevronGeo)
// for one track, and writes each chevron's triangles in world space as CSV, for compare_chevrons.mjs. The game's modules are
// copied to a temporary folder first, with three.js from the vendored build, so nothing in the repo changes.
//
// Usage (from the repo root):  node unity/tools/chevrons/dump_chevrons_js.mjs loom /tmp/chevrons_loom_js.csv
import { cp, mkdtemp, readdir, readFile, rm, writeFile } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
const repo = resolve(here, '..', '..', '..');
const gameJs = join(repo, 'wacky-town-rampage', 'www', 'js');
const vendoredThree = join(repo, 'wacky-town-rampage', 'www', 'lib', 'three.module.min.js');

const trackId = process.argv[2] ?? 'loom';
const outFile = resolve(process.argv[3] ?? join(tmpdir(), `chevrons_${trackId}_js.csv`));

const work = await mkdtemp(join(tmpdir(), 'wt-chevrons-'));
try {
  for (const file of (await readdir(gameJs)).filter((f) => f.endsWith('.js'))) {
    let source = (await readFile(join(gameJs, file), 'utf8')).replaceAll("from 'three'", "from './three.js'");
    if (file === 'stuntpark.js') source += '\nexport { frameMatrix, chevronGeo };\n';
    await writeFile(join(work, file), source);
  }
  await cp(vendoredThree, join(work, 'three.js'));
  await writeFile(join(work, 'package.json'), '{"type":"module"}\n');

  const THREE = await import(pathToFileURL(join(work, 'three.js')).href);
  const park = await import(pathToFileURL(join(work, 'stuntpark.js')).href);
  const trackgeo = await import(pathToFileURL(join(work, 'trackgeo.js')).href);
  const stunt = await import(pathToFileURL(join(work, 'stunttracks.js')).href);
  const { F_PAD, F_GAP } = trackgeo;

  const tr = trackgeo.buildTrack(stunt.STUNT_TRACKS[trackId], 15);
  const geo = park.chevronGeo();
  const pos = geo.index ? geo.toNonIndexed().attributes.position : geo.attributes.position;

  // the samples, in buildRoad's order: each pad run's start with its three chevrons, then each gap's
  const padSamples = [];
  for (let i = 0; i < tr.n; i++) {
    if (!(tr.fl[i] & F_PAD) || (i > 0 && (tr.fl[i - 1] & F_PAD))) continue;
    for (const o of [1.5, 5, 8.5]) padSamples.push(i + o);
  }
  const warnSamples = [];
  for (let i = 1; i < tr.n; i++) {
    if (!(tr.fl[i] & F_GAP) || (tr.fl[i - 1] & F_GAP)) continue;
    for (const o of [26, 17, 8]) warnSamples.push(i - o);
  }

  const rows = ['kind,ordinal,x0,y0,z0,x1,y1,z1,x2,y2,z2'];
  const v = new THREE.Vector3();
  for (const [kind, samples] of [['pad', padSamples], ['warn', warnSamples]]) {
    let ordinal = 0, skipped = 0;
    for (const s of samples) {
      if (Math.round(s) < 0) { skipped++; continue; } // frameMatrix would index before the track: NaN
      const M = park.frameMatrix(tr, s, 0, 0.04);
      for (let t = 0; t < pos.count; t += 3) {
        const corners = [];
        for (let c = 0; c < 3; c++) {
          v.fromBufferAttribute(pos, t + c).applyMatrix4(M);
          corners.push(v.x, v.y, v.z);
        }
        rows.push(`${kind},${ordinal},${corners.join(',')}`);
      }
      ordinal++;
    }
    console.log(`${trackId} ${kind}: ${ordinal} chevrons, ${skipped} skipped`);
  }
  await writeFile(outFile, rows.join('\n') + '\n');
  console.log(`-> ${outFile}`);
} finally {
  await rm(work, { recursive: true, force: true });
}
