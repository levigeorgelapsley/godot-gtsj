# What the Ra wear (src/Ra.cs, src/People.cs): made in Blender round three of the game's own bodies (data/people.gz), and written to data/ra.gz with the same bones.
#   blender --background --factory-startup --python tools/ra.py -- FOLDER-TO-WORK-IN   (makes the three of them side by side, in under a minute, and leaves a picture there)
# The jumper, the coat, the hoodie and the trousers are let hang as cloth till they crease. The balaclavas and the hood are laid on the head from outside, a stitch at a time. A body here is (x the way he faces, -z, height), in metres
import bpy, bmesh, gzip, json, math, os, pickle, random, struct, subprocess, sys, time, numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from mathutils.kdtree import KDTree
here = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); T0 = time.time(); a = sys.argv[sys.argv.index('--') + 1:]; DIR = os.path.abspath(a[0]); os.makedirs(DIR, exist_ok=True); ONE = a[1] if len(a) > 1 else None
raw = gzip.open(os.path.join(here, 'data', 'people.gz'), 'rb').read(); n0 = struct.unpack('<i', raw[:4])[0]; J = json.loads(raw[4:4 + n0]); KIND = {'f32': '<f4', 'u8': 'u1', 'i8': 'i1', 'u32': '<u4', 'u16': '<u2', 'f16': '<f2'}
def got(e, w): return np.frombuffer(raw, KIND[e['t']], e['n'], 4 + n0 + e['at']).reshape(-1, w)
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; C = sc.collection
KNIT, WOOL, HERRING, TWILL, WEAVE, LEATHER, RIB, FLEECE = 2, 3, 4, 5, 7, 8, 11, 15; GARMENT = 6   # (the cloths in the game's own picture of them, and what person.gdshader calls all this)

class Shape:   # points, with everything the game wants to know of each
    def __init__(s): s.p, s.n, s.det, s.col, s.mt, s.w, s.f = [], [], [], [], [], [], []
    def add(s, o):
        k = len(s.p); s.p += o.p; s.n += o.n; s.det += o.det; s.col += o.col; s.mt += o.mt; s.w += o.w; s.f += [tuple(i + k for i in f) for f in o.f]
def near(bones): return dict(sorted(bones.items(), key=lambda q: -q[1])[:4])

