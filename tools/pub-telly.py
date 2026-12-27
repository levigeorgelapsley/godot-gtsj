# The match on the tellies of The Wee Cannon, Donegal (gold and green) against Derry (white and red): a few seconds of it, that go round and round. Blender draws them, ffmpeg puts them on one sheet (textures/pub_telly.jpg: 8 across, 8 down, 12 of them a second).
#   blender --background --factory-startup --python tools/pub-telly.py -- FOLDER-FOR-THE-FRAMES
import bpy, math, os, random, subprocess, sys
from mathutils import Vector
D = sys.argv[sys.argv.index("--") + 1]; N = 64; os.makedirs(D, exist_ok=True); bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; R = random.Random(5); C = bpy.context.collection
def stuff(name, c, rough=.8, glow=0):
    m = bpy.data.materials.new(name); m.use_nodes = True; b = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'); b.inputs['Base Color'].default_value = (*c, 1); b.inputs['Roughness'].default_value = rough
    if glow: b.inputs['Emission Color'].default_value = (*c, 1); b.inputs['Emission Strength'].default_value = glow
    return m
def thing(data, mat, name='o'): o = bpy.data.objects.new(name, data); C.objects.link(o); (data.materials.append(mat) if mat else None); return o
def box(a, b, mat):
    m = bpy.data.meshes.new('b'); v = [(x, y, z) for x in (a[0], b[0]) for y in (a[1], b[1]) for z in (a[2], b[2])]; m.from_pydata(v, [], [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]); return thing(m, mat)
# the field: mown in stripes, with noise in it
g = stuff('grass', (.05, .16, .03), .95); t = g.node_tree; b = next(n for n in t.nodes if n.type == 'BSDF_PRINCIPLED'); co = t.nodes.new('ShaderNodeNewGeometry'); wave = t.nodes.new('ShaderNodeTexWave'); wave.inputs['Scale'].default_value = .057; no = t.nodes.new('ShaderNodeTexNoise'); no.inputs['Scale'].default_value = 1.6; no.inputs['Detail'].default_value = 9; r = t.nodes.new('ShaderNodeValToRGB'); r.color_ramp.interpolation = 'EASE'; r.color_ramp.elements[0].position = .47; r.color_ramp.elements[1].position = .53; r.color_ramp.elements[0].color = (.05, .17, .025, 1); r.color_ramp.elements[1].color = (.085, .25, .04, 1); mix = t.nodes.new('ShaderNodeMix'); mix.data_type = 'RGBA'; mix.blend_type = 'MULTIPLY'; mix.inputs[0].default_value = .55
t.links.new(co.outputs['Position'], wave.inputs['Vector']); t.links.new(co.outputs['Position'], no.inputs['Vector']); t.links.new(wave.outputs['Color'], r.inputs[0]); t.links.new(r.outputs[0], mix.inputs[6]); t.links.new(no.outputs['Fac'], mix.inputs[7]); t.links.new(mix.outputs[2], b.inputs['Base Color']); box((-80, -45, -1), (80, 45, 0), g)
white = stuff('white', (.8, .82, .8))
def mark(x0, y0, x1, y1): box((min(x0, x1) - .06, min(y0, y1) - .06, 0), (max(x0, x1) + .06, max(y0, y1) + .06, .012), white)
for y in (-34, 34): mark(-52, y, 52, y)
for x in (-52, -39, -32, -7, 7, 32, 39, 52): mark(x, -34, x, 34)
for s in (-1, 1):   # the goals: high posts, a bar across, and a net under it
    mark(s * 47.5, -7, s * 47.5, 7); mark(s * 47.5, -7, s * 52, -7); mark(s * 47.5, 7, s * 52, 7); mark(s * 39, -9.5, s * 39, 9.5); mark(s * 39, -9.5, s * 52, -9.5); mark(s * 39, 9.5, s * 52, 9.5)
    for y in (-3.25, 3.25): box((s * 52 - .09, y - .09, 0), (s * 52 + .09, y + .09, 9), white)
    box((s * 52 - .08, -3.3, 2.42), (s * 52 + .08, 3.3, 2.58), white)
    for k in range(14): y = -3.25 + k * .5; box((s * 52, y - .015, 0), (s * 53.6, y + .015, 2.4), white) if k in (0, 13) else box((s * 53.6 - .015, y - .015, 0), (s * 53.6 + .015, y + .015, 2.2), white)
    for k in range(6): box((s * 53.6 - .015, -3.25, k * .42), (s * 53.6 + .015, 3.25, k * .42 + .03), white)
