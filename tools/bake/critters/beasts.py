# Silly Tide's barnyard bosses: a pig, a goat, a sheep, a cow and a bull standing up on their back legs (round bodies,
# short legs, arms that end in hooves) with the 'beast' clips below, and a turkey (a hen with a fan tail and a pilgrim
# hat, on the bird clips). Importing this module adds them to species.SPECIES and their clips to anim.CLIPS['beast'].
# Axes as in species.py: Blender Z up, the animal faces -Y, its left is +X.
import math
import numpy as np
from mathutils import Vector
from sdf import Part, mirror, rot, noise3
from species import SPECIES, hexc, eyes, both, tail_curve, bird, GOLD, E, C
from anim import CLIPS, pitch, roll, yaw, q, seg, pulse, S, Cs, TAU, sided, ape_legs, ape_tail, ape_hit, ape_death

MINT = {'horn': 260, 'snout': 160, 'muzzle': 240, 'hat': 220, 'band': 160, 'ring': 160, 'bell': 180, 'beard': 120,
        'spike': 160, 'tuft': 120, 'buckle': 60, 'snood': 90, 'collar': 160, 'scarf': 160, 'chest': 60}

def beast(skin, hooves='#3b2c24', build=1.0, arms=1.0, hz=.84, face=None, tail=None, belly=None, paint=None, extra=None):
    """an upright cartoon barnyard animal. face(fam, hc) adds the head (into fam['body'], so it melts into the neck, and
    its own families) and returns the eye list; tail = (path of 7 points, (radius at the root, at the tip), colour,
    tuft colour or None): Tail1-3 ride it. belly: a lighter patch down the front. paint(P, col, own): markings."""
    K = hexc(skin); Hf = hexc(hooves); b, ar = build, arms
    hc = np.array((0, -.045, hz))
    sh = np.array((.165 * b, .0, .63)); el = sh + (.05 * ar, .0, -.13); wr = el + (.02 * ar, -.05, -.11)
    fam = {}
    fam['body'] = [
        Part(E, ('Hips', 'Spine'), K, tint=1, k=0, c=(0, .0, .45), r=(.175 * b, .155 * b, .175)),  # the round belly
        Part(E, ('Spine1', 'Spine2'), K, tint=1, k=.07, c=(0, .005, .6), r=(.185 * b, .14 * b, .125)),  # chest and shoulders
        Part(C, ('Spine2', 'Neck'), K, tint=1, k=.05, a=(0, 0, .64), b=(0, -.025, hz - .08), ra=.095 * b, rb=.085),
    ] + both([
        Part(C, 'LeftArm', K, tint=1, k=.04, a=sh, b=el, ra=.062 * ar, rb=.054 * ar),
        Part(C, 'LeftForeArm', K, tint=1, k=.02, a=el, b=wr, ra=.054 * ar, rb=.05 * ar),
        Part(C, 'LeftUpLeg', K, tint=1, k=.05, a=(.085, .0, .36), b=(.1, -.015, .2), ra=.08, rb=.065),
        Part(C, 'LeftLeg', K, tint=1, k=.02, a=(.1, -.015, .2), b=(.1, .0, .085), ra=.065, rb=.058),
    ])
    hand = [Part('box', 'LeftHand', Hf, k=0, c=wr + (.003, -.006, -.045), b=(.05 * ar, .05 * ar, .045 * ar), rr=.035 * ar)]
    foot = [Part('box', 'LeftFoot', Hf, k=0, c=(.1, -.03, .042), b=(.062, .075, .042), rr=.032)]
    fam['handL'] = hand; fam['handR'] = mirror(hand); fam['footL'] = foot; fam['footR'] = mirror(foot)
    el_ = face(fam, hc)
    tp, trad, tcol, tuft = tail
    tp = [np.array(p, float) for p in tp]
    fam['tail'] = tail_curve(tp, hexc(tcol), trad, ['Tail1', 'Tail2', 'Tail3'])
    if tuft:  # a tassel on the end
        d = tp[-1] - tp[-2]; d /= np.linalg.norm(d)
        fam['tail'] += [Part(C, 'Tail3', hexc(tuft), k=.01, a=tp[-1] - d * .01, b=tp[-1] + d * .07, ra=.032, rb=.012)]
    if extra: extra(fam, hc)
    bones = {
        'Hips': ((0, .0, .36), (0, .0, .45), None),
        'Spine': ((0, .0, .45), (0, .0, .52), 'Hips'),
        'Spine1': ((0, .0, .52), (0, .0, .58), 'Spine'),
        'Spine2': ((0, .0, .58), (0, .0, .65), 'Spine1'),
        'Neck': ((0, .0, .65), (0, -.025, hz - .09), 'Spine2'),
        'Head': ((0, -.025, hz - .09), (0, -.04, hz + .17), 'Neck'),
        'HeadTop_End': ((0, -.04, hz + .17), (0, -.04, hz + .22), 'Head'),
        'Tail1': (tuple(tp[0]), tuple(tp[2]), 'Hips'), 'Tail2': (tuple(tp[2]), tuple(tp[4]), 'Tail1'), 'Tail3': (tuple(tp[4]), tuple(tp[6]), 'Tail2'),
        'LeftShoulder': ((.06, .0, .63), tuple(sh), 'Spine2'),
        'LeftArm': (tuple(sh), tuple(el), 'LeftShoulder'),
        'LeftForeArm': (tuple(el), tuple(wr), 'LeftArm'),
        'LeftHand': (tuple(wr), tuple(wr + (.005, -.01, -.09)), 'LeftForeArm'),
        'LeftUpLeg': ((.085, .0, .36), (.1, -.015, .2), 'Hips'),
        'LeftLeg': ((.1, -.015, .2), (.1, .0, .085), 'LeftUpLeg'),
        'LeftFoot': ((.1, .0, .085), (.1, -.07, .03), 'LeftLeg'),
        'LeftToeBase': ((.1, -.07, .03), (.1, -.11, .03), 'LeftFoot'),
    }
    for k in list(bones):
        if k.startswith('Left'):
            h, t, p = bones[k]; bones['Right' + k[4:]] = ((-h[0], h[1], h[2]), (-t[0], t[1], t[2]), p.replace('Left', 'Right') if p else p)
    Bc = hexc(belly) if belly else None
    def overlay(P, col, own):
        f = own['fam']; fe = own['tint'] > .5
        n = noise3(P, 50, 5); col[fe] *= (1 + .03 * n[fe])[:, None]
        bd = f == 'body'
        if Bc is not None:  # a lighter belly and chest
            mb = bd & (((P[:, 0] / (.125 * b)) ** 2 + ((P[:, 2] - .49) / .17) ** 2) < 1) & (P[:, 1] < -.06 * b)
            col[mb] = col[mb] * .2 + np.array(Bc) * .8
        hv = np.isin(f, ['footL', 'footR'])  # each hoof split down the front
        if hv.any():
            m = hv & (np.abs(np.abs(P[:, 0]) - .1) < .006) & (P[:, 1] < -.06)
            col[m] *= .55
        if paint: col = paint(P, col, own, hc)
        return col
    return dict(fam=fam, bones=bones, overlay=overlay, eyes=el_, kind='beast', mint=dict(MINT), res={'ringL': .5, 'ring': .5})

