// Prints a digest of the town's chunk geometry from town.js (the three.js game's own code, with the real plush builders), for
// the build stages named on the command line, in the order Town.build runs them: roads, cells, river, outskirts,
// countryside, signals, ramps, wheels. Compare with the C# port (TrackCheck --town-geometry, TownGeometryCheck.cs):
//   node unity/tools/town/dump_town_geometry_js.mjs roads > geo_js.txt
//   dotnet run --no-build --project unity/tools/TrackCheck/TrackCheck.csproj -- --town-geometry roads > geo_cs.txt
//   diff geo_js.txt geo_cs.txt
// Use `all` for every stage. Each chunk is one line: its key, the largest half-extent of its four parts together, then for each
// part (ground LOD0, solid LOD0, solid LOD1, ground LOD1, in the order Town.build joins them) its vertex count, triangle count and
// a FNV-1a hash of its vertex and triangle lines. The hashes cover every vertex value, in order, to six decimals. After the four
// parts, each chunk line gives the chunk sewn into one mesh: its digest, then the index counts at the end of the LOD0 run, the
// shadow run and the whole. The countryside (town.js's farGeo) is in no chunk: after the chunks it is one line, "countryside",
// with its vertex count, triangle count and hash. The ferris wheels (town.js's buildAnimated) follow, a few lines each.
//
// town.js, the plush builders and the fabric are copied to a temporary folder with three.js from the vendored build, so nothing in
// the repo changes. town.js does not export its chunk size (CHUNK), so the chunk map below copies Town.build's get().
import { cp, mkdtemp, readFile, rm, writeFile } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
const repo = resolve(here, '..', '..', '..');
const gameJs = join(repo, 'wacky-town-rampage', 'www', 'js');
const vendoredThree = join(repo, 'wacky-town-rampage', 'www', 'lib', 'three.module.min.js');

const stageNames = ['roads', 'cells', 'river', 'outskirts', 'countryside', 'signals', 'ramps', 'wheels', 'models'];
const requested = process.argv.slice(2);
const stages = requested.includes('all') ? stageNames : requested;
for (const s of stages) {
  if (!stageNames.includes(s)) {
    console.error(`unknown stage ${s}; use ${stageNames.join(', ')} or all`);
    process.exit(2);
  }
}

