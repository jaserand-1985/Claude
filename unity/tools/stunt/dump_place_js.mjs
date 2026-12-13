// Prints where a themed stunt park puts its scenery, as stuntpark.js's buildThemeGround does: the landmarks' footprints (buildDecor),
// the tunnels, the hills, the props and the stadium dressing. The lines are the same ones TrackCheck --stunt-place prints (PlaceCheck.cs),
// so that the two can be compared with diff, from the repository root:
//   node unity/tools/stunt/dump_place_js.mjs > /tmp/place/place_js.txt
//   dotnet run --no-build --project unity/tools/TrackCheck/TrackCheck.csproj -- --stunt-place unity/WackyTown/Assets/StreamingAssets/Data > /tmp/place/place_cs.txt
//   diff /tmp/place/place_js.txt /tmp/place/place_cs.txt
// With track ids as arguments, only those are printed; with none, every stunt track is printed, in the order of STUNT_TRACKS.
// The modules are copied into a temporary folder with three.js from the vendored build. buildDecor and PALETTES are local to stuntpark.js,
// so the copy of that one file ends with an export line; nothing in the repo changes.
import { mkdtemp, readdir, readFile, rm, writeFile } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
const repo = resolve(here, '..', '..', '..');
const gameJs = join(repo, 'wacky-town-rampage', 'www', 'js');
const vendoredThree = join(repo, 'wacky-town-rampage', 'www', 'lib', 'three.module.min.js');

const work = await mkdtemp(join(tmpdir(), 'wt-stunt-place-'));
try {
  // every module of the game but the two that touch the page when they load
  for (const file of await readdir(gameJs)) {
    if (!file.endsWith('.js') || file === 'main.js' || file === 'render.js') continue;
    let source = (await readFile(join(gameJs, file), 'utf8')).replaceAll("from 'three'", "from './three.js'");
    if (file === 'stuntpark.js') source += '\nexport { buildDecor, PALETTES };\n';
    await writeFile(join(work, file), source);
  }
  await writeFile(join(work, 'three.js'), await readFile(vendoredThree, 'utf8'));
  await writeFile(join(work, 'package.json'), '{"type":"module"}\n');
  const { buildTrack } = await import(pathToFileURL(join(work, 'trackgeo.js')).href);
  const { STUNT_TRACKS, PARK } = await import(pathToFileURL(join(work, 'stunttracks.js')).href);
  const { GRAV } = await import(pathToFileURL(join(work, 'vehicles.js')).href);
  const { THEME_LOOK } = await import(pathToFileURL(join(work, 'stunthemes.js')).href);
  const { buildDecor, PALETTES } = await import(pathToFileURL(join(work, 'stuntpark.js')).href);
  const { seedOf, placeHills, placeProps, placeArena, tunnelRuns } = await import(pathToFileURL(join(work, 'stuntplace.js')).href);

  // buildThemeGround's ground: a square 1500 m each way from the park, and the props keep 50 m inside it
  const R = 1500;
  // to centimetres for positions and sizes, and to a ten-thousandth for the dimensionless numbers (the squash, the scale and the turn)
  const fix = (x, digits) => x.toFixed(digits);
  const prop = (p) => `${p.kind} ${fix(p.x, 2)} ${fix(p.z, 2)} ${fix(p.foot, 2)} ${fix(p.s, 4)} ${fix(p.ry, 4)}`;

  const ids = process.argv.slice(2);
  const all = ids.length ? ids : Object.keys(STUNT_TRACKS);
  const out = [];
  for (const id of all) {
    out.push(id);
    const def = STUNT_TRACKS[id];
    if (!def) {
      out.push(`no stunt track called ${id}`);
      continue;
    }
    // only a themed park has this scenery: stuntpark.js builds the quilted mat for the others
    if (!(def.theme && THEME_LOOK[def.theme])) {
      out.push('unthemed');
      continue;
    }
    const tr = buildTrack(def, GRAV);
    // the landmarks' footprints: buildDecor draws the toys into a group that nothing shows here
    const decor = buildDecor({ add() {} }, tr, def, null, PALETTES[id] || PALETTES.loom);
    const seed = seedOf(id);
    const tunnels = tunnelRuns(tr, def);
    const { hills } = placeHills(tr, seed, tunnels);
    const box = [PARK.x - R + 50, PARK.z - R + 50, PARK.x + R - 50, PARK.z + R - 50];
    const props = placeProps(tr, def.theme, seed + 1, hills, decor, tunnels, box);
    const arena = placeArena(tr, seed + 2, hills, decor, tunnels, box, props);

    const clash = hills.filter((h) => h.clash).length;
    out.push(`theme ${def.theme}`);
    out.push(`counts decor ${decor.length} tunnels ${tunnels.length} hills ${hills.length} clash ${clash} props ${props.length} arena ${arena.length}`);
    decor.forEach((d, k) => out.push(`decor ${k} ${fix(d[0], 2)} ${fix(d[1], 2)} ${fix(d[2], 2)}`));
    tunnels.forEach((t, k) => out.push(`tunnel ${k} ${t.i0} ${t.i1} ${t.kind}`));
    hills.forEach((h, k) => out.push(`hill ${k} ${fix(h.x, 2)} ${fix(h.z, 2)} ${fix(h.r, 2)} ${fix(h.sy, 4)} ${h.clash ? 1 : 0}`));
    props.forEach((p, k) => out.push(`prop ${k} ${prop(p)}`));
    arena.forEach((p, k) => out.push(`arena ${k} ${prop(p)}`));
  }
  process.stdout.write(out.join('\n') + '\n');
} finally {
  await rm(work, { recursive: true, force: true });
}
