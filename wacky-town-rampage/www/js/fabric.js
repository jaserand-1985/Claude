// Procedural fabrics and the "plush" material every toy in the town is drawn with.
//
// Fabric textures are generated at start-up (no image files): each layer of one texture array
// holds a tileable fabric (felt, knit, corduroy, terry, weave, twill, fleece, burlap, smooth vinyl,
// satin) packed as R = albedo detail, G = height, B/A = normal x/y.
//
// The plush material is MeshPhysicalMaterial (with sheen, for the soft velvet glow fabric has)
// plus injected shader code driven by per-vertex attributes from plushgeo.js:
//   aST    panel coordinates in metres (where on the sewn panel this point is)
//   aPanel panel size in metres; the panel's edges are its seams
//   aFab   (fabric layer, pattern id, fabric scale x16, seam style)
//   aPat   pattern parameters (window grid, stripe colour, sign cell, ...)
//   aTint  1 where an instanced mesh's per-instance colour applies
// so one material draws seams, top-stitching, windows, awning stripes, quilting, felt bricks,
// roof shingles, road markings, cobbles, shop signs and a working clock face.
import * as THREE from 'three';
import { hash2, clamp } from './util.js';

export const FAB = { FELT: 0, KNIT: 1, CORD: 2, TERRY: 3, WEAVE: 4, TWILL: 5, FLEECE: 6, BURLAP: 7, VINYL: 8, SATIN: 9 };
export const PAT = { NONE: 0, WINDOWS: 1, STRIPES: 2, QUILT: 3, BRICKS: 4, SHINGLES: 5, DOTS: 6, CARWIN: 7, ROAD: 8, COBBLE: 9, SIGN: 10, CHECKER: 11, CLOCK: 12, PATCHWORK: 13, WATER: 14, SIGNAL: 15, LAMP: 16, BUTTON: 17, SIREN: 18 };
export const SEAM = { NONE: 0, CREASE: 1, STITCHED: 2, STITCH_ONLY: 3 };

const N_LAYERS = 10;
// metres per texture tile, normal strength, roughness, sheen, sheen roughness
const FAB_PARAMS = [
  [1.3, 0.85, 0.96, 0.55, 0.55], // felt
  [1.1, 1.25, 0.92, 0.45, 0.45], // knit
  [1.6, 1.0, 0.88, 0.42, 0.4],   // corduroy
  [0.9, 1.0, 0.98, 0.75, 0.6],   // terry (towel / chenille)
  [0.55, 0.8, 0.88, 0.35, 0.5],  // plain cotton weave
  [0.8, 0.8, 0.84, 0.35, 0.45],  // denim twill
  [1.6, 0.45, 0.8, 1.0, 0.45],   // fleece / minky
  [1.2, 1.2, 0.97, 0.2, 0.7],    // burlap
  [1.0, 0.0, 0.22, 0.0, 0.5],    // smooth vinyl / button plastic
  [2.4, 0.35, 0.32, 0.35, 0.25]  // satin
];

// ---------------------------------------------------------------- texture generation
function lattice(seed) {
  return (i, j) => hash2(i * 7 + seed * 1013, j * 13 + seed * 7919);
}
// Periodic value noise: u, v in [0,1), period lattice cells per tile.
function vnoise(L, u, v, period) {
  const x = u * period, y = v * period;
  const x0 = Math.floor(x), y0 = Math.floor(y), fx = x - x0, fy = y - y0;
  const sx = fx * fx * (3 - 2 * fx), sy = fy * fy * (3 - 2 * fy);
  const m = (a) => ((a % period) + period) % period;
  const a = L(m(x0), m(y0)), b = L(m(x0 + 1), m(y0)), c = L(m(x0), m(y0 + 1)), d = L(m(x0 + 1), m(y0 + 1));
  return a + (b - a) * sx + (c - a) * sy + (a - b - c + d) * sx * sy;
}
function fbm(L, u, v, base, oct) {
  let s = 0, amp = 0.5, tot = 0;
  for (let o = 0; o < oct; o++) { s += vnoise(L, u, v, base << o) * amp; tot += amp; amp *= 0.5; }
  return s / tot;
}

