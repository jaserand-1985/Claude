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

// Each car has an engine of its own kind, built differently rather than just tuned higher or lower:
//  - Puddle Jumper: a two-stroke scooter. A reedy, nasal pulse wave that putt-putts at idle, with a ring-ding rasp.
//  - Zippity: a high-revving race engine. Twin saws and an octave with a scream that climbs with the revs, a
//    turbo whistle and a blow-off on upshifts.
//  - Sundae Supreme: a big diesel. A low, gritty rumble with injector clatter in time with the firing, air
//    brakes and a reversing beeper.
//  - Hot Dogger: a lumpy V8. A deep, uneven burble through a raspy exhaust, crackles and pops when you lift
//    off, and drifts that sizzle like a sausage in a pan.
// gears: gearbox size; idle / red: idle and redline pitch (Hz); puttDiv: the firing pattern's rate (pitch / puttDiv).
export const ENGINES = {
  jumper: { voice: 'scooter', gears: 7, idle: 92, red: 300, puttDiv: 6 },
  zippy: { voice: 'race', gears: 10, idle: 78, red: 370, puttDiv: 6, turbo: true },
  sundae: { voice: 'diesel', gears: 6, idle: 30, red: 108, puttDiv: 2, airbrake: true, beeper: true },
  hotdog: { voice: 'v8', gears: 8, idle: 38, red: 178, puttDiv: 4, lope: true, pops: true, sizzle: true },
  police: { voice: 'v8', gears: 6, idle: 52, red: 205, puttDiv: 4 }
};

// How each kind of engine is built. tones: [wave, pitch ratio, level, detune in cents]; drive: how hard the
// tones are pushed into a soft clip (grit); formant: a resonant hump [Hz (negative: that many times the pitch, so
// it climbs with the revs), Q, dB]; lp: the low-pass cutoff [at idle, added at the redline, added on full throttle];
// am: the firing pattern that pumps the sound [shape, depth at idle, depth at the redline]; noise: a rasp or
// clatter riding on the same pattern [filter, Hz, Q, level, how much the pattern gates it]; level: loudness trim.
// every engine is trimmed by this (1 was the old level), so all the cars are a little quieter
const ENGINE_TRIM = 0.85;
const VOICES = {
  scooter: { tones: [['pulse', 1, 1], ['square', 0.5, 0.25]], drive: 1.6, formant: [1150, 2.4, 10], lp: [900, 2600, 900], q: 1.5, am: ['pulse35', 0.75, 0.4], noise: ['highpass', 2600, 0.7, 0.35, 0.9], level: 1.3 },
  race: { tones: [['sawtooth', 1, 0.42, -3], ['sawtooth', 1, 0.42, 3], ['sawtooth', 2, 0.12]], drive: 1.1, formant: [-3.4, 4.5, 4], lp: [900, 1200, 400], q: 0.9, am: ['sine', 0.35, 0.06], noise: ['highpass', 5200, 0.5, 0.05, 0.3], level: 0.85 },
  diesel: { tones: [['square', 1, 0.75], ['triangle', 0.5, 0.7], ['sawtooth', 2, 0.4]], drive: 3, formant: [430, 1.3, 10], lp: [560, 1300, 600], q: 1.2, am: ['pulse15', 0.7, 0.4], noise: ['bandpass', 2300, 1.4, 1.35, 1], level: 1.25 },
  v8: { tones: [['sawtooth', 1, 0.85], ['square', 0.5, 0.6]], drive: 3.5, formant: [540, 1.6, 8], lp: [520, 2100, 900], q: 2.5, am: ['burble', 0.85, 0.35], noise: ['lowpass', 1100, 0.8, 0.45, 1], level: 0.95 }
};

