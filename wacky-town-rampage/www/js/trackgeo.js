// Stunt tracks: a ribbon of road laid down piece by piece by a "turtle" (straights, banked turns, hills,
// jumps over gaps and loops), then sampled every metre with its frame (along, up, left), curvature and flags.
// Pure maths with no three.js, so a track can be checked outside the browser (tools/trackcheck.js).
//
// Pieces (angles in degrees):
//   { t: 'S', len, pitch? }              straight; with pitch it eases to that slope (a hill, a kicker, a landing)
//   { t: 'T', ang, r, bank, pitch? }     turn, + = left; r is the tightest radius; banked into the turn
//   { t: 'L', r, shift, a? }             loop of average radius r that ends `shift` metres to the side (+ = left)
//   { t: 'G', len, v }                   gap: no road for len metres, along the arc a car leaving at v m/s flies
//   { t: 'CP' } / { t: 'FIN' }           checkpoint / finish line here
// Any piece can also take hw (half width), pad: true (a speed pad at its start) and rails: true or false.
// Every road has rails unless a track says rails: false, which leaves its edges open (a car can drive off
// them) except on loops and wall rides (banked 45 degrees or more), which keep their rails unless a piece
// says otherwise. No track does that at the moment: a car only leaves the road by flying over the rails.

export const DS = 1;
export const F_SURF = 1, F_RAIL = 2, F_LOOP = 4, F_PAD = 8, F_GAP = 16;
const D2R = Math.PI / 180;
const sstep = (x) => (x <= 0 ? 0 : x >= 1 ? 1 : x * x * (3 - 2 * x));
const sstepD = (x) => (x <= 0 || x >= 1 ? 0 : 6 * x * (1 - x));
const RAMP = 0.22; // turns ease in and out over this share of their length

// the piece as functions of x = u / len (0..1): yaw rate and pitch rate (rad per metre), bank, sideways drift
function program(p, st, hwDef, g, railDef) {
  const railed = p.rails ?? (p.t === 'L' || Math.abs(p.bank || 0) >= 45 ? true : railDef);
  const flags = p.t === 'G' ? F_GAP : F_SURF | (railed ? F_RAIL : 0) | (p.t === 'L' ? F_LOOP : 0);
  const hw = p.hw ?? (p.t === 'L' ? Math.min(hwDef, 6.5) : hwDef);
  const th0 = st.th;
  const pitchTo = (len) => {
    if (p.pitch === undefined) return () => 0;
    const d = p.pitch * D2R - th0;
    return (x) => (d * sstepD(x)) / len;
  };
  switch (p.t) {
    case 'S': {
      const len = p.len, pr = pitchTo(len);
      return { len, yaw: () => 0, pitch: pr, bank: () => 0, drift: () => 0, flags, hw };
    }
    case 'T': {
      const a = Math.abs(p.ang) * D2R, sg = Math.sign(p.ang), k = 1 / p.r, len = (p.r * a) / (1 - RAMP);
      const w = (x) => (x < RAMP ? sstep(x / RAMP) : x > 1 - RAMP ? sstep((1 - x) / RAMP) : 1);
      const pr = pitchTo(len), bk = (p.bank || 0) * D2R;
      return { len, yaw: (x) => sg * k * w(x), pitch: pr, bank: (x) => sg * bk * w(x), drift: () => 0, flags, hw };
    }
    case 'L': {
      const len = 2 * Math.PI * p.r, a = p.a ?? 0.55, D = p.shift || 0;
      return {
        len, yaw: () => 0, bank: () => 0, flags, hw,
        pitch: (x) => (2 * Math.PI * (1 - a * Math.cos(2 * Math.PI * x))) / len,
        drift: (x) => (D * Math.PI * Math.sin(Math.PI * x)) / (2 * len)
      };
    }
    case 'G': {
      // a projectile's path bends down by g cos(pitch) / v^2 per metre, v slowing as it climbs
      const y0 = st.y, v2 = p.v * p.v;
      return { len: p.len, yaw: () => 0, bank: () => 0, drift: () => 0, flags, hw, pitch: (x, s) => (-g * Math.cos(s.th)) / Math.max(25, v2 - 2 * g * (s.y - y0)) };
    }
  }
  throw new Error(`unknown track piece ${p.t}`);
}