def snout_holes(P, col, own, fam, c, dx, r, depth_y, colour='#5a2730'):
    """two nostrils on the front of a snout or muzzle centred at c"""
    m = own['fam'] == fam
    if not m.any(): return col
    for sx in (-dx, dx):
        h = m & ((((P[:, 0] - c[0] - sx) / r[0]) ** 2 + ((P[:, 2] - c[2]) / r[1]) ** 2) < 1) & (P[:, 1] < depth_y)
        col[h] = hexc(colour)
    return col

# ---------------------------------------------------------------- BOSS HOG: a pink pig in a straw hat, splashed in mud
PIG = '#f5a8b8'
def pig_face(fam, hc):
    K = hexc(PIG)
    fam['body'] += [Part(E, 'Head', K, tint=1, k=.05, c=hc, r=(.19, .17, .165)),
                    Part(E, 'Head', K, tint=1, k=.05, c=hc + (0, -.06, -.075), r=(.165, .12, .1))]  # chubby cheeks
    fam['snout'] = [Part(E, 'Head', hexc('#f08ca2'), k=0, c=hc + (0, -.2, -.045), r=(.085, .05, .066))]
    ear = [Part(E, 'Head', K, tint=1, k=0, c=hc + (.15, -.035, .1), r=(.072, .022, .085), R=rot(48, 40, 0))]
    fam['earL'] = ear; fam['earR'] = mirror(ear)
    ef, el = eyes(hc + (.068, -.152, .045), (.04, .03, .046), look=(.12, -1, .14), pupil=.5)
    fam.update(ef)
    top = hc + (0, .01, .15); straw = hexc('#efc865')
    fam['hat'] = [Part(E, 'Head', straw, k=0, c=top, r=(.29, .27, .022), R=rot(-7, 6, 0)),
                  Part(C, 'Head', straw, k=.025, a=top + (0, 0, -.01), b=top + (0, .012, .1), ra=.13, rb=.112)]
    fam['band'] = [Part('tor', 'Head', hexc('#d8432f'), k=0, c=top + (0, .004, .032), rM=.126, rm=.018)]
    return el
