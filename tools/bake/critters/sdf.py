# Signed-distance modelling for the cartoon critters (numpy only, no Blender).
# A critter is a few "families" of primitives; each family is one smooth blob (a smooth union of its parts),
# meshed on its own with marching cubes, so a beak or an eye stays crisp where it meets the head.
# Every part also names the bone it rides on and a colour, which the texture and the skin weights read back.
import numpy as np
from skimage.measure import marching_cubes

def rot(x=0, y=0, z=0):
    """rotation matrix from Euler angles in degrees (applied X, then Y, then Z), local -> world"""
    x, y, z = np.radians([x, y, z])
    Rx = np.array([[1, 0, 0], [0, np.cos(x), -np.sin(x)], [0, np.sin(x), np.cos(x)]])
    Ry = np.array([[np.cos(y), 0, np.sin(y)], [0, 1, 0], [-np.sin(y), 0, np.cos(y)]])
    Rz = np.array([[np.cos(z), -np.sin(z), 0], [np.sin(z), np.cos(z), 0], [0, 0, 1]])
    return Rz @ Ry @ Rx

def smin(a, b, k):
    if k <= 0: return np.minimum(a, b)
    h = np.clip(.5 + .5 * (b - a) / k, 0, 1)
    return b * (1 - h) + a * h - k * h * (1 - h)

def smax(a, b, k): return -smin(-a, -b, k)

class Part:
    """one primitive: kind 'ell' (ellipsoid: c, r=(rx, ry, rz), R), 'box' (rounded box: c, b=half-size, rr, R),
    'tor' (torus: c, rM, rm, R) or 'cone' (round cone a -> b, radii ra -> rb).
    bone: the bone it rides on, or (bone_a, bone_b) to blend along a cone from a to b. k: blend radius into its family.
    col: RGB 0-1 (sRGB). tint: 1 if the per-instance colour replaces it (fur, feathers)."""
    def __init__(self, kind, bone, col, k=.02, tint=0, sub=False, **p):
        self.kind, self.bone, self.col, self.k, self.tint, self.sub, self.p = kind, bone, np.array(col, float), k, tint, sub, p
        if kind == 'ell':
            self.c = np.array(p['c'], float); self.r = np.array(p['r'], float); self.R = p.get('R', np.eye(3))
        elif kind == 'tor':  # torus round the local Z axis: ring radius rM, tube radius rm
            self.c = np.array(p['c'], float); self.rM = p['rM']; self.rm = p['rm']; self.R = p.get('R', np.eye(3))
        elif kind == 'box':  # rounded box: half-size b (corners included), corner radius rr
            self.c = np.array(p['c'], float); self.r = np.array(p['b'], float); self.rr = p.get('rr', 0); self.R = p.get('R', np.eye(3))
        else:
            self.a = np.array(p['a'], float); self.b = np.array(p['b'], float); self.ra = p['ra']; self.rb = p.get('rb', p['ra'])
    def sdf(self, P):
        if self.kind == 'box':
            q = np.abs((P - self.c) @ self.R) - self.r + self.rr
            return np.linalg.norm(np.maximum(q, 0), axis=-1) + np.minimum(q.max(-1), 0) - self.rr
        if self.kind == 'tor':
            q = (P - self.c) @ self.R
            return np.hypot(np.hypot(q[..., 0], q[..., 1]) - self.rM, q[..., 2]) - self.rm
        if self.kind == 'ell':  # Inigo Quilez's ellipsoid bound: exact on the surface, good enough nearby
            q = (P - self.c) @ self.R
            k0 = np.linalg.norm(q / self.r, axis=-1); k1 = np.linalg.norm(q / (self.r * self.r), axis=-1)
            return k0 * (k0 - 1) / np.maximum(k1, 1e-9)
        a, b, r1, r2 = self.a, self.b, self.ra, self.rb  # round cone (exact)
        ba = b - a; l2 = ba @ ba; rr = r1 - r2; a2 = l2 - rr * rr; il2 = 1 / l2
        pa = P - a; y = pa @ ba; z = y - l2
        x2 = np.sum((pa * l2 - y[..., None] * ba) ** 2, -1); y2 = y * y * l2; z2 = z * z * l2
        k = np.sign(rr) * rr * rr * x2
        d = (np.sqrt(np.maximum(x2 * a2 * il2, 0)) + y * rr) * il2 - r1
        d = np.where(np.sign(y) * a2 * y2 < k, np.sqrt(x2 + y2) * il2 - r1, d)
        d = np.where(np.sign(z) * a2 * z2 > k, np.sqrt(x2 + z2) * il2 - r2, d)
        return d
    def axis_t(self, P):
        """0 at a, 1 at b along a cone, bottom to top of an ellipsoid (for blending between two bones)"""
        if self.kind in ('ell', 'tor', 'box'):
            h = (np.abs(self.R) @ self.r)[2] if self.kind != 'tor' else self.rM; return np.clip((P[:, 2] - (self.c[2] - h)) / (2 * h), 0, 1)
        ba = self.b - self.a
        return np.clip(((P - self.a) @ ba) / (ba @ ba), 0, 1)
    def bounds(self):
        if self.kind == 'tor':
            e = np.full(3, self.rM + self.rm); return self.c - e, self.c + e
        if self.kind in ('ell', 'box'):
            e = np.abs(self.R) @ self.r; return self.c - e, self.c + e
        r = max(self.ra, self.rb); return np.minimum(self.a, self.b) - r, np.maximum(self.a, self.b) + r

