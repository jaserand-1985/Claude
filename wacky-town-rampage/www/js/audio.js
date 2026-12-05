// Every sound is synthesised on the fly with Web Audio: a toy engine, tyre squeal, soft plush
// thumps, boings, squeaks, clown horns, sirens, chimes and a cheerful little tune.
import { clamp } from './util.js';

const midi = (n) => 440 * Math.pow(2, (n - 69) / 12);
const N = { C4: 60, D4: 62, E4: 64, F4: 65, G4: 67, A4: 69, B4: 71, C5: 72, D5: 74, E5: 76, F5: 77, G5: 79, A5: 81, B5: 83, C6: 84 };
// an original bouncy tune: [eighth-note step, note, length in eighths]
const MELODY = (() => {
  const bars = [
    ['E5', 'G5', 'A5', 'G5', 'E5', '-', 'C5', 'D5'],
    ['E5', '-', '-', 'C5', 'A4', '-', '-', '-'],
    ['F5', 'A5', 'C6', 'A5', 'F5', '-', 'G5', 'A5'],
    ['G5', '-', '-', '-', 'D5', 'E5', 'F5', 'D5'],
    ['E5', 'G5', 'A5', 'G5', 'E5', '-', 'C6', 'B5'],
    ['A5', '-', 'G5', 'E5', 'C5', '-', 'D5', 'E5'],
    ['F5', 'E5', 'D5', 'C5', 'B4', '-', 'D5', '-'],
    ['C5', '-', 'G4', '-', 'C5', '-', '-', '-']
  ];
  const out = [];
  bars.forEach((b, bi) => b.forEach((n, k) => {
    if (n === '-') { if (out.length) out[out.length - 1][2]++; return; }
    out.push([bi * 8 + k, N[n], 1]);
  }));
  return out;
})();
const CHORDS = [[48, 52, 55], [45, 48, 52], [41, 45, 48], [43, 47, 50], [48, 52, 55], [45, 48, 52], [41, 45, 48, 43, 47, 50], [48, 52, 55]];

// Each car's engine: gearbox size, idle and redline pitch (Hz), how much square-wave sub and gear whine it has,
// how putt-putty the idle is, filter resonance and brightness, and its quirks: a turbo whistle with a blow-off
// (Zippity), a lumpy V8 idle that pops on the overrun (Hot Dogger), air brakes (Sundae Supreme).
export const ENGINES = {
  jumper: { gears: 7, idle: 64, red: 232, sub: 0.35, whine: 0.05, putt: 0.6, puttDiv: 5, q: 4, bright: 1 },
  zippy: { gears: 10, idle: 80, red: 330, sub: 0.16, whine: 0.1, putt: 0.25, puttDiv: 6, q: 7, bright: 1.4, turbo: true },
  sundae: { gears: 6, idle: 38, red: 140, sub: 0.8, whine: 0.012, putt: 0.75, puttDiv: 3.5, q: 3, bright: 0.65, airbrake: true },
  hotdog: { gears: 8, idle: 46, red: 198, sub: 0.6, whine: 0.03, putt: 0.6, puttDiv: 4, q: 5, bright: 0.85, lope: true, pops: true },
  police: { gears: 6, idle: 56, red: 205, sub: 0.4, whine: 0.04, putt: 0.4, puttDiv: 5, q: 4, bright: 1 }
};

