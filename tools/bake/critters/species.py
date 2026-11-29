# The critters, built from primitives (see sdf.py). Blender axes: Z up, the critter faces -Y, its left is +X.
# Sizes are metres; the bake scales every model to the same height and the game sizes them per model.
# Each species: families (name -> parts), bones (name -> head, tail, parent), overlays (colour patches), and the
# clip set its animations use (anim.py).
import numpy as np
from sdf import Part, mirror, rot, noise3

def hexc(h): h = h.lstrip('#'); return tuple(int(h[i:i + 2], 16) / 255 for i in (0, 2, 4))
E, C = 'ell', 'cone'

# ---------------------------------------------------------------- shared bits
def eyes(c, r, look=(0, -1, .2), pupil=.5, bone='Head', white='#ffffff', iris=None, lid=None):
    """cartoon eyes: an eyeball on the left at c (r = radii) and its mirror; the pupil, iris and glint are painted on
    (see paint_eye), so they stay crisp. Returns (families, eye list)."""
    c = np.array(c, float); r = np.array(r if np.ndim(r) else (r, r, r), float)
    L = np.array(look, float); L /= np.linalg.norm(L)
    eL = dict(c=c, r=r, look=L, pupil=pupil, iris=hexc(iris) if iris else None, white=hexc(white))
    eR = dict(eL, c=c * [-1, 1, 1], look=L * [-1, 1, 1])
    fam = {'eyeL': [Part(E, bone, hexc(white), c=c, r=r)], 'eyeR': [Part(E, bone, hexc(white), c=eR['c'], r=r)]}
    if lid:  # an upper lid in the skin colour, cut at an angle: sleepy or cross
        lc, lr, tilt = lid
        fam['lidL'] = [Part(E, bone, hexc(lc), c=c + [0, -.1 * r[1], .38 * r[2]], r=r * [1.12, 1.12, .75], R=rot(0, tilt, 0))]
        fam['lidR'] = mirror(fam['lidL'])
    return fam, [eL, eR]

def paint_eye(P, e):
    """white eyeball with a big dark pupil (and iris) toward e['look'] and a glint up and to the outside"""
    d = (P - e['c']) / e['r']; d /= np.linalg.norm(d, axis=1, keepdims=True) + 1e-9
    L = e['look']; cosL = d @ L
    col = np.tile(e['white'], (len(P), 1))
    th = e['pupil']
    if e['iris'] is not None:
        m = np.clip((cosL - np.cos(th * 1.45)) / .02, 0, 1)[:, None]; col = col * (1 - m) + np.array(e['iris']) * m
    m = np.clip((cosL - np.cos(th)) / .015, 0, 1)[:, None]; col = col * (1 - m) + np.array(hexc('#120d0b')) * m
    side = np.sign(e['c'][0]) or 1
    G = L + np.array([.42 * side, 0, .5]); G /= np.linalg.norm(G)
    m = np.clip((d @ G - np.cos(th * .34)) / .01, 0, 1)[:, None]; col = col * (1 - m) + m
    G2 = L + np.array([-.25 * side, 0, -.3]); G2 /= np.linalg.norm(G2)
    m = np.clip((d @ G2 - np.cos(th * .16)) / .01, 0, 1)[:, None]; col = col * (1 - m) + m * .95
    return col

def _face(L):
    """rotation whose local -Y points along L (so a flattened ellipsoid lies on the eyeball's front)"""
    y = -np.array(L, float); y /= np.linalg.norm(y); x = np.cross(y, [0, 0, 1]); x /= np.linalg.norm(x) + 1e-9; z = np.cross(x, y)
    return np.stack([x, y, z], 1)

def both(parts): return parts + mirror(parts)

