// The garage's bank and upgrades. Every point scored in any mode goes into the bank, plus payouts for race
// finishes and beating the clock. Each car buys five levels of Engine (top speed: every car reaches 180 mph at
// the top level, so none keeps an edge), Acceleration, Handling and Special (its ability).
import { CARS, TOP_MAX, MPH, PLAYER_CARS, ABILITIES } from './vehicles.js';
import { store } from './util.js';

export const UPGRADES = [
  { id: 'engine', name: 'Engine', what: 'Top speed' },
  { id: 'accel', name: 'Acceleration', what: 'Pickup' },
  { id: 'handling', name: 'Handling', what: 'Grip and steering' },
  { id: 'special', name: 'Special', what: 'Stronger, refills faster' }
];
export const MAX_LVL = 5;
const COST = [400, 900, 1600, 2600, 4000]; // the price of levels 1 to 5

export const bank = () => Math.max(0, Math.round(store.get('bank', 0)) || 0);
export function earn(n) { if (n > 0) store.set('bank', bank() + Math.round(n)); }

export function levels(type) {
  const all = store.get('upg', {}) || {}, L = all[type] || {};
  const out = {};
  for (const u of UPGRADES) out[u.id] = Math.max(0, Math.min(MAX_LVL, L[u.id] | 0));
  return out;
}
export const price = (lvl) => (lvl < MAX_LVL ? COST[lvl] : null);

// Spend points on the next level of one upgrade. Returns false when maxed or short of points.
export function buy(type, id) {
  const L = levels(type), cost = price(L[id]);
  if (cost == null || bank() < cost) return false;
  store.set('bank', bank() - cost);
  const all = store.get('upg', {}) || {};
  all[type] = { ...L, [id]: L[id] + 1 };
  store.set('upg', all);
  return true;
}

// The stats a car drives with at the given upgrade levels (its own by default).
export function tunedSpec(type, L = levels(type)) {
  const s = CARS[type], t = { ...s };
  t.top = s.top + (TOP_MAX - s.top) * (L.engine / MAX_LVL);
  t.accel = s.accel * (1 + 0.12 * L.accel);
  t.grip = s.grip * (1 + 0.08 * L.handling);
  t.steer = s.steer * (1 + 0.04 * L.handling);
  t.abilityLvl = L.special;
  return t;
}

// Rivals race with the same Engine, Acceleration and Handling levels as your car, so races stay close.
export function rivalLevels(playerType) { const L = levels(playerType); return { ...L, special: 0 }; }

// What the next level of an upgrade changes, for the garage ("128 → 138 mph").
export function describe(type, id, L = levels(type)) {
  const now = tunedSpec(type, L), next = L[id] < MAX_LVL ? tunedSpec(type, { ...L, [id]: L[id] + 1 }) : null;
  const mph = (s) => `${Math.round(s.top * MPH)} mph`;
  const pct = (a, b) => `+${Math.round((a / b - 1) * 100)}%`;
  const s0 = CARS[type];
  switch (id) {
    case 'engine': return next ? `${mph(now)} → ${mph(next)}` : mph(now);
    case 'accel': return next ? `${pct(now.accel, s0.accel)} → ${pct(next.accel, s0.accel)}` : pct(now.accel, s0.accel);
    case 'handling': return next ? `${pct(now.grip, s0.grip)} → ${pct(next.grip, s0.grip)}` : pct(now.grip, s0.grip);
    default: { // each Special level: 10% stronger (higher, longer or wider) and 8% quicker to refill
      const cool = ABILITIES[s0.ability].cool, refill = (l) => `${+(cool * (1 - 0.08 * l)).toFixed(1)}s`;
      return next ? `+${10 * L[id]}% → +${10 * (L[id] + 1)}%, refill ${refill(L[id])} → ${refill(L[id] + 1)}` : `+${10 * L[id]}%, refill ${refill(L[id])}`;
    }
  }
}

// Race and clock payouts. Longer courses pay more; a first ever win pays a bonus.
export function payout(kind, courseIdx, place, ok) {
  const f = [1, 1.4, 2, 2.6, 3.2][courseIdx] || 1;
  if (kind === 'race') return ok ? Math.round([1500, 900, 600, 300][place - 1] * f) : 0;
  return ok ? Math.round(1200 * f) : Math.round(150 * f);
}

export const fmtPts = (n) => Math.round(n).toLocaleString('en-US');
export { PLAYER_CARS };