function genLayer(k, S, H, A) {
  const L = lattice(k + 3), L2 = lattice(k + 41);
  const idx = (x, y) => ((y + S) % S) * S + ((x + S) % S);
  const bump = (f) => Math.pow(Math.max(0, Math.sin(Math.PI * f)), 0.6);
  switch (k) {
    case FAB.FELT: {
      for (let y = 0; y < S; y++) for (let x = 0; x < S; x++) {
        const u = x / S, v = y / S, n = fbm(L, u, v, 6, 5);
        H[y * S + x] = 0.35 + n * 0.45; A[y * S + x] = 0.9 + (n - 0.5) * 0.35;
      }
      // matted fibres
      let seed = 1;
      const r = () => (seed = (seed * 16807) % 2147483647) / 2147483647;
      for (let i = 0; i < S * 14; i++) {
        let x = r() * S, y = r() * S; const ang = r() * Math.PI * 2, len = 4 + r() * 12, str = 0.06 + r() * 0.12;
        const dx = Math.cos(ang) * 0.5, dy = Math.sin(ang) * 0.5;
        for (let s = 0; s < len * 2; s++) { const j = idx(Math.round(x), Math.round(y)); H[j] = Math.min(1, H[j] + str); A[j] += str * 0.25; x += dx; y += dy; }
      }
      break;
    }
    case FAB.KNIT: {
      const cols = 5, rows = 7, cw = S / cols, ch = S / rows;
      for (let y = 0; y < S; y++) for (let x = 0; x < S; x++) {
        let h = 0;
        const ci = Math.floor(x / cw), cj = Math.floor(y / ch);
        for (let dj = -1; dj <= 1; dj++) for (let di = -1; di <= 1; di++) {
          const cx = (ci + di + 0.5) * cw, cy = (cj + dj + 0.5) * ch;
          for (let leg = -1; leg <= 1; leg += 2) {
            const lx = cx + leg * cw * 0.22, ly = cy;
            const ang = leg * 0.55; // legs lean into a V
            const px = x - lx, py = y - ly;
            const ax = Math.cos(ang) * px - Math.sin(ang) * py, ay = Math.sin(ang) * px + Math.cos(ang) * py;
            const ex = ax / (cw * 0.24), ey = ay / (ch * 0.72);
            const d = ex * ex + ey * ey;
            if (d < 1) {
              const twist = 0.86 + 0.14 * Math.sin((ay / ch) * 22 + (ax / cw) * 9 * leg);
              h = Math.max(h, Math.sqrt(1 - d) * twist);
            }
          }
        }
        const n = fbm(L, x / S, y / S, 16, 3);
        H[y * S + x] = h * 0.9 + n * 0.1; A[y * S + x] = 0.5 + h * 0.62 + (n - 0.5) * 0.12;
      }
      break;
    }
    case FAB.CORD: {
      const ribs = 14;
      for (let y = 0; y < S; y++) for (let x = 0; x < S; x++) {
        const u = x / S, v = y / S;
        const f = (u * ribs) % 1, h = bump(f);
        const n = vnoise(L, u * 0.5, v, 48) * 0.6 + vnoise(L2, u, v, 12) * 0.4;
        H[y * S + x] = h * 0.85 + n * 0.15; A[y * S + x] = 0.66 + h * 0.42 + (n - 0.5) * 0.14;
      }
      break;
    }
    case FAB.TERRY: {
      for (let i = 0; i < S * S; i++) { const x = i % S, y = (i / S) | 0; const n = fbm(L, x / S, y / S, 8, 4); H[i] = 0.2 + n * 0.3; A[i] = 0.78 + n * 0.2; }
      let seed = 7;
      const r = () => (seed = (seed * 16807) % 2147483647) / 2147483647;
      for (let i = 0; i < S * 5; i++) {
        const cx = r() * S, cy = r() * S, rad = 2.5 + r() * 3.5, th = 1.3;
        for (let y = Math.floor(cy - rad - 2); y <= cy + rad + 2; y++) for (let x = Math.floor(cx - rad - 2); x <= cx + rad + 2; x++) {
          const d = Math.abs(Math.hypot(x - cx, y - cy) - rad);
          if (d < th) { const j = idx(x, y), h = 0.55 + 0.45 * Math.cos((d / th) * Math.PI * 0.5); if (h > H[j]) { H[j] = h; A[j] = 0.8 + h * 0.3; } }
        }
      }
      break;
    }
    case FAB.WEAVE: case FAB.TWILL: case FAB.BURLAP: {
      const T = k === FAB.WEAVE ? 16 : k === FAB.TWILL ? 12 : 21; // pixels per thread
      const n = S / T;
      for (let y = 0; y < S; y++) for (let x = 0; x < S; x++) {
        const i = Math.floor(x / T), j = Math.floor(y / T);
        let fx = x / T - i, fy = y / T - j;
        let warpTop;
        if (k === FAB.TWILL) warpTop = (((i - j) % 4) + 4) % 4 < 2; else warpTop = ((i + j) & 1) === 0;
        const thick = k === FAB.BURLAP ? 0.62 + hash2(i, 3) * 0.2 : 0.95;
        const thickW = k === FAB.BURLAP ? 0.62 + hash2(j, 9) * 0.2 : 0.95;
        // thread centred in its cell, width `thick` of the cell
        const inWarp = Math.abs(fx - 0.5) < thick * 0.5, inWeft = Math.abs(fy - 0.5) < thickW * 0.5;
        let h = 0, a = 0.35;
        const pw = (Math.abs(fx - 0.5) / (thick * 0.5)), pf = (Math.abs(fy - 0.5) / (thickW * 0.5));
        const prW = Math.sqrt(Math.max(0, 1 - pw * pw)), prF = Math.sqrt(Math.max(0, 1 - pf * pf));
        if (warpTop && inWarp) { h = 0.55 + 0.45 * prW * (0.75 + 0.25 * Math.sin(Math.PI * fy)); a = k === FAB.TWILL ? 0.82 + 0.15 * prW : 0.78 + 0.3 * prW; }
        else if (!warpTop && inWeft) { h = 0.55 + 0.45 * prF * (0.75 + 0.25 * Math.sin(Math.PI * fx)); a = k === FAB.TWILL ? 1.18 + 0.12 * prF : 0.78 + 0.3 * prF; }
        else if (inWarp) { h = 0.3 * prW; a = 0.6; }
        else if (inWeft) { h = 0.3 * prF; a = 0.6; }
        const nz = vnoise(L, x / S, y / S, n * 2);
        H[y * S + x] = h * 0.9 + nz * 0.1; A[y * S + x] = a + (nz - 0.5) * 0.12;
      }
      break;
    }
    case FAB.FLEECE: {
      for (let y = 0; y < S; y++) for (let x = 0; x < S; x++) {
        const u = x / S, v = y / S, n = fbm(L, u, v, 8, 5), m = vnoise(L2, u, v, 64);
        H[y * S + x] = 0.4 + n * 0.4 + m * 0.2; A[y * S + x] = 0.95 + (n - 0.5) * 0.12;
      }
      break;
    }
    case FAB.SATIN: {
      for (let y = 0; y < S; y++) for (let x = 0; x < S; x++) {
        const u = x / S, v = y / S;
        const w = Math.sin(Math.PI * 2 * (u * 3 + 0.25 * Math.sin(Math.PI * 2 * v * 2))) * 0.5 + 0.5;
        H[y * S + x] = 0.4 + w * 0.2 + vnoise(L, u, v, 64) * 0.05; A[y * S + x] = 0.96 + w * 0.08;
      }
      break;
    }
    default: // vinyl: flat
      H.fill(0.5); A.fill(1);
  }
}

