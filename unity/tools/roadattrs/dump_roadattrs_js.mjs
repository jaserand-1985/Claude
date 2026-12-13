// Sums the road's panel data for every stunt track, as buildRoad() in stuntpark.js builds it: the slab, shoulders, sides,
// underside, cushion rails and piping. The speed pads are left out, since the C# road has them as separate chevrons, and the
// cotton reels are not road. The panel data are the per-vertex attributes the fabric shader reads: the panel coordinates
// (aST), the panel's size (aPanel), the fabric, pattern, scale times 16 and seam (aFab), and the pattern's parameters (aPat).
// The C# check prints the same numbers (MeshCheck.Attributes in unity/tools/TrackCheck/MeshCheck.cs), and
// compare_roadattrs.mjs compares the two.
//
// Usage (from the repo root):
//   node unity/tools/roadattrs/dump_roadattrs_js.mjs /tmp/roadattrs_js.txt
//   node unity/tools/roadattrs/dump_roadattrs_js.mjs /tmp/roadattrs_js_loom.txt loom    (every vertex of one track)
//   (cd unity/tools/TrackCheck && dotnet run --no-build -- --road-attributes > /tmp/roadattrs_cs.txt)
//   node unity/tools/roadattrs/compare_roadattrs.mjs /tmp/roadattrs_js.txt /tmp/roadattrs_cs.txt
//
// The game's modules are copied to a temporary folder first, with three.js from the vendored build. Nothing in the repo changes.
import { cp, mkdtemp, readdir, readFile, rm, writeFile } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
const repo = resolve(here, '..', '..', '..');
const gameJs = join(repo, 'wacky-town-rampage', 'www', 'js');
const vendoredThree = join(repo, 'wacky-town-rampage', 'www', 'lib', 'three.module.min.js');
const outFile = resolve(process.argv[2] ?? join(tmpdir(), 'roadattrs_js.txt'));
const onlyTrack = process.argv[3] ?? null;

// the cotton-reel call in buildRoad (stuntpark.js). Pillars are not road, so this copy does not build them.
const REEL_CALL = 'reel(b, x, z, top, rng.pick(pal.thread));';
// the speed pads: flat chevrons in the C# road, so this copy leaves them out of the road's mesh
const PAD_CALL = 'for (const o of [1.5, 5, 8.5]) b.geometry(chev, pad, frameMatrix(tr, i + o, 0, 0.04), 1);';
// the game cuts the road into meshes of 48 pieces, and each cut repeats a ring of vertices. RoadMesh.cs makes one mesh for
// the whole track, so this copy does too.
const CHUNK = 'const CH = 48;';

// a number as the C# check prints it (G10), to ten significant digits
const fmt = (x) => Number(x).toPrecision(10);

const work = await mkdtemp(join(tmpdir(), 'wt-roadattrs-'));
try {
  for (const file of (await readdir(gameJs)).filter((f) => f.endsWith('.js'))) {
    let source = (await readFile(join(gameJs, file), 'utf8')).replaceAll("from 'three'", "from './three.js'");
    if (file === 'stuntpark.js') {
      for (const [call, with_] of [[REEL_CALL, 'void 0;'], [PAD_CALL, 'void 0;'], [CHUNK, 'const CH = 1e9;']]) {
        if (source.split(call).length !== 2) throw new Error(`"${call}" is not found exactly once in stuntpark.js`);
        source = source.replace(call, with_);
      }
      source += '\nexport { buildRoad, PALETTES };\n';
    }
    await writeFile(join(work, file), source);
  }
  await cp(vendoredThree, join(work, 'three.js'));
  await writeFile(join(work, 'package.json'), '{"type":"module"}\n');

  const THREE = await import(pathToFileURL(join(work, 'three.js')).href);
  const park = await import(pathToFileURL(join(work, 'stuntpark.js')).href);
  const trackgeo = await import(pathToFileURL(join(work, 'trackgeo.js')).href);
  const stunt = await import(pathToFileURL(join(work, 'stunttracks.js')).href);

  const lines = [];
  // the tracks in order of their ids, as the C# check sorts them
  for (const id of Object.keys(stunt.STUNT_TRACKS).sort()) {
    if (onlyTrack && id !== onlyTrack) continue;
    const def = stunt.STUNT_TRACKS[id];
    const tr = trackgeo.buildTrack(def, 15);
    const pal = park.PALETTES[id] || park.PALETTES.loom;
    const noPillars = new Set(def.pieces.flatMap((p, i) => (p.deco === 'buttons' ? [i] : [])));
    const group = new THREE.Group();
    park.buildRoad(group, tr, new THREE.MeshBasicMaterial(), pal, noPillars);

    // one row per vertex: x y z, st s t, pan w h, fab 4, pat 4 (15 numbers)
    const rows = [];
    for (const m of group.children.filter((c) => c.userData.chunk)) {
      const g = m.geometry;
      const pos = g.getAttribute('position').array;
      const st = g.getAttribute('aST').array;
      const pan = g.getAttribute('aPanel').array;
      const fab = g.getAttribute('aFab').array;
      const pat = g.getAttribute('aPat').array;
      for (let v = 0; v < pos.length / 3; v++) {
        rows.push([pos[v * 3], pos[v * 3 + 1], pos[v * 3 + 2],
          st[v * 2], st[v * 2 + 1], pan[v * 2], pan[v * 2 + 1],
          fab[v * 4], fab[v * 4 + 1], fab[v * 4 + 2], fab[v * 4 + 3],
          pat[v * 4], pat[v * 4 + 1], pat[v * 4 + 2], pat[v * 4 + 3]]);
      }
    }

    if (onlyTrack) {
      for (const r of rows) lines.push(r.map(fmt).join(' '));
    } else {
      const sums = new Array(15).fill(0);
      for (const r of rows) for (let k = 0; k < 15; k++) sums[k] += r[k];
      lines.push([id, rows.length, ...sums.map(fmt)].join(' '));
    }
  }
  await writeFile(outFile, lines.join('\n') + '\n');
  console.log(`${onlyTrack ? `${lines.length} vertices of ${onlyTrack}` : `${lines.length} tracks`} -> ${outFile}`);
} finally {
  await rm(work, { recursive: true, force: true });
}
