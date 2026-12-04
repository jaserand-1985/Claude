"""Check the kitten-puzzle gameplay palette: luminance ladder, kitten fur vs block contrast,
pairwise distinctness (CIEDE2000) for normal vision and simulated colour blindness (Machado 2009, severity 1),
and WCAG contrast of the UI color pairs. Thresholds come from the palette file.

Usage: python3 palette_check.py palette.json   (needs numpy; exits 1 if any check fails)
"""
import itertools, json, sys
import numpy as np

def hex2rgb(h):
    h = h.lstrip('#'); return np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)])

def lin(c):
    c = np.asarray(c, float); return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)

def unlin(c):
    c = np.clip(c, 0, 1); return np.where(c <= 0.0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - 0.055)

M = np.array([[0.4124564, 0.3575761, 0.1804375], [0.2126729, 0.7151522, 0.0721750], [0.0193339, 0.1191920, 0.9503041]])
WHITE = M @ np.ones(3)

def lab(rgb_lin):
    xyz = M @ rgb_lin / WHITE
    f = np.where(xyz > (6 / 29) ** 3, np.cbrt(xyz), xyz / (3 * (6 / 29) ** 2) + 4 / 29)
    return np.array([116 * f[1] - 16, 500 * (f[0] - f[1]), 200 * (f[1] - f[2])])

def de2000(l1, l2):
    L1, a1, b1 = l1; L2, a2, b2 = l2
    C1, C2 = np.hypot(a1, b1), np.hypot(a2, b2); Cb = (C1 + C2) / 2
    G = 0.5 * (1 - np.sqrt(Cb ** 7 / (Cb ** 7 + 25 ** 7)))
    a1p, a2p = (1 + G) * a1, (1 + G) * a2
    C1p, C2p = np.hypot(a1p, b1), np.hypot(a2p, b2)
    h1p, h2p = np.degrees(np.arctan2(b1, a1p)) % 360, np.degrees(np.arctan2(b2, a2p)) % 360
    dLp, dCp = L2 - L1, C2p - C1p
    dhp = h2p - h1p
    if C1p * C2p == 0: dhp = 0
    elif dhp > 180: dhp -= 360
    elif dhp < -180: dhp += 360
    dHp = 2 * np.sqrt(C1p * C2p) * np.sin(np.radians(dhp / 2))
    Lbp, Cbp = (L1 + L2) / 2, (C1p + C2p) / 2
    if C1p * C2p == 0: hbp = h1p + h2p
    elif abs(h1p - h2p) <= 180: hbp = (h1p + h2p) / 2
    elif h1p + h2p < 360: hbp = (h1p + h2p + 360) / 2
    else: hbp = (h1p + h2p - 360) / 2
    T = 1 - .17 * np.cos(np.radians(hbp - 30)) + .24 * np.cos(np.radians(2 * hbp)) + .32 * np.cos(np.radians(3 * hbp + 6)) - .2 * np.cos(np.radians(4 * hbp - 63))
    dth = 30 * np.exp(-((hbp - 275) / 25) ** 2)
    Rc = 2 * np.sqrt(Cbp ** 7 / (Cbp ** 7 + 25 ** 7))
    Sl = 1 + .015 * (Lbp - 50) ** 2 / np.sqrt(20 + (Lbp - 50) ** 2); Sc = 1 + .045 * Cbp; Sh = 1 + .015 * Cbp * T
    Rt = -np.sin(np.radians(2 * dth)) * Rc
    return float(np.sqrt((dLp / Sl) ** 2 + (dCp / Sc) ** 2 + (dHp / Sh) ** 2 + Rt * (dCp / Sc) * (dHp / Sh)))

CVD = {
    'protan': np.array([[0.152286, 1.052583, -0.204868], [0.114503, 0.786281, 0.099216], [-0.003882, -0.048116, 1.051998]]),
    'deutan': np.array([[0.367322, 0.860646, -0.227968], [0.280085, 0.672501, 0.047413], [-0.011820, 0.042940, 0.968881]]),
    'tritan': np.array([[1.255528, -0.076749, -0.178779], [-0.078411, 0.930809, 0.147602], [0.004733, 0.691367, 0.303900]]),
}

def Y(h): return float(M[1] @ lin(hex2rgb(h)))
def contrast(h1, h2):
    a, b = sorted([Y(h1), Y(h2)], reverse=True); return (a + .05) / (b + .05)

if len(sys.argv) < 2:
    sys.exit("usage: python3 palette_check.py palette.json")
pal = json.load(open(sys.argv[1]))
colors = pal['colors']
th = pal.get('thresholds', {"blockNormalMin": 15, "furNormalMin": 12, "furLighterMinY": 0.17, "cvdBlockMin": 7})
failures = []

print(f"{'id':11s} {'block':8s} {'Y':>5s} {'L*':>5s} | {'fur':8s} {'Y':>5s} dY   | outline  Y")
for c in colors:
    yb, yf, yo = Y(c['block']), Y(c['fur']), Y(c['outline'])
    Lb = lab(lin(hex2rgb(c['block'])))[0]
    print(f"{c['id']:11s} {c['block']:8s} {yb:5.2f} {Lb:5.1f} | {c['fur']:8s} {yf:5.2f} {yf - yb:+.2f} | {c['outline']} {yo:4.2f}")
    if yf - yb < th['furLighterMinY']:
        failures.append(f"fur of {c['id']} is only {yf - yb:+.2f} lighter than its block (need {th['furLighterMinY']:+.2f})")
    if yo >= yb:
        failures.append(f"outline of {c['id']} is not darker than its block")

def pairs(key, sim=None, label='', minimum=None):
    out = []
    for a, b in itertools.combinations(colors, 2):
        la, lb = lin(hex2rgb(a[key])), lin(hex2rgb(b[key]))
        if sim is not None: la, lb = np.clip(sim @ la, 0, 1), np.clip(sim @ lb, 0, 1)
        out.append((de2000(lab(la), lab(lb)), a['id'], b['id']))
    out.sort()
    print(f"\n{label} {key}: closest pairs (CIEDE2000)")
    for d, a, b in out[:6]: print(f"   {d:5.1f}  {a} / {b}")
    if minimum is not None and out[0][0] < minimum:
        failures.append(f"{label} {key}: {out[0][1]} / {out[0][2]} differ by {out[0][0]:.1f} (need {minimum})")
    return out

pairs('block', label='normal vision', minimum=th['blockNormalMin'])
pairs('fur', label='normal vision', minimum=th['furNormalMin'])
for k, m in CVD.items(): pairs('block', m, label=k, minimum=th['cvdBlockMin'])

print("\nUI contrast (WCAG 2.x):")
for fg, bg, name, *need in pal.get('ui_pairs', []):
    r = contrast(fg, bg); req = need[0] if need else 4.5
    print(f"   {r:5.2f}  (need {req})  {name}  ({fg} on {bg})")
    if r < req: failures.append(f"UI pair '{name}' has contrast {r:.2f}, needs {req}")

if failures:
    print("\nFAIL"); [print("  - " + f) for f in failures]; sys.exit(1)
print("\nPASS: all palette checks met")