def pig_paint(P, col, own, hc):
    f = own['fam']; bd = f == 'body'
    n1 = noise3(P, 9, 2); n2 = noise3(P, 21, 4)
    mud = bd & ((P[:, 2] < .27 + .07 * n2) | ((n1 > .5) & (P[:, 2] < .7)))  # muddy legs and a few splats
    col[mud] = col[mud] * .15 + np.array(hexc('#8a5b3c')) * .85
    sn = f == 'snout'
    col[sn & (P[:, 1] < hc[1] - .24)] *= 1.04
    col = snout_holes(P, col, own, 'snout', hc + (0, 0, -.045), .03, (.014, .024), hc[1] - .236)
    for e in ('earL', 'earR'):  # the inside of the ear a deeper pink
        m = f == e
        if m.any():
            c0 = P[m].mean(0); col[m & (P[:, 1] < c0[1] - .006)] = hexc('#ec8299')
    return col
def pig(): return beast(PIG, hooves='#7a4c45', build=1.12, arms=1.05, face=pig_face, belly='#ffd2dc', paint=pig_paint,
                        tail=([(0, .15, .41), (0, .21, .43), (.035, .25, .47), (0, .28, .51), (-.035, .25, .48), (-.012, .22, .455), (.02, .235, .5)], (.024, .015), PIG, None))

# ---------------------------------------------------------------- BILLY GRUFF: a white goat with swept-back horns and a beard
GOAT = '#ece4d4'
def goat_face(fam, hc):
    K = hexc(GOAT)
    fam['body'] += [Part(E, 'Head', K, tint=1, k=.05, c=hc + (0, -.01, .01), r=(.135, .155, .14)),
                    Part(E, 'Head', K, tint=1, k=.05, c=hc + (0, -.15, -.06), r=(.085, .1, .075))]  # long muzzle
    fam['beard'] = [Part(C, 'Head', hexc('#cdbfa6'), k=0, a=hc + (0, -.195, -.1), b=hc + (0, -.185, -.215), ra=.036, rb=.01)]
    fam['scarf'] = [Part('tor', ('Spine2', 'Neck'), hexc('#2f7fd8'), k=0, c=(0, -.025, .7), rM=.084, rm=.022, R=rot(-12, 0, 0)),
                    Part(E, 'Spine2', hexc('#2f7fd8'), k=.02, c=(0, -.115, .655), r=(.055, .02, .055), R=rot(-25, 0, 45))]
    for side, nm in ((1, 'hornL'), (-1, 'hornR')):
        pts = [hc + (side * .05, -.04, .1), hc + (side * .07, -.01, .19), hc + (side * .1, .07, .25), hc + (side * .13, .16, .25), hc + (side * .145, .22, .2)]
        fam[nm] = tail_curve(pts, hexc('#8d806f'), (.033, .009), ['Head'])
    ear = [Part(E, 'Head', K, tint=1, k=0, c=hc + (.165, -.01, .045), r=(.085, .026, .034), R=rot(0, 24, -14))]
    fam['earL'] = ear; fam['earR'] = mirror(ear)
    ef, el = eyes(hc + (.068, -.118, .052), (.037, .03, .043), look=(.2, -1, .14), pupil=.4, iris='#e2a92e', lid=(GOAT, None, -26))
    fam.update(ef)
    return el