# boards along the far side, and people behind
for k in range(14): c = [(.7, .04, .05), (.02, .1, .5), (.85, .85, .85), (.9, .6, .02), (.02, .3, .12)][k % 5]; box((-56 + k * 8, 37, 0), (-56 + k * 8 + 7.9, 37.15, .95), stuff('board', c, .4, .5))
head = bpy.data.meshes.new('head'); import bmesh; q = bmesh.new(); bmesh.ops.create_icosphere(q, subdivisions=1, radius=.13); q.to_mesh(head); q.free(); coats = [stuff('coat', (R.random() ** 2 * .5, R.random() ** 2 * .4, R.random() ** 2 * .5)) for _ in range(9)] + [stuff('scarf', (.6, .03, .04))] * 3; skin = [stuff('skin', c, .6) for c in ((.55, .32, .22), (.4, .22, .14), (.2, .1, .06), (.62, .4, .3))]
bodies = []
for c in coats: m = bpy.data.meshes.new('body'); q = bmesh.new(); bmesh.ops.create_cone(q, segments=8, radius1=.27, radius2=.17, depth=.75, cap_ends=True); q.to_mesh(m); q.free(); m.materials.append(c); bodies.append(m)
heads = []
for c in skin: m = head.copy(); m.materials.append(c); heads.append(m)
for row in range(17):
    box((-62, 40 + row * .85, 0), (62, 40.85 + row * .85, 1.1 + row * .48), stuff('step', (.12, .12, .13)))
    for k in range(200):
        if R.random() < .1: continue
        x = -60 + k * .6 + R.random() * .15; y = 40.4 + row * .85; z = 1.1 + row * .48; b = bpy.data.objects.new('b', R.choice(bodies)); b.location = (x, y, z + .45); C.objects.link(b); h = bpy.data.objects.new('h', R.choice(heads)); h.location = (x, y, z + .95); C.objects.link(h)
# two teams of eleven, that run in rounds and come back to where they were
def limb(a, b, r, mat, up):
    c = bpy.data.curves.new('l', 'CURVE'); c.dimensions = '3D'; c.bevel_depth = r; c.bevel_resolution = 2; c.use_fill_caps = True; s = c.splines.new('POLY'); s.points.add(1); s.points[0].co = (*a, 1); s.points[1].co = (*b, 1); o = thing(c, mat); o.parent = up; return o
kits = [(stuff('gold', (.85, .55, .015)), stuff('green', (.01, .2, .045))), (stuff('w', (.82, .82, .8)), stuff('red', (.62, .015, .03)))]; hair = [stuff('hair', c) for c in ((.03, .02, .01), (.2, .09, .03), (.35, .22, .08))]; boot = stuff('boot', (.02, .02, .02)); spots = [(-30, 0), (-22, -16), (-22, -5), (-22, 6), (-22, 17), (-9, -13), (-9, 0), (-9, 13), (3, -15), (4, 2), (3, 15)]
for team in (0, 1):
    for k, (x, y) in enumerate(spots):
        sx = 1 if team == 0 else -1; px, py = x * sx * .85 + 28 + R.uniform(-3, 3), y + R.uniform(-3, 3); shirt, shorts = kits[team]; sk = R.choice(skin); e = bpy.data.objects.new('man', None); C.objects.link(e); rx, ry, ph = R.uniform(1.2, 2.6), R.uniform(.8, 2), R.random() * 6.28; way = R.choice((-1, 1))
        limb((0, 0, 1), (0, 0, 1.42), .17, shirt, e); limb((0, 0, .84), (0, 0, 1), .165, shorts, e); limb((0, 0, 1.44), (0, 0, 1.55), .06, sk, e); h = thing(heads[skin.index(sk)], None); h.parent = e; h.location = (.02, 0, 1.68); h2 = head.copy(); h2.materials.clear(); h2.materials.append(R.choice(hair)); hh = thing(h2, None); hh.parent = e; hh.location = (-.03, 0, 1.72); hh.scale = (.98, 1.02, .85); legs = []
        for s in (-1, 1):
            hip = bpy.data.objects.new('hip', None); C.objects.link(hip); hip.parent = e; hip.location = (0, s * .1, .9); limb((0, 0, 0), (0, 0, -.28), .1, shorts, hip); limb((0, 0, -.26), (0, 0, -.44), .07, sk, hip); knee = bpy.data.objects.new('knee', None); C.objects.link(knee); knee.parent = hip; knee.location = (0, 0, -.44); limb((0, 0, 0), (0, 0, -.38), .062, shirt, knee); limb((-.05, 0, -.41), (.17, 0, -.41), .05, boot, knee)
            sh = bpy.data.objects.new('sh', None); C.objects.link(sh); sh.parent = e; sh.location = (0, s * .22, 1.4); limb((0, 0, 0), (0, s * .03, -.26), .065, shirt, sh); limb((0, s * .03, -.26), (.2, 0, -.42), .042, sk, sh); legs.append((s, hip, knee, sh))
        for f in range(N + 1):
            a = f * math.tau / N * way + ph; e.location = (px + rx * math.cos(a), py + ry * math.sin(a), 0); e.rotation_euler = (0, .1, math.atan2(ry * math.cos(a) * way, -rx * math.sin(a) * way)); e.keyframe_insert('location', frame=f)
            if f and abs(e.rotation_euler[2] - last) > math.pi: e.rotation_euler[2] += math.tau * round((last - e.rotation_euler[2]) / math.tau)
            last = e.rotation_euler[2]; e.keyframe_insert('rotation_euler', frame=f)
            for s, hip, knee, sh in legs: w = f * math.tau * 8 / N + ph + (0 if s > 0 else math.pi); hip.rotation_euler[1] = -.75 * math.sin(w); knee.rotation_euler[1] = .55 + .55 * math.cos(w); sh.rotation_euler[1] = .7 * math.sin(w); [o.keyframe_insert('rotation_euler', frame=f) for o in (hip, knee, sh)]
