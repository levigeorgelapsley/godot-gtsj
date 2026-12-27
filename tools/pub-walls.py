# What hangs in The Wee Cannon: four frames, a clock, a telly, the lamps from the ceiling and the lamps on the walls. Made in Blender, written to data/pub-walls.gz for src/RoomBar.cs to read.
#   blender --background --factory-startup --python tools/pub-walls.py [-- picture.png]
# In the game's own units, 15 to the metre. Things on a wall: x out of it, y up, z along. The lamp hangs from 0, 0, 0 (its globe 15 below).
# As tools/pub-taps.py (which it borrows from): each thing near, then far; in each, one after another: gilt, wood, brass, black, glass that's lit, a light.
import bpy, gzip, math, os, re, struct, sys
from mathutils import Vector
here = os.path.dirname(os.path.abspath(__file__)); taps = open(os.path.join(here, 'pub-taps.py'), encoding='utf8').read()
exec(taps[taps.index('import bpy'):taps.index('CHROME, BLACK')])   # (add, turned, oval, block, blobs, pipe)
GILT, WOOD, BRASS, BLACK, OPAL, LED = range(6)

def frame(w, h, fine, metal=GILT):
    """round a picture that wide and high: a moulding with its corners mitred, beads round the inside, shells at the corners, and a plate (the game puts the picture in at x .45 and the words on the plate at x 1.34, 7.6 by 1)"""
    line = [(0, .3), (0, .55), (.12, .62), (.3, .62), (.36, .5), (.55, .56), (.8, .8), (1.02, 1.12), (1.16, 1.2), (1.28, 1.12), (1.32, .95), (1.5, 1), (1.72, 1.32), (1.9, 1.38), (2, 1.25), (2, 0)] if fine else [(0, .3), (.1, .62), (.5, .52), (1.15, 1.2), (1.35, .95), (1.85, 1.36), (2, 0)]
    v = [B(x, sy * (h / 2 + d), sz * (w / 2 + d)) for d, x in line for sy, sz in ((-1, -1), (-1, 1), (1, 1), (1, -1))]; f = [(k * 4 + i, k * 4 + (i + 1) % 4, k * 4 + 4 + (i + 1) % 4, k * 4 + 4 + i) for k in range(len(line) - 1) for i in range(4)]
    m = bpy.data.meshes.new('frame'); m.from_pydata(v, [], f); add(m, 'frame', metal)
    if fine:
        for along, across, y in ((w, h, 1), (h, w, 0)):
            n = int((along + .4) / .42)
            for s in (-1, 1):
                for k in range(n):
                    p = (k + .5) / n * (along + .4) - (along + .4) / 2; q = s * (across / 2 + .21); m = bpy.data.meshes.new('bead'); import bmesh; b = bmesh.new(); bmesh.ops.create_icosphere(b, subdivisions=1, radius=.15); bmesh.ops.translate(b, verts=b.verts, vec=B(.64, q if y else p, p if y else q)); b.to_mesh(m); b.free(); add(m, 'bead', metal)
    for sy in (-1, 1):   # a carved shell in each corner: ribs that spread from it, the outside ones longest
        for sz in (-1, 1):
            y0, z0 = (h / 2 + 1.72) * sy, (w / 2 + 1.72) * sz; import bmesh
            def egg(y, z, turn, long, wide, high, x=1.12):
                m = bpy.data.meshes.new('rib'); q = bmesh.new(); bmesh.ops.create_uvsphere(q, u_segments=14 if fine else 6, v_segments=9 if fine else 4, radius=1)
                for v in q.verts: along, side, up = v.co.z, v.co.x, v.co.y; side *= .72 + .28 * along; c, d = math.cos(turn), math.sin(turn); p, r = along * long, side * wide; v.co = B(x + up * high, y - sy * (p * c - r * d), z - sz * (p * d + r * c))
                q.to_mesh(m); q.free(); add(m, 'rib', GILT)
            for k in range(7): t = math.pi / 2 * k / 6; long = (1.5, 1.18, .95, .86, .95, 1.18, 1.5)[k]; egg(y0 - sy * long * .95 * math.cos(t), z0 - sz * long * .95 * math.sin(t), t, long, .2, .3 - .02 * abs(k - 3))
            egg(y0 - sy * .18, z0 - sz * .18, math.pi / 4, .34, .34, .3, 1.24)
    block('plate', BRASS, (1.05, 1.32), (-h / 2 - 1.62, -h / 2 - .42), (-3.9, 3.9), fine, .04)

