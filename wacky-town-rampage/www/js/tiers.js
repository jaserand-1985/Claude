// Graphics levels (High, Medium, Low) and how Auto picks one for this phone or computer: from the GPU's
// name, with the device's memory as a tie-break. Today's "high" is High and today's "low" is Low; Medium
// sits between them (no post-processing, sharper than Low) and is where most phones should land.
import { store } from './util.js';

// dpr: the pixel ratio range the resolution controller moves in; start: where it begins.
// antialias is the canvas's MSAA flag: it is fixed when the WebGL context is created, so a level picked
// later in Settings keeps the flag of the level the game started with until the next start.
export const TIERS = {
  high: { name: 'High', dpr: [1.3, 2.0], start: 1.6, lod0: 160, propR: 160, smallPropShadows: true, antialias: false, composer: true, shadow: 2048, shadowSpan: 75, soft: true, far: 1100, fog: [150, 640], parkFog: [230, 980], peds: 60, traffic: 34 },
  medium: { name: 'Medium', dpr: [1.0, 1.5], start: 1.5, lod0: 130, propR: 130, smallPropShadows: true, antialias: true, composer: false, shadow: 1024, shadowSpan: 55, soft: false, far: 900, fog: [130, 540], parkFog: [200, 760], peds: 48, traffic: 28 },
  low: { name: 'Low', dpr: [0.75, 1.0], start: 1.0, lod0: 100, propR: 80, smallPropShadows: false, antialias: true, composer: false, shadow: 1024, shadowSpan: 55, soft: false, far: 700, fog: [110, 430], peds: 36, traffic: 22 }
};
export const TIER_ORDER = ['low', 'medium', 'high'];
export const tierBelow = (t) => TIER_ORDER[Math.max(0, TIER_ORDER.indexOf(t) - 1)];

// The GPU's name, from a throwaway context (the game's own context needs the level first, for its
// antialias flag). Phones answer with names like "Adreno (TM) 830" or "Mali-G715"; Chrome on computers
// answers "ANGLE (AMD, AMD Radeon RX 6600 Direct3D11 ...)". Empty when the browser hides it.
let gpuCache = null;
export function gpuName() {
  if (gpuCache != null) return gpuCache;
  gpuCache = '';
  try {
    const c = document.createElement('canvas');
    const gl = c.getContext('webgl2') || c.getContext('webgl');
    if (gl) {
      const ext = gl.getExtension('WEBGL_debug_renderer_info');
      gpuCache = String((ext && gl.getParameter(ext.UNMASKED_RENDERER_WEBGL)) || gl.getParameter(gl.RENDERER) || '');
      const lose = gl.getExtension('WEBGL_lose_context');
      if (lose) lose.loseContext();
    }
  } catch (e) { /* no WebGL here: the game will say so when it starts */ }
  return gpuCache;
}

export const isMobile = () => /Android|iPhone|iPad|iPod/i.test(navigator.userAgent) || (navigator.maxTouchPoints > 1 && /Macintosh/.test(navigator.userAgent));

// The level for a GPU name. mem: GB from navigator.deviceMemory (0 when unknown; Chrome caps it at 8).
export function tierForGpu(name, mem, mobile) {
  const n = String(name || '');
  let m;
  if (/swiftshader|llvmpipe|softpipe|software|basic render/i.test(n)) return 'low';
  if ((m = /adreno\D*(\d{3})/i.exec(n))) {
    const v = +m[1];
    if (v >= 820) return 'high';     // 825, 830, 840: Snapdragon 8s Gen 4, 8 Elite and later
    if (v >= 800) return 'medium';   // 810: Snapdragon 7s Gen 3 and 7s Gen 4
    if (v >= 725) return 'high';     // 725 to 750: Snapdragon 7+ Gen 2 and 8 Gen 1 to 8 Gen 3
    if (v >= 640) return 'medium';   // 640 to 722: Snapdragon 855 to 888, 7 Gen 1 to 7 Gen 4
    return 'low';                    // 5xx and 600 to 630
  }
  if (/immortalis/i.test(n)) return 'high';
  if (/mali\W*g1\W*(ultra|premium)/i.test(n)) return mem >= 8 ? 'high' : 'medium';
  if (/mali\W*g1\b/i.test(n)) return 'medium';
  if ((m = /mali\W*g(\d{2,3})/i.exec(n))) {
    const v = +m[1];
    if (v >= 700) return mem >= 8 ? 'high' : 'medium';   // G710, G715, G720, G725, G925
    if (v >= 600) return 'medium';                       // G610, G615, G620, G625
    if (v >= 100) return 'low';                          // G310
    return v >= 76 || v === 68 ? 'medium' : 'low';      // G68, G76, G77, G78; G31 to G57, G71, G72
  }
  if (/mali/i.test(n)) return 'low';
  if ((m = /xclipse\D*(\d{3})/i.exec(n))) return +m[1] >= 900 ? 'high' : 'medium';
  if (/powervr|imagination|\bimg\b/i.test(n)) return /dxt|d-series/i.test(n) ? 'medium' : 'low';
  if (/apple m\d/i.test(n)) return 'high';
  if (/apple/i.test(n)) return 'medium';
  if (/geforce\W*(mx|\d{3}m)/i.test(n)) return 'medium';
  if (/nvidia|geforce|quadro|rtx/i.test(n)) return 'high';
  if (/radeon|vega|amd/i.test(n)) return /\brx\s*\d{3,4}|\bpro\b|\br9\b|\bvii\b/i.test(n) ? 'high' : 'medium'; // RX 6600; built-in Radeon and RX Vega graphics
  if (/\barc\b.*\b[ab]\d{3}\b/i.test(n)) return 'high'; // Arc A770, B580; Core Ultra's built-in Arc stays Medium
  if (/intel/i.test(n)) return 'medium';
  if (mem) return mem >= 6 ? 'medium' : 'low';
  return mobile ? 'low' : 'medium';
}

// Auto: the GPU's level, or lower if an earlier session of this build on this GPU had to step down.
export function autoTier(build) {
  const gpu = gpuName();
  let t = tierForGpu(gpu, navigator.deviceMemory || 0, isMobile());
  const down = store.get('autoDown', null);
  if (down && down.gpu === gpu && down.build === build && TIER_ORDER.indexOf(down.tier) >= 0 && TIER_ORDER.indexOf(down.tier) < TIER_ORDER.indexOf(t)) t = down.tier;
  return t;
}