// Shapes for the firing patterns, as one cycle of values from 0 to 1.
const hann = (x, at, w) => { const d = ((x - at) % 1 + 1) % 1; return d < w ? 0.5 - 0.5 * Math.cos((2 * Math.PI * d) / w) : 0; };
const PATTERNS = {
  sine: (x) => 0.5 - 0.5 * Math.cos(2 * Math.PI * x),
  pulse35: (x) => hann(x, 0, 0.35),
  pulse15: (x) => hann(x, 0, 0.15),
  // a V8's uneven beat: four firings a cycle, unevenly spaced and of different strengths
  burble: (x) => hann(x, 0, 0.17) + 0.5 * hann(x, 0.24, 0.17) + 0.8 * hann(x, 0.5, 0.17) + 0.38 * hann(x, 0.74, 0.17),
  // the scooter's tone: a narrow pulse (nasal, reedy)
  pulse: (x) => (x < 0.22 ? 1 : 0)
};
// The Fourier series of a pattern (its average left out), for a PeriodicWave.
function series(fn, H = 48, M = 1024) {
  const re = new Float32Array(H + 1), im = new Float32Array(H + 1);
  let mean = 0;
  const v = new Float32Array(M);
  for (let k = 0; k < M; k++) { v[k] = fn(k / M); mean += v[k] / M; }
  for (let n = 1; n <= H; n++) {
    let a = 0, b = 0;
    for (let k = 0; k < M; k++) { const ph = (2 * Math.PI * n * k) / M; a += v[k] * Math.cos(ph); b += v[k] * Math.sin(ph); }
    re[n] = (2 * a) / M; im[n] = (2 * b) / M;
  }
  return { re, im, mean };
}
function softClip(k) {
  const n = 1024, c = new Float32Array(n), d = Math.tanh(k);
  for (let i = 0; i < n; i++) { const x = (i / (n - 1)) * 2 - 1; c[i] = Math.tanh(k * x) / d; }
  return c;
}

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
  rpm = Math.max(rpm, thr * (1 - Math.min(x * 5, 1)) * 0.5, car.onGround ? clamp((car.slip - 4) / 10, 0, 0.35) : 0, car.freeRev || 0);
  rpm = clamp(rpm, 0, 1.08);
  const red = E.red * (0.8 + 0.2 * g / (N - 1));
  const want = (E.idle + (red - E.idle) * rpm) * (st.shiftT > 0 ? 0.94 : 1);
  const f = st.m == null ? want : st.m + (want - st.m) * Math.min(1, dt * (want < st.m ? 14 : 9));
  st.m = f;
  const r = clamp((f - E.idle) / (E.red - E.idle), 0, 1);       // 0 at idle, 1 at the redline
  const lope = E.lope ? 1 + 0.4 * Math.sin((st.lt = (st.lt || 0) + dt) * 2.6) * (1 - r) : 1;
  return {
    f, rpm: r, gear: g + 1, thr,
    shifting: st.shiftT > 0,
    puttHz: (f / E.puttDiv) * lope,
    turbo: E.turbo ? clamp(r * 1.4 - 0.4, 0, 1) * thr : 0
  };
}

