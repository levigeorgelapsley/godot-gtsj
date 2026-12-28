# The Polo's wheels, and what's in front of him inside it: dash, dials, steering wheel, doors, mirror. Run: blender -b --python tools/polo-parts.py   (about a minute). Writes data/polo.gz (src/Polo.cs reads it) and textures/polo_dials.png.
# In the game's units and its axes: x the way the car goes, y up, z to the right. The wheel's outside is +z. The dash and doors are measured from his eyes; the steering wheel lies flat, its x towards the top of it
import bpy, bmesh, gzip, math, os, random, struct
import numpy as np
from mathutils import Matrix, Vector, Euler
from mathutils.bvhtree import BVHTree
HERE = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); D = os.environ.get('POLO_OUT', '')
random.seed(4); bpy.ops.wm.read_factory_settings(use_empty=True); S = bpy.context.scene
# colour; how shiny; how much a metal; the grain on it (inside: 0 none, .5 moulded plastic, 1 leather; 2 a mirror, 3 lit from behind)
M = {}
def mat(n, c, gloss, metal=0., grain=0.): M[n] = (c, gloss, metal, grain); bpy.data.materials.new(n); return n
rubber = mat('rubber', (.018, .018, .019), .12); cut = mat('cut', (.005, .005, .005), 0); worn = mat('worn', (.03, .03, .031), .08); alloy = mat('alloy', (.50, .52, .55), 1.2, .5); lip = mat('lip', (.62, .64, .67), 1.35, .65); well = mat('well', (.035, .037, .04), .3, .2); disc = mat('disc', (.23, .22, .215), 1., .7); cap = mat('cap', (.012, .012, .013), .9)
soft = mat('soft', (.046, .046, .049), .32, 0, .5); hard = mat('hard', (.070, .070, .075), .42, 0, .5); dark = mat('dark', (.006, .006, .007), .25); piano = mat('piano', (.008, .008, .009), 2.2); satin = mat('satin', (.42, .43, .45), 1.6, .6); hide = mat('hide', (.026, .025, .025), .75, 0, 1.); stitch = mat('stitch', (.13, .13, .135), .1); nick = mat('nick', (.009, .009, .009), .05); cloth = mat('cloth', (.105, .108, .122), .06, 0, .5); pale = mat('pale', (.55, .56, .58), .3); red = mat('red', (.5, .02, .015), .5); mirror = mat('mirror', (.8, .8, .8), 1., 0, 2.); screen = mat('screen', (.012, .03, .042), 2., 0, 3.); lit = mat('lit', (.55, .62, .66), .3, 0, 3.)
O = []
def add(o, m, bevel=0., seg=2, at=None, turn=None, angle=35):
    if o.name not in S.collection.objects: S.collection.objects.link(o)
    o.data.materials.clear(); o.data.materials.append(bpy.data.materials[m])
    if bevel: b = o.modifiers.new('b', 'BEVEL'); b.width = bevel; b.segments = seg; b.limit_method = 'ANGLE'; b.angle_limit = math.radians(30); b.harden_normals = False
    for p in o.data.polygons: p.use_smooth = True
    e = o.modifiers.new('e', 'EDGE_SPLIT'); e.split_angle = math.radians(angle)
    o.matrix_world = Matrix.LocRotScale(Vector(at or (0, 0, 0)), Euler(turn or (0, 0, 0)), None); O.append(o); return o
# (out: which way it faces, for something that isn't shut)
def shape(V, F, m, out=None, **k): me = bpy.data.meshes.new('s'); me.from_pydata([tuple(v) for v in V], [], F); me.update(); b = bmesh.new(); b.from_mesh(me); bmesh.ops.remove_doubles(b, verts=b.verts, dist=1e-4); bmesh.ops.recalc_face_normals(b, faces=b.faces); b.faces.ensure_lookup_table(); out and sum(f.normal.dot(Vector(out)) * f.calc_area() for f in b.faces) < 0 and bmesh.ops.reverse_faces(b, faces=b.faces); b.to_mesh(me); b.free(); return add(bpy.data.objects.new('s', me), m, **k)
def box(at, size, m, bevel=.1, turn=None, seg=2): x, y, z = (q / 2 for q in size); V = [(a * x, b * y, c * z) for a in (-1, 1) for b in (-1, 1) for c in (-1, 1)]; return shape(V, [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)], m, bevel=min(bevel, min(size) * .45), at=at, turn=turn, seg=seg)
# turned on a lathe round z: (how far out, how far along). m: a colour, or one for each step of it
def turned(P, m, n=48, at=None, turn=None, paint=None, shut=False):
    V = [(math.cos(a) * r, math.sin(a) * r, z) for r, z in P for a in (i / n * math.tau for i in range(n))]; ms = m if isinstance(m, list) else [m] * (len(P) - 1)
    F = [(j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i) for j in range(len(P) - 1) for i in range(n)]; me = bpy.data.meshes.new('t'); me.from_pydata(V, [], F); me.update(); o = bpy.data.objects.new('t', me); add(o, ms[0], at=at, turn=turn, angle=50)
    names = list(dict.fromkeys(ms + ([paint[1]] if paint else []))); me.materials.clear(); [me.materials.append(bpy.data.materials[q]) for q in names]
    for k, p in enumerate(me.polygons): j, i = divmod(k, n); p.material_index = names.index(paint[1] if paint and paint[0](j, i) else ms[j])
    b = bmesh.new(); b.from_mesh(me); bmesh.ops.remove_doubles(b, verts=b.verts, dist=1e-4); bmesh.ops.recalc_face_normals(b, faces=b.faces)
    # (open at the back: so which way is out goes by the lathe, and not by a guess)
    b.to_mesh(me); b.free(); return o
