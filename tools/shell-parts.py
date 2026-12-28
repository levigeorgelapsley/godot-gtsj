# The racing single: hull, wing rigger, seat, gate and the two sculls, each apart so they can move. Run: blender -b --python tools/shell-parts.py   (a few seconds). Writes data/shell.gz (src/Ski.cs reads it) and textures/shell_words.png.
# In the game's units and its axes: x the way it goes, y up from the water, z to the right. 14.9 of them to a real metre beside him: a real one is 8.3 m long, .28 wide at the water, 1.6 between the pins, sculls 2.88 with .88 of that inboard. The making of shapes is tools/ski-parts.py's
import os
HERE = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); exec(open(os.path.join(HERE, 'tools', 'ski-parts.py'), encoding='utf8').read().split('WIDE = sp(')[0])
yellow = mat('yellow', (1., 0, 0), 2.3, 0, 4.); inside = mat('inside', (.50, .50, .47), .7); alloy = mat('alloy', (.55, .56, .58), 1.6, .8); black = mat('black', (.010, .010, .011), 1.8); weave = mat('weave', (.016, .016, .018), 2.0); white_ = mat('white_', (.80, .80, .77), 1.5); green_ = mat('green_', (.008, .13, .045), 1.8); gold = mat('gold', (.80, .42, .012), 1.8); shoe = mat('shoe', (.022, .024, .03), .5, 0, .5); grip = mat('grip', (.012, .10, .22), .3, 0, .5); strap = mat('strap', (.75, .75, .72), .4)
PIN, PINY = 11.9, 5.0
WIDE = sp([(-62.3, .10), (-50, .85), (-30, 1.78), (-8, 2.28), (10, 2.32), (30, 1.82), (50, .84), (62.4, .10)]); KEEL = sp([(-62.3, .0), (-50, -.85), (-25, -1.35), (10, -1.42), (35, -1.25), (52, -.70), (62.4, .15)]); TOP = sp([(-62.3, .85), (-24, 1.35), (-13, 1.85), (15, 1.9), (26, 1.45), (62.4, .95)])
C0, C1 = -14., 15.5
def section(x):   # round underneath, near straight up at the side
    w, k, t = WIDE(x), KEEL(x), TOP(x); P = []
    for i in range(15): a = i / 14 * math.pi / 2; q = math.sin(a) ** .92; P.append((k + (min(t - .3, .12) - k) * (1 - math.cos(a)) ** 1.02, w * .985 * q))
    return P + [(t - .16, w), (t - .05, w), (t, w - .06)]
XS = [-62.3, -62, -61.5, -60.5] + [-59 + i * 2 for i in range(60)] + [60.5, 61.5, 62.1, 62.4]; n = len(section(0))
for s in (-1, 1): V = [(x, y, s * z) for x in XS for y, z in section(x)]; shape(V, [(i * n + j, i * n + j + 1, (i + 1) * n + j + 1, (i + 1) * n + j) for i in range(len(XS) - 1) for j in range(n - 1)], yellow, out=(0, -.3, s), angle=50)
for x, o in ((-62.3, -1), (62.4, 1)): P = section(x); V = [(x, y, z) for y, z in P] + [(x, y, -z) for y, z in P[:0:-1]]; shape(V, [tuple(range(len(V)))], yellow, out=(o, 0, 0))
# the canvas at each end of it, a bit crowned, and the place he sits between
SD = [i / 5 - 1 for i in range(11)]; k = len(SD)
def deck(X, m): V = [(x, TOP(x) + .42 * (1 - s * s) * min(1, WIDE(x) / 1.6), s * (WIDE(x) - .06)) for x in X for s in SD]; shape(V, [(i * k + j, i * k + j + 1, (i + 1) * k + j + 1, (i + 1) * k + j) for i in range(len(X) - 1) for j in range(k - 1)], m, out=(0, 1, 0), angle=50)
deck([x for x in XS if x < C0] + [C0], yellow); deck([C1] + [x for x in XS if x > C1], yellow)
# the black lines: along the edge, where the hull and the canvas join, and a thin one in from it on the canvas
line = mat('line', (.006, .006, .007), 1.9); XL = [-62.2 + i * .8 for i in range(156)] + [62.3]
def ribbon(X, f, m, out): V = [p for x in X for p in f(x)]; shape(V, [(i * 2, i * 2 + 1, i * 2 + 3, i * 2 + 2) for i in range(len(X) - 1)], m, out=out, angle=60)
for s in (-1, 1):
    ribbon(XL, lambda x: ((x, TOP(x) - .24, s * (WIDE(x) + .015)), (x, TOP(x) + .004, s * (WIDE(x) + .015))), line, (0, 0, s)); ribbon(XL, lambda x: ((x, TOP(x) + .012, s * (WIDE(x) + .015)), (x, TOP(x) + .06, s * max(0, WIDE(x) - .13))), line, (0, 1, 0))
    for a, b in ((-56, C0), (C1, 56)):
        def thin(x, s=s): w = WIDE(x) - .06; return tuple((x, TOP(x) + .42 * (1 - (z / w) ** 2) * min(1, WIDE(x) / 1.6) + .035, s * z) for z in (w - .36, w - .27))
        ribbon([a + (b - a) * i / 56 for i in range(57)], thin, line, (0, 1, 0))