class Man:
    def __init__(s, name):
        g = next(o for o in J['who'] if o['kind'] == name)['lod'][0]; s.name = name; p = got(g['p'], 3); s.P = [Vector((a, -c, b)) for a, b, c in p.tolist()]; s.N = [Vector((a, -c, b)).normalized() for a, b, c, _ in got(g['nor'], 4).tolist()]; s.D = got(g['det'], 2).tolist(); s.C = got(g['col'], 4).tolist(); s.M = got(g['mt'], 4).tolist(); s.B = got(g['bi'], 4).tolist(); s.W = got(g['bw'], 4).tolist(); s.F = got(g['i'], 3).tolist(); s.out = Shape()
        s.tree = KDTree(len(s.P)); [s.tree.insert(q, i) for i, q in enumerate(s.P)]; s.tree.balance()
    def bones(s, i): d = {}; [d.__setitem__(b, d.get(b, 0) + w / 255) for b, w in zip(s.B[i], s.W[i]) if w]; return d
    def like(s, p, ok=None):   # how the body nearest there moves
        i = s.tree.find(p, filter=(lambda k: ok(k)) if ok else None)[1]; return s.bones(i)
    def keep(s, want):   # some of him as he is
        o = Shape(); at = {}
        for f in s.F:
            if not all(want(i) for i in f): continue
            for i in f:
                if i not in at: at[i] = len(o.p); o.p.append(s.P[i]); o.n.append(s.N[i]); o.det.append(s.D[i]); o.col.append(s.C[i]); o.mt.append(s.M[i]); o.w.append(s.bones(i))
            o.f.append(tuple(at[i] for i in f))
        return o
    def cloth(s, want, stuff, colour, rough, grow=.07, bend=1.5, most=9000, pins=lambda p: False, out=0):   # a piece of what he has on, made fine, let go loose and let crease
        m = bpy.data.meshes.new('c'); used = sorted({i for f in s.F if all(want(i) for i in f) for i in f}); at = {i: k for k, i in enumerate(used)}; m.from_pydata([s.P[i] for i in used], [], [tuple(at[i] for i in f) for f in s.F if all(i in at for i in f)]); uv = m.uv_layers.new(name='det'); [uv.data.__getitem__(l.index).__setattr__('uv', s.D[used[l.vertex_index]]) for l in m.loops]
        o = bpy.data.objects.new('c', m); C.objects.link(o)
        for i in used:
            for b, w in s.bones(i).items(): (o.vertex_groups.get(str(b)) or o.vertex_groups.new(name=str(b))).add([at[i]], w, 'REPLACE')
        b = bmesh.new(); b.from_mesh(m); bmesh.ops.remove_doubles(b, verts=b.verts, dist=.0006); bmesh.ops.join_triangles(b, faces=b.faces, angle_face_threshold=.9, angle_shape_threshold=1.2, cmp_uvs=False); bmesh.ops.recalc_face_normals(b, faces=b.faces); b.to_mesh(m); b.free()
        bpy.ops.object.select_all(action='DESELECT'); bpy.context.view_layer.objects.active = o; o.select_set(True); q = o.modifiers.new('s', 'SUBSURF'); q.levels = q.render_levels = 1; bpy.ops.object.modifier_apply(modifier='s')
        if out: [v.__setattr__('co', v.co + v.normal * out) for v in m.vertices]
        body = o.copy(); body.data = m.copy(); C.objects.link(body); [v.__setattr__('co', v.co - v.normal * .004) for v in body.data.vertices]; k = body.modifiers.new('k', 'COLLISION'); body.collision.thickness_outer = .002; body.collision.cloth_friction = 12; body.collision.use_culling = False
        b = bmesh.new(); b.from_mesh(m); edge = {v.index for e in b.edges if e.is_boundary for v in e.verts}; b.free(); pin = o.vertex_groups.new(name='pin'); pin.add([v.index for v in m.vertices if v.index in edge or pins(v.co)], 1, 'REPLACE')
        z = o.modifiers.new('z', 'CLOTH'); t = z.settings; t.quality = 6; t.mass = .35; t.tension_stiffness = t.compression_stiffness = 12; t.shear_stiffness = 6; t.bending_stiffness = bend; t.shrink_min = -grow; t.vertex_group_mass = 'pin'; t.air_damping = 3; z.collision_settings.distance_min = .003; z.collision_settings.collision_quality = 2; z.point_cache.frame_start = 1; z.point_cache.frame_end = 26
        for fr in range(1, 27): sc.frame_set(fr)
        bpy.ops.object.modifier_apply(modifier='z'); bpy.data.objects.remove(body); sc.frame_set(1); far = max(v.co.length for v in m.vertices); print('  %s: %d points hung, %.0f s' % (s.name, len(m.vertices), time.time() - T0), flush=True); assert far < 2.5
        q = o.modifiers.new('sm', 'SMOOTH'); q.factor = .4; q.iterations = 2; bpy.ops.object.modifier_apply(modifier='sm')
        if len(m.vertices) > most: q = o.modifiers.new('d', 'DECIMATE'); q.ratio = most / len(m.vertices); bpy.ops.object.modifier_apply(modifier='d')
        return s.took(o, stuff, colour, rough)
    def took(s, o, stuff, colour, rough):   # out of Blender again. stuff, colour: one, or by where it is
        m = o.data; out = Shape(); names = {g.index: g.name for g in o.vertex_groups}; at = {}; uv = m.uv_layers.active.data; m.calc_loop_triangles()
        for t in m.loop_triangles:
            f = []
            for l in t.loops:
                v = m.vertices[m.loops[l].vertex_index]; d = uv[l].uv; key = (v.index, round(d.x, 3), round(d.y, 3))
                if key not in at:
                    at[key] = len(out.p); c = colour(v.co) if callable(colour) else colour; u = stuff(v.co) if callable(stuff) else stuff; out.p.append(v.co.copy()); out.n.append(v.normal.copy()); out.det.append((d.x, d.y)); out.col.append([*c, 255]); out.mt.append([u, GARMENT, rough, 0]); out.w.append(near({int(names[g.group]): g.weight for g in v.groups if names[g.group] != 'pin' and g.weight > 0}))
                f.append(at[key])
            out.f.append(tuple(f))
        bpy.data.objects.remove(o); return out

    def shell(s, solid, off, low, holes, stuff, colour, rough, rows=64, around=112, soft=5, bunch=0, rim=.004, sag=0, crown=1.64):
        # laid on his head from outside: rows of stitches from the crown to `low`. holes: (across, up, half across, half up), seen from in front
        a0 = Vector((.022, 0, crown)); grid = []; V = []
        def cast(d, h):   # from well out, in
            c = Vector((a0.x, 0, h)); r = solid.ray_cast(c + d * .4, -d); return .4 - r[3] if r[0] else .07
        up = rows // 3; rad = []; where = []
        for j in range(rows):
            line = []; wh = []
            for i in range(around):
                a = math.tau * i / around; d = Vector((math.cos(a), math.sin(a), 0))
                if j < up: e = (j + .35) / up * math.pi / 2; q = Vector((d.x * math.sin(e), d.y * math.sin(e), math.cos(e))); wh.append((q, crown))
                else: wh.append((d, crown - (crown - low) * (j - up) / (rows - 1 - up)))
                line.append(cast(*wh[-1]))
            rad.append(line); where.append(wh)
        rad = np.array(rad); top = rad.copy()
        for _ in range(soft): rad = np.maximum(rad * .35 + .65 * (np.roll(rad, 1, 1) + np.roll(rad, -1, 1) + np.vstack([rad[:1], rad[:-1]]) + np.vstack([rad[1:], rad[-1:]])) / 4, top - .002)   # (wool goes over a hollow, and not through a nose)
        def at(j, i):
            d, h = where[j][i % around]; a = math.tau * i / around; t = max(0, (1.545 - h) / .08) if j >= up else 0; fold = bunch * min(t, 1) * (math.sin(h * 420 + 2.1 * math.sin(a * 2 + 1)) + .5 * math.sin(h * 250 + a * 3)); r = rad[j][i % around] + off + fold + (sag * max(0, -d.x) if sag else 0); return Vector((a0.x, 0, h)) + d * r
        V = [[at(j, i) for i in range(around)] for j in range(rows)]
        def inside(p, k=1.0): return any(p.x > .02 and (abs((p.y - y) / (w * k)) ** 2.4 + abs((p.z - z) / (h * k)) ** 2.4) < 1 for y, z, w, h in holes)
        o = Shape(); idx = {}; per = sum((V[up][i] - V[up][(i + 1) % around]).length for i in range(around))
        outer = BVHTree.FromPolygons([p for l in V for p in l], [(j * around + i, j * around + (i + 1) % around, (j + 1) * around + (i + 1) % around, (j + 1) * around + i) for j in range(rows - 1) for i in range(around)])
        def snug(p):   # the edge of a hole is where the hole is, and not where the stitches happen to be
            best = min(holes, key=lambda q: ((p.y - q[0]) / q[2]) ** 2 + ((p.z - q[1]) / q[3]) ** 2); y, z, w, h = best; e = (abs((p.y - y) / w) ** 2.4 + abs((p.z - z) / h) ** 2.4) ** (1 / 2.4); q = Vector((.4, y + (p.y - y) / e, z + (p.z - z) / e)); r = outer.ray_cast(q, Vector((-1, 0, 0))); return r[0] if r[0] else p
        cut = [[inside(V[j][i]) for i in range(around)] for j in range(rows)]; run = 0; heights = [0]
        for j in range(1, rows): run += (V[j][0] - V[j - 1][0]).length if j < up else (V[j][around // 2] - V[j - 1][around // 2]).length; heights.append(run)
        def put(j, i):
            k = i % around; key = (j, i)
            if key not in idx: p = V[j][k]; p = snug(p) if cut[j][k] else p; idx[key] = len(o.p); o.p.append(p); o.det.append((i / around * per, heights[j])); o.n.append(Vector()); o.col.append([*(colour(p) if callable(colour) else colour), 255]); o.mt.append([stuff, GARMENT, rough, 0]); o.w.append(near(s.like(p, lambda q: s.M[q][1] in (1, 4))))
            return idx[key]
        for j in range(rows - 1):
            for i in range(around):
                q = [(j, i), (j + 1, i), (j + 1, i + 1), (j, i + 1)]
                if holes and all(cut[a][b % around] for a, b in q): continue
                a, b, c, d = (put(*k) for k in q); o.f += [(a, b, c), (a, c, d)]
        k = len(o.p); o.p.append(a0 + Vector((0, 0, rad[0].mean() + off))); o.det.append((0, 0)); o.n.append(Vector()); o.col.append([*(colour(o.p[-1]) if callable(colour) else colour), 255]); o.mt.append([stuff, GARMENT, rough, 0]); o.w.append(near(s.like(o.p[-1], lambda q: s.M[q][1] in (1, 4)))); o.f += [(k, put(0, i), put(0, i + 1)) for i in range(around)]
        smooth(o)
        for y, z, w, h in holes:   # and round the edge of it, a roll of ribbing
            n = 72; line = []
            for i in range(n):
                a = math.tau * i / n; c, t = math.cos(a), math.sin(a); r = outer.ray_cast(Vector((.4, y + w * abs(c) ** .83 * math.copysign(1, c), z + h * abs(t) ** .83 * math.copysign(1, t))), Vector((-1, 0, 0))); line.append(r[0] if r[0] else line[-1])
            o.add(s.tube(line, rim, RIB if rim < .006 else stuff, colour, rough, True))
        edge = V[rows - 1]; o.add(s.tube(edge, max(rim, .004), RIB, colour, rough, True)); return o
    def tube(s, line, r, stuff, colour, rough, loop=False, sides=7, ok=None):
        o = Shape(); n = len(line); run = 0
        for i in range(n + (1 if loop else 0)):
            p = line[i % n]; d = (line[(i + 1) % n] if loop or i < n - 1 else p) - (line[i - 1] if loop or i else p); d.normalize(); u = d.cross(Vector((1, 0, 0) if abs(d.x) < .8 else (0, 0, 1))).normalized(); v = d.cross(u); run += (p - line[i - 1]).length if i else 0; w = near(s.like(p, ok or (lambda q: s.M[q][1] in (1, 4))))
            for k in range(sides + 1): a = math.tau * k / sides; q = u * math.cos(a) + v * math.sin(a); o.p.append(p + q * r); o.n.append(q); o.det.append((run, k / sides * r * 6)); o.col.append([*(colour(p) if callable(colour) else colour), 255]); o.mt.append([stuff, GARMENT, rough, 0]); o.w.append(w)
        for i in range(n if loop else n - 1):
            for k in range(sides): a = i * (sides + 1) + k; o.f += [(a, a + 1, a + sides + 2), (a, a + sides + 2, a + sides + 1)]
        return o
    def patch(s, on, line, out, stuff, colour, rough, thick=.004, face=Vector((1, 0, 0)), step=.012, layers=None):
        # a pocket or a patch: an outline (across, up), laid on what he's wearing from the way `face` looks
        side = Vector((-face.y, face.x, 0)); o = Shape(); ys = [p[0] for p in line]; zs = [p[1] for p in line]; ny = max(3, int((max(ys) - min(ys)) / step)); nz = max(3, int((max(zs) - min(zs)) / step)); tree = BVHTree.FromPolygons(on.p, on.f); kd = KDTree(len(on.p)); [kd.insert(p, i) for i, p in enumerate(on.p)]; kd.balance()
        def span(z):   # (how wide it is at that height)
            xs = []
            for (y0, z0), (y1, z1) in zip(line, line[1:] + line[:1]):
                if min(z0, z1) <= z <= max(z0, z1) and z0 != z1: xs.append(y0 + (y1 - y0) * (z - z0) / (z1 - z0))
            return min(xs), max(xs)
        for j in range(nz + 1):
            z = min(zs) + (max(zs) - min(zs)) * j / nz; a, b = span(min(max(z, min(zs) + 1e-5), max(zs) - 1e-5))
            for i in range(ny + 1):
                y = a + (b - a) * i / ny; e = min(i, ny - i, j, nz - j); r = tree.ray_cast(side * y + face * .5 + Vector((0, 0, z)), -face); p = r[0] if r[0] else side * y + face * .1 + Vector((0, 0, z)); p = p + face * (-.002 if e == 0 else thick + out * min(1, e / 3)); o.p.append(p); o.n.append(Vector()); o.det.append((y, z)); o.col.append([*(c * (1 if e != 1 else .8) for c in colour), 255]); o.mt.append([stuff, GARMENT, rough, 0]); o.w.append(on.w[kd.find(p)[1]])
        o.col = [[int(c) for c in q] for q in o.col]
        for j in range(nz):
            for i in range(ny): a = j * (ny + 1) + i; o.f += [(a, a + 1, a + ny + 2), (a, a + ny + 2, a + ny + 1)]
        smooth(o, face); return o

def smooth(o, face=None):   # which way it all faces, from the faces (the seam down the back joined up)
    n = {}; key = lambda p: (round(p.x, 5), round(p.y, 5), round(p.z, 5)); mid = Vector((.02, 0, 0)); flip = 0
    for a, b, c in o.f: q = (o.p[b] - o.p[a]).cross(o.p[c] - o.p[a]); m = (o.p[a] + o.p[b] + o.p[c]) / 3; flip += q.dot(face or Vector((m.x - mid.x, m.y, 0))); [n.__setitem__(key(o.p[i]), n.get(key(o.p[i]), Vector()) + q) for i in (a, b, c)]
    if flip < 0: o.f = [(a, c, b) for a, b, c in o.f]; n = {k: -v for k, v in n.items()}
    o.n = [n[key(p)].normalized() for p in o.p]

HEAD = 1.455
def made(name):
    s = Man(name); kind = lambda i: s.M[i][1]; lay = lambda i: s.M[i][0] % 32; P = s.P; 
    solid = s.keep(lambda i: kind(i) in (1, 4, 5) and P[i].z > 1.40 and abs(P[i].y) < .079); head = BVHTree.FromPolygons(solid.p, solid.f)
    # which piece each point is of: the ones that hang together
    up = {}; spot = [tuple(round(c, 4) for c in p) for p in P]
    def root(q):
        while up.setdefault(q, q) != q: up[q] = up[up[q]]; q = up[q]
        return q
    for f in s.F:
        if kind(f[0]) == 0: up[root(spot[f[0]])] = root(spot[f[1]]); up[root(spot[f[1]])] = root(spot[f[2]])
    piece = {}
    for i in range(len(P)):
        if kind(i) == 0 and spot[i] in up: piece.setdefault(root(spot[i]), []).append(i)
    top, legs = set(), set()
    for q in piece.values():
        zs = [P[i].z for i in q]; y = sum(abs(P[i].y) for i in q) / len(q); print('  %s piece: %d points, height %.2f to %.2f, %.2f out, cloth %d' % (name, len(q), min(zs), max(zs), y, s.M[q[0]][0]))
        if max(zs) - min(zs) > .4 and max(zs) > 1.2: top.update(q)
        elif max(zs) - min(zs) > .4 and max(zs) < 1.2 and y < .19: legs.update(q)
    upper = top.__contains__; lower = legs.__contains__
    wool = {'man': (40, 41, 43), 'farmer': (34, 38, 47), 'lad': (34, 34, 36)}[name]
    slot = [(0, 1.637, .053, .0215)]; three = [(-.032, 1.637, .0225, .0165), (.032, 1.637, .0225, .0165), (0, 1.563, .027, .0125)]; holes = three if name == 'farmer' else slot
    # his face, where it shows, and not the rest of his head
    s.out.add(s.keep(lambda i: kind(i) in (4, 5) and P[i].x > .03 and any(abs(P[i].y - y) < w + .022 and abs(P[i].z - z) < h + .018 for y, z, w, h in holes)))
    b = s.shell(head, .0055, HEAD, holes, KNIT, wool, 235, bunch=.0022); [m.__setitem__(3, 255) for m in b.mt]; s.out.add(b)   # (the fourth: this is his balaclava)
    if name == 'man':
        j = s.cloth(upper, lambda p: WEAVE if p.z > 1.385 and .075 < abs(p.y) else KNIT, lambda p: (47, 48, 37) if p.z > 1.385 and .075 < abs(p.y) else (56, 58, 46), 225, .035, 1); s.out.add(j)
        t = s.cloth(lower, WEAVE, (54, 52, 42), 215, .035, 5, 7000)
        for k in (-1, 1): s.out.add(s.patch(t, [(-.055, .56), (.055, .56), (.058, .70), (-.058, .70)], .008, WEAVE, (52, 50, 41), 215, face=Vector((0, k, 0)))); s.out.add(s.patch(t, [(-.062, .675), (.062, .675), (.062, .712), (-.062, .712)], .013, WEAVE, (48, 46, 38), 215, face=Vector((0, k, 0))))
        s.out.add(t)
    elif name == 'farmer':
        j = s.cloth(upper, WEAVE, (54, 55, 38), 175, .04, 5); s.out.add(j); t = s.cloth(lower, TWILL, (40, 45, 58), 215, .035, 5, 7000); s.out.add(t)
    else:
        j = s.cloth(upper, FLEECE, (62, 63, 67), 235, .05, 1.5); s.out.add(j); t = s.cloth(lower, FLEECE, (36, 37, 41), 230, .045, 4, 7000); s.out.add(t)
        s.out.add(s.patch(j, [(-.115, .90), (.115, .90), (.115, .97), (.075, 1.06), (-.075, 1.06), (-.115, .97)], .009, FLEECE, (59, 60, 64), 235))
        s.out.add(s.shell(head, .024, 1.43, [(0, 1.632, .072, .096)], FLEECE, (62, 63, 67), 235, bunch=.004, rim=.0075, sag=.03, soft=26))
        tree = BVHTree.FromPolygons(j.p, j.f)
        for k in (-1, 1):   # the strings of the hood
            line = []
            for q in range(9): z = 1.47 - q * .021; r = tree.ray_cast(Vector((.5, k * (.034 + .004 * math.sin(q)), z)), Vector((-1, 0, 0))); line.append((r[0] if r[0] else Vector((.09, k * .034, z))) + Vector((.004, 0, 0)))
            s.out.add(s.tube(line, .0032, RIB, (150, 150, 146), 220, ok=lambda q: kind(q) == 0))
    # gloves, over the hands he has
    g = s.keep(lambda i: kind(i) == 1 and P[i].z < .93 and abs(P[i].y) > .1); g.p = [p + n * .0022 for p, n in zip(g.p, g.n)]; g.col = [[46, 44, 42, c[3]] for c in g.col]; g.mt = [[LEATHER, GARMENT, 130, 0] for _ in g.mt]; s.out.add(g)
    # and everything else he had, but for what's under all that: his boots, his bag, his cuffs and buttons
    def rest(i):
        if kind(i) in (1, 2, 4, 5) or upper(i) or lower(i): return False
        return P[i].z < 1.50
    o = s.keep(rest)
    if name == 'farmer':   # (his coat hangs out over its own zip: the zip goes out with it)
        t = BVHTree.FromPolygons(j.p, j.f)
        for i, p in enumerate(o.p):
            if p.x > .03 and abs(p.y) < .02 and .68 < p.z < 1.45: h = t.ray_cast(Vector((.6, p.y, p.z)), Vector((-1, 0, 0))); o.p[i] = Vector((max(p.x, h[0].x + .0025), p.y, p.z)) if h[0] else p
    dark = {'man': (40, 40, 40), 'farmer': (50, 51, 36), 'lad': (48, 48, 52)}[name]; o.col = [[*((int(c * .42) for c in q[:3]) if m[1] == 3 else dark), q[3]] for q, m in zip(o.col, o.mt)]; o.mt = [[m[0] % 32, GARMENT, m[2], 0] for m in o.mt]; s.out.add(o); shade(s.out); return s.out

def shade(o):   # the dark of folds and of corners
    t = BVHTree.FromPolygons(o.p, o.f); rays = []
    for i in range(20): z = 1 - (i + .5) / 20; r = math.sqrt(1 - z * z); a = i * 2.39996; rays.append((math.cos(a) * r, math.sin(a) * r, z))
    for i, (p, n) in enumerate(zip(o.p, o.n)):
        if o.mt[i][1] in (4, 5) or n.length < .5: continue
        u = n.orthogonal().normalized(); v = n.cross(u); hit = 0
        for x, y, z in rays:
            r = t.ray_cast(p + n * .003, u * x + v * y + n * z, .09)
            if r[0]: hit += (1 - r[3] / .09) * 1.4
        o.col[i][3] = int(255 * max(.25, 1 - hit / 20))

def fewer(o, most):
    m = bpy.data.meshes.new('l'); m.from_pydata(o.p, [], o.f); q = bpy.data.objects.new('l', m); C.objects.link(q); d = q.modifiers.new('d', 'DECIMATE'); d.ratio = min(1, most / len(o.p)); e = q.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); kd = KDTree(len(o.p)); [kd.insert(p, i) for i, p in enumerate(o.p)]; kd.balance(); r = Shape(); r.f = [tuple(f.vertices) for f in e.polygons]
    for v in e.vertices: i = kd.find(v.co)[1]; r.p.append(v.co.copy()); r.n.append(o.n[i]); r.det.append(o.det[i]); r.col.append(o.col[i]); r.mt.append(o.mt[i]); r.w.append(o.w[i])
    bpy.data.objects.remove(q); return r

if ONE:   # (one of the three, for the one that joins them)
    a = made(ONE); print('%s: %d points, %d faces, %.0f s' % (ONE, len(a.p), len(a.f), time.time() - T0), flush=True); pickle.dump([{k: [tuple(q) if isinstance(q, Vector) else q for q in v] for k, v in vars(o).items()} for o in (a, fewer(a, 5500), fewer(a, 1500))], open(os.path.join(DIR, ONE + '.part'), 'wb')); sys.stdout.flush(); os._exit(0)
NAMES = ('man', 'farmer', 'lad'); work = [subprocess.Popen([bpy.app.binary_path, '--background', '--factory-startup', '--python', os.path.abspath(__file__), '--', DIR, n]) for n in NAMES]
if any([w.wait() for w in work]): sys.exit('one of them went wrong')
all_ = []
for n in NAMES:
    l = []
    for d in pickle.load(open(os.path.join(DIR, n + '.part'), 'rb')): o = Shape(); [setattr(o, k, [Vector(q) for q in v] if k in 'pn' else v) for k, v in d.items()]; l.append(o)
    all_.append((n, l))
with gzip.GzipFile(os.path.join(here, 'data', 'ra.gz'), 'wb', 9, mtime=0) as z:
    z.write(struct.pack('<i', len(all_)))
    for name, lods in all_:
        z.write(struct.pack('<B', len(name)) + name.encode())
        for o in lods:
            n = len(o.p); z.write(struct.pack('<ii', n, len(o.f) * 3)); z.write(np.array([(p.x, p.z, -p.y) for p in o.p], '<f4').tobytes()); z.write(np.array([(p.x, p.z, -p.y) for p in o.n], '<f4').tobytes()); z.write(np.array(o.det, '<f4').tobytes()); z.write(np.array(o.col, 'u1').tobytes()); z.write(np.array(o.mt, 'u1').tobytes())
            b = np.zeros((n, 4), 'u1'); w = np.zeros((n, 4), 'u1')
            for i, d in enumerate(o.w):
                t = sum(d.values()) or 1
                for k, (q, v) in enumerate(d.items()): b[i, k] = q; w[i, k] = round(v / t * 255)
            z.write(b.tobytes()); z.write(w.tobytes()); z.write(np.array([(a, c, d) for a, c, d in o.f], '<i4').tobytes())
print('ra done in %.0f s' % (time.time() - T0), flush=True)
if True:   # a look at them
    for k, (_, l) in enumerate(all_):
        for turn, x in ((0, k * 1.0), (math.pi * .75, k * 1.0 + 3.1)):
            m = bpy.data.meshes.new('v'); m.from_pydata(l[0].p, [], l[0].f); m.normals_split_custom_set_from_vertices(l[0].n) if turn == 0 else None; c = m.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT'); [c.data[i].__setattr__('color', (*((q / 255) ** 2 * 2 for q in v[:3]), 1)) for i, v in enumerate(l[0].col)]; q = bpy.data.objects.new('v', m); C.objects.link(q); q.rotation_euler = (0, 0, -math.pi / 2 + turn); q.location = (x, 0, 0)
    cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); C.objects.link(cam); sc.camera = cam; cam.data.type = 'ORTHO'; cam.data.ortho_scale = 6.2; cam.location = (2.55, -6, .92); cam.rotation_euler = (math.pi / 2, 0, 0); sc.render.engine = 'BLENDER_WORKBENCH'; s = sc.display.shading; s.color_type = 'VERTEX'; s.light = 'STUDIO'; s.show_cavity = True; sc.view_settings.view_transform = 'Standard'; sc.view_settings.exposure = 1.6; sc.render.resolution_x, sc.render.resolution_y = 2000, 640; sc.render.filepath = os.path.join(DIR, 'ra.png'); bpy.ops.render.render(write_still=True)