def tube(P, r, m, n=10, ring=False, flat=1.):
    P = [Vector(p) for p in P]; k = len(P); V, F = [], []; up = None
    for i, p in enumerate(P):
        d = ((P[(i + 1) % k] - P[i - 1]) if ring or 0 < i < k - 1 else (P[1] - P[0]) if i == 0 else (P[-1] - P[-2])).normalized(); up = d.orthogonal().normalized() if up is None else (up - d * up.dot(d)).normalized(); s = d.cross(up); R = r[i] if isinstance(r, (list, tuple)) else r
        V += [p + up * math.cos(a) * R + s * math.sin(a) * R * flat for a in (j / n * math.tau for j in range(n))]
    for i in range(k if ring else k - 1): F += [(i * n + j, i * n + (j + 1) % n, ((i + 1) % k) * n + (j + 1) % n, ((i + 1) % k) * n + j) for j in range(n)]
    if not ring: F += [tuple(range(n))[::-1], tuple(range((k - 1) * n, k * n))]
    return shape(V, F, m, angle=60)
# everything made since the last time, as one lump: corner by corner, and how much of the sky each can see (rays, against the lump itself and whatever else is in the way)
def lump(name, reach, floor, extra=None):
    global O; dg = bpy.context.evaluated_depsgraph_get(); V, N, K, T = [], [], [], []; av, af = [], []
    for o in O:
        e = o.evaluated_get(dg); me = e.to_mesh(); me.calc_loop_triangles(); w = o.matrix_world; nm = w.to_3x3().inverted().transposed(); b = len(av); av += [w @ v.co for v in me.vertices]; cn = me.corner_normals
        for t in me.loop_triangles:
            af.append(tuple(b + i for i in t.vertices))
            for l, i in zip(t.loops, t.vertices): V.append(w @ me.vertices[i].co); N.append((nm @ cn[l].vector).normalized()); K.append(me.materials[t.material_index].name)
        e.to_mesh_clear()
    if extra: b = len(av); av += [Vector(v) for v in extra[0]]; af += [tuple(b + i for i in f) for f in extra[1]]
    tree = BVHTree.FromPolygons(av, af); dirs = []
    for i in range(40): z = 1 - (i + .5) / 40; a = i * 2.39996; dirs.append((math.sqrt(1 - z * z) * math.cos(a), math.sqrt(1 - z * z) * math.sin(a), z))
    seen, out, ix, idx = {}, [], [], {}
    for v, n, k in zip(V, N, K):
        key = (round(v.x, 3), round(v.y, 3), round(v.z, 3), round(n.x, 1), round(n.y, 1), round(n.z, 1), k)
        if key not in idx:
            q = (key[:6]); 
            if q not in seen:
                t = n.orthogonal().normalized(); s = n.cross(t); hit = 0.; tot = 0.
                for x, y, z in dirs:
                    h = tree.ray_cast(v + n * .03, t * x + s * y + n * z, reach); w = .35 + z; tot += w
                    if h[0] is not None: hit += w * (1 - h[3] / reach) ** .5
                seen[q] = max(floor, 1 - hit / tot)
            idx[key] = len(out); out.append((v, n, k, seen[q]))
        ix.append(idx[key])
    O = []; print('POLO', name, len(ix) // 3, 'triangles', len(out), 'points'); return name, out, ix
lumps = []

# ---------------------------------------------------------------- a wheel: the tyre, 195/55 on a 16
N = 96; groove = lambda z: [(5.78, z - .13), (5.52, z - .10), (5.52, z + .10), (5.78, z + .13)]
prof = [(3.92, -1.72), (4.12, -1.86), (4.5, -1.98), (4.9, -2.03), (5.3, -1.96), (5.58, -1.80), (5.72, -1.55)] + groove(-.98) + groove(-.33) + groove(.33) + groove(.98) + [(5.72, 1.55), (5.66, 1.72), (5.55, 1.84), (5.40, 1.93), (5.36, 1.93), (5.34, 1.98), (4.95, 2.06), (4.60, 2.05), (4.56, 2.02), (4.36, 1.98), (4.22, 1.98), (4.14, 2.02), (4.04, 1.98), (3.94, 1.82), (3.90, 1.55)]
ms = []
for (r0, z0), (r1, z1) in zip(prof, prof[1:]): ms.append(cut if r0 < 5.6 and r1 < 5.6 and abs(z0) < 1.3 and abs(z0 - z1) < .3 else worn if min(r0, r1) > 5.7 and abs(z0) < 1.6 else rubber)
edge = [i for i in range(len(prof) - 1) if min(prof[i][0], prof[i + 1][0]) > 5.3 and max(abs(prof[i][1]), abs(prof[i + 1][1])) > 1.1]
turned(prof, ms, N, paint=(lambda j, i: j in edge and i % 3 == 0 or ms[j] == worn and (i * 2 + j) % 8 == 0, nick))
turned([(4.02, 1.90), (4.07, 1.80), (4.05, 1.70), (3.90, 1.62), (3.78, 1.35), (3.70, .6), (3.60, -.6), (3.62, -1.6), (3.95, -1.78)], [lip, lip, lip, alloy, alloy, well, well, well], 72)
turned([(4.02, 1.90), (3.92, 1.92), (3.80, 1.80), (3.72, 1.40)], [lip, lip, alloy], 72)
# five pairs of spokes, dished, thinner towards the rim
for k in range(5):
    for s in (-1, 1):
        a = k / 5 * math.tau + math.pi / 2; R = Matrix.Rotation(a, 3, 'Z'); V, F = [], []; J = [(.55, .19, .33, 1.38, .62), (1.2, .30, .27, 1.30, .60), (2.2, .60, .22, 1.36, .55), (3.2, .93, .22, 1.58, .50), (3.86, 1.16, .27, 1.72, .46)]
        for x, off, w, top, th in J: V += [R @ Vector(p) for p in ((x, s * off - w, top - th), (x, s * off - w, top - .06), (x, s * off - w * .55, top), (x, s * off + w * .55, top), (x, s * off + w, top - .06), (x, s * off + w, top - th))]
        for j in range(len(J) - 1): F += [(j * 6 + i, j * 6 + (i + 1) % 6, (j + 1) * 6 + (i + 1) % 6, (j + 1) * 6 + i) for i in range(6)]
        shape(V, F, alloy, bevel=.05, seg=1, angle=50)
turned([(1.12, .7), (1.14, 1.22), (1.06, 1.34), (.70, 1.36), (.64, 1.28), (.62, 1.28)], alloy, 40); turned([(.60, 1.20), (.60, 1.40), (.54, 1.47), (.30, 1.53), (.001, 1.54)], cap, 32); turned([(.50, 1.475), (.50, 1.51), (.44, 1.53), (.42, 1.50)], lip, 32)
for k in range(5): a = (k + .5) / 5 * math.tau + math.pi / 2; turned([(.16, 1.42), (.155, 1.20), (.001, 1.18)], cap, 10, at=(math.cos(a) * .88, math.sin(a) * .88, -.04)); turned([(.09, 1.18), (.09, 1.33), (.06, 1.36), (.001, 1.36)], disc, 6, at=(math.cos(a) * .88, math.sin(a) * .88, -.04))
turned([(2.85, .02), (2.85, .22), (2.82, .24), (1.35, .24), (1.30, .30), (1.28, .62), (.5, .64)], [disc, disc, disc, well, well, well], 48); turned([(3.62, -.9), (.3, -.9)], cut, 24)
tube([(4.0, .35, 1.86), (4.45, .39, 2.14)], [.055, .045], cap, 6)
lumps.append(lump('wheel', 1.6, .12))

# ---------------------------------------------------------------- the dash, from his eyes. It goes right across the car: its middle is 6.2 to the left of him
MID, HALF = -6.2, 14.6; ez = lambda t: t * t * (3 - 2 * t); clamp = lambda x: min(1, max(0, x))
bump = lambda z: ez(clamp(1 - (abs(z) - 3.35) / 1.3))      # the hood over the dials, in front of him
def rim(z):   # across it: from the glass back to him, over the edge and down
    b = bump(z); end = clamp((abs(z - MID) - HALF + 2.2) / 2.2) ** 2; c = clamp(1 - (abs(z - MID) - 2.6) / 1.6); c = ez(c)
    lip = 1 - .7 * b; top = -4.95 + 1.85 * b - .25 * end; f = 11.55 - 1.0 * b + .6 * end - .55 * c
    return [(27, -6.2), (20.5, -5.05 + .3 * b), (16, -4.98 + 1.0 * b - .2 * end), (13.4, top + .10), (f + .75, top + .06), (f + .28, top - .06), (f, top - .32 * lip), (f + .04, top - .62 * lip), (f + .35, top - .85 * lip), (f + .75 + .75 * b, top - 1.05 * lip)]
Z = sorted(set([MID + HALF * math.sin(i / 60 * math.pi - math.pi / 2) for i in range(61)] + [-4 + i * .125 for i in range(65)])); V, F = [], []
for z in Z: V += [(x, y, z) for x, y in rim(z)]
n = 10; F = [(j * n + i, j * n + i + 1, (j + 1) * n + i + 1, (j + 1) * n + i) for j in range(len(Z) - 1) for i in range(n - 1)]; shape(V, F, soft, angle=80, out=(-.3, 1, 0))
# the seam sewn along the brow
for i in range(150): z = MID - HALF + 1 + i * (2 * HALF - 2) / 149; q = rim(z); box((q[4][0] + .25, q[4][1] + .02, z), (.035, .02, .12), stitch, .005, seg=1)
# the face under it: a bright strip, a panel, the knees of it
def face(P, m, z0=MID - HALF, z1=MID + HALF, bevel=.12, seg=2): n = len(P); shape([(x, y, z0) for x, y in P] + [(x, y, z1) for x, y in P], [tuple(range(n)), tuple(range(n, 2 * n))[::-1]] + [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)], m, bevel=bevel, seg=seg)
face([(12.0, -5.7), (16, -5.7), (16, -8.2), (12.35, -8.2)], hard); face([(11.98, -7.02), (13, -7.02), (13, -7.26), (12.0, -7.26)], satin, bevel=.05); face([(12.5, -8.2), (17, -8.2), (17, -14), (14.2, -14), (12.75, -10.8)], hard, bevel=.3, seg=3)
box((12.62, -9.6, -13.3), (.18, 2.1, 7.0), soft, .22, (0, 0, .06), 3); box((12.48, -8.95, -13.3), (.12, .22, 1.3), dark, .06)      # the glovebox, and its catch
def vent(z, w, h, y=-6.35, x=11.86, blades=4):
    box((x + .14, y, z), (.5, h + .34, w + .34), satin, .1, (0, 0, .05)); box((x + .08, y, z), (.55, h + .10, w + .10), piano, .06, (0, 0, .05)); box((x + .02, y, z), (.5, h - .12, w - .12), dark, .03, (0, 0, .05))
    for i in range(blades): box((x - .26, y - h / 2 + (i + .5) * h / blades, z), (.30, .07, w - .1), hard, .02, (0, 0, -.25), 1)
    for i in range(5): box((x - .06, y, z - w / 2 + (i + .5) * w / 5), (.2, h - .1, .05), dark, .01, seg=1)
    box((x - .42, y, z), (.12, .17, .42), satin, .05)
