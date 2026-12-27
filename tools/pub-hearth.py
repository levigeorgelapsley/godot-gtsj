# The windows of The Wee Cannon, its fireplace and its ashtrays. Made in Blender, written to data/pub-hearth.gz for src/RoomBar.cs to read.
#   blender --background --factory-startup --python tools/pub-hearth.py
# In the game's own units, 15 to the metre: x out of the wall, y up, z along. Written as tools/pub-walls.py writes: each near, then far; six stuffs to each, and which they are is in src/RoomBar.cs
import bmesh, bpy, gzip, math, os, random, struct, sys
from mathutils import Vector, noise
here = os.path.dirname(os.path.abspath(__file__)); taps = open(os.path.join(here, 'pub-taps.py'), encoding='utf8').read()
exec(taps[taps.index('import bpy'):taps.index('CHROME, BLACK')])   # (add, turned, oval, block, blobs, pipe)
def solid(v, f, name, stuff): m = bpy.data.meshes.new(name); m.from_pydata(v, [], f); return add(m, name, stuff)
def along(line, path, name, stuff):   # an outline (across, out) led round a path of (y, z), with where it leans at each corner
    n = len(line); v = [B(x, y + d * dy, z + d * dz) for (y, z, dy, dz) in path for d, x in line]; return solid(v, [(k * n + i, k * n + i + 1, k * n + n + i + 1, k * n + n + i) for k in range(len(path) - 1) for i in range(n - 1)], name, stuff)

PAINT, BRASS, GAP = 0, 1, 2
def window(fine):
    # 27 by 24, from y 0. Two sashes, the bottom one nearer. The glass the game puts in: the top at x .32, y 12.4 to 23, the bottom at x .74, y 1.6 to 11.9, both 24.8 along
    line = [(0, .1), (0, 1.15), (.18, 1.3), (.4, 1.3), (.5, 1.12), (1.5, 1.16), (1.62, 1.5), (1.9, 1.75), (2.2, 1.72), (2.4, 1.45), (2.4, 0)] if fine else [(0, .1), (0, 1.25), (1.5, 1.16), (1.9, 1.75), (2.4, 1.45), (2.4, 0)]
    along(line, [(0, -13.5, 0, -1), (24, -13.5, 1, -1), (24, 13.5, 1, 1), (0, 13.5, 0, 1)], 'round it', PAINT)
    def sash(x0, x1, y0, y1, low, top):
        for s in (-1, 1): block('stile', PAINT, (x0, x1), (y0, y1), tuple(sorted((s * 13.5, s * 12.3))), fine, .1)
        block('rail', PAINT, (x0, x1), (y0, y0 + low), (-12.4, 12.4), fine, .1); block('rail', PAINT, (x0, x1), (y1 - top, y1), (-12.4, 12.4), fine, .1); block('bar', PAINT, (x0 + .08, x1 - .04), (y0 + low - .1, y1 - top + .1), (-.24, .24), fine, .14)
    sash(.12, .58, 11.6, 24, .9, 1.1); sash(.54, 1.02, 0, 12.5, 1.7, .9)
    for s in (-1, 1): block('horn', PAINT, (.2, .56), (10.7, 11.7), tuple(sorted((s * 13.4, s * 12.5))), fine, .2); block('cord', GAP, (1.02, 1.05), (12.6, 23.9), (s * 13.2 - .05, s * 13.2 + .05), fine, 0)
    block('sill', PAINT, (0, 3.3), (-1.05, 0), (-16.9, 16.9), fine, .3); block('under it', PAINT, (0, 1.5), (-1.7, -.95), (-16.1, 16.1), fine, .22); block('apron', PAINT, (0, .7), (-2.8, -1.6), (-15.9, 15.9), fine, .12)
    turned('catch', BRASS, (.85, 12.5, 0), (0, 1, 0), [(.5, 0), (.5, .1), (.2, .16), (.2, .3), (0, .32)], fine, .03); pipe('catch', BRASS, [((.85, 12.75, 0), (.85, 12.75, -.2), (.85, 12.75, .3), .09), ((.95, 12.8, .95), (.95, 12.8, .7), (.95, 12.8, 1), .13)], fine)
    for s in (-1, 1): block('lift', BRASS, (1.02, 1.1), (.5, 1.2), (s * 6 - .55, s * 6 + .55), fine, .03); pipe('lift', BRASS, [((1.1, 1, s * 6 - .4), (1.1, 1, s * 6 - .4), (1.45, .95, s * 6 - .38), .08), ((1.42, .85, s * 6), (1.42, .85, s * 6 - .2), (1.42, .85, s * 6 + .2), .1), ((1.1, 1, s * 6 + .4), (1.45, .95, s * 6 + .38), (1.1, 1, s * 6 + .4), .08)], fine)