// Engine note for a car: a slow putt-putt idle, then the revs sweep up through each gear and drop back at every
// upshift, each gear singing a little higher than the last. The throttle revs it on its own too: a blip at a
// standstill, free revving in the air, a flare when the wheels spin. st keeps the gear, the smoothed pitch and
// the shift timer between frames.
export function engineNote(car, st, dt) {
  const E = ENGINES[car.type] || ENGINES.jumper, s0 = car.spec || {};
  const top = (s0.top || 35) * (car.topMul || 1);
  const N = E.gears, q = Math.pow(1.7 / (N + 1), 1 / (N - 1)); // gear ratios step by q; first gear tops out at 1.7/(N+1)
  const redAt = (k) => Math.pow(q, N - 1 - k);                // fraction of top speed where gear k hits the redline
  const sp = Math.abs(car.speed), thr = car.throttle || 0, x = sp / top;
  let g = st.gearIdx || 0;
  if (g >= N) g = N - 1;
  while (g < N - 1 && x > redAt(g) * 0.97) g++;
  while (g > 0 && x < redAt(g - 1) * 0.72) g--;
  if (g > (st.gearIdx || 0)) { st.shiftT = 0.15; st.upshifted = true; }
  st.gearIdx = g;
  st.shiftT = Math.max(0, (st.shiftT || 0) - dt);
  let rpm = x / redAt(g);
  if (!car.onGround) st.air = clamp((st.air ?? rpm) + (thr - 0.4) * dt * 1.6, rpm * 0.8, 1.05);
  else st.air = null;
  if (st.air != null) rpm = Math.max(rpm, st.air);
  rpm = Math.max(rpm, thr * (1 - Math.min(x * 5, 1)) * 0.5, car.onGround ? clamp((car.slip - 4) / 10, 0, 0.35) : 0);
  rpm = clamp(rpm, 0, 1.08);
  const red = E.red * (0.8 + 0.2 * g / (N - 1));
  const want = (E.idle + (red - E.idle) * rpm) * (st.shiftT > 0 ? 0.94 : 1);
  const f = st.m == null ? want : st.m + (want - st.m) * Math.min(1, dt * (want < st.m ? 14 : 9));
  st.m = f;
  const r = clamp((f - E.idle) / (E.red - E.idle), 0, 1);       // 0 at idle, 1 at the redline
  const shift = st.shiftT > 0 ? 0.5 : 1;
  const lope = E.lope ? 1 + 0.4 * Math.sin((st.lt = (st.lt || 0) + dt) * 2.6) * (1 - r) : 1;
  return {
    f, rpm: r, gear: g + 1,
    cutoff: (320 + 1500 * r + 700 * thr) * E.bright,
    gain: (0.07 + 0.06 * r + 0.07 * thr) * shift,
    putt: E.putt * (1 - r) * (1 - r) + 0.06,
    puttHz: (f / E.puttDiv) * lope,
    sub: E.sub,
    q: E.q,
    whine: (E.whine * 0.3 + E.whine * r * (0.4 + 0.6 * thr)) * shift,
    turbo: E.turbo ? clamp(r * 1.4 - 0.4, 0, 1) * thr : 0
  };
}