vent(-3.9 - .75, 2.7, 1.05); vent(-7.75, 2.7, 1.05); vent(6.35, 2.2, 1.05); vent(-18.7, 2.3, 1.05)
# the middle of it: a wireless with a lit face, its keys and knobs; the heater's three; and down to the gears
face([(11.55, -7.35), (13, -7.35), (13.5, -13.6), (12.25, -13.6), (11.95, -10.9)], hard, MID - 3.35, MID + 3.35, .25, 3); lean = (0, 0, .11)
box((11.68, -8.55, MID), (.22, 1.95, 6.0), piano, .16, lean, 3); box((11.56, -8.36, MID), (.10, 1.25, 3.5), screen, .05, lean)
for s in (-1, 1): turned([(.40, 0), (.40, .34), (.35, .40), (.30, .38), (.001, .37)], [satin, satin, piano, piano], 28, at=(11.60, -8.45, MID + s * 2.42), turn=(0, -math.pi / 2, .11)); [box((11.60 + .02, -7.95 - j * .0, MID + s * 2.42), (.02, .02, .02), piano, .004) for j in range(1)]
for i in range(6): box((11.70, -9.27, MID - 1.55 + i * .62), (.12, .24, .52), hard, .04, lean); box((11.633, -9.27, MID - 1.55 + i * .62), (.02, .05, .16), pale, .004, lean, 1)
for i, z in enumerate((-2.1, 0, 2.1)):
    y, x = -10.55, 11.80; turned([(.86, 0), (.86, .10), (.80, .14), (.68, .14)], [satin, satin, dark], 36, at=(x + .02, y, MID + z), turn=(0, -math.pi / 2, .13)); turned([(.66, .02), (.60, .52), (.54, .58), (.001, .56)], [soft, soft, piano], 32, at=(x + .02, y, MID + z), turn=(0, -math.pi / 2, .13)); box((x - .585, y + .30, MID + z), (.02, .30, .07), pale, .005, (0, 0, .13), 1)
    for k in range(11): a = math.radians(-135 + k * 27); box((x + .10 - math.cos(a) * .1, y + math.cos(a) * 1.02, MID + z + math.sin(a) * 1.02), (.03, .07, .07), pale if i else (red if k > 5 else pale), .01, lean, 1)
