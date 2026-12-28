# The boat that's tied up at the jetties: hull, seats, console, outboard and what's lying about in it, and its wheel apart so it can turn. Run: blender -b --python tools/boat-parts.py   (a few seconds). Writes data/boat.gz (src/Ski.cs reads it) and textures/boat_words.png.
# In the game's units and its axes: x the way it goes, y up from the water, z to the right. The making of shapes, and most of the colours, are tools/ski-parts.py's
import os
HERE = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); exec(open(os.path.join(HERE, 'tools', 'ski-parts.py'), encoding='utf8').read().split('WIDE = sp(')[0])
# (sort 4 is painted: red the outside, green the inside, blue neither. Sort 2 is varnished wood: its metal says which way the grain goes, 0 along the boat and a wee bit across it)
hull = mat('outside', (1., 0, 0), 2.0, 0, 4.); liner = mat('liner', (0, 1., 0), 1.1, 0, 4.); along = mat('along', (.26, .115, .040), 1.5, 0, 2.); across = mat('across', (.26, .115, .040), 1.5, .06, 2.); cowl = mat('cowl', (.012, .016, .026), 1.9); leg = mat('leg', (.030, .034, .042), 1.0); chrome = mat('chrome', (.62, .63, .65), 2.1, .95); tint = mat('tint', (.010, .014, .017), 2.4); cream = mat('cream', (.72, .71, .66), .9); orange = mat('orange', (.80, .13, .015), .8); rope = mat('rope', (.34, .27, .16), .1, 0, .5); face = mat('face', (.006, .006, .007), 1.6); lit_ = mat('lit_', (.80, .80, .76), .6); tank = mat('tank', (.50, .018, .012), .8)
WIDE = sp([(-38, 13), (-20, 15), (4, 15.4), (22, 12.3), (34, 6.5), (39, 2.5), (41, .3)]); TOP = lambda x: 9 + .0016 * max(x + 14, 0) ** 2; KEEL = sp([(-38, -4.5), (-20, -5.4), (4, -5.6), (22, -4.8), (34, -1.6), (39, 3.2), (41, 7.4)]); CHINE = sp([(-38, .5), (-20, .3), (4, .8), (22, 2.4), (34, 5.8), (39, 8.8), (41, 10.6)])
def section(x):   # from the keel out and up: the bottom with two rails on it, the lip of the turn, three planks, each lapped over the one under it
    w, k, c, t = WIDE(x), KEEL(x), CHINE(x), TOP(x); e = min(1, w / 6); z = w * .84; P = []
    for u in (0, .1, .22, .34, .36, .385, .41, .5, .62, .64, .665, .69, .78, .88, .96): r = .34 * e if u in (.36, .385, .64, .665) else 0; P.append((k + (c - k) * u ** 1.06 - r, z * u))
    P += [(c - .1 * e, z + .28 * e), (c + .28 * e, z + .30 * e), (c + .42 * e, z + .02)]
    for i in range(3):
        for v in (0, .25, .5, .75, .97, 1.): q = (i + v) / 3; P.append((c + .42 * e + (t - c - .42 * e) * q, z + (w - z) * q ** .8 + .34 * e * (v if v < 1 else .2) * (1 if i < 2 else .4)))
    return P
def outz(x, y):
    P = section(x); return next((za + (zb - za) * (y - ya) / (yb - ya) for (ya, za), (yb, zb) in zip(P, P[1:]) if ya <= y <= yb and yb > ya), WIDE(x))
