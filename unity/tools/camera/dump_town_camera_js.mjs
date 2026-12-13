// Runs the three.js town chase camera (camera.js ChaseCam on the streets) through the same run of car states as
// CameraCheck.cs (--camera-town), and writes the camera each frame as CSV for compare_camera.mjs. The game's modules are
// copied into a temporary folder first, with three.js from the vendored build, so nothing in the repo changes.
//
// Usage (from the repo root):  node unity/tools/camera/dump_town_camera_js.mjs /tmp/camera_town_js.csv
import { cp, mkdtemp, readFile, rm, writeFile } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
const repo = resolve(here, '..', '..', '..');
const gameJs = join(repo, 'wacky-town-rampage', 'www', 'js');
const vendoredThree = join(repo, 'wacky-town-rampage', 'www', 'lib', 'three.module.min.js');

const outFile = resolve(process.argv[2] ?? join(tmpdir(), 'camera_town_js.csv'));
const FRAMES = 520;
const DT = 1 / 60;

const work = await mkdtemp(join(tmpdir(), 'wt-town-camera-'));
try {
  for (const file of ['camera.js', 'trackgeo.js', 'util.js', 'stunttracks.js']) {
    const source = await readFile(join(gameJs, file), 'utf8');
    await writeFile(join(work, file), source.replaceAll("from 'three'", "from './three.js'"));
  }
  await cp(vendoredThree, join(work, 'three.js'));
  await writeFile(join(work, 'package.json'), '{"type":"module"}\n');

  const THREE = await import(pathToFileURL(join(work, 'three.js')).href);
  const camera = await import(pathToFileURL(join(work, 'camera.js')).href);

  // The town's solids, the same as CameraCheck.cs: a box has its walls, a circle its centre and radius, and each its top and kind.
  const SOLIDS = [
    { shape: 'box', minX: 12, maxX: 14, minZ: -30, maxZ: 30, top: 8, kind: 'building' },
    { shape: 'box', minX: -40, maxX: -30, minZ: -1.5, maxZ: 1.5, top: 3, kind: 'fence' },
    { shape: 'circle', x: 20, z: 0, r: 3, top: 10, kind: 'building' },
    { shape: 'circle', x: 0, z: 0.5, r: 1.5, top: 9, kind: 'pole' },
    { shape: 'circle', x: -10, z: 0, r: 2, top: 6, kind: 'tree' },
    { shape: 'circle', x: 40, z: 3, r: 4, top: 1.5, kind: 'hedge' },
  ];
  const town = {
    // the real query gives every solid near the box; this one gives them all, which decides the same
    solid: { query(x0, z0, x1, z1, found) { for (const s of SOLIDS) found.push(s); } },
    groundAt: (x, z) => ({ h: 0.6 * Math.sin(0.02 * x) + 0.4 * Math.cos(0.03 * z) }),
  };

  const cam = { position: new THREE.Vector3(), up: new THREE.Vector3(0, 1, 0), fov: 60, updateProjectionMatrix() {}, lookAt() {} };
  const chase = new camera.ChaseCam(cam, town);
  let hits = 0;
  const blocked = chase.blocked.bind(chase);
  chase.blocked = (x, y, z) => {
    const b = blocked(x, y, z);
    if (b) hits++;
    return b;
  };

  const rows = ['k,px,py,pz,ux,uy,uz,lx,ly,lz,fov'];
  for (let k = 0; k < FRAMES; k++) {
    const stopped = k >= 440 && k < 470;
    const sp = stopped ? 2 : 30 + 22 * Math.sin(0.01 * k);
    const heading = Math.PI / 2 + 0.5 * Math.sin(0.015 * k);
    const slip = 0.25 * Math.sin(0.03 * k);
    const air = k >= 240 && k < 290;
    const dip = k >= 380 && k < 420;
    const hAir = air ? 2.5 * Math.sin(Math.PI * (k - 240) / 50) : 0;
    const vy = air ? 2.5 * Math.PI / 50 * Math.cos(Math.PI * (k - 240) / 50) : 0;
    const car = {
      pos: { x: -50 + 0.4 * k + 3 * Math.sin(0.02 * k), y: dip ? -4.0 : 0.3 + 0.15 * Math.sin(0.05 * k) + hAir, z: 2 * Math.sin(0.011 * k) },
      vel: { x: sp * Math.sin(heading + slip), y: vy, z: sp * Math.cos(heading + slip) },
      speed: sp,
      heading,
      boost: k >= 100 && k < 130 ? 1.5 : 1.0,
      onGround: !air,
    };
    if (k === 0) chase.reset(car);
    if (k === 150) chase.bump(0.8);
    if (k === 200 || k === 330 || k === 480) chase.cycle();
    chase.update(k === 60 || k === 61 ? 0 : DT, car, 60);
    rows.push([k, cam.position.x, cam.position.y, cam.position.z, cam.up.x, cam.up.y, cam.up.z,
      chase.look.x, chase.look.y, chase.look.z, cam.fov].join(','));
  }
  await writeFile(outFile, rows.join('\n') + '\n');
  console.log(`town: ${FRAMES} frames, ${hits} blocked probes -> ${outFile}`);
} finally {
  await rm(work, { recursive: true, force: true });
}