def mirror(parts):
    """the right-hand copy (x -> -x, Left -> Right) of a list of left-side parts"""
    out = []
    M = np.diag([-1, 1, 1])
    for p in parts:
        q = Part.__new__(Part); q.__dict__ = dict(p.__dict__)
        sw = lambda b: b.replace('Left', 'Right') if isinstance(b, str) else tuple(x.replace('Left', 'Right') for x in b)
        q.bone = sw(p.bone)
        if p.kind in ('ell', 'tor', 'box'): q.c = p.c * [-1, 1, 1]; q.R = M @ p.R @ M
        else: q.a = p.a * [-1, 1, 1]; q.b = p.b * [-1, 1, 1]
        out.append(q)
    return out

def family_sdf(parts, P):
    d = None
    for p in parts:
        s = p.sdf(P)
        if d is None: d = s
        elif p.sub: d = smax(d, -s, p.k)  # carve
        else: d = smin(d, s, p.k)
    return d

def mesh_family(parts, h=.004, pad=.02):
    """marching cubes over the family's box; returns verts (N, 3), faces (M, 3)"""
    lo = np.min([p.bounds()[0] for p in parts if not p.sub], 0) - pad
    hi = np.max([p.bounds()[1] for p in parts if not p.sub], 0) + pad
    n = np.ceil((hi - lo) / h).astype(int) + 1
    xs, ys, zs = [lo[i] + np.arange(n[i]) * h for i in range(3)]
    vol = np.empty(n, np.float32)
    for i in range(n[0]):  # a slab at a time keeps memory small
        Y, Z = np.meshgrid(ys, zs, indexing='ij')
        P = np.stack([np.full_like(Y, xs[i]), Y, Z], -1)
        vol[i] = family_sdf(parts, P)
    v, f, _, _ = marching_cubes(vol, 0, spacing=(h, h, h))
    return v + lo, f[:, ::-1].copy()  # marching_cubes winds the other way round for our outward normals

def part_weights(parts, P, sharp=.006):
    """soft membership of every point in every part (rows sum to 1): who owns this bit of surface"""
    D = np.stack([p.sdf(P) for p in parts], 1)
    for j, p in enumerate(parts):
        if p.sub: D[:, j] = 1e3
    D -= D.min(1, keepdims=True)
    W = np.exp(-D / sharp); return W / W.sum(1, keepdims=True)

def noise3(P, freq, seed=0):
    """smooth value noise in [-1, 1]"""
    Q = P * freq + seed * 17.13
    i = np.floor(Q).astype(np.int64); f = Q - i; f = f * f * (3 - 2 * f)
    def h(ix, iy, iz):
        n = (ix * 73856093) ^ (iy * 19349663) ^ (iz * 83492791) ^ (seed * 2654435761)
        n = (n ^ (n >> 13)) * 1274126177; n = n ^ (n >> 16)
        return (n & 0xffff) / 32767.5 - 1
    out = 0
    for dx in (0, 1):
        for dy in (0, 1):
            for dz in (0, 1):
                w = (f[..., 0] if dx else 1 - f[..., 0]) * (f[..., 1] if dy else 1 - f[..., 1]) * (f[..., 2] if dz else 1 - f[..., 2])
                out = out + w * h(i[..., 0] + dx, i[..., 1] + dy, i[..., 2] + dz)
    return out