for i in range(5): box((12.05, -12.05, MID - 1.9 + i * .95), (.2, .5, .78), piano, .07, (0, 0, .1)); box((11.94, -12.05, MID - 1.9 + i * .95), (.02, .10, .22), red if i == 2 else pale, .004, (0, 0, .1), 1)
# between the seats: a tray, the lever in its boot, the handbrake
face([(12.6, -13.4), (12.8, -16), (-4, -16), (-4, -13.9), (6.5, -13.5)], hard, MID - 2.4, MID + 2.4, .3, 3); box((9.6, -13.35, MID), (3.6, .2, 3.4), dark, .1); turned([(1.35, 0), (1.28, .12), (1.15, .16)], satin, 36, at=(6.6, -13.42, MID), turn=(-math.pi / 2, 0, 0))
turned([(1.18, 0), (1.10, .35), (.92, .5), (.90, .75), (.72, .95), (.66, 1.2), (.46, 1.45), (.30, 1.75), (.24, 2.0)], hide, 24, at=(6.6, -13.35, MID), turn=(-math.pi / 2, 0, 0)); tube([(6.6, -11.5, MID), (6.35, -10.6, MID)], .16, satin, 12); turned([(.001, -.62), (.30, -.60), (.42, -.42), (.50, -.05), (.52, .22), (.42, .44), (.001, .52)], hide, 28, at=(6.25, -10.2, MID), turn=(-math.pi / 2, 0, .2)); turned([(.36, .47), (.34, .53), (.001, .55)], satin, 24, at=(6.25, -10.2, MID), turn=(-math.pi / 2, 0, .2))
tube([(1.4, -13.4, MID + .9), (-.5, -12.9, MID + .9), (-3, -12.2, MID + .9)], [.22, .30, .33], hide, 12)
# the dials, down in their hood: two wells with bright rings, and a wee screen between. (Their faces are put in by src/Polo.cs)
box((12.42, -5.30, 0), (.3, 3.3, 7.4), dark, .1, (0, 0, .3))
for z in (-1.62, 1.62): turned([(1.30, -.05), (1.42, .30), (1.46, .42), (1.52, .42), (1.55, .30), (1.56, 0)], [piano, satin, satin, satin, dark], 56, at=(12.02, -5.22, z), turn=(0, -math.pi / 2, .30))
box((12.0, -5.15, 0), (.06, 1.35, .78), screen, .03, (0, 0, .3))
# the column, its shroud, and a stalk to each side
tube([(9.4, -6.35, 0), (11, -7.05, 0), (13, -7.9, 0)], [.95, 1.12, 1.2], hard, 20)
for s in (-1, 1): tube([(10.0, -6.15, s * .8), (9.8, -5.95, s * 1.9), (9.55, -5.75, s * 3.1)], [.13, .11, .17], soft, 10); tube([(9.55, -5.75, s * 3.1), (9.51, -5.72, s * 3.3)], [.18, .16], satin, 10)
# the doors: a soft top rail, a cloth middle, an arm rest with the window switches in it, a pull, a pocket, a speaker
for s, zz in ((1, 8.0), (-1, -20.4)):
    def door(P, m, a, b, bevel=.15, seg=2): face(P, m, *sorted((zz + s * a, zz + s * b)), bevel, seg)
    door([(13, -5.35), (13, -6.3), (-20, -6.0), (-20, -4.9), (0, -4.9)], soft, -.55, 2.6, .45, 4); door([(13.4, -6.1), (13.4, -16), (-20, -16), (-20, -5.8)], hard, .25, 2.6); door([(9.5, -6.7), (8.4, -9.0), (-20, -9.0), (-20, -6.3)], cloth, .08, 1.0, .12); door([(9.9, -6.52), (9.9, -6.64), (-20, -6.24), (-20, -6.10)], satin, .0, 1.0, .03)
    door([(6.2, -9.25), (5.4, -10.4), (-9, -10.7), (-9, -9.0), (1, -9.0)], soft, -1.25, 1.0, .35, 4); box((3.2, -9.10, zz - s * .45), (2.9, .16, 1.1), piano, .1, (0, 0, -.04))
    for i in range(2 if s > 0 else 1): box((3.9 - i * 1.25, -8.99, zz - s * .45), (.85, .16, .62), hard, .07, (0, 0, .08))
    box((7.3, -7.55, zz - s * .02), (2.4, .85, .3), dark, .14); tube([(6.4, -7.55, zz - s * .12), (7.4, -7.5, zz - s * .30), (8.25, -7.5, zz - s * .16)], [.10, .13, .10], satin, 10)
    turned([(1.55, 0), (1.50, .14), (1.36, .16), (1.30, .08), (.001, .10)], [satin, soft, soft, dark], 36, at=(8.6, -12.6, zz + s * .24), turn=(0, 0 if s < 0 else math.pi, 0)); door([(5.5, -13.2), (5.5, -15.6), (-9, -15.6), (-9, -13.0)], soft, -.7, 1.0, .25, 3)
