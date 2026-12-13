// Prints input.js's touch controls (bindTouch) for the events of touch_script.txt, the same script that TrackCheck --touch (TouchCheck.cs) reads,
// so that the two can be compared with diff, from the repository root:
//   node unity/tools/town/dump_touch_js.mjs > /tmp/species/touch_js.txt
//   dotnet run --no-build --project unity/tools/TrackCheck/TrackCheck.csproj -- --touch > /tmp/species/touch_cs.txt
//   diff /tmp/species/touch_js.txt /tmp/species/touch_cs.txt
// The controls' boxes are style.css's, written out as the layout of the touch controls (the same formulas as TouchPads.Layout). The browser's
// elementFromPoint is a stand-in: it finds the top control at a point, with the rounded shapes. input.js and util.js are copied to a temporary
// folder, so nothing in the repo changes.
import { mkdtemp, readFile, rm, writeFile } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
const repo = resolve(here, '..', '..', '..');
const gameJs = join(repo, 'wacky-town-rampage', 'www', 'js');
const script = join(here, 'touch_script.txt');

// style.css: --u is min(1vh, 0.5vw, 7.5px); the controls are placed from the bottom and the sides, in index.html's order (the later on top)
function layout(W, H, sl, sr, sb) {
  const u = Math.min(H / 100, Math.min(W / 200, 7.5));
  const pad = (name, x, y, size) => ({ name, x, y, w: size, h: size, circle: true, corner: 0 });
  const pedal = (name, x, y, w, h) => ({ name, x, y, w, h, circle: false, corner: 30 });
  return [
    pad('left', 4 * u + sl, 5 * u + sb, 24 * u),
    pad('right', 31 * u + sl, 5 * u + sb, 24 * u),
    pedal('brake', W - (27 * u + sr) - 18 * u, 5 * u + sb, 18 * u, 22 * u),
    pedal('gas', W - (4 * u + sr) - 20 * u, 5 * u + sb, 20 * u, 32 * u),
    pad('drift', W - (27 * u + sr) - 15 * u, 30 * u + sb, 15 * u),
    pad('horn', 21 * u + sl, 33 * u + sb, 12 * u),
    pad('ability', W - (5 * u + sr) - 17 * u, 39 * u + sb, 17 * u),
  ];
}

// the point is in a control's box: a circle across its width for a pad, or a box with rounded corners for a pedal (y counts up from the bottom)
function inside(c, px, py) {
  if (c.circle) {
    const r = c.w / 2, dx = px - (c.x + r), dy = py - (c.y + r);
    return dx * dx + dy * dy <= r * r;
  }
  if (px < c.x || px > c.x + c.w || py < c.y || py > c.y + c.h) return false;
  const rc = Math.min(c.corner, Math.min(c.w, c.h) / 2);
  const cx = Math.max(c.x + rc, Math.min(px, c.x + c.w - rc));
  const cy = Math.max(c.y + rc, Math.min(py, c.y + c.h - rc));
  const ex = px - cx, ey = py - cy;
  return ex * ex + ey * ey <= rc * rc;
}

const flag = (b) => (b ? 1 : 0);

const work = await mkdtemp(join(tmpdir(), 'wt-touch-'));
try {
  for (const file of ['input.js', 'util.js']) await writeFile(join(work, file), await readFile(join(gameJs, file), 'utf8'));
  await writeFile(join(work, 'package.json'), '{"type":"module"}\n');

  let controls = [];
  let view = null;
  // elementFromPoint: the events carry the browser's clientX and clientY, which count from the top left, so y is the view's height less clientY
  globalThis.document = {
    elementFromPoint(clientX, clientY) {
      const x = clientX, y = view.H - clientY;
      for (let i = controls.length - 1; i >= 0; i--) {
        if (inside(controls[i], x, y)) return { closest: () => ({ dataset: { ctl: controls[i].name } }) };
      }
      return null;
    },
    querySelectorAll: () => [],
  };
  const globalHandlers = {};
  globalThis.addEventListener = (type, fn) => { (globalHandlers[type] ||= []).push(fn); };
  const rootHandlers = {};
  const root = { addEventListener(type, fn) { rootHandlers[type] = fn; } };

  const { Input } = await import(pathToFileURL(join(work, 'input.js')).href);
  const input = new Input(root);

  // the browser's pointer events: a pointer down on the root, and the moves and ups on the window
  const at = (id, x, y) => ({ clientX: x, clientY: view.H - y, pointerId: id, preventDefault() {} });
  const down = (id, x, y) => rootHandlers.pointerdown(at(id, x, y));
  const move = (id, x, y) => { for (const fn of globalHandlers.pointermove || []) fn(at(id, x, y)); };
  const up = (id) => { for (const type of ['pointerup', 'pointercancel']) for (const fn of globalHandlers[type] || []) fn({ pointerId: id }); };

  const script0 = (await readFile(script, 'utf8')).split('\n').map((s) => s.trim()).filter((s) => s && !s.startsWith('#'));
  const out = [];
  let frame = 0;
  for (const line of script0) {
    const p = line.split(' ');
    switch (p[0]) {
      case 'v':
        view = { W: +p[1], H: +p[2], sl: +p[3], sr: +p[4], sb: +p[5] };
        controls = layout(view.W, view.H, view.sl, view.sr, view.sb);
        break;
      case 'd': down(+p[1], +p[2], +p[3]); break;
      case 'm': move(+p[1], +p[2], +p[3]); break;
      case 'u': up(+p[1]); break;
      case 'f': {
        const acts = input.take();
        const h = input.held;
        out.push(`frame ${frame} ${flag(h.left)} ${flag(h.right)} ${flag(h.gas)} ${flag(h.brake)} ${flag(h.drift)} ${flag(h.horn)} ${flag(h.ability)} ${flag(acts.includes('horn'))} ${flag(acts.includes('ability'))}`);
        frame++;
        break;
      }
      default: throw new Error(`touch script: unknown line ${line}`);
    }
  }
  console.log(out.join('\n'));
} finally {
  await rm(work, { recursive: true, force: true });
}
