// Prints the minimap (minimap.js) as its canvas calls: the base picture's shapes, then one frame for each of four cars and mark sets.
// The canvases are recording stand-ins. They keep the transform, the styles and the path, and write one line for each paint, in the
// form the C# check prints (Town/Minimap.cs and TrackCheck --minimap). Compare the two outputs with diff, from the repository root:
//   node unity/tools/town/dump_minimap_js.mjs > /tmp/species/minimap_js.txt
//   dotnet run --no-build --project unity/tools/TrackCheck/TrackCheck.csproj -- --minimap > /tmp/species/minimap_cs.txt
//   diff /tmp/species/minimap_js.txt /tmp/species/minimap_cs.txt
// The modules are copied into a temporary folder, with three.js from the vendored build, so nothing in the repo changes.
import { mkdtemp, readdir, readFile, rm, writeFile } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
const repo = resolve(here, '..', '..', '..');
const gameJs = join(repo, 'wacky-town-rampage', 'www', 'js');
const vendoredThree = join(repo, 'wacky-town-rampage', 'www', 'lib', 'three.module.min.js');

// numbers as the C# check writes them: nine decimals
const N = (x) => (x + 0).toFixed(9);
const dashText = (d) => (d.length ? d.join(',') : 'none');

// a path as text: an arc is a circle, a round rectangle is an rrect, and any other path is a poly with its closed flag
function pathText(path) {
  const arc = path.find((e) => e.t === 'arc');
  if (arc) return `circle ${N(arc.x)} ${N(arc.y)} ${N(arc.r)}`;
  const rr = path.find((e) => e.t === 'rr');
  if (rr) return `rrect ${N(rr.x)} ${N(rr.y)} ${N(rr.w)} ${N(rr.h)} r=${N(rr.r)}`;
  const closed = path.some((e) => e.t === 'z') ? 1 : 0;
  const pts = path.filter((e) => e.t === 'm' || e.t === 'l').map((p) => `${N(p.x)},${N(p.y)}`);
  return `poly closed=${closed} ${pts.join(' ')}`;
}

// a canvas context that keeps the transform, the styles, the path and the saved states, and writes each paint to `lines`
function recorder(lines) {
  const st = { fillStyle: '#000000', strokeStyle: '#000000', lineWidth: 1, lineCap: 'butt', dash: [] };
  let m = [1, 0, 0, 1, 0, 0];
  let stack = [];
  let path = [];
  return {
    get fillStyle() { return st.fillStyle; },
    set fillStyle(v) { st.fillStyle = v; },
    get strokeStyle() { return st.strokeStyle; },
    set strokeStyle(v) { st.strokeStyle = v; },
    get lineWidth() { return st.lineWidth; },
    set lineWidth(v) { st.lineWidth = v; },
    get lineCap() { return st.lineCap; },
    set lineCap(v) { st.lineCap = v; },
    setTransform(a, b, c, d, e, f) { m = [a, b, c, d, e, f]; },
    save() { stack.push(m.slice()); },
    restore() { m = stack.pop() || [1, 0, 0, 1, 0, 0]; },
    translate(x, y) { m = [m[0], m[1], m[2], m[3], m[0] * x + m[2] * y + m[4], m[1] * x + m[3] * y + m[5]]; },
    rotate(t) {
      const c = Math.cos(t), s = Math.sin(t);
      m = [m[0] * c + m[2] * s, m[1] * c + m[3] * s, m[0] * -s + m[2] * c, m[1] * -s + m[3] * c, m[4], m[5]];
    },
    scale(x, y) { m = [m[0] * x, m[1] * x, m[2] * y, m[3] * y, m[4], m[5]]; },
    setLineDash(d) { st.dash = d.slice(); },
    beginPath() { path = []; },
    moveTo(x, y) { path.push({ t: 'm', x, y }); },
    lineTo(x, y) { path.push({ t: 'l', x, y }); },
    closePath() { path.push({ t: 'z' }); },
    arc(x, y, r) { path.push({ t: 'arc', x, y, r }); },
    roundRect(x, y, w, h, r) { path.push({ t: 'rr', x, y, w, h, r }); },
    clip() { lines.push(`clip ${pathText(path)}`); },
    fill() { lines.push(`fill ${st.fillStyle} ${pathText(path)}`); },
    stroke() {
      lines.push(`stroke ${st.strokeStyle} lw=${N(st.lineWidth)} cap=${st.lineCap} dash=${dashText(st.dash)} ${pathText(path)}`);
    },
    fillRect(x, y, w, h) { lines.push(`fillrect ${N(x)} ${N(y)} ${N(w)} ${N(h)} fill=${st.fillStyle}`); },
    strokeRect(x, y, w, h) { lines.push(`strokerect ${N(x)} ${N(y)} ${N(w)} ${N(h)} lw=${N(st.lineWidth)} stroke=${st.strokeStyle}`); },
    clearRect(x, y, w, h) { lines.push(`clearrect ${N(x)} ${N(y)} ${N(w)} ${N(h)}`); },
    drawImage(img, dx, dy) {
      lines.push(`transform ${m.map((v) => N(v)).join(' ')}`);
      lines.push(`drawimage ${N(dx)} ${N(dy)}`);
    },
  };
}

