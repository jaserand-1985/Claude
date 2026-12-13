// Exports the stunt track code and data from the three.js game into the Unity project.
// Run from the repo root:  node unity/tools/export_tracks.mjs
// Writes two files into unity/WackyTown/Assets/StreamingAssets/Data:
//   stunt_tracks.json     the 20 tracks, with every piece's fields made explicit (hasPitch, hasHw, hasRails)
//   track_reference.json  what trackgeo.js gives for each track, so the Unity port can be checked against it
import { readFile, writeFile, mkdir, mkdtemp } from 'node:fs/promises';
import { fileURLToPath, pathToFileURL } from 'node:url';
import path from 'node:path';
import os from 'node:os';

const here = path.dirname(fileURLToPath(import.meta.url));
const repo = path.resolve(here, '..', '..');
const jsDir = path.join(repo, 'wacky-town-rampage', 'www', 'js');
const dataDir = path.join(repo, 'unity', 'WackyTown', 'Assets', 'StreamingAssets', 'Data');

// The game's modules are ES modules, but the repo has no "type": "module", so each is loaded from a .mjs copy.
async function loadModule(name) {
  const dir = await mkdtemp(path.join(os.tmpdir(), 'wt-port-'));
  const copy = path.join(dir, name.replace(/\.js$/, '.mjs'));
  await writeFile(copy, await readFile(path.join(jsDir, name), 'utf8'));
  return import(pathToFileURL(copy).href);
}

const { PARK, STUNT_TRACKS } = await loadModule('stunttracks.js');
const { buildTrack, frameAt } = await loadModule('trackgeo.js');

const num = (v, d = 0) => (typeof v === 'number' && Number.isFinite(v) ? v : d);
const str = (v) => (typeof v === 'string' ? v : '');

function piece(p) {
  return {
    t: p.t,
    len: num(p.len),
    ang: num(p.ang),
    r: num(p.r),
    bank: num(p.bank),
    shift: num(p.shift),
    a: num(p.a, 0.55),
    v: num(p.v),
    hasPitch: p.pitch !== undefined,
    pitch: num(p.pitch),
    hasHw: p.hw !== undefined,
    hw: num(p.hw),
    pad: p.pad === true,
    hasRails: p.rails !== undefined,
    rails: p.rails === true,
    deco: str(p.deco),
    tunnel: str(p.tunnel)
  };
}

const tracks = Object.entries(STUNT_TRACKS).map(([id, t]) => ({
  id,
  name: t.name,
  theme: str(t.theme),
  at: t.at.map((x) => num(x)),
  yaw: num(t.yaw),
  hw: num(t.hw, 7),
  rails: t.rails === undefined ? true : t.rails === true,
  pieces: t.pieces.map(piece)
}));

const trackFile = { version: 1, source: 'wacky-town-rampage/www/js/stunttracks.js', park: { x: PARK.x, y: PARK.y, z: PARK.z }, tracks };

const reference = Object.entries(STUNT_TRACKS).map(([id, t]) => {
  const tr = buildTrack(t);
  const last = tr.n - 1;
  const probes = [0.25, 0.5, 0.75].map((f) => {
    const o = frameAt(tr, f * tr.len, {});
    return { s: f * tr.len, x: o.x, y: o.y, z: o.z, Tx: o.Tx, Ty: o.Ty, Tz: o.Tz, Nx: o.Nx, Ny: o.Ny, Nz: o.Nz, Bx: o.Bx, By: o.By, Bz: o.Bz, hw: o.hw, kn: o.kn, kg: o.kg, fl: o.fl };
  });
  let maxHw = 0;
  for (let i = 0; i < tr.n; i++) maxHw = Math.max(maxHw, tr.hw[i]);
  return {
    id,
    samples: tr.n,
    length: tr.len,
    finish: tr.finish,
    checkpoints: tr.cps,
    gaps: tr.gaps,
    first: { x: tr.P[0], y: tr.P[1], z: tr.P[2] },
    last: { x: tr.P[last * 3], y: tr.P[last * 3 + 1], z: tr.P[last * 3 + 2] },
    maxHw,
    probes
  };
});

await mkdir(dataDir, { recursive: true });
await writeFile(path.join(dataDir, 'stunt_tracks.json'), JSON.stringify(trackFile, null, 2) + '\n');
await writeFile(path.join(dataDir, 'track_reference.json'), JSON.stringify({ version: 1, source: 'wacky-town-rampage/www/js/trackgeo.js', gravity: 15, tracks: reference }, null, 2) + '\n');
const pieces = tracks.reduce((n, t) => n + t.pieces.length, 0);
process.stdout.write(`wrote ${tracks.length} tracks, ${pieces} pieces, and ${reference.length} reference entries to ${dataDir}\n`);
