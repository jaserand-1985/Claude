# Procedural animation clips for the critters. A pose is {bone: rotation} plus '_loc' (hip offset, metres) and
# '_scale' (per-bone uniform scale), where each rotation is the bone's own turn about the armature's axes as if its
# parents were at rest (build.py converts that to Blender's bone-local pose). Axes: the critter faces -Y, its left is +X.
#   pitch(a): about +X. Tips an upright bone forward (toward the face), swings a hanging leg backward.
#   roll(a):  about +Y. Tips an upright bone toward the critter's left.
#   yaw(a):   about +Z. Turns the face toward the critter's left.
import math
from mathutils import Quaternion, Vector

def pitch(a): return Quaternion((1, 0, 0), math.radians(a))
def roll(a): return Quaternion((0, 1, 0), math.radians(a))
def yaw(a): return Quaternion((0, 0, 1), math.radians(a))
def q(*rs):
    out = Quaternion()
    for r in rs: out = out @ r
    return out
def ease(x): x = min(1, max(0, x)); return x * x * (3 - 2 * x)
def seg(t, a, b): return ease((t - a) / (b - a)) if b > a else float(t >= a)
def pulse(ph, width=.35):
    """a smooth bump once per cycle (ph in radians), peaking at ph = 0"""
    x = math.cos(ph); return max(0, (x - math.cos(math.pi * width)) / (1 - math.cos(math.pi * width))) ** 1.5
S = math.sin; Cs = math.cos; TAU = math.pi * 2

def sided(side, a): return a if side == 'Left' else -a  # mirror a roll or yaw for the right side

# ---------------------------------------------------------------- birds (hen, rooster, chick)
def bird_legs(P, ph, swing, lift, side_ph=0):
    for side, o in (('Left', 0), ('Right', math.pi)):
        p = ph + o; s = S(p); up = max(0, -Cs(p)) * lift
        P[side + 'UpLeg'] = pitch(swing * s - up * .6)
        P[side + 'Leg'] = pitch(up * 1.3)
        P[side + 'Foot'] = pitch(-up * .7 - swing * s * .5)

def bird_walk(t, T=.62):
    ph = TAU * t / T; P = {}
    bird_legs(P, ph, 24, 34)
    P['Hips'] = q(roll(5 * S(ph)), pitch(4))
    P['Spine1'] = pitch(2 * S(2 * ph))
    P['Neck'] = pitch(9 * S(2 * ph + .6)); P['Head'] = pitch(-8 * S(2 * ph + .6))
    for side in ('Left', 'Right'): P[side + 'Arm'] = roll(sided(side, -6 - 5 * max(0, S(2 * ph))))
    P['Tail1'] = yaw(7 * S(ph))
    P['_loc'] = Vector((0, 0, .012 * abs(Cs(ph))))
    return P

def bird_run(t, T=.38):
    ph = TAU * t / T; P = {}
    bird_legs(P, ph, 40, 55)
    P['Hips'] = q(pitch(16), roll(6 * S(ph)))
    P['Spine1'] = pitch(4); P['Neck'] = pitch(22 + 6 * S(2 * ph)); P['Head'] = pitch(-24 - 6 * S(2 * ph))
    flap = 30 + 32 * S(2 * ph)
    for side in ('Left', 'Right'):
        P[side + 'Shoulder'] = roll(sided(side, -10))
        P[side + 'Arm'] = q(roll(sided(side, -flap)), yaw(sided(side, 18)))
        P[side + 'ForeArm'] = roll(sided(side, -flap * .4))
    P['Tail1'] = q(pitch(10), yaw(10 * S(ph)))
    P['_loc'] = Vector((0, 0, .03 * abs(S(ph)) - .01))
    return P

def bird_peck(t, T=.6):
    ph = TAU * t / T; P = {}; k = pulse(ph, .3)
    bird_legs(P, ph * 0, 0, 0)
    P['Hips'] = pitch(10 + 10 * k)
    P['Spine1'] = pitch(4 + 8 * k)
    P['Neck'] = pitch(10 + 42 * k); P['Head'] = pitch(-6 + 22 * k)
    for side in ('Left', 'Right'):
        P[side + 'Arm'] = roll(sided(side, -14 - 34 * k)); P[side + 'ForeArm'] = roll(sided(side, -14 * k))
    P['Tail1'] = pitch(-15 * k)
    P['_loc'] = Vector((0, -.03 * k, .02 * (1 - k)))
    return P

