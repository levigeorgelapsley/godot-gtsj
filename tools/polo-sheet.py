# The Polo's own sheet: paint, gaps, glass, and lamps and grilles that are modelled and lit. Run: blender -b --python tools/polo-sheet.py   (about a minute). Writes textures/polo_colour.png and polo_shape.png, which car.gdshader reads.
# It's laid out as the browser game's sheet has it (that one's dots are the numbers here): the side, half the front, half the back, each flat on. The side is u = 9.4 x + 329, the front 9.4 |z| + 667.6, the back 9.4 |z| + 827.7, and v = 9.4 y + 774 for them all.
# colour: alpha says what a spot is, as on the old sheet: 1 solid, about .5 glass, about .25 a lamp. shape: which way it leans (red, green), how shiny (blue), how open to the sky (alpha)
import bpy, gzip, json, math, os, struct, sys
import numpy as np
W, H, V0 = 4096, 952, 797.; K = W / 980
HERE = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); OUT = os.environ.get('POLO_OUT', os.path.join(HERE, 'textures')); TMP = os.environ.get('POLO_TMP', bpy.app.tempdir); FINE = int(os.environ.get('POLO_SAMPLES', '96'))
X, Y = np.meshgrid((np.arange(W) + .5) / K, V0 + (np.arange(H) + .5) / K); X = X.astype('f4'); Y = Y.astype('f4')
SIDE, FRONT, BACK = (X < 660), (X > 660) & (X < 820), X > 820
def line(pts):
    d = np.full(X.shape, 1e9, 'f4')
    for (ax, ay), (bx, by) in zip(pts, pts[1:]): dx, dy = bx - ax, by - ay; h = np.clip(((X - ax) * dx + (Y - ay) * dy) / (dx * dx + dy * dy), 0, 1); d = np.minimum(d, np.hypot(X - ax - dx * h, Y - ay - dy * h))
    return d
def poly(pts, r=0.):   # how far outside it (inside: under nought), its corners rounded by r
    if r: pts = shrunk(pts, r)
    d = line(pts + pts[:1]); s = np.zeros(X.shape, bool)
    for (ax, ay), (bx, by) in zip(pts, pts[1:] + pts[:1]):
        if ay != by: s ^= ((ay > Y) != (by > Y)) & (X < (bx - ax) * (Y - ay) / (by - ay) + ax)
    return np.where(s, -d, d) - r
def shrunk(pts, r):
    n = len(pts); a = sum(pts[i][0] * pts[(i + 1) % n][1] - pts[(i + 1) % n][0] * pts[i][1] for i in range(n)); s = 1 if a > 0 else -1; o = []
    for i in range(n):
        p, q, t = (np.array(pts[(i + k) % n], float) for k in (-1, 0, 1)); e, f = q - p, t - q; e /= np.linalg.norm(e); f /= np.linalg.norm(f); ne, nf = np.array((-e[1], e[0])) * s, np.array((-f[1], f[0])) * s; m = ne + nf; o.append(tuple(q + m * r / max(.35, 1 + ne @ nf)))
    return o
def soft(pts, n=8):   # a smooth line through them
    P = np.array(pts, float); P = np.vstack([2 * P[0] - P[1], P, 2 * P[-1] - P[-2]]); o = []
    for i in range(1, len(P) - 2):
        for t in np.arange(n) / n: a, b, c, d = P[i - 1:i + 3]; o.append(tuple(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3)))
    return o + [tuple(P[-2])]
