// Prints input.js's controls for scripted frames of keys and gamepad: the steer, throttle, brake and handbrake of each frame. The frames are
// the same table as TrackCheck --controls (ControlsCheck.cs), so that the two can be compared with diff, from the repository root:
//   node unity/tools/town/dump_controls_js.mjs > /tmp/species/controls_js.txt
//   dotnet run --no-build --project unity/tools/TrackCheck/TrackCheck.csproj -- --controls > /tmp/species/controls_cs.txt
//   diff /tmp/species/controls_js.txt /tmp/species/controls_cs.txt
// input.js and util.js are copied into a temporary folder, so nothing in the repo changes. The browser's window events and the gamepad are
// stand-ins: the frame sets the keys and the gamepad's readings, and then calls update(dt), as the game's loop does.
import { mkdtemp, readFile, rm, writeFile } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
const repo = resolve(here, '..', '..', '..');
const gameJs = join(repo, 'wacky-town-rampage', 'www', 'js');

// [frames, keys held, gamepad [stick x, left trigger, right trigger, A, B, X, right bumper] or null]
const SEGMENTS = [
  [30, ['ArrowLeft'], null],
  [30, ['KeyD'], null],
  [20, ['KeyA', 'KeyD'], null],
  [40, [], null],
  [20, [], [0.6, 0, 0, 0, 0, 0, 0]],
  [10, [], [0.05, 0, 0, 0, 0, 0, 0]],
  [20, ['ArrowLeft'], [-0.9, 0, 0, 0, 0, 0, 0]],
  [20, [], [0, 0, 0.4, 0, 0, 0, 0]],
  [20, ['ArrowUp'], [0, 0.7, 0, 0, 0, 0, 0]],
  [20, ['Space'], [0, 0, 0, 1, 0, 0, 0]],
  [20, [], [0, 0, 0, 0, 0, 1, 0]],
  [20, ['ShiftLeft'], [0.3, 0, 0, 0, 0.3, 0, 1]],
  [10, [], [-0.12, 0, 0, 0, 0, 0, 0]],
  [10, ['KeyD'], [-0.5, 0, 0, 0, 0, 0, 0]],
  [30, [], null],
];

// The standard layout's buttons: 0 A, 1 B, 2 X, 3 Y, 4 left bumper, 5 right bumper, 6 left trigger, 7 right trigger, 9 Start.
function padFrom(v) {
  if (!v) return null;
  const [stick, lt, rt, a, b, x, rb] = v;
  const buttons = [];
  for (let i = 0; i < 10; i++) buttons.push({ value: 0 });
  buttons[0].value = a; buttons[1].value = b; buttons[2].value = x; buttons[5].value = rb; buttons[6].value = lt; buttons[7].value = rt;
  return { connected: true, axes: [stick, 0, 0, 0], buttons };
}

const f = (x) => (Math.abs(x) < 5e-7 ? (0).toFixed(6) : x.toFixed(6));

const work = await mkdtemp(join(tmpdir(), 'wt-controls-'));
try {
  for (const file of ['input.js', 'util.js']) await writeFile(join(work, file), await readFile(join(gameJs, file), 'utf8'));
  await writeFile(join(work, 'package.json'), '{"type":"module"}\n');

  // the browser's parts that input.js touches when it is made and read
  let pads = [null];
  globalThis.addEventListener = () => {};
  Object.defineProperty(globalThis, 'navigator', { value: { getGamepads: () => pads }, configurable: true, writable: true });
  const { Input } = await import(pathToFileURL(join(work, 'input.js')).href);
  const input = new Input(null);

  const dt = 1 / 60;
  const out = [];
  let frame = 0;
  for (const [count, keys, pad] of SEGMENTS) {
    for (let n = 0; n < count; n++, frame++) {
      input.keys.clear();
      for (const k of keys) input.keys.add(k);
      pads = [padFrom(pad)];
      input.update(dt);
      out.push(`frame ${frame} ${f(input.steer)} ${f(input.throttle)} ${f(input.brake)} ${input.handbrake ? 1 : 0}`);
    }
  }
  console.log(out.join('\n'));
} finally {
  await rm(work, { recursive: true, force: true });
}