// frame from the turtle's yaw, pitch, bank and sideways drift: along (T), up (N), left (B), and the raw step
function frame(psi, th, ph, dD, o) {
  const sp = Math.sin(psi), cp = Math.cos(psi), st = Math.sin(th), ct = Math.cos(th), sb = Math.sin(ph), cb = Math.cos(ph);
  const T0x = sp * ct, T0y = st, T0z = cp * ct;
  const N0x = -sp * st, N0y = ct, N0z = -cp * st;
  const B0x = cp, B0z = -sp; // N0 x T0 (always level)
  const Nx = N0x * cb + B0x * sb, Ny = N0y * cb, Nz = N0z * cb + B0z * sb;
  const B1x = B0x * cb - N0x * sb, B1y = -N0y * sb, B1z = B0z * cb - N0z * sb;
  const sx = T0x + B1x * dD, sy = T0y + B1y * dD, sz = T0z + B1z * dD; // the turtle's step per metre of its own
  const l = Math.hypot(sx, sy, sz);
  o.step = l; o.sx = sx; o.sy = sy; o.sz = sz;
  o.Tx = sx / l; o.Ty = sy / l; o.Tz = sz / l;
  o.Nx = Nx; o.Ny = Ny; o.Nz = Nz;
  o.Bx = Ny * o.Tz - Nz * o.Ty; o.By = Nz * o.Tx - Nx * o.Tz; o.Bz = Nx * o.Ty - Ny * o.Tx;
  return o;
}

export function buildTrack(def, g = 15) {
  const hwDef = def.hw ?? 7;
  const st = { x: def.at[0], y: def.at[1], z: def.at[2], psi: (def.yaw || 0) * D2R, th: 0, ph: 0, dD: 0, hw: hwDef, fl: F_SURF | F_RAIL, pi: 0 };
  const raw = []; // per sample: x, y, z, psi, th, ph, dD, hw, flags, piece
  const cps = [], gaps = [];
  let finish = null, sig = 0, next = 0;
  const emit = (x, y, z, psi, th, ph, dD, hw, fl, pi) => { raw.push([x, y, z, psi, th, ph, dD, hw, fl, pi]); next += DS; };
  const fo = {};
  emit(st.x, st.y, st.z, st.psi, st.th, st.ph, st.dD, st.hw, st.fl, 0);
  def.pieces.forEach((p, pi) => {
    if (p.t === 'CP') { cps.push(sig); return; }
    if (p.t === 'FIN') { finish = sig; return; }
    if (p.t === 'G') gaps.push({ s: sig, len: p.len, v: p.v });
    const pr = program(p, st, hwDef, g, def.rails ?? true);
    const n = Math.max(1, Math.ceil(pr.len / 0.2)), h = pr.len / n;
    const hw0 = st.hw, padEnd = p.pad ? 10 : -1;
    for (let k = 0; k < n; k++) {
      const xa = k / n, xm = (k + 0.5) / n, xb = (k + 1) / n;
      // rates at the middle of the sub-step (midpoint rule), the state at its end
      const sMid = { th: st.th + 0.5 * pr.pitch(xa, st) * h, y: st.y };
      const dpsi = pr.yaw(xm) * h, dth = pr.pitch(xm, sMid) * h;
      const phB = pr.bank(xb), dDB = pr.drift(xb);
      frame(st.psi + dpsi / 2, st.th + dth / 2, (st.ph + phB) / 2, (st.dD + dDB) / 2, fo);
      const dsig = fo.step * h, dx = fo.sx * h, dy = fo.sy * h, dz = fo.sz * h;
      const u = xb * pr.len;
      const hwB = hw0 + (pr.hw - hw0) * sstep(u / 12);
      const flB = pr.flags | (u <= padEnd ? F_PAD : 0);
      while (sig + dsig >= next - 1e-9) {
        const f = (next - sig) / dsig;
        emit(st.x + dx * f, st.y + dy * f, st.z + dz * f, st.psi + dpsi * f, st.th + dth * f, st.ph + (phB - st.ph) * f, st.dD + (dDB - st.dD) * f,
          st.hw + (hwB - st.hw) * f, f < 0.5 ? st.fl : flB, pi);
      }
      st.x += dx; st.y += dy; st.z += dz; st.psi += dpsi; st.th += dth; st.ph = phB; st.dD = dDB; st.hw = hwB; st.fl = flB;
      sig += dsig;
    }
    st.fl = pr.flags; st.dD = 0;
    st.th = Math.atan2(Math.sin(st.th), Math.cos(st.th)); // a loop leaves the pitch a full turn up
  });
  const n = raw.length;
  const tr = {
    n, len: (n - 1) * DS, cps, gaps, finish: finish ?? (n - 1) * DS - 60, name: def.name,
    P: new Float64Array(n * 3), T: new Float32Array(n * 3), N: new Float32Array(n * 3), B: new Float32Array(n * 3),
    yaw: new Float32Array(n), pitch: new Float32Array(n), bank: new Float32Array(n), hw: new Float32Array(n), fl: new Uint8Array(n), piece: new Uint16Array(n),
    kn: new Float32Array(n), kg: new Float32Array(n)
  };
  raw.forEach((r, i) => {
    frame(r[3], r[4], r[5], r[6], fo);
    tr.P[i * 3] = r[0]; tr.P[i * 3 + 1] = r[1]; tr.P[i * 3 + 2] = r[2];
    tr.T[i * 3] = fo.Tx; tr.T[i * 3 + 1] = fo.Ty; tr.T[i * 3 + 2] = fo.Tz;
    tr.N[i * 3] = fo.Nx; tr.N[i * 3 + 1] = fo.Ny; tr.N[i * 3 + 2] = fo.Nz;
    tr.B[i * 3] = fo.Bx; tr.B[i * 3 + 1] = fo.By; tr.B[i * 3 + 2] = fo.Bz;
    tr.yaw[i] = r[3]; tr.pitch[i] = r[4]; tr.bank[i] = r[5]; tr.hw[i] = r[7]; tr.fl[i] = r[8]; tr.piece[i] = r[9];
  });
  // curvature: how fast the road's direction turns towards its up (kn, a hill's sag or a loop) and its left (kg)
  for (let i = 0; i < n; i++) {
    const a = Math.max(0, i - 1), b = Math.min(n - 1, i + 1), d = (b - a) * DS;
    const dTx = (tr.T[b * 3] - tr.T[a * 3]) / d, dTy = (tr.T[b * 3 + 1] - tr.T[a * 3 + 1]) / d, dTz = (tr.T[b * 3 + 2] - tr.T[a * 3 + 2]) / d;
    tr.kn[i] = dTx * tr.N[i * 3] + dTy * tr.N[i * 3 + 1] + dTz * tr.N[i * 3 + 2];
    tr.kg[i] = dTx * tr.B[i * 3] + dTy * tr.B[i * 3 + 1] + dTz * tr.B[i * 3 + 2];
  }
  return tr;
}

