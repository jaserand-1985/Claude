// Phone-size screenshots of LAST STAND moments. Serve www first: (cd www && python3 -m http.server 8790)
// node tools/playtest/stand-shot.js outDir [scenes] [dpr]    scenes: comma list of start:S, tide:S, column:S, hero:S, champ:S, boss:S (optional :map)
const { chromium } = require('playwright');
const [, , OUT = '/tmp/standshot', SCENES = 'start:1,tide:1,column:1,hero:1,champ:1', DPR = '1'] = process.argv;
require('fs').mkdirSync(OUT, { recursive: true });
(async () => {
  const browser = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
  const ctx = await browser.newContext({ viewport: { width: 412, height: 870 }, deviceScaleFactor: +DPR, hasTouch: true, isMobile: true });
  const page = await ctx.newPage(); const errs = [];
  page.on('pageerror', e => { errs.push(e.message); console.log('pageerror', e.message); });
  page.on('console', m => { if (m.type() === 'error') { errs.push(m.text()); console.log('console', m.text()); } });
  const q = new URLSearchParams(); if (process.env.Q) q.set('gfx', process.env.Q); if (process.env.THEME) q.set('theme', process.env.THEME); // THEME=kids: Silly Tide
  await page.goto('http://localhost:' + (process.env.PORT || 8790) + '/index.html' + (q.size ? '?' + q : ''));
  await page.waitForFunction(() => window.__dt && !document.getElementById('playBtn').disabled, null, { timeout: 180000 });
  await page.evaluate(() => { localStorage.setItem('deadtide2.gfxChosen', 'true'); localStorage.setItem('sillytide1.gfxChosen', 'true'); });
  for (const sc of SCENES.split(',')) {
    const [kind, Ss, map] = sc.split(':'); const S = +Ss || 1;
    const info = await page.evaluate(async ([kind, S, map]) => {
      window.__freeze = true; const D = window.__dt; D.save.mode = 'stand'; D.save.stand = S; D.save.up.men = 6; D.save.map = map || 'auto'; await D.start(); const G = D.G;
      const step = (n, tx) => { for (let i = 0; i < n; i++) { if (tx !== undefined) G.tx = tx; D.step(1 / 30); D.sync(1 / 30); D.tick && 0; } };
      const arm = G.cols.find(c => c.kind === 'armory'), sup = G.cols.find(c => c.kind === 'supply');
      if (kind === 'start') step(20, 0);
      else if (kind === 'tide') { let t = 0; while (t < 60 && !(G.tide.k >= 1 && G.tide.alive > 70)) { step(1, 0); t += 1 / 30; } step(20, 0); }
      else if (kind === 'column') { step(60, 0); let t = 0; while (t < 8) { step(1, sup.x); t += 1 / 30; } }
      else if (kind === 'hero') { for (let i = 0; i < 6; i++) { const b = arm.blocks.find(b => !b.dead); if (!b || b.type === 'hero') break; D.crateBreak(b); step(12, arm.x); } step(30, arm.x); }
      else if (kind === 'champ') { G.champ = { state: 'jump', t: 0, x: arm.x, y: 1.25, z: G.sz - 9, x0: arm.x, y0: 1.25, z0: G.sz - 9, side: arm.x > 0 ? 1 : -1, hp: 6, cd: 0, flash: 0 }; let t = 0; while (t < 30 && !(G.tide.k >= 1 && G.tide.alive > 50)) { step(1, 0); t += 1 / 30; } step(15, 0); }
      else if (kind === 'boss') { G.tide.surges.forEach(s => { s.n = 0; s.brutes = 0; }); let t = 0; while (t < 40 && !(G.boss && G.boss.z > G.sz - G.R - 12)) { step(1, 0); t += 1 / 30; } step(20, 0); }
      D.sync(0); D.tick(0, false);
      document.querySelectorAll('.ft').forEach(e => e.hidden = true);
      D.render();
      return { kind, S, n: G.soldiers.length, z: G.zombies.length, alive: G.tide.alive, left: G.tide.total - G.tide.spawned + G.tide.alive, weapon: G.weapon, champ: G.champ && G.champ.state, phase: G.phase, fronts: G.cols.map(c => c.blocks[0] && c.blocks[0].type + ':' + Math.ceil(c.blocks[0].hp)) };
    }, [kind, S, map]);
    const f = `${OUT}/${kind}${S}${map ? '-' + map : ''}.png`;
    await page.screenshot({ path: f, timeout: 180000 }); console.log(f, JSON.stringify(info)); // software rendering at 2x can take a while
  }
  console.log('errors', errs.length); await browser.close();
})();