def goat_paint(P, col, own, hc):
    col = snout_holes(P, col, own, 'body', hc + (0, 0, -.045), .028, (.011, .016), hc[1] - .235, '#6a4f48')
    for nm in ('hornL', 'hornR'):  # ridged horns
        m = own['fam'] == nm
        if m.any(): col[m] *= (1 + .1 * np.sin(P[m, 2] * 260))[:, None]
    return col
def goat(): return beast(GOAT, hooves='#4a3d33', build=.92, arms=.95, face=goat_face, belly='#f8f4ec', paint=goat_paint,
                         tail=([(0, .13, .44), (0, .165, .46), (0, .19, .49), (0, .205, .515), (0, .21, .535), (0, .21, .55), (0, .205, .565)], (.03, .014), GOAT, None))

# ---------------------------------------------------------------- WOOLLY BULLY: a cloud of wool with a black face and curly ram horns
WOOL, SOOT = '#f5f2ea', '#3b3432'
def wool_cloud(n, c, r, rs, z0=-.86, z1=.78, seed=3):
    """a bumpy cloud of wool: n puffs spread over an ellipsoid, each riding the spine bone at its height"""
    rng = np.random.default_rng(seed); out = []
    for i in range(n):
        zz = z0 + (z1 - z0) * (i + .5) / n; rr = math.sqrt(max(0, 1 - zz * zz)); th = i * math.pi * (3 - math.sqrt(5))
        p = np.array(c) + np.array(r) * (rr * math.cos(th), rr * math.sin(th), zz)
        bone = 'Hips' if p[2] < .44 else 'Spine' if p[2] < .52 else 'Spine1' if p[2] < .6 else 'Spine2'
        out.append(Part(E, bone, hexc(WOOL), tint=1, k=.03, c=p, r=(rng.uniform(*rs),) * 3))
    return out
def sheep_face(fam, hc):
    D = hexc(SOOT)
    fam['body'] += [Part(E, 'Head', D, k=.05, c=hc + (0, -.02, -.01), r=(.125, .145, .135)),
                    Part(E, 'Head', D, k=.05, c=hc + (0, -.14, -.06), r=(.083, .082, .07))]
    fam['woolcap'] = [Part(E, 'Head', hexc(WOOL), tint=1, k=.025, c=hc + (x, y, .1 + z), r=(.058, .058, .052))
                      for x, y, z in [(0, -.04, .045), (.065, -.0, .02), (-.065, -.0, .02), (.035, .06, .025), (-.035, .06, .025), (0, -.085, .0), (.075, -.06, -.015), (-.075, -.06, -.015)]]
    for side, nm in ((1, 'hornL'), (-1, 'hornR')):  # from the top of the head, back, down round the ear and forward again
        o = hc + (side * .125, .02, .035); pts = [hc + (side * .06, -.0, .1)]
        for j in range(8):
            a = math.radians(95 - j * 40); rad = .1 - j * .008
            pts.append(o + (side * (.01 + j * .007), rad * math.cos(a), rad * math.sin(a)))
        fam[nm] = tail_curve(pts, hexc('#d9c49b'), (.045, .016), ['Head'])
    ear = [Part(E, 'Head', D, k=0, c=hc + (.14, -.05, -.005), r=(.07, .024, .03), R=rot(0, 28, -26))]
    fam['earL'] = ear; fam['earR'] = mirror(ear)
    ef, el = eyes(hc + (.06, -.115, .045), (.037, .03, .043), look=(.16, -1, .16), pupil=.46, lid=(SOOT, None, -18))
    fam.update(ef)
    fam['wool'] = wool_cloud(54, (0, .005, .5), (.2, .18, .2), (.065, .088)) + both(
        [Part(E, 'LeftArm', hexc(WOOL), tint=1, k=.025, c=(.2, .0, .6 - .035 * i), r=(.055,) * 3) for i in range(3)] +
        [Part(E, 'LeftUpLeg', hexc(WOOL), tint=1, k=.025, c=(.095 + .005 * i, -.005 * i, .33 - .04 * i), r=(.068,) * 3) for i in range(3)])
    fam['scarf'] = [Part('tor', ('Spine2', 'Neck'), hexc('#e2402f'), k=0, c=(0, -.025, .705), rM=.088, rm=.024, R=rot(-12, 0, 0)),
                    Part(E, 'Spine2', hexc('#e2402f'), k=.02, c=(0, -.12, .66), r=(.06, .02, .06), R=rot(-25, 0, 45))]
    return el