IRON, _, WOOD, HOT, COAL = range(5)
def lumps(many, where, size, stuff, seed, fine):
    r = random.Random(seed)
    for k in range(many):
        m = bpy.data.meshes.new('coal'); b = bmesh.new(); bmesh.ops.create_icosphere(b, subdivisions=2 if fine else 1, radius=1); x, y, z = where(r, k); s = r.uniform(*size); a = Vector((r.uniform(.7, 1.15), r.uniform(.7, 1.15), r.uniform(.6, .95))); turn = Matrix.Rotation(r.random() * 6, 3, Vector((r.random(), r.random(), r.random() + .1)).normalized()); o = Vector((r.random() * 50, k, 0))
        for v in b.verts: q = v.co.copy(); q *= 1 + .5 * (noise.noise(q * 1.1 + o)) + .12 * noise.noise(q * 3 + o); q = Vector([max(-.72, min(.72, c)) for c in q]); q.x, q.y, q.z = q.x * a.x, q.y * a.y, q.z * a.z; v.co = turn @ q * s + B(x, y, z)
        b.to_mesh(m); b.free(); add(m, 'coal', stuff)
def hearth(fine):
    # an iron front in the opening (17.2 by 25, the slab .9 high), with an arch in it 11.6 wide; bars that belly out; the fire's put in by the game at x 3.6
    n = 28 if fine else 10; arch = [(.9, -5.8)] + [(13 + 5.8 * math.sin(k * math.pi / n), -5.8 * math.cos(k * math.pi / n)) for k in range(n + 1)] + [(.9, 5.8)]; edge = []
    for y, z in arch:   # (the same way out from the middle, to the edge of the plate)
        if y <= .91: edge.append((.9, 8.6 if z > 0 else -8.6)); continue
        dy, dz = y - 10, z; t = min((25 - 10) / dy if dy > 0 else 1e9, 8.6 / abs(dz) if abs(dz) > 1e-6 else 1e9); edge.append((10 + dy * t, dz * t))
    k = len(arch); v = [B(5.6, y, z) for y, z in arch] + [B(5.6, y, z) for y, z in edge] + [B(.6, y if y < 1 else 10 + (y - 10) * .82, z * .8) for y, z in arch]
    v += [B(5.6, 25, -8.6), B(5.6, 25, 8.6)]; f = [(i, i + 1, k + i + 1, k + i) for i in range(k - 1)] + [(i, i + 1, 2 * k + i + 1, 2 * k + i) for i in range(k - 1)]
    a = next(i for i in range(k - 1) if edge[i][0] < 24.99 <= edge[i + 1][0]); b = next(i for i in range(k - 1) if edge[i][0] >= 24.99 > edge[i + 1][0]); f += [(k + a, k + a + 1, 3 * k), (k + b, k + b + 1, 3 * k + 1)]; solid(v, f, 'plate', IRON)
    def bead(off, r, x):
        c = bpy.data.curves.new('bead', 'CURVE'); c.dimensions = '3D'; c.bevel_depth = r; c.bevel_resolution = 3 if fine else 1; p = c.splines.new('POLY'); l = [(y, z + (off if z > 0 else -off)) if y <= 13.001 and abs(abs(z) - 5.8) < .01 else (13 + (y - 13) * (5.8 + off) / 5.8, z * (5.8 + off) / 5.8) for y, z in arch]; p.points.add(len(l) - 1)
        for q, (y, z) in zip(p.points, l): q.co = (*B(x, y, z), 1)
        add(c, 'bead', IRON)
    bead(.1, .3, 5.75); bead(.75, .14, 5.65); bead(1.15, .1, 5.65)
    for s in (-1, 1):   # a rose in each top corner, and a panel down each side
        for r, x in ((1.2, .12), (.8, .26), (.35, .42)): turned('rose', IRON, (5.6, 22.3, s * 6.4), (1, 0, 0), [(r, 0), (r, x), (r * .8, x + .06), (0, x + .06)], fine, .04)
        for i in range(8 if fine else 0): q = i * math.tau / 8; turned('leaf', IRON, (5.75, 22.3 + .95 * math.sin(q), s * 6.4 + .95 * math.cos(q)), (1, 0, 0), [(.22, 0), (.16, .16), (0, .2)], fine, .03)
        block('panel', IRON, (5.6, 5.76), (3, 12.4), tuple(sorted((s * 7.15, s * 8.15))), fine, .07)
    # the basket
    def bar(y, r, out): pipe('bar', IRON, [((5.2, y, -5.7), (5.2, y, -5.7), (6.4 + out * .6, y, -5.6), r), ((6.6 + out, y, 0), (6.6 + out, y, -2.6), (6.6 + out, y, 2.6), r), ((5.2, y, 5.7), (6.4 + out * .6, y, 5.6), (5.2, y, 5.7), r)], fine)
    for i, y in enumerate((3, 4.1, 5.2, 6.3)): bar(y, .2 if i in (0, 3) else .15, .9 + .16 * i)
    for z in (-4.4, -2.2, 0, 2.2, 4.4): x = 5.2 + (2.3 * (1 - (z / 5.9) ** 2)); pipe('upright', IRON, [((x - .05, 2.6, z), (x, 2.4, z), (x, 3, z), .12), ((x + .5, 6.5, z), (x + .45, 6, z), (x + .5, 6.7, z), .12)], fine); turned('knob', IRON, (x + .5, 6.5, z), (0, 1, 0), [(.12, 0), (.24, .14), (.24, .3), (0, .5)], fine, .05)
    block('ash door', IRON, (5.2, 6.1), (.9, 2.7), (-5.2, 5.2), fine, .15); [turned('hole', IRON, (6.1, 1.8, z), (1, 0, 0), [(.42, 0), (.42, .1), (.3, .12), (.26, .02), (0, .02)], fine, .02) for z in (-3.4, 0, 3.4)]
    lumps(62 if fine else 26, lambda r, k: ((lambda a, q: (3.9 + 2.3 * q * math.cos(a), 2.9 + 3.3 * (1 - q * q) * r.random() + .4, 4.9 * q * math.sin(a)))(r.random() * 6.283, math.sqrt(r.random()))), (.8, 1.35), HOT, 3, fine)
    # the shelf: a board with a round edge, a moulding under it, and a bracket at each end
    block('shelf', WOOD, (0, 11.8), (31.3, 32.6), (-20.7, 20.7), fine, .35)
    for x, y0, y1, z in ((10.7, 30.75, 31.35, 19.7), (10, 30.2, 30.8, 19), (9.2, 29.1, 30.25, 18.3)): block('moulding', WOOD, (0, x), (y0, y1), (-z, z), fine, .24)
    for s in (-1, 1):
        prof = [(8, 22.6), (8.5, 22.8), (8.75, 23.4), (8.6, 24.1), (8.55, 25), (8.8, 26), (9.5, 27), (10.2, 27.9), (10.3, 28.7), (9.9, 29.2), (8, 29.2)]; z0 = s * 15.4; v = [B(x, y, z0 + q) for q in (-1.4, 1.4) for x, y in prof]; m = len(prof); o = solid(v, [tuple(range(m)), tuple(range(2 * m - 1, m - 1, -1))] + [(i, (i + 1) % m, (i + 1) % m + m, i + m) for i in range(m)], 'bracket', WOOD); q = o.modifiers.new('b', 'BEVEL'); q.width = .15; q.segments = 3 if fine else 1; q.limit_method = 'ANGLE'
        turned('drop', WOOD, (8.4, 22.65, z0), (0, -1, 0), [(1.1, -.1), (1.1, .15), (.7, .4), (.5, .8), (0, 1)], fine, .08)
    # a brass fender, on feet
    for y, r in ((3.4, .3), (1.5, .14)): pipe('fender', BRASS, [((8.4, y, -10.6), (8, y, -10.6), (10, y, -10.6), r), ((12, y, -10.6), (11, y, -10.6), (13.2, y, -10.6), r), ((13.3, y, -9.4), (13.3, y, -10.5), (13.3, y, -8), r), ((13.3, y, 9.4), (13.3, y, 8), (13.3, y, 10.5), r), ((12, y, 10.6), (13.2, y, 10.6), (11, y, 10.6), r), ((8.4, y, 10.6), (10, y, 10.6), (8, y, 10.6), r)], fine)
    for i in range(23): z = -9.35 + i * 18.7 / 22; turned('rod', BRASS, (13.3, 1.5, z), (0, 1, 0), [(.08, 0), (.08, .7), (.16, .85), (.16, 1.05), (.08, 1.2), (.08, 1.9)], fine, .02)
    for x, z in ((8.8, -10.6), (13, -10.2), (13, 10.2), (8.8, 10.6)): turned('foot', BRASS, (x, .9, z), (0, 1, 0), [(0, 0), (.42, 0), (.5, .16), (.24, .34), (.17, .6), (.17, 2.4), (.4, 2.6), (.5, 2.95), (.36, 3.25), (0, 3.4)], fine, .04)
    # the scuttle
    turned('scuttle', IRON, (15, .9, 15), (0, 1, 0), [(0, 0), (2.2, 0), (2.3, .2), (2.05, .5), (2.2, .75), (2.8, 1.8), (3.15, 3.2), (3.3, 4.8), (3.45, 5.3), (3.5, 5.5), (3.36, 5.6), (3.2, 5.3), (3.05, 4.4), (0, 4.4)], fine, .06)
    turned('its rim', BRASS, (15, .9, 15), (0, 1, 0), [(3.44, 5.2), (3.6, 5.25), (3.68, 5.45), (3.6, 5.66), (3.3, 5.68), (3.2, 5.5)], fine, .04)
    pipe('handle', BRASS, [((15, 6.1, 11.7), (15, 5.8, 11.7), (15, 9, 11.7), .15), ((15, 10.2, 15), (15, 10.2, 13), (15, 10.2, 17), .19), ((15, 6.1, 18.3), (15, 9, 18.3), (15, 5.8, 18.3), .15)], fine); lumps(20 if fine else 10, lambda r, k: ((lambda a, q: (15 + 2.2 * q * math.cos(a), 5.6 + .9 * (1 - q) * r.random() + .2, 15 + 2.2 * q * math.sin(a)))(r.random() * 6.283, math.sqrt(r.random()))), (.75, 1.2), COAL, 9, fine)