def bird_hit(t, D=.5):
    k = 1 - seg(t, .05, D); a = seg(t, 0, .06) * k  # snaps back from the hit, then settles
    P = {}
    bird_legs(P, 0, 0, 0)
    P['Hips'] = pitch(-18 * a); P['Spine1'] = pitch(-8 * a)
    P['Neck'] = pitch(-26 * a); P['Head'] = pitch(-14 * a + 10 * a * S(t * 40))
    for side in ('Left', 'Right'):
        P[side + 'Arm'] = roll(sided(side, -70 * a)); P[side + 'ForeArm'] = roll(sided(side, -30 * a))
    P['Tail1'] = pitch(-20 * a)
    P['_loc'] = Vector((0, .06 * a, .04 * a))
    return P

def bird_death(t, D=1.6):
    """knocked silly: a hop, a spin, then flat on its back with its feet in the air, twitching"""
    P = {}
    hop = S(math.pi * min(1, t / .42)) if t < .42 else 0
    fall = seg(t, .3, .78)
    spin = 200 * seg(t, 0, .7)
    P['Hips'] = q(yaw(spin), pitch(-96 * fall), roll(8 * S(t * 9) * (1 - fall)))
    P['_loc'] = Vector((0, 0, .1 * hop - .17 * fall))
    tw = S(t * 22) * seg(t, .8, 1.0) * (1 - seg(t, 1.3, D))
    for side, o in (('Left', 0), ('Right', 1.7)):
        P[side + 'UpLeg'] = pitch(-50 * fall + 10 * S(t * 18 + o) * fall)
        P[side + 'Leg'] = pitch(30 * fall + 15 * tw)
        P[side + 'Foot'] = pitch(-30 * fall)
        P[side + 'Arm'] = roll(sided(side, -50 * fall - 30 * hop)); P[side + 'ForeArm'] = roll(sided(side, -20 * fall))
    P['Neck'] = pitch(-30 * fall); P['Head'] = q(pitch(-20 * fall), roll(25 * fall))
    P['Tail1'] = pitch(20 * fall)
    return P

def bird_roar(t, D=1.6):
    """chest out, head up, wings beating: a big crow"""
    P = {}; up = seg(t, 0, .3) * (1 - seg(t, 1.25, D))
    bird_legs(P, 0, 0, 0)
    P['Hips'] = pitch(-14 * up); P['Spine1'] = pitch(-14 * up)
    P['Neck'] = pitch(-24 * up + 6 * S(t * 30) * up); P['Head'] = pitch(-24 * up)
    flap = (50 + 40 * S(t * 26)) * up
    for side in ('Left', 'Right'):
        P[side + 'Shoulder'] = roll(sided(side, -12 * up))
        P[side + 'Arm'] = roll(sided(side, -flap)); P[side + 'ForeArm'] = roll(sided(side, -flap * .35))
    P['Tail1'] = pitch(-12 * up)
    P['_loc'] = Vector((0, 0, .02 * up))
    return P

BIRD = {'walk': (bird_walk, .62, True), 'run': (bird_run, .38, True), 'punch': (bird_peck, .6, True),
        'hit': (bird_hit, .5, False), 'death': (bird_death, 1.6, False), 'roar': (bird_roar, 1.6, False)}
# ---------------------------------------------------------------- apes (monkey, gorilla)
def ape_legs(P, ph, swing, lift):
    for side, o in (('Left', 0), ('Right', math.pi)):
        p = ph + o; s = S(p); up = max(0, -Cs(p)) * lift
        P[side + 'UpLeg'] = pitch(swing * s - up * .55)
        P[side + 'Leg'] = pitch(up * 1.25 + 4)
        P[side + 'Foot'] = pitch(-up * .5 - swing * s * .3)

def ape_tail(P, t, amp=1):
    P['Tail1'] = yaw(10 * amp * S(t * 6)); P['Tail2'] = yaw(14 * amp * S(t * 6 - .8)); P['Tail3'] = q(yaw(16 * amp * S(t * 6 - 1.6)), pitch(6 * S(t * 4)))

def ape_walk(t, T=.6):
    ph = TAU * t / T; P = {}
    ape_legs(P, ph, 26, 36)
    for side, o in (('Left', math.pi), ('Right', 0)):
        s = S(ph + o)
        P[side + 'Arm'] = q(pitch(28 * s), roll(sided(side, -6)))
        P[side + 'ForeArm'] = pitch(-22 - 10 * max(0, -s))
    P['Hips'] = roll(4 * S(ph)); P['Spine1'] = yaw(7 * S(ph)); P['Head'] = q(roll(-3 * S(ph)), pitch(-3))
    ape_tail(P, ph / 1.5)
    P['_loc'] = Vector((0, 0, .02 * abs(Cs(ph)) - .005))
    return P

