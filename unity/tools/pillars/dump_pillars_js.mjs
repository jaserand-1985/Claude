// Runs the cotton-reel pillars and the finish cushion of buildRoad in stuntpark.js for one stunt track, or the reel() geometry for
// three fixed reels (--fixed), and writes them as CSV for compare_pillars.mjs. The game's modules are copied to a temporary
// folder first, with three.js from the vendored build. In that copy reel() is wrapped to record each pillar, and the
// PlushBuilder's box() is wrapped to find the cushion. Nothing in the repo changes.
//
// Usage (from the repo root):  node unity/tools/pillars/dump_pillars_js.mjs loom /tmp/pillars_loom_js.csv
//                              node unity/tools/pillars/dump_pillars_js.mjs --fixed /tmp/pillars_fixed_js.csv
import { cp, mkdtemp, readdir, readFile, rm, writeFile } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
const repo = resolve(here, '..', '..', '..');
const gameJs = join(repo, 'wacky-town-rampage', 'www', 'js');
const vendoredThree = join(repo, 'wacky-town-rampage', 'www', 'lib', 'three.module.min.js');

const arg = process.argv[2] ?? 'loom';
const fixed = arg === '--fixed';
const outFile = resolve(process.argv[3] ?? join(tmpdir(), `pillars_${fixed ? 'fixed' : arg}_js.csv`));

// reel() is wrapped, not changed: the original body moves to reelBody, and the wrapper records what it added.
const REEL_HEAD = 'function reel(b, x, z, top, thread) {';
const REEL_WRAP = 'function reel(b, x, z, top, thread) { const __v0 = b.vcount, __i0 = b.idx.length; reelBody(b, x, z, top, thread); '
  + 'if (globalThis.__reels) globalThis.__reels.push({ x, z, top, thread, v: b.vcount - __v0, t: (b.idx.length - __i0) / 3 }); }\n'
  + 'function reelBody(b, x, z, top, thread) {';

const work = await mkdtemp(join(tmpdir(), 'wt-pillars-'));
try {
  for (const file of (await readdir(gameJs)).filter((f) => f.endsWith('.js'))) {
    let source = (await readFile(join(gameJs, file), 'utf8')).replaceAll("from 'three'", "from './three.js'");
    if (file === 'stuntpark.js') {
      if (source.split(REEL_HEAD).length !== 2) throw new Error('reel() is not defined exactly once in stuntpark.js');
      source = source.replace(REEL_HEAD, REEL_WRAP);
      source += '\nexport { buildRoad, PALETTES, reel };\n';
    }
    await writeFile(join(work, file), source);
  }
  await cp(vendoredThree, join(work, 'three.js'));
  await writeFile(join(work, 'package.json'), '{"type":"module"}\n');

  const THREE = await import(pathToFileURL(join(work, 'three.js')).href);
  const park = await import(pathToFileURL(join(work, 'stuntpark.js')).href);
  const plush = await import(pathToFileURL(join(work, 'plushgeo.js')).href);
  const trackgeo = await import(pathToFileURL(join(work, 'trackgeo.js')).href);
  const stunt = await import(pathToFileURL(join(work, 'stunttracks.js')).href);

  const rows = [];
  if (fixed) {
    const places = [[10.5, -3.25, 12.75, '#2a9d8f'], [-40.125, 7.5, 60, '#e84a5f'], [0.5, 100, 4.2, '#f2c14e']];
    places.forEach(([x, z, top, thread], k) => {
      const b = new plush.PlushBuilder();
      park.reel(b, x, z, top, thread);
      rows.push(['reelfixed', k, b.vcount, b.idx.length / 3].join(','));
      for (let v = 0; v < b.vcount; v++) {
        const i = v * 3;
        rows.push(['rv', k, v, ...b.pos.slice(i, i + 3), ...b.nrm.slice(i, i + 3), ...b.col.slice(i, i + 3)].join(','));
      }
      for (let t = 0; t < b.idx.length; t += 3) rows.push(['rt', k, t / 3, b.idx[t], b.idx[t + 1], b.idx[t + 2]].join(','));
    });
    console.log(`fixed reels: ${places.length} written`);
  } else {
    const def = stunt.STUNT_TRACKS[arg];
    if (!def) throw new Error(`no track called ${arg}`);
    const tr = trackgeo.buildTrack(def, 15);
    const pal = park.PALETTES[arg] || park.PALETTES.loom;
    rows.push(['palette', arg, pal.side, pal.rail, pal.rail2, pal.pipe, ...pal.thread].join(','));
    // the same piece indices buildRoad is given (stuntpark.js: stuntPark())
    const noPillars = new Set(def.pieces.flatMap((p, i) => (p.deco === 'buttons' ? [i] : [])));

    globalThis.__reels = [];
    const boxes = [];
    const boxOrig = plush.PlushBuilder.prototype.box;
    plush.PlushBuilder.prototype.box = function (o) {
      const v0 = this.vcount, t0 = this.idx.length;
      const out = boxOrig.call(this, o);
      boxes.push({ b: this, v0, v1: this.vcount, t0, t1: this.idx.length });
      return out;
    };
    try {
      park.buildRoad(new THREE.Group(), tr, new THREE.MeshBasicMaterial(), pal, noPillars);
    } finally {
      plush.PlushBuilder.prototype.box = boxOrig;
    }

    globalThis.__reels.forEach((r, k) => rows.push(['reel', k, r.x, r.z, r.top, r.thread, r.v, r.t].join(',')));
    if (boxes.length !== 1) throw new Error(`expected one cushion box, got ${boxes.length}`);
    const c = boxes[0];
    rows.push(['cushion', c.v1 - c.v0, (c.t1 - c.t0) / 3].join(','));
    for (let v = c.v0; v < c.v1; v++) {
      const i = v * 3;
      rows.push(['cv', v - c.v0, ...c.b.pos.slice(i, i + 3), ...c.b.nrm.slice(i, i + 3), ...c.b.col.slice(i, i + 3)].join(','));
    }
    for (let t = c.t0; t < c.t1; t += 3) {
      rows.push(['ct', (t - c.t0) / 3, c.b.idx[t] - c.v0, c.b.idx[t + 1] - c.v0, c.b.idx[t + 2] - c.v0].join(','));
    }
    console.log(`${arg}: ${globalThis.__reels.length} reels, cushion ${c.v1 - c.v0} vertices, ${(c.t1 - c.t0) / 3} triangles`);
  }
  await writeFile(outFile, rows.join('\n') + '\n');
  console.log(`-> ${outFile}`);
} finally {
  await rm(work, { recursive: true, force: true });
}
