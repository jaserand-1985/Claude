// Makes the fabric texture array the way fabric.js does (makeFabricTexture: ten layers of 256 by 256 texels) and prints a
// SHA-256 of each layer, for FabricCheck.cs to match. The game's modules are copied to a temporary folder first, with
// three.js from the vendored build, so nothing in the repo changes.
//
// Usage (from the repo root):
//   node unity/tools/fabric/dump_fabric_js.mjs /tmp/fabric_js.txt
//   (cd unity/tools/TrackCheck && dotnet run --no-build -- --fabric > /tmp/fabric_cs.txt)
//   diff /tmp/fabric_js.txt /tmp/fabric_cs.txt && echo same
import { createHash } from 'node:crypto';
import { cp, mkdtemp, readdir, readFile, rm, writeFile } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
const repo = resolve(here, '..', '..', '..');
const gameJs = join(repo, 'wacky-town-rampage', 'www', 'js');
const vendoredThree = join(repo, 'wacky-town-rampage', 'www', 'lib', 'three.module.min.js');
const outFile = resolve(process.argv[2] ?? join(tmpdir(), 'fabric_js.txt'));
const S = 256;

const work = await mkdtemp(join(tmpdir(), 'wt-fabric-'));
try {
  for (const file of (await readdir(gameJs)).filter((f) => f.endsWith('.js'))) {
    const source = (await readFile(join(gameJs, file), 'utf8')).replaceAll("from 'three'", "from './three.js'");
    await writeFile(join(work, file), source);
  }
  await cp(vendoredThree, join(work, 'three.js'));
  await writeFile(join(work, 'package.json'), '{"type":"module"}\n');

  const fabric = await import(pathToFileURL(join(work, 'fabric.js')).href);
  // makeFabricTexture only asks the renderer for the anisotropy limit
  const tex = fabric.makeFabricTexture({ capabilities: { getMaxAnisotropy: () => 8 } }, S);
  const data = tex.image.data;
  const per = S * S * 4;
  const lines = [];
  for (let k = 0; k < 10; k++) {
    lines.push(`layer ${k} ${createHash('sha256').update(data.subarray(k * per, (k + 1) * per)).digest('hex')}`);
  }
  await writeFile(outFile, lines.join('\n') + '\n');
  console.log(`${data.length} bytes in ${lines.length} layers -> ${outFile}`);
} finally {
  await rm(work, { recursive: true, force: true });
}