export function makeFabricTexture(renderer, S = 256) {
  const data = new Uint8Array(S * S * 4 * N_LAYERS);
  const H = new Float32Array(S * S), A = new Float32Array(S * S);
  for (let k = 0; k < N_LAYERS; k++) {
    H.fill(0); A.fill(0);
    genLayer(k, S, H, A);
    const str = k === FAB.VINYL ? 0 : 3.2;
    const off = k * S * S * 4;
    for (let y = 0; y < S; y++) for (let x = 0; x < S; x++) {
      const i = y * S + x;
      const hx = H[y * S + ((x + 1) % S)] - H[y * S + ((x - 1 + S) % S)];
      const hy = H[((y + 1) % S) * S + x] - H[((y - 1 + S) % S) * S + x];
      let nx = -hx * str, ny = -hy * str;
      const l = Math.hypot(nx, ny); if (l > 0.95) { nx *= 0.95 / l; ny *= 0.95 / l; }
      data[off + i * 4] = clamp(Math.round((A[i] / 1.6) * 255), 0, 255);
      data[off + i * 4 + 1] = clamp(Math.round(H[i] * 255), 0, 255);
      data[off + i * 4 + 2] = clamp(Math.round((nx * 0.5 + 0.5) * 255), 0, 255);
      data[off + i * 4 + 3] = clamp(Math.round((ny * 0.5 + 0.5) * 255), 0, 255);
    }
  }
  const tex = new THREE.DataArrayTexture(data, S, S, N_LAYERS);
  tex.format = THREE.RGBAFormat; tex.type = THREE.UnsignedByteType;
  tex.wrapS = tex.wrapT = THREE.RepeatWrapping;
  tex.minFilter = THREE.LinearMipmapLinearFilter; tex.magFilter = THREE.LinearFilter;
  tex.generateMipmaps = true;
  tex.anisotropy = Math.min(8, renderer.capabilities.getMaxAnisotropy());
  tex.needsUpdate = true;
  return tex;
}

// A felt swatch as a CSS background (data URL) for the menus.
export function feltSwatchURL(color = '#e8584a', size = 128) {
  const c = document.createElement('canvas'); c.width = c.height = size;
  const g = c.getContext('2d'); g.fillStyle = color; g.fillRect(0, 0, size, size);
  const L = lattice(5);
  const img = g.getImageData(0, 0, size, size), d = img.data;
  for (let y = 0; y < size; y++) for (let x = 0; x < size; x++) {
    const n = fbm(L, x / size, y / size, 4, 5), f = 0.86 + n * 0.28, i = (y * size + x) * 4;
    d[i] *= f; d[i + 1] *= f; d[i + 2] *= f;
  }
  g.putImageData(img, 0, 0);
  g.globalAlpha = 0.12; g.strokeStyle = '#fff'; g.lineWidth = 0.7;
  let seed = 3; const r = () => (seed = (seed * 16807) % 2147483647) / 2147483647;
  for (let i = 0; i < 260; i++) { const x = r() * size, y = r() * size, a = r() * 6.28, l = 3 + r() * 7; g.beginPath(); g.moveTo(x, y); g.lineTo(x + Math.cos(a) * l, y + Math.sin(a) * l); g.stroke(); }
  return c.toDataURL();
}

// ---------------------------------------------------------------- shop sign atlas
export const SIGN_COLS = 4, SIGN_ROWS = 16;
export const SHOP_NAMES = [
  'BUTTON BAKERY', 'YARN BARN', 'SEW & SEW', 'FLUFF CAFE', 'PINS PIZZA', 'THIMBLE TOYS', 'BOBBIN BOOKS', 'STITCH DINER',
  'COTTON CANDY', 'FELT GOOD GYM', 'KNIT WITS', 'PURL PETS', 'ZIPPER MOTORS', 'PATCH PHARMACY', 'TASSEL TACOS', 'PLUSH BANK',
  'HEMLINE HATS', 'DARN GOOD DONUTS', 'SPOOL SHOES', 'NEEDLE NEWS', 'QUILT & CO', 'POMPOM PARLOR', 'TWEED TAILOR', 'LINT LAUNDRY',
  'FRINGE FLOWERS', 'BOBBLE BURGERS', 'VELVET VIDEO', 'CROCHET CORNER', 'LACE LIBRARY', 'GINGHAM GROCER', 'SNUGGLE SUITES', 'MITTEN MARKET',
  'FLUFFINGTON HALL', 'POLICE', 'FIRE STATION', 'SCHOOL', 'MUSEUM', 'POST OFFICE', 'TOWN BANK', 'CINEMA',
  'CHECKPOINT', 'FINISH', 'START'
];
export function makeSignAtlas() {
  const W = 1024, H = 1024, cw = W / SIGN_COLS, ch = H / SIGN_ROWS;
  const c = document.createElement('canvas'); c.width = W; c.height = H;
  const g = c.getContext('2d');
  g.clearRect(0, 0, W, H);
  SHOP_NAMES.forEach((name, i) => {
    const x = (i % SIGN_COLS) * cw, y = Math.floor(i / SIGN_COLS) * ch;
    let fs = 40; g.font = `400 ${fs}px "Luckiest Guy", "Fredoka", sans-serif`;
    while (g.measureText(name).width > cw - 26 && fs > 14) { fs -= 2; g.font = `400 ${fs}px "Luckiest Guy", "Fredoka", sans-serif`; }
    g.textAlign = 'center'; g.textBaseline = 'middle';
    g.lineJoin = 'round'; g.lineWidth = 7; g.strokeStyle = 'rgba(60,30,20,0.9)';
    g.strokeText(name, x + cw / 2, y + ch / 2 + 3);
    g.fillStyle = '#fff6e0'; g.fillText(name, x + cw / 2, y + ch / 2 + 3);
    g.setLineDash([5, 4]); g.lineWidth = 2; g.strokeStyle = 'rgba(255,246,224,0.85)';
    g.strokeRect(x + 7, y + 7, cw - 14, ch - 14); g.setLineDash([]);
  });
  const t = new THREE.CanvasTexture(c);
  t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 4; t.generateMipmaps = true; t.minFilter = THREE.LinearMipmapLinearFilter;
  return t;
}

// ---------------------------------------------------------------- the plush material
export const PLUSH_UNIFORMS = {
  uFabTex: { value: null },
  uSignTex: { value: null },
  uFabScale: { value: FAB_PARAMS.map((p) => p[0]) },
  uFabNrm: { value: FAB_PARAMS.map((p) => p[1]) },
  uFabRough: { value: FAB_PARAMS.map((p) => p[2]) },
  uFabSheen: { value: FAB_PARAMS.map((p) => p[3]) },
  uFabSheenR: { value: FAB_PARAMS.map((p) => p[4]) },
  uNight: { value: 0 },
  uTime: { value: 0 },
  uDetail: { value: 1 },
  uAOMap: { value: null },
  uAOXform: { value: new THREE.Vector4(0, 0, 0, 0) },
  uSunShadow: { value: null },                       // the sun's shadow depth, compared in hardware (render.js)
  uShadowTaps: { value: new THREE.Vector2(1.1, 0.35) } // shadow filter tap offsets in texels, per tier
};

