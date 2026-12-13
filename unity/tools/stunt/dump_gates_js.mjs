// Prints the gate poses of the stunt tracks as modes.js makes them (StuntRace.setup's gateAt over the track's checkpoints and its finish,
// and RaceMode.start's start gate at s0 + 7), each as its distance s and its pose, in the same lines as the C# port (TrackCheck --stunt-gates, GatesCheck.cs), so that the two
// can be compared with diff, from the repository root:
//   node unity/tools/stunt/dump_gates_js.mjs loom > /tmp/species/gates_js.txt
//   dotnet run --no-build --project unity/tools/TrackCheck/TrackCheck.csproj -- --stunt-gates unity/WackyTown/Assets/StreamingAssets/Data loom > /tmp/species/gates_cs.txt
//   diff /tmp/species/gates_js.txt /tmp/species/gates_cs.txt
// With no track ids, every stunt track is printed. The modules are copied into a temporary folder with three.js from the vendored build,
// so nothing in the repo changes.
import { mkdtemp, readdir, readFile, rm, writeFile } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
const repo = resolve(here, '..', '..', '..');
const gameJs = join(repo, 'wacky-town-rampage', 'www', 'js');
const vendoredThree = join(repo, 'wacky-town-rampage', 'www', 'lib', 'three.module.min.js');

const work = await mkdtemp(join(tmpdir(), 'wt-stunt-gates-'));
try {
  // every module of the game but the two that touch the page when they load
  for (const file of await readdir(gameJs)) {
    if (!file.endsWith('.js') || file === 'main.js' || file === 'render.js') continue;
    const source = (await readFile(join(gameJs, file), 'utf8')).replaceAll("from 'three'", "from './three.js'");
    await writeFile(join(work, file), source);
  }
  await writeFile(join(work, 'three.js'), await readFile(vendoredThree, 'utf8'));
  await writeFile(join(work, 'package.json'), '{"type":"module"}\n');
  const { buildTrack, frameAt } = await import(pathToFileURL(join(work, 'trackgeo.js')).href);
  const { STUNT_TRACKS } = await import(pathToFileURL(join(work, 'stunttracks.js')).href);
  const { GRAV } = await import(pathToFileURL(join(work, 'vehicles.js')).href);

  // modes.js gateAt: the point on the road, turned to the road's direction (the yaw is atan2 of the along vector)
  const gateAt = (tr, s) => {
    const F = frameAt(tr, s, {});
    return { x: F.x, y: F.y, z: F.z, yaw: Math.atan2(F.Tx, F.Tz) };
  };
  // to a millimetre, and the yaw to a ten-thousandth of a radian (see GatesCheck.cs for why not to nine decimals)
  const line = (label, s, g) => `${label} ${s.toFixed(2)} ${g.x.toFixed(2)} ${g.y.toFixed(2)} ${g.z.toFixed(2)} ${g.yaw.toFixed(4)}`;

  const ids = process.argv.slice(2);
  const all = ids.length ? ids : Object.keys(STUNT_TRACKS);
  const out = [];
  for (const id of all) {
    const tr = buildTrack(STUNT_TRACKS[id], GRAV);
    out.push(id);
    [...tr.cps, tr.finish].forEach((s, k) => out.push(line(`gate ${k}`, s, gateAt(tr, s))));
    out.push(line('start', 34 + 7, gateAt(tr, 34 + 7)));
  }
  process.stdout.write(out.join('\n') + '\n');
} finally {
  await rm(work, { recursive: true, force: true });
}
