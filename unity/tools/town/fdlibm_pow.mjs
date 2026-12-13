// fdlibm's pow (e_pow.c), bit for bit, for the parity dumps. V8's Math.pow differs from fdlibm in about 6% of calls, by one
// ulp, so the dumps that run car physics set Math.pow to this, and the C# port (Driving/JsMath.cs, JsMath.Pow) computes the
// same numbers. Sin, cos, exp and atan2 are fdlibm's in V8 as well, so they need no patch.
const f = new Float64Array(1);
const w = new Uint32Array(f.buffer); // little-endian: w[0] low word, w[1] high word
const HI = (x) => { f[0] = x; return w[1] | 0; };
const LO = (x) => { f[0] = x; return w[0] | 0; };
const withHI = (x, hi) => { f[0] = x; w[1] = hi >>> 0; return f[0]; };
const withLO = (x, lo) => { f[0] = x; w[0] = lo >>> 0; return f[0]; };
const scalbn = (x, n) => x * 2 ** n;

const bp = [1.0, 1.5];
const dp_h = [0.0, 5.84962487220764160156e-01];
const dp_l = [0.0, 1.35003920212974897128e-08];
const two53 = 9007199254740992.0, huge = 1.0e300, tiny = 1.0e-300;
const L1 = 5.99999999999994648725e-01, L2 = 4.28571428578550184252e-01, L3 = 3.33333329818377432918e-01,
  L4 = 2.72728123808534006489e-01, L5 = 2.30660745775561754067e-01, L6 = 2.06975017800338417784e-01;
const P1 = 1.66666666666666019037e-01, P2 = -2.77777777770155933842e-03, P3 = 6.61375632143793436117e-05,
  P4 = -1.65339022054652515390e-06, P5 = 4.13813679705723846039e-08;
const lg2 = 6.93147180559945286227e-01, lg2_h = 6.93147182464599609375e-01, lg2_l = -1.90465429995776804525e-09;
const ovt = 8.0085662595372944372e-17;
const cp = 9.61796693925975554329e-01, cp_h = 9.61796700954437255859e-01, cp_l = -7.02846165095275826516e-09;
const ivln2 = 1.44269504088896338700e+00, ivln2_h = 1.44269502162933349609e+00, ivln2_l = 1.92596299112661746887e-08;