// One car's engine sound, built from its kind (VOICES): tones -> soft clip -> formant -> low-pass -> amp, and a
// filtered noise, both pumped by one firing-pattern oscillator.
class EngineVoice {
  constructor(sfx, type) {
    const c = sfx.ctx, E = this.E = ENGINES[type] || ENGINES.jumper, V = this.V = VOICES[E.voice];
    this.srcs = [];
    const out = this.out = c.createGain(); out.gain.value = 0; out.connect(sfx.bus);
    const mix = c.createGain();
    this.tones = V.tones.map(([w, r, lvl, det]) => {
      const o = c.createOscillator();
      if (PATTERNS[w]) o.setPeriodicWave(sfx.wave(w, false)); else o.type = w;
      if (det) o.detune.value = det;
      o.frequency.value = E.idle * r;
      const gn = c.createGain(); gn.gain.value = lvl; o.connect(gn); gn.connect(mix);
      this.srcs.push(o);
      return { o, r };
    });
    const sh = c.createWaveShaper(); sh.curve = softClip(V.drive);
    const fo = this.fo = c.createBiquadFilter(); fo.type = 'peaking'; fo.Q.value = V.formant[1]; fo.gain.value = V.formant[2];
    fo.frequency.value = V.formant[0] < 0 ? -V.formant[0] * E.idle : V.formant[0];
    const lp = this.lp = c.createBiquadFilter(); lp.type = 'lowpass'; lp.Q.value = V.q; lp.frequency.value = V.lp[0];
    const amp = this.amp = c.createGain(); amp.gain.value = 0;
    mix.connect(sh); sh.connect(fo); fo.connect(lp); lp.connect(amp); amp.connect(out);
    // the firing pattern pumps the tone and the noise together
    const W = sfx.wave(V.am[0], true);
    this.amMean = W.mean;
    const mod = this.mod = c.createOscillator(); mod.setPeriodicWave(W.wave); mod.frequency.value = E.idle / E.puttDiv;
    const mA = this.mA = c.createGain(); mA.gain.value = 0; mod.connect(mA); mA.connect(amp.gain);
    const ns = c.createBufferSource(); ns.buffer = sfx.noiseBuf; ns.loop = true;
    const nf = c.createBiquadFilter(); nf.type = V.noise[0]; nf.frequency.value = V.noise[1]; nf.Q.value = V.noise[2];
    const nAmp = this.nAmp = c.createGain(); nAmp.gain.value = 0;
    ns.connect(nf); nf.connect(nAmp); nAmp.connect(out);
    const mN = this.mN = c.createGain(); mN.gain.value = 0; mod.connect(mN); mN.connect(nAmp.gain);
    this.srcs.push(mod, ns);
    for (const s of this.srcs) s.start();
    this.on = false;
  }
  // e: engineNote's output; t: audio time
  set(e, t, on) {
    if (on !== this.on) { this.on = on; this.out.gain.setTargetAtTime(on ? 1 : 0, t, on ? 0.03 : 0.1); }
    if (!on) return;
    const V = this.V, r = e.rpm, thr = e.thr;
    for (const { o, r: k } of this.tones) o.frequency.setTargetAtTime(e.f * k, t, 0.03);
    if (V.formant[0] < 0) this.fo.frequency.setTargetAtTime(-V.formant[0] * e.f, t, 0.04);
    this.lp.frequency.setTargetAtTime(V.lp[0] + V.lp[1] * r + V.lp[2] * thr, t, 0.05);
    this.mod.frequency.setTargetAtTime(e.puttHz, t, 0.05);
    // loudness: g, of which a share (depth) rides on the firing pattern: gain = g (1 - depth) + g depth pattern
    const g = (0.07 + 0.06 * r + 0.07 * thr) * (e.shifting ? 0.5 : 1) * V.level * ENGINE_TRIM;
    const depth = V.am[1] + (V.am[2] - V.am[1]) * r, mu = this.amMean;
    this.amp.gain.setTargetAtTime(g * (1 - depth + depth * mu), t, 0.04);
    this.mA.gain.setTargetAtTime(g * depth, t, 0.04);
    const ng = g * V.noise[3] * (0.45 + 0.4 * thr + 0.3 * r), gate = V.noise[4];
    this.nAmp.gain.setTargetAtTime(ng * (1 - gate + gate * mu), t, 0.05);
    this.mN.gain.setTargetAtTime(ng * gate, t, 0.05);
  }
  // a battered engine missing a beat
  cough(t) { if (!this.on) return; const g = this.out.gain; g.cancelScheduledValues(t); g.setValueAtTime(0.15, t); g.setTargetAtTime(1, t + 0.07, 0.03); }
  stop(t) {
    this.out.gain.setTargetAtTime(0, t, 0.05);
    for (const s of this.srcs) s.stop(t + 0.4);
    setTimeout(() => this.out.disconnect(), 600);
  }
}

