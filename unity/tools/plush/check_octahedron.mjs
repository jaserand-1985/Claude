// Compares the octahedron the Unity port builds for the star (PlushBuilder.Octahedron, radius 0.5, written by
// TrackCheck --octahedron) with three.js's OctahedronGeometry(0.5, 0), vertex by vertex: position, normal and uv.
// Exit code 0 when every vertex is within tolerance, 1 when not.
//
// Usage (from the repo root):
//   dotnet run --no-build --project unity/tools/TrackCheck/TrackCheck.csproj -- --octahedron /tmp/octahedron_cs.csv
//   node unity/tools/plush/check_octahedron.mjs /tmp/octahedron_cs.csv
import { cp, mkdtemp, readFile, rm, writeFile } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
const repo = resolve(here, '..', '..', '..');
const vendoredThree = join(repo, 'wacky-town-rampage', 'www', 'lib', 'three.module.min.js');

const csFile = resolve(process.argv[2] ?? join(tmpdir(), 'octahedron_cs.csv'));
const TOL = 1e-6;

const work = await mkdtemp(join(tmpdir(), 'wt-octahedron-'));
try {
  await cp(vendoredThree, join(work, 'three.js'));
  await writeFile(join(work, 'package.json'), '{"type":"module"}\n');
  const THREE = await import(pathToFileURL(join(work, 'three.js')).href);

  // three.js's own octahedron, as the star's FX_MODELS.star builds it, expanded to one entry per vertex
  const geo = new THREE.OctahedronGeometry(0.5, 0);
  const pos = geo.attributes.position.array, nrm = geo.attributes.normal.array, uv = geo.attributes.uv.array;
  const count = pos.length / 3;
  const index = geo.index ? Array.from(geo.index.array) : Array.from({ length: count }, (_, i) => i);

  // the Unity port's vertices, from the harness
  const rows = (await readFile(csFile, 'utf8')).trim().split('\n').slice(1).map((line) => line.split(',').map(Number));

  let failed = rows.length !== index.length;
  if (failed) console.log(`vertex counts differ: three.js ${index.length}, C# ${rows.length}`);
  const worst = { pos: 0, nrm: 0, uv: 0 };
  for (let v = 0; v < Math.min(index.length, rows.length); v++) {
    const i = index[v];
    const [, px, py, pz, nx, ny, nz, u, w] = rows[v];
    const ref = [pos[i * 3], pos[i * 3 + 1], pos[i * 3 + 2], nrm[i * 3], nrm[i * 3 + 1], nrm[i * 3 + 2], uv[i * 2], uv[i * 2 + 1]];
    const got = [px, py, pz, nx, ny, nz, u, w];
    for (let k = 0; k < 8; k++) {
      const err = Math.abs(got[k] - ref[k]);
      const key = k < 3 ? 'pos' : k < 6 ? 'nrm' : 'uv';
      if (!(err <= worst[key])) worst[key] = err;
      if (!(err <= TOL)) { failed = true; console.log(`vertex ${v} component ${k}: three.js ${ref[k]}, C# ${got[k]}`); }
    }
  }
  console.log(`positions max error ${worst.pos.toExponential(2)}, normals ${worst.nrm.toExponential(2)}, uvs ${worst.uv.toExponential(2)} over ${index.length} vertices`);
  console.log(failed ? 'MISMATCH' : 'ok: the octahedron matches three.js OctahedronGeometry(0.5, 0)');
  process.exitCode = failed ? 1 : 0;
} finally {
  await rm(work, { recursive: true, force: true });
}