# (the floor of it is over the water he sits in, or the river's drawn through it)
XI = [C0 + i * (C1 - C0) / 24 for i in range(25)]
for s in (-1, 1): V = [(x, y, s * z) for x in XI for y, z in ((TOP(x), WIDE(x) - .06), (TOP(x) + .02, WIDE(x) - .26), (1.0, WIDE(x) - .32), (.72, WIDE(x) - .5), (.62, 0))]; shape(V, [(i * 5 + j, i * 5 + j + 1, i * 5 + 6 + j, i * 5 + 5 + j) for i in range(24) for j in range(4)], inside, out=(0, 1, -s), angle=50)
for x, o in ((C0, 1), (C1, -1)): shape([(x, .55, -WIDE(x) + .5), (x, .55, WIDE(x) - .5)][::-1] + [(x, TOP(x) + .42 * (1 - s * s), s * (WIDE(x) - .06)) for s in SD], [tuple(range(k + 2))], inside, out=(o, 0, 0))
tube([(C1 + 4.2, TOP(C1 + 4) + .55, 0), (C1 + 2, TOP(C1 + 2) + .75, .9), (C1 + .2, TOP(C1) + .55, 1.75), (C1 - 1.5, TOP(C1) + .12, 2.18)], .13, black, 8); tube([(C1 + 4.2, TOP(C1 + 4) + .55, 0), (C1 + 2, TOP(C1 + 2) + .75, -.9), (C1 + .2, TOP(C1) + .55, -1.75), (C1 - 1.5, TOP(C1) + .12, -2.18)], .13, black, 8)
for x in (-38, 38): turned([(.62, 0), (.62, .07), (.5, .12), (.001, .13)], black, 20, at=(x, TOP(x) + .36, 0), turn=(-math.pi / 2, 0, 0))   # (the hatches that let it dry)
turned([(.001, -.5), (.3, -.42), (.46, -.1), (.46, .15), (.3, .43), (.001, .52)], white_, 18, at=(62.6, .62, 0), turn=(0, math.pi / 2, 0)); box((-36, -1.95, 0), (2.6, 1.6, .10), black, .04, (0, 0, .25)); box((61.2, 1.42, 0), (.12, 1.1, .75), white_, .03)
# what the seat runs on, and what his feet are strapped to
for s in (-1, 1): box((6.2, 1.18, s * .85), (15.4, .16, .30), alloy, .05); box((6.2, .88, s * .85), (15.0, .55, .10), inside, .03); [box((x, 1.36, s * .85), (.3, .3, .34), black, .05) for x in (-1.4, 13.8)]
Q = Matrix.Rotation(-.80, 3, 'Z').to_euler(); t = Vector((-math.sin(.80), math.cos(.80), 0)); f = Vector((math.cos(.80), math.sin(.80), 0))   # (up the board, and out of the face of it, to him)
o0 = Vector((-3.3, .55, 0)); u = Vector((-.72, .70, 0)); nrm = Vector((.70, .72, 0)); tilt = (0, 0, math.atan2(u.y, u.x))
box(o0 + u * 2.0, (4.6, .16, 3.5), weave, .05, tilt); tube([(-6.0, 1.75, -2.0), (-6.0, 1.75, 2.0)], .12, alloy, 8)
for s in (-1, 1): box(o0 + u * 2.0 + nrm * .16 + Vector((0, 0, s * .88)), (3.7, .22, 1.25), shoe, .1, tilt); box(o0 + u * .35 + nrm * .62 + Vector((0, 0, s * .88)), (.5, 1.1, 1.25), shoe, .18, tilt, 3); [box(o0 + u * d + nrm * 1.3 + Vector((0, 0, s * .88)), (.42, .10, 1.42), strap, .04, tilt) for d in (2.0, 2.9)]
# the wing: across behind his back, then out and round to the pins
def wing(P, m, deep=.16, sec=16):
    V = []
    for p, w in P: V += [(p[0] + math.cos(a) * w, p[1] + math.sin(a) * deep * (1 if math.sin(a) > 0 else .6), p[2]) for a in (i / sec * math.tau for i in range(sec))]
    N_ = len(P); shape(V, [(i * sec + j, i * sec + (j + 1) % sec, (i + 1) * sec + (j + 1) % sec, (i + 1) * sec + j) for i in range(N_ - 1) for j in range(sec)] + [tuple(range(sec)), tuple(range((N_ - 1) * sec, N_ * sec))], m, angle=50)