// Tyre noise by car: [filter Hz, Q, level]. The Hot Dogger sizzles instead.
const SQUEAL = { jumper: [2500, 9, 0.16], zippy: [1900, 7, 0.12], sundae: [1150, 5, 0.2], hotdog: [1700, 6, 0.06], police: [1800, 7, 0.18] };

export class Sfx {
  constructor() {
    this.ctx = null; this.enabled = true; this.musicOn = true; this.vol = 0.85;
    this.gearIdx = 0; this.waves = {};
  }
  // ctx: an audio context to play into (the game makes its own; the sound checks pass an offline one)
  init(ctx) {
    if (this.ctx) { if (this.ctx.state === 'suspended') this.ctx.resume(); return; }
    const AC = window.AudioContext || window.webkitAudioContext;
    if (!ctx && !AC) return;
    const c = this.ctx = ctx || new AC();
    this.master = c.createGain(); this.master.gain.value = this.enabled ? this.vol : 0;
    const comp = c.createDynamicsCompressor(); comp.threshold.value = -16; comp.ratio.value = 5; comp.attack.value = 0.004; comp.release.value = 0.2;
    this.master.connect(comp); comp.connect(c.destination);
    this.bus = c.createGain(); this.bus.connect(this.master);
    this.mbus = c.createGain(); this.mbus.gain.value = this.musicOn ? 0.3 : 0; this.mbus.connect(this.master);
    const nb = c.createBuffer(1, c.sampleRate * 2, c.sampleRate), d = nb.getChannelData(0);
    for (let i = 0; i < d.length; i++) d[i] = Math.random() * 2 - 1;
    this.noiseBuf = nb;
    // the engine itself is an EngineVoice, made for whichever car is driving (see drive())
    // Zippity's turbo: a breathy whistle that rises with boost
    this.tOsc = c.createOscillator(); this.tOsc.type = 'sine'; this.tOsc.frequency.value = 1800;
    this.tG = c.createGain(); this.tG.gain.value = 0; this.tOsc.connect(this.tG); this.tG.connect(this.bus); this.tOsc.start();
    // tyre squeal, wind and the Hot Dogger's sizzle: filtered noise loops
    const loop = (type, f, q, rate = 1) => { const s = c.createBufferSource(); s.buffer = nb; s.loop = true; s.playbackRate.value = rate; const fl = c.createBiquadFilter(); fl.type = type; fl.frequency.value = f; fl.Q.value = q; const g = c.createGain(); g.gain.value = 0; s.connect(fl); fl.connect(g); g.connect(this.bus); s.start(); return { g, fl, s }; };
    this.sq = loop('bandpass', 1900, 7);
    this.wind = loop('lowpass', 420, 0.7);
    // sizzle: hissy noise that crackles, its level shaken by a very slow noise
    this.siz = loop('highpass', 3200, 0.8);
    const shake = c.createBufferSource(); shake.buffer = nb; shake.loop = true; shake.playbackRate.value = 0.012;
    this.sizM = c.createGain(); this.sizM.gain.value = 0; shake.connect(this.sizM); this.sizM.connect(this.siz.g.gain); shake.start();
    // siren: nee-naw
    this.sOsc = c.createOscillator(); this.sOsc.type = 'triangle'; this.sOsc.frequency.value = 760;
    this.sLfo = c.createOscillator(); this.sLfo.type = 'square'; this.sLfo.frequency.value = 1.15;
    const sl = c.createGain(); sl.gain.value = 150; this.sLfo.connect(sl); sl.connect(this.sOsc.frequency);
    this.sG = c.createGain(); this.sG.gain.value = 0; this.sOsc.connect(this.sG); this.sG.connect(this.bus);
    this.sOsc.start(); this.sLfo.start();
    this.step = 0; this.nextT = c.currentTime + 0.1;
    if (!ctx) this.timer = setInterval(() => this.schedule(), 40);
  }
  // a PeriodicWave for one of the PATTERNS: raw keeps its true size (for the firing patterns, with its average
  // returned too, since a PeriodicWave has none); otherwise it is scaled to full size (for tones)
  wave(name, raw) {
    const key = name + (raw ? ':raw' : '');
    if (!this.waves[key]) {
      const S = series(PATTERNS[name]);
      const wave = this.ctx.createPeriodicWave(S.re, S.im, { disableNormalization: !!raw });
      this.waves[key] = raw ? { wave, mean: S.mean } : wave;
    }
    return this.waves[key];
  }
  setEnabled(on) { this.enabled = on; if (this.master) this.master.gain.setTargetAtTime(on ? this.vol : 0, this.ctx.currentTime, 0.05); }
  setMusic(on) { this.musicOn = on; if (this.mbus) this.mbus.gain.setTargetAtTime(on ? this.musicLevel ?? 0.3 : 0, this.ctx.currentTime, 0.2); }
  musicVolume(v) { this.musicLevel = v; if (this.mbus && this.musicOn) this.mbus.gain.setTargetAtTime(v, this.ctx.currentTime, 0.4); }
  suspend(s) { if (!this.ctx) return; if (s) this.ctx.suspend(); else this.ctx.resume(); }