export class Sfx {
  constructor() {
    this.ctx = null; this.enabled = true; this.musicOn = true; this.vol = 0.85;
    this.gearIdx = 0;
  }
  init() {
    if (this.ctx) { if (this.ctx.state === 'suspended') this.ctx.resume(); return; }
    const AC = window.AudioContext || window.webkitAudioContext;
    if (!AC) return;
    const c = this.ctx = new AC();
    this.master = c.createGain(); this.master.gain.value = this.enabled ? this.vol : 0;
    const comp = c.createDynamicsCompressor(); comp.threshold.value = -16; comp.ratio.value = 5; comp.attack.value = 0.004; comp.release.value = 0.2;
    this.master.connect(comp); comp.connect(c.destination);
    this.bus = c.createGain(); this.bus.connect(this.master);
    this.mbus = c.createGain(); this.mbus.gain.value = this.musicOn ? 0.3 : 0; this.mbus.connect(this.master);
    const nb = c.createBuffer(1, c.sampleRate * 2, c.sampleRate), d = nb.getChannelData(0);
    for (let i = 0; i < d.length; i++) d[i] = Math.random() * 2 - 1;
    this.noiseBuf = nb;
    // engine: a sawtooth growl and a square sub through a resonant low-pass, plus a triangle whine an octave up
    // that small phone speakers can carry, all pumped by a putt-putt wobble
    this.eF = c.createBiquadFilter(); this.eF.type = 'lowpass'; this.eF.Q.value = 4; this.eF.frequency.value = 600;
    this.eG = c.createGain(); this.eG.gain.value = 0;
    this.e1 = c.createOscillator(); this.e1.type = 'sawtooth';
    this.e2 = c.createOscillator(); this.e2.type = 'square';
    this.e3 = c.createOscillator(); this.e3.type = 'triangle';
    const g2 = this.subG = c.createGain(); g2.gain.value = 0.4; this.wG = c.createGain(); this.wG.gain.value = 0;
    this.e1.connect(this.eF); this.e2.connect(g2); g2.connect(this.eF); this.e3.connect(this.wG); this.wG.connect(this.eG);
    this.eF.connect(this.eG); this.eG.connect(this.bus);
    for (const o of [this.e1, this.e2, this.e3]) { o.frequency.value = 50; o.start(); }
    this.lfo = c.createOscillator(); this.lfo.frequency.value = 14; this.lfoG = c.createGain(); this.lfoG.gain.value = 0;
    this.lfo.connect(this.lfoG); this.lfoG.connect(this.eG.gain); this.lfo.start();
    // Zippity's turbo: a breathy whistle that rises with boost
    this.tOsc = c.createOscillator(); this.tOsc.type = 'sine'; this.tOsc.frequency.value = 1800;
    this.tG = c.createGain(); this.tG.gain.value = 0; this.tOsc.connect(this.tG); this.tG.connect(this.bus); this.tOsc.start();
    // tyre squeal and wind: filtered noise loops
    const loop = (type, f, q) => { const s = c.createBufferSource(); s.buffer = nb; s.loop = true; const fl = c.createBiquadFilter(); fl.type = type; fl.frequency.value = f; fl.Q.value = q; const g = c.createGain(); g.gain.value = 0; s.connect(fl); fl.connect(g); g.connect(this.bus); s.start(); return { g, fl }; };
    this.sq = loop('bandpass', 1900, 7);
    this.wind = loop('lowpass', 420, 0.7);
    // siren: nee-naw
    this.sOsc = c.createOscillator(); this.sOsc.type = 'triangle'; this.sOsc.frequency.value = 760;
    this.sLfo = c.createOscillator(); this.sLfo.type = 'square'; this.sLfo.frequency.value = 1.15;
    const sl = c.createGain(); sl.gain.value = 150; this.sLfo.connect(sl); sl.connect(this.sOsc.frequency);
    this.sG = c.createGain(); this.sG.gain.value = 0; this.sOsc.connect(this.sG); this.sG.connect(this.bus);
    this.sOsc.start(); this.sLfo.start();
    this.step = 0; this.nextT = c.currentTime + 0.1;
    this.timer = setInterval(() => this.schedule(), 40);
  }
  setEnabled(on) { this.enabled = on; if (this.master) this.master.gain.setTargetAtTime(on ? this.vol : 0, this.ctx.currentTime, 0.05); }
  setMusic(on) { this.musicOn = on; if (this.mbus) this.mbus.gain.setTargetAtTime(on ? this.musicLevel ?? 0.3 : 0, this.ctx.currentTime, 0.2); }
  musicVolume(v) { this.musicLevel = v; if (this.mbus && this.musicOn) this.mbus.gain.setTargetAtTime(v, this.ctx.currentTime, 0.4); }
  suspend(s) { if (!this.ctx) return; if (s) this.ctx.suspend(); else this.ctx.resume(); }