# the mirror: a rounded shell on a stalk
def oval(w, h, x, k=30): return [(x, (abs(math.sin(a)) ** .55) * math.copysign(h, math.sin(a)), (abs(math.cos(a)) ** .55) * math.copysign(w, math.cos(a))) for a in (i / k * math.tau for i in range(k))]
R = Matrix.Rotation(.25, 3, 'Y') @ Matrix.Rotation(.13, 3, 'Z'); base = Vector((9.4, 2.75, MID)); V, F, k = [], [], 30
for w, h, x in ((1.2, .35, .75), (2.0, .62, .6), (2.28, .72, .2), (2.30, .73, -.02), (2.24, .68, -.07)): V += [base + R @ Vector(p) for p in oval(w, h, x, k)]
for j in range(4): F += [(j * k + i, j * k + (i + 1) % k, (j + 1) * k + (i + 1) % k, (j + 1) * k + i) for i in range(k)]
F += [tuple(range(k))]; shape(V, F, soft, angle=50); shape([base + R @ Vector(p) for p in oval(2.22, .66, -.065, k)], [tuple(range(k))], mirror, out=(-1, 0, 0)); tube([base + Vector((.6, .1, 0)), base + Vector((1.6, .9, 0)), base + Vector((1.9, 1.9, 0))], [.22, .2, .32], soft, 12)
# the seat beside him: stuffed, its sides standing up round whoever's in it, cloth down the middle and hide round the outside, sewn between
def pad(at, along, front, size, sides):   # size: half how wide, how thick, how long. sides: how far they stand up
    w, th, ln = size; A, Fr = Vector(along).normalized(), Vector(front).normalized(); Zz = Vector((0, 0, 1)); V, F, n, R = [], [], 40, 18
    for j in range(R + 1):
        t = j / R; e = max(0, 1 - (2 * abs(t - .5)) ** 6) ** .5; e = .35 + .65 * e
        for i in range(n):
            a = i / n * math.tau; c, s = math.cos(a), math.sin(a); x = math.copysign(abs(c) ** .45, c); y = math.copysign(abs(s) ** .6, s); up = sides * ez(clamp((abs(x) - .52) / .3)) * (1 - ez(clamp((abs(x) - .9) / .1)) * .5) if y > 0 else 0; line = .05 * math.exp(-((abs(x) - .55) / .03) ** 2) + (.035 * (1 + math.cos((t * 6) * math.tau)) if abs(x) < .53 else 0) if y > .3 else 0
            V.append(Vector(at) + A * (t * ln) + Zz * (x * w * (.9 + .1 * e)) + Fr * ((y * th * .5 + up - line) * e))
    F = [(j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i) for j in range(R) for i in range(n)] + [tuple(range(n)), tuple(range(R * n, R * n + n))]; o = shape(V, F, hide, angle=70); o.data.materials.append(bpy.data.materials[cloth])
    for p in o.data.polygons:
        q = p.center - Vector(at)
        if abs(q.z) < w * .53 and p.normal.dot(Fr) > .5: p.material_index = 1
