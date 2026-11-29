# The Silly Tide squad: a cartoon kid in a cap, T-shirt, shorts and sneakers who holds a toy blaster (toys.py), and the
# hero (spiky hair, a headband and a cape). Importing this module adds 'kid' and 'kidhero' to species.SPECIES and their
# clips to anim.CLIPS['kid']. Axes as in species.py: Blender Z up, the kid faces -Y, its left is +X.
# The arms are posed by a two-bone IK onto grip points that ride with the chest, so the blaster (which the bake fixes in
# the right hand from each clip's first frame) stays steady and the left hand stays on it.
import math
import numpy as np
from mathutils import Quaternion, Vector
from sdf import Part, mirror, rot, noise3
from species import SPECIES, hexc, eyes, both, E, C
from anim import CLIPS, pitch, roll, yaw, q, seg, S, Cs, TAU, sided

SKIN, DENIM, SHIRT, HAIR = hexc('#f6c39c'), hexc('#3d63b8'), hexc('#f0f0f0'), hexc('#6a4024')
SHOE, SOLE, SOCK, CAPE, BLOND = hexc('#f7f7f7'), hexc('#3a3d46'), hexc('#ffffff'), hexc('#e8322f'), hexc('#f2b632')
HC = np.array((0, -.005, .80)); HR = np.array((.135, .125, .13))  # the head: big, it's a cartoon kid

# where the hands hold the toy at the stance (chest turned 20 degrees to the right, head turned back to the front):
# the right palm on the grip, the left palm under the barrel. toys.py puts each toy's front grip this far ahead.
GRIP_R = np.array((-.075, -.09, .535)); GRIP_L = GRIP_R + (0, -.13, .01)
POLE_R = np.array((-.55, .45, -.7)); POLE_L = np.array((.75, .1, -.65))  # which way the elbows point

def kid_bones(hero=False):
    B = {
        'Hips': ((0, 0, .42), (0, 0, .47), None),
        'Spine': ((0, 0, .47), (0, 0, .52), 'Hips'),
        'Spine1': ((0, 0, .52), (0, 0, .58), 'Spine'),
        'Spine2': ((0, 0, .58), (0, 0, .645), 'Spine1'),
        'Neck': ((0, 0, .645), (0, -.005, .69), 'Spine2'),
        'Head': ((0, -.005, .69), (0, -.01, .93), 'Neck'),
        'HeadTop_End': ((0, -.01, .93), (0, -.01, .97), 'Head'),
        'LeftShoulder': ((.03, 0, .625), (.105, 0, .63), 'Spine2'),
        'LeftArm': ((.105, 0, .63), (.19, 0, .505), 'LeftShoulder'),
        'LeftForeArm': ((.19, 0, .505), (.262, -.005, .385), 'LeftArm'),
        'LeftHand': ((.262, -.005, .385), (.282, -.01, .345), 'LeftForeArm'),
        'LeftHandMiddle1': ((.278, -.009, .353), (.287, -.011, .33), 'LeftHand'),  # the knuckles: the bake grips the toy between wrist and knuckles
        'LeftUpLeg': ((.062, 0, .405), (.065, 0, .225), 'Hips'),
        'LeftLeg': ((.065, 0, .225), (.065, .005, .065), 'LeftUpLeg'),
        'LeftFoot': ((.065, .005, .065), (.065, -.06, .02), 'LeftLeg'),
        'LeftToeBase': ((.065, -.06, .02), (.065, -.1, .02), 'LeftFoot'),
    }
    for k in list(B):
        if k.startswith('Left'):
            h, t, p = B[k]; B['Right' + k[4:]] = ((-h[0], h[1], h[2]), (-t[0], t[1], t[2]), p.replace('Left', 'Right') if p else p)
    if hero:
        B['Cape'] = ((0, .09, .635), (0, .118, .47), 'Spine2'); B['Cape1'] = ((0, .118, .47), (0, .145, .3), 'Cape')
    return B