def clock(fine):
    # a dial 8.4 across (the game puts it in at x 1.0), a round of mahogany, brass, and hands at 4:47, that cover none of the numbers
    turned('case', WOOD, (0, 0, 0), (1, 0, 0), [(4.25, .9), (4.35, 1.3), (4.6, 1.42), (4.8, 1.3), (5, 1.32), (5.35, 1.75), (5.7, 1.8), (5.95, 1.55), (6.05, 1.2), (6.3, 1.05), (6.4, .8), (6.4, 0)], fine, .06)
    turned('rim', BRASS, (0, 0, 0), (1, 0, 0), [(4.12, 1), (4.12, 1.5), (4.2, 1.62), (4.4, 1.62), (4.5, 1.45), (4.5, 1.2)], fine, .04)
    turned('pin', BRASS, (0, 0, 0), (1, 0, 0), [(.26, 1), (.26, 1.26), (.18, 1.34), (0, 1.36)], fine, .02)
    def hand(turn, long, wide, x):
        shape = [(-.9, wide * .5), (-.5, wide * .9), (0, wide), (long * .62, wide * .6), (long * .7, wide * 1.7), (long * .8, wide * .7), (long, .02)]; pts = [(a, b) for a, b in shape] + [(a, -b) for a, b in reversed(shape)]; c, s = math.cos(turn), math.sin(turn); m = bpy.data.meshes.new('hand'); n = len(pts); at = lambda a, b, x: B(x, a * c - b * s, -(a * s + b * c))
        m.from_pydata([at(a, b, x) for a, b in pts] + [at(a, b, x + .05) for a, b in pts], [], [tuple(range(n))[::-1], tuple(range(n, 2 * n))] + [(i, (i + 1) % n, (i + 1) % n + n, i + n) for i in range(n)]); add(m, 'hand', BLACK)
    hand(math.tau * (4 + 47.5 / 60) / 12, 2.3, .15, 1.1); hand(math.tau * 47.5 / 60, 3.5, .1, 1.2)

def telly(fine):
    # 30 wide, leaning down a bit off its bracket. The game puts the match in it: at x 4.86, 29.2 by 16.4, leaning the same
    n0 = len(parts); block('panel', BLACK, (.15, .8), (-8.62, 8.5), (-14.9, 14.9), fine, .12); block('back', BLACK, (-.75, .2), (-6.5, 3), (-9, 9), fine, .3)
    for y0, y1, z0, z1 in ((8.2, 8.52, -14.92, 14.92), (-8.72, -8.2, -14.92, 14.92), (-8.6, 8.4, -14.92, -14.6), (-8.6, 8.4, 14.6, 14.92)): block('edge', BLACK, (.5, .98), (y0, y1), (z0, z1), fine, .05)
    block('stripe', BLACK, (.9, 1.02), (-8.64, -8.5), (-14.6, 14.6), fine, .02); block('led', LED, (.97, 1.03), (-8.5, -8.4), (-12.9, -12.7), fine, 0)
    lean = Matrix.Translation(B(4, 0, 0)) @ Matrix.Rotation(-.14, 4, B(0, 0, 1))   # the top of it out, as the game leans the match
    bpy.context.view_layer.update()
    for o, _ in parts[n0:]: o.matrix_world = lean @ o.matrix_world
    block('wall', BLACK, (0, .35), (-2.6, 2.6), (-2.6, 2.6), fine, .08); pipe('arm', BLACK, [((.3, 0, -.9), (.1, 0, -.9), (1, 0, -.9), .32), ((3.5, 0, .5), (2.5, 0, .5), (3.8, 0, .5), .32)], fine); pipe('arm', BLACK, [((.3, -.9, .9), (.1, -.9, .9), (1, -.9, .9), .22), ((3.5, -.9, -.5), (2.5, -.9, -.5), (3.8, -.9, -.5), .22)], fine)

GLOBE = [(1.45, 0), (1.5, -.35), (2.5, -.85), (3.6, -1.7), (4.25, -2.8), (4.4, -3.9), (4.05, -5.1), (3.2, -6.15), (2.1, -6.8), (1.1, -7.05), (0, -7.1)]
def eased(l, n):   # through all of them, without corners
    o = []
    for i in range(len(l) - 1):
        p = [Vector(l[max(0, min(len(l) - 1, j))]) for j in range(i - 1, i + 3)]
        for k in range(n): t = k / n; q = .5 * (2 * p[1] + (p[2] - p[0]) * t + (2 * p[0] - 5 * p[1] + 4 * p[2] - p[3]) * t * t + (3 * p[1] - p[0] - 3 * p[2] + p[3]) * t ** 3); o.append((max(0, q[0]), q[1]))
    return o + [l[-1]]
def lamp(fine):
    turned('rose', BRASS, (0, 0, 0), (0, 1, 0), [(0, -1.5), (.42, -1.5), (.55, -1.25), (.8, -1), (1.7, -.72), (2.35, -.5), (2.5, -.25), (2.5, 0)], fine, .07); turned('rod', BRASS, (0, 0, 0), (0, 1, 0), [(.2, -13.2), (.2, -1.3)], fine, 0)
    turned('knop', BRASS, (0, -7, 0), (0, 1, 0), [(.2, -.75), (.42, -.45), (.62, 0), (.42, .45), (.2, .75)], fine, .08)
    turned('gallery', BRASS, (0, -15, 0), (0, 1, 0), [(1.75, -.55), (1.85, -.35), (1.72, .15), (1.6, .3), (1.05, .75), (.7, 1.3), (.5, 1.55), (.5, 1.8), (.2, 1.95)], fine, .06)
    turned('globe', OPAL, (0, -15, 0), (0, 1, 0), eased(GLOBE, 4) if fine else GLOBE, fine, .02); turned('finial', BRASS, (0, -22.1, 0), (0, 1, 0), [(0, -.75), (.16, -.68), (.24, -.45), (.14, -.25), (.42, -.1), (.5, .06), (0, .1)], fine, .03)
    if fine:
        for k in range(3): a = k * math.tau / 3; turned('screw', BRASS, (1.8 * math.cos(a), -15.1, 1.8 * math.sin(a)), (math.cos(a), 0, math.sin(a)), [(.08, -.1), (.08, .25), (.2, .27), (.2, .42), (0, .45)], fine, .02)

