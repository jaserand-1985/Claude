// Counts the road's vertices by colour for every stunt track, as the three.js game builds them: buildRoad() in stuntpark.js
// (road, shoulders, sides, underside, cushion rails and knitted piping). Speed pads are counted apart and left out, and the
// cotton reels are not built, since they are not road. Each vertex colour is read back as the 8-bit sRGB bytes the game
// sends to the GPU (PlushBuilder._colors) and matched to the palette's hex colours, in the same order as the C# check
// (MeshCheck.Colours in unity/tools/TrackCheck/MeshCheck.cs). The two outputs should be identical.
//
// Usage (from the repo root):
//   node unity/tools/roadcolours/dump_roadcolours_js.mjs /tmp/roadcolours_js.txt
//   (cd unity/tools/TrackCheck && dotnet run --no-build -- --road-colours > /tmp/roadcolours_cs.txt)
//   diff <(sort /tmp/roadcolours_js.txt) <(sort /tmp/roadcolours_cs.txt) && echo same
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
const outFile = resolve(process.argv[2] ?? join(tmpdir(), 'roadcolours_js.txt'));

// the cotton-reel call in buildRoad (stuntpark.js). Pillars are not road, so this copy does not build them.
const REEL_CALL = 'reel(b, x, z, top, rng.pick(pal.thread));';
// the game cuts the road into meshes of 48 pieces (CH), and each cut repeats a ring of vertices. RoadMesh.cs makes one mesh
// for the whole track, so this copy does too; the colour counts then cover the same vertices as the C# check.
const CHUNK = 'const CH = 48;';

const work = await mkdtemp(join(tmpdir(), 'wt-roadcolours-'));
try {
  for (const file of (await readdir(gameJs)).filter((f) => f.endsWith('.js'))) {
    let source = (await readFile(join(gameJs, file), 'utf8')).replaceAll("from 'three'", "from './three.js'");
    if (file === 'stuntpark.js') {
      if (source.split(REEL_CALL).length !== 2) throw new Error('the reel call is not found exactly once in stuntpark.js');
      source = source.replace(REEL_CALL, 'void 0;');
      if (source.split(CHUNK).length !== 2) throw new Error('the chunk size is not found exactly once in stuntpark.js');
      source = source.replace(CHUNK, 'const CH = 1e9;');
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

  // the 8-bit sRGB bytes of a hex colour, as "r,g,b": the bytes the GPU receives for that colour
  const bytesOf = (hex) => [1, 3, 5].map((i) => parseInt(hex.slice(i, i + 2), 16)).join(',');
  const lines = [];
  let pads = 0;
  for (const id of Object.keys(stunt.STUNT_TRACKS)) {
    const def = stunt.STUNT_TRACKS[id];
    const tr = trackgeo.buildTrack(def, 15);
    const pal = park.PALETTES[id] || park.PALETTES.loom;
    const noPillars = new Set(def.pieces.flatMap((p, i) => (p.deco === 'buttons' ? [i] : [])));
    const group = new THREE.Group();
    park.buildRoad(group, tr, new THREE.MeshBasicMaterial(), pal, noPillars);

    // when two labels share a colour, the first one in this order wins (MeshCheck.Colours uses the same order)
    const labels = new Map();
    const named = [['road', '#5e5b66'], ['shoulder', '#fff3dc'], ['side', pal.side], ['rail', pal.rail], ['pipe', pal.pipe], ['pad', '#ffd23f']];
    for (const [name, hex] of named) if (!labels.has(bytesOf(hex))) labels.set(bytesOf(hex), name);

    const count = Object.fromEntries(['road', 'shoulder', 'side', 'rail', 'pipe', 'pad', 'other'].map((k) => [k, 0]));
    // only the road's own meshes: buildRoad marks them chunk; the kicker chevrons and the cushion are other meshes
    for (const m of group.children.filter((c) => c.userData.chunk)) {
      const a = m.geometry.getAttribute('color').array;   // Uint8Array, four bytes a vertex (the fourth is 255)
      for (let v = 0; v < a.length; v += 4) count[labels.get(`${a[v]},${a[v + 1]},${a[v + 2]}`) ?? 'other']++;
    }
    pads += count.pad;
    lines.push(`${id} road=${count.road} shoulder=${count.shoulder} side=${count.side} rail=${count.rail} pipe=${count.pipe} other=${count.other}`);
  }
  await writeFile(outFile, lines.join('\n') + '\n');
  console.log(`${lines.length} tracks, ${pads} speed-pad vertices left out -> ${outFile}`);
} finally {
  await rm(work, { recursive: true, force: true });
}