XS = [-38 + i for i in range(60)] + [22 + i * .5 for i in range(37)] + [40.4, 40.7, 41.]; n = len(section(0))
for s in (-1, 1): V = [(x, y, s * z) for x in XS for y, z in section(x)]; shape(V, [(i * n + j, i * n + j + 1, (i + 1) * n + j + 1, (i + 1) * n + j) for i in range(len(XS) - 1) for j in range(n - 1)], hull, out=(0, -.4, s), angle=32)
P = section(-38); V = [(-38, y, z) for y, z in P] + [(-38, y, -z) for y, z in P[:0:-1]]; shape(V, [tuple(range(len(V)))], hull, out=(-1, 0, 0))
# inside: the floor, the sides, the back, the wall under the deck at the front
XI = [-35.6] + [-35 + i for i in range(62)]; FZ = lambda x: outz(x, 1.) - 1.3; IZ = lambda x: WIDE(x) - 1.7
for s in (-1, 1):
    V = [(x, y, s * z) for x in XI for y, z in ((1.6, FZ(x)), (2.6, FZ(x) + (IZ(x) - FZ(x)) * .2), (TOP(x) - 1.2, IZ(x) - .1), (TOP(x), IZ(x)))]; shape(V, [(i * 4 + j, i * 4 + j + 1, i * 4 + 5 + j, i * 4 + 4 + j) for i in range(len(XI) - 1) for j in range(3)], liner, out=(0, .2, -s), angle=60)
V = [(x, y, z) for x in XI for y, z in ((1.6, -FZ(x)), (1.05, -FZ(x) + .7), (1.05, FZ(x) - .7), (1.6, FZ(x)))]; shape(V, [(i * 4 + j, i * 4 + j + 1, i * 4 + 5 + j, i * 4 + 4 + j) for i in range(len(XI) - 1) for j in range(3)], liner, out=(0, 1, 0), angle=60)
for x, o in ((-35.6, 1), (26, -1)): shape([(x, 1.05, -FZ(x)), (x, 1.05, FZ(x)), (x, TOP(x), IZ(x)), (x, TOP(x), -IZ(x))], [(0, 1, 2, 3)], liner, out=(o, 0, 0))
# duckboards: slats with a gap between them
for z in [-7.7 + i * 2.2 for i in range(8)]:
    a, b = -34.5, 25.; b = min(b, max(x for x in XI if FZ(x) - .9 > abs(z) + .9)); box(((a + b) / 2, 1.42, z), (b - a, .5, 1.8), along, .14)
for x in (-30, -14, 14): box((x, 1.2, 0), (1.6, .3, 2 * (FZ(x) - 1)), across, .05)
# the deck at the front, a hatch in it, and the capping all the way round
XD = [26 + i * .75 for i in range(19)] + [40.2, 40.7]; SD = [-1, -.75, -.5, -.25, 0, .25, .5, .75, 1]; k = len(SD); V = [(x, TOP(x) + .12 + .5 * (1 - s * s) * min(1, WIDE(x) / 6), s * max(.05, WIDE(x) - .5)) for x in XD for s in SD]; shape(V, [(i * k + j, i * k + j + 1, (i + 1) * k + j + 1, (i + 1) * k + j) for i in range(len(XD) - 1) for j in range(k - 1)], liner, out=(0, 1, 0), angle=40)
box((25.9, TOP(26) - .05, 0), (1.1, 1.7, 2 * (WIDE(26) - 1.2)), across, .2); box((30.5, TOP(30.5) + .62, 0), (5, .4, 5.4), liner, .18, (0, 0, .135), 3); box((28.4, TOP(28.4) + .92, 0), (.5, .25, 1.1), chrome, .08)
def strip(L, prof, m, ends=True): k = len(prof); V = [p + Vector((0, y, 0)) + o * z for p, o in L for z, y in prof]; F = [(i * k + j, i * k + (j + 1) % k, (i + 1) * k + (j + 1) % k, (i + 1) * k + j) for i in range(len(L) - 1) for j in range(k)]; shape(V, F + ([tuple(range(k)), tuple(range(len(V) - k, len(V)))] if ends else []), m, angle=50)
cap = [(-1.8, -.05), (-1.9, .3), (-1.6, .52), (.35, .52), (.62, .3), (.55, -.05)]
for s in (-1, 1): X = [x for x in XS if x >= -38 and x <= 40.4]; strip([(Vector((x, TOP(x), s * WIDE(x))), Vector((0, 0, s * min(1, .35 + WIDE(x) / 6)))) for x in X], cap, along); tube([(x, TOP(x) - 1.0, s * (WIDE(x) + .34)) for x in X[::2]], .52, rubber, 12, flat=.8); tube([(x, TOP(x) - 1.0, s * (WIDE(x) + .80)) for x in X[::2]], .10, chrome, 6)
box((-36.8, 9.2, 0), (2.9, .6, 25), across, .2); box((-38.3, 5.4, 0), (.7, 7.6, 10), across, .2); box((40.6, 13.6, 0), (1.5, 1., 1.3), chrome, .25)
# seats: two boards each, on a ledge, with a knee at each end
for x0, y in ((-23, 7), (18.5, 8)):
    for d in (-1.62, 1.62): box((x0 + d, y - .35, 0), (3.05, .8, 2 * (IZ(x0) - .1)), across, .2, seg=3)
    for s in (-1, 1): box((x0, y - 1.2, s * (IZ(x0) - .9)), (6, .8, 1.2), along, .2); [turned([(.2, 0), (.2, .06), (.001, .08)], chrome, 10, at=(x0 + d, y + .04, s * (IZ(x0) - 1.3)), turn=(-math.pi / 2, 0, 0)) for d in (-2.3, -.9, .9, 2.3)]