wx = sp([(-11.9, .0), (-9.5, 3.4), (-6, 9.6), (-3, 13.0), (0, 13.6), (3, 13.0), (6, 9.6), (9.5, 3.4), (11.9, .0)]); wy = sp([(-11.9, 4.35), (-6, 3.2), (-2.4, 2.25), (0, 2.15), (2.4, 2.25), (6, 3.2), (11.9, 4.35)])
wing([((wx(z), wy(z), z), .95 - .035 * abs(z)) for z in [-11.9 + i * .7 for i in range(35)]], weave)
for s in (-1, 1): box((13.4, 2.02, s * 2.1), (2.2, .4, .55), alloy, .1); [turned([(.16, 0), (.16, .12), (.001, .14)], alloy, 8, at=(13.4 + d, 2.36, s * 2.1), turn=(-math.pi / 2, 0, 0)) for d in (-.6, .6)]; tube([(0, 4.2, s * PIN), (0, 6.3 if s > 0 else 7.0, s * PIN)], .13, alloy, 12); turned([(.3, 0), (.3, .3), (.001, .32)], alloy, 8, at=(0, 4.02, s * PIN), turn=(-math.pi / 2, 0, 0)); tube([(0, 6.25 if s > 0 else 6.95, s * PIN), (3.2, 5.3, s * 10.4), (6.0, 3.35, s * 8.4)], .11, weave, 8)
lumps.append(lump('hull', 5., .16))
# ---------------------------------------------------------------- the seat, sat on its own middle
P_ = [(x, z) for x, z in ((-1.05, .5), (-1.15, 1.0), (-.7, 1.75), (.2, 1.95), (.95, 1.7), (1.15, 1.0), (.8, .35))]; R_ = P_ + [(x, -z) for x, z in P_[::-1]]; m_ = len(R_)
shape([(x, y, z) for y in (1.88, 2.2) for x, z in R_], [tuple(range(m_)), tuple(range(m_, 2 * m_))[::-1]] + [(i, (i + 1) % m_, m_ + (i + 1) % m_, m_ + i) for i in range(m_)], weave, bevel=.12, seg=3)
for s in (-1, 1): box((0, 1.74, s * .85), (2.3, .22, .22), alloy, .05); [turned([(.22, -.1), (.22, .1)], black, 14, at=(x, 1.48, s * .85)) for x in (-.85, .85)]
lumps.append(lump('seat', 2., .3))
# ---------------------------------------------------------------- the gate, on the pin, open side to the back
box((.52, .0, 0), (.26, 1.35, .95), black, .08); box((.0, -.56, 0), (1.3, .22, .95), black, .08); box((-.02, .60, 0), (1.35, .18, .55), black, .06); box((-.56, .0, 0), (.16, 1.1, .5), black, .05); turned([(.2, 0), (.2, .22), (.001, .24)], alloy, 12, at=(-.56, .66, 0), turn=(-math.pi / 2, 0, 0))
lumps.append(lump('gate', 1.5, .3))
# ---------------------------------------------------------------- a scull, square, the pin its middle, out along z; then the same for the other side
def scull(s):
    tube([(0, 0, s * z) for z in (-11.2, 0, 8, 16, 23)], [.27, .27, .26, .22, .17], weave, 16); tube([(0, 0, s * z) for z in (-1.3, 1.3)], .33, black, 18); turned([(.33, 0), (.62, .02), (.62, .24), (.33, .26)], black, 20, at=(0, 0, s * -.62)); tube([(0, 0, s * z) for z in (-13.1, -13.0, -11.0, -10.8)], [.18, .25, .25, .2], grip, 14)
    for z, m in ((19.6, green_), (20.4, gold), (21.2, green_)): tube([(0, 0, s * z), (0, 0, s * (z + .8))], .215 - (z - 19.6) * .02, m, 16)
    U = [i / 12 for i in range(13)]; W = [i / 8 * 2 - 1 for i in range(9)]; hi = sp([(0, .2), (.2, .75), (.55, 1.25), (.9, 1.35), (1, 1.15)]); lo = sp([(0, -.2), (.2, -.95), (.5, -1.65), (.9, -1.8), (1, -1.55)])
    def at(u, w, d): y = hi(u) * w if w > 0 else -lo(u) * w; return (-.42 * math.sin(u * 2.3) + .30 * (y / 1.6) ** 2 * -1 * u + d, y, s * (22.6 + 7.2 * u))
    A = len(U); B = len(W)
    for a, b, m in ((0, 9, green_), (9, 10, gold), (10, 12, white_)):
        X = range(a, b + 1); V = [at(U[i], w, d) for d in (-.05, .05) for i in X for w in W]; c = len(X) * B; F = []
        for q in (0, 1): F += [(q * c + i * B + j, q * c + i * B + j + 1, q * c + (i + 1) * B + j + 1, q * c + (i + 1) * B + j)[::1 if q else -1] for i in range(len(X) - 1) for j in range(B - 1)]
        R = [j for j in range(B)] + [i * B + B - 1 for i in range(1, len(X))] + [(len(X) - 1) * B + j for j in range(B - 2, -1, -1)] + [i * B for i in range(len(X) - 2, 0, -1)]; F += [(R[i], R[(i + 1) % len(R)], c + R[(i + 1) % len(R)], c + R[i]) for i in range(len(R))]; shape(V, F, m, angle=50)
    tube([(.04, 0, s * 22.4), (.0, 0, s * 25), (-.12, 0, s * 28)], [.17, .13, .04], weave, 10)