// a canvas element: its context writes to `lines`, and its css width is what getBoundingClientRect reports
function fakeCanvas(lines, cssWidth = 0) {
  const ctx = recorder(lines);
  return {
    width: 0,
    height: 0,
    getContext: () => ctx,
    getBoundingClientRect: () => ({ width: cssWidth, height: cssWidth }),
  };
}

const work = await mkdtemp(join(tmpdir(), 'wt-minimap-'));
try {
  for (const file of await readdir(gameJs)) {
    if (!file.endsWith('.js') || file === 'main.js' || file === 'render.js') continue;
    const source = (await readFile(join(gameJs, file), 'utf8')).replaceAll("from 'three'", "from './three.js'");
    await writeFile(join(work, file), source);
  }
  await writeFile(join(work, 'three.js'), await readFile(vendoredThree, 'utf8'));
  await writeFile(join(work, 'package.json'), '{"type":"module"}\n');
  const THREE = await import(pathToFileURL(join(work, 'three.js')).href);
  const { Town } = await import(pathToFileURL(join(work, 'town.js')).href);
  const { Minimap } = await import(pathToFileURL(join(work, 'minimap.js')).href);

  // the town, built as main.js builds it, so the landmarks are there for the map
  const town = new Town(7);
  town.build(new THREE.Scene(), new THREE.MeshStandardMaterial(), 'high');

  // minimap.js makes its base picture on a canvas of its own (document.createElement) and draws the frames on the one it is given
  const baseLines = [];
  const frameLines = [];
  globalThis.window = { devicePixelRatio: 1 };
  globalThis.document = { createElement: () => fakeCanvas(baseLines) };
  const map = new Minimap(fakeCanvas(frameLines, 150), town);

  const out = [];
  out.push('base', ...baseLines);

  const M = (x, z, kind, color) => (color ? { x, z, kind, color } : { x, z, kind });
  const scenes = [
    {
      x: -30, z: 3, heading: Math.PI / 2, t: 1.0,
      marks: [M(-20, 5, 'button'), M(-30, 3, 'button'), M(300, 300, 'button'), M(10, -40, 'cop'), M(-100, 80, 'cop'), M(0, 0, 'nothing')],
    },
    {
      x: 120, z: -45, heading: 2.7, t: 1.3,
      marks: [M(125, -50, 'cp'), M(140, -60, 'cp2'), M(110, -40, 'rival', '#3d7fd9'), M(400, 0, 'rival'), M(100, -20, 'cop'), M(119, -44, 'button'), M(-90, -200, 'cp')],
    },
    { x: 0, z: 0, heading: -1.2, t: 0.2, marks: [] },
    {
      x: -200, z: -200, heading: 0, t: 5.5,
      marks: [M(-190, -190, 'cop'), M(-200, -150, 'cp2'), M(-260, -280, 'button'), M(-200, -200, 'rival', '#f2c14e')],
    },
  ];
  scenes.forEach((s, i) => {
    out.push(`frame ${i}`);
    map.draw({ pos: { x: s.x, z: s.z }, heading: s.heading }, s.marks, s.t);
    out.push(...frameLines.splice(0));
  });
  process.stdout.write(`${out.join('\n')}\n`);
} finally {
  await rm(work, { recursive: true, force: true });
}