// The road's frame at distance s along it (between samples: blended and squared up again).
// o gets: P (x, y, z), T, N, B, hw, kn, kg, fl, i
export function frameAt(tr, s, o) {
  const n = tr.n;
  let i = Math.floor(s / DS);
  if (i < 0) i = 0; else if (i > n - 2) i = n - 2;
  const f = Math.min(1, Math.max(0, s / DS - i)), g = 1 - f, a = i * 3, b = a + 3;
  const P = tr.P, T = tr.T, N = tr.N;
  o.x = P[a] * g + P[b] * f; o.y = P[a + 1] * g + P[b + 1] * f; o.z = P[a + 2] * g + P[b + 2] * f;
  let tx = T[a] * g + T[b] * f, ty = T[a + 1] * g + T[b + 1] * f, tz = T[a + 2] * g + T[b + 2] * f;
  let l = Math.hypot(tx, ty, tz); tx /= l; ty /= l; tz /= l;
  let nx = N[a] * g + N[b] * f, ny = N[a + 1] * g + N[b + 1] * f, nz = N[a + 2] * g + N[b + 2] * f;
  const dn = nx * tx + ny * ty + nz * tz; nx -= tx * dn; ny -= ty * dn; nz -= tz * dn;
  l = Math.hypot(nx, ny, nz); nx /= l; ny /= l; nz /= l;
  o.Tx = tx; o.Ty = ty; o.Tz = tz; o.Nx = nx; o.Ny = ny; o.Nz = nz;
  o.Bx = ny * tz - nz * ty; o.By = nz * tx - nx * tz; o.Bz = nx * ty - ny * tx;
  o.hw = tr.hw[i] * g + tr.hw[i + 1] * f;
  o.kn = tr.kn[i] * g + tr.kn[i + 1] * f; o.kg = tr.kg[i] * g + tr.kg[i + 1] * f;
  o.i = f < 0.5 ? i : i + 1; o.fl = tr.fl[o.i];
  return o;
}

// Where is the point (x, y, z) relative to the road near sample `hint` (searching `back` samples behind and
// `ahead` in front)? o gets s (distance along), d (to the left of the centre line), h (above the surface), dist.
export function locate(tr, x, y, z, hint, back, ahead, o) {
  const P = tr.P, T = tr.T, n = tr.n;
  const i0 = Math.max(0, Math.floor(hint) - back), i1 = Math.min(n - 1, Math.floor(hint) + ahead);
  let best = -1, bd = Infinity, bt = 0;
  for (let i = i0; i <= i1; i++) {
    const a = i * 3, vx = x - P[a], vy = y - P[a + 1], vz = z - P[a + 2];
    const t = vx * T[a] + vy * T[a + 1] + vz * T[a + 2];
    if (t < -0.75 * DS || t > 0.75 * DS) continue;
    const ex = vx - T[a] * t, ey = vy - T[a + 1] * t, ez = vz - T[a + 2] * t;
    const d2 = ex * ex + ey * ey + ez * ez;
    if (d2 < bd) { bd = d2; best = i; bt = t; }
  }
  if (best < 0) { o.s = -1; o.dist = Infinity; return o; }
  frameAt(tr, best * DS + bt, o);
  const vx = x - o.x, vy = y - o.y, vz = z - o.z;
  o.s = best * DS + bt;
  o.d = vx * o.Bx + vy * o.By + vz * o.Bz;
  o.h = vx * o.Nx + vy * o.Ny + vz * o.Nz;
  o.dist = Math.sqrt(bd);
  return o;
}
