# The Silly Tide kids' toy blasters, one per game weapon part: 1 foam dart blaster, 2 foam gatling (the hero's),
# 3 water balloon launcher, 4 bean bag blaster, 5 soaker. Modelled like the critters (sdf.py), decimated in Blender and
# written in tools/bake/guns.json's format: one entry per colour of each toy, flat triangles with smooth normals.
# Toy axes: the right palm's grip at the origin, the barrel along -z, y up, x to the kid's right; units are the kid's
# metres, so bake with GUN_UNITS=m. The left hand holds each toy kid.GRIP_L - kid.GRIP_R ahead of the grip.
#   python toys.py -- [out.json]
import sys, os, json
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np, bpy, bmesh
from sdf import Part, mesh_family, family_sdf, rot
from species import hexc

L = .13  # how far ahead of the grip the left hand holds the toy (kid.py: GRIP_L - GRIP_R)
YEL, BLUE, ORANGE = '#ffd23f', '#2f7dff', '#ff8a1f'
def P_(kind, col, **p): return Part(kind, 'toy', hexc(col), **p)
def handle(): return [P_('cone', YEL, k=0, a=(0, .034, -.004), b=(0, -.04, .013), ra=.0145, rb=.0155)]
def foregrip(y0=.04): return [P_('cone', YEL, k=0, a=(0, y0, -L), b=(0, -.03, -L), ra=.013, rb=.013)]

def dart_blaster():
    return {'body': [P_('box', ORANGE, c=(0, .056, -.04), b=(.021, .025, .082), rr=.013)],
            'rail': [P_('box', YEL, c=(0, .084, -.04), b=(.008, .007, .05), rr=.005)],
            'barrel': [P_('cone', BLUE, a=(0, .058, -.11), b=(0, .058, -.2), ra=.015)],
            'muzzle': [P_('tor', YEL, c=(0, .058, -.2), rM=.0145, rm=.0065)],
            'pump': [P_('box', BLUE, c=(0, .024, -L), b=(.017, .016, .03), rr=.009)],
            'clip': [P_('box', '#dfe7ef', c=(0, .008, -.062), b=(.011, .03, .016), rr=.005)],
            'handle': handle()}

def gatling():
    ang = np.radians(np.arange(6) * 60)
    return {'body': [P_('box', '#ff4d3a', c=(0, .062, -.03), b=(.033, .034, .072), rr=.017)],
            'barrels': [P_('cone', YEL, k=0, a=(np.sin(a) * .021, .062 + np.cos(a) * .021, -.09), b=(np.sin(a) * .021, .062 + np.cos(a) * .021, -.24), ra=.0085) for a in ang],
            'rings': [P_('tor', BLUE, k=0, c=(0, .062, -.225), rM=.021, rm=.0085), P_('tor', BLUE, k=0, c=(0, .062, -.155), rM=.021, rm=.0065),
                      P_('cone', BLUE, k=0, a=(0, .062, -.1), b=(0, .062, -.235), ra=.009)],
            'drum': [P_('cone', BLUE, a=(.03, .058, -.035), b=(.066, .058, -.035), ra=.04)],
            'carry': [P_('tor', YEL, c=(0, .1, -.03), rM=.028, rm=.0075, R=rot(0, 90, 0))],
            'handle': handle() + foregrip(.03)}

def balloon_launcher():
    return {'tube': [P_('cone', '#46c23a', a=(0, .068, .06), b=(0, .068, -.17), ra=.033),
                     P_('cone', '#46c23a', k=.004, sub=True, a=(0, .068, -.12), b=(0, .068, -.26), ra=.026)],
            'rims': [P_('tor', YEL, k=0, c=(0, .068, -.17), rM=.031, rm=.009), P_('tor', YEL, k=0, c=(0, .068, .045), rM=.033, rm=.007),
                     P_('box', YEL, k=0, c=(0, .106, -.03), b=(.006, .01, .012), rr=.004)],
            'balloon': [P_('ell', '#ff3b5c', c=(0, .068, -.205), r=(.029, .029, .037)), P_('ell', '#ff3b5c', k=.006, c=(0, .068, -.166), r=(.008, .008, .008))],
            'handle': handle() + foregrip()}

