# The taps on the bar of The Wee Cannon (four badges on one chrome foot, as pubs have them; spouts to whoever's pouring), made in Blender and written to data/pub-taps.gz for src/RoomBar.cs to read.
#   blender --background --factory-startup --python tools/pub-taps.py [-- picture.png]
# In the game's own units, 15 to the metre: x to the customers, y up, z along the bar (Blender's up is z: x, -z, y there).
# Written twice: as it is, and with far fewer corners for across the room. In each, one after another: chrome, black, white, wool, copper, steel.
import bpy, gzip, math, os, struct, sys
from mathutils import Vector, Matrix

bpy.ops.wm.read_factory_settings(use_empty=True)
B = lambda x, y, z: Vector((x, -z, y))
parts = []   # (thing, what it is made of)

def add(data, name, metal):
    o = bpy.data.objects.new(name, data); bpy.context.collection.objects.link(o); parts.append((o, metal)); return o

def turned(name, metal, at, axis, line, fine, rounds=.05):
    """(how far out, how far along) spun round an axis, its corners rounded"""
    m = bpy.data.meshes.new(name); m.from_pydata([(r, 0, h) for r, h in line], [(i, i + 1) for i in range(len(line) - 1)], []); o = add(m, name, metal)
    b = o.modifiers.new('round', 'BEVEL'); b.affect = 'VERTICES'; b.width = rounds; b.segments = (3 if max(r for r, h in line) > .45 else 2) if fine else 1; b.limit_method = 'NONE'
    s = o.modifiers.new('spin', 'SCREW'); big = max(r for r, h in line) > .45; s.steps = s.render_steps = ((40 if big else 22) if fine else (14 if big else 7)); s.use_merge_vertices = True; s.merge_threshold = 1e-4; s.use_normal_calculate = True
    o.matrix_world = Matrix.Translation(B(*at)) @ Vector((0, 0, 1)).rotation_difference(B(*axis)).to_matrix().to_4x4(); return o

def oval(name, metal, line, fine, power=2.4):
    """(height, half along the bar, half across it, how far to the customers) one above another, skinned"""
    n = 48 if fine else 14; v = []; f = []
    for h, a, b, x in line:
        for i in range(n):
            q = i * math.tau / n; c, d = math.cos(q), math.sin(q); v.append(B(x + b * math.copysign(abs(d) ** (2 / power), d), h, a * math.copysign(abs(c) ** (2 / power), c)))
    for k in range(len(line) - 1):
        for i in range(n): j = (i + 1) % n; f.append((k * n + i, k * n + j, (k + 1) * n + j, (k + 1) * n + i))
    f.append(tuple(range((len(line) - 1) * n, len(line) * n))); m = bpy.data.meshes.new(name); m.from_pydata(v, [], f); return add(m, name, metal)

def block(name, metal, x, y, z, fine, r=.05, top=1):
    """a box from x[0] to x[1] and so on, its edges rounded; top: how much wider along the bar it is up there"""
    m = bpy.data.meshes.new(name); mid = (z[0] + z[1]) / 2; m.from_pydata([B(p, q, mid + (w - mid) * (top if q == y[1] else 1)) for p in x for q in y for w in z], [], [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]); o = add(m, name, metal)
    if r: b = o.modifiers.new('round', 'BEVEL'); b.width = r; b.segments = 4 if fine else 1
    return o

def blobs(name, metal, balls, fine):
    """lumps that run into one another"""
    d = bpy.data.metaballs.new(name); d.resolution = d.render_resolution = .055 if fine else .14; d.threshold = .3
    for (x, y, z), r in balls: e = d.elements.new(); e.co = B(x, y, z); e.radius = r * 1.5
    return add(d, name, metal)

def pipe(name, metal, points, fine):
    c = bpy.data.curves.new(name, 'CURVE'); c.dimensions = '3D'; c.bevel_depth = 1; c.bevel_resolution = 7 if fine else 1; c.resolution_u = 10 if fine else 3; s = c.splines.new('BEZIER'); s.bezier_points.add(len(points) - 1)
    for p, (at, a, b, r) in zip(s.bezier_points, points): p.co, p.handle_left, p.handle_right, p.radius = B(*at), B(*a), B(*b), r
    return add(c, name, metal)

CHROME, BLACK, WHITE, WOOL, COPPER, STEEL = range(6); MID = 4.2; EACH = 2.1   # how high the middles of the badges are, and how far apart

