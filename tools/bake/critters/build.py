# Build a cartoon critter for Silly Tide: model it from primitives (species.py), paint its texture, rig it with a
# Mixamo-named skeleton and animate it (anim.py), then save a .blend that tools/bake/bake_mixamo.py bakes into the
# game's vertex-animation format.
#   python build.py -- <species> <out.blend> [tris] [texture px]
# then, e.g.
#   PACK=1 FMT=webp MAX_TRIS=99999 python ../bake_mixamo.py -- out.blend ../../../www/models/hen walk=@walk run=@run \
#     punch=@punch hit=@hit:once death=@death:once roar=@roar:once
# Needs Blender's Python module (pip install bpy), numpy and scikit-image.
import sys, os, math, time
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np, bpy
from mathutils import Quaternion, Vector
from species import SPECIES
import kid  # noqa: F401  (adds the Silly Tide squad, 'kid' and 'kidhero', to SPECIES and CLIPS)
import beasts  # noqa: F401  (adds the barnyard bosses and the turkey to SPECIES, and the 'beast' clips to CLIPS)
from model import build as build_meshes, colour
from sdf import part_weights
from anim import CLIPS

a = sys.argv[sys.argv.index('--') + 1:]
NAME, OUT = a[0], a[1]
TRIS = int(a[2]) if len(a) > 2 else 4000
TEX = int(a[3]) if len(a) > 3 else 512
H = float(os.environ.get('VOXEL', .004))
t0 = time.time()
spec = SPECIES[NAME]()
meshes = build_meshes(spec, h=H)
print('meshed', NAME, sum(len(f) for _, _, f in meshes), 'tris in', round(time.time() - t0, 1), 's')

bpy.ops.wm.read_factory_settings(use_empty=True)
scn = bpy.context.scene; scn.render.fps = 30

# ---- one object per family, decimated to its share of the triangle budget (small parts keep a minimum), then joined
def area(v, f): return float(np.linalg.norm(np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]]), axis=1).sum() / 2)
areas = {fam: area(v, f) for fam, v, f in meshes}; tot = sum(areas.values())
MINT = {'eye': 140, 'pupil': 60, 'leg': 260, 'beak': 120, 'comb': 140, 'wattle': 60, 'ear': 120, 'hand': 200, 'foot': 200, 'lid': 80}
MINT.update(spec.get('mint', {}))  # a species can ask for more triangles on its small parts
objs, fams = [], []
for i, (fam, v, f) in enumerate(meshes):
    me = bpy.data.meshes.new(fam); me.from_pydata(v.tolist(), [], f.tolist()); me.update()
    mat = bpy.data.materials.new(fam); me.materials.append(mat)
    ob = bpy.data.objects.new(fam, me); scn.collection.objects.link(ob)
    want = max(next((n for k, n in MINT.items() if fam.startswith(k)), 40), TRIS * areas[fam] / tot)
    if len(f) > want:
        d = ob.modifiers.new('dec', 'DECIMATE'); d.ratio = want / len(f); d.use_collapse_triangulate = True
        bpy.context.view_layer.objects.active = ob; bpy.ops.object.modifier_apply(modifier='dec')
    objs.append(ob); fams.append(fam)
bpy.ops.object.select_all(action='DESELECT')
for o in objs: o.select_set(True)
bpy.context.view_layer.objects.active = objs[0]; bpy.ops.object.join()
ob = bpy.context.view_layer.objects.active; ob.name = NAME; me = ob.data
me.shade_smooth()
print('decimated to', len(me.polygons), 'tris')
fam_of_mat = [m.name.split('.')[0] for m in me.materials]

# ---- UVs
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=.006)
bpy.ops.object.mode_set(mode='OBJECT')