def kid(hero=False):
    hc, hr = HC, HR
    fam = {}
    # T-shirt (takes the per-kid colour): chest, belly and short sleeves
    fam['shirt'] = [
        Part(E, ('Spine1', 'Spine2'), SHIRT, tint=1, k=0, c=(0, 0, .575), r=(.118, .084, .098)),
        Part(E, ('Hips', 'Spine'), SHIRT, tint=1, k=.05, c=(0, -.004, .475), r=(.113, .086, .092)),
    ] + both([Part(C, ('LeftShoulder', 'LeftArm'), SHIRT, tint=1, k=.03, a=(.094, 0, .646), b=(.146, 0, .57), ra=.047, rb=.042)])
    fam['shorts'] = [Part(E, 'Hips', DENIM, k=0, c=(0, 0, .42), r=(.109, .082, .07))] + both([
        Part(C, 'LeftUpLeg', DENIM, k=.03, a=(.058, 0, .41), b=(.066, -.002, .31), ra=.05, rb=.047)])
    arm = [Part(C, 'LeftArm', SKIN, k=0, a=(.13, 0, .594), b=(.19, 0, .505), ra=.031, rb=.028),
           Part(C, 'LeftForeArm', SKIN, k=.015, a=(.19, 0, .505), b=(.262, -.005, .385), ra=.028, rb=.025),
           Part(E, 'LeftHand', SKIN, k=.012, c=(.272, -.008, .365), r=(.031, .034, .038), R=rot(0, -27, 0)),  # a fist
           Part(E, 'LeftHand', SKIN, k=.008, c=(.264, -.032, .372), r=(.014, .016, .02))]  # thumb
    fam['armL'] = arm; fam['armR'] = mirror(arm)
    leg = [Part(C, 'LeftUpLeg', SKIN, k=0, a=(.064, 0, .33), b=(.065, 0, .225), ra=.036, rb=.032),
           Part(C, 'LeftLeg', SKIN, k=.015, a=(.065, 0, .225), b=(.065, .004, .07), ra=.032, rb=.027),
           Part(C, 'LeftLeg', SOCK, k=.006, a=(.065, .003, .118), b=(.065, .004, .06), ra=.0305, rb=.029)]
    fam['legL'] = leg; fam['legR'] = mirror(leg)
    shoe = [Part(E, 'LeftFoot', SHOE, k=0, c=(.066, -.03, .036), r=(.044, .076, .037)),
            Part(E, 'LeftFoot', SHOE, k=.02, c=(.066, .012, .05), r=(.038, .045, .042))]
    fam['shoeL'] = shoe; fam['shoeR'] = mirror(shoe)
    fam['head'] = [Part(E, 'Head', SKIN, k=0, c=hc, r=hr),
                   Part(C, 'Neck', SKIN, k=.03, a=(0, 0, .6), b=(0, -.004, .7), ra=.036, rb=.036),
                   Part(E, 'Head', SKIN, k=.012, c=hc + (0, -.128, -.018), r=(.019, .016, .016))  # nose
                   ] + both([Part(E, 'Head', SKIN, k=.012, c=hc + (.132, .008, -.01), r=(.02, .028, .036), R=rot(0, 0, -10))])  # ears
    ef, el = eyes(hc + (.047, -.108, .012), (.028, .02, .034), look=(.04, -1, .08), pupil=.5, iris='#6b4226')
    fam.update(ef)
    if not hero:  # a baseball cap in the kid's colour, the brim a shade darker
        cc = hc + (0, .006, .03); cr = hr * (1.07, 1.08, .9)
        fam['cap'] = [Part(E, 'Head', SHIRT, tint=1, k=0, c=cc, r=cr),
                      Part(E, 'Head', SHIRT, tint=1, k=.01, sub=True, c=hc + (0, -.08, -.15), r=(.3, .32, .21)),  # cut higher at the front
                      Part(E, 'Head', SHIRT, tint=1, k=.012, c=hc + (0, -.142, .071), r=(.096, .068, .011), R=rot(8, 0, 0)),  # brim
                      Part(E, 'Head', SHIRT, tint=1, k=.006, c=cc + (0, 0, cr[2] - .004), r=(.016, .016, .01))]  # button
        fam['hair'] = [Part(C, 'Head', HAIR, k=.01 if i else 0, a=hc + (dx, .1, 0), b=hc + (dx * 1.25, .142, -.035), ra=.03, rb=.008)
                       for i, dx in enumerate((-.05, 0, .05))]  # tufts poking out under the back of the cap
    else:  # spiky blond hair, a red headband and a red cape
        spikes = []
        for i, (az, el_, ln) in enumerate([(0, 62, .075), (40, 50, .07), (-40, 50, .07), (80, 32, .062), (-80, 32, .062), (0, 28, .07),
                                           (125, 28, .06), (-125, 28, .06), (155, 52, .062), (-155, 52, .062), (180, 38, .058), (0, 85, .07)]):
            a_, e_ = math.radians(az), math.radians(el_)
            d = np.array((math.sin(a_) * math.cos(e_), math.cos(a_) * math.cos(e_), math.sin(e_)))
            base = hc + d * hr * .82 + (0, .0, .02)
            tip = base + (d + (0, .35, .15)) / np.linalg.norm(d + (0, .35, .15)) * ln
            spikes.append(Part(C, 'Head', BLOND, k=.014, a=base, b=tip, ra=.034, rb=.006))
        fam['hair'] = [Part(E, 'Head', BLOND, k=0, c=hc + (0, .012, .03), r=hr * (1.05, 1.06, .92)),
                       Part(E, 'Head', BLOND, k=.012, sub=True, c=hc + (0, -.09, -.13), r=(.3, .3, .2))] + spikes
        fam['band'] = [Part('tor', 'Head', CAPE, k=0, c=hc + (0, -.002, .042), rM=.124, rm=.013, R=rot(-14, 0, 0))] + [
            Part(E, 'Head', CAPE, k=.006, c=hc + (0, .146, .04), r=(.02, .014, .017))] + [
            Part(C, 'Head', CAPE, k=.008, a=hc + (sx * .012, .152, .035), b=hc + (sx * .05, .19, -.045), ra=.014, rb=.009) for sx in (-1, 1)]  # the knot
        top, bot = np.array((0, .088, .64)), np.array((0, .15, .3))  # the cape hangs from the neck, down and back, flaring out
        Rc = rot(10.3, 0, 0); at = lambda u, v: (top + bot) / 2 + Rc @ (u, 0, v)  # u across the cape, v up it
        fam['cape'] = [Part('tor', 'Spine2', CAPE, k=0, c=(0, .004, .655), rM=.052, rm=.012),
                       Part('box', ('Cape', 'Spine2'), CAPE, k=0, c=at(0, .075), b=(.15, .009, .095), rr=.008, R=Rc),  # top half
                       Part('box', ('Cape1', 'Cape'), CAPE, k=0, c=at(0, -.075), b=(.15, .009, .095), rr=.008, R=Rc)] + [  # bottom half
            Part('box', 'Cape', CAPE, k=.004, sub=True, c=at(sx * .2139, .01455), b=(.1, .05, .4), R=Rc @ rot(0, -sx * 8.37, 0))  # cut the sides
            for sx in (1, -1)]
    def overlay(P, col, own):
        fam_ = own['fam']; Wt = own['W']
        # head: hair below the cap, a smile and rosy cheeks
        h = np.where(fam_ == 'head')[0]
        if len(h):
            Q = (P[h] - hc) / hr; on = Wt[h, 0] > .5  # the head itself, not the ears, nose or neck
            hl = np.where(Q[:, 1] < 0, -.12 - .62 * Q[:, 1], -.12 - .48 * Q[:, 1])  # hairline: high at the front, low at the back
            hair = on & (Q[:, 2] > hl) & ~((Q[:, 1] < -.55) & (Q[:, 2] < .55))
            c = col[h]; c[hair] = (BLOND if hero else HAIR)
            sm = on & (Q[:, 1] < -.7) & (np.abs(Q[:, 2] - (-.43 + 1.5 * Q[:, 0] ** 2)) < .035) & (np.abs(Q[:, 0]) < .27)
            c[sm] = hexc('#8a3a32')
            for sx in (-1, 1):
                bl = on & (Q[:, 1] < -.5) & (np.hypot(Q[:, 0] - sx * .56, Q[:, 2] + .3) < .17)
                c[bl] = c[bl] * .55 + np.array(hexc('#ff8f8f')) * .45
            col[h] = c
        # shirt: a darker star on the back
        s = np.where(fam_ == 'shirt')[0]
        if len(s):
            p = P[s]; x, z = p[:, 0], p[:, 2] - .56; r_ = np.hypot(x, z); th = np.arctan2(x, z)
            tri = np.abs(((th / (2 * np.pi / 5)) % 1) - .5) * 2  # 1 at the star's points, 0 between them
            st = (p[:, 1] > .03) & (r_ < .026 + .03 * tri ** 1.6)
            col[s[st]] *= .62
        # legs: socks with a stripe
        for nm in ('legL', 'legR'):
            l = np.where(fam_ == nm)[0]
            if len(l):
                z = P[l, 2]; col[l[(z > .1) & (z < .112)]] = hexc('#ff4a3d')
        # shoes: dark soles and a stripe down the side
        for nm in ('shoeL', 'shoeR'):
            sh = np.where(fam_ == nm)[0]
            if len(sh):
                p = P[sh]; z = p[:, 2]; c = col[sh]
                c[z < .015] = SOLE
                side = np.abs(np.abs(p[:, 0]) - .066) > .03
                c[side & (np.abs(z - .032 + .1 * (p[:, 1] + .03)) < .006) & (z > .015)] = hexc('#ff4a3d')
                col[sh] = c
        # cap: brim and button a shade darker
        cp = np.where(fam_ == 'cap')[0]
        if len(cp):
            dk = (Wt[cp, 2] + Wt[cp, 3]) > .5; col[cp[dk]] *= .8
        n = noise3(P, 60, 11); col *= (1 + .015 * n)[:, None]
        return col
    res = {'armL': .75, 'armR': .75, 'cap': .7, 'band': .7, 'shoeL': .8, 'shoeR': .8, 'hair': .8, 'cape': .7}
    mint = {'arm': 200, 'shoe': 140, 'cap': 200, 'hair': 120 if not hero else 260, 'band': 90, 'cape': 160, 'shorts': 160}
    return dict(fam=fam, bones=kid_bones(hero), overlay=overlay, eyes=el, kind='kid', head=(hc, hr), res=res, mint=mint, blend=.007)

