#!/usr/bin/env python3
"""Before/after color difference for two runs of tools/shots.js.

python3 tools/shotdiff.py <before_dir> <after_dir> <report.html> [--max 3] [--tiers high,low]

Pairs <tier>/<id>.png files present in both runs and reports the mean, 95th percentile and largest CIE76
color difference (Delta E in CIELAB, D65) per pair, writes a heat map per pair and an HTML contact sheet,
and exits with 1 when any pair's mean is over --max (the plan's "look unchanged" bar is a mean of 3).
--tiers limits the pairs (a level that did not exist before, like Medium, has nothing to compare with).
Needs Pillow and numpy.
"""
import html
import json
import sys
from pathlib import Path

import numpy as np
from PIL import Image


def srgb_to_lab(rgb):
    c = rgb.astype(np.float64) / 255.0
    c = np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)
    m = np.array([[0.4124564, 0.3575761, 0.1804375], [0.2126729, 0.7151522, 0.0721750], [0.0193339, 0.1191920, 0.9503041]])
    xyz = c @ m.T / np.array([0.95047, 1.0, 1.08883])
    e = 216 / 24389
    f = np.where(xyz > e, np.cbrt(xyz), (24389 / 27 * xyz + 16) / 116)
    L = 116 * f[..., 1] - 16
    a = 500 * (f[..., 0] - f[..., 1])
    b = 200 * (f[..., 1] - f[..., 2])
    return np.stack([L, a, b], -1)


def heat(de):
    # 0 black, 3 blue, 10 yellow, 25 and over red
    t = np.clip(de / 25.0, 0, 1)
    r = np.clip(t * 3 - 1, 0, 1)
    g = np.clip(t * 3 - 0.3, 0, 1) * (1 - np.clip(t * 3 - 2, 0, 1))
    b = np.clip(de / 3.0, 0, 1) * (1 - np.clip(t * 3 - 1, 0, 1))
    return (np.stack([r, g, b], -1) * 255).astype(np.uint8)


def main():
    args = sys.argv[1:]
    if len(args) < 3:
        print(__doc__)
        sys.exit(2)
    before, after, report = Path(args[0]), Path(args[1]), Path(args[2])
    limit = float(args[args.index('--max') + 1]) if '--max' in args else 3.0
    tiers = args[args.index('--tiers') + 1].split(',') if '--tiers' in args else None
    heat_dir = report.parent / (report.stem + '_heat')
    heat_dir.mkdir(parents=True, exist_ok=True)
    rows, worst = [], 0.0
    for a in sorted(before.glob('*/*.png')):
        rel = a.relative_to(before)
        if tiers and rel.parts[0] not in tiers:
            continue
        b = after / rel
        if not b.exists():
            continue
        A = np.asarray(Image.open(a).convert('RGB'))
        Bi = np.asarray(Image.open(b).convert('RGB'))
        if A.shape != Bi.shape:
            rows.append((str(rel), None, None, None, 'size differs'))
            continue
        de = np.linalg.norm(srgb_to_lab(A) - srgb_to_lab(Bi), axis=-1)
        mean, p95, mx = float(de.mean()), float(np.percentile(de, 95)), float(de.max())
        worst = max(worst, mean)
        hp = heat_dir / (str(rel).replace('/', '_'))
        Image.fromarray(heat(de)).save(hp)
        rows.append((str(rel), mean, p95, mx, hp))
    counts = {}
    for run, d in (('before', before), ('after', after)):
        for c in d.glob('*/counts.json'):
            counts.setdefault(c.parent.name, {})[run] = json.loads(c.read_text())
    out = ['<!doctype html><meta charset="utf-8"><title>Before and after</title>',
           '<style>body{font:14px system-ui;margin:16px;background:#f6f1e7}img{width:32vw;display:block}td{vertical-align:top;padding:4px}'
           '.bad{color:#c0392b;font-weight:700}.ok{color:#2a9d8f;font-weight:700}h2{margin:24px 0 6px}</style>',
           f'<h1>Before and after</h1><p>{html.escape(str(before))} against {html.escape(str(after))}. Bar: mean Delta E (CIE76) at most {limit}. '
           'Heat map: black none, blue about 3, yellow about 10, red 25 or more.</p>']
    for tier, c in sorted(counts.items()):
        tb, ta = c.get('before', {}).get('town'), c.get('after', {}).get('town')
        out.append(f'<p><b>{html.escape(tier)}</b> town before {html.escape(json.dumps(tb))}<br>after {html.escape(json.dumps(ta))}</p>')
    for rel, mean, p95, mx, hp in rows:
        print(f'{rel:24s} ' + (f'mean {mean:5.2f}  p95 {p95:6.2f}  max {mx:6.1f}' if mean is not None else hp))
        if mean is None:
            out.append(f'<h2>{html.escape(rel)}</h2><p class="bad">{hp}</p>')
            continue
        cls = 'bad' if mean > limit else 'ok'
        ra, rb = Path(before / rel).resolve(), Path(after / rel).resolve()
        out.append(f'<h2>{html.escape(rel)} <span class="{cls}">mean {mean:.2f}</span>, 95% {p95:.1f}, max {mx:.0f}</h2>'
                   f'<table><tr><td>before<img src="file://{ra}"></td><td>after<img src="file://{rb}"></td><td>difference<img src="file://{Path(hp).resolve()}"></td></tr></table>')
    report.write_text('\n'.join(out))
    print(f'worst mean {worst:.2f} (bar {limit}); report {report}')
    sys.exit(1 if worst > limit else 0)


if __name__ == '__main__':
    main()