def beanbag_blaster():
    return {'body': [P_('box', '#9b5de5', c=(0, .055, -.035), b=(.024, .027, .078), rr=.014)],
            'bell': [P_('cone', ORANGE, a=(0, .057, -.1), b=(0, .057, -.2), ra=.019, rb=.031),
                     P_('cone', ORANGE, k=.004, sub=True, a=(0, .057, -.15), b=(0, .057, -.26), ra=.021, rb=.027)],
            'hopper': [P_('box', YEL, c=(0, .094, -.03), b=(.02, .017, .03), rr=.008)],
            'beanR': [P_('ell', '#ff3b3b', c=(.007, .115, -.036), r=(.011, .008, .009), R=rot(0, 0, 25))],
            'beanG': [P_('ell', '#3bd16f', c=(-.007, .113, -.02), r=(.011, .008, .009), R=rot(0, 0, -30))],
            'pump': [P_('box', ORANGE, c=(0, .022, -L), b=(.018, .016, .032), rr=.009)],
            'handle': handle()}

def soaker():
    return {'body': [P_('box', '#9be22e', c=(0, .05, -.045), b=(.02, .025, .088), rr=.012)],
            'tank': [P_('ell', '#38a8ff', c=(0, .098, -.005), r=(.027, .027, .058))],
            'nozzle': [P_('cone', ORANGE, a=(0, .05, -.125), b=(0, .05, -.19), ra=.014, rb=.008), P_('cone', ORANGE, k=0, a=(0, .12, -.045), b=(0, .13, -.045), ra=.01)],
            'pump': [P_('box', YEL, c=(0, .02, -L), b=(.016, .016, .032), rr=.009)],
            'handle': handle()}

TOYS = [(1, dart_blaster, 190), (2, gatling, 340), (3, balloon_launcher, 200), (4, beanbag_blaster, 210), (5, soaker, 220)]

def tri_area(v, f): return np.linalg.norm(np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]]), axis=1) / 2

def decimate(v, f, want):
    me = bpy.data.meshes.new('t'); me.from_pydata(v.tolist(), [], f.tolist()); me.update()
    bm = bmesh.new(); bm.from_mesh(me)  # marching cubes leaves slivers on flat faces that stop the collapse
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6); bmesh.ops.dissolve_degenerate(bm, edges=bm.edges, dist=1e-6)
    bmesh.ops.triangulate(bm, faces=bm.faces); bm.to_mesh(me); bm.free(); me.update()
    ob = bpy.data.objects.new('t', me); bpy.context.scene.collection.objects.link(ob)
    for _ in range(4):
        if len(me.polygons) <= want * 1.08: break
        d = ob.modifiers.new('dec', 'DECIMATE'); d.ratio = want / len(me.polygons); d.use_collapse_triangulate = True
        bpy.context.view_layer.objects.active = ob; bpy.ops.object.modifier_apply(modifier='dec')
    me.calc_loop_triangles()
    V = np.empty(len(me.vertices) * 3); me.vertices.foreach_get('co', V)
    F = np.empty(len(me.loop_triangles) * 3, np.int64); me.loop_triangles.foreach_get('vertices', F)
    bpy.data.objects.remove(ob); bpy.data.meshes.remove(me)
    return V.reshape(-1, 3), F.reshape(-1, 3)

def grad(parts, P, e=.0004):
    g = np.stack([family_sdf(parts, P + d) - family_sdf(parts, P - d) for d in np.eye(3) * e], 1)
    return g / (np.linalg.norm(g, axis=1, keepdims=True) + 1e-12)

if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    out = a[0] if a else os.path.join(os.path.dirname(os.path.abspath(__file__)), 'toys.json')
    bpy.ops.wm.read_factory_settings(use_empty=True)
    entries = []
    for part, fn, budget in TOYS:
        fams = fn(); meshes = {n: mesh_family(p, h=.0022, pad=.006) for n, p in fams.items()}
        areas = {n: tri_area(*m).sum() for n, m in meshes.items()}; tot = sum(areas.values())
        bycol, ntri = {}, 0
        for n, (v, f) in meshes.items():
            v, f = decimate(v, f, max(16, round(budget * areas[n] / tot)))
            parts = fams[n]; N = grad(parts, v)
            fn_ = np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]])
            flip = (fn_ * N[f].mean(1)).sum(1) < 0; f[flip] = f[flip][:, ::-1]  # wind every face outward
            col = tuple(int(round(c * 255)) for c in parts[0].col)
            e = bycol.setdefault(col, {'part': part, 'color': list(col), 'pos': [], 'nor': []})
            e['pos'] += np.round(v[f].ravel(), 5).tolist(); e['nor'] += np.round(N[f].ravel(), 4).tolist(); ntri += len(f)
        entries += list(bycol.values())
        print('toy', part, fn.__name__, ntri, 'tris')
    json.dump(entries, open(out, 'w'))
    print('SAVED', out, len(entries), 'entries')