def sheep_paint(P, col, own, hc):
    f = own['fam']
    w = np.isin(f, ['wool', 'woolcap'])
    if w.any(): col[w] *= (.93 + .07 * np.clip((noise3(P[w], 60, 8) + 1) * .5, 0, 1))[:, None]  # curly shading
    col = snout_holes(P, col, own, 'body', hc + (0, 0, -.045), .026, (.01, .014), hc[1] - .215, '#1d1817')
    for nm in ('hornL', 'hornR'):
        m = f == nm
        if m.any(): col[m] *= (1 + .09 * np.sin(np.linalg.norm(P[m] - hc, axis=1) * 240))[:, None]
    return col
def sheep(): return beast(SOOT, hooves='#1e1918', build=1.0, arms=.95, face=sheep_face, paint=sheep_paint,
                          tail=([(0, .15, .43), (0, .18, .45), (0, .2, .47), (0, .215, .49), (0, .225, .5), (0, .23, .51), (0, .235, .52)], (.05, .04), WOOL, None))

# ---------------------------------------------------------------- MOOZILLA: a huge black-and-white cow with a bell, and dino spikes
COW = '#f8f6f0'
def cow_face(fam, hc):
    K = hexc(COW)
    fam['body'] += [Part(E, 'Head', K, tint=1, k=.05, c=hc + (0, -.01, .01), r=(.16, .16, .15))]
    fam['muzzle'] = [Part(E, 'Head', hexc('#f3abb4'), k=0, c=hc + (0, -.155, -.07), r=(.128, .095, .085))]
    for side, nm in ((1, 'hornL'), (-1, 'hornR')):
        fam[nm] = tail_curve([hc + (side * .09, -.0, .1), hc + (side * .16, -.0, .15), hc + (side * .19, -.03, .21)], hexc('#efe5cc'), (.03, .011), ['Head'])
    ear = [Part(E, 'Head', K, tint=1, k=0, c=hc + (.18, .0, .045), r=(.085, .03, .042), R=rot(0, 16, -18))]
    fam['earL'] = ear; fam['earR'] = mirror(ear)
    ef, el = eyes(hc + (.066, -.13, .055), (.042, .033, .049), look=(.12, -1, .16), pupil=.52)
    fam.update(ef)
    fam['tuft'] = [Part(E, 'Head', hexc('#2b2624'), k=.02, c=hc + (x, -.06, .13 + z), r=(.04, .035, .03)) for x, z in [(0, .02), (.04, 0), (-.04, 0)]]
    fam['collar'] = [Part('tor', ('Spine2', 'Neck'), hexc('#d33a2c'), k=0, c=(0, -.025, .7), rM=.098, rm=.018, R=rot(-10, 0, 0))]
    fam['bell'] = [Part(C, 'Spine2', GOLD, k=0, a=(0, -.125, .675), b=(0, -.135, .6), ra=.026, rb=.05),
                   Part(E, 'Spine2', hexc('#b8862a'), k=.004, c=(0, -.137, .59), r=(.018,) * 3)]
    return el
