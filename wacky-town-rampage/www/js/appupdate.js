// The Android app says when a newer numbered release is out: a note on the title screen with a button that
// downloads its APK in the phone's browser. Android then offers to install it over this one, keeping the saves,
// since every APK is signed with the same key. (The Windows app updates itself instead, see desktop/main.js, and
// the web game is always the newest.) Test builds from a push don't look, or they'd point back to an older release.
const LATEST = 'https://api.github.com/repos/jaserand-1985/Claude/releases/latest';

// is version a newer than b? ("1.2.1" vs "1.2"; a missing part counts as 0)
export function newer(a, b) {
  const pa = a.split('.').map(Number), pb = b.split('.').map(Number);
  for (let i = 0; i < 3; i++) { const d = (pa[i] || 0) - (pb[i] || 0); if (d) return d > 0; }
  return false;
}

// build: the stamp from build.txt ("1.2 abc1234" for a release)
export function watchForUpdates(build) {
  const cap = window.Capacitor;
  if (!(cap && cap.isNativePlatform && cap.isNativePlatform() && cap.getPlatform && cap.getPlatform() === 'android')) return;
  const m = /^(\d+(?:\.\d+){0,2}) \w+$/.exec(build || '');
  if (!m) return;
  const mine = m[1];
  const check = () => fetch(LATEST, { cache: 'no-store', headers: { Accept: 'application/vnd.github+json' } })
    .then((r) => (r.ok ? r.json() : null))
    .then((rel) => {
      const tag = (rel && rel.tag_name) || '';
      if (!tag.startsWith('wacky-v')) return;
      const v = tag.slice(7), apk = (rel.assets || []).find((a) => a.name === 'WackyTownRampage.apk');
      if (!apk || !newer(v, mine)) return;
      document.getElementById('updTipText').textContent = `Version ${v} is out.`;
      // a link away from the game opens in the phone's browser, which downloads the APK
      document.getElementById('updTipGo').onclick = () => { location.href = apk.browser_download_url; };
      document.getElementById('updTip').hidden = false;
      document.getElementById('footNote').hidden = true;
    })
    .catch(() => {});   // offline and the like: look again later
  setTimeout(check, 3000);
  setInterval(check, 4 * 3600 * 1000);
}