def font(fine):
    # the foot: an oval plinth and an oval column, leaning in to the bar across the top
    oval('foot', CHROME, [(0, 1.3, .86, 0), (.06, 1.36, .92, 0), (.42, 1.34, .9, 0), (.52, 1.27, .84, 0), (.56, 1.12, .72, 0), (.62, 1.02, .66, 0), (.8, .97, .62, 0), (2.4, .82, .53, 0), (3.5, .78, .5, 0), (4.1, .8, .5, 0)], fine)
    turned('across', CHROME, (0, MID, 0), (0, 0, 1), [(0, -3.5), (.46, -3.5), (.52, -3.4), (.52, 3.4), (.46, 3.5), (0, 3.5)], fine)
    # the tray the spouts drip in, on the side of whoever's pouring
    block('tray', STEEL, (-3, -1.05), (0, .2), (-4.1, 4.1), fine, .05)
    for i in range(34 if fine else 0): z = -3.85 + i * 7.7 / 33; block('slat', STEEL, (-2.85, -1.2), (.2, .25), (z - .06, z + .06), fine, 0)
    for i in range(4):
        z = (1.5 - i) * EACH   # (from the left, as the customers see it)
        # the drum with the badge on the end of it (the badge is printed: the game puts it in at x .84, .74 out)
        turned('drum', CHROME, (0, MID, z), (1, 0, 0), [(0, -.62), (.6, -.62), (.78, -.5), (.84, -.3), (.84, .62), (.88, .68), (.88, .86), (.84, .92), (.77, .92), (.74, .84), (0, .84)], fine, .035)
        # behind: the tap, and down to the glass
        turned('shank', CHROME, (0, MID, z), (-1, 0, 0), [(.34, .55), (.34, .78), (.26, .82), (.26, 1), (.31, 1.03), (.31, 1.42), (.26, 1.5), (0, 1.5)], fine, .025)
        pipe('spout', CHROME, [((-1.22, MID, z), (-1.2, MID + .1, z), (-1.27, MID - .3, z), .2), ((-1.62, 3.3, z), (-1.5, 3.7, z), (-1.68, 3.1, z), .17), ((-1.75, 2.72, z), (-1.74, 2.9, z), (-1.76, 2.6, z), .13)], fine)
        turned('nozzle', CHROME, (-1.75, 2.72, z), (-.06, -1, 0), [(.13, -.08), (.17, -.04), (.17, .1), (.14, .12), (.1, .12), (.09, -.06), (0, -.06)], fine, .015)
        # the stalk of the handle, out of the top of the drum
        turned('stalk', CHROME, (.1, MID, z), (0, 1, 0), [(.3, .78), (.3, .94), (.2, 1.02), (.13, 1.06), (.13, 1.3), (.2, 1.32), (.22, 1.42), (.16, 1.5), (0, 1.5)], fine, .025); y = MID + 1.4
        if i == 0:   # black, and wider to the top
            block('black', BLACK, (-.1, .3), (y, y + 2.9), (z - .22, z + .22), fine, .06, 1.25); block('cap', CHROME, (-.13, .33), (y + 2.86, y + 3.02), (z - .3, z + .3), fine, .05); block('cuff', CHROME, (-.13, .33), (y - .02, y + .16), (z - .25, z + .25), fine, .04)
        elif i == 1:   # white, cut off on a slant
            o = turned('white', WHITE, (.1, 0, z), (0, 1, 0), [(0, y), (.3, y), (.31, y + .06), (.31, y + 3.2), (0, y + 3.2)], fine, .03); bpy.context.view_layer.update(); m = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); m.transform(o.matrix_world); import bmesh; b = bmesh.new(); b.from_mesh(m)
            r = bmesh.ops.bisect_plane(b, geom=b.verts[:] + b.edges[:] + b.faces[:], plane_co=B(.1, y + 2.65, z), plane_no=B(.35, 1, .55).normalized(), clear_outer=True); bmesh.ops.edgeloop_fill(b, edges=[e for e in r['geom_cut'] if isinstance(e, bmesh.types.BMEdge)]); b.to_mesh(m); b.free(); parts[-1:] = []; bpy.data.objects.remove(o); add(m, 'white', WHITE)
        elif i == 2:   # a sheep, sitting up on a post
            turned('post', COPPER, (.1, 0, z), (0, 1, 0), [(.18, y), (.27, y + .08), (.27, y + .2), (.16, y + .32), (.19, y + .8), (.3, y + .95), (.34, y + 1.02), (0, y + 1.06)], fine)
            import random; q = random.Random(4); wool = [((.1, y + 1.62, z), .5)]
            for k in range(46): t = 1 - 2 * (k + .5) / 46; a = k * 2.39996; c = math.sqrt(1 - t * t); wool.append(((.1 + .4 * c * math.cos(a), y + 1.62 + .56 * t, z + .42 * c * math.sin(a)), .15 + .04 * q.random()))
            for k in range(9): a = k * 2.39996; c = .16 * math.sqrt(k / 9); wool.append(((.2 + c * math.cos(a), y + 2.52 + .05 * q.random(), z + 1.2 * c * math.sin(a)), .13))
            blobs('wool', WOOL, wool, fine); face = [((.3, y + 2.3, z), .24), ((.44, y + 2.17, z), .19), ((.54, y + 2.06, z), .15)]
            for s in (-1, 1): face += [((.22, y + 2.36, z + s * .24), .1), ((.22, y + 2.33, z + s * .35), .09), ((.23, y + 2.28, z + s * .44), .06), ((.42, y + 1.12, z + s * .17), .13), ((.52, y + 1.1, z + s * .18), .1)]
            blobs('face', BLACK, face, fine)
            for s in (-1, 1): turned('eye', WHITE, (.42, y + 2.36, z + s * .11), (1, .15, s * .5), [(0, -.02), (.06, 0), (.055, .04), (0, .06)], fine, .012); turned('pupil', BLACK, (.47, y + 2.37, z + s * .137), (1, .15, s * .5), [(.03, -.02), (.028, .015), (0, .022)], fine, .004)
        else:   # a flat steel one with a copper boss
            block('paddle', STEEL, (0, .2), (y, y + 3), (z - .15, z + .15), fine, .05, 1.7); turned('boss', COPPER, (.12, y + .5, z), (1, 0, 0), [(0, -.16), (.36, -.16), (.38, -.12), (.38, .12), (.34, .18), (.3, .16), (.28, .13), (.12, .13), (.08, .18), (0, .18)], fine, .02)