// The sun's shadow filter: four taps on a rotated grid, each one a hardware 2x2 compare-and-blend of the
// depth texture. Offsets (a, b) = (1.1, 0.35) texels give about the softness of three's PCFSoftShadowMap
// (16 taps, High today) and (0.8, 0.27) its 17-tap PCF (Medium and Low). It replaces three's PCF branch, so
// the renderer runs PCFShadowMap (PCFSoftShadowMap is gone from three in r186). The sun is the only light
// that casts shadows, so its map is the one read.
const PCF_BRANCH = '#if defined( SHADOWMAP_TYPE_PCF )';
const SHADOW_PARS = (() => {
  const src = THREE.ShaderChunk.shadowmap_pars_fragment;
  const a = src.indexOf(PCF_BRANCH), b = src.indexOf('#elif defined( SHADOWMAP_TYPE_PCF_SOFT )', a);
  if (a < 0 || b < 0) throw new Error('three shadow chunk changed: update fabric.js SHADOW_PARS');
  return '#ifdef USE_SHADOWMAP\nuniform highp sampler2DShadow uSunShadow;\nuniform vec2 uShadowTaps;\n#endif\n' + src.slice(0, a) + /* glsl */`${PCF_BRANCH}
      vec2 ta = uShadowTaps / shadowMapSize;
      shadow = 0.25 * (
        texture( uSunShadow, vec3( shadowCoord.xy + vec2( -ta.x, -ta.y ), shadowCoord.z ) ) +
        texture( uSunShadow, vec3( shadowCoord.xy + vec2( ta.y, -ta.x ), shadowCoord.z ) ) +
        texture( uSunShadow, vec3( shadowCoord.xy + vec2( ta.x, ta.y ), shadowCoord.z ) ) +
        texture( uSunShadow, vec3( shadowCoord.xy + vec2( -ta.y, ta.x ), shadowCoord.z ) ) );
    ` + src.slice(b);
})();

const VERT_DECL = /* glsl */`
attribute vec2 aST;
attribute vec2 aPanel;
attribute vec4 aFab;
attribute vec4 aPat;
#ifdef PLUSH_TINT
attribute float aTint;
#endif
varying vec2 vST;
varying vec3 vWPos;
flat varying vec2 vPanel;
flat varying vec4 vFab;
flat varying vec4 vPat;
vec3 plushSRGB(vec3 c) { return mix(pow(c * 0.9478672986 + 0.0521327014, vec3(2.4)), c * 0.0773993808, vec3(lessThanEqual(c, vec3(0.04045)))); }
`;
// Vertex colours arrive as 8-bit sRGB with alpha (PlushBuilder.build), which three declares as a vec4
// (USE_COLOR_ALPHA); older float colours (vec3, linear) still work.
const VERT_COLOR = /* glsl */`
#if defined( USE_COLOR_ALPHA )
  vColor = vec4(plushSRGB(color.rgb), 1.0);
#else
  vColor = vec3(1.0);
  #ifdef USE_COLOR
    vColor *= color;
  #endif
#endif
vST = aST; vPanel = aPanel; vFab = aFab; vPat = aPat;
#ifdef USE_INSTANCING_COLOR
  #ifdef PLUSH_TINT
    // aTint is 1 where the instance colour applies. Instanced town pieces (trees) add 2: they are scaled
    // per instance, so their panel coordinates scale with them, and they darken near the ground below.
    vColor.rgb *= mix(vec3(1.0), instanceColor.rgb, aTint > 1.5 ? aTint - 2.0 : aTint);
    if (aTint > 1.5) { vec2 isc = vec2(length(instanceMatrix[0].xyz), length(instanceMatrix[1].xyz)); vST *= isc; vPanel *= isc; }
    // instanced traffic lights: each junction's phase rides in the instance colour
    if (aFab.y == 15.0) vPat.z += instanceColor.r * 18.0;
  #else
    vColor.rgb *= instanceColor.rgb;
  #endif
#endif
`;
const VERT_WPOS = /* glsl */`
#include <worldpos_vertex>
{
  vec4 wp4 = vec4(transformed, 1.0);
  #ifdef USE_INSTANCING
    wp4 = instanceMatrix * wp4;
  #endif
  vWPos = (modelMatrix * wp4).xyz;
  #if defined( USE_INSTANCING ) && defined( PLUSH_TINT )
    // contact darkening near the pavement (as PlushBuilder bakes it for town geometry; CURB = 0.25)
    if (aTint > 1.5) vColor.rgb *= 0.62 + 0.38 * clamp((vWPos.y - 0.25) / 1.4, 0.0, 1.0);
  #endif
}
`;

const FRAG_DECL = /* glsl */`
uniform highp sampler2DArray uFabTex;
uniform sampler2D uSignTex;
uniform float uFabScale[${N_LAYERS}];
uniform float uFabNrm[${N_LAYERS}];
uniform float uFabRough[${N_LAYERS}];
uniform float uFabSheen[${N_LAYERS}];
uniform float uFabSheenR[${N_LAYERS}];
uniform float uNight;
uniform float uTime;
uniform float uDetail;
uniform sampler2D uAOMap;
uniform vec4 uAOXform;
varying vec2 vST;
varying vec3 vWPos;
flat varying vec2 vPanel;
flat varying vec4 vFab;
flat varying vec4 vPat;

float pHash(vec2 p) { p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
float sdRR(vec2 p, vec2 b, float r) { vec2 q = abs(p) - b + r; return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - r; }
mat3 plushTBN(vec3 N, vec3 p, vec2 uv) {
  vec3 dp1 = dFdx(p), dp2 = dFdy(p);
  vec2 duv1 = dFdx(uv), duv2 = dFdy(uv);
  vec3 dp2perp = cross(dp2, N), dp1perp = cross(N, dp1);
  vec3 T = dp2perp * duv1.x + dp1perp * duv2.x;
  vec3 B = dp2perp * duv1.y + dp1perp * duv2.y;
  float det = max(dot(T, T), dot(B, B));
  float sc = det == 0.0 ? 0.0 : inversesqrt(det);
  return mat3(T * sc, B * sc, N);
}
// a sewn crease along a line: d = distance (m), g = direction pointing away from the line (st space)
void plushCrease(inout vec2 nT, inout float alb, inout float ao, float d, vec2 g, float w, float depth, float aw) {
  float t = clamp(d / w, 0.0, 1.0);
  float fade = 1.0 - smoothstep(w * 0.6, w * 2.5, aw);
  nT -= g * 6.0 * t * (1.0 - t) * depth * fade;
  alb *= mix(1.0, mix(0.55, 1.0, smoothstep(0.0, w * 0.8, d)), fade);
  ao *= mix(1.0, mix(0.6, 1.0, smoothstep(0.0, w, d)), fade);
}
`;

