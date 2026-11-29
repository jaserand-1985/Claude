// Boss fights only: each level starts just before its boss with a squad of SQUAD kids or soldiers (default 140) carrying
// WEAPON (default rocket, the balloons in Silly Tide), and the autopilot shooting (first person unless FPS=0). Reports how
// long each boss took and what it cost. Serve www first:  (cd www && python3 -m http.server 8790)
// Then:  THEME=kids LEVELS=1,10,20 node tools/playtest/bossfight.js [outFile]
const { chromium } = require('playwright');
const fs = require('fs');
const OUT = process.argv[2];
(async () => {
  const browser = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--autoplay-policy=no-user-gesture-required'] });
  const page = await browser.newPage({ viewport: { width: 420, height: 860 } });
  if (process.env.FPS === '0') await page.addInitScript(() => { for (const k of ['deadtide2.fps', 'sillytide1.fps']) localStorage.setItem(k, 'false'); });
  if (process.env.DIFF) await page.addInitScript(d => localStorage.setItem('sillytide1.diff', d), process.env.DIFF); // 0 easy .. 3 super hard
  const errors = [];
  page.on('pageerror', e => errors.push('pageerror: ' + e.message));
  page.on('console', m => { if (m.type() === 'error') errors.push(m.text()); });
  const q = new URLSearchParams(); if (process.env.THEME) q.set('theme', process.env.THEME);
  await page.goto('http://localhost:' + (process.env.PORT || 8790) + '/index.html' + (q.size ? '?' + q : ''));
  await page.waitForFunction(() => window.__dt && !document.getElementById('playBtn').disabled, null, { timeout: 120000 });
  if (process.env.GFX !== 'keep') await page.evaluate(() => window.__dt.setQuality('low')); // quicker in a software renderer
  const levels = (process.env.LEVELS || '1,5,10').split(',').map(Number), report = [];
  for (const L of levels) {
    const r = await page.evaluate(async ([L, N, W, MAP]) => {
      const D = window.__dt; D.save.level = L; D.save.mode = 'run'; D.save.map = MAP; // one map for every level: no rebuilding the scenery between fights
      const u = Math.floor((L - 1) * 1.2); D.save.up = { dmg: Math.ceil(u * .4), rate: Math.floor(u * .35), men: Math.floor(u * .25), coin: 0 }; D.save.weapon = 'rifle';
      await D.start();
      const g = D.G; D.squad(N); g.sz = -g.len + 74; g.zombies.length = 0; g.hordes.forEach(h => h.spawned = true); g.gates.forEach(q => { q.passed = true; q.grp.visible = false; });
      if (W === 'rocket') { g.weapon = 'rocket'; g.baseWeapon = 'rifle'; g.pw.w_rocket = 20; } else g.weapon = W;
      const dt = 1 / 30, out = { L }; let steps = 0, quakes = 0, lastQ = 0;
      while (D.state === 'play' && steps < 30 * 150) {
        g.tx = 0;
        if (g.fps && g.fps.on && g.boss && !g.boss.dying) { // a so-so player: the body, sometimes the head
          const b = g.boss, p = (steps % 90 < 30 ? D.headAt(b) : D.torsoAt(b)) || { x: b.x, y: 3, z: b.z }, e = { x: g.sx, y: 1.55, z: g.sz - g.R - .45 }, dz = Math.max(1, e.z - p.z);
          g._wob = (g._wob || 0) + dt; const F = g.fps, k = .12;
          F.yaw += (Math.atan2(p.x - e.x, dz) + Math.sin(g._wob * 2.3) * .07 - F.yaw) * k; F.pitch += (Math.atan2(p.y - e.y, Math.hypot(dz, p.x - e.x)) + Math.sin(g._wob * 1.7) * .06 - F.pitch) * k;
        }
        D.step(dt); steps++;
        if (steps % 3 === 0) D.sync(dt * 3); // the render pass runs the footfalls
        if ((g.quake || 0) > lastQ + .2) quakes++; lastQ = g.quake || 0;
        if (g.phase === 'boss' && !out.bossT) { out.bossT = +(steps * dt).toFixed(1); out.squad = g.soldiers.length; out.boss = document.getElementById('bossName').textContent; out.s = +g.boss.s.toFixed(1); out.spd = +g.boss.spd.toFixed(2); out.hp0 = Math.round(g.boss.maxHp); }
        if (out.bossT && g.boss && !out.reached && g.boss.attack) out.reached = +(steps * dt - out.bossT).toFixed(1);
        if (out.bossT && g.boss && g.boss.dying && out.dur === undefined) { out.dur = +(steps * dt - out.bossT).toFixed(1); out.lost = out.squad - g.soldiers.length; out.hp = Math.round(g.boss.maxHp); }
      }
      out.state = D.state; out.end = g.soldiers.length; out.quakes = quakes; if (out.dur === undefined && out.bossT) { out.lost = out.squad - g.soldiers.length; out.hpLeft = g.boss ? Math.round(g.boss.hp) : null; out.hp = g.boss ? Math.round(g.boss.maxHp) : null; }
      return out;
    }, [L, +(process.env.SQUAD || 140), process.env.WEAPON || 'rocket', process.env.MAP || 'bridge']);
    r.errors = errors.splice(0).filter(e => !/GL Driver|GPU stall|swiftshader/i.test(e)).slice(0, 4);
    report.push(r); console.log(JSON.stringify(r));
  }
  if (OUT) fs.writeFileSync(OUT, JSON.stringify(report, null, 1));
  await browser.close();
})();