OUT, IN, ASH, CORK, PAPER, BURNT = range(6)
def ashtray(fine):
    # pressed glass, 13 cm across and 3.4 high (.98 out and .51 up), a rest at each quarter wide enough for a cigarette (8 mm); four butts in it, and one left lying in a rest
    n = 96 if fine else 24; rest = lambda a: max(math.exp(-((((a - k * math.pi / 2 + math.pi) % math.tau) - math.pi) / .11) ** 2) for k in range(4))
    def ring(r, y, cut=0, flute=0): return [B((r + flute * abs(math.cos(a * 12))) * math.cos(a), y - cut * rest(a), (r + flute * abs(math.cos(a * 12))) * math.sin(a)) for a in (i * math.tau / n for i in range(n))]
    def skin(rings, stuff, name): v = [p for r in rings for p in r]; k = len(rings); solid(v, [(j * n + i, j * n + (i + 1) % n, j * n + n + (i + 1) % n, j * n + n + i) for j in range(k - 1) for i in range(n)] + [tuple(range(n))[::-1] if stuff == OUT else tuple(range((k - 1) * n, k * n))], name, stuff)
    skin([ring(.8, .01), ring(.87, .03, 0, .01), ring(.91, .1, 0, .03), ring(.94, .34, .03, .03), ring(.96, .44, .1, .01), ring(.945, .49, .13), ring(.89, .51, .14), ring(.83, .495, .14), ring(.79, .45, .11)], OUT, 'glass')
    skin([ring(.79, .45, .11), ring(.76, .34, .03), ring(.72, .2), ring(.65, .13), ring(.5, .11)], IN, 'bowl'); r = random.Random(7)
    v = [B(0, .155, 0)]; k = 72 if fine else 12; rows = 9 if fine else 2
    for j in range(1, rows + 1):
        for i in range(k): a = i * math.tau / k; q = .5 * j / rows * (1 + .3 * noise.noise(Vector((math.cos(a) * 1.7, math.sin(a) * 1.7, 3))) + .22 * noise.noise(Vector((math.cos(a) * 6, math.sin(a) * 6, 1)))); v.append(B(q * math.cos(a), .122 + .035 * (1 - j / rows) + (.018 * noise.noise(Vector((q * 9 * math.cos(a), q * 9 * math.sin(a), 0))) if j < rows else -.01), q * math.sin(a)))
    solid(v, [(0, 1 + i, 1 + (i + 1) % k) for i in range(k)] + [(1 + j * k + i, 1 + j * k + (i + 1) % k, 1 + j * k + k + (i + 1) % k, 1 + j * k + k + i) for j in range(rows - 1) for i in range(k)], 'ash', ASH)
    def butt(at, way, paper, bent=0):
        w = Vector(way).normalized(); p = Vector(at); f = lambda d: tuple(p + w * d); turned('cork', CORK, f(0), tuple(w), [(0, 0), (.058, 0), (.06, .01), (.06, .36)], fine, .004); turned('paper', PAPER, f(.36), tuple(w), [(.0592, 0), (.0585, paper * .6), (.055 if not bent else .066, paper)], fine, .003); turned('burnt', BURNT, f(.36 + paper), tuple(w), [(.054, 0), (.047, .03), (.04, .045), (0, .05)], fine, .01)
    for (x, z), a, up, long in (((-.42, -.24), .35, .02, .14), ((.4, -.32), 2.5, .16, .08), ((.36, .42), 4.0, .24, .2), ((-.34, .4), 5.7, .1, .1)): butt((x, .185, z), (math.cos(a), up, math.sin(a)), long, 1)
    butt((1.12, .455, .01), (-1, -.16, -.05), .5)

things = [window, hearth, ashtray]; names = ['window', 'hearth', 'ashtray']
body = taps[taps.index('def write(fine):'):taps.index('far = write(False)')].replace("font(fine); bpy", "make(fine); bpy").replace("print('taps',", "print(name, "); out = b''; exec(body)
for make, name in zip(things, names): out += write(True) + write(False)
at = os.path.join(os.path.dirname(here), 'data', 'pub-hearth.gz'); open(at, 'wb').write(gzip.compress(out, 9, mtime=0)); print('written', os.path.getsize(at), 'bytes')