for s in (-1, 1): scull(s); lumps.append(lump('scull', 2., .4))

out = os.path.join(D or os.path.join(HERE, 'data'), 'shell.gz')   # (laid out as ski.gz is)
with gzip.GzipFile(out, 'wb', 9, mtime=0) as z:
    for name, P, ix in lumps:
        a = np.zeros(len(P), dtype=[('p', '<f4', 3), ('n', '<i2', 3), ('c', 'u1', 3), ('m', 'u1', 3)])
        for i, (v, q, k, o) in enumerate(P): c, g, mt, gr = M[k]; a[i] = (tuple(v), tuple(round(w * 32767) for w in q), tuple(round(255 * math.sqrt(w * o)) for w in c), (round(255 * min(1, g / 2.5) * (.35 + .65 * o)), round(255 * mt), round(255 * gr / 4)))
        t = np.array(ix, '<i4').reshape(-1, 3); z.write(struct.pack('<ii', len(P), t.size)); z.write(a.tobytes()); z.write(t.tobytes())
print('SHELL file', os.path.getsize(out))
# its name, for the side: white on black, and black on the boat
bpy.ops.wm.read_factory_settings(use_empty=True); S = bpy.context.scene; S.render.engine = 'CYCLES'; S.cycles.samples = 32; S.render.resolution_x, S.render.resolution_y = 1024, 128; S.view_settings.view_transform = 'Standard'
white = bpy.data.materials.new('w'); white.use_nodes = True; t = white.node_tree; t.nodes.clear(); e = t.nodes.new('ShaderNodeEmission'); q = t.nodes.new('ShaderNodeOutputMaterial'); t.links.new(e.outputs[0], q.inputs[0]); p = 'C:/Windows/Fonts/arialbd.ttf'
c = bpy.data.curves.new('t', 'FONT'); c.body = 'FOYLACHER'; c.size = .56; c.align_x = 'CENTER'; c.align_y = 'CENTER'; c.space_character = 1.12; c.materials.append(white); c.font = bpy.data.fonts.load(p) if os.path.exists(p) else c.font; S.collection.objects.link(bpy.data.objects.new('t', c))
c = bpy.data.cameras.new('c'); c.type = 'ORTHO'; c.ortho_scale = 4; o = bpy.data.objects.new('c', c); S.collection.objects.link(o); o.location = (0, 0, 5); S.camera = o; S.render.image_settings.file_format = 'PNG'; S.render.image_settings.color_mode = 'BW'; S.render.filepath = os.path.join(D or os.path.join(HERE, 'textures'), 'shell_words.png'); bpy.ops.render.render(write_still=True); print('SHELL words')