SZ = -12.5; pad((2.2, -10.6, SZ), (1, .10, 0), (-.10, 1, 0), (3.7, 2.4, 7.4), .75); pad((2.1, -11.0, SZ), (-.24, 1, 0), (1, .24, 0), (3.6, 2.3, 9.9), .85)
pad((-.45, -1.05, SZ), (-.12, 1, 0), (1, .12, 0), (1.9, 1.35, 2.2), .1); [tube([(-.2, -2.2, SZ + z), (-.45, -.4, SZ + z)], .11, satin, 10) for z in (-.8, .8)]
# (the roof and the seats are in the way of the light, though they're not in this)
roof = ([(-20, 4.4, MID - 13), (4, 4.4, MID - 13), (4, 4.4, MID + 13), (-20, 4.4, MID + 13)], [(0, 1, 2, 3)]); lumps.append(lump('dash', 5., .22, roof))

# ---------------------------------------------------------------- the steering wheel, lying flat: x to the top of it, y towards him, 2.9 to the middle of the rim (which src/Hands.cs holds on to)
Rm = 2.9; A = 96
def grip(a): t = min(abs(math.remainder(a - 1.05, math.tau)), abs(math.remainder(a + 1.05, math.tau))); return .235 + .035 * math.exp(-(t / .22) ** 2)
tube([(math.cos(a) * Rm, 0, math.sin(a) * Rm) for a in (i / A * math.tau for i in range(A))], [grip(i / A * math.tau) for i in range(A)], hide, 14, True, 1.12)
for i in range(120): a = i / 120 * math.tau; box((math.cos(a) * (Rm - .245), .02, math.sin(a) * (Rm - .245)), (.03, .025, .085), stitch, .004, (0, -a, 0), 1)
for a in (1.45, -1.45): c, s = math.cos(a), math.sin(a); face([(0, 0)] * 0 or [(0, 0), (1, 0), (1, 1)], soft) if False else None; box((c * 1.95, -.06, s * 1.95), (1.75, .26, .82), soft, .13, (0, -a, 0), 3); box((c * 2.0, .09, s * 2.0), (1.35, .06, .58), piano, .03, (0, -a, 0)); [box((c * (1.65 + i * .36) - s * j, .14, s * (1.65 + i * .36) + c * j), (.26, .06, .20), hard, .03, (0, -a, 0)) for i in range(3) for j in (-.14, .14)]
box((-1.95, -.06, 0), (1.75, .24, .95), soft, .12, None, 3); [tube([(-1.2, .06, z), (-2.0, .08, z * 1.0), (-2.68, .03, z * 1.25)], .055, satin, 8) for z in (-.42, .42)]
V, F, k = [], [], 40
for w, h, y in ((1.02, 1.22, -.55), (1.20, 1.40, -.2), (1.18, 1.38, .08), (1.02, 1.22, .24), (.70, .85, .33), (.30, .36, .36)): V += [((abs(math.cos(a)) ** .75) * math.copysign(w, math.cos(a)) - .06, y, (abs(math.sin(a)) ** .75) * math.copysign(h, math.sin(a))) for a in (i / k * math.tau for i in range(k))]
for j in range(5): F += [(j * k + i, j * k + (i + 1) % k, (j + 1) * k + (i + 1) % k, (j + 1) * k + i) for i in range(k)]
shape(V, F + [tuple(range(5 * k, 6 * k))], soft, angle=70); turned([(.40, 0), (.40, .06), (.35, .09), (.32, .05), (.001, .04)], [satin, satin, satin, piano], 32, at=(-.05, .33, 0), turn=(-math.pi / 2, 0, 0)); tube([(-.30, .385, 0), (.04, .385, 0)], .035, satin, 6); box((.15, .385, 0), (.24, .05, .24), satin, .02)
lumps.append(lump('steer', 1.5, .2))