SHADE = [(0, .05), (1, .08), (1.05, .3), (1.75, .75), (2.25, 1.45), (2.35, 2.2), (2.1, 3), (1.75, 3.45), (1.6, 3.9), (1.72, 4.15)]
def sconce(fine):
    turned('back', BRASS, (0, 0, 0), (1, 0, 0), [(1.65, 0), (1.65, .18), (1.45, .34), (1.1, .42), (.95, .62), (.6, .74), (.45, 1), (0, 1.1)], fine, .05)
    pipe('arm', BRASS, [((.8, 0, 0), (.3, .1, 0), (1.8, -.4, 0), .24), ((2.7, -1.2, 0), (2, -1.3, 0), (3.6, -1.1, 0), .22), ((3.9, .3, 0), (3.9, -.5, 0), (3.9, .7, 0), .2)], fine)
    turned('cup', BRASS, (3.9, 0, 0), (0, 1, 0), [(.2, .1), (.5, .3), (.62, .5), (1.05, .78), (1.2, 1), (1.15, 1.25)], fine, .05)
    turned('shade', OPAL, (3.9, 1, 0), (0, 1, 0), (eased(SHADE, 3) if fine else SHADE) + [(1.6, 4.12), (1.5, 3.9), (1.62, 3.4), (0, 3.3)], fine, .02)

things = [lambda f: frame(10.8, 15.5, f), lambda f: frame(11.6, 15.5, f), lambda f: frame(17.4, 13, f, WOOD), lambda f: frame(13.4, 10, f, WOOD), clock, telly, lamp, sconce]; names = ['castle', 'arch', 'gap', 'harbour', 'clock', 'telly', 'lamp', 'sconce']
body = taps[taps.index('def write(fine):'):taps.index('far = write(False)')].replace("font(fine); bpy", "make(fine); bpy").replace("print('taps',", "print(name, "); out = b''; exec(body)
for make, name in zip(things, names): out += write(True) + write(False)
at = os.path.join(os.path.dirname(here), 'data', 'pub-walls.gz'); open(at, 'wb').write(gzip.compress(out, 9, mtime=0)); print('written', os.path.getsize(at), 'bytes')

if '--' in sys.argv:   # a look at them
    kept = []; C = bpy.context.collection
    for k, make in enumerate(things):
        parts.clear(); make(True); x = [(-2, 9), (15, 9), (35, 9), (57, 9), (75, 9), (24, -12), (47, 6), (62, -10)][k]; hold = bpy.data.objects.new('hold', None); C.objects.link(hold); bpy.context.view_layer.update()
        for o, m in parts: o.parent = hold
        hold.location = B(0, x[1], -x[0]); kept += parts
        kept = list(kept)
    for i, (c, metal, glow) in enumerate([((.62, .4, .12, 1), 1, 0), ((.09, .03, .012, 1), 0, 0), ((.75, .5, .18, 1), 1, 0), ((.01, .01, .012, 1), 0, 0), ((1, .85, .65, 1), 0, 1.6), ((1, .05, .02, 1), 0, 4)]):
        mat = bpy.data.materials.new('m'); mat.use_nodes = True; n = next(n for n in mat.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'); n.inputs['Base Color'].default_value = c; n.inputs['Metallic'].default_value = metal; n.inputs['Roughness'].default_value = .28; n.inputs['Emission Color'].default_value = c; n.inputs['Emission Strength'].default_value = glow
        for o, m in kept:
            if m == i: o.data.materials.append(mat); (o.data.shade_smooth() if o.type == 'MESH' and i not in (WOOD, GILT, BLACK) else None)
    w = bpy.data.worlds.new('w'); sc = bpy.context.scene; sc.world = w; w.use_nodes = True; next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND').inputs[0].default_value = (.4, .38, .35, 1); l = bpy.data.lights.new('l', 'SUN'); l.energy = 3; o = bpy.data.objects.new('l', l); o.rotation_euler = (B(0, 0, 0) - B(30, 35, 25)).to_track_quat('-Z', 'Y').to_euler(); C.objects.link(o)
    cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); cam.location = B(120, 6, -38); cam.rotation_euler = (B(0, 0, -38) - cam.location).to_track_quat('-Z', 'Y').to_euler(); cam.data.lens = 46; cam.data.clip_end = 900; C.objects.link(cam); sc.camera = cam; sc.render.engine = 'CYCLES'; sc.cycles.samples = 16; sc.render.resolution_x, sc.render.resolution_y = 1700, 800; sc.render.filepath = sys.argv[sys.argv.index('--') + 1]; bpy.ops.render.render(write_still=True)