// Runs right after three's color_fragment: works out the fabric, the pattern and the seams.
const FRAG_MAIN = /* glsl */`
int fl = int(vFab.x + 0.5);
float fsc = uFabScale[fl] * max(vFab.z / 16.0, 0.05);
vec4 fab = texture(uFabTex, vec3(vST / fsc, float(fl)));
vec3 base = diffuseColor.rgb;
float alb = mix(1.0, fab.r * 1.6, uDetail);
vec2 nT = (fab.ba * 2.0 - 1.0) * uFabNrm[fl] * uDetail;
float cav = fab.g;
float rough = uFabRough[fl] * mix(1.06, 0.94, cav);
float sheenK = uFabSheen[fl];
vec3 emis = vec3(0.0);
float ao = mix(0.82, 1.0, cav);
int pat = int(vFab.y + 0.5);
vec2 st = vST; vec2 P = vPanel;
if (pat == 14) { // ---- water: satin that ripples and drifts
  vec2 w1 = st * 0.08 + vec2(uTime * 0.05, uTime * 0.02);
  vec4 f2 = texture(uFabTex, vec3(w1, float(${FAB.SATIN})));
  vec4 f3 = texture(uFabTex, vec3(st * 0.13 - vec2(uTime * 0.03, -uTime * 0.04), float(${FAB.SATIN})));
  nT = ((f2.ba + f3.ba) - 1.0) * 0.55;
  base *= 0.9 + (f2.g + f3.g) * 0.12;
  alb = 1.0; rough = 0.2; sheenK = 0.25; cav = 0.5;
}
float aw = fwidth(st.x) + fwidth(st.y);
if (uAOXform.z > 0.0) { // baked contact shadows round buildings and trees
  float ga = texture(uAOMap, (vWPos.xz - uAOXform.xy) * uAOXform.z).r;
  ao *= mix(ga, 1.0, clamp((vWPos.y - 0.15) / 3.0, 0.0, 1.0));
}

if (pat == 1) { // ---- windows: vPat = bay width, floor height, window width frac, window height frac
  vec2 cell = vPat.xy;
  vec2 n = max(floor(P / cell), vec2(1.0));
  vec2 off = (P - n * cell) * 0.5;
  vec2 q = (st - off) / cell;
  vec2 ci = floor(q);
  if (ci.x >= 0.0 && ci.y >= 0.0 && ci.x < n.x && ci.y < n.y) {
    vec2 f = (fract(q) - vec2(0.5, 0.46)) * cell;
    vec2 hs = vec2(vPat.z * cell.x, vPat.w * cell.y) * 0.5;
    float rr = min(hs.x, hs.y) * 0.35;
    float sd = sdRR(f, hs, rr);
    float e = 0.02;
    vec2 gr = vec2(sdRR(f + vec2(e, 0.0), hs, rr) - sdRR(f - vec2(e, 0.0), hs, rr), sdRR(f + vec2(0.0, e), hs, rr) - sdRR(f - vec2(0.0, e), hs, rr));
    gr = normalize(gr + 1e-5);
    float fw = 0.13;
    float inWin = 1.0 - smoothstep(-aw, aw, sd);
    float glass = 1.0 - smoothstep(-fw - aw, -fw + aw, sd);
    float h = pHash(ci + vec2(vPat.x * 3.1, P.x));
    vec3 frameCol = mix(base, vec3(1.0, 0.96, 0.88), 0.72);
    vec3 glassCol = mix(vec3(0.5, 0.7, 0.86), vec3(0.62, 0.8, 0.92), h);
    // little felt curtains in some windows
    float cur = step(0.55, h) * (1.0 - smoothstep(hs.x * 0.42 - aw, hs.x * 0.42 + aw, hs.x - abs(f.x)));
    vec3 curCol = h > 0.8 ? vec3(0.98, 0.62, 0.7) : h > 0.68 ? vec3(0.99, 0.86, 0.45) : vec3(0.6, 0.86, 0.72);
    // the frame is a raised felt patch; the glass sits in it
    float rim = 1.0 - smoothstep(0.0, 0.05, abs(sd));
    float rimIn = 1.0 - smoothstep(0.0, 0.04, abs(sd + fw));
    nT += gr * rim * 0.7 - gr * rimIn * 0.55;
    base = mix(base, frameCol, inWin);
    base = mix(base, mix(glassCol, curCol, cur), glass);
    alb = mix(alb, mix(1.0, alb, cur), glass);
    nT = mix(nT, nT * cur, glass * 0.9);
    rough = mix(rough, mix(0.18, rough, cur), glass);
    sheenK *= 1.0 - glass * (1.0 - cur);
    float lit = step(0.42, fract(h * 7.13));
    emis += glass * lit * uNight * mix(vec3(1.0, 0.72, 0.36), vec3(1.0, 0.85, 0.6), h) * (cur > 0.5 ? 0.9 : 1.6);
    // stitched outline round the frame
    float sd2 = abs(sd + fw * 0.45);
    float sl = 0.16; float along = (abs(gr.x) > abs(gr.y) ? f.y : f.x);
    float dash = step(0.35, fract(along / sl));
    float th = (1.0 - smoothstep(0.016, 0.016 + aw, sd2)) * dash * (1.0 - smoothstep(0.03, 0.08, aw));
    base = mix(base, vec3(1.0, 0.98, 0.92), th * 0.8 * (1.0 - glass));
  }
} else if (pat == 2) { // ---- stripes: vPat.x = stripe width, vPat.yzw = second colour
  float sw = vPat.x;
  float fx = fract(st.x / (2.0 * sw));
  float w = fwidth(st.x) / (2.0 * sw);
  float m = smoothstep(0.5 - w, 0.5 + w, fx) * (1.0 - smoothstep(1.0 - w, 1.0, fx));
  base = mix(base, vPat.yzw, m);
  float dd = min(fx, abs(fx - 0.5)) * 2.0 * sw; float dd2 = (1.0 - fx) * 2.0 * sw; dd = min(dd, dd2);
  vec2 g = vec2(fract(st.x / sw) < 0.5 ? 1.0 : -1.0, 0.0);
  plushCrease(nT, alb, ao, dd, g, 0.05, 0.6, aw);
} else if (pat == 3 || pat == 13) { // ---- quilting (3) / patchwork fields (13): vPat.x = diamond size
  float q = vPat.x;
  float a = (st.x + st.y) / q, b = (st.x - st.y) / q;
  float ua = fract(a), ub = fract(b);
  float da = min(ua, 1.0 - ua) * q * 0.7071, db = min(ub, 1.0 - ub) * q * 0.7071;
  vec2 ga = vec2(0.7071, 0.7071) * (ua < 0.5 ? 1.0 : -1.0);
  vec2 gb = vec2(0.7071, -0.7071) * (ub < 0.5 ? 1.0 : -1.0);
  float d = min(da, db); vec2 g = da < db ? ga : gb;
  float puff = q * 0.22;
  float t = clamp(d / puff, 0.0, 1.0);
  nT -= g * (1.0 - t) * 0.9 * (1.0 - smoothstep(q * 0.1, q * 0.4, aw));
  ao *= mix(0.65, 1.0, smoothstep(0.0, puff * 0.6, d));
  alb *= mix(0.72, 1.0, smoothstep(0.0, puff * 0.5, d));
  if (pat == 13) {
    float h = pHash(floor(vec2(a, b)));
    vec3 c1 = vec3(0.5, 0.72, 0.36), c2 = vec3(0.72, 0.8, 0.38), c3 = vec3(0.9, 0.8, 0.45), c4 = vec3(0.42, 0.62, 0.4);
    base *= h < 0.3 ? c1 : h < 0.55 ? c2 : h < 0.75 ? c3 : c4;
  }
  float along = da < db ? b : a;
  float th = (1.0 - smoothstep(0.02, 0.02 + aw, d)) * step(0.4, fract(along * q / 0.2)) * (1.0 - smoothstep(0.03, 0.1, aw));
  base = mix(base, vec3(1.0, 0.96, 0.86), th * 0.7);
} else if (pat == 4) { // ---- felt bricks: vPat.xy = brick size, vPat.z = tone variation
  vec2 bs = vPat.xy;
  float row = floor(st.y / bs.y);
  vec2 q = vec2(st.x / bs.x + mod(row, 2.0) * 0.5, st.y / bs.y);
  vec2 ci = floor(q), f = fract(q);
  float h = pHash(ci + 3.7);
  base *= 1.0 + (h - 0.5) * vPat.z;
  float dx = min(f.x, 1.0 - f.x) * bs.x, dy = min(f.y, 1.0 - f.y) * bs.y;
  vec2 g = dx < dy ? vec2(f.x < 0.5 ? 1.0 : -1.0, 0.0) : vec2(0.0, f.y < 0.5 ? 1.0 : -1.0);
  plushCrease(nT, alb, ao, min(dx, dy), g, 0.06, 0.8, aw);
} else if (pat == 5) { // ---- roof shingles (felt scallops): vPat.xy = scallop size, vPat.z = tone variation
  vec2 ss = vPat.xy;
  float row = floor(st.y / ss.y);
  float x = st.x / ss.x + mod(row, 2.0) * 0.5;
  vec2 ci = vec2(floor(x), row);
  vec2 f = vec2(fract(x) - 0.5, fract(st.y / ss.y));
  float h = pHash(ci + 9.1);
  base *= 1.0 + (h - 0.5) * vPat.z;
  // scallop bottom edge: a half circle; distance above it
  float edge = 0.5 - sqrt(max(0.0, 0.25 - f.x * f.x));
  float d = (f.y - edge) * ss.y;
  float sh = smoothstep(0.0, ss.y * 0.45, d);
  alb *= mix(0.62, 1.0, sh);
  ao *= mix(0.55, 1.0, sh);
  nT += vec2(f.x * 0.5, -1.0) * (1.0 - smoothstep(0.0, ss.y * 0.25, d)) * 0.6;
} else if (pat == 6) { // ---- polka dots: vPat.x spacing, vPat.y radius
  vec2 q = st / vPat.x; vec2 f = (fract(q) - 0.5) * vPat.x;
  float d = length(f) - vPat.y;
  float m = 1.0 - smoothstep(-aw, aw, d);
  base = mix(base, vec3(1.0, 0.97, 0.9), m);
  nT += normalize(f + 1e-5) * (1.0 - smoothstep(0.0, 0.03, abs(d))) * 0.5;
} else if (pat == 7) { // ---- car window: inset margins vPat.x (sides), .y (bottom), .z (top), .w corner radius
  vec2 lo = vec2(vPat.x, vPat.y), hi = P - vec2(vPat.x, vPat.z);
  vec2 c = (lo + hi) * 0.5, hs = max((hi - lo) * 0.5, vec2(0.01));
  float sd = sdRR(st - c, hs, min(vPat.w, min(hs.x, hs.y)));
  float g = 1.0 - smoothstep(-aw, aw, sd);
  float glint = smoothstep(0.08, 0.0, abs((st.x - c.x) * 0.6 + (st.y - c.y) - hs.y * 0.2)) * 0.5;
  base = mix(base, vec3(0.6, 0.78, 0.9) + glint, g);
  rough = mix(rough, 0.15, g); sheenK *= 1.0 - g; nT *= 1.0 - g * 0.9;
  float rim = 1.0 - smoothstep(0.0, 0.035, abs(sd));
  vec2 e = vec2(0.01, 0.0);
  vec2 gr = normalize(vec2(sdRR(st - c + e.xy, hs, vPat.w) - sdRR(st - c - e.xy, hs, vPat.w), sdRR(st - c + e.yx, hs, vPat.w) - sdRR(st - c - e.yx, hs, vPat.w)) + 1e-5);
  nT -= gr * rim * 0.6;
  emis += g * uNight * 0.0;
} else if (pat == 8) { // ---- road markings: st = (along, across); vPat = crosswalk at start, at end, centre line type, stop lines
  float L = P.x, W = P.y;
  float a = st.x, c = st.y;
  float mk = 0.0; vec3 mc = vec3(0.97, 0.95, 0.9);
  bool cwS = vPat.x > 0.5 && a < 3.4, cwE = vPat.y > 0.5 && a > L - 3.4;
  float edgeA = aw * 0.5;
  if (cwS || cwE) {
    float aa = cwS ? a : L - a;
    float inA = smoothstep(0.5 - edgeA, 0.5 + edgeA, aa) * (1.0 - smoothstep(3.0 - edgeA, 3.0 + edgeA, aa));
    float sx = fract((c - 0.6) / 1.15);
    float inS = smoothstep(0.0, 0.04, sx) * (1.0 - smoothstep(0.52, 0.56, sx)) * step(0.6, c) * step(c, W - 0.6);
    mk = inA * inS;
  } else {
    if (vPat.z > 1.5) {
      float dd = min(abs(c - W * 0.5 - 0.17), abs(c - W * 0.5 + 0.17));
      mk = 1.0 - smoothstep(0.08 - edgeA, 0.08 + edgeA, dd); mc = vec3(0.99, 0.78, 0.22);
    } else if (vPat.z > 0.5) {
      float dd = abs(c - W * 0.5);
      mk = (1.0 - smoothstep(0.11 - edgeA, 0.11 + edgeA, dd)) * step(0.45, fract(a / 4.2 + 0.1));
    }
    if (vPat.w > 0.5) {
      float s1 = step(3.5, a) * step(a, 4.0) * step(c, W * 0.5 - 0.3) * step(0.5, c);
      float s2 = step(L - 4.0, a) * step(a, L - 3.5) * step(W * 0.5 + 0.3, c) * step(c, W - 0.5);
      mk = max(mk, max(s1, s2));
    }
    float edgeL = min(abs(c - 0.55), abs(c - (W - 0.55)));
    mk = max(mk, 1.0 - smoothstep(0.07 - edgeA, 0.07 + edgeA, edgeL));
  }
  base = mix(base, mc, mk); alb = mix(alb, 0.95 + cav * 0.1, mk); rough = mix(rough, 0.95, mk);
  ao *= mix(1.0, 1.05, mk);
} else if (pat == 9) { // ---- plaza cobbles: felt discs
  vec2 q = st / vPat.x;
  vec2 r = vec2(q.x + mod(floor(q.y), 2.0) * 0.5, q.y);
  vec2 ci = floor(r), f = (fract(r) - 0.5) * vPat.x;
  float h = pHash(ci + 1.3);
  float d = length(f) - vPat.x * 0.44;
  base *= 0.88 + h * 0.24;
  base = mix(base, base * vec3(1.08, 0.94, 0.9), step(0.75, h));
  plushCrease(nT, alb, ao, max(-d, 0.0), -normalize(f + 1e-5), 0.12, 0.9, aw);
  alb *= mix(0.7, 1.0, smoothstep(0.0, 0.05, -d));
} else if (pat == 10) { // ---- shop sign from the atlas: vPat.x = cell index
  vec2 uv = clamp(st / max(P, vec2(0.01)), 0.0, 1.0);
  float cellI = vPat.x;
  vec2 cellUV = vec2(mod(cellI, ${SIGN_COLS}.0), floor(cellI / ${SIGN_COLS}.0));
  vec2 auv = (cellUV + vec2(uv.x, 1.0 - uv.y)) / vec2(${SIGN_COLS}.0, ${SIGN_ROWS}.0);
  auv.y = 1.0 - auv.y;
  vec4 sc = texture(uSignTex, auv);
  base = mix(base, sc.rgb, sc.a);
  alb = mix(alb, 1.0, sc.a * 0.6);
  emis += sc.rgb * sc.a * uNight * 0.6;
} else if (pat == 11) { // ---- checker flag cloth: vPat.x square size
  vec2 q = floor(st / vPat.x);
  float m = mod(q.x + q.y, 2.0);
  base = mix(vec3(0.1), vec3(0.97), m);
} else if (pat == 15) { // ---- traffic-light bulb: vPat = (0 east-west / 1 north-south, 0 red / 1 amber / 2 green, phase offset)
  float ph = mod(uTime + vPat.z, 18.0);
  if (vPat.x > 0.5) ph = mod(ph + 9.0, 18.0);
  float lit = vPat.y < 0.5 ? step(9.0, ph) : vPat.y < 1.5 ? step(7.5, ph) * step(ph, 9.0) : step(ph, 7.5);
  vec3 lc = vPat.y < 0.5 ? vec3(1.0, 0.12, 0.08) : vPat.y < 1.5 ? vec3(1.0, 0.65, 0.05) : vec3(0.15, 1.0, 0.35);
  base = mix(lc * 0.22, lc, lit);
  emis += lc * lit * 2.4;
  rough = 0.25; sheenK = 0.0; nT *= 0.2;
} else if (pat == 16) { // ---- lamp: glows always (vPat.x) and more at night (vPat.y)
  emis += base * (vPat.x + uNight * vPat.y);
  rough = 0.2; sheenK = 0.0; nT *= 0.3;
} else if (pat == 17) { // ---- sewing button: centre vPat.z, holes at +-vPat.x, hole radius vPat.y
  vec2 f = st - vec2(vPat.z);
  float R = vPat.z;
  float d = length(abs(f) - vec2(vPat.x)) - vPat.y;
  float hole = 1.0 - smoothstep(-aw, aw, d);
  float rimD = abs(length(f) - R * 0.8);
  nT += normalize(f + 1e-5) * (1.0 - smoothstep(0.0, R * 0.08, rimD)) * 0.8 * sign(length(f) - R * 0.8);
  float l1 = abs(f.x - f.y) * 0.7071, l2 = abs(f.x + f.y) * 0.7071;
  float thr = (1.0 - smoothstep(vPat.y * 0.35, vPat.y * 0.35 + aw, min(l1, l2))) * step(max(abs(f.x), abs(f.y)), vPat.x);
  base = mix(base, base * 0.18, hole);
  base = mix(base, vec3(1.0, 0.96, 0.88), thr);
  rough = mix(0.3, 0.7, thr);
  sheenK = 0.0;
} else if (pat == 18) { // ---- police lamp: flashes red/blue
  float on = step(0.5, fract(uTime * 2.2 + vPat.x * 0.5));
  vec3 lc = vPat.x > 0.5 ? vec3(0.15, 0.35, 1.0) : vec3(1.0, 0.12, 0.1);
  base = mix(lc * 0.3, lc, on);
  emis += lc * on * 3.0 * vPat.y;
  rough = 0.2; sheenK = 0.0;
} else if (pat == 12) { // ---- clock face that tells the time
  vec2 c = P * 0.5; vec2 f = st - c; float R = min(P.x, P.y) * 0.46;
  float r = length(f);
  float face = 1.0 - smoothstep(R - aw, R + aw, r);
  base = mix(base, vec3(1.0, 0.97, 0.88), face);
  float ang = atan(f.x, f.y);
  float tick = step(abs(fract(ang / 6.28318 * 12.0 + 0.5) - 0.5), 0.05) * step(R * 0.78, r) * step(r, R * 0.92);
  float tm = uTime / 60.0;
  float hm = fract(tm), hh = fract(tm / 12.0);
  float aM = hm * 6.28318, aH = hh * 6.28318;
  vec2 dM = vec2(sin(aM), cos(aM)), dH = vec2(sin(aH), cos(aH));
  float lM = dot(f, dM), lH = dot(f, dH);
  float hand = max(step(abs(f.x * dM.y - f.y * dM.x), 0.07) * step(-0.1, lM) * step(lM, R * 0.8),
                   step(abs(f.x * dH.y - f.y * dH.x), 0.11) * step(-0.1, lH) * step(lH, R * 0.55));
  hand = max(hand, 1.0 - step(0.18, r));
  base = mix(base, vec3(0.15, 0.12, 0.2), max(tick, hand) * face);
  plushCrease(nT, alb, ao, abs(r - R), (r > R ? 1.0 : -1.0) * normalize(f + 1e-5), 0.1, 0.8, aw);
  emis += face * (1.0 - max(tick, hand)) * uNight * vec3(1.0, 0.9, 0.6) * 0.8;
}

// ---- seams (sewn panel edges) and decorative top-stitching
int sm = int(vFab.w + 0.5);
if (sm > 0) {
  float dS = P.x > 0.0 ? min(st.x, P.x - st.x) : 1e4;
  float dT = P.y > 0.0 ? min(st.y, P.y - st.y) : 1e4;
  bool useS = dS < dT;
  float d = min(dS, dT);
  vec2 g = useS ? vec2(st.x < P.x * 0.5 ? 1.0 : -1.0, 0.0) : vec2(0.0, st.y < P.y * 0.5 ? 1.0 : -1.0);
  float pmin = min(P.x > 0.0 ? P.x : 1e4, P.y > 0.0 ? P.y : 1e4);
  float sc = clamp(pmin / 5.0, 0.35, 1.8);
  if (sm != 3) plushCrease(nT, alb, ao, d, g, 0.1 * sc, 0.9, aw);
  if (sm >= 2) {
    float inset = 0.17 * sc, tw = 0.026 * sc, sl = 0.24 * sc;
    float along = useS ? st.y : st.x;
    float across = abs(d - inset);
    float fa = fract(along / sl);
    float dash = smoothstep(0.05, 0.12, fa) * (1.0 - smoothstep(0.6, 0.67, fa));
    float th = 1.0 - smoothstep(tw * 0.7, tw * 1.3 + aw * 0.5, across);
    float vis = 1.0 - smoothstep(sl * 0.12, sl * 0.45, aw);
    float stitch = th * dash * vis;
    nT += g * sign(d - inset) * stitch * 0.7 * clamp(across / tw, 0.0, 1.0);
    vec3 thread = sm == 3 ? vec3(0.2, 0.16, 0.14) : mix(vec3(1.0, 0.95, 0.85), base, 0.15);
    base = mix(base, thread, stitch * 0.92);
    alb = mix(alb, 1.0, stitch);
    rough = mix(rough, 0.75, stitch);
    ao = mix(ao, 1.0, stitch);
  }
}

diffuseColor.rgb = base * alb;
vec3 plushNT = normalize(vec3(nT, 1.0));
float plushRough = clamp(rough, 0.05, 1.0);
vec3 plushSheen = sheenK * mix(diffuseColor.rgb, vec3(1.0), 0.3);
float plushSheenR = uFabSheenR[fl];
vec3 plushEmis = emis;
float plushAO = ao;
`;