def step(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
inside = lambda d, w=.12: 1 - step(-w, w, d)

# ---------------------------------------------------------------- round the corners. The body goes over from the front's picture to the side's at a corner, and from the back's to the side's: anything that goes round one is laid out along a line that runs round the car itself (so it can't step where the pictures meet), and not in either picture.
# ROUND_F: 787 at the front corner, more going back along the side, less going in to the middle. ROUND_B: 300 at the back corner, more going forward along the side. Both go by where each dot is on the car, out of data/cars.gz
def body():
    b = gzip.open(os.path.join(HERE, 'data', 'cars.gz')).read(); n = struct.unpack('<i', b[:4])[0]; J = json.loads(b[4:4 + n]); p = next(q for c in J['cars'] if c['kind'] == 'polo' for q in c['parts'] if q['wheel'] < 0 and q['lod'] == 0)
    P, U = (np.frombuffer(b, '<f4', p[k]['n'], 4 + n + p[k]['at']).reshape(-1, 3, w) for k, w in (('p', 3), ('uv', 2))); U = U * 1024; out = np.full((H, W), np.nan, 'f4')     # (what a flat picture doesn't say: how far out to the side, or how far forward)
    for t in range(len(P)):
        u = U[t]; m = u.mean(0)
        if m[1] <= V0 or m[0] > 979: continue
        side, back = m[0] < 660, m[0] > 820; h = np.abs(P[t, :, 2]) if side else P[t, :, 0]; q = (u - (0, V0)) * K - .5; lo = np.maximum(np.floor(q.min(0)).astype(int), 0); hi = np.minimum(np.ceil(q.max(0)).astype(int), (W - 1, H - 1)); d = (q[1, 0] - q[0, 0]) * (q[2, 1] - q[0, 1]) - (q[2, 0] - q[0, 0]) * (q[1, 1] - q[0, 1])
        if abs(d) < 1e-3 or (hi < lo).any(): continue
        x, y = np.meshgrid(np.arange(lo[0], hi[0] + 1), np.arange(lo[1], hi[1] + 1)); b1 = ((x - q[0, 0]) * (q[2, 1] - q[0, 1]) - (q[2, 0] - q[0, 0]) * (y - q[0, 1])) / d; b2 = ((q[1, 0] - q[0, 0]) * (y - q[0, 1]) - (x - q[0, 0]) * (q[1, 1] - q[0, 1])) / d
        ok = (b1 > -.02) & (b2 > -.02) & (b1 + b2 < 1.02); v = h[0] + (h[1] - h[0]) * b1 + (h[2] - h[0]) * b2; o = out[lo[1]:hi[1] + 1, lo[0]:hi[0] + 1]; o[...] = np.where(ok & (np.isnan(o) | ((v < o) if back else (v > o))), v, o)
    for i in range(48):   # a margin round it, for the smaller copies
        gone = np.isnan(out); a = np.zeros_like(out); c = np.zeros_like(out)
        for s, ax in ((1, 0), (-1, 0), (1, 1), (-1, 1)): r = np.roll(out, s, ax); g = ~np.isnan(r); a += np.where(g, r, 0); c += g
        out = np.where(gone & (c > 0), a / np.maximum(c, 1), out)
    return out
D = body(); ax = np.where(SIDE, (X - 329) / 9.4, D); az = np.where(SIDE, D, (X - np.where(FRONT, 667.6, 827.7)) / 9.4)
ROUND_F = np.where(~np.isnan(D) & (FRONT | (SIDE & (X > 430))), 787 + 9.4 * (az - ax + 16.35), 1e5).astype('f4'); ROUND_B = np.where(~np.isnan(D) & (BACK | (SIDE & (X < 170))), 300 + 9.4 * (az + ax + 18.2), 1e5).astype('f4'); FLAT = X
def on(R, f):   # draw it along one of those
    global X; X = R; r = f(); X = FLAT; return np.where(R > 9e4, 99, r)

# ---------------------------------------------------------------- where everything is. (HEAD and TAIL go round a corner: ROUND_F and ROUND_B)
HEAD = [(686, 884.5), (787, 880.6), (799, 882.4), (838, 899.4), (787, 901.4), (705, 897.5)]
TAIL = [(235, 921), (240, 889.5), (300, 888.2), (320, 889.3), (338, 903), (337, 915.5), (319, 926), (300, 929)]
GRILLE = [(650, 881), (720, 883.5), (727, 897), (650, 896.5)]; MOUTH = [(650, 806.5), (757, 809.5), (749, 843), (650, 844.5)]; FOG = [(757, 819), (783, 821), (782, 846), (758, 847)]
WIN = [[(116, 967), (146, 955.5), (147, 988.5), (127, 983.5)], [(153.5, 954), (180, 942), (276.5, 940), (276.5, 1003.5), (180, 1000), (156, 990)], [(294, 940), (408, 938.5), (405, 946), (319, 999), (296, 1001)]]
SCREEN = [(640, 937.5), (768, 937.5), (771, 950), (754, 1001), (640, 1002)]; HATCH = [(800, 944), (926, 944.5), (929, 956), (913, 991), (800, 993)]

# ---------------------------------------------------------------- the lamps and grilles, modelled and lit
def rest(slab, rod, ring, bowl, put, mat, black, chrome, satin, pit, dull, clear, lens, red, deep, S):
    # the grille between them: slats, and a bright strip along the foot of it
    slab(GRILLE, -11, -10, pit, 0); [slab([(648, y), (727, y + .5), (727, y + 1.7), (648, y + 1.2)], -9, -3.4, black, .45) for y in (884.6, 887.9, 891.2, 894.4)]; rod([(648, 881.9, -2.6), (722, 884.2, -2.6)], .55, chrome)
    # the mouth below: a honeycomb with a bar across
    slab(MOUTH, -12, -11, pit, 0); s = 3.1
    for j in range(-1, 9):
        for i in range(-1, 24): cx, cy = 650 + i * s * 1.732 + (j % 2) * s * .866, 807 + j * s * 1.5; rod([(cx + math.cos(a) * s, cy + math.sin(a) * s, -6.5) for a in (math.pi / 6 + k * math.pi / 3 for k in range(4))], .52, black)
    slab([(640, 824.5), (756, 825.6), (755.4, 829.2), (640, 828.6)], -8, -2.2, black, .8)
    # the fog lamp
    slab(FOG, -11, -9, dull, 0); [slab([(757, y), (784, y + .8), (784, y + 2), (757, y + 1.2)], -8.6, -6, black, .4) for y in (821.5, 826, 830.5, 835, 839.5, 843.5)]; bpy.ops.mesh.primitive_cylinder_add(location=(769.6, 833.2, -6), radius=8.7, depth=5, vertices=96); put(bpy.context.object, black, .5); ring(769.6, 833.2, -3.4, 7.4, .7, chrome); bowl(769.6, 833.2, -4.8, 6.9, 1.9, clear); ring(769.6, 833.2, -3, 4.1, .22, satin); bowl(769.6, 833.2, -3.1, 2.2, .8, lens)
    # reflectors low on the bumper, and the third brake light
    for q in ([(911, 830.6), (939, 832), (938.6, 838), (911.4, 836.8)], [(800, 995.4), (858, 995.8), (856, 1000.6), (800, 1001)]): slab(q, -6, -3, red, .7); [rod([(x, q[0][1] - 1, -3), (x, q[2][1] + 1, -3)], .3, deep) for x in np.arange(q[0][0], q[1][0], 2)]
    # a badge of nobody's: a ring, and a hurl laid across it
    for x, y in ((667.6, 889.4), (827.7, 906.5)): bpy.ops.mesh.primitive_cylinder_add(location=(x, y, -2.6), radius=8.6, depth=3, vertices=128); put(bpy.context.object, black, .6); ring(x, y, -.9, 7.9, .75, chrome); rod([(x, y - 6.8, -.9), (x, y + 1.6, -.9)], .8, chrome); slab([(x - 1.2, y + .6), (x + 1.2, y + .6), (x + 3.1, y + 6.6), (x - 3.1, y + 6.6)], -1.4, -.3, chrome, .5)
def made(lamps):   # the lamps that go round a corner by themselves, each along its own line; or all the rest
    bpy.ops.wm.read_factory_settings(use_empty=True); S = bpy.context.scene; S.render.engine = 'CYCLES'; S.cycles.samples = FINE; S.cycles.use_denoising = True; S.cycles.max_bounces = 6; S.view_settings.view_transform = 'Standard'; S.render.resolution_x, S.render.resolution_y = W, H; S.render.film_transparent = False
    def mat(name, col, metal=0., rough=.4, coat=0., glow=0.):
        m = bpy.data.materials.new(name); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value = (*col, 1); b.inputs['Metallic'].default_value = metal; b.inputs['Roughness'].default_value = rough; b.inputs['Coat Weight'].default_value = coat
        if glow: b.inputs['Emission Color'].default_value = (*col, 1); b.inputs['Emission Strength'].default_value = glow
        return m
    chrome = mat('chrome', (.86, .88, .9), 1, .12); satin = mat('satin', (.55, .57, .6), 1, .3); black = mat('black', (.006, .006, .007), 0, .25, .5); dull = mat('dull', (.012, .012, .013), 0, .65); pit = mat('pit', (.0015, .0015, .0015), 0, .9); lens = mat('lens', (.30, .36, .42), .85, .05, 1); led = mat('led', (.95, .97, 1), 0, .4, 0, .75)
    tray = mat('tray', (.42, .44, .47), .9, .28)
    red = mat('red', (.42, .004, .004), 0, .5, 0, .12); deep = mat('deep', (.13, .001, .001), 0, .5); bright = mat('bright', (.9, .02, .012), 0, .5, 0, .45); clear = mat('clear', (.72, .72, .74), .3, .2); amber = mat('amber', (.85, .20, .004), 0, .3, 0, .1)
    def put(o, m, bevel=0., seg=3):
        o.data.materials.clear(); o.data.materials.append(m)
        if bevel: b = o.modifiers.new('b', 'BEVEL'); b.width = bevel; b.segments = seg; b.limit_method = 'ANGLE'
        for p in o.data.polygons: p.use_smooth = True
        if bevel: o.modifiers.new('w', 'WEIGHTED_NORMAL')
        return o
    def slab(pts, z0, z1, m, bevel=.4):
        n = len(pts); a = sum(pts[i][0] * pts[(i + 1) % n][1] - pts[(i + 1) % n][0] * pts[i][1] for i in range(n)); pts = pts if a > 0 else pts[::-1]; me = bpy.data.meshes.new('s'); me.from_pydata([(x, y, z0) for x, y in pts] + [(x, y, z1) for x, y in pts], [], [tuple(range(n))[::-1], tuple(range(n, 2 * n))] + [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)]); o = bpy.data.objects.new('s', me); S.collection.objects.link(o); return put(o, m, bevel)
    def ring(x, y, z, R, r, m, sx=1): bpy.ops.mesh.primitive_torus_add(location=(x, y, z), major_radius=R, minor_radius=r, major_segments=96, minor_segments=20); o = bpy.context.object; o.scale = (sx, 1, 1); return put(o, m)
    def bowl(x, y, z, R, deep_, m, sx=1): bpy.ops.mesh.primitive_uv_sphere_add(location=(x, y, z), radius=1, segments=64, ring_count=32); o = bpy.context.object; o.scale = (R * sx, R, deep_); return put(o, m)
    def rod(pts, r, m):
        c = bpy.data.curves.new('r', 'CURVE'); c.dimensions = '3D'; c.bevel_depth = r; c.bevel_resolution = 6; s = c.splines.new('POLY'); s.points.add(len(pts) - 1)
        for p, q in zip(s.points, pts): p.co = (*q, 1)
        o = bpy.data.objects.new('r', c); S.collection.objects.link(o); c.materials.append(m); return o
    def off(P, d): return shrunk(P, d)
    slab([(-60, 760), (1040, 760), (1040, 1060), (-60, 1060)], -14, -12, pit, 0)
    # a headlamp: a black tray, a strip of daylight running lights along the foot and up the end of it, two lenses in bright cups
    def headlamp(P, eyes, strip):
        slab(P, -9, -6, black, 0); slab(off(P, 1.), -7, -5.4, satin, .5); slab(off(P, 2.3), -6.4, -5, tray, .5)
        for x, y, R in eyes: ring(x, y, -4.2, R, .75, chrome, 1.25); ring(x, y, -4.7, R * .8, .5, satin, 1.25); bowl(x, y, -5.2, R * .74, 2.6, lens, 1.25); ring(x, y, -3.1, R * .52, .16, black, 1.25)     # (wider than high: they're on a slant there)
        rod(strip, .85, led); rod([(x, y, z - .5) for x, y, z in strip], 1.35, chrome)
    if lamps:
        headlamp(HEAD, [(722, 891.2, 5.6), (763, 891.2, 6.4)], [(700, 886.6, -3.4), (745, 884.7, -3.4), (787, 883.1, -3.4), (797, 884.6, -3.4), (825, 896.6, -3.4)])
        for i in range(4): slab([(778 + i * 4, 886.4), (779.8 + i * 4, 886.4), (779.8 + i * 4, 898), (778 + i * 4, 898)], -5.6, -4.2, chrome, .3)
        slab([(795, 887.4), (801, 889), (818, 897), (795, 897.8)], -5.6, -4.4, amber, .5); [rod([(796.6 + i * 2.6, 897, -4.3), (796.6 + i * 2.6, 888.2 + i * 1.25, -4.3)], .3, amber) for i in range(7)]
    # a tail lamp: deep red, ribbed, with two bright bars round in it, a white part to reverse by and an amber one
    def tail(P, bars, white, amb):
        slab(P, -9, -5, deep, .5); slab(off(P, 1.6), -5.4, -4.2, red, .9)
        lo, hi = min(p[0] for p in P), max(p[0] for p in P); [rod([(x, 880, -4.35), (x, 940, -4.35)], .34, red) for x in np.arange(lo, hi, 1.7)]
        for b in bars: rod([(x, y, -3.4) for x, y in soft(b)], 1.75, bright); rod([(x, y, -5.2) for x, y in soft(b)], 2.7, deep)
        for q, m in ((white, clear), (amb, amber)): slab(q, -4.6, -2.9, m, .7); x0, x1 = q[0][0], q[1][0]; [rod([(x, q[0][1] + .8, -2.85), (x, min(q[2][1], q[3][1]) - .8, -2.85)], .3, m) for x in np.arange(x0 + 1.2, x1 - .6, 1.5)]
    if lamps: tail(TAIL, [[(262, 895.6), (250, 896.2), (243.5, 906), (242, 914), (262, 918.6), (300, 922.4), (317, 919.6), (328, 912), (328.6, 905), (317, 896.6), (300, 895), (262, 895.6)]], [(251, 902.4), (270, 902.2), (270, 911.6), (250, 910.4)], [(273, 902.2), (315, 902.4), (315, 913.6), (273, 911.8)])
    else: rest(slab, rod, ring, bowl, put, mat, black, chrome, satin, pit, dull, clear, lens, red, deep, S)
    # light: a bright sky over the car, the road below it, two long soft lamps
    w = bpy.data.worlds.new('w'); S.world = w; w.use_nodes = True; N = w.node_tree; g = N.nodes.new('ShaderNodeTexGradient'); r = N.nodes.new('ShaderNodeValToRGB'); mp = N.nodes.new('ShaderNodeMapping'); tc = N.nodes.new('ShaderNodeTexCoord'); mp.inputs['Rotation'].default_value = (0, 0, -math.pi / 2); mp.inputs['Location'].default_value = (.5, 0, 0); mp.inputs['Scale'].default_value = (.5, .5, .5); N.links.new(tc.outputs['Generated'], mp.inputs[0]); N.links.new(mp.outputs[0], g.inputs[0]); N.links.new(g.outputs[0], r.inputs[0]); N.links.new(r.outputs[0], N.nodes['Background'].inputs[0])
    e = r.color_ramp.elements; e[0].position = .35; e[0].color = (.10, .10, .10, 1); e[1].position = .8; e[1].color = (.75, .86, 1, 1); q = e.new(.49); q.color = (.07, .08, .06, 1); q = e.new(.53); q.color = (.8, .85, .9, 1); N.nodes['Background'].inputs[1].default_value = 1.
    for x in (100, 300, 500, 740, 900): a = bpy.data.lights.new('a', 'AREA'); a.energy = 60000; a.size = 160; a.shape = 'RECTANGLE'; a.size_y = 14; o = bpy.data.objects.new('a', a); S.collection.objects.link(o); o.location = (x, 985, 90); o.rotation_euler = (math.radians(-46), 0, 0)
    c = bpy.data.cameras.new('c'); c.type = 'ORTHO'; c.ortho_scale = 980; c.clip_end = 1000; o = bpy.data.objects.new('c', c); S.collection.objects.link(o); o.location = (490, V0 + H / K / 2, 300); S.camera = o; S.render.image_settings.file_format = 'PNG'; S.render.image_settings.color_mode = 'RGB'; S.render.image_settings.color_depth = '16'; S.render.filepath = os.path.join(TMP, 'polo-lamps.png' if lamps else 'polo-lit.png'); bpy.ops.render.render(write_still=True); print('POLO lit', S.render.filepath)
    im = bpy.data.images.load(S.render.filepath); im.colorspace_settings.name = 'Non-Color'; a = np.empty(W * H * 4, 'f4'); im.pixels.foreach_get(a); return a.reshape(H, W, 4)[:, :, :3]      # (row nought is the foot of it, as v is)