  // ---- continuous sounds, call every frame
  drive(car, on, dt) {
    if (!this.ctx) return;
    const t = this.ctx.currentTime;
    // in the garage, a car picked from the line-up revs for you
    if ((!on || !car) && this.demo) { car = this.demoTick(dt); on = !!car; }
    if (!on || !car) {
      if (this.voice) this.voice.set(null, t, false);
      this.tG.gain.setTargetAtTime(0, t, 0.05); this.sq.g.gain.setTargetAtTime(0, t, 0.05); this.siz.g.gain.setTargetAtTime(0, t, 0.05); this.sizM.gain.setTargetAtTime(0, t, 0.05); this.wind.g.gain.setTargetAtTime(0, t, 0.2);
      return;
    }
    if (car.type !== this.engType || !this.voice) {
      if (this.voice) this.voice.stop(t);
      this.voice = new EngineVoice(this, car.type);
      this.engType = car.type; this.gearIdx = 0; this.m = null;
    }
    const e = engineNote(car, this, dt);
    this.f = e.f; this.rev = e.rpm; this.gear = e.gear;
    this.voice.set(e, t, true);
    this.tOsc.frequency.setTargetAtTime(1500 + 2600 * e.rpm, t, 0.08);
    this.tG.gain.setTargetAtTime(e.turbo * 0.012, t, 0.08);
    // quirks: a turbo blow-off on upshifts, crackles and pops when a V8 comes off the throttle, air brakes and a
    // reversing beeper on a big truck
    const E = ENGINES[car.type] || {}, thr = car.throttle || 0;
    if (this.upshifted) { this.upshifted = false; if (E.turbo && thr > 0.5 && e.gear > 2) this.noise(0.22, 0.03, 'highpass', 4200, 2600); }
    if (E.pops && (this.lastThr || 0) > 0.7 && thr < 0.1 && e.rpm > 0.4) {
      const n = 4 + Math.floor(Math.random() * 4);
      for (let k = 0; k < n; k++) this.noise(0.035, 0.1, 'bandpass', 450 + Math.random() * 600, 280, 0.04 + k * (0.05 + Math.random() * 0.07), 2);
      if (Math.random() < 0.5) { this.osc('sine', 110, 50, 0.16, 0.22, 0.12); this.noise(0.12, 0.12, 'lowpass', 1600, 300, 0.12); } // a bang
    }
    if (E.airbrake && !(this.lastBrk > 0.5) && (car.brake || 0) > 0.5 && Math.abs(car.speed) > 12) this.noise(0.55, 0.06, 'highpass', 3800, 3000, 0.08);
    if (E.beeper && car.speed < -0.6) {
      this.beepT = (this.beepT ?? 0) - dt;
      if (this.beepT <= 0) { this.beepT = 0.75; this.osc('square', 1160, 1160, 0.32, 0.045); this.osc('sine', 2320, 2320, 0.32, 0.02); }
    } else this.beepT = 0;
    if (car.dmg > 0.5 && Math.random() < dt * (car.dmg - 0.5) * 5) { this.voice.cough(t); this.noise(0.05, 0.09, 'bandpass', 650, 300, 0.01, 2); }
    this.lastThr = thr; this.lastBrk = car.brake || 0;
    const sp = Math.abs(car.speed);
    const slip = car.onGround ? clamp((car.slip - 3.2) / 6, 0, 1) : 0;
    const Q = SQUEAL[car.type] || SQUEAL.zippy;
    this.sq.g.gain.setTargetAtTime(slip * Q[2], t, 0.04);
    this.sq.fl.Q.setTargetAtTime(Q[1], t, 0.1);
    this.sq.fl.frequency.setTargetAtTime(Q[0] * 0.85 + sp * 12, t, 0.1);
    const siz = E.sizzle ? slip : 0;
    this.siz.g.gain.setTargetAtTime(siz * 0.06, t, 0.05); this.sizM.gain.setTargetAtTime(siz * 0.25, t, 0.05);
    this.wind.g.gain.setTargetAtTime(clamp(sp / 45, 0, 1) * 0.1 + (car.onGround ? 0 : 0.05), t, 0.2);
  }
  // the garage line-up: the picked car revs twice (vroom vroom), then sounds its horn
  showcase(type) {
    if (!this.ctx) return;
    this.demo = { car: { type, spec: { top: 50 }, speed: 0, throttle: 0, brake: 0, onGround: true, slip: 0, freeRev: 0 }, t: 0, plan: [[0, 0], [0.3, 1], [0.55, 0], [0.95, 1], [1.5, 0]], end: 2.6 };
    clearTimeout(this.hornTimer);
    this.hornTimer = setTimeout(() => this.horn(type), 1900);
  }
  demoTick(dt) {
    const D = this.demo, c = D.car;
    D.t += dt;
    if (D.t > D.end) { this.demo = null; return null; }
    let thr = 0;
    for (const [at, v] of D.plan) if (D.t >= at) thr = v;
    c.throttle = thr;
    c.freeRev = clamp(c.freeRev + (thr > 0 ? 2.6 : -1.7) * dt, 0, 0.8);
    return c;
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
    if (type === 'jumper') { // a squeeze-bulb clown horn: HONK-honk, rubbery and wobbly
      for (const [d, f, l] of [[0, 430, 0.2], [0.24, 470, 0.14]]) { const o = this.osc('sawtooth', f * 1.12, f * 0.92, l, 0.17, d, 0.012); if (o) this.wobble(o, 28, 18, d, l); this.osc('square', f * 2.02, f * 1.84, l, 0.05, d); }
      return;
    }
    if (type === 'zippy') { // a sharp sporty two-tone chord, beep-BEEP
      for (const [d, l] of [[0, 0.1], [0.14, 0.24]]) { this.osc('square', 660, 660, l, 0.07, d); this.osc('square', 830, 830, l, 0.06, d); this.osc('sawtooth', 990, 990, l, 0.025, d); }
      return;
    }
    if (type === 'hotdog') { // an old klaxon: AH-OO-GAH
      const t = this.ctx ? this.ctx.currentTime : 0, o = this.ctx && this.ctx.createOscillator();
      if (!o) return;
      o.type = 'sawtooth';
      o.frequency.setValueAtTime(170, t); o.frequency.linearRampToValueAtTime(330, t + 0.28); o.frequency.setValueAtTime(330, t + 0.42); o.frequency.linearRampToValueAtTime(240, t + 0.72);
      const f = this.ctx.createBiquadFilter(); f.type = 'bandpass'; f.frequency.value = 900; f.Q.value = 1.6;
      o.connect(f); this.env(f, t, 0.03, 0.42, 0.78); this.wobble(o, 55, 10, 0, 0.78);
      o.start(t); o.stop(t + 0.85);
      return;
    }
    const f = 400;
    this.osc('square', f, f * 0.94, 0.22, 0.13); this.osc('sawtooth', f * 1.26, f * 1.2, 0.22, 0.06);
    this.osc('square', f, f * 0.94, 0.22, 0.13, 0.26); this.osc('sawtooth', f * 1.26, f * 1.2, 0.22, 0.06, 0.26);
  }
  // a fast vibrato on an oscillator's pitch (Hz rate, Hz depth) for the length of a one-shot
  wobble(o, rate, depth, delay, dur) {
    const t = this.ctx.currentTime + delay, l = this.ctx.createOscillator(), g = this.ctx.createGain();
    l.frequency.value = rate; g.gain.value = depth; l.connect(g); g.connect(o.frequency); l.start(t); l.stop(t + dur + 0.05);
  }
  // bumps, by car: s = how hard. The Puddle Jumper boings on its springs, Zippity thunks, the Sundae Supreme lands
  // with a heavy clunk and a jingle of its ice-cream bell, the Hot Dogger squelches.
  hit(type, s) {
    const k = clamp(s / 18, 0.15, 1);
    if (type === 'jumper') { this.thump(s * 0.8); this.osc('square', 520, 900, 0.07, 0.03 * k, 0.02); }
    else if (type === 'zippy') { this.osc('sine', 170, 70, 0.12, 0.42 * k); this.noise(0.08, 0.2 * k, 'bandpass', 2200, 900, 0, 1.5); }
    else if (type === 'sundae') { this.osc('sine', 80, 34, 0.32, 0.55 * k); this.noise(0.18, 0.22 * k, 'lowpass', 700, 150); if (s > 5) this.bell(k * 0.7); }
    else if (type === 'hotdog') { this.thump(s * 0.9); this.noise(0.16, 0.12 * k, 'bandpass', 420, 160, 0.02, 3); }
    else this.thump(s);
  }
  land(type, s) {
    const k = clamp(s / 14, 0.2, 1);
    if (type === 'jumper') this.boing(s * 1.2);
    else if (type === 'zippy') { this.osc('sine', 150, 60, 0.15, 0.4 * k); this.noise(0.06, 0.12 * k, 'highpass', 2500, 1500); }
    else if (type === 'sundae') { this.osc('sine', 75, 30, 0.38, 0.6 * k); this.noise(0.2, 0.25 * k, 'lowpass', 600, 120); this.bell(k); }
    else if (type === 'hotdog') { this.osc('sine', 120, 210, 0.28, 0.2 * k); this.noise(0.2, 0.16 * k, 'bandpass', 380, 140, 0, 3); this.thump(s * 0.5); }
    else this.boing(s);
  }
  // a seam splitting: a quick crackly tear
  rip(v = 1) { this.noise(0.22, 0.2 * v, 'bandpass', 3200, 900, 0, 3); this.noise(0.12, 0.12 * v, 'highpass', 2500, 1800, 0.06, 1); }
  // off the edge of a stunt track: a slide whistle all the way down
  fall() { const o = this.osc('sine', 1600, 330, 1.2, 0.08, 0, 0.03); if (o) this.wobble(o, 6.5, 22, 0, 1.2); this.osc('triangle', 800, 165, 1.2, 0.025, 0, 0.03); }
  // a car bursting apart: a big soft whump, a long tear, and a cartoon pop of stuffing
  wreck(v = 1) {
    this.osc('sine', 95, 32, 0.55, 0.6 * v); this.noise(0.6, 0.35 * v, 'lowpass', 2200, 140);
    this.noise(0.45, 0.18 * v, 'bandpass', 3600, 700, 0.04, 3);
    this.osc('sine', 300, 1300, 0.12, 0.12 * v, 0.1); this.boing(10 * v);
  }
  bell(v = 1) { [2093, 2637, 2093].forEach((f, i) => this.osc('triangle', f, f, 0.25, 0.05 * v, i * 0.07)); }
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
