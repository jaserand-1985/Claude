// Stages the web game for one of the two Android apps, for the Android workflow: copies www to build/<app>, sets its
// theme.js, and leaves out what only the other game uses, so neither APK carries the other's models.
//   node tools/utils/stage_app.js dead     Dead Tide: everything but Silly Tide's kids and critters
//   node tools/utils/stage_app.js kids     Silly Tide: its kids and critters, and no zombies, sound recordings, factory or dead woods
// A model is its <name>.json, its <name>.bin (and .1.bin, .2.bin ... parts), the textures its json names, and any <name>-gibs.json.
const fs = require('fs'), path = require('path');
const app = process.argv[2], ROOT = path.resolve(__dirname, '../..'), WWW = path.join(ROOT, 'www'), OUT = path.join(ROOT, 'build', app || '');
if (app !== 'dead' && app !== 'kids') { console.error('usage: node tools/utils/stage_app.js dead|kids'); process.exit(1); }
const M = path.join(WWW, 'models'), read = f => JSON.parse(fs.readFileSync(path.join(M, f), 'utf8'));
const names = (...lists) => new Set(lists.flatMap(l => [].concat(l || [])));
const troops = read('troops.json'), zombies = read('zombies.json'), kids = read('kids.json'), critters = read('critters.json');
const DEAD = names(troops.squad, troops.hero, 'soldier', 'zombie', zombies.walker, zombies.brute, zombies.boss, zombies.bosses);
const KIDS = names(kids.squad, kids.hero, critters.walker, critters.brute, critters.boss, critters.bosses);
const files = set => { // every file in www/models that belongs to these models
  const out = new Set(), all = fs.readdirSync(M);
  for (const n of set) {
    for (const f of all) if (f === n + '.json' || f === n + '-gibs.json' || f === n + '.bin' || /^\d+\.bin$/.test(f.slice(n.length + 1)) && f.startsWith(n + '.')) out.add(f);
    try { const j = read(n + '.json'); for (const k of ['tex', 'ntex']) if (j[k]) out.add(j[k]); } catch (e) {}
  }
  return out;
};
const deadOnly = files(DEAD), kidsOnly = files(KIDS);
for (const f of kidsOnly) if (deadOnly.has(f)) { console.error('a model file both games use:', f); process.exit(1); }
const drop = new Set(app === 'dead' ? [...kidsOnly, 'kids.json', 'critters.json'].map(f => 'models/' + f) : [...fs.readdirSync(M)].filter(f => !kidsOnly.has(f) && !/LICENSE|^kids\.json$|^critters\.json$/.test(f)).map(f => 'models/' + f));
if (app === 'kids') { // Silly Tide makes its own sounds and has no factory district or dead woods
  for (const f of fs.readdirSync(path.join(WWW, 'audio'))) if (f.endsWith('.ogg')) drop.add('audio/' + f);
  for (const f of fs.readdirSync(path.join(WWW, 'scenery'))) if (/^(factory|container_|TwistedTree)/.test(f)) drop.add('scenery/' + f);
  for (const f of fs.readdirSync(path.join(WWW, 'scenery/tex'))) if (/^factory_|^Bark_TwistedTree/.test(f)) drop.add('scenery/tex/' + f); // Bush_Common wears the twisted tree's leaves
  for (const f of fs.readdirSync(path.join(WWW, 'tex'))) if (/^deadgrass-/.test(f)) drop.add('tex/' + f);
}
fs.rmSync(OUT, { recursive: true, force: true });
let bytes = 0, dropped = 0;
fs.cpSync(WWW, OUT, { recursive: true, filter: src => { const rel = path.relative(WWW, src).split(path.sep).join('/');
  if (drop.has(rel)) { dropped += fs.statSync(src).size; return false; } if (fs.statSync(src).isFile()) bytes += fs.statSync(src).size; return true; } });
fs.writeFileSync(path.join(OUT, 'theme.js'), `// Written by tools/utils/stage_app.js for the ${app === 'kids' ? 'Silly Tide' : 'Dead Tide'} app.\nwindow.GAME_THEME = '${app}';\n`);
console.log(`build/${app}: ${(bytes / 1e6).toFixed(1)} MB, left out ${drop.size} files (${(dropped / 1e6).toFixed(1)} MB)`);