const FRAG_NORMAL = /* glsl */`
#include <normal_fragment_maps>
normal = normalize(plushTBN(normal, -vViewPosition, vST) * plushNT);
`;

export function createPlushMaterial(opts = {}) {
  const mat = new THREE.MeshPhysicalMaterial({
    vertexColors: true, roughness: 1, metalness: 0, sheen: 1, sheenRoughness: 0.5, sheenColor: new THREE.Color(1, 1, 1),
    envMapIntensity: opts.envMapIntensity ?? 1
  });
  if (opts.tint) mat.defines = { PLUSH_TINT: '' };
  if (opts.side) mat.side = opts.side;
  mat.customProgramCacheKey = () => 'plush' + (opts.tint ? 't' : '');
  mat.onBeforeCompile = (sh) => {
    Object.assign(sh.uniforms, PLUSH_UNIFORMS);
    sh.vertexShader = sh.vertexShader
      .replace('#include <common>', '#include <common>\n' + VERT_DECL)
      .replace('#include <color_vertex>', VERT_COLOR)
      .replace('#include <worldpos_vertex>', VERT_WPOS);
    sh.fragmentShader = sh.fragmentShader
      .replace('#include <common>', '#include <common>\n' + FRAG_DECL)
      .replace('#include <shadowmap_pars_fragment>', SHADOW_PARS)
      .replace('#include <color_fragment>', '#include <color_fragment>\n' + FRAG_MAIN)
      .replace('#include <roughnessmap_fragment>', 'float roughnessFactor = plushRough;')
      .replace('#include <normal_fragment_maps>', FRAG_NORMAL)
      .replace('#include <emissivemap_fragment>', '#include <emissivemap_fragment>\ntotalEmissiveRadiance += plushEmis;')
      .replace('#include <lights_physical_fragment>', '#include <lights_physical_fragment>\n#ifdef USE_SHEEN\nmaterial.sheenColor = plushSheen;\nmaterial.sheenRoughness = clamp(plushSheenR, 0.07, 1.0);\n#endif')
      .replace('#include <aomap_fragment>', '#include <aomap_fragment>\nreflectedLight.indirectDiffuse *= plushAO;\nreflectedLight.indirectSpecular *= plushAO;\nreflectedLight.directDiffuse *= mix(1.0, plushAO, 0.5);');
  };
  return mat;
}