const work = await mkdtemp(join(tmpdir(), 'wt-geo-'));
try {
  for (const file of ['town.js', 'plushgeo.js', 'plushchunks.js', 'fabric.js', 'util.js', 'cull.js']) {
    let source = (await readFile(join(gameJs, file), 'utf8')).replaceAll("from 'three'", "from './three.js'");
    if (file === 'town.js') {
      // town.js keeps the countryside's builder only as its built geometry (farGeo), so this copy keeps the builder too
      const hook = 'this.farGeo = far.build();';
      if (!source.includes(hook)) throw new Error('town.js no longer builds farGeo from a builder called far');
      source = source.replace(hook, `this.farBuilder = far; ${hook}`);
    }
    await writeFile(join(work, file), source);
  }
  await cp(vendoredThree, join(work, 'three.js'));
  await writeFile(join(work, 'package.json'), '{"type":"module"}\n');

  const town = await import(pathToFileURL(join(work, 'town.js')).href);
  const plush = await import(pathToFileURL(join(work, 'plushgeo.js')).href);
  const chunks = await import(pathToFileURL(join(work, 'plushchunks.js')).href);
  const { Town, N, EDGE, CURB } = town;
  const { PlushBuilder } = plush;
  const { DualBuilder, buildModels } = chunks;
  const CHUNK = 120;   // town.js's CHUNK (not exported)

  // the chunk getter of town.js's build (its get), over the chunk map it is given
  const chunkGetter = (map) => (x, z) => {
    const cx = Math.floor((x + EDGE + 60) / CHUNK), cz = Math.floor((z + EDGE + 60) / CHUNK);
    const k = cx * 100 + cz;
    let c = map.get(k);
    if (!c) {
      c = { key: k, ground: new DualBuilder(), solid: new DualBuilder(CURB), pieces: [], lod: 0, mesh: null };
      c.ground.chunk = c.solid.chunk = c;
      map.set(k, c);
    }
    return c;
  };
  const t = new Town(7);
  const byKey = new Map();
  const get = chunkGetter(byKey);
  // The countryside touches no chunk, so it is read from a town of its own, with a chunk map of its own
  const countrysideBuilder = () => {
    const own = new Town(7);
    own.buildOutskirts(chunkGetter(new Map()));
    return own.farBuilder;
  };

  for (const stage of stages) {
    if (stage === 'roads') t.buildRoads(get);
    if (stage === 'cells') for (let bi = 0; bi < N; bi++) for (let bj = 0; bj < N; bj++) t.buildCell(t.cells[bi][bj], get);
    if (stage === 'river') t.buildRiver(get);
    if (stage === 'outskirts') t.buildOutskirts(get);
    if (stage === 'signals') t.buildSignals(get);
    if (stage === 'ramps') t.buildRamps(get);
  }

  // one vertex as a line, every value to six decimals
  const f = (x) => (Math.abs(x) < 5e-7 ? (0).toFixed(6) : x.toFixed(6));
  const n = (x) => String(x);
  const vertexLine = (b, v) => {
    const p = b.pos, nr = b.nrm, c = b.col, st = b.st, pan = b.pan, F = b.fab, P = b.pat, T = b.tint;
    return [
      'v', v,
      f(p[3 * v]), f(p[3 * v + 1]), f(p[3 * v + 2]),
      f(nr[3 * v]), f(nr[3 * v + 1]), f(nr[3 * v + 2]),
      f(c[3 * v]), f(c[3 * v + 1]), f(c[3 * v + 2]),
      f(st[2 * v]), f(st[2 * v + 1]),
      f(pan[2 * v]), f(pan[2 * v + 1]),
      n(F[4 * v]), n(F[4 * v + 1]), n(F[4 * v + 2]), n(F[4 * v + 3]),
      f(P[4 * v]), f(P[4 * v + 1]), f(P[4 * v + 2]), f(P[4 * v + 3]),
      n(T[v]),
    ].join(' ') + '\n';
  };
  // FNV-1a over the text, one character at a time (the text is ASCII)
  const fnv = (h, s) => {
    for (let i = 0; i < s.length; i++) { h ^= s.charCodeAt(i); h = Math.imul(h, 16777619); }
    return h;
  };
  const digest = (b) => {
    let h = 2166136261 | 0;
    for (let v = 0; v < b.vcount; v++) h = fnv(h, vertexLine(b, v));
    for (let i = 0; i < b.idx.length; i += 3) h = fnv(h, `t ${n(b.idx[i])} ${n(b.idx[i + 1])} ${n(b.idx[i + 2])}\n`);
    return `${b.vcount} ${b.idx.length / 3} ${(h >>> 0).toString(16).padStart(8, '0')}`;
  };

  // a copy of a chunk's instanced pieces as a line: its model, its sixteen matrix elements, then its colour or "-"
  const pieceLine = (p) => ['p', p.model, ...Array.from(p.m, f), p.c ? p.c.map(f).join(' ') : '-'].join(' ') + '\n';
  // the number of a chunk's copies, then a FNV-1a hash of every copy's line
  const pieceDigest = (list) => {
    let h = 2166136261 | 0;
    for (const p of list) h = fnv(h, pieceLine(p));
    return `${list.length} ${(h >>> 0).toString(16).padStart(8, '0')}`;
  };

  // the FNV-1a hash of a float array, each value written to six decimals as a float32 (a Float32Array holds it so), with a space after each
  const arrHash = (arr) => {
    let h = 2166136261 | 0;
    for (const v of arr) h = fnv(h, `${f(v)} `);
    return (h >>> 0).toString(16).padStart(8, '0');
  };

  const out = [];
  const keys = [...byKey.keys()].sort((a, b) => a - b);
  for (const k of keys) {
    const c = byKey.get(k);
    const parts = [c.ground.lod0, c.solid.lod0, c.solid.lod1, c.ground.lod1];
    // sewn as town.js's build sews them, noting the index counts at the end of the LOD0 run, the shadow run and the whole
    const all = new PlushBuilder();
    all.append(parts[0]); all.append(parts[1]); const s0 = all.idx.length;
    all.append(parts[2]); const s1 = all.idx.length;
    all.append(parts[3]); const end = all.idx.length;
    const names = ['g0', 's0', 's1', 'g1'];
    const cells = parts.map((b, i) => `${names[i]} ${digest(b)}`);
    // DUMP_CHUNK=<key> prints every vertex of that chunk to stderr, for finding the first value that differs from TrackCheck
    if (process.env.DUMP_CHUNK === String(k)) {
      for (let i = 0; i < parts.length; i++) for (let v = 0; v < parts[i].vcount; v++) console.error(`${names[i]} ${vertexLine(parts[i], v).trimEnd()}`);
    }
    // DUMP_PIECES=<key> prints every instanced copy of that chunk to stderr, for finding the first copy that differs from TrackCheck
    if (process.env.DUMP_PIECES === String(k)) for (const p of c.pieces) console.error(pieceLine(p).trimEnd());
    out.push(`chunk ${k} ext ${f(all.halfExtent())} ${cells.join(' | ')} | mesh ${digest(all)} ${s0} ${s1} ${end} | pieces ${pieceDigest(c.pieces)}`);
  }
  out.push(`chunks ${keys.length}`);
  if (stages.includes('countryside')) out.push(`countryside ${digest(countrysideBuilder())}`);
  if (stages.includes('wheels')) {
    // the wheels' builders, captured as buildAnimated makes them: each wheel's near and far shapes, then its gondola, in turn
    const built = [];
    const build = PlushBuilder.prototype.build;
    PlushBuilder.prototype.build = function (...args) { built.push(this); return build.apply(this, args); };
    t.meshes = [];
    t.buildAnimated({ add() {} }, { userData: {} });
    PlushBuilder.prototype.build = build;
    // the wheels after a turn to 2.5 seconds, as update moves them
    t.update(0, 2.5);
    t.animObjs.forEach((o, i) => {
      // DUMP_WHEEL=<index> prints every vertex of that wheel's near and far shapes to stderr, for finding the first value that differs from TrackCheck
      if (process.env.DUMP_WHEEL === String(i)) {
        for (let v = 0; v < built[3 * i].vcount; v++) console.error(`near ${vertexLine(built[3 * i], v).trimEnd()}`);
        for (let v = 0; v < built[3 * i + 1].vcount; v++) console.error(`far ${vertexLine(built[3 * i + 1], v).trimEnd()}`);
      }
      out.push(`wheel ${i} near ${digest(built[3 * i])}`);
      out.push(`wheel ${i} far ${digest(built[3 * i + 1])}`);
      out.push(`gondola ${i} ${digest(built[3 * i + 2])}`);
      out.push(`gondola-colours ${i} ${arrHash(o.gMesh.instanceColor.array)}`);
      out.push(`wheel ${i} turn 2.5 ${f(o.wheel.rotation.z)} ${arrHash(o.gMesh.instanceMatrix.array)}`);
    });
  }
  if (stages.includes('models')) {
    // the models' builders, captured as buildModels makes them: its names are in the order it makes them
    const built = [];
    const build = PlushBuilder.prototype.build;
    PlushBuilder.prototype.build = function (...args) { built.push(this); return build.apply(this, args); };
    const geos = buildModels();
    PlushBuilder.prototype.build = build;
    Object.keys(geos).forEach((name, i) => out.push(`model ${name} ${digest(built[i])}`));
  }
  console.log(out.join('\n'));
} finally {
  await rm(work, { recursive: true, force: true });
}
