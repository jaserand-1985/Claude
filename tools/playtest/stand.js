// Headless LAST STAND playtest: plays stands with an autopilot, checks for errors and broken state, reports how each went.
// Serve www first:  (cd www && python3 -m http.server 8790)
// Then:             node tools/playtest/stand.js [firstStand] [lastStand] [outDir]
//   env: POLICY=smart (default: blast a column when the tide is far off, defend the middle when it's close) | none (never blast) | greedy (always blast)
//        UP=n (Armory upgrade levels, default about what a player has by then), SHOTS=1 (save a screenshot mid-surge)
//        STANDS=1,3,5 (play just these stands instead of the range), PAGE=index.html (the page to load)
const { chromium } = require('playwright');
const [, , S0 = '1', S1 = '6', OUT = '/tmp/stand'] = process.argv;
const fs = require('fs'); fs.mkdirSync(OUT, { recursive: true });
(async () => {
  const browser = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--autoplay-policy=no-user-gesture-required'] });
  const page = await browser.newPage({ viewport: { width: 412, height: 870 } });
  const errors = [];
  page.on('pageerror', e => errors.push('pageerror: ' + e.message));
  page.on('console', m => { if (m.type() === 'error' || m.type() === 'warning') errors.push(m.type() + ': ' + m.text()); });
  await page.goto('http://localhost:' + (process.env.PORT || 8790) + '/' + (process.env.PAGE || 'index.html'));
  await page.waitForFunction(() => window.__dt && !document.getElementById('playBtn').disabled, null, { timeout: 120000 });
  await page.evaluate(() => { window.__freeze = true; localStorage.setItem('deadtide2.gfxChosen', 'true'); });
  const report = [];
  const list = process.env.STANDS ? process.env.STANDS.split(',').map(Number) : Array.from({ length: +S1 - +S0 + 1 }, (_, i) => +S0 + i);
  for (const S of list) {
    const nErr = errors.length;
    const r = await page.evaluate(async ([S, policy, up, shots]) => {
      const D = window.__dt; D.save.mode = 'stand'; D.save.stand = S; D.save.fails = {}; localStorage.removeItem('deadtide2.fails');
      const u = up >= 0 ? up : Math.floor((S - 1) * 1.2); D.save.up = { dmg: Math.ceil(u * .4), rate: Math.floor(u * .35), men: Math.floor(u * .25), coin: 0 };
      await D.start();
      const G = D.G, dt = 1 / 30, out = { S, map: null, total: G.tide.total, surges: G.tide.surges.length, start: G.soldiers.length, minSoldiers: 999, maxSoldiers: 0, maxZ: 0, bad: [], taken: {}, weapons: [], rates: [], minClose: 99, peakNear: 0, tideLost: 0 };
      let steps = 0, shot = 0;
      while (D.state === 'play' && steps < 30 * 300) {
        const g = D.G;
        if (g.phase === 'run') {
          const zs = g.zombies.filter(z => !z.dying && z.type !== 'boss');
          const close = zs.reduce((m, z) => Math.min(m, g.sz - z.z), 99), brute = zs.some(z => z.type === 'brute' && g.sz - z.z < 20);
          if (g.tide.k >= 0) out.minClose = Math.min(out.minClose, close); out.peakNear = Math.max(out.peakNear, zs.filter(z => g.sz - z.z < 31).length); out.tideLost = g.lost || 0;
          const arm = g.cols.find(c => c.kind === 'armory'), sup = g.cols.find(c => c.kind === 'supply');
          const want = arm.taken <= sup.taken ? arm : sup; // take turns
          if (policy === 'none') g.tx = 0;
          else if (policy === 'greedy') g.tx = want.x;
          else g.tx = close > 17 && !brute ? want.x : 0;
        }
        if (g.fps && g.fps.on && g.boss && !g.boss.dying) { // first-person boss: aim at the body, sometimes the head
          const b = g.boss, p = (steps % 90 < 30 ? D.headAt(b) : D.torsoAt(b)) || { x: b.x, y: 3, z: b.z }, e = { x: g.sx, y: 1.55, z: g.sz - g.R - .45 }, dz = Math.max(1, e.z - p.z), F = g.fps;
          F.yaw += (Math.atan2(p.x - e.x, dz) - F.yaw) * .12; F.pitch += (Math.atan2(p.y - e.y, Math.hypot(dz, p.x - e.x)) - F.pitch) * .12;
        }
        try { D.step(dt); } catch (e) { out.bad.push('update threw: ' + e.message + ' @' + (e.stack || '').split('\n')[1]); break; }
        steps++;
        const T = g.tide; if (T.state === 'surge' && T.surges[T.k].rate && !out.rates[T.k]) out.rates[T.k] = +T.surges[T.k].rate.toFixed(1);
        if (!out.weapons.includes(g.weapon)) out.weapons.push(g.weapon);
        if (steps % 15 === 0) {
          try { D.sync(dt * 15); } catch (e) { out.bad.push('sync threw: ' + e.message + ' @' + (e.stack || '').split('\n')[1]); break; }
          out.maxZ = Math.max(out.maxZ, g.zombies.length); out.minSoldiers = Math.min(out.minSoldiers, g.soldiers.length); out.maxSoldiers = Math.max(out.maxSoldiers, g.soldiers.length);
          for (const z of g.zombies) if (!isFinite(z.x) || !isFinite(z.z) || (!isFinite(z.hp) && !z.dying)) { out.bad.push('NaN zombie ' + z.type); break; }
          if (!isFinite(g.sx) || Math.abs(g.sx) > 4.5) out.bad.push('squad off road ' + g.sx);
          if (g.sz !== -24) out.bad.push('squad moved ' + g.sz);
          if (g.zombies.some(z => z.tide && !z.dying && g.sz - z.z > 8 && Math.abs(z.x) > 2.05)) out.bad.push('tide walker in a column lane');
          if (shots && !shot && g.tide.state === 'surge' && g.tide.k === 1 && g.tide.alive > 60) { shot = 1; D.sync(0); D.render(); window.__shot = true; }
        }
        if (g.phase === 'boss' && !out.bossT) { out.bossT = +(steps * dt).toFixed(1); out.bossSquad = g.soldiers.length; out.bossWeapon = g.weapon; out.champ = g.champ ? g.champ.state : null; }
      }
      const g = D.G;
      out.t = +(steps * dt).toFixed(1); out.state = D.state; out.phase = g.phase; out.end = g.soldiers.length; out.kills = g.kills; out.lost = g.lost || 0; out.coins = Math.floor(g.coinsRun);
      for (const c of g.cols) out.taken[c.kind] = c.taken; out.left = g.tide.total - g.tide.spawned + g.tide.alive; out.boss = g.boss && g.boss.bt && g.boss.bt.name; out.bossHpLeft = g.boss ? Math.round(g.boss.hp) : null;
      out.champEnd = g.champ ? g.champ.state : null; out.log = (g.takenLog || []).join(' ');
      if (D.state === 'play') out.bad.push('stand did not finish in 300 s (phase ' + g.phase + ', tide ' + g.tide.state + ')');
      out.bad = [...new Set(out.bad)].slice(0, 6);
      return out;
    }, [S, process.env.POLICY || 'smart', process.env.UP !== undefined ? +process.env.UP : -1, !!process.env.SHOTS]);
    if (process.env.SHOTS) await page.screenshot({ path: `${OUT}/stand${S}.png` });
    r.errors = errors.slice(nErr).slice(0, 5);
    report.push(r); console.log(JSON.stringify(r));
  }
  fs.writeFileSync(OUT + '/report.json', JSON.stringify(report, null, 1));
  await browser.close();
})();