def tail_curve(pts, col, radii, bones, n=18):
    """a smooth tube through pts (Catmull-Rom), tapering from radii[0] to radii[1]; segments ride the bones in turn"""
    P = np.array(pts, float); P = np.vstack([P[0] * 2 - P[1], P, P[-1] * 2 - P[-2]])
    samp = []
    for i in range(1, len(P) - 2):
        for t in np.linspace(0, 1, 4, endpoint=False):
            p0, p1, p2, p3 = P[i - 1:i + 3]
            samp.append(.5 * ((2 * p1) + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (-p0 + 3 * p1 - 3 * p2 + p3) * t ** 3))
    samp.append(P[-2]); S_ = np.array(samp); m = len(S_) - 1
    out = []
    for i in range(m):
        r0 = radii[0] + (radii[1] - radii[0]) * i / m; r1 = radii[0] + (radii[1] - radii[0]) * (i + 1) / m
        b = bones[min(len(bones) - 1, i * len(bones) // m)]
        out.append(Part(C, b, col, tint=1, k=.004 if i else 0, a=S_[i], b=S_[i + 1], ra=r0, rb=r1))
    return out

# ---------------------------------------------------------------- birds: hen, rooster, chick
def bird(style='hen', feather='#f6f1e6', neck=None, tailc=None, comb='#e5322d', beak='#f7a928', legs='#f39c1f', extra=None):
    """style: 'hen' (round, fan tail), 'rooster' (taller, big comb, long sickle tail, hackles), 'chick' (a fluffy ball)"""
    W = hexc(feather); N = hexc(neck) if neck else W; TC = hexc(tailc) if tailc else W
    ro, ch = style == 'rooster', style == 'chick'
    up = .03 if ro else 0  # a rooster stands a little taller
    fam = {}
    if ch:
        hc = np.array((0, -.07, .44)); hr = np.array((.13, .125, .125))
        fam['body'] = [
            Part(E, ('Hips', 'Spine1'), W, tint=1, k=0, c=(0, .02, .25), r=(.17, .18, .16)),
            Part(E, 'Head', W, tint=1, k=.07, c=hc, r=hr),
        ] + both([Part(C, 'LeftUpLeg', W, tint=1, k=.03, a=(.06, .02, .15), b=(.065, .0, .1), ra=.05, rb=.035)])
        fam['fluff'] = [Part(C, 'Head', W, tint=1, k=.015 if i else 0, a=hc + (dx, 0, .1), b=hc + (dx * 2.2, -.02 + .01 * i, .17 - .015 * abs(i - 1)), ra=.022, rb=.004) for i, dx in enumerate((-.02, 0, .02))]
        wing = [Part(E, 'LeftArm', W, tint=1, k=0, c=(.16, .03, .25), r=(.035, .08, .065), R=rot(-20, 0, 8))]
        fam['wingL'] = wing; fam['wingR'] = mirror(wing)
        fam['tail'] = [Part(C, 'Tail1', W, tint=1, k=0, a=(0, .17, .29), b=(0, .23, .35), ra=.04, rb=.012)]
        leg = [Part(C, 'LeftLeg', hexc(legs), k=0, a=(.065, .0, .11), b=(.065, .004, .025), ra=.017, rb=.015)]
        foot = [Part(C, 'LeftFoot', hexc(legs), k=.01, a=(.065, .004, .022), b=(.065 + dx, -.07, .007), ra=.014, rb=.01) for dx in (-.035, 0, .035)]
        fam['legL'] = leg + foot; fam['legR'] = mirror(leg + foot)
        fam['beak'] = [Part(C, 'Head', hexc(beak), k=0, a=hc + (0, -.115, -.005), b=hc + (0, -.18, -.02), ra=.03, rb=.006),
                       Part(C, 'Head', hexc(beak), k=.006, a=hc + (0, -.11, -.03), b=hc + (0, -.155, -.035), ra=.021, rb=.005)]
        ef, el = eyes(hc + (.05, -.085, .035), (.04, .032, .048), look=(.08, -1, .22), pupil=.52)
        fam.update(ef)
        bones = {
            'Hips': ((0, .04, .23), (0, .02, .26), None), 'Spine': ((0, .02, .26), (0, 0, .29), 'Hips'),
            'Spine1': ((0, 0, .29), (0, -.02, .31), 'Spine'), 'Spine2': ((0, -.02, .31), (0, -.04, .33), 'Spine1'),
            'Neck': ((0, -.04, .33), (0, -.06, .36), 'Spine2'), 'Head': ((0, -.06, .36), (0, -.07, .56), 'Neck'),
            'HeadTop_End': ((0, -.07, .56), (0, -.07, .6), 'Head'), 'Tail1': ((0, .16, .28), (0, .22, .34), 'Hips'),
            'LeftShoulder': ((.05, -.02, .3), (.13, -.02, .31), 'Spine2'), 'LeftArm': ((.13, -.02, .31), (.17, .07, .22), 'LeftShoulder'),
            'LeftForeArm': ((.17, .07, .22), (.17, .1, .2), 'LeftArm'), 'LeftHand': ((.17, .1, .2), (.17, .12, .19), 'LeftForeArm'),
            'LeftUpLeg': ((.06, .02, .16), (.065, .0, .11), 'Hips'), 'LeftLeg': ((.065, .0, .11), (.065, .004, .025), 'LeftUpLeg'),
            'LeftFoot': ((.065, .004, .025), (.065, -.05, .008), 'LeftLeg'), 'LeftToeBase': ((.065, -.05, .008), (.065, -.07, .007), 'LeftFoot'),
        }
    else:
        hc = np.array((0, -.14, .585 + up * 1.6)); hr = np.array((.112, .108, .11)) * (1.02 if ro else 1)
        fam['body'] = [
            Part(E, 'Spine', W, tint=1, k=0, c=(0, .03, .30 + up), r=(.165, .2, .158)),
            Part(E, 'Spine1', N if ro else W, tint=1, k=.06, c=(0, -.085, .35 + up), r=(.135, .12, .13 + up)),
            Part(E, 'Hips', W, tint=1, k=.05, c=(0, .14, .345 + up), r=(.125, .11, .11)),
            Part(C, ('Spine2', 'Neck'), N, tint=1, k=.05, a=(0, -.095, .40 + up), b=(0, -.13, .52 + up * 1.6), ra=.09 if ro else .088, rb=.074 if ro else .072),
            Part(E, 'Head', N, tint=1, k=.045, c=hc, r=hr),
        ] + both([
            Part(C, 'LeftUpLeg', W, tint=1, k=.03, a=(.072, .03, .215 + up), b=(.08, .0, .135 + up), ra=.062, rb=.04),
        ])
        wing = [
            Part(E, 'LeftArm', W, tint=1, k=0, c=(.148, .015, .34 + up), r=(.032, .11, .088), R=rot(-14, 0, 5)),
            Part(E, 'LeftForeArm', W, tint=1, k=.04, c=(.146, .125, .3 + up), r=(.025, .09, .05), R=rot(-26, 0, 7)),
        ]
        fam['wingL'] = wing; fam['wingR'] = mirror(wing)
        tail = []
        if ro:  # long arching sickle feathers
            for x, ang, ln, r0 in [(0, 70, .34, .03), (.035, 58, .3, .027), (-.035, 58, .3, .027), (.06, 45, .24, .024), (-.06, 45, .24, .024), (.02, 82, .26, .026), (-.02, 82, .26, .026)]:
                a_ = np.radians(ang); base = np.array([x, .18, .38 + up])
                pts = [base, base + [x * .3, np.cos(a_) * ln * .45, np.sin(a_) * ln * .55], base + [x * .6, np.cos(a_) * ln * .9 + .06, np.sin(a_) * ln * .62], base + [x * .7, np.cos(a_) * ln * 1.15 + .14, np.sin(a_) * ln * .28]]
                tail += tail_curve(pts, TC, (r0, .008), ['Tail1'])
        else:
            for ang, x, ln in [(58, 0, .13), (44, .04, .12), (44, -.04, .12), (72, .022, .11), (72, -.022, .11), (32, .06, .1), (32, -.06, .1)]:
                a_ = np.radians(ang); d = np.array([0, np.cos(a_), np.sin(a_)])
                c = np.array([x, .2, .37]) + d * ln * .55
                tail.append(Part(E, 'Tail1', TC, tint=1, k=.012, c=c, r=(.016, ln * .55, .034), R=rot(ang, 0, x * 120)))
        fam['tail'] = tail
        lz = .145 + up
        leg = [
            Part(C, 'LeftLeg', hexc(legs), k=0, a=(.08, .0, lz), b=(.08, .006, .03), ra=.02, rb=.016),
            Part(C, 'LeftFoot', hexc(legs), k=.012, a=(.08, .006, .028), b=(.04, -.08, .008), ra=.015, rb=.01),
            Part(C, 'LeftFoot', hexc(legs), k=.012, a=(.08, .006, .028), b=(.08, -.095, .008), ra=.015, rb=.01),
            Part(C, 'LeftFoot', hexc(legs), k=.012, a=(.08, .006, .028), b=(.12, -.08, .008), ra=.015, rb=.01),
            Part(C, 'LeftFoot', hexc(legs), k=.012, a=(.08, .006, .028), b=(.08, .055, .01), ra=.014, rb=.01),
        ]
        if ro: leg.append(Part(C, 'LeftLeg', hexc(legs), k=.006, a=(.08, .012, .075), b=(.08, .045, .07), ra=.009, rb=.002))  # spur
        fam['legL'] = leg; fam['legR'] = mirror(leg)
        fam['beak'] = [
            Part(C, 'Head', hexc(beak), k=0, a=hc + (0, -.075, 0), b=hc + (0, -.16, -.02), ra=.036, rb=.006),
            Part(C, 'Head', hexc(beak), k=.008, a=hc + (0, -.07, -.029), b=hc + (0, -.13, -.035), ra=.026, rb=.005),
        ]
        R_ = hexc(comb); cs = 1.45 if ro else 1
        fam['comb'] = [Part(E, 'Head', R_, k=.018 if i else 0, c=hc + np.array((0, dy, dz)) * [1, cs, cs] + (0, 0, (cs - 1) * .02), r=np.array((.018, ry, rz)) * [1, cs, cs])
                       for i, (dy, dz, ry, rz) in enumerate([(-.045, .095, .032, .034), (0, .125, .038, .044), (.048, .111, .034, .038), (.085, .079, .028, .03)])]
        wl = 1.7 if ro else 1
        fam['wattle'] = [Part(E, 'Head', R_, k=.01 if i else 0, c=hc + (sx, -.088, -.061 - .02 * (wl - 1)), r=(.012, .016, .026 * wl)) for i, sx in enumerate((.009, -.009))]
        ef, el = eyes(hc + (.045, -.082, .03), (.036, .03, .044), look=(.08, -1, .22), pupil=.5)
        fam.update(ef)
        u = up
        bones = {
            'Hips': ((0, .06, .31 + u), (0, .02, .33 + u), None),
            'Spine': ((0, .02, .33 + u), (0, -.03, .35 + u), 'Hips'),
            'Spine1': ((0, -.03, .35 + u), (0, -.08, .37 + u), 'Spine'),
            'Spine2': ((0, -.08, .37 + u), (0, -.1, .41 + u), 'Spine1'),
            'Neck': ((0, -.1, .41 + u), (0, -.13, .52 + u * 1.6), 'Spine2'),
            'Head': ((0, -.13, .52 + u * 1.6), (0, -.14, .68 + u * 1.6), 'Neck'),
            'HeadTop_End': ((0, -.14, .68 + u * 1.6), (0, -.14, .74 + u * 1.6), 'Head'),
            'Tail1': ((0, .17, .36 + u), (0, .26, .45 + u), 'Hips'),
            'LeftShoulder': ((.05, -.04, .405 + u), (.12, -.04, .405 + u), 'Spine2'),
            'LeftArm': ((.12, -.04, .405 + u), (.15, .06, .31 + u), 'LeftShoulder'),
            'LeftForeArm': ((.15, .06, .31 + u), (.15, .18, .27 + u), 'LeftArm'),
            'LeftHand': ((.15, .18, .27 + u), (.15, .21, .255 + u), 'LeftForeArm'),
            'LeftUpLeg': ((.07, .03, .23 + u), (.08, .0, lz), 'Hips'),
            'LeftLeg': ((.08, .0, lz), (.08, .006, .03), 'LeftUpLeg'),
            'LeftFoot': ((.08, .006, .03), (.08, -.06, .01), 'LeftLeg'),
            'LeftToeBase': ((.08, -.06, .01), (.08, -.095, .008), 'LeftFoot'),
        }
    for k in list(bones):
        if k.startswith('Left'):
            h, t, p = bones[k]; bones['Right' + k[4:]] = ((-h[0], h[1], h[2]), (-t[0], t[1], t[2]), p.replace('Left', 'Right') if p else p)
    if extra: extra(fam, hc, hr)
    def overlay(P, col, own):
        """soft shading in the paint: a warm underside, darker wing and tail tips"""
        fe = own['tint'] > .5
        n = noise3(P, 45, 3)
        col[fe] *= (1 + .025 * n[fe])[:, None]
        col[fe] *= (.93 + .07 * np.clip((P[fe, 2] - .2) / .25, 0, 1))[:, None]
        wt = np.isin(own['fam'], ['wingL', 'wingR'])
        col[wt] *= (1 - .1 * np.clip((P[wt, 1] - .08) / .1, 0, 1))[:, None]
        tt = own['fam'] == 'tail'
        if not ro: col[tt] *= (1 - .1 * np.clip((P[tt, 2] - .42) / .08, 0, 1))[:, None]
        return col
    return dict(fam=fam, bones=bones, overlay=overlay, eyes=el, kind='bird', head=(hc, hr))

def hen(**kw): return bird('hen', **kw)

# ---------------------------------------------------------------- the monkey
def monkey(fur='#9a5f33', face='#f0c89a', build=1.0, arms=1.0, head=1.0, extra=None):
    """build > 1 widens the chest and shoulders (the gorilla), arms > 1 thickens and lengthens them"""
    F, T = hexc(fur), hexc(face)
    b, ar, hd = build, arms, head
    sh = (.15 * b, .0, .62); el = (.15 * b + .12 * ar, .01, .47 - .02 * (ar - 1)); wr = (.15 * b + .16 * ar, -.03, .31 - .06 * (ar - 1))
    fam = {}
    hc = np.array((0, -.02, .86 + .03 * (b - 1))); hr = np.array((.19, .17, .175)) * hd
    fam['body'] = [
        Part(E, ('Hips', 'Spine'), F, tint=1, k=0, c=(0, .01, .49), r=(.15 * b, .12 * b, .17)),
        Part(E, ('Spine1', 'Spine2'), F, tint=1, k=.06, c=(0, .0, .6), r=(.165 * b, .118 * b, .115)),
        Part(C, ('Spine2', 'Neck'), F, tint=1, k=.04, a=(0, 0, .64), b=(0, -.01, .74 + .03 * (b - 1)), ra=.075 * b, rb=.07),
        Part(E, 'Head', F, tint=1, k=.04, c=hc, r=hr),
        Part(E, 'Head', T, k=.035, c=hc + np.array((0, -.14, -.06)) * hd, r=np.array((.118, .08, .078)) * hd),   # muzzle
        Part(E, 'Head', F, tint=1, k=.03, c=hc + np.array((0, -.11, .07)) * hd, r=np.array((.15, .07, .05)) * hd),  # brow
    ] + both([
        Part(C, 'LeftArm', F, tint=1, k=.035, a=sh, b=el, ra=.05 * ar, rb=.043 * ar),
        Part(C, 'LeftForeArm', F, tint=1, k=.02, a=el, b=wr, ra=.043 * ar, rb=.038 * ar),
        Part(C, 'LeftUpLeg', F, tint=1, k=.04, a=(.075, .0, .39), b=(.1, -.03, .21), ra=.062, rb=.05),
        Part(C, 'LeftLeg', F, tint=1, k=.02, a=(.1, -.03, .21), b=(.1, .0, .075), ra=.05, rb=.042),
    ])
    hand = [Part(E, 'LeftHand', T, k=0, c=(wr[0] + .012, wr[1] - .01, wr[2] - .06), r=(.048 * ar, .058 * ar, .068 * ar), R=rot(0, -8, 0)),
            Part(C, 'LeftHand', T, k=.012, a=(wr[0] - .005, wr[1] - .04, wr[2] - .03), b=(wr[0] - .02, wr[1] - .07, wr[2] - .07), ra=.018 * ar, rb=.014 * ar)]  # thumb
    fam['handL'] = hand; fam['handR'] = mirror(hand)
    foot = [Part(E, 'LeftFoot', T, k=0, c=(.105, -.04, .035), r=(.052, .092, .036)),
            Part(E, 'LeftToeBase', T, k=.015, c=(.105, -.11, .03), r=(.05, .04, .03))]
    fam['footL'] = foot; fam['footR'] = mirror(foot)
    ear = [Part(E, 'Head', F, tint=1, k=0, c=hc + np.array((.195, .0, .02)) * hd, r=np.array((.04, .07, .074)) * hd, R=rot(0, 0, -14))]
    fam['earL'] = ear; fam['earR'] = mirror(ear)
    pts = [(0, .1, .42), (0, .24, .37), (0, .36, .43), (0, .41, .56), (0, .37, .66), (0, .29, .67), (0, .26, .6)]
    fam['tail'] = tail_curve(pts, F, (.034, .02), ['Tail1', 'Tail2', 'Tail3'])
    tuft = [Part(C, 'Head', F, tint=1, k=.02 if i else 0, a=hc + np.array((dx, -.02, .14)) * hd, b=hc + np.array((dx * 1.8, -.06 + .02 * i, .225 - .02 * abs(i - 1))) * hd, ra=.03 * hd, rb=.006) for i, dx in enumerate((-.03, 0, .03))]
    fam['tuft'] = tuft
    ef, el_ = eyes(hc + np.array((.064, -.145, .03)) * hd, np.array((.05, .036, .058)) * hd, look=(.06, -1, .18), pupil=.48)
    fam.update(ef)
    if extra: extra(fam, hc, hr)
    hx = hc[2]
    bones = {
        'Hips': ((0, .0, .4), (0, .0, .48), None),
        'Spine': ((0, .0, .48), (0, .0, .54), 'Hips'),
        'Spine1': ((0, .0, .54), (0, .0, .6), 'Spine'),
        'Spine2': ((0, .0, .6), (0, .0, .66), 'Spine1'),
        'Neck': ((0, .0, .66), (0, -.01, hx - .1), 'Spine2'),
        'Head': ((0, -.01, hx - .1), (0, -.02, hx + .17 * hd), 'Neck'),
        'HeadTop_End': ((0, -.02, hx + .17 * hd), (0, -.02, hx + .22 * hd), 'Head'),
        'Tail1': (pts[0], pts[2], 'Hips'), 'Tail2': (pts[2], pts[4], 'Tail1'), 'Tail3': (pts[4], pts[6], 'Tail2'),
        'LeftShoulder': ((.05, .0, .63), sh, 'Spine2'),
        'LeftArm': (sh, el, 'LeftShoulder'),
        'LeftForeArm': (el, wr, 'LeftArm'),
        'LeftHand': (wr, (wr[0] + .01, wr[1] - .01, wr[2] - .1 * ar), 'LeftForeArm'),
        'LeftUpLeg': ((.075, .0, .39), (.1, -.03, .21), 'Hips'),
        'LeftLeg': ((.1, -.03, .21), (.1, .0, .075), 'LeftUpLeg'),
        'LeftFoot': ((.1, .0, .075), (.105, -.08, .03), 'LeftLeg'),
        'LeftToeBase': ((.105, -.08, .03), (.105, -.15, .03), 'LeftFoot'),
    }
    for k in list(bones):
        if k.startswith('Left'):
            h, t, p = bones[k]; bones['Right' + k[4:]] = ((-h[0], h[1], h[2]), (-t[0], t[1], t[2]), p.replace('Left', 'Right') if p else p)
    def overlay(P, col, own):
        fam_ = own['fam']; Tn = np.array(T)
        fe = own['tint'] > .5
        n = noise3(P, 55, 7); col[fe] *= (1 + .035 * n[fe])[:, None]
        hd_ = fam_ == 'body'
        # face mask: round patches round the eyes running into the muzzle, on the front of the head
        q = (P - hc) / hd
        d1 = np.hypot(np.abs(q[:, 0]) - .064, q[:, 2] - .03)
        m = ((d1 < .085) | ((np.abs(q[:, 0]) < .1) & (q[:, 2] < .0) & (q[:, 2] > -.14))) & (q[:, 1] < -.07) & hd_ & (P[:, 2] > .66)
        col[m] = Tn
        # belly
        mb = (((P[:, 0] / (.105 * b)) ** 2 + ((P[:, 2] - .5) / .13) ** 2) < 1) & hd_ & (P[:, 1] < -.045 * b) & (P[:, 2] < .66)
        col[mb] = col[mb] * .25 + Tn * .75
        # inner ears
        for sgn, fam_n in ((1, 'earL'), (-1, 'earR')):
            e = fam_ == fam_n
            if e.any():
                ce = hc + np.array((.195 * sgn, -.03, .02)) * hd
                me_ = e & (np.linalg.norm((P - ce) / (np.array((.06, .03, .055)) * hd), axis=1) < 1)
                col[me_] = Tn * .9
        # nostrils and a smile on the muzzle
        mz = hd_ & (P[:, 1] < hc[1] - .17 * hd)
        for sx in (-.022, .022):
            nm = mz & (np.hypot(P[:, 0] - sx * hd, P[:, 2] - (hc[2] - .035 * hd)) < .011 * hd)
            col[nm] = hexc('#3a2218')
        x = P[:, 0] / hd; zc = hc[2] - .085 * hd + 7 * x * x * hd
        sm = mz & (np.abs(P[:, 2] - zc) < .006 * hd) & (np.abs(x) < .062)
        col[sm] = hexc('#4a2a1c')
        return col
    return dict(fam=fam, bones=bones, overlay=overlay, eyes=el_, kind='ape')

# ---------------------------------------------------------------- hats and things (added to a species' families)
GOLD = hexc('#ffc93a')
def crown(s=1.0, gem='#e8344a', lift=.8):
    def add(fam, hc, hr):
        top = hc + (0, 0, hr[2] * lift); rM = hr[0] * .68 * s
        ang = np.radians([0, 60, 120, 180, 240, 300])
        fam['crown'] = [Part(C, 'Head', GOLD, k=0, a=top - (0, 0, .015 * s), b=top + (0, 0, .03 * s), ra=rM + .012 * s, rb=rM + .004 * s),
                        Part(C, 'Head', GOLD, k=0, sub=True, a=top - (0, 0, .05 * s), b=top + (0, 0, .2 * s), ra=rM - .012 * s, rb=rM - .012 * s)] + [
            Part(C, 'Head', GOLD, k=.01, a=top + (np.sin(a) * rM, -np.cos(a) * rM, .02 * s), b=top + (np.sin(a) * rM * 1.05, -np.cos(a) * rM * 1.05, .12 * s), ra=.03 * s, rb=.008)
            for a in ang]
        fam['tips'] = [Part(E, 'Head', GOLD, k=0 if i == 0 else .001, c=top + (np.sin(a) * rM * 1.05, -np.cos(a) * rM * 1.05, .125 * s), r=(.017 * s,) * 3) for i, a in enumerate(ang)]
        fam['gems'] = [Part(E, 'Head', hexc(gem), k=0, c=top + (np.sin(a) * (rM + .012 * s), -np.cos(a) * (rM + .012 * s), .008 * s), r=(.019 * s, .019 * s, .019 * s)) for a in ang]
    return add
def helmet(col='#5a7a32', s=1.0, visor=False):
    def add(fam, hc, hr):
        r = hr * np.array((1.12, 1.12, .95)) * s; c = hc + (0, .02, hr[2] * .42)
        fam['helmet'] = [Part(E, 'Head', hexc(col), k=0, c=c, r=r),
                         Part(E, 'Head', hexc(col), k=.01, sub=True, c=c + (0, -.02, -r[2] * .95), r=r * (1.4, 1.4, 1.02))]
        fam['brim'] = [Part('tor', 'Head', hexc(col), k=0, c=c + (0, 0, r[2] * .05), rM=r[0] * .98, rm=.016 * s, R=rot(-8, 0, 0))]
        if visor: fam['visor'] = [Part(E, 'Head', hexc('#7fd3ff'), k=0, c=c + (0, -r[1] * .9, r[2] * .32), r=(r[0] * .62, .018, r[2] * .16), R=rot(-30, 0, 0))]
    return add
def bow(col='#ff5fa8', s=1.0):
    def add(fam, hc, hr):
        top = hc + (hr[0] * .45, .02, hr[2] * .92)
        fam['bow'] = [Part(E, 'Head', hexc(col), k=0, c=top, r=(.028 * s, .026 * s, .028 * s))] + [
            Part(E, 'Head', hexc(col), k=.015, c=top + (sx * .055 * s, 0, .012 * s), r=(.055 * s, .024 * s, .04 * s), R=rot(0, sx * -18, 0)) for sx in (-1, 1)]
    return add
def goggles(rim='#ff7a1a', lens='#8fe3ff', s=1.0):
    def add(fam, hc, hr):
        for sx, nm in ((1, 'gogL'), (-1, 'gogR')):
            c = hc + (sx * hr[0] * .36, -hr[1] * .72, hr[2] * .62)
            fam[nm] = [Part('tor', 'Head', hexc(rim), k=0, c=c, rM=.036 * s, rm=.012 * s, R=rot(-62, 0, 0)),
                       Part(E, 'Head', hexc(lens), k=.006, c=c + (0, .004, 0), r=(.034 * s, .012 * s, .034 * s), R=rot(-62, 0, 0))]
        fam['strap'] = [Part('tor', 'Head', hexc('#2b2b2b'), k=0, c=hc + (0, .0, hr[2] * .5), rM=hr[0] * .97, rm=.01 * s, R=rot(-24, 0, 0))]
    return add
def pirate(s=1.0):
    def add(fam, hc, hr):
        top = hc + (0, .0, hr[2] * .82)
        fam['hat'] = [Part(E, 'Head', hexc('#262229'), k=0, c=top + (0, 0, .03 * s), r=(hr[0] * 1.45, hr[1] * .55, .075 * s)),
                      Part(E, 'Head', hexc('#262229'), k=.03, c=top + (0, .0, .07 * s), r=(hr[0] * .8, hr[1] * .52, .09 * s))]
        fam['trim'] = [Part('tor', 'Head', GOLD, k=0, c=top + (0, 0, .035 * s), rM=hr[0] * .82, rm=.012 * s)]
    return add
def headband(col='#e23b2e', s=1.0):
    def add(fam, hc, hr):
        c = hc + (0, .0, hr[2] * .45)
        fam['band'] = [Part('tor', 'Head', hexc(col), k=0, c=c, rM=hr[0] * .99, rm=.02 * s, R=rot(-6, 0, 0))] + [
            Part(C, 'Head', hexc(col), k=.01, a=c + (sx * .03, hr[1] * .95, 0), b=c + (sx * .09, hr[1] * 1.45, -.09), ra=.022 * s, rb=.012) for sx in (-1, 1)]
    return add
def armour(col='#c9d3dc', s=1.0):
    def add(fam, hc, hr):
        helmet(col, s, visor=True)(fam, hc, hr)
        fam['plate'] = [Part(E, ('Spine1', 'Spine2'), hexc(col), k=0, c=(0, -.175, .39), r=(.115, .045, .105), R=rot(-12, 0, 0))]
    return add

def gorilla(fur='#3d3936', face='#8c8078', extra=None):
    return monkey(fur=fur, face=face, build=1.4, arms=1.4, head=.92, extra=extra)

SPECIES = {
    # walkers and big ones
    'hen': lambda: bird('hen'),
    'monkey': lambda: monkey(),
    'chick': lambda: bird('chick', feather='#ffd84a', beak='#ff9f1a', legs='#ff9f1a'),
    'rooster': lambda: bird('rooster', feather='#c2562a', neck='#f0a43a', tailc='#1f3a34', comb='#e3262a'),
    'gorilla': lambda: gorilla(),
    # bosses
    'bananaking': lambda: gorilla(fur='#4a4440', face='#9a8d84', extra=crown(1.2)),
    'turbochick': lambda: bird('chick', feather='#ffd84a', beak='#ff9f1a', legs='#ff9f1a', extra=goggles()),
    'captaincoconut': lambda: monkey(fur='#7a4a26', extra=pirate()),
    'generalcluck': lambda: bird('rooster', feather='#f2efe6', neck='#f2efe6', tailc='#2c2c32', comb='#e3262a', extra=helmet()),
    'motherhen': lambda: bird('hen', feather='#fbf7ee', extra=bow()),
    'roborooster': lambda: bird('rooster', feather='#8a5a3a', neck='#d9a046', tailc='#2a4a6a', comb='#e3262a', extra=armour()),
    'greatape': lambda: gorilla(fur='#5a3a22', face='#a07a5a', extra=headband()),
    'kingcluck': lambda: bird('rooster', feather='#f0b43c', neck='#ffd76a', tailc='#7a2fa8', comb='#e3262a', extra=crown(.95)),
}