SPECIES['kid'] = lambda: kid(False)
SPECIES['kidhero'] = lambda: kid(True)

# ---------------------------------------------------------------- posing: forward kinematics and the arm IK
REST = kid_bones(True)
ORDER = []
while len(ORDER) < len(REST):
    for n_, (h_, t_, p_) in REST.items():
        if n_ not in ORDER and (p_ is None or p_ in ORDER): ORDER.append(n_)
def V(x): return Vector(tuple(float(c) for c in x))

def fk(P):
    """each bone's world turn and posed head, for a pose in anim.py's convention"""
    W, pos = {}, {}
    for n in ORDER:
        h, t, par = REST[n]; d = P.get(n, Quaternion())
        if par is None: W[n] = d.copy(); pos[n] = V(h) + P.get('_loc', Vector())
        else: W[n] = W[par] @ d; pos[n] = W[par] @ (V(h) - V(REST[par][0])) + pos[par]
    return W, pos

W_ST = yaw(-20); P_ST = V(REST['Spine2'][0])  # the chest at the stance
def on_chest(W, pos, x, direction=False):
    """a point (or direction) fixed to the chest, given where it is at the stance"""
    v = W['Spine2'] @ (W_ST.inverted() @ (V(x) - (Vector() if direction else P_ST)))
    return v if direction else v + pos['Spine2']