# ---------------------------------------------------------------- the mirror on the right door (the left one is this turned about), where it is on the car. A painted shell, a black frame rolled in round the back of it, and the glass sunk in that and turned a bit towards him
paint = mat('paint', (1., .15, 0), 1., .3, 3.); frame = mat('frame', (.012, .012, .013), .5); K = 56; toe = .13; Mc = Vector((9.25, 18.62, 15.32)); Mf, Mo = Vector((math.cos(toe), 0, math.sin(toe))), Vector((-math.sin(toe), 0, math.cos(toe)))
def round_(s, f):   # a ring: how big, how far forward
    P = []
    for i in range(K):
        a = i / K * math.tau; c, q = math.cos(a), math.sin(a); z = math.copysign(abs(c) ** .62, c); y = math.copysign(abs(q) ** .66, q); P.append(Mc + Mo * (z * 1.66 * s - .10 * f) + Mf * f + Vector((0, (y * (.98 + .07 * z * (1 if y < 0 else -1) * -1) + .10 * z) * s - .05 * f, 0)))
    return P
def rings(Rs, m, shut=False, **k): V = [p for r in Rs for p in r]; F = [(j * K + i, j * K + (i + 1) % K, (j + 1) * K + (i + 1) % K, (j + 1) * K + i) for j in range(len(Rs) - 1) for i in range(K)]; return shape(V, F + ([tuple(range((len(Rs) - 1) * K, len(Rs) * K))] if shut else []), m, **k)
def out_(o, at=Mc + Mf * .8):   # open, so which way is out is told by where the middle is
    me = o.data; b = bmesh.new(); b.from_mesh(me); sum((f.calc_center_median() - at).dot(f.normal) for f in b.faces) < 0 and bmesh.ops.reverse_faces(b, faces=b.faces); b.to_mesh(me); b.free()
deep = 1.85; out_(rings([round_(.985, -.03)] + [round_((1 - (t / 14) ** 2.6) ** (1 / 2.3) if t < 14 else .02, t / 14 * deep) for t in range(15)], paint, shut=True, angle=70))
rings([round_(.985, -.03), round_(.955, -.075), round_(.915, -.06), round_(.895, .0), round_(.885, .28)], frame, angle=60, out=tuple(-Mf)); shape([p + Mf * ((p.y - Mc.y) * .10) for p in round_(.89, .10)], [tuple(range(K))], mirror, out=tuple(-Mf))
tube([(10.75, 16.35, 12.5), (10.62, 16.75, 13.1), (10.40, 17.25, 13.75), (10.2, 17.85, 14.35), (10.1, 18.3, 14.7)], [.74, .60, .52, .58, .6], frame, 18); box((10.7, 16.45, 12.62), (2.3, 1.0, .5), frame, .2, (.5, 0, 0), 3)
lumps.append(lump('side', 1.2, .35))