# ---- paint the texture: every texel takes the colour of the surface point it maps to
V = np.empty(len(me.vertices) * 3); me.vertices.foreach_get('co', V); V = V.reshape(-1, 3)
me.calc_loop_triangles()
nt = len(me.loop_triangles)
tv = np.empty(nt * 3, np.int64); me.loop_triangles.foreach_get('vertices', tv); tv = tv.reshape(-1, 3)
tl = np.empty(nt * 3, np.int64); me.loop_triangles.foreach_get('loops', tl); tl = tl.reshape(-1, 3)
tm = np.empty(nt, np.int64); me.loop_triangles.foreach_get('material_index', tm)
UV = np.empty(len(me.loops) * 2); me.uv_layers.active.data.foreach_get('uv', UV); UV = UV.reshape(-1, 2)
img = np.zeros((TEX, TEX, 3), np.float32); filled = np.zeros((TEX, TEX), bool)
pts, where, famidx = [], [], []
for ti in range(nt):
    uv = UV[tl[ti]] * TEX - .5  # texel centres sit at integer coordinates
    x0, y0 = np.floor(uv.min(0) - 1).astype(int); x1, y1 = np.ceil(uv.max(0) + 1).astype(int)
    x0, y0 = max(x0, 0), max(y0, 0); x1, y1 = min(x1, TEX - 1), min(y1, TEX - 1)
    if x1 < x0 or y1 < y0: continue
    X, Y = np.meshgrid(np.arange(x0, x1 + 1), np.arange(y0, y1 + 1))
    p = np.stack([X.ravel(), Y.ravel()], 1).astype(float)
    a_, b_, c_ = uv; v0, v1 = b_ - a_, c_ - a_; den = v0[0] * v1[1] - v1[0] * v0[1]
    if abs(den) < 1e-12: continue
    w = p - a_; l1 = (w[:, 0] * v1[1] - v1[0] * w[:, 1]) / den; l2 = (v0[0] * w[:, 1] - w[:, 0] * v0[1]) / den; l0 = 1 - l1 - l2
    pad = 1.2 / max(1e-6, np.sqrt(abs(den)))  # a texel-wide skirt round every triangle so seams don't show
    m = (l0 > -pad) & (l1 > -pad) & (l2 > -pad)
    if not m.any(): continue
    L = np.clip(np.stack([l0[m], l1[m], l2[m]], 1), 0, None); L /= L.sum(1, keepdims=True)
    pts.append(L @ V[tv[ti]]); where.append(p[m].astype(int)); famidx.append(np.full(m.sum(), tm[ti]))
pts = np.concatenate(pts); where = np.concatenate(where); famidx = np.concatenate(famidx)
for fi, fam in enumerate(fam_of_mat):
    sel = famidx == fi
    if not sel.any(): continue
    col, _ = colour(spec, fam, pts[sel])
    img[where[sel, 1], where[sel, 0]] = col; filled[where[sel, 1], where[sel, 0]] = True
