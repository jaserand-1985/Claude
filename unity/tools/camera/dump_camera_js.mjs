// Runs the three.js stunt-track camera (camera.js ChaseCam) through the same run of car states as CameraCheck.cs, and writes
// the camera each frame as CSV for compare_camera.mjs. The game's modules are copied into a temporary folder first, with
// three.js from the vendored build, so nothing in the repo changes.
//
// Usage (from the repo root):  node unity/tools/camera/dump_camera_js.mjs loom /tmp/camera_loom_js.csv
import { cp, mkdtemp, readFile, rm, writeFile } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
const repo = resolve(here, '..', '..', '..');
const gameJs = join(repo, 'wacky-town-rampage', 'www', 'js');
const vendoredThree = join(repo, 'wacky-town-rampage', 'www', 'lib', 'three.module.min.js');

const trackId = process.argv[2] ?? 'loom';
const outFile = resolve(process.argv[3] ?? join(tmpdir(), `camera_${trackId}_js.csv`));
const FRAMES = 520;
const DT = 1 / 60;

const work = await mkdtemp(join(tmpdir(), 'wt-camera-'));
try {
  for (const file of ['camera.js', 'trackgeo.js', 'util.js', 'stunttracks.js']) {
    const source = await readFile(join(gameJs, file), 'utf8');
    await writeFile(join(work, file), source.replaceAll("from 'three'", "from './three.js'"));
  }
  await cp(vendoredThree, join(work, 'three.js'));
  await writeFile(join(work, 'package.json'), '{"type":"module"}\n');

  const THREE = await import(pathToFileURL(join(work, 'three.js')).href);
  const camera = await import(pathToFileURL(join(work, 'camera.js')).href);
  const trackgeo = await import(pathToFileURL(join(work, 'trackgeo.js')).href);
  const stunt = await import(pathToFileURL(join(work, 'stunttracks.js')).href);

  const tr = trackgeo.buildTrack(stunt.STUNT_TRACKS[trackId], 15);
  // the camera object: only its position, up and fov are read; the town is not used on a stunt track
  const cam = { position: new THREE.Vector3(), up: new THREE.Vector3(0, 1, 0), fov: 60, updateProjectionMatrix() {}, lookAt() {} };
  const chase = new camera.ChaseCam(cam, { solid: null, groundAt: () => ({ h: 0 }) });

  const rows = ['k,px,py,pz,ux,uy,uz,lx,ly,lz,fov'];
  for (let k = 0; k < FRAMES; k++) {
    const s = 60 + k * 20 / 60;
    const air = k >= 240 && k < 300;
    const fell = k >= 420 && k < 470;
    const d = 0.8 * Math.sin(0.02 * k);
    const alpha = 0.15 * Math.sin(0.02 * k + 0.5);
    const F = trackgeo.frameAt(tr, s, {});
    const hAir = air ? 3 * Math.sin(Math.PI * (k - 240) / 60) : 0;
    const vy = air ? 2 * Math.cos(Math.PI * (k - 240) / 60) : 0;
    const h = fell ? 0.6 - 0.01 * (k - 420) * (k - 420) : 0.6 + hAir;
    const ca = Math.cos(alpha), sa = Math.sin(alpha);
    const car = {
      pos: new THREE.Vector3(F.x + F.Bx * d + F.Nx * h, F.y + F.By * d + F.Ny * h, F.z + F.Bz * d + F.Nz * h),
      vel: new THREE.Vector3(F.Tx * 20 + F.Nx * vy, F.Ty * 20 + F.Ny * vy, F.Tz * 20 + F.Nz * vy),
      speed: 20,
      heading: 0,
      boost: k >= 100 && k < 130 ? 1.5 : 1,
      onGround: !air,
    };
    car.trk = {
      tr, s, d, alpha, grounded: !air, fell, off: false, F,
      f: [F.Tx * ca + F.Bx * sa, F.Ty * ca + F.By * sa, F.Tz * ca + F.Bz * sa],
      n: [F.Nx, F.Ny, F.Nz],
    };
    if (k === 0) chase.reset(car);
    if (k === 150) chase.bump(0.8);
    if (k === 200 || k === 330 || k === 480) chase.cycle();
    chase.update(DT, car, 60);
    rows.push([k, cam.position.x, cam.position.y, cam.position.z, cam.up.x, cam.up.y, cam.up.z,
      chase.look.x, chase.look.y, chase.look.z, cam.fov].join(','));
  }
  await writeFile(outFile, rows.join('\n') + '\n');
  console.log(`${trackId}: ${FRAMES} frames -> ${outFile}`);
} finally {
  await rm(work, { recursive: true, force: true });
}