# the console: its box, its face, three clocks, switches, a wee dark screen with a rail over it, and the lever that makes it go
def loft(P, m, bev, w, seg=3): k = len(P); shape([(x, y, s * w) for s in (-1, 1) for x, y in P], [tuple(range(k)), tuple(range(k, 2 * k))[::-1]] + [(i, (i + 1) % k, k + (i + 1) % k, k + i) for i in range(k)], m, bevel=bev, seg=seg)
loft([(3.4, 1.), (9.4, 1.), (10.2, 13.2), (8.6, 15.2), (5.2, 15.4), (2.6, 13.6), (2.9, 9.5), (4.4, 8.)], plain, .5, 4.7, 4); loft([(5.0, 15.55), (2.42, 13.75), (2.66, 10.2), (2.95, 10.2), (2.9, 13.4), (5.2, 15.1)], hard, .12, 4.1)
f = Vector((-1.8, 2.6, 0)).normalized(); t = math.atan2(f.y, f.x)
for z, r in ((-2.5, .92), (0, 1.05), (2.5, .92)): c = Vector((3.72, 14.72, z)); q = (0, math.pi / 2, 0); M4 = Matrix.Rotation(t, 3, 'Z') @ Matrix.Rotation(math.pi / 2, 3, 'Y'); e = M4.to_euler(); turned([(r, 0), (r, .22), (r - .1, .28), (r - .16, .2)], chrome, 32, at=c, turn=e); turned([(r - .14, .16), (.001, .17)], face, 32, at=c, turn=e); [box(c + M4 @ Vector((math.cos(a) * r * .68, math.sin(a) * r * .68, .19)), (.035, .16, .06) if i % 2 else (.05, .24, .07), lit_, .01, (M4 @ Matrix.Rotation(a, 3, 'Z') @ Matrix.Rotation(math.pi / 2, 3, 'Z')).to_euler()) for i in range(9) for a in ((-.7 + i / 8 * 4.5),)]; box(c + M4 @ Vector((.18, .24, .21)), (.06, r * 1.0, .05), orange, .01, (M4 @ Matrix.Rotation(-.64, 3, 'Z')).to_euler())
for i in range(5): box((2.62, 10.9, -2.9 + i * .8), (.3, .55, .32), rubber, .06); box((2.46, 11.05, -2.9 + i * .8), (.2, .2, .2), red if i == 0 else satin, .04)
loft([(8.9, 15.0), (6.6, 19.2), (6.35, 19.1), (8.5, 14.9)], tint, .06, 4.3); tube([(9.0, 14.6, -4.5), (6.4, 19.35, -4.45), (6.3, 19.5, -4.1), (6.3, 19.5, 4.1), (6.4, 19.35, 4.45), (9.0, 14.6, 4.5)], .24, chrome, 12)
box((4.2, 12.9, 5.05), (2.2, 2.4, .8), hard, .25); turned([(.7, 0), (.7, .3), (.55, .4), (.001, .42)], satin, 20, at=(4.2, 13.2, 5.4)); tube([(4.2, 13.2, 5.75), (3.7, 14.8, 5.9), (3.3, 16.0, 5.95)], [.24, .2, .22], chrome, 10); tube([(3.3, 16.0, 5.5), (3.3, 16.05, 6.6)], .42, rubber, 14)
# the lifebuoy on the front of it
for i in range(8): A = [(i + j / 6) / 8 * math.tau for j in range(7)]; tube([(10.75, 8.6 + math.cos(a) * 2.7, math.sin(a) * 2.7) for a in A], .78, orange if i % 2 else cream, 14)
# the outboard: hood, leg, plate, gears and propeller, what clamps it on
def pod(L, m, n=36, e=3.2, angle=40): V = [(cx + math.copysign(abs(math.cos(a)) ** (2 / e), math.cos(a)) * l, y, math.copysign(abs(math.sin(a)) ** (2 / e), math.sin(a)) * w) for y, cx, l, w in L for a in (i / n * math.tau for i in range(n))]; k = len(L); shape(V, [(j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i) for j in range(k - 1) for i in range(n)] + [tuple(range(n)), tuple(range((k - 1) * n, k * n))], m, angle=angle)
pod([(11.2, -42.3, 3.1, 2.2), (11.5, -42.3, 3.5, 2.6), (13.4, -42.3, 3.8, 2.85), (13.6, -42.3, 3.7, 2.75)], leg); pod([(13.65, -42.3, 3.75, 2.8), (13.8, -42.3, 3.9, 2.95), (17.0, -42.4, 4.0, 2.95), (18.8, -42.6, 3.8, 2.75), (19.9, -42.8, 3.3, 2.3), (20.5, -43.0, 2.5, 1.6), (20.7, -43.1, 1.4, .8)], cowl); pod([(13.95, -42.3, 3.96, 3.0), (14.4, -42.32, 3.98, 3.01)], tank)
pod([(11.3, -42.3, 2.3, 1.3), (8, -42.1, 1.9, 1.0), (2, -42.0, 1.8, .85), (-2.2, -42.0, 1.9, .8)], leg, 28, 2.4); pod([(-2.2, -42.3, 3.5, 1.9), (-2.5, -42.3, 3.5, 1.9)], leg, 28, 2.6); pod([(-2.5, -42.0, 1.9, .5), (-5.4, -41.8, 1.7, .5), (-8.4, -42.4, .9, .12)], leg, 28, 2.2)
turned([(.001, -3.1), (.5, -2.7), (.95, -1.4), (1.02, .2), (.95, 1.6), (.8, 2.2), (.7, 3.2), (.35, 3.6), (.001, 3.65)], leg, 24, at=(-41.4, -5.6, 0), turn=(0, -math.pi / 2, 0))
for b in range(3):
    a0 = b / 3 * math.tau; V = []
    for i in range(6): r = .6 + i / 5 * 2.0; w = .95 * math.sin(math.pi * (.22 + .68 * i / 5)) * 1.25; p = math.radians(62 - 32 * i / 5); V += [(-44.2 + math.sin(-p) * w * g * .9 - .15 * g * g, -5.6 + math.cos(a0 + math.cos(p) * w * g / r * .8) * r, math.sin(a0 + math.cos(p) * w * g / r * .8) * r) for g in (-1, -.5, 0, .5, 1)]
    F = [(i * 5 + j, i * 5 + j + 1, i * 5 + 6 + j, i * 5 + 5 + j) for i in range(5) for j in range(4)]; shape(V + [(x - .07, y, z) for x, y, z in V], F + [tuple(q + 30 for q in f[::-1]) for f in F], steel, angle=60)
