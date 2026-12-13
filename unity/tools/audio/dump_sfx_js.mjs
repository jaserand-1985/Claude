// Runs audio.js's Sfx through a fixed scenario, with a mock AudioContext that writes every call to the context and to its
// AudioParams as one line, in the format WackyTown.WebAudio uses (AudioContext.Log). The same scenario is in SfxCheck.cs
// (TrackCheck --sfx), so the two logs can be compared with diff. Math.random is seeded (mulberry32, the same generator as
// SfxCheck.cs), and the timers are run by the mock's clock. The game's modules are copied into a temporary folder first, so
// nothing in the repo changes.
//
// Usage (from the repo root):  node unity/tools/audio/dump_sfx_js.mjs /tmp/sfx_js.log
import { mkdtemp, readFile, rm, writeFile } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
const repo = resolve(here, '..', '..', '..');
const gameJs = join(repo, 'wacky-town-rampage', 'www', 'js');
const outFile = resolve(process.argv[2] ?? join(tmpdir(), 'sfx_js.log'));

const DT = 0.02;
const FRAMES = 900;
const SAMPLE_RATE = 48000;

// the same number formatting as AudioContext.F in WebAudio.cs: six decimals, and no minus sign on zero
const F = (x) => (x + 0).toFixed(6);

// mulberry32, the same generator as Mulberry32 in SfxCheck.cs
function mulberry32(seed) {
  let a = seed >>> 0;
  return () => {
    a = (a + 0x6d2b79f5) | 0;
    let t = Math.imul(a ^ (a >>> 15), 1 | a);
    t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}

const lines = [];
const log = (line) => lines.push(line);

class Param {
  constructor(name) {
    this.name = name;
    this.v = 0;
  }
  get value() {
    return this.v;
  }
  set value(x) {
    this.v = x;
    log(`${this.name}.value=${F(x)}`);
  }
  setValueAtTime(x, t) {
    log(`${this.name}.setValueAtTime(${F(x)},${F(t)})`);
  }
  linearRampToValueAtTime(x, t) {
    log(`${this.name}.linearRampToValueAtTime(${F(x)},${F(t)})`);
  }
  exponentialRampToValueAtTime(x, t) {
    log(`${this.name}.exponentialRampToValueAtTime(${F(x)},${F(t)})`);
  }
  setTargetAtTime(x, t, tc) {
    log(`${this.name}.setTargetAtTime(${F(x)},${F(t)},${F(tc)})`);
  }
  cancelScheduledValues(t) {
    log(`${this.name}.cancelScheduledValues(${F(t)})`);
  }
}

class Node {
  constructor(id) {
    this.id = id;
  }
  connect(to) {
    log(`connect ${this.id} ${to instanceof Param ? to.name : to.id}`);
    return to;
  }
  disconnect() {
    log(`disconnect ${this.id}`);
  }
}

class GainNode extends Node {
  constructor(id) {
    super(id);
    this.gain = new Param(`${id}.gain`);
  }
}

class OscillatorNode extends Node {
  constructor(id) {
    super(id);
    this.frequency = new Param(`${id}.frequency`);
    this.detune = new Param(`${id}.detune`);
    this.kind = 'sine';
  }
  get type() {
    return this.kind;
  }
  set type(v) {
    this.kind = v;
    log(`${this.id}.type=${v}`);
  }
  setPeriodicWave(w) {
    log(`${this.id}.setPeriodicWave(${w.id})`);
  }
  start(t = 0) {
    log(`${this.id}.start(${F(t)})`);
  }
  stop(t = 0) {
    log(`${this.id}.stop(${F(t)})`);
  }
}

class BufferSourceNode extends Node {
  constructor(id) {
    super(id);
    this.playbackRate = new Param(`${id}.playbackRate`);
    this.bufferValue = null;
    this.loopValue = false;
  }
  get buffer() {
    return this.bufferValue;
  }
  set buffer(b) {
    this.bufferValue = b;
    log(`${this.id}.buffer=${b.id}`);
  }
  get loop() {
    return this.loopValue;
  }
  set loop(v) {
    this.loopValue = v;
    log(`${this.id}.loop=${v ? 'true' : 'false'}`);
  }
  start(t = 0, offset = 0) {
    log(`${this.id}.start(${F(t)},${F(offset)})`);
  }
  stop(t = 0) {
    log(`${this.id}.stop(${F(t)})`);
  }
}

class BiquadFilterNode extends Node {
  constructor(id) {
    super(id);
    this.frequency = new Param(`${id}.frequency`);
    this.Q = new Param(`${id}.Q`);
    this.gain = new Param(`${id}.gain`);
    this.kind = 'lowpass';
  }
  get type() {
    return this.kind;
  }
  set type(v) {
    this.kind = v;
    log(`${this.id}.type=${v}`);
  }
}

class WaveShaperNode extends Node {
  get curve() {
    return this.curveValue;
  }
  set curve(c) {
    this.curveValue = c;
    log(`${this.id}.curve=${c.length}`);
  }
}

class DynamicsCompressorNode extends Node {
  constructor(id) {
    super(id);
    this.threshold = new Param(`${id}.threshold`);
    this.knee = new Param(`${id}.knee`);
    this.ratio = new Param(`${id}.ratio`);
    this.attack = new Param(`${id}.attack`);
    this.release = new Param(`${id}.release`);
  }
}

class MockContext {
  constructor() {
    this.sampleRate = SAMPLE_RATE;
    this.currentTime = 0;
    this.state = 'running';
    this.nextId = 0;
    this.destination = { id: 'destination' };
  }
  newId(prefix) {
    this.nextId++;
    return `${prefix}${this.nextId}`;
  }
  createOscillator() {
    const n = new OscillatorNode(this.newId('o'));
    log(`create oscillator ${n.id}`);
    return n;
  }
  createGain() {
    const n = new GainNode(this.newId('g'));
    log(`create gain ${n.id}`);
    return n;
  }
  createBiquadFilter() {
    const n = new BiquadFilterNode(this.newId('f'));
    log(`create biquad ${n.id}`);
    return n;
  }
  createWaveShaper() {
    const n = new WaveShaperNode(this.newId('w'));
    log(`create shaper ${n.id}`);
    return n;
  }
  createBufferSource() {
    const n = new BufferSourceNode(this.newId('s'));
    log(`create source ${n.id}`);
    return n;
  }
  createDynamicsCompressor() {
    const n = new DynamicsCompressorNode(this.newId('c'));
    log(`create compressor ${n.id}`);
    return n;
  }
  createBuffer(channels, length) {
    const id = this.newId('b');
    log(`create buffer ${id} ${length}`);
    const data = new Float32Array(length);
    return { id, length, getChannelData: () => data };
  }
  createPeriodicWave(re, im, opts) {
    const id = this.newId('p');
    const raw = opts && opts.disableNormalization ? ' raw' : '';
    log(`create periodic ${id} ${re.length - 1}${raw}`);
    return { id };
  }
  resume() {
    this.state = 'running';
    log('resume');
  }
  suspend() {
    this.state = 'suspended';
    log('suspend');
  }
}

// the timers audio.js uses: setTimeout runs its function when the mock's clock reaches it (ties in order of creation)
const timers = [];
let timerId = 0;
function fireDue(ctx) {
  for (;;) {
    let best = -1;
    for (let k = 0; k < timers.length; k++) {
      const t = timers[k];
      if (t.due > ctx.currentTime) continue;
      if (best < 0 || t.due < timers[best].due || (t.due === timers[best].due && t.id < timers[best].id)) best = k;
    }
    if (best < 0) return;
    const [t] = timers.splice(best, 1);
    log(`fire ${t.id}`);
    t.fn();
  }
}

// the scenario's cars: arithmetic only, so the numbers are the same in both languages
function carAt(f) {
  if (f < 150) return { type: 'jumper', spec: { top: 35 }, speed: 2 + f * 0.2, throttle: 1, brake: 0, onGround: true, slip: 2, freeRev: 0, dmg: 0 };
  if (f < 300) return { type: 'zippy', spec: { top: 60 }, speed: 30 + (f - 150) * 0.1, throttle: f < 200 ? 0.9 : 0.3, brake: 0, onGround: f % 7 !== 0, slip: (f % 5) * 2.5, freeRev: 0, dmg: 0 };
  if (f < 400) return { type: 'sundae', spec: { top: 40 }, speed: f < 330 ? 12 : f < 360 ? -2 : 8, throttle: 0.4, brake: f >= 300 && f < 320 ? 0.8 : 0, onGround: true, slip: 1, freeRev: 0, dmg: 0 };
  if (f < 500) return { type: 'hotdog', spec: { top: 45 }, speed: 20, throttle: f < 420 ? 0.95 : f < 430 ? 0.05 : 0.5, brake: 0, onGround: f < 470, slip: 7, freeRev: 0, dmg: f >= 445 && f < 460 ? 0.9 : 0 };
  return null;
}

function events(sfx, f) {
  if (f === 100) sfx.hit('jumper', 9);
  if (f === 160) sfx.land('zippy', 9);
  if (f === 220) sfx.hit('zippy', 12);
  if (f === 340) sfx.land('sundae', 12);
  if (f === 490) sfx.hit('hotdog', 6);
  if (f === 560) sfx.showcase('police');
  if (f === 600) sfx.sirenLevel(0.8);
  if (f === 610) { sfx.coin(); sfx.beep(true); sfx.fanfare(true); }
  if (f === 612) { sfx.fanfare(false); sfx.fail(); sfx.chime(); sfx.click(); }
  if (f === 614) { sfx.splash(); sfx.pop(); sfx.bell(0.8); sfx.honk(20, 2); sfx.honk(80, 3); }
  if (f === 616) { sfx.rip(0.7); sfx.fall(); sfx.wreck(0.9); sfx.squeak(1.2); sfx.eek(0.9); sfx.smash(true); sfx.smash(false); sfx.thump(20); }
  if (f === 618) { sfx.boing(10); sfx.land('jumper', 9); sfx.land('zippy', 9); sfx.land('sundae', 9); sfx.land('hotdog', 9); sfx.land('other', 9); }
  if (f === 620) { sfx.hit('jumper', 9); sfx.hit('zippy', 3); sfx.hit('sundae', 9); sfx.hit('hotdog', 6); sfx.hit('other', 4); }
  if (f === 622) { sfx.ability('jump', 1); sfx.ability('nitro', 0.8); sfx.ability('grip', 1); sfx.ability('shock', 0.5); }
  if (f === 624) { for (const t of ['sundae', 'jumper', 'zippy', 'hotdog', 'police', 'other']) sfx.horn(t); }
  if (f === 630) sfx.sirenLevel(0);
  if (f === 700) sfx.setMusic(false);
  if (f === 720) sfx.setMusic(true);
  if (f === 740) sfx.musicVolume(0.2);
  if (f === 760) sfx.setEnabled(false);
  if (f === 780) sfx.setEnabled(true);
  if (f === 800) sfx.suspend(true);
  if (f === 820) sfx.suspend(false);
  if (f === 850) sfx.init(ctx);
  if (f === 870) { sfx.noise(0.1, 0.2, 'lowpass', 500, 100); sfx.osc('sine', 300, 300, 0.2, 0.1); }
}

let ctx;

const work = await mkdtemp(join(tmpdir(), 'wt-sfx-'));
try {
  for (const file of ['audio.js', 'util.js']) {
    await writeFile(join(work, file), await readFile(join(gameJs, file), 'utf8'));
  }
  await writeFile(join(work, 'package.json'), '{"type":"module"}\n');
  const { Sfx } = await import(pathToFileURL(join(work, 'audio.js')).href);

  // a browser has a window; audio.js looks for an AudioContext constructor on it (only when none is passed)
  globalThis.window = {};
  Math.random = mulberry32(12345);
  globalThis.setTimeout = (fn, ms) => {
    timerId++;
    timers.push({ id: timerId, due: ctx.currentTime + ms / 1000, fn });
    log(`timeout ${timerId} ${ms}`);
    return timerId;
  };
  globalThis.clearTimeout = (id) => {
    const k = timers.findIndex((t) => t.id === id);
    if (k >= 0) {
      timers.splice(k, 1);
      log(`clear ${id}`);
    }
  };

  ctx = new MockContext();
  const sfx = new Sfx();
  sfx.init(ctx);
  sfx.setEnabled(true);
  sfx.setMusic(true);
  sfx.musicVolume(0.4);
  for (let f = 0; f < FRAMES; f++) {
    ctx.currentTime = f * DT;
    fireDue(ctx);
    if (f % 2 === 0) sfx.schedule();
    const car = carAt(f);
    sfx.drive(car, car !== null, DT);
    events(sfx, f);
  }
  await writeFile(outFile, lines.join('\n') + '\n');
  console.log(`wrote ${lines.length} lines to ${outFile}`);
} finally {
  await rm(work, { recursive: true, force: true });
}
