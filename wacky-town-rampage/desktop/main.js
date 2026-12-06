// Wacky Town Rampage for Windows: the web game (../www, copied in at build time) in a window of its own.
// The game is served from inside the app on an app:// address, so its scripts load as they do from a web
// server and the garage and settings are saved between runs (in %APPDATA%\Wacky Town Rampage).
const { app, BrowserWindow, protocol, shell } = require('electron');
const path = require('node:path');
const fs = require('node:fs');

// Older graphics drivers: Chromium may refuse the graphics card and draw in software, which is very slow, so use
// the card anyway. On laptops with two graphics chips, pick the faster one.
app.commandLine.appendSwitch('ignore-gpu-blocklist');
app.commandLine.appendSwitch('force_high_performance_gpu');
app.commandLine.appendSwitch('enable-gpu-rasterization');
// sound from the start, without waiting for a click
app.commandLine.appendSwitch('autoplay-policy', 'no-user-gesture-required');

const ROOT = path.join(__dirname, 'www');
const TYPES = {
  '.html': 'text/html', '.js': 'text/javascript', '.mjs': 'text/javascript', '.css': 'text/css', '.json': 'application/json',
  '.webmanifest': 'application/manifest+json', '.png': 'image/png', '.jpg': 'image/jpeg', '.jpeg': 'image/jpeg', '.svg': 'image/svg+xml',
  '.ico': 'image/x-icon', '.woff2': 'font/woff2', '.woff': 'font/woff', '.ttf': 'font/ttf', '.otf': 'font/otf',
  '.mp3': 'audio/mpeg', '.ogg': 'audio/ogg', '.wav': 'audio/wav', '.txt': 'text/plain', '.wasm': 'application/wasm'
};

protocol.registerSchemesAsPrivileged([{ scheme: 'app', privileges: { standard: true, secure: true, supportFetchAPI: true, corsEnabled: true, stream: true } }]);

function serve(req) {
  let p = decodeURIComponent(new URL(req.url).pathname);
  if (p.endsWith('/')) p += 'index.html';
  const file = path.join(ROOT, path.normalize(p));
  if (file !== ROOT && !file.startsWith(ROOT + path.sep)) return new Response('Not here', { status: 403 });
  return fs.promises.readFile(file).then(
    (data) => new Response(data, { headers: { 'content-type': TYPES[path.extname(file).toLowerCase()] || 'application/octet-stream' } }),
    () => new Response('Not found', { status: 404 })
  );
}

function open() {
  const win = new BrowserWindow({
    width: 1280, height: 720, minWidth: 640, minHeight: 360, show: false, backgroundColor: '#7fc8f0',
    title: 'Wacky Town Rampage', icon: path.join(ROOT, 'icons', 'icon-512.png'), autoHideMenuBar: true,
    webPreferences: { backgroundThrottling: false, contextIsolation: true, sandbox: true, nodeIntegration: false }
  });
  win.removeMenu();
  win.once('ready-to-show', () => { win.maximize(); win.show(); });
  // F11 for full screen (the game's own full-screen button works too); links out open in the normal browser
  win.webContents.on('before-input-event', (e, input) => {
    if (input.type === 'keyDown' && input.key === 'F11') { win.setFullScreen(!win.isFullScreen()); e.preventDefault(); }
  });
  win.webContents.setWindowOpenHandler(({ url }) => { if (/^https?:/.test(url)) shell.openExternal(url); return { action: 'deny' }; });
  win.webContents.on('will-navigate', (e, url) => { if (!url.startsWith('app://')) { e.preventDefault(); if (/^https?:/.test(url)) shell.openExternal(url); } });
  win.loadURL('app://game/index.html' + (process.argv.includes('--perf') ? '?perf=1' : ''));
}

if (!app.requestSingleInstanceLock()) app.quit();
else {
  app.on('second-instance', () => { const w = BrowserWindow.getAllWindows()[0]; if (w) { if (w.isMinimized()) w.restore(); w.focus(); } });
  app.whenReady().then(() => { protocol.handle('app', serve); open(); });
  app.on('window-all-closed', () => app.quit());
}