for s in (-1, 1): box((-38.6, 8.4, s * 1.75), (1.5, 5.2, .5), leg, .15); tube([(-37.2, 7.4, s * 1.75), (-34.9, 7.4, s * 1.75)], .22, steel, 10); tube([(-34.9, 6.7, s * 1.75), (-34.9, 8.1, s * 1.75)], .16, steel, 8)
box((-40.0, 9.2, 0), (2.2, 3.2, 2.9), leg, .3); tube([(-38.8, 12.2, .9), (-37.4, 11.4, 2.4), (-35.4, 6.5, 4.4), (-34.4, 2.4, 5.8), (-33, 2.1, 7), (-31.6, 6.4, 8.0)], .22, rubber, 10)
def words(s, size, at, turn, m, font='ariblk.ttf', wide=1.):   # letters stood on something flat
    c = bpy.data.curves.new('t', 'FONT'); c.body = s; c.size = size; c.align_x = 'CENTER'; c.align_y = 'CENTER'; c.extrude = .02; p = 'C:/Windows/Fonts/' + font; c.font = bpy.data.fonts.load(p) if os.path.exists(p) else c.font; o = bpy.data.objects.new('t', c); S.collection.objects.link(o); dg = bpy.context.evaluated_depsgraph_get(); me = bpy.data.meshes.new_from_object(o.evaluated_get(dg)); bpy.data.objects.remove(o); [setattr(v.co, 'x', v.co.x * wide) for v in me.vertices]; add(bpy.data.objects.new('t', me), m, at=at, turn=turn)