m = bpy.data.meshes.new('ball'); q = bmesh.new(); bmesh.ops.create_icosphere(q, subdivisions=3, radius=.16); q.to_mesh(m); q.free(); ball = thing(m, white)
for f in range(N + 1): a = f * math.tau / N; ball.location = (29 + 9 * math.sin(a), 1 + 6 * math.sin(2 * a), .16 + 1.6 * abs(math.sin(2 * a))); ball.keyframe_insert('location', frame=f)
# floodlights, and the man with the camera up in the stand
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; bg = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND'); bg.inputs[0].default_value = (.42, .5, .62, 1); bg.inputs[1].default_value = .55
for x, y, e in ((-60, -50, 2.2), (60, -50, 1.6), (0, 60, .9)): l = bpy.data.lights.new('s', 'SUN'); l.energy = e; l.angle = .03; o = thing(l, None) if False else bpy.data.objects.new('s', l); C.objects.link(o); o.rotation_euler = (Vector((0, 0, 0)) - Vector((x, y, 48))).to_track_quat('-Z', 'Y').to_euler()
cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); C.objects.link(cam); sc.camera = cam; cam.data.lens = 62; cam.location = (14, -62, 20)
for f in range(N + 1): a = f * math.tau / N; cam.rotation_euler = (Vector((31 + 3.2 * math.sin(a - .3), 4, 0)) - cam.location).to_track_quat('-Z', 'Y').to_euler(); cam.keyframe_insert('rotation_euler', frame=f)
for e in ('BLENDER_EEVEE', 'BLENDER_EEVEE_NEXT'):
    try: sc.render.engine = e; break
    except TypeError: pass
sc.eevee.taa_render_samples = 24; sc.render.use_motion_blur = True; sc.render.motion_blur_shutter = .4; sc.render.resolution_x, sc.render.resolution_y = 512, 288; sc.view_settings.look = 'AgX - Medium High Contrast' if 'AgX - Medium High Contrast' in [l.name for l in sc.view_settings.bl_rna.properties['look'].enum_items] else 'None'; sc.frame_start, sc.frame_end = 0, N - 1; sc.render.filepath = os.path.join(D, 'f_'); sc.render.image_settings.file_format = 'PNG'; bpy.ops.render.render(animation=True)
font = 'C\\:/Windows/Fonts/arialbd.ttf'; bug = f"drawbox=x=22:y=16:w=192:h=22:color=0x101418@0.88:t=fill,drawbox=x=22:y=16:w=5:h=22:color=0xe0a010:t=fill,drawtext=fontfile='{font}':text='DGL 1-14 DOI 0-15':x=33:y=20:fontsize=15:fontcolor=white,drawbox=x=214:y=16:w=42:h=22:color=0xe8e8e8:t=fill,drawtext=fontfile='{font}':text='LIVE':x=218:y=21:fontsize=13:fontcolor=0x101418"
subprocess.run(['ffmpeg', '-v', 'error', '-y', '-start_number', '0', '-i', os.path.join(D, 'f_%04d.png'), '-vf', bug + ',tile=8x8', '-frames:v', '1', '-q:v', '3', os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'textures', 'pub_telly.jpg')], check=True); print('telly done')