def arm_ik(P, side, T, pole):
    """turn the arm and forearm so the palm lands on T, the elbow bending toward pole"""
    W, pos = fk(P)
    ar, fo = side + 'Arm', side + 'ForeArm'
    hA, hF = V(REST[ar][0]), V(REST[fo][0])
    palm = (V(REST[side + 'Hand'][0]) + V(REST[side + 'HandMiddle1'][0])) / 2
    a, b = (hF - hA).length, (palm - hF).length
    S0 = pos[ar]; D = T - S0; d = min(max(D.length, abs(a - b) + 1e-4), a + b - 1e-4); n = D.normalized()
    m = pole - n * pole.dot(n); m.normalize()
    ca = (a * a + d * d - b * b) / (2 * a * d); sa = math.sqrt(max(0, 1 - ca * ca))
    El = S0 + (n * ca + m * sa) * a
    Wp = W[side + 'Shoulder']
    dA = (hF - hA).rotation_difference(Wp.inverted() @ (El - S0)); WA = Wp @ dA
    dF = (palm - hF).rotation_difference(WA.inverted() @ (T - El))
    P[ar] = dA; P[fo] = dF
    return P

def lerp(a, b, k): return a * (1 - k) + b * k

def arms(P, free_r=None, free_l=None):
    """both hands on the toy, or blended toward free targets: (k, palm position from the hips, elbow pole)"""
    W, pos = fk(P)
    for side, grip, pole, free in (('Right', GRIP_R, POLE_R, free_r), ('Left', GRIP_L, POLE_L, free_l)):
        T = on_chest(W, pos, grip); pl = on_chest(W, pos, pole, True)
        if free and free[0] > 0:
            k, x, fp = free; T = lerp(T, pos['Hips'] + V(x), k); pl = lerp(pl, V(fp), k)
        arm_ik(P, side, T, pl)
    return P

def stance(k=1):
    """chest turned to the right behind the toy, head turned back to the front (k blends it in)"""
    return {'Spine1': yaw(-10 * k), 'Spine2': yaw(-10 * k), 'Neck': yaw(8 * k), 'Head': yaw(12 * k)}

def legs(P, ph, swing, lift):
    for side, o in (('Left', 0), ('Right', math.pi)):
        p = ph + o; s = S(p); up = max(0, -Cs(p)) * lift
        P[side + 'UpLeg'] = pitch(swing * s - up * .55)
        P[side + 'Leg'] = pitch(up * 1.3 + 3)
        P[side + 'Foot'] = pitch(-up * .45 - swing * s * .3)