export function pow(x, y) {
  const hx = HI(x), lx = LO(x) >>> 0;
  const hy = HI(y), ly = LO(y) >>> 0;
  let ix = hx & 0x7fffffff;
  const iy = hy & 0x7fffffff;
  if ((iy | ly) === 0) return 1;
  if (ix > 0x7ff00000 || (ix === 0x7ff00000 && lx !== 0) || iy > 0x7ff00000 || (iy === 0x7ff00000 && ly !== 0)) return x + y;
  let yisint = 0;
  if (hx < 0) {
    if (iy >= 0x43400000) yisint = 2;
    else if (iy >= 0x3ff00000) {
      const k = (iy >> 20) - 0x3ff;
      if (k > 20) {
        const j = ly >>> (52 - k);
        if (((j << (52 - k)) >>> 0) === ly) yisint = 2 - (j & 1);
      } else if (ly === 0) {
        const j = iy >> (20 - k);
        if ((j << (20 - k)) === iy) yisint = 2 - (j & 1);
      }
    }
  }
  if (ly === 0) {
    if (iy === 0x7ff00000) {
      if (((ix - 0x3ff00000) | lx) === 0) return y - y;
      else if (ix >= 0x3ff00000) return hy >= 0 ? y : 0;
      else return hy < 0 ? -y : 0;
    }
    if (iy === 0x3ff00000) return hy < 0 ? 1 / x : x;
    if (hy === 0x40000000) return x * x;
    if (hy === 0x3fe00000) { if (hx >= 0) return Math.sqrt(x); }
  }
  let ax = Math.abs(x);
  if (lx === 0) {
    if (ix === 0x7ff00000 || ix === 0 || ix === 0x3ff00000) {
      let z = ax;
      if (hy < 0) z = 1 / z;
      if (hx < 0) {
        if (((ix - 0x3ff00000) | yisint) === 0) z = (z - z) / (z - z);
        else if (yisint === 1) z = -z;
      }
      return z;
    }
  }
  let n = (hx >> 31) + 1;
  if ((n | yisint) === 0) return (x - x) / (x - x);
  let s = 1;
  if ((n | (yisint - 1)) === 0) s = -1;
  let t1, t2;
  if (iy > 0x41e00000) {
    if (iy > 0x43f00000) {
      if (ix <= 0x3fefffff) return hy < 0 ? huge * huge : tiny * tiny;
      if (ix >= 0x3ff00000) return hy > 0 ? huge * huge : tiny * tiny;
    }
    if (ix < 0x3fefffff) return hy < 0 ? s * huge * huge : s * tiny * tiny;
    if (ix > 0x3ff00000) return hy > 0 ? s * huge * huge : s * tiny * tiny;
    const t = ax - 1;
    const w2 = (t * t) * (0.5 - t * (0.3333333333333333333333 - t * 0.25));
    const u = ivln2_h * t;
    const v = t * ivln2_l - w2 * ivln2;
    t1 = withLO(u + v, 0);
    t2 = v - (t1 - u);
  } else {
    n = 0;
    if (ix < 0x00100000) { ax *= two53; n -= 53; ix = HI(ax); }
    n += (ix >> 20) - 0x3ff;
    const j0 = ix & 0x000fffff;
    ix = j0 | 0x3ff00000;
    let k;
    if (j0 <= 0x3988E) k = 0;
    else if (j0 < 0xBB67A) k = 1;
    else { k = 0; n += 1; ix -= 0x00100000; }
    ax = withHI(ax, ix);
    let u = ax - bp[k];
    let v = 1 / (ax + bp[k]);
    const ss = u * v;
    const s_h = withLO(ss, 0);
    const t_h0 = withHI(0, ((ix >> 1) | 0x20000000) + 0x00080000 + (k << 18));
    let t_l = ax - (t_h0 - bp[k]);
    const s_l = v * ((u - s_h * t_h0) - s_h * t_l);
    let s2 = ss * ss;
    let r = s2 * s2 * (L1 + s2 * (L2 + s2 * (L3 + s2 * (L4 + s2 * (L5 + s2 * L6)))));
    r += s_l * (s_h + ss);
    s2 = s_h * s_h;
    const t_h = withLO(3.0 + s2 + r, 0);
    t_l = r - ((t_h - 3.0) - s2);
    u = s_h * t_h;
    v = s_l * t_h + t_l * ss;
    const p_h = withLO(u + v, 0);
    const p_l = v - (p_h - u);
    const z_h = cp_h * p_h;
    const z_l = cp_l * p_h + p_l * cp + dp_l[k];
    const tn = n;
    t1 = withLO((z_h + z_l) + dp_h[k] + tn, 0);
    t2 = z_l - (((t1 - tn) - dp_h[k]) - z_h);
  }
  const y1 = withLO(y, 0);
  let p_l = (y - y1) * t1 + y * t2;
  let p_h = y1 * t1;
  let z = p_l + p_h;
  let j = HI(z);
  const i = LO(z);
  if (j >= 0x40900000) {
    if (((j - 0x40900000) | i) !== 0) return s * huge * huge;
    if (p_l + ovt > z - p_h) return s * huge * huge;
  } else if ((j & 0x7fffffff) >= 0x4090cc00) {
    if (((j - 0xc090cc00) | i) !== 0) return s * tiny * tiny;
    if (p_l <= z - p_h) return s * tiny * tiny;
  }
  const ij = j & 0x7fffffff;
  let k = (ij >> 20) - 0x3ff;
  n = 0;
  if (ij > 0x3fe00000) {
    n = j + (0x00100000 >> (k + 1));
    k = ((n & 0x7fffffff) >> 20) - 0x3ff;
    const tt = withHI(0, n & ~(0x000fffff >> k));
    n = ((n & 0x000fffff) | 0x00100000) >> (20 - k);
    if (j < 0) n = -n;
    p_h -= tt;
  }
  const tq = withLO(p_l + p_h, 0);
  const u2 = tq * lg2_h;
  const v2 = (p_l - (tq - p_h)) * lg2 + tq * lg2_l;
  z = u2 + v2;
  const w2 = v2 - (z - u2);
  const t2s = z * z;
  const t1s = z - t2s * (P1 + t2s * (P2 + t2s * (P3 + t2s * (P4 + t2s * P5))));
  const r2 = (z * t1s) / (t1s - 2) - (w2 + z * w2);
  z = 1 - (r2 - z);
  j = HI(z);
  j += (n << 20);
  if ((j >> 20) <= 0) z = scalbn(z, n);
  else z = withHI(z, HI(z) + (n << 20));
  return s * z;
}