lit = made(False); lamps = made(True)
def lamp(R):   # that picture, looked at along the line
    x = np.clip(R * K - .5, 0, W - 1.01); i = x.astype(int); f = (x - i)[..., None]; r = np.arange(H)[:, None]; return lamps[r, i] * (1 - f) + lamps[r, i + 1] * f
LIT_F, LIT_B = lamp(np.where(ROUND_F > 9e4, 0, ROUND_F)), lamp(np.where(ROUND_B > 9e4, 0, ROUND_B))

# ---------------------------------------------------------------- the rest of it, drawn
srgb = lambda c: np.where(np.array(c) <= .0031308, np.array(c) * 12.92, 1.055 * np.maximum(np.array(c), 1e-9) ** (1 / 2.4) - .055)
C = np.zeros((H, W, 3), 'f4'); C[:] = (1., .42, 0.); A = np.ones((H, W), 'f4'); high = np.zeros((H, W), 'f4'); shine = np.full((H, W), 1., 'f4'); ao = np.ones((H, W), 'f4')
def lay(m, col, a=None, sh=None):
    global C, A, shine; m = np.asarray(m, 'f4'); C = C * (1 - m[..., None]) + np.asarray(col, 'f4') * m[..., None]
    if a is not None: A = np.where(m > .5, a, A)
    if sh is not None: shine = shine * (1 - m) + sh * m
