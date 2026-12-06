// The asset registry (docs: wacky-town-graphics/04-asset-list.md): every reusable thing the game builds, with
// its ID, kind, levels of detail, vertex budget for each level and how it casts shadows. The asset viewer
// (dev/assets.html) builds every entry at every level and checks it against its budget.
//
// For now each entry calls the builder where the game makes the asset today (vehicles.js, peds.js, props.js,
// plushchunks.js, modes.js); the builders move in here as each asset is upgraded. The town's buildings and
// ground are still sewn by the town layout (town.js) and are counted as town chunks instead.
//
// An entry's build() returns the parts it is drawn with: { geo, m (placement, optional), c (instance colour,
// optional) }. Instanced pieces such as trees are several models placed together.
import * as THREE from 'three';
import { PlushBuilder } from './plushgeo.js';
import { buildCarGeometry, wheelGeometry } from './vehicles.js';
import { SPECIES } from './peds.js';
import { PROP_TYPES, FX_MODELS } from './props.js';
import { buildModels, Pieces, CURB } from './plushchunks.js';
import { buildGate, buildBalloon, buildArrow, buildButton } from './modes.js';

const one = (geo) => [{ geo }];
const sewn = (fn) => { const b = new PlushBuilder(); fn(b); return one(b.build(true)); };
// a far-detail builder like a town chunk's LOD1 (plushgeo.js FAR rules)
const farBuilder = () => { const b = new PlushBuilder(); b.lean = true; b.far = true; b.groundY = CURB; return b; };
let _models = null;
const models = () => (_models = _models || buildModels());
// instanced pieces at LOD0, and their far-detail copy sewn into a chunk at LOD1
function pieces(add) {
  const list = [], far = farBuilder();
  add(list, far);
  const M = models();
  return { near: list.map((p) => ({ geo: M[p.model], m: new THREE.Matrix4().fromArray(p.m), c: p.c })), far: one(far.build(true)) };
}
const pom = () => pieces((list, far) => Pieces.pom(list, far, 0, 0, 3.9, '#6cc25e', 2.4, [0.8, 0.5], [[1.9, 5.6, 0.9, '#e84a5f'], [-1.6, 6.4, 1.2, '#e84a5f'], [0.4, 5.2, -2.1, '#e84a5f'], [-0.9, 7.2, -1.4, '#e84a5f']]));
const pine = () => pieces((list, far) => Pieces.pine(list, far, 0, 0, '#3f8f5a', [0.4, 2.1, 4.4]));
const signal = () => pieces((list, far) => Pieces.signal(list, far, 0, 0, 0));

// 04-asset-list.md budgets for today's street props
const PROP_BUDGET = { lamp: 300, hydrant: 220, mailbox: 180, bin: 200, news: 140, bench: 260, fence: 120, rail: 120, planter: 180, flower: 180, cone: 90 };
const car = (model, opts) => () => one(buildCarGeometry(model, '#ffffff', { tint: true, ...opts }).geo);
const lod = (build, maxDist = Infinity) => ({ maxDist, build });