def cow_extra(fam, hc):  # soft green dino spikes down its back: it's MOOZILLA
    fam['spikes'] = [Part(C, bone, hexc('#7cc96e'), k=.01, a=(0, y, z), b=(0, y + .08 + .02 * s, z + .03), ra=.042 * s, rb=.006)
                     for bone, y, z, s in [('Spine2', .125, .69, .9), ('Spine2', .15, .62, 1.05), ('Spine1', .16, .54, 1.1), ('Spine', .16, .46, 1.0), ('Hips', .15, .38, .85)]]
def cow_paint(P, col, own, hc):
    f = own['fam']; bd = f == 'body'
    n = noise3(P, 6.5, 11) + .35 * noise3(P, 17, 12)
    sp = bd & (n > .32) & ~((P[:, 2] > hc[2] - .07) & (P[:, 1] < hc[1] - .1))  # big black patches, none across the face
    col[sp] = hexc('#2b2624')
    col = snout_holes(P, col, own, 'muzzle', hc + (0, 0, -.06), .045, (.016, .024), hc[1] - .235, '#7a3040')
    for e in ('earL', 'earR'):
        m = f == e
        if m.any(): c0 = P[m].mean(0); col[m & (P[:, 1] < c0[1] - .008)] = hexc('#f3abb4')
    return col
def cow(): return beast(COW, hooves='#3a2f2a', build=1.22, arms=1.12, face=cow_face, paint=cow_paint, extra=cow_extra,
                        tail=([(0, .14, .43), (0, .2, .41), (0, .24, .35), (0, .26, .29), (0, .27, .24), (0, .27, .2), (0, .265, .17)], (.02, .013), COW, '#2b2624'))

# ---------------------------------------------------------------- THE BULLDOZER: a big brown bull, wide horns and a nose ring
BULL = '#6e4128'
def bull_face(fam, hc):
    K = hexc(BULL)
    fam['body'] += [Part(E, 'Head', K, tint=1, k=.05, c=hc + (0, -.02, -.005), r=(.165, .155, .145))]
    fam['muzzle'] = [Part(E, 'Head', hexc('#c99f7a'), k=0, c=hc + (0, -.15, -.07), r=(.132, .095, .085))]
    for side, nm in ((1, 'hornL'), (-1, 'hornR')):
        pts = [hc + (side * .1, -.01, .085), hc + (side * .2, -.0, .1), hc + (side * .28, -.03, .16), hc + (side * .3, -.08, .24)]
        fam[nm] = tail_curve(pts, hexc('#f2ead4'), (.042, .011), ['Head'])
    fam['ring'] = [Part('tor', 'Head', GOLD, k=0, c=hc + (0, -.245, -.11), rM=.032, rm=.0075, R=rot(90, 0, 0))]
    ear = [Part(E, 'Head', K, tint=1, k=0, c=hc + (.17, -.0, .02), r=(.08, .028, .038), R=rot(0, 22, -20))]
    fam['earL'] = ear; fam['earR'] = mirror(ear)
    ef, el = eyes(hc + (.066, -.125, .045), (.038, .03, .044), look=(.12, -1, .14), pupil=.5, lid=(BULL, None, -22))
    fam.update(ef)
    fam['tuft'] = [Part(E, 'Head', hexc('#3e2416'), k=.02, c=hc + (x, -.04, .135 + z), r=(.042, .036, .032)) for x, z in [(0, .015), (.045, 0), (-.045, 0)]]
    return el
def bull_extra(fam, hc):
    fam['body'] += [Part(E, 'Spine2', hexc(BULL), tint=1, k=.07, c=(0, .07, .68), r=(.2, .11, .09))]  # the hump
