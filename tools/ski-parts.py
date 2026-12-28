# The jet ski that's tied up at the jetties: one of the first stand-up sort, after a picture of a 1980s one: the hull and all on it, the pole (it lies down, and is lifted), and the handlebars. Run: blender -b --python tools/ski-parts.py   (under a minute). Writes data/ski.gz (src/Ski.cs reads it) and textures/ski_words.png.
# In the game's units and its axes: x the way it goes, y up from the water, z to the right. (The making of shapes, and the rays, are tools/polo-parts.py's)
import bpy, bmesh, gzip, math, os, struct
import numpy as np
from mathutils import Matrix, Vector, Euler
from mathutils.bvhtree import BVHTree
HERE = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); D = os.environ.get('SKI_OUT', '')
bpy.ops.wm.read_factory_settings(use_empty=True); S = bpy.context.scene
# colour; how shiny; how much a metal; what sort (0 smooth, .5 moulded plastic, 1 the mat, 4 painted: there the colour only says which half: red the deck, green the hull, blue neither)
M = {}
def mat(n, c, gloss, metal=0., sort=0.): M[n] = (c, gloss, metal, sort); bpy.data.materials.new(n); return n
shell = mat('shell', (1., 0, 0), 2.2, 0, 4.); hull = mat('hull', (0, 1., 0), 2.0, 0, 4.); rubber = mat('rubber', (.016, .016, .017), .35, 0, .5); plain = mat('plain', (0, 0, 1.), 2.2, 0, 4.); hard = mat('hard', (.028, .029, .031), .6, 0, .5); cut = mat('cut', (.004, .004, .004), .05); foam = mat('foam', (.040, .042, .046), .22, 0, 1.); pad = mat('pad', (.022, .022, .024), .4, 0, .5); satin = mat('satin', (.42, .43, .45), 1.4, .7); steel = mat('steel', (.55, .56, .58), 1.9, .9); red = mat('red', (.60, .015, .012), 1.6); green = mat('green', (.02, .32, .05), .9)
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
    O = []; print('SKI', name, len(ix) // 3, 'triangles', len(out), 'points'); return name, out, ix
lumps = []

# ---------------------------------------------------------------- the shape of it: smooth lines from back to front, x -18 to 20
def sp(P):
    X, Y = [p[0] for p in P], [p[1] for p in P]; n = len(P); m = [(Y[min(i + 1, n - 1)] - Y[max(i - 1, 0)]) / (X[min(i + 1, n - 1)] - X[max(i - 1, 0)]) for i in range(n)]
    def f(x):
        x = min(max(x, X[0]), X[-1]); i = max(0, min(n - 2, sum(x > q for q in X) - 1)); h = X[i + 1] - X[i]; t = (x - X[i]) / h; return (2 * t ** 3 - 3 * t * t + 1) * Y[i] + (t ** 3 - 2 * t * t + t) * h * m[i] + (3 * t * t - 2 * t ** 3) * Y[i + 1] + (t ** 3 - t * t) * h * m[i + 1]
    return f
def ss(a, b, x): t = min(1, max(0, (x - a) / (b - a))); return t * t * (3 - 2 * t)
WIDE = sp([(-18, 4.9), (-10, 5.25), (2, 5.35), (9, 4.95), (13.5, 4.0), (17, 2.8), (19.2, 1.35), (20, .15)]); BOND = sp([(-18, 0), (-6, .25), (4, .7), (12, 1.1), (20, 1.7)]); KEEL = sp([(-18, -2.9), (4, -3.0), (10, -2.7), (15, -1.7), (18.4, -.1), (20, 1.5)])
HOOD = sp([(-3, 7.0), (1, 6.8), (6, 6.2), (12.6, 5.1), (15.7, 4.6), (17.6, 3.7), (19.2, 2.5), (20, 1.8)]); GUN = sp([(-18, .5), (-17.2, 1.6), (-15.9, 3.1), (-14.6, 3.4), (-6, 3.5), (0, 3.6), (20, 3.6)]); FLOOR = .75
def parts(x, s):   # how high it is there, and how far in the side leans
    a = abs(s); yb = BOND(x); q = min(1, max(0, (a - .80) / .20)); hood = yb + (HOOD(x) - yb) * (1 - q ** 2.4) ** .55 - .25 * a * a; r = min(1, max(0, (a - .90) / .10)); gun = yb + (GUN(x) - yb) * (1 - r ** 2.2) ** .5; f = ss(.66, .75, a); floor = FLOOR + .45 * ss(-5, -1, x); tray = floor + (gun - floor) * f; T = ss(-1.9, .7, x); y = tray + (hood - tray) * T
    return max(y, yb) if a < 1 else yb, 1 - (.035 + .012 * T) * max(0, y - yb) * (f if x < .5 else 1)
deck = lambda x, s: parts(x, s)[0]
def low(x, s):
    a = abs(s); k, yb = KEEL(x), BOND(x); c = k + (yb - k) * .34
    return k + (c - k) * (a / .86) ** 1.1 if a < .86 else c + (yb - c) * ((a - .86) / .14) ** .8
def at(x, s, up=0.): y, w = parts(x, s); return Vector((x, y + up, s * WIDE(x) * w))
def flank(x, y, sg, out=0.):   # on its side, so high up
    a, b = .78, 1.
    for _ in range(24): m = (a + b) / 2; a, b = (m, b) if deck(x, m) > y else (a, m)
    p = at(x, a * sg); return p + Vector((0, 0, sg * out))
side = [0, .12, .24, .36, .48, .57, .62, .655, .675, .69, .705, .72, .735, .755, .78, .80, .82, .84, .86, .88, .90, .91, .92, .93, .94, .95, .96, .97, .98, .987, .993, .997, 1]; SS = [-q for q in side[:0:-1]] + side
XS = sorted(set([round(-18 + i * .3, 3) for i in range(14)] + [round(-13.5 + i * .75, 3) for i in range(15)] + [round(-2.5 + i * .2, 3) for i in range(20)] + [round(1.8 + i * .5, 3) for i in range(36)] + [19.7, 19.9, 20.]))
n = len(SS); V = [tuple(at(x, s)) for x in XS for s in SS]; F = [(i * n + j, i * n + j + 1, (i + 1) * n + j + 1, (i + 1) * n + j) for i in range(len(XS) - 1) for j in range(n - 1)]; shape(V, F, shell, out=(0, 1, 0), angle=70)
lowside = [0, .1, .25, .4, .55, .7, .8, .85, .86, .87, .9, .95, 1]; LS = [-q for q in lowside[:0:-1]] + lowside; m = len(LS); V = [(x, low(x, s), s * WIDE(x)) for x in XS for s in LS]
shape(V, [(i * m + j, i * m + j + 1, (i + 1) * m + j + 1, (i + 1) * m + j) for i in range(len(XS) - 1) for j in range(m - 1)], hull, out=(0, -1, 0), angle=24)
V = [(-18, low(-18, s), s * WIDE(-18)) for s in SS] + [tuple(at(-18, s)) for s in SS]; shape(V, [(j, j + 1, n + j + 1, n + j) for j in range(n - 1)], hull, out=(-1, 0, 0), angle=30)
# the join all the way round, with a rubber bumper on the nose and one on each back corner
rail = [(x, BOND(x), WIDE(x) + .03) for x in [-18.02] + XS[1:-3:2]] + [(20.05, 1.7, 0)]; rail += [(x, y, -z) for x, y, z in rail[-2::-1]]; tube(rail, .13, satin, 8)
nose = [(x, BOND(x) + .02, WIDE(x) + .16) for x in XS if 13.6 < x < 19.8] + [(20.45, 1.72, .55)]; nose += [(x, y, -z) for x, y, z in nose[::-1]]; tube(nose, [.12] + [.42] * (len(nose) - 2) + [.12], rubber, 12, flat=.8)
for s in (-1, 1):
    tube([(-15.2, BOND(-15.2), s * 5.1), (-16.2, .05, s * 5.2), (-17.9, .02, s * 5.12), (-18.35, .02, s * 4.6), (-18.4, .02, s * 3.2)], [.1, .36, .4, .4, .3], rubber, 10)
    turned([(.42, 0), (.42, .16), (.34, .22), (.001, .22)], hard, 16, at=(-18, -.9, s * 3.4), turn=(0, -math.pi / 2, 0)); box((-18.28, -.9, s * 3.4), (.12, .1, .55), cut, .02)
# the mat he stands on, and the padding along the top of each side
XM = [-17.7 + i * .6 for i in range(27)]; SM = [-.63, -.45, -.3, -.15, 0, .15, .3, .45, .63]; k = len(SM); V = [(x, FLOOR + .28 + .45 * ss(-5, -1, x), s * WIDE(x)) for x in XM for s in SM]; V += [(x, y - .3, z) for x, y, z in V]; b = len(XM) * k
F = [(i * k + j, i * k + j + 1, (i + 1) * k + j + 1, (i + 1) * k + j) for i in range(len(XM) - 1) for j in range(k - 1)]; E = [i * k for i in range(len(XM))] + [(len(XM) - 1) * k + j for j in range(1, k)] + [i * k + k - 1 for i in range(len(XM) - 2, -1, -1)] + [j for j in range(k - 2, 0, -1)]
shape(V, F + [(p, q, q + b, p + b) for p, q in zip(E, E[1:] + E[:1])], foam, angle=40)
for s in (-1, 1):
    X2 = [-15.2 + i * .5 for i in range(27)]; q = [.90, .87, .82, .77, .735]; lift = [.0, .30, .34, .30, .0]; shape([at(x, s * a, u if 0 < i2 < 26 else 0) for i2, x in enumerate(X2) for a, u in zip(q, lift)], [(i * 5 + j, i * 5 + j + 1, (i + 1) * 5 + j + 1, (i + 1) * 5 + j) for i in range(len(X2) - 1) for j in range(4)], pad, out=(0, 1, 0), angle=70)
# the bonnet is one lid: the gap along the bottom of it and up behind the nose, the strap that holds it down
G = [(x, 1.75 + (12.8 - x) * .062) for x in [12.8 - i * .6 for i in range(24)]]
for s in (-1, 1): tube([flank(x, y, s, -.03) for x, y in G], .07, cut, 6); tube([flank(12.75, 1.7 + i * .3, s, .10) for i in range(11)], [.12] + [.30] * 9 + [.12], rubber, 10, flat=.55); box(flank(12.75, 2.1, s, .2), (.8, .55, .25), satin, .08); box(flank(-1.0, 2.75, s, .02), (.5, .5, .3), hard, .1)
tube([at(12.75, a, -.03) for a in [-.80 + i * .1 for i in range(17)]], .085, cut, 6)
# the red block on the nose that the pole swings on, bolted down
X0 = [(16.0, 4.35, 1.25), (15.75, 5.15, 1.3), (14.9, 5.75, 1.5), (13.4, 6.15, 1.6), (12.2, 6.2, 1.55), (12.0, 5.2, 1.6)]; k = len(X0); V = [(x, y, s * w) for s in (-1, 1) for x, y, w in X0]; shape(V, [tuple(range(k)), tuple(range(k, 2 * k))[::-1]] + [(i, (i + 1) % k, k + (i + 1) % k, k + i) for i in range(k)], red, bevel=.14, seg=3)
for s in (-1, 1): [turned([(.24, 0), (.24, .12), (.001, .14)], steel, 6, at=(x, y, s * w), turn=(0 if s > 0 else math.pi, 0, 0)) for x, y, w in ((13.0, 5.75, 1.58), (14.5, 5.25, 1.5))]
tube([(20.0, 1.2, -.35), (20.8, .95, -.3), (21.0, .9, 0), (20.8, .95, .3), (20.0, 1.2, .35)], .13, steel, 10)
# the hose out of the nose and down the left of it, with its elbow and its clips
h = [flank(16.0, 3.0, -1, -.3), flank(16.0, 3.0, -1, .75), flank(15.3, 2.85, -1, 1.1), flank(13.6, 1.75, -1, .8), flank(11.8, .95, -1, .62), Vector((10.6, .1, -5.75))]; tube(h, [.62, .66, .62, .50, .50, .52], rubber, 16); tube([h[-1] + (h[-1] - h[-2]) * .02, h[-1] + (h[-1] - h[-2]) * .3], .62, hard, 16)
for q in (.15, .8): c = h[2].lerp(h[3], q); d = (h[3] - h[2]).normalized(); tube([c - d * .13, c + d * .13], .66, satin, 16)
# behind: the jet it goes by, the bucket that steers it, the plate under it
box((-17.0, -1.7, 0), (2.4, 2.0, 3.8), cut, .3); turned([(1.35, 0), (1.38, .5), (1.25, 1.1), (1.1, 1.6), (.96, 1.6), (.98, 1.1), (.9, .7), (.001, .6)], [steel, steel, steel, steel, cut, cut, cut], 32, at=(-17.9, -1.55, 0), turn=(0, -math.pi / 2, 0))
turned([(1.25, 0), (1.3, .2), (1.14, 1.2), (1.08, 1.25), (.98, 1.2), (1.1, .1)], [hard, hard, hard, hard, cut], 32, at=(-19.0, -1.55, 0), turn=(0, -math.pi / 2, 0)); box((-15.4, -2.98, 0), (6.0, .22, 3.6), satin, .08)
lumps.append(lump('ski', 5., .16))

# ---------------------------------------------------------------- the pole, lying down as it's left; about its hinge (13.3, 5.9). (x, top, bottom, half as wide as it is)
def beam(P, m, bev, seg=3): V = [(x, y, s * w) for x, t, b, w in P for s, y in ((1, t), (-1, t), (-1, b), (1, b))]; k = len(P); shape(V, [(i * 4 + j, i * 4 + (j + 1) % 4, i * 4 + 4 + (j + 1) % 4, i * 4 + 4 + j) for i in range(k - 1) for j in range(4)] + [(0, 1, 2, 3), (k * 4 - 1, k * 4 - 2, k * 4 - 3, k * 4 - 4)], m, bevel=bev, seg=seg, angle=45)
beam([(1.4, .35, -.45, 1.15), (.2, .72, -.62, 1.2), (-1.6, 1.25, -.25, 1.25), (-4.0, 1.85, .45, 1.3), (-7.0, 2.3, .9, 1.35), (-10.5, 2.5, 1.0, 1.4), (-13.6, 2.45, .65, 1.5), (-15.6, 1.95, .1, 1.55), (-17.2, 1.15, -.1, 1.45)], plain, .3, 4)
beam([(-13.4, 2.78, 2.0, 1.25), (-14.2, 2.95, 2.0, 1.75), (-16.2, 2.35, 1.3, 1.85), (-18.0, 1.35, .5, 1.75), (-18.5, .7, -.1, 1.5), (-18.4, -.2, -.4, 1.3)], pad, .22, 3); tube([(0, 0, -1.75), (0, 0, 1.75)], .34, steel, 16)
for s in (-1, 1): [turned([(.2, 0), (.2, .1), (.12, .16), (.001, .16)], steel, 12, at=(x, y, s * w), turn=(0 if s > 0 else math.pi, 0, 0)) for x, y, w in ((-12.4, 1.55, 1.46), (-14.6, 1.1, 1.52), (-.1, .0, 1.72))]
for s in (-1, 1): tube([(-1.5, -.2, s * .5), (-5, .55, s * .55), (-11, .85, s * .6), (-15.6, .0, s * .6), (-17.6, -.7, s * .5)], .15, rubber, 8)
lumps.append(lump('pole', 3., .25))

# ---------------------------------------------------------------- the handlebars, about the top of the pole
bar = [(-1.5, .75, 5.5), (-1.1, .85, 3.0), (-.35, .75, 1.5), (0, .35, .8)]; tube(bar + [(0, .3, 0)] + [(x, y, -z) for x, y, z in bar[::-1]], .27, satin, 14); box((0, .2, 0), (1.1, .8, 1.5), hard, .15); box((-.1, .95, 0), (1.15, .9, 3.0), pad, .3, (0, 0, .25), 4);
for s in (-1, 1):
    a, b = Vector((-1.13, .845, s * 3.15)), Vector((-1.52, .75, s * 5.6)); e = (b - a) / 16; tube([a + e * (i + q) for i in range(16) for q in (.0, .25, .5, .75)], [r for i in range(16) for r in (.46, .46, .40, .40)], rubber, 14); tube([a - e * .4, a + e * .5], .66, rubber, 18); tube([b - e * .3, b + e * .9], .58, rubber, 18)
tube([(-1.05, .5, 2.75), (-1.75, .1, 2.95), (-2.05, -.05, 3.6)], [.16, .15, .19], hard, 8, flat=1.6); box((-1.0, .80, 2.55), (.9, .95, .75), hard, .15); tube([(-.8, .4, 2.5), (.2, -.3, 1.7), (.7, -1.2, .9)], .12, rubber, 8)
box((-1.0, .85, -2.45), (1.0, 1.1, 1.1), hard, .18); turned([(.24, 0), (.24, .2), (.18, .26), (.001, .27)], red, 16, at=(-1.52, .98, -2.7), turn=(0, -math.pi / 2, 0)); turned([(.2, 0), (.2, .16), (.001, .2)], green, 16, at=(-1.52, .92, -2.12), turn=(0, -math.pi / 2, 0)); tube([(-.8, .4, -2.4), (.2, -.3, -1.7), (.7, -1.2, -.9)], .12, rubber, 8)
tube([(-1.35 - .1 * i / 60 + .22 * math.cos(i * .9), .35 - i * .035, -2.5 + .22 * math.sin(i * .9)) for i in range(64)], .065, red, 6)
lumps.append(lump('bars', 2.5, .25))

# the numbers above are 38 long; a real one (2.14 m by .62) beside a man of his size is 32, so it's all written out that much smaller (ski.gdshader has the same number)
SIZE = .84; BROAD = {'ski': 1.1}   # (and the hull a tenth broader than that, by request; the pole and the bars as they were)
out = os.path.join(D or os.path.join(HERE, 'data'), 'ski.gz')
# each: how many points and corners; the points (x, y, z; facing; colour, by its root; how shiny over 2.5, metal, what sort over 4); the corners, anticlockwise from outside (World.Lump turns them)
with gzip.GzipFile(out, 'wb', 9, mtime=0) as z:
    for name, P, ix in lumps:
        wide = BROAD.get(name, 1.); P = [(Vector((v.x, v.y, v.z * wide)), Vector((q.x, q.y, q.z / wide)).normalized(), k, o) for v, q, k, o in P]
        a = np.zeros(len(P), dtype=[('p', '<f4', 3), ('n', '<i2', 3), ('c', 'u1', 3), ('m', 'u1', 3)])
        for i, (v, q, k, o) in enumerate(P): c, g, mt, gr = M[k]; a[i] = (tuple(v * SIZE), tuple(round(w * 32767) for w in q), tuple(round(255 * math.sqrt(w * o)) for w in c), (round(255 * min(1, g / 2.5) * (.35 + .65 * o)), round(255 * mt), round(255 * gr / 4)))
        t = np.array(ix, '<i4').reshape(-1, 3); z.write(struct.pack('<ii', len(P), t.size)); z.write(a.tobytes()); z.write(t.tobytes())
print('SKI file', os.path.getsize(out))

# ---------------------------------------------------------------- what's written on it: white on black, three lines
bpy.ops.wm.read_factory_settings(use_empty=True); S = bpy.context.scene; S.render.engine = 'CYCLES'; S.cycles.samples = 32; S.render.resolution_x, S.render.resolution_y = 1024, 384; S.view_settings.view_transform = 'Standard'
white = bpy.data.materials.new('w'); white.use_nodes = True; t = white.node_tree; t.nodes.clear(); e = t.nodes.new('ShaderNodeEmission'); q = t.nodes.new('ShaderNodeOutputMaterial'); t.links.new(e.outputs[0], q.inputs[0])
FONT = 'C:/Windows/Fonts/ariblk.ttf'   # (Arial Black; where there's none, Blender's own)
def text(s, x, y, size, wide=1., slant=0., gap=1.):
    c = bpy.data.curves.new('t', 'FONT'); c.body = s; c.size = size; c.align_x = 'CENTER'; c.align_y = 'CENTER'; c.shear = slant; c.space_character = gap; o = bpy.data.objects.new('t', c); S.collection.objects.link(o); o.location = (x, y, 0); o.scale = (wide, 1, 1); c.materials.append(white)
    if os.path.exists(FONT): c.font = bpy.data.fonts.load(FONT)
text('Foylesaki', 0, .5, .60, 1.17, 0, .96); text('jet ski', 0, 0, .44, .9); text('440', 0, -.5, .44, 1.75, 0, .95)
c = bpy.data.cameras.new('c'); c.type = 'ORTHO'; c.ortho_scale = 4; o = bpy.data.objects.new('c', c); S.collection.objects.link(o); o.location = (0, 0, 5); S.camera = o; S.world = bpy.data.worlds.new('w'); S.world.color = (0, 0, 0); S.render.image_settings.file_format = 'PNG'; S.render.image_settings.color_mode = 'BW'; S.render.filepath = os.path.join(D or os.path.join(HERE, 'textures'), 'ski_words.png'); bpy.ops.render.render(write_still=True); print('SKI words')