def gap(d, w=.26, deep=1.):   # a shut line: dark in it, its two edges rolled over
    global high, ao; high -= np.exp(-(d / (w * 2.1)) ** 2) * .55 * deep; ao *= 1 - .45 * deep * np.exp(-(d / (w * 4.5)) ** 2); lay((1 - step(w * .62, w * 1.25, d)) * deep, (.014, .012, .012), None, .05)
door = soft([(422, 821), (426.5, 845), (430.5, 872), (432, 895), (431, 915), (429, 936)]); rear = soft([(190, 821), (188.5, 846), (180, 872), (163, 897), (147, 918), (136, 938)])
high += 1.1 * np.exp(-((Y - (917 - (X - 50) * .033)) / 3.4) ** 2) * SIDE * step(40, 90, X) * (1 - step(520, 575, X)) - .7 * np.exp(-((Y - (909 - (X - 50) * .033)) / 3.) ** 2) * SIDE * step(40, 90, X) * (1 - step(520, 575, X))   # the crease along the side
for d in (line(door), line(rear), line([(280, 821), (280.4, 860), (280, 938)]), line([(190, 821), (422, 821)])): gap(np.where(SIDE, d, 99))
gap(np.where(SIDE, np.abs(poly([(99, 901), (125, 901), (125, 925), (99, 925)], 6)), 99), .2, .85); gap(on(ROUND_F, lambda: line(soft([(560, 877), (700, 878), (787, 877.2), (835, 879.5), (875, 881.5)]))), .24, .9)   # (the bonnet's own line is car.gdshader's)
for x in (169, 308): e = np.where(SIDE, np.hypot((X - x) / 19, (Y - 914) / 7), 9); high -= 2.6 * (1 - step(.25, 1, e)); ao *= 1 - .3 * (1 - step(.4, 1.05, e))
high += .9 * np.exp(-((Y - 868) / 3.) ** 2) * FRONT * (1 - step(690, 770, ROUND_F))
gap(on(ROUND_B, lambda: line(soft([(100, 838.4), (232, 840), (255, 843.5), (265, 853), (271, 867), (284, 876), (306, 878.6), (345, 878.4), (385, 877)])))); gap(np.where(BACK, line(soft([(900, 918), (902.4, 926), (906, 935), (911, 944)])), 99), .24, .6)
n = poly([(790, 843.5), (905, 843.5), (908, 873), (790, 873)], 4); n = np.where(BACK, n, 99); high -= 2.4 * inside(n, 1.5); ao *= 1 - .22 * inside(n, 2.5); high += 1. * np.exp(-((Y - 918) / 2.6) ** 2) * BACK * (1 - step(850, 893, X))
# black plastic: sills, the lip under the front, the foot of the back bumper, the vents under the screen
speck = np.random.default_rng(3).normal(size=(H, W)).astype('f4'); speck = (speck + np.roll(speck, 1, 0) + np.roll(speck, 1, 1) + np.roll(speck, (1, 1), (0, 1))) / 4
for d in (np.where(SIDE, poly([(187, 796), (456, 796), (455, 818), (188, 818)], 2.4), 99), on(ROUND_F, lambda: poly([(500, 780), (880, 780), (880, 808), (800, 812.5), (765, 815), (600, 805), (500, 805)], 1.5)), on(ROUND_B, lambda: poly([(50, 780), (400, 780), (400, 818), (330, 823), (290, 826), (50, 826)], 3)), np.where(FRONT, poly([(640, 921), (830, 921), (830, 938), (640, 938)]), 99)):
    m = inside(d); gap(np.abs(d), .2, .7); lay(m, (.155, .155, .16), None, .3); high += speck * .16 * m; C += (speck * .02 * m)[..., None]
