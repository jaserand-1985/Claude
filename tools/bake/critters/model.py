# Mesh a critter from its species description: one marching-cubes mesh per family, plus per-vertex colour,
# tint mask and the part each vertex belongs to (for the texture and the skin weights).
import numpy as np
from sdf import mesh_family, part_weights

def surface_info(spec, fam, P):
    """colour, tint and owning parts for points P on family `fam`"""
    parts = spec['fam'][fam]
    W = part_weights(parts, P)
    col = W @ np.array([p.col for p in parts])
    tint = W @ np.array([p.tint for p in parts], float)
    own = {'fam': np.full(len(P), fam, dtype=object), 'tint': tint, 'W': W}
    return col, tint, own

def colour(spec, fam, P):
    col, tint, own = surface_info(spec, fam, P)
    col = col.copy()
    if fam.startswith('eye'):
        from species import paint_eye
        col = paint_eye(P, spec['eyes'][0 if fam.endswith('L') else 1])
    if spec.get('overlay'): col = spec['overlay'](P, col, own)
    return np.clip(col, 0, 1), tint

def build(spec, h=.004, only=None):
    out = []
    for fam, parts in spec['fam'].items():
        if only and fam not in only: continue
        fine = .35 if fam.startswith(('pupil', 'glint', 'iris')) else .6 if fam.startswith(('eye', 'beak', 'comb', 'wattle', 'leg', 'nose', 'mouth')) else 1
        hf = h * spec.get('res', {}).get(fam, fine)
        v, f = mesh_family(parts, h=hf)
        out.append((fam, v, f))
    return out