  // ---- continuous sounds, call every frame
  drive(car, on, dt) {
    if (!this.ctx) return;
    const t = this.ctx.currentTime;
    if (!on || !car) { this.eG.gain.setTargetAtTime(0, t, 0.1); this.lfoG.gain.setTargetAtTime(0, t, 0.1); this.tG.gain.setTargetAtTime(0, t, 0.05); this.sq.g.gain.setTargetAtTime(0, t, 0.05); this.wind.g.gain.setTargetAtTime(0, t, 0.2); return; }
    if (car.type !== this.engType) { this.engType = car.type; this.gearIdx = 0; this.m = null; }
    const e = engineNote(car, this, dt);
    this.f = e.f; this.rev = e.rpm; this.gear = e.gear;
    this.e1.frequency.setTargetAtTime(e.f, t, 0.03); this.e2.frequency.setTargetAtTime(e.f * 0.5, t, 0.03); this.e3.frequency.setTargetAtTime(e.f * 2, t, 0.03);
    this.lfo.frequency.setTargetAtTime(e.puttHz, t, 0.05);
    this.eF.frequency.setTargetAtTime(e.cutoff, t, 0.05);
    this.eF.Q.setTargetAtTime(e.q, t, 0.1);
    this.subG.gain.setTargetAtTime(e.sub, t, 0.1);
    this.eG.gain.setTargetAtTime(e.gain, t, 0.04);
    this.lfoG.gain.setTargetAtTime(e.gain * e.putt, t, 0.05);
    this.wG.gain.setTargetAtTime(e.whine, t, 0.05);
    this.tOsc.frequency.setTargetAtTime(1500 + 2600 * e.rpm, t, 0.08);
    this.tG.gain.setTargetAtTime(e.turbo * 0.022, t, 0.08);
    // quirks: a turbo blow-off on upshifts, pops when a V8 comes off the throttle, air brakes on a big truck
    const E = ENGINES[car.type] || {}, thr = car.throttle || 0;
    if (this.upshifted) { this.upshifted = false; if (E.turbo && thr > 0.5 && e.gear > 2) this.noise(0.22, 0.05, 'highpass', 4200, 2600); }
    if (E.pops && (this.lastThr || 0) > 0.7 && thr < 0.1 && e.rpm > 0.45) for (let k = 0; k < 4; k++) this.noise(0.035, 0.09, 'bandpass', 500 + Math.random() * 500, 300, 0.05 + k * (0.06 + Math.random() * 0.07), 2);
    if (E.airbrake && !(this.lastBrk > 0.5) && (car.brake || 0) > 0.5 && Math.abs(car.speed) > 12) this.noise(0.55, 0.06, 'highpass', 3800, 3000, 0.08);
    this.lastThr = thr; this.lastBrk = car.brake || 0;
    const sp = Math.abs(car.speed);
    const slip = car.onGround ? clamp((car.slip - 3.2) / 6, 0, 1) : 0;
    this.sq.g.gain.setTargetAtTime(slip * 0.18, t, 0.04);
    this.sq.fl.frequency.setTargetAtTime(1600 + sp * 12, t, 0.1);
    this.wind.g.gain.setTargetAtTime(clamp(sp / 45, 0, 1) * 0.1 + (car.onGround ? 0 : 0.05), t, 0.2);
  }
  sirenLevel(v) { if (this.ctx) this.sG.gain.setTargetAtTime(v * 0.09, this.ctx.currentTime, 0.1); }

