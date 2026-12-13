// Bakes the town's contact-shadow map with town.js's makeAOMap in headless Chromium, the browser the game runs in, and writes the
// map's red channel as Size x Size bytes, row 0 first, as the canvas has them. compare_ao.mjs sets that against the C# port
// (TrackCheck --town-ao, TownAoMap.cs). Usage, from the repo root:
//   node unity/tools/town/dump_ao_js.mjs /tmp/ao_js.raw
//   dotnet run --no-build --project unity/tools/TrackCheck/TrackCheck.csproj -- --town-ao /tmp/ao_cs.raw
//   node unity/tools/town/compare_ao.mjs /tmp/ao_js.raw /tmp/ao_cs.raw
// The game's modules are copied into a temporary folder with three.js from the vendored build, so nothing in the repo changes.
import { cp, mkdtemp, readFile, rm, writeFile } from 'node:fs/promises';
import { createServer } from 'node:http';
import { createRequire } from 'node:module';
import { tmpdir } from 'node:os';
import { dirname, extname, join, resolve, sep } from 'node:path';
import { fileURLToPath } from 'node:url';

const require = createRequire(import.meta.url);
const { chromium } = require('playwright');

const here = dirname(fileURLToPath(import.meta.url));
const repo = resolve(here, '..', '..', '..');
const gameJs = join(repo, 'wacky-town-rampage', 'www', 'js');
const vendoredThree = join(repo, 'wacky-town-rampage', 'www', 'lib', 'three.module.min.js');
const outFile = process.argv[2];
if (!outFile) {
  console.error('usage: node dump_ao_js.mjs <out.raw>');
  process.exit(2);
}

const TYPES = { '.html': 'text/html', '.js': 'text/javascript', '.mjs': 'text/javascript' };

const work = await mkdtemp(join(tmpdir(), 'wt-ao-'));
let server = null;
let browser = null;
try {
  for (const file of ['town.js', 'plushgeo.js', 'plushchunks.js', 'fabric.js', 'util.js', 'cull.js']) {
    const source = (await readFile(join(gameJs, file), 'utf8')).replaceAll("from 'three'", "from './three.js'");
    await writeFile(join(work, file), source);
  }
  await cp(vendoredThree, join(work, 'three.js'));
  await cp(join(here, 'ao_run.mjs'), join(work, 'ao_run.mjs'));
  await writeFile(join(work, 'index.html'), '<!doctype html><meta charset="utf-8"><script type="module" src="./ao_run.mjs"></script>\n');

  // a browser loads modules only over http, so the temporary folder is served on a local port
  server = createServer(async (req, res) => {
    const pathname = new URL(req.url, 'http://localhost').pathname;
    const path = join(work, decodeURIComponent(pathname === '/' ? '/index.html' : pathname));
    if (!path.startsWith(work + sep)) {
      res.writeHead(403).end();
      return;
    }
    try {
      const body = await readFile(path);
      res.writeHead(200, { 'content-type': TYPES[extname(path)] ?? 'application/octet-stream' }).end(body);
    } catch {
      res.writeHead(404).end();
    }
  });
  await new Promise((done) => server.listen(0, '127.0.0.1', done));
  const { port } = server.address();

  browser = await chromium.launch();
  const page = await browser.newPage();
  page.on('pageerror', (error) => console.error(`page error: ${error.message}`));
  await page.goto(`http://127.0.0.1:${port}/index.html`);
  await page.waitForFunction(() => window.__ao !== undefined || window.__aoError !== undefined, null, { timeout: 300000 });
  const { ao, error } = await page.evaluate(() => ({ ao: window.__ao, error: window.__aoError }));
  if (error) throw new Error(error);

  const bytes = Buffer.from(ao.base64, 'base64');
  await writeFile(outFile, bytes);
  let sum = 0;
  for (const b of bytes) sum += b;
  console.log(`ao size ${ao.size} footprints ${ao.footprints} xform ${ao.xform.join(' ')} mean ${(sum / bytes.length).toFixed(3)}`);
} finally {
  if (browser) await browser.close();
  if (server) server.close();
  await rm(work, { recursive: true, force: true });
}