def write(fine):
    global parts
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    parts = []; font(fine); bpy.context.view_layer.update(); deps = bpy.context.evaluated_depsgraph_get(); out = b''; tris = [0] * 6
    for metal in range(6):
        seen, verts, index = {}, [], []
        for o, k in parts:
            if k != metal: continue
            m = bpy.data.meshes.new_from_object(o.evaluated_get(deps)); m.transform(o.matrix_world)
            import bmesh
            b = bmesh.new(); b.from_mesh(m); bmesh.ops.remove_doubles(b, verts=b.verts, dist=1e-4); bmesh.ops.dissolve_degenerate(b, edges=b.edges, dist=1e-5); bmesh.ops.recalc_face_normals(b, faces=b.faces); b.to_mesh(m); b.free()
            m.shade_smooth(); m.set_sharp_from_angle(angle=math.radians(50 if fine else 65)); m.calc_loop_triangles(); normals = m.corner_normals
            for t in m.loop_triangles:
                side = max(range(3), key=lambda i: abs(t.normal[i]))
                for l in t.loops:
                    p = m.vertices[m.loops[l].vertex_index].co; n = normals[l].vector; uv = (p.y, p.z) if side == 0 else (p.x, p.z) if side == 1 else (p.x, p.y)
                    v = tuple(round(f, 4) for f in (p.x, p.z, -p.y, n.x, n.z, -n.y, *uv))
                    if v not in seen: seen[v] = len(verts); verts.append(v)
                    index.append(seen[v])
        out += struct.pack('<ii', len(verts), len(index)) + b''.join(struct.pack('<8f', *v) for v in verts) + struct.pack(f'<{len(index)}i', *index); tris[metal] = len(index) // 3
    print('taps', 'near' if fine else 'far', 'triangles', sum(tris), tris); return out

far = write(False); near = write(True); at = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'data', 'pub-taps.gz')
with open(at, 'wb') as f: f.write(gzip.compress(near + far, 9, mtime=0))
print('written', os.path.getsize(at), 'bytes')

if '--' in sys.argv:   # a look at it
    for k, (c, shiny) in enumerate([((.75, .77, .8, 1), 1), ((.01, .01, .012, 1), 0), ((.8, .78, .72, 1), 0), ((.75, .7, .6, 1), 0), ((.7, .32, .16, 1), 1), ((.5, .5, .5, 1), 1)]):
        mat = bpy.data.materials.new('m'); mat.use_nodes = True; n = next(n for n in mat.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'); n.inputs['Base Color'].default_value = c; n.inputs['Metallic'].default_value = shiny; n.inputs['Roughness'].default_value = .15 if shiny else .5
        for o, m in parts:
            if m == k:
                o.data.materials.append(mat)
                if o.type == 'MESH': o.data.shade_smooth()
    w = bpy.data.worlds.new('w'); bpy.context.scene.world = w; w.use_nodes = True; next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND').inputs[0].default_value = (.35, .33, .3, 1)
    for p, e, s in ((B(8, 16, 6), 1500, 3), (B(10, 9, -10), 700, 5)): l = bpy.data.lights.new('l', 'AREA'); l.energy = e; l.size = s; o = bpy.data.objects.new('l', l); o.location = p; o.rotation_euler = (B(0, 6, 0) - p).to_track_quat('-Z', 'Y').to_euler(); bpy.context.collection.objects.link(o)
    cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); cam.location = B(17, 7.5, 7); cam.rotation_euler = (B(0, 4.4, 0) - cam.location).to_track_quat('-Z', 'Y').to_euler(); bpy.context.collection.objects.link(cam); sc = bpy.context.scene; sc.camera = cam
    sc.render.engine = 'CYCLES'; sc.cycles.samples = 24; sc.render.resolution_x, sc.render.resolution_y = 1100, 700; sc.render.filepath = sys.argv[sys.argv.index('--') + 1]; bpy.ops.render.render(write_still=True)