// budget: vertices per level from 04-asset-list.md (the target once the asset is upgraded); entries it doesn't
// budget get today's count. TODAY (below) freezes what each asset uses now, so the viewer can tell a known
// overrun that waits for its upgrade (amber) from a new one (red). kind: merged (sewn into town chunks),
// instanced, actor or fx; shadow: near, blob or none.
export const REGISTRY = [
  { id: 'car.jumper', kind: 'actor', what: 'Puddle Jumper body (wheels: car.wheel)', budget: [4800], shadow: 'near', lods: [lod(car('jumper', { wheels: false }))] },
  { id: 'car.zippy', kind: 'actor', what: 'Zippity body', budget: [4800], shadow: 'near', lods: [lod(car('zippy', { wheels: false }))] },
  { id: 'car.sundae', kind: 'actor', what: 'Sundae Supreme body', budget: [5600], shadow: 'near', lods: [lod(car('sundae', { wheels: false }))] },
  { id: 'car.hotdog', kind: 'actor', what: 'Hot Dogger body', budget: [4600], shadow: 'near', lods: [lod(car('hotdog', { wheels: false }))] },
  { id: 'car.fuzz', kind: 'actor', what: 'Fuzz Cruiser body', budget: [2800, 1200], shadow: 'near', lods: [lod(car('police', { wheels: false }))] },
  { id: 'car.sedan', kind: 'instanced', what: 'Traffic sedan, wheels sewn on (separate in M3)', budget: [2600, 900], shadow: 'near', lods: [lod(car('sedan', { wheels: true }))] },
  { id: 'car.taxi', kind: 'instanced', what: 'Taxi, wheels sewn on', budget: [2600, 900], shadow: 'near', lods: [lod(car('sedan', { wheels: true, taxi: true }))] },
  { id: 'car.van', kind: 'instanced', what: 'Delivery van, wheels sewn on', budget: [2600, 900], shadow: 'near', lods: [lod(car('van', { wheels: true }))] },
  { id: 'car.bus', kind: 'instanced', what: 'Town bus, wheels sewn on', budget: [2600, 900], shadow: 'near', lods: [lod(car('bus', { wheels: true }))] },
  { id: 'car.wheel', kind: 'actor', what: 'Wheel of the player, rival and Fuzz cars (4 each)', budget: [300], shadow: 'near', lods: [lod(() => one(wheelGeometry()))] },
  ...SPECIES.map((S) => ({ id: 'ped.' + S.name, kind: 'instanced', what: `Townsperson: ${S.name}`, budget: [1400, 350], shadow: 'near', lods: [lod(() => sewn((b) => S.build(b)))] })),
  { id: 'nat.tree.pom', kind: 'instanced', what: 'Pompom tree: trunk, canopy, top ball, 4 apples (LOD1 sewn into chunks)', budget: [900, 180], shadow: 'near', lods: [lod(() => pom().near, 160), lod(() => pom().far)] },
  { id: 'nat.tree.pine', kind: 'instanced', what: 'Pine: trunk and ball, 3 knit layers (LOD1 sewn into chunks)', budget: [700, 140], shadow: 'near', lods: [lod(() => pine().near, 160), lod(() => pine().far)] },
  { id: 'prop.signal', kind: 'instanced', what: 'Traffic light (LOD1 sewn into chunks)', budget: [700], shadow: 'near', lods: [lod(() => signal().near, 160), lod(() => signal().far)] },
  ...Object.keys(PROP_TYPES).map((k) => ({ id: 'prop.' + k, kind: 'instanced', what: `Street prop: ${k}`, budget: PROP_BUDGET[k] ? [PROP_BUDGET[k]] : null, shadow: 'near', lods: [lod(() => sewn((b) => PROP_TYPES[k].build(b)))] })),
  ...Object.keys(FX_MODELS).map((k) => ({ id: 'fx.' + k, kind: 'fx', what: `Particle: ${k}`, budget: null, shadow: k === 'puff' ? 'near' : 'none', lods: [lod(() => sewn((b) => FX_MODELS[k](b)))] })),
  { id: 'mark.gate', kind: 'actor', what: 'Race checkpoint gate', budget: null, shadow: 'near', lods: [lod(() => one(buildGate('Button Bakery', false)))] },
  { id: 'mark.finish', kind: 'actor', what: 'Race finish gate', budget: null, shadow: 'near', lods: [lod(() => one(buildGate('Button Bakery', true)))] },
  { id: 'mark.balloon', kind: 'actor', what: 'Checkpoint balloon', budget: null, shadow: 'none', lods: [lod(() => one(buildBalloon()))] },
  { id: 'mark.arrow', kind: 'actor', what: 'Direction arrow', budget: null, shadow: 'none', lods: [lod(() => one(buildArrow()))] },
  { id: 'mark.button', kind: 'actor', what: 'Golden button pickup', budget: null, shadow: 'none', lods: [lod(() => one(buildButton()))] }
];

// What each asset used when the registry started (milestone 1), level by level.
export const TODAY = {
  'car.jumper': [2395], 'car.zippy': [2565], 'car.sundae': [2942], 'car.hotdog': [3201], 'car.fuzz': [2675],
  'car.sedan': [2801], 'car.taxi': [2981], 'car.van': [2816], 'car.bus': [2660], 'car.wheel': [122],
  'ped.bear': [895], 'ped.bunny': [943], 'ped.cat': [847], 'ped.frog': [974], 'ped.pig': [814],
  'nat.tree.pom': [327, 83], 'nat.tree.pine': [307, 91], 'prop.signal': [589, 87],
  'prop.lamp': [289], 'prop.hydrant': [180], 'prop.mailbox': [282], 'prop.bin': [133], 'prop.news': [180],
  'prop.bench': [436], 'prop.fence': [392], 'prop.rail': [220], 'prop.planter': [267], 'prop.flower': [306],
  'prop.cone': [110], 'fx.puff': [63], 'fx.chip': [80], 'fx.star': [24], 'mark.gate': [1057],
  'mark.finish': [1273], 'mark.balloon': [446], 'mark.arrow': [240], 'mark.button': [170]
};
for (const e of REGISTRY) if (!e.budget) e.budget = TODAY[e.id] || null;

// green: within budget; amber: over the budget but no bigger than in milestone 1 (it slims down when it is
// upgraded); red: bigger than in milestone 1 and over budget
export function verdict(id, k, count) {
  const e = asset(id), b = e.budget && e.budget[k], t = TODAY[id] && TODAY[id][k];
  if (b == null || count <= b) return 'green';
  return t != null && count <= t ? 'amber' : 'red';
}

export const asset = (id) => REGISTRY.find((e) => e.id === id);
export const vertexCount = (parts) => parts.reduce((a, p) => a + p.geo.attributes.position.count, 0);