for _ in range(TEX // 32):  # grow the islands outward so mipmaps never pull in black
    if filled.all(): break
    acc = np.zeros_like(img); cnt = np.zeros(filled.shape, np.float32)
    for dy in (-1, 0, 1):
        for dx in (-1, 0, 1):
            acc += np.roll(np.roll(img * filled[..., None], dy, 0), dx, 1); cnt += np.roll(np.roll(filled, dy, 0), dx, 1)
    new = (~filled) & (cnt > 0); img[new] = acc[new] / cnt[new, None]; filled |= new
img[~filled] = img[filled].mean(0)
im = bpy.data.images.new(NAME + '_tex', TEX, TEX)
im.pixels.foreach_set(np.concatenate([img, np.ones((TEX, TEX, 1), np.float32)], 2).ravel())
im.pack()

# ---- one material: the painted texture
mat = bpy.data.materials.new('critter'); mat.use_nodes = True
tx = mat.node_tree.nodes.new('ShaderNodeTexImage'); tx.image = im
mat.node_tree.links.new(tx.outputs['Color'], mat.node_tree.nodes['Principled BSDF'].inputs['Base Color'])
vfam = np.empty(len(V), np.int64)  # each vertex's family (families are separate islands)
pv = np.empty(sum(len(p.vertices) for p in me.polygons), np.int64); me.polygons.foreach_get('vertices', pv)
pm = np.empty(len(me.polygons), np.int64); me.polygons.foreach_get('material_index', pm)
vfam[pv] = np.repeat(pm, [len(p.vertices) for p in me.polygons])
me.materials.clear(); me.materials.append(mat); me.polygons.foreach_set('material_index', np.zeros(len(me.polygons), np.int64))

# ---- skeleton
ad = bpy.data.armatures.new('rig'); arm = bpy.data.objects.new('rig', ad); scn.collection.objects.link(arm)
bpy.context.view_layer.objects.active = arm; bpy.ops.object.mode_set(mode='EDIT')
for n, (h, t, p) in spec['bones'].items():
    e = ad.edit_bones.new('mixamorig:' + n); e.head = h; e.tail = t; e.roll = 0
for n, (h, t, p) in spec['bones'].items():
    if p: ad.edit_bones['mixamorig:' + n].parent = ad.edit_bones['mixamorig:' + p]
bpy.ops.object.mode_set(mode='OBJECT')

# ---- skin weights from the parts each vertex belongs to
wt, tint = {}, np.zeros(len(V))
for fi, fam in enumerate(fam_of_mat):
    sel = np.where(vfam == fi)[0]
    if not len(sel): continue
    parts = spec['fam'][fam]; P = V[sel]
    W = part_weights(parts, P, sharp=spec.get('blend', .008))
    tint[sel] = W @ np.array([p.tint for p in parts], float)
    for j, p in enumerate(parts):
        if p.sub: continue
        if isinstance(p.bone, str): pairs = [(p.bone, W[:, j])]
        else: tt = p.axis_t(P); pairs = [(p.bone[0], W[:, j] * (1 - tt)), (p.bone[1], W[:, j] * tt)]
        for b, w in pairs:
            acc = wt.setdefault(b, np.zeros(len(V))); acc[sel] += w
names = list(wt); M = np.stack([wt[b] for b in names], 1)
M[M < .03] = 0; M /= M.sum(1, keepdims=True) + 1e-9
for j, b in enumerate(names):
    g = ob.vertex_groups.new(name='mixamorig:' + b)
    for i in np.nonzero(M[:, j])[0]: g.add([int(i)], float(M[i, j]), 'REPLACE')
ta = me.attributes.new('tint', 'FLOAT', 'POINT'); ta.data.foreach_set('value', tint.astype(np.float32))
ob.parent = arm; md = ob.modifiers.new('rig', 'ARMATURE'); md.object = arm

# ---- clips: each pose bone gets R_rest^-1 * d * R_rest, d being its turn about the armature's axes
arm.animation_data_create()
rest = {b.name: b.matrix_local.to_quaternion() for b in ad.bones}
for pb in arm.pose.bones: pb.rotation_mode = 'QUATERNION'
for clip, (fn, dur, loop) in CLIPS[spec['kind']].items():
    act = bpy.data.actions.new(clip); arm.animation_data.action = act
    n = max(2, round(dur * 30))
    for f in range(n + 1):
        pose = fn(f / 30, n / 30)  # the clip closes exactly on a whole frame
        for pb in arm.pose.bones:
            k = pb.name.split(':')[-1]; R = rest[pb.name]
            d = pose.get(k, Quaternion())
            pb.rotation_quaternion = R.inverted() @ d @ R
            pb.keyframe_insert('rotation_quaternion', frame=f)
            if k == 'Hips':
                pb.location = R.inverted() @ pose.get('_loc', Vector()); pb.keyframe_insert('location', frame=f)
    act['f0'] = 0; act['f1'] = n; act.use_fake_user = True
    arm.animation_data.action = None
    print('clip', clip, n + 1, 'frames')
bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(OUT))
print('SAVED', OUT, len(me.vertices), 'verts', len(me.polygons), 'tris', round(time.time() - t0, 1), 's')
