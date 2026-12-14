#!/usr/bin/env python3
"""Build the browser version of the game, for hosting as a claude.ai Artifact.

    python3 tools/make_web.py OUT_DIR

Writes OUT_DIR/index.html (page content only: the host adds the doctype and <head>) and copies
style.css and js/ beside it. The host only loads scripts and stylesheets from a few CDNs, so
three.js comes from jsDelivr (same version as www/lib) and the two fonts from Google Fonts.
Publish OUT_DIR/index.html as the page, with root OUT_DIR and files style.css and js/*.js.
"""
import re
import shutil
import sys
from pathlib import Path

WWW = Path(__file__).resolve().parent.parent / 'www'
out = Path(sys.argv[1])
(out / 'js').mkdir(parents=True, exist_ok=True)

rev = re.search(rb'const \w+="(\d+)"', (WWW / 'lib/three.module.min.js').read_bytes()[:400]).group(1).decode()
cdn = f'https://cdn.jsdelivr.net/npm/three@0.{rev}.0'
src = (WWW / 'index.html').read_text()
title = re.search(r'<title>.*?</title>', src, re.S).group(0)
body = re.search(r'<body>(.*)</body>', src, re.S).group(1).strip()
head = [
    title,
    '<meta name="claude:viewport-fit-sides" content="cover">',
    '<link rel="stylesheet" href="https://fonts.googleapis.com/css2?family=Fredoka:wght@400..700&family=Luckiest+Guy&display=swap">',
    '<link rel="stylesheet" href="style.css">',
    f'<script type="importmap">{{"imports":{{"three":"{cdn}/build/three.module.min.js","three/addons/":"{cdn}/examples/jsm/"}}}}</script>',
]
(out / 'index.html').write_text('\n'.join(head) + '\n' + body + '\n')
shutil.copy(WWW / 'style.css', out / 'style.css')
js = sorted((WWW / 'js').glob('*.js'))
for f in js:
    shutil.copy(f, out / 'js' / f.name)
print(f'three r{rev}; wrote {out}/index.html, style.css and {len(js)} scripts')