out = D and os.path.join(D, 'polo.gz') or os.path.join(HERE, 'data', 'polo.gz')
# each: how many points and corners; the points (x, y, z; facing; colour, by its root; how shiny over 2.5, metal, grain over 4); the corners, anticlockwise from outside (World.Lump turns them)
with gzip.GzipFile(out, 'wb', 9, mtime=0) as z:
    for name, P, ix in lumps:
        a = np.zeros(len(P), dtype=[('p', '<f4', 3), ('n', 'i1', 3), ('c', 'u1', 3), ('m', 'u1', 3)])
        for i, (v, n, k, o) in enumerate(P): c, g, mt, gr = M[k]; o = 1 if gr >= 2 else o; a[i] = (tuple(v), tuple(round(q * 127) for q in n), tuple(round(255 * math.sqrt(q * o)) for q in c), (round(255 * min(1, g / 2.5) * (.35 + .65 * o)), round(255 * mt), round(255 * gr / 4)))
        t = np.array(ix, '<i4').reshape(-1, 3); z.write(struct.pack('<ii', len(P), t.size)); z.write(a.tobytes()); z.write(t.tobytes())
print('POLO file', os.path.getsize(out))

# ---------------------------------------------------------------- the faces of the dials: how fast the engine is turning, and the car. A needle goes from 225 degrees round to -45
bpy.ops.wm.read_factory_settings(use_empty=True); S = bpy.context.scene; S.render.engine = 'CYCLES'; S.cycles.samples = 24; S.render.resolution_x, S.render.resolution_y = 1024, 512; S.view_settings.view_transform = 'Standard'
def glow(c): m = bpy.data.materials.new('g'); m.use_nodes = True; t = m.node_tree; t.nodes.clear(); e = t.nodes.new('ShaderNodeEmission'); e.inputs[0].default_value = (*c, 1); o = t.nodes.new('ShaderNodeOutputMaterial'); t.links.new(e.outputs[0], o.inputs[0]); return m
white, faint, rd, back = glow((.85, .88, .9)), glow((.30, .31, .32)), glow((.8, .03, .02)), glow((.006, .006, .007))
def bar(x, y, w, h, a, m, z=.1): bpy.ops.mesh.primitive_plane_add(size=1, location=(x, y, z), rotation=(0, 0, a)); o = bpy.context.object; o.scale = (w, h, 1); o.data.materials.append(m)
def text(s, x, y, size, m): c = bpy.data.curves.new('t', 'FONT'); c.body = s; c.size = size; c.align_x = 'CENTER'; c.align_y = 'CENTER'; c.offset = .004; o = bpy.data.objects.new('t', c); S.collection.objects.link(o); o.location = (x, y, .2); c.materials.append(m)
bar(0, 0, 9, 9, 0, back, 0)
for cx, top, big, wee, names, hot in ((-1, 7, 1, .25, [str(i) for i in range(8)], 6), (1, 220, 20, 10, [str(i * 20) for i in range(12)], 999)):
    v = 0.
    while v <= top + 1e-6:
        a = math.radians(225 - v / top * 270); b = abs(v / big - round(v / big)) < 1e-6; l = .115 if b else .06; r = .94 - l / 2; bar(cx + math.cos(a) * r, math.sin(a) * r, l, .022 if b else .011, a, rd if v >= hot else white if b else faint)
        if b: text(names[round(v / big)], cx + math.cos(a) * .68, math.sin(a) * .68, .17 if cx < 0 else .145, white)
        v += wee
    text('rpm x 1000' if cx < 0 else 'km/h', cx, -.36, .11, faint)
bar(1, -.62, .34, .10, 0, faint, .05); bar(1, -.62, .325, .085, 0, back, .06); text('084077', 1, -.62, .08, white)
for i, s in enumerate(('E', 'F')): text(s, -1.17 + i * .34, -.66, .09, rd if i == 0 else white)
[bar(-1.09 + i * .045, -.66, .03, .05, 0, white if i < 3 else faint) for i in range(5)]
c = bpy.data.cameras.new('c'); c.type = 'ORTHO'; c.ortho_scale = 4; o = bpy.data.objects.new('c', c); S.collection.objects.link(o); o.location = (0, 0, 5); S.camera = o; S.render.image_settings.file_format = 'PNG'; S.render.image_settings.color_mode = 'RGB'; S.render.filepath = os.path.join(D or os.path.join(HERE, 'textures'), 'polo_dials.png'); bpy.ops.render.render(write_still=True); print('POLO dials')