m = np.where(FRONT, inside(np.abs(((Y - 921) % 2.6) - 1.3) - .5, .2) * (Y > 923) * (Y < 936) * (X < 790), 0); lay(m * .85, (.02, .02, .02)); high -= m * .6
# the glass, black round the edge of it where it's stuck in, and the rubber; a bright line along the foot of the side windows
trim = np.where(SIDE, poly([(104, 964), (126, 950.5), (158, 939.8), (200, 936.4), (433, 935.6), (430, 941), (322, 1006), (176, 1006.5), (124, 989)], 3), 99); lay(inside(trim), (.05, .05, .055), None, .75); gap(np.abs(trim), .2, .6)
for d, e in [(np.where(SIDE, poly(w, 3.2), 99), 1.1) for w in WIN] + [(np.where(FRONT, poly(SCREEN, 9), 99), 3.6), (np.where(BACK, poly(HATCH, 8), 99), 3.4)]:
    lay(inside(d), (.03, .03, .033), None, 1.3); gap(np.abs(d), .28, .8); high += .5 * inside(np.abs(d + .5) - .5, .3); lay(inside(d + e, .1), (.045, .065, .08), .5, 1.6)
chr_ = np.where(SIDE, line(soft([(103, 963.4), (126, 950), (158, 939.2), (200, 935.8), (300, 935.4), (433, 935.2)])), 99); lay(inside(chr_ - .75, .15), (.74, .76, .79), 1., 1.5); high += np.sqrt(np.clip(1 - (chr_ / 1.) ** 2, 0, 1)) * .8
if True:      # the wiper at the back's own, and the wires in the back window
    m = np.where(BACK & (A < .75), inside(np.abs((Y - 948) % 5.4 - 2.7) - .13, .1), 0); lay(m * .55, (.10, .05, .03))