  // ---- one-shots
  env(node, t, a, peak, dur) { const g = this.ctx.createGain(); g.gain.setValueAtTime(0.0001, t); g.gain.exponentialRampToValueAtTime(peak, t + a); g.gain.exponentialRampToValueAtTime(0.0001, t + dur); node.connect(g); g.connect(this.bus); return g; }
  osc(type, f0, f1, dur, peak, delay = 0, a = 0.005) {
    if (!this.ctx) return;
    const t = this.ctx.currentTime + delay, o = this.ctx.createOscillator();
    o.type = type; o.frequency.setValueAtTime(f0, t); if (f1 !== f0) o.frequency.exponentialRampToValueAtTime(f1, t + dur * 0.9);
    this.env(o, t, a, peak, dur); o.start(t); o.stop(t + dur + 0.05);
    return o;
  }
  noise(dur, peak, type, f0, f1, delay = 0, q = 1) {
    if (!this.ctx) return;
    const t = this.ctx.currentTime + delay, s = this.ctx.createBufferSource();
    s.buffer = this.noiseBuf; s.playbackRate.value = 0.7 + Math.random() * 0.6;
    const fl = this.ctx.createBiquadFilter(); fl.type = type; fl.Q.value = q; fl.frequency.setValueAtTime(f0, t); fl.frequency.exponentialRampToValueAtTime(f1, t + dur);
    s.connect(fl); this.env(fl, t, 0.004, peak, dur);
    s.start(t, Math.random() * 1.5); s.stop(t + dur + 0.05);
  }
  thump(s) { const k = clamp(s / 18, 0.15, 1); this.osc('sine', 120, 42, 0.22, 0.5 * k); this.noise(0.14, 0.25 * k, 'lowpass', 900, 200); }
  smash(big) { this.osc('sine', 160, 60, 0.2, 0.35); this.noise(0.2, 0.22, 'bandpass', 1400, 600, 0, 2); this.osc('triangle', 500 + Math.random() * 300, 1200, 0.12, 0.08, 0.03); if (big) this.noise(0.35, 0.12, 'highpass', 3000, 1500, 0.05); }
  boing(s) { const k = clamp(s / 14, 0.2, 1); const o = this.osc('sine', 140, 330, 0.36, 0.28 * k); if (o) { const l = this.ctx.createOscillator(), g = this.ctx.createGain(); l.frequency.value = 22; g.gain.value = 40; l.connect(g); g.connect(o.frequency); l.start(); l.stop(this.ctx.currentTime + 0.4); } this.thump(s * 0.6); }
  eek(v = 1) { this.osc('sine', 950 * v, 1600 * v, 0.16, 0.08); this.osc('sine', 1600 * v, 1100 * v, 0.12, 0.06, 0.14); }
  squeak(v = 1) { this.osc('square', 700 * v, 1500 * v, 0.1, 0.05); this.osc('square', 1400 * v, 800 * v, 0.14, 0.05, 0.1); this.thump(6); }
  horn(type) {
    if (type === 'sundae') { [N.E5, N.G5, N.C6, N.G5, N.A5, N.G5].forEach((n, k) => this.osc('triangle', midi(n), midi(n), 0.2, 0.16, k * 0.14)); return; }
    if (type === 'police') { this.osc('square', 520, 520, 0.18, 0.1); this.osc('square', 390, 390, 0.22, 0.1, 0.2); return; }
    const f = type === 'zippy' ? 520 : type === 'hotdog' ? 300 : 400;
    this.osc('square', f, f * 0.94, 0.22, 0.13); this.osc('sawtooth', f * 1.26, f * 1.2, 0.22, 0.06);
    this.osc('square', f, f * 0.94, 0.22, 0.13, 0.26); this.osc('sawtooth', f * 1.26, f * 1.2, 0.22, 0.06, 0.26);
  }
  honk(d, kind) { const v = clamp(1 - d / 70, 0, 1) * 0.08; if (v < 0.005) return; const f = kind === 3 ? 260 : kind === 2 ? 340 : 470; this.osc('square', f, f, 0.12, v); this.osc('square', f, f, 0.16, v, 0.17); }
  chime() { [N.C5, N.E5, N.G5, N.C6].forEach((n, k) => this.osc('triangle', midi(n + 12), midi(n + 12), 0.3, 0.12, k * 0.06)); }
  coin() { this.osc('square', midi(N.B5), midi(N.B5), 0.08, 0.08); this.osc('square', midi(N.E5 + 12), midi(N.E5 + 12), 0.35, 0.08, 0.08); this.osc('triangle', midi(N.C6 + 12), midi(N.C6 + 12), 0.4, 0.05, 0.12); }
  beep(go) { const f = go ? 880 : 440; this.osc('square', f, f, go ? 0.5 : 0.18, 0.1); this.osc('sine', f * 2, f * 2, go ? 0.5 : 0.18, 0.05); }
  fanfare(win) { const ns = win ? [N.C5, N.E5, N.G5, N.C6, N.G5, N.C6] : [N.C5, N.E5, N.G5]; ns.forEach((n, k) => { this.osc('square', midi(n), midi(n), k === ns.length - 1 ? 0.6 : 0.15, 0.07, k * 0.13); this.osc('triangle', midi(n), midi(n), k === ns.length - 1 ? 0.6 : 0.15, 0.1, k * 0.13); }); }
  fail() { [N.G4, N.F4 + 0, N.E4, N.D4 + 1].forEach((n, k) => this.osc('sawtooth', midi(n), midi(n) * (k === 3 ? 0.9 : 1), k === 3 ? 0.8 : 0.28, 0.07, k * 0.3)); }
  splash() { this.noise(0.6, 0.3, 'lowpass', 2400, 250); this.osc('sine', 700, 180, 0.25, 0.15); }
  pop() { this.osc('sine', 600, 1400, 0.08, 0.1); this.noise(0.08, 0.1, 'highpass', 2000, 4000); }
  click() { this.osc('triangle', 900, 700, 0.05, 0.06); }
  // the specials going off (v: loudness by distance)
  ability(kind, v = 1) {
    if (kind === 'jump') { this.boing(14 * v); this.osc('square', 220, 660, 0.25, 0.06 * v); }
    else if (kind === 'nitro') { this.noise(0.9, 0.22 * v, 'bandpass', 380, 2400, 0, 1.5); this.osc('sawtooth', 90, 180, 0.6, 0.08 * v); }
    else if (kind === 'grip') { this.osc('sine', 420, 140, 0.18, 0.18 * v); this.noise(0.15, 0.08 * v, 'lowpass', 1400, 300); this.chime(); }
    else if (kind === 'shock') { this.osc('sine', 90, 28, 0.7, 0.55 * v); this.noise(0.7, 0.3 * v, 'lowpass', 1800, 120); [N.C5, N.G5, N.E5 + 12].forEach((n, k) => this.osc('triangle', midi(n), midi(n), 0.25, 0.08 * v, 0.1 + k * 0.07)); }
  }

