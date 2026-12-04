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

// Engine note for a car. A slow putt-putt idle, then pitch climbs with speed across five gears, dipping at each upshift; the
// throttle revs it on its own: a blip at a standstill, free revving in the air, a flare when the wheels spin.
// st keeps the gear, the smoothed revs and the shift timer between frames.
const GEARS = [0, 0.14, 0.3, 0.5, 0.73];
export function engineNote(car, st, dt) {
  const s0 = car.spec || {};
  const top = (s0.top || 35) * Math.max(1, car.boost || 1) * (car.topMul || 1);
  const sp = Math.abs(car.speed), thr = car.throttle || 0;
  const s = clamp(sp / top, 0, 1.15);
  let g = st.gearIdx || 0;
  while (g < GEARS.length - 1 && s > GEARS[g + 1]) g++;
  while (g > 0 && s < GEARS[g] - 0.04) g--;
  if (g > (st.gearIdx || 0)) st.shiftT = 0.16;
  st.gearIdx = g;
  st.shiftT = Math.max(0, (st.shiftT || 0) - dt);
  const hi = g + 1 < GEARS.length ? GEARS[g + 1] : 1.05;
  let rev = clamp((s - GEARS[g]) / (hi - GEARS[g]), 0, 1);
  if (!car.onGround) rev = Math.min(1, rev + 0.6 * thr);
  rev = Math.max(rev, thr * (1 - s) * 0.9, car.onGround ? clamp((car.slip - 4) / 8, 0, 0.4) : 0);
  const want = (1 + 1.7 * s) * (0.7 + 0.5 * rev) * (st.shiftT > 0 ? 0.92 : 1) * (0.95 + 0.05 * thr);
  const m = st.m == null ? want : st.m + (want - st.m) * Math.min(1, dt * (want < st.m ? 12 : 8));
  st.m = m;
  const idle = s0.mass > 1.6 ? 52 : s0.mass < 0.95 ? 74 : 62;   // heavy truck growls lower, light cars buzz higher
  const shift = st.shiftT > 0 ? 0.55 : 1;
  return {
    f: idle * m,
    rev,
    cutoff: 380 + 820 * m + 700 * thr,
    gain: (0.075 + 0.05 * Math.min(s, 1) + 0.075 * thr) * shift,
    putt: clamp(0.75 - 0.2 * m, 0.12, 0.6),
    puttHz: idle * m * (m < 1.2 ? 0.14 : 0.14 + 0.2 * (m - 1.2)),
    whine: (0.012 + 0.07 * Math.min(s, 1) * (0.5 + 0.5 * thr)) * shift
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
    const g2 = c.createGain(); g2.gain.value = 0.4; this.wG = c.createGain(); this.wG.gain.value = 0;
    this.e1.connect(this.eF); this.e2.connect(g2); g2.connect(this.eF); this.e3.connect(this.wG); this.wG.connect(this.eG);
    this.eF.connect(this.eG); this.eG.connect(this.bus);
    for (const o of [this.e1, this.e2, this.e3]) { o.frequency.value = 50; o.start(); }
    this.lfo = c.createOscillator(); this.lfo.frequency.value = 14; this.lfoG = c.createGain(); this.lfoG.gain.value = 0;
    this.lfo.connect(this.lfoG); this.lfoG.connect(this.eG.gain); this.lfo.start();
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
    if (!on || !car) { this.eG.gain.setTargetAtTime(0, t, 0.1); this.lfoG.gain.setTargetAtTime(0, t, 0.1); this.sq.g.gain.setTargetAtTime(0, t, 0.05); this.wind.g.gain.setTargetAtTime(0, t, 0.2); return; }
    const e = engineNote(car, this, dt);
    this.f = e.f; this.rev = e.rev;
    this.e1.frequency.setTargetAtTime(e.f, t, 0.03); this.e2.frequency.setTargetAtTime(e.f * 0.5, t, 0.03); this.e3.frequency.setTargetAtTime(e.f * 2, t, 0.03);
    this.lfo.frequency.setTargetAtTime(e.puttHz, t, 0.05);
    this.eF.frequency.setTargetAtTime(e.cutoff, t, 0.05);
    this.eG.gain.setTargetAtTime(e.gain, t, 0.04);
    this.lfoG.gain.setTargetAtTime(e.gain * e.putt, t, 0.05);
    this.wG.gain.setTargetAtTime(e.whine, t, 0.05);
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