# ---------------------------------------------------------------- clips
def kid_walk(t, T=1.0):
    """standing ready (the game shows its first frames), breathing"""
    ph = TAU * t / T; P = stance()
    for side in ('Left', 'Right'):
        P[side + 'UpLeg'] = roll(sided(side, -3)); P[side + 'Foot'] = roll(sided(side, 3))
    P['Spine1'] = q(yaw(-10), pitch(1.2 * S(ph)))
    P['Head'] = q(yaw(12), pitch(1.5 * S(ph + .8)))
    P['Cape'] = pitch(4 + 2 * S(ph)); P['Cape1'] = pitch(3 * S(ph - .6))
    P['_loc'] = Vector((0, 0, -.003 * (1 - Cs(ph))))
    return arms(P)

def kid_run(t, T=.48):
    ph = TAU * t / T; P = stance()
    legs(P, ph, 36, 62)
    P['Hips'] = roll(3 * S(ph))
    P['Spine'] = pitch(11)
    P['Spine1'] = q(yaw(-10 + 4 * S(ph)), pitch(2 * S(2 * ph)))
    P['Head'] = q(yaw(12 - 4 * S(ph)), pitch(-9))
    P['Cape'] = pitch(40 + 8 * S(2 * ph)); P['Cape1'] = pitch(16 + 12 * S(2 * ph - 1.2))
    P['_loc'] = Vector((0, 0, .03 * abs(S(ph)) - .012))
    return arms(P)

def kid_victory(t, T=1.4):
    """two cheers a loop: the toy goes up, a hop, back down to the ready hold"""
    ph = (2 * t / T) % 1
    k = seg(ph, 0, .22) * (1 - seg(ph, .72, 1))
    hop = S(math.pi * seg(ph, .3, .62)) if .3 < ph < .62 else 0
    P = stance(1 - k)
    crouch = seg(ph, .2, .3) * (1 - seg(ph, .3, .36)) + seg(ph, .62, .68) * (1 - seg(ph, .68, .8))  # bend the knees to jump and to land
    for side in ('Left', 'Right'):
        P[side + 'UpLeg'] = pitch(-28 * crouch - 12 * hop); P[side + 'Leg'] = pitch(50 * crouch + 22 * hop); P[side + 'Foot'] = pitch(-22 * crouch - 8 * hop)
    P['Spine'] = pitch(-5 * k); P['Head'] = q(yaw(12 * (1 - k)), pitch(-12 * k))
    P['Cape'] = pitch(8 + 30 * hop); P['Cape1'] = pitch(10 * hop)
    P['_loc'] = Vector((0, 0, .07 * hop - .035 * crouch))
    return arms(P, (k, (-.17, -.05, .48), (-1, .3, -.25)), (k, (.19, -.04, .46), (1, .3, -.25)))

def kid_death(t, D=2.0):
    """tagged out: knocked back onto its bottom, the toy in its lap, head going round in dizzy circles"""
    a = seg(t, 0, .16); s = seg(t, .1, .55)
    bounce = S(math.pi * seg(t, .55, .75)) * .25 if .55 < t < .75 else 0
    P = stance(1 - s)
    P['Hips'] = pitch(-8 * s)
    for side, o in (('Left', 0), ('Right', .5)):
        P[side + 'UpLeg'] = q(pitch(-76 * s + 6 * a * (1 - s)), roll(sided(side, -10 * s)))
        P[side + 'Leg'] = pitch(3 * s + 6 * bounce)
        P[side + 'Foot'] = pitch(8 * s)
    P['Spine'] = pitch(-6 * s - 10 * a * (1 - s)); P['Spine1'] = q(yaw(-10 * (1 - s)), pitch(10 * s))
    w = seg(t, .4, .7)
    P['Head'] = q(yaw(12 * (1 - s)), roll(14 * w * S(t * 7)), pitch(-8 * a * (1 - s) + 9 * w * Cs(t * 7)))
    P['Cape'] = pitch(45 * s); P['Cape1'] = pitch(20 * s)
    P['_loc'] = Vector((0, .06 * s + .03 * a * (1 - s), -.325 * s + .02 * bounce))
    return arms(P, (s, (-.07, -.16, .07), (-.6, .5, -.4)), (s, (.2, -.02, -.07), (1, .2, -.3)))

CLIPS['kid'] = {'walk': (kid_walk, 1.0, True), 'run': (kid_run, .48, True), 'victory': (kid_victory, 1.4, True), 'death': (kid_death, 2.0, False)}