for s in (-1, 1): words('FOYLERUDE', .95, (-42.4, 16.6, s * 2.97), (0, 0 if s > 0 else math.pi, 0), lit_, wide=1.0); words('40', 1.25, (-44.4, 15.3, s * 2.9), (0, 0 if s > 0 else math.pi, 0), lit_)
# lying about: the petrol, the oars, a bucket, a coil of rope; and what it's tied by
box((-30.5, 3.6, 7.6), (6.6, 4.2, 5.2), tank, .6, (0, .08, 0), 4); turned([(.75, 0), (.75, .5), (.6, .62), (.001, .64)], hard, 18, at=(-31.6, 5.7, 8.0), turn=(-math.pi / 2, 0, 0)); tube([(-30.2, 5.5, 7.5), (-30, 6.5, 7.5), (-28.6, 6.5, 7.4), (-28.3, 5.5, 7.4)], .26, hard, 10)
for s, a, b in ((-1, -30, 15), (1, -20, 14)): tube([(a, 7.75 if a > -27 else 7.7, s * 10.6), (b, 8.1, s * 10.2)], .45, along, 12); V = [(b + d, 8.1 + .12 * g, s * 10.2 + z) for g in (-1, 1) for d, z in ((0, -.4), (2, -1.05), (8.4, -1.25), (9, -.9), (9, .9), (8.4, 1.25), (2, 1.05), (0, .4))]; shape(V, [tuple(range(8)), tuple(range(8, 16))[::-1]] + [(i, (i + 1) % 8, 8 + (i + 1) % 8, 8 + i) for i in range(8)], along, bevel=.08); turned([(.62, 0), (.62, 1.0), (.5, 1.0), (.5, 0)], rubber, 14, at=(-4, 7.6 + .3, s * 10.45), turn=(0, math.pi / 2, 0))
turned([(1.5, 0), (2.0, 3.6), (2.12, 3.7), (2.1, 3.85), (1.9, 3.8), (1.42, .2), (.001, .2)], hard, 26, at=(12.8, 1.7, -6.2), turn=(-math.pi / 2, 0, 0)); tube([(12.8 - 2.05, 5.3, -6.2), (12.8 - 2.2, 4.1, -7.5), (12.8, 3.5, -8.5), (12.8 + 2.2, 4.1, -7.5), (12.8 + 2.05, 5.3, -6.2)], .09, steel, 6)
Q = [(35.6 + math.cos(i * .33) * (.7 + (i % 57) * .021), TOP(35.6) + .75 + .30 * (i // 57), math.sin(i * .33) * (.7 + (i % 57) * .021)) for i in range(171)]; tube(Q, .2, rope, 7); tube([Q[-1], (37.2, TOP(37) + .8, .9), (38.6, TOP(38.6) + .8, .2), (39.6, TOP(39.6) + .75, 0)], .2, rope, 7)
for x, z in ((38.6, 0), (-33, 12.0), (-33, -12.0)): y = TOP(x) + .5; box((x, y + .2, z), (1.0, .5, .5), chrome, .12); tube([(x - 1.2, y + .62, z), (x, y + .52, z), (x + 1.2, y + .62, z)], [.12, .2, .12], chrome, 8)
for s, m in ((-1, red), (1, green)): box((33.6, TOP(33.6) + .75, s * 3.6), (1.4, .8, .7), m, .2)
lumps.append(lump('boat', 9., .14))
# ---------------------------------------------------------------- the wheel, facing back along x
tube([(0, math.cos(i / 48 * math.tau) * 3.4, math.sin(i / 48 * math.tau) * 3.4) for i in range(48)], .36, rubber, 12, ring=True)
for i in range(3): a = i / 3 * math.tau + math.pi; tube([(.35, math.cos(a) * .5, math.sin(a) * .5), (.3, math.cos(a) * 1.8, math.sin(a) * 1.8), (0, math.cos(a) * 3.3, math.sin(a) * 3.3)], [.34, .26, .22], chrome, 10)
turned([(1.0, 0), (1.0, .3), (.8, .55), (.4, .66), (.001, .68)], hard, 28, at=(.2, 0, 0), turn=(0, -math.pi / 2, 0)); tube([(.1, 0, 0), (2.2, .2, 0)], .5, satin, 14)
lumps.append(lump('wheel', 2.5, .25))

out = os.path.join(D or os.path.join(HERE, 'data'), 'boat.gz')   # (laid out as ski.gz is)
with gzip.GzipFile(out, 'wb', 9, mtime=0) as z:
    for name, P, ix in lumps:
        a = np.zeros(len(P), dtype=[('p', '<f4', 3), ('n', '<i2', 3), ('c', 'u1', 3), ('m', 'u1', 3)])
        for i, (v, q, k, o) in enumerate(P): c, g, mt, gr = M[k]; a[i] = (tuple(v), tuple(round(w * 32767) for w in q), tuple(round(255 * math.sqrt(w * o)) for w in c), (round(255 * min(1, g / 2.5) * (.35 + .65 * o)), round(255 * mt), round(255 * gr / 4)))
        t = np.array(ix, '<i4').reshape(-1, 3); z.write(struct.pack('<ii', len(P), t.size)); z.write(a.tobytes()); z.write(t.tobytes())
print('BOAT file', os.path.getsize(out))
# its name, for the bow: white on black
bpy.ops.wm.read_factory_settings(use_empty=True); S = bpy.context.scene; S.render.engine = 'CYCLES'; S.cycles.samples = 32; S.render.resolution_x, S.render.resolution_y = 1024, 256; S.view_settings.view_transform = 'Standard'
white = bpy.data.materials.new('w'); white.use_nodes = True; t = white.node_tree; t.nodes.clear(); e = t.nodes.new('ShaderNodeEmission'); q = t.nodes.new('ShaderNodeOutputMaterial'); t.links.new(e.outputs[0], q.inputs[0]); p = 'C:/Windows/Fonts/georgiaz.ttf'
c = bpy.data.curves.new('t', 'FONT'); c.body = 'Herself'; c.size = 1.02; c.align_x = 'CENTER'; c.align_y = 'CENTER'; c.space_character = 1.05; c.materials.append(white); c.font = bpy.data.fonts.load(p) if os.path.exists(p) else c.font; S.collection.objects.link(bpy.data.objects.new('t', c))
c = bpy.data.cameras.new('c'); c.type = 'ORTHO'; c.ortho_scale = 4; o = bpy.data.objects.new('c', c); S.collection.objects.link(o); o.location = (0, 0, 5); S.camera = o; S.render.image_settings.file_format = 'PNG'; S.render.image_settings.color_mode = 'BW'; S.render.filepath = os.path.join(D or os.path.join(HERE, 'textures'), 'boat_words.png'); bpy.ops.render.render(write_still=True); print('BOAT words')