def bull_paint(P, col, own, hc):
    f = own['fam']
    col = snout_holes(P, col, own, 'muzzle', hc + (0, 0, -.06), .046, (.016, .022), hc[1] - .235, '#4a2a22')
    for nm in ('hornL', 'hornR'):  # dark tips
        m = f == nm
        if m.any():
            tip = hc + ((1 if nm == 'hornL' else -1) * .3, -.08, .24)
            col[m & (np.linalg.norm(P - tip, axis=1) < .06)] = hexc('#4a3b30')
    return col
def bull(): return beast(BULL, hooves='#2a211d', build=1.3, arms=1.25, face=bull_face, belly='#8a5a3a', paint=bull_paint, extra=bull_extra,
                         tail=([(0, .14, .43), (0, .2, .41), (0, .24, .35), (0, .26, .29), (0, .27, .24), (0, .27, .2), (0, .265, .17)], (.02, .013), BULL, '#3e2416'))

# ---------------------------------------------------------------- THE GOBBLER: a turkey, fan tail up, in a pilgrim hat
TURKEY = '#6b4a2e'
FAN = np.array((0, .2, .4))
def turkey_extra(fam, hc, hr):
    fam.pop('comb', None)
    R_ = hexc('#d9312b')
    fam['wattle'] = [Part(E, 'Head', R_, k=.012 if i else 0, c=hc + (sx, -.083, -.08), r=(.017, .021, .046)) for i, sx in enumerate((.012, -.012))]
    fam['snood'] = [Part(C, 'Head', R_, k=0, a=hc + (0, -.07, .045), b=hc + (.014, -.165, -.07), ra=.015, rb=.011)]
    fan = []
    for th in np.linspace(-80, 80, 11):
        L = .31 - .03 * abs(th) / 80; R = rot(-12, th, 0); d = R @ np.array((0, 0, 1.))
        fan.append(Part(E, 'Tail1', hexc(TURKEY), tint=1, k=.008, c=FAN + d * L * .55, r=(.044, .013, L * .55), R=R))
    fam['tail'] = fan
    top = hc + (0, .005, hr[2] * .78); BLK = hexc('#25212a')
    fam['hat'] = [Part(E, 'Head', BLK, k=0, c=top, r=(.13, .125, .013)), Part(C, 'Head', BLK, k=.01, a=top, b=top + (0, 0, .12), ra=.072, rb=.064)]
    fam['band'] = [Part('tor', 'Head', hexc('#f1e6cf'), k=0, c=top + (0, 0, .024), rM=.071, rm=.011)]
    fam['buckle'] = [Part('box', 'Head', GOLD, k=0, c=top + (0, -.074, .024), b=(.022, .006, .016), rr=.004)]
    fam['chest'] = [Part(C, 'Spine1', BLK, k=0, a=(0, -.195, .37), b=(0, -.205, .28), ra=.016, rb=.006)]  # a turkey's beard
def gobbler():
    spec = bird('hen', feather=TURKEY, neck='#a9c7dc', comb='#d9312b', beak='#e8b84a', legs='#d9925a', extra=turkey_extra)
    base = spec['overlay']
    def overlay(P, col, own):
        col = base(P, col, own)
        t = own['fam'] == 'tail'
        if t.any():  # each fan feather banded dark, then tipped cream
            r = np.linalg.norm(P[t] - FAN, axis=1); c = col[t]
            c[r > .235] = hexc('#2b1d14'); c[r > .262] = hexc('#efe0bc'); col[t] = c
        w = np.isin(own['fam'], ['wingL', 'wingR'])
        if w.any(): col[w] *= (1 + .12 * (np.sin(P[w, 2] * 140) > .6))[:, None]  # barred wings
        return col
    spec['overlay'] = overlay; spec['mint'] = dict(MINT)
    return spec