def ape_run(t, T=.4):
    """arms up and waving: an over-excited monkey"""
    ph = TAU * t / T; P = {}
    ape_legs(P, ph, 40, 58)
    for side, o in (('Left', 0), ('Right', 1.3)):
        w = S(2 * ph + o)
        P[side + 'Arm'] = q(roll(sided(side, -150 + 16 * w)), pitch(-12))
        P[side + 'ForeArm'] = roll(sided(side, -20 - 22 * S(2 * ph + o + .7)))
        P[side + 'Hand'] = roll(sided(side, -20 * w))
    P['Hips'] = q(pitch(12), roll(5 * S(ph))); P['Spine1'] = yaw(6 * S(ph)); P['Head'] = pitch(-12)
    ape_tail(P, ph, 1.6)
    P['_loc'] = Vector((0, 0, .04 * abs(S(ph)) - .012))
    return P

def ape_slap(t, T=.7):
    """slaps, left then right"""
    ph = TAU * t / T; P = {}
    ape_legs(P, 0, 0, 0)
    kl, kr = pulse(ph, .38), pulse(ph + math.pi, .38)
    for side, k in (('Left', kl), ('Right', kr)):
        P[side + 'Arm'] = q(pitch(-30 - 75 * k), roll(sided(side, -18 + 10 * k)))
        P[side + 'ForeArm'] = q(pitch(-40 + 25 * k), roll(sided(side, 20 * k)))
    P['Hips'] = pitch(8); P['Spine1'] = q(yaw(14 * (kl - kr)), pitch(6 * (kl + kr)))
    P['Head'] = q(pitch(-4), yaw(-6 * (kl - kr)))
    ape_tail(P, ph, 1.2)
    P['_loc'] = Vector((0, -.015 * (kl + kr), .0))
    return P

def ape_hit(t, D=.5):
    k = 1 - seg(t, .05, D); a = seg(t, 0, .06) * k
    P = {}
    ape_legs(P, 0, 0, 0)
    P['Hips'] = pitch(-10 * a); P['Spine1'] = pitch(-14 * a); P['Head'] = q(pitch(-22 * a), roll(12 * a * S(t * 30)))
    for side in ('Left', 'Right'):
        P[side + 'Arm'] = roll(sided(side, -65 * a)); P[side + 'ForeArm'] = roll(sided(side, -30 * a))
    ape_tail(P, t * 3, 2)
    P['_loc'] = Vector((0, .07 * a, -.03 * a))
    return P

def ape_death(t, D=1.6):
    """knocked silly: a wobble, a spin, then flat on its back, arms and legs out"""
    P = {}
    hop = S(math.pi * min(1, t / .4)) if t < .4 else 0
    fall = seg(t, .32, .8); spin = 230 * seg(t, 0, .72)
    P['Hips'] = q(yaw(spin), pitch(-94 * fall), roll(10 * S(t * 8) * (1 - fall)))
    P['_loc'] = Vector((0, 0, .08 * hop - .27 * fall))
    tw = S(t * 20) * seg(t, .8, 1.0) * (1 - seg(t, 1.3, D))
    for side, o in (('Left', 0), ('Right', 1.9)):
        P[side + 'UpLeg'] = pitch(-55 * fall + 8 * S(t * 16 + o) * fall)
        P[side + 'Leg'] = pitch(40 * fall + 12 * tw)
        P[side + 'Arm'] = roll(sided(side, -40 * hop - 85 * fall)); P[side + 'ForeArm'] = roll(sided(side, -25 * fall + 10 * tw))
    P['Head'] = q(pitch(-15 * fall), roll(22 * fall))
    ape_tail(P, t * 2, 1 - fall * .7)
    return P

def ape_roar(t, D=1.6):
    """beats its chest"""
    P = {}; up = seg(t, 0, .25) * (1 - seg(t, 1.3, D))
    ape_legs(P, 0, 0, 0)
    beat = t * TAU * 3.2
    for side, o in (('Left', 0), ('Right', math.pi)):
        k = pulse(beat + o, .4)
        P[side + 'Arm'] = q(pitch((-62 + 22 * k) * up), roll(sided(side, -26 * up)))
        P[side + 'ForeArm'] = roll(sided(side, 105 * up))
    P['Hips'] = pitch(-6 * up); P['Spine1'] = pitch(-10 * up); P['Head'] = pitch(-22 * up + 5 * S(t * 25) * up)
    ape_tail(P, t * 3, 1.5)
    return P

APE = {'walk': (ape_walk, .6, True), 'run': (ape_run, .4, True), 'punch': (ape_slap, .7, True),
       'hit': (ape_hit, .5, False), 'death': (ape_death, 1.6, False), 'roar': (ape_roar, 1.6, False)}
CLIPS = {'bird': BIRD, 'ape': APE}