# what was lit
for P, r, a, sh in ((GRILLE, 1.2, 1., .55), (MOUTH, 5, 1., .4), (FOG, 3, 1., .5), (HEAD, 3, .25, 1.7), (TAIL, 5, .25, 1.6), ([(910, 829.8), (940, 831.2), (939.6, 838.9), (910.4, 837.6)], 1.4, .25, 1.4), ([(790, 994.6), (859, 995), (857, 1001.4), (790, 1001.8)], 1.4, .25, 1.4)):
    x = sum(p[0] for p in P) / len(P); L, G = (LIT_F, ROUND_F) if P is HEAD else (LIT_B, ROUND_B) if P is TAIL else (lit, None); d = on(G, lambda: poly(P, r)) if G is not None else np.where(FRONT if x < 820 else BACK, poly(P, r), 99); gap(np.maximum(d, 0) + (d < -1) * 9, .5, .9); m = inside(d, .1); C = C * (1 - m[..., None]) + L * m[..., None]; A = np.where(m > .5, a, A); shine = shine * (1 - m) + sh * m; high = high * (1 - m)
for x, y in ((667.6, 889.4), (827.7, 906.5)): d = np.hypot(X - x, Y - y) - 8.8; d = np.where(FRONT if x < 820 else BACK, d, 99); gap(np.abs(d), .3, .9); m = inside(d, .1); C = C * (1 - m[..., None]) + lit * m[..., None]; A = np.where(m > .5, 1., A); shine = shine * (1 - m) + 1.2 * m; high = high * (1 - m)
# fingers and sills: where dirt sits in under everything
gx = (np.roll(high, -1, 1) - np.roll(high, 1, 1)) * K / 2; gy = (np.roll(high, -1, 0) - np.roll(high, 1, 0)) * K / 2; nx, ny = -gx * .34, -gy * .34; l = np.sqrt(nx * nx + ny * ny + 1); nx /= l; ny /= l
def save(name, rgb, a):
    px = np.ones((H, W, 4), 'f4'); px[..., :3] = np.clip(rgb, 0, 1); px[..., 3] = np.clip(a, 0, 1); im = bpy.data.images.new(name, W, H, alpha=True); im.colorspace_settings.name = 'Non-Color'; im.alpha_mode = 'CHANNEL_PACKED'; im.pixels.foreach_set(px[::-1].ravel()); im.filepath_raw = os.path.join(OUT, name + '.png'); im.file_format = 'PNG'; im.save(); print('POLO', im.filepath_raw, os.path.getsize(im.filepath_raw))     # (upside down, so v goes the way it does on the old one)
save('polo_colour', C, A); save('polo_shape', np.stack([nx * .5 + .5, ny * .5 + .5, shine / 2], -1), ao)