# ---------------------------------------------------------------- the beast clips (hit and death are the apes')
def beast_walk(t, T=.7):
    """a heavy waddle: a big side-to-side rock, short arm swings"""
    ph = TAU * t / T; P = {}
    ape_legs(P, ph, 22, 30)
    for side, o in (('Left', math.pi), ('Right', 0)):
        s = S(ph + o)
        P[side + 'Arm'] = q(pitch(20 * s), roll(sided(side, -10)))
        P[side + 'ForeArm'] = pitch(-28 - 8 * max(0, -s))
    P['Hips'] = q(roll(7 * S(ph)), pitch(2)); P['Spine1'] = q(yaw(5 * S(ph)), roll(-3 * S(ph)))
    P['Head'] = q(roll(-5 * S(ph)), pitch(-2 + 3 * S(2 * ph)))
    ape_tail(P, ph / 1.5)
    P['_loc'] = Vector((0, 0, .022 * abs(Cs(ph)) - .006))
    return P

def beast_run(t, T=.42):
    """a charge: leaning in with its head down, arms pumping"""
    ph = TAU * t / T; P = {}
    ape_legs(P, ph, 40, 55)
    for side, o in (('Left', math.pi), ('Right', 0)):
        s = S(ph + o)
        P[side + 'Arm'] = q(pitch(-20 + 45 * s), roll(sided(side, -12)))
        P[side + 'ForeArm'] = pitch(-60 - 15 * s)
    P['Hips'] = q(pitch(22), roll(5 * S(ph))); P['Spine1'] = q(pitch(8), yaw(5 * S(ph))); P['Neck'] = pitch(8); P['Head'] = pitch(-4 + 4 * S(2 * ph))
    ape_tail(P, ph, 1.8)
    P['_loc'] = Vector((0, 0, .04 * abs(S(ph)) - .02))
    return P

def beast_pound(t, T=.8):
    """both hooves up over its head, then down on the ground: one pound a loop, landing at t = 0"""
    u = (t / T) % 1; P = {}
    ape_legs(P, 0, 0, 0)
    up = seg(u, .08, .5) * (1 - seg(u, .76, .97))  # raise, hold, then down fast
    hit = 1 - seg(u, 0, .16)  # the jolt as it lands
    for side in ('Left', 'Right'):
        P[side + 'Arm'] = q(pitch(-40 - 125 * up), roll(sided(side, -16 + 8 * up)))
        P[side + 'ForeArm'] = pitch(-20 - 30 * up)
    P['Hips'] = pitch(12 * hit - 6 * up); P['Spine1'] = pitch(16 * hit - 10 * up); P['Head'] = pitch(-10 * up + 6 * hit)
    ape_tail(P, u * TAU, 1.2)
    P['_loc'] = Vector((0, -.02 * hit, -.035 * hit + .015 * up))
    return P

def beast_roar(t, D=1.6):
    """rears back with its hooves up, stamps its feet and tosses its head"""
    P = {}; up = seg(t, 0, .25) * (1 - seg(t, 1.3, D))
    st = t * TAU * 2.6
    for side, o in (('Left', 0), ('Right', math.pi)):
        lift = max(0, S(st + o)) * up
        P[side + 'UpLeg'] = pitch(-34 * lift); P[side + 'Leg'] = pitch(46 * lift); P[side + 'Foot'] = pitch(-14 * lift)
        P[side + 'Arm'] = q(pitch(-115 * up + 14 * S(st * 2 + o)), roll(sided(side, -32 * up)))
        P[side + 'ForeArm'] = pitch(-35 * up)
    P['Hips'] = pitch(-9 * up); P['Spine1'] = pitch(-11 * up); P['Neck'] = pitch(-8 * up)
    P['Head'] = q(pitch(-12 * up), roll(14 * up * S(t * 14)))
    ape_tail(P, t * 3, 1.6)
    P['_loc'] = Vector((0, 0, .015 * up * abs(S(st))))
    return P

CLIPS['beast'] = {'walk': (beast_walk, .7, True), 'run': (beast_run, .42, True), 'punch': (beast_pound, .8, True),
                  'hit': (ape_hit, .5, False), 'death': (ape_death, 1.6, False), 'roar': (beast_roar, 1.6, False)}

SPECIES.update({'bosshog': pig, 'billygruff': goat, 'woollybully': sheep, 'moozilla': cow, 'bulldozer': bull, 'gobbler': gobbler})