  // ---- music: a tiny look-ahead sequencer
  schedule() {
    const c = this.ctx; if (!c || c.state !== 'running') return;
    const spb = 60 / 128 / 2; // seconds per eighth note
    while (this.nextT < c.currentTime + 0.15) {
      const st = this.step % 64, t = this.nextT, bar = Math.floor(st / 8), k = st % 8;
      if (this.musicOn) {
        const ch = CHORDS[bar], root = k < 4 || ch.length === 3 ? ch[0] : ch[3];
        const chord = k < 4 || ch.length === 3 ? ch.slice(0, 3) : ch.slice(3);
        if (k % 4 === 0) this.mnote('triangle', midi(root - 12), t, spb * 1.8, 0.32);
        if (k % 4 === 3) this.mnote('triangle', midi(root), t, spb * 0.8, 0.18);
        if (k % 2 === 1) chord.forEach((n) => this.mnote('square', midi(n + 12), t, spb * 0.5, 0.035));
        if (k % 2 === 0) this.mhat(t);
        for (const [s, n, len] of MELODY) if (s === st) { this.mnote('triangle', midi(n), t, spb * len * 0.95, 0.16); this.mnote('sine', midi(n + 12), t, spb * 0.6, 0.05); }
      }
      this.step++; this.nextT += spb;
    }
  }
  mnote(type, f, t, dur, peak) {
    const o = this.ctx.createOscillator(), g = this.ctx.createGain();
    o.type = type; o.frequency.value = f;
    g.gain.setValueAtTime(0.0001, t); g.gain.exponentialRampToValueAtTime(peak, t + 0.01); g.gain.exponentialRampToValueAtTime(0.0001, t + dur);
    o.connect(g); g.connect(this.mbus); o.start(t); o.stop(t + dur + 0.05);
  }
  mhat(t) {
    const s = this.ctx.createBufferSource(); s.buffer = this.noiseBuf;
    const f = this.ctx.createBiquadFilter(); f.type = 'highpass'; f.frequency.value = 7000;
    const g = this.ctx.createGain(); g.gain.setValueAtTime(0.03, t); g.gain.exponentialRampToValueAtTime(0.0001, t + 0.04);
    s.connect(f); f.connect(g); g.connect(this.mbus); s.start(t, Math.random()); s.stop(t + 0.06);
  }
}
