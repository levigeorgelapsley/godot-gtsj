# What comes up when he's had too much (src/Gush.cs): thick liquid thrown out of a mouth in gulps, run in Blender, and the skin of it written down 60 times a second to data/boke.gz.
#   blender --background --factory-startup --python tools/boke.py -- FOLDER-TO-WORK-IN [how fine: 220]
# 10 of the game's units to one of Blender's here. x is the way he's facing, z up, his mouth at 0. There's no ground in it: it falls on through, and the game's own ground hides the rest
import bpy, bmesh, gzip, math, os, random, struct, sys, time
from mathutils import Vector
a = sys.argv[sys.argv.index('--') + 1:]; D = os.path.abspath(a[0]); FINE = int(a[1]) if len(a) > 1 else 220; os.makedirs(D, exist_ok=True); T0 = time.time()
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; R = random.Random(5)
FPS, POUR, N = 60, 27, 50   # .45 s of it coming, and then what's in the air comes down
SPEED, FALL = 7.4, 64.0     # as src/Boke.cs throws it and src/Gush.cs drops it
VK, GK = 1.0, 1.0           # (Blender's idea of each, against that: measured, see the last line it prints)
sc.render.fps = FPS; sc.frame_start = 1; sc.frame_end = N; sc.gravity = (0, 0, -FALL * GK); way = Vector((1, 0, -.28)).normalized()
bpy.ops.mesh.primitive_cube_add(size=1, location=(1.35, 0, -1.1)); box = bpy.context.object; box.scale = (3.1, 1.0, 2.6); bpy.ops.object.transform_apply(location=False); m = box.modifiers.new('f', 'FLUID'); m.fluid_type = 'DOMAIN'; d = m.domain_settings
d.domain_type = 'LIQUID'; d.resolution_max = FINE; d.use_adaptive_timesteps = True; d.timesteps_min = 1; d.timesteps_max = 6; d.cfl_condition = 3; d.cache_directory = os.path.join(D, 'cache%d' % FINE); d.cache_type = 'ALL'; d.cache_frame_start = 1; d.cache_frame_end = N
d.flip_ratio = .95; d.particle_radius = 1.2; d.particle_number = 2; d.particle_randomness = .3; d.use_mesh = True; d.mesh_scale = 2; d.mesh_particle_radius = 1.45; d.mesh_smoothen_pos = 1; d.mesh_smoothen_neg = 1; d.mesh_concave_upper = 3; d.mesh_concave_lower = .4
for side in ('front', 'back', 'left', 'right', 'top', 'bottom'): setattr(d, 'use_collision_border_' + side, False)
# seven places in his mouth it comes from, each with its own gulps and its own aim: the quick catches up on the slow, and that's what folds it into sheets and pulls it apart
for k, (y, z, r, v) in enumerate(((0, 0, .046, 1), (-.05, .006, .032, .9), (.05, .004, .034, 1.08), (-.02, -.03, .028, .78), (.028, .03, .026, 1.2), (-.065, -.012, .022, 1.12), (.06, -.02, .022, .84))):
    bpy.ops.mesh.primitive_ico_sphere_add(radius=r, subdivisions=3, location=(.09, y, z)); o = bpy.context.object; o.scale = (.9, 1.2, .8); f = o.modifiers.new('f', 'FLUID'); f.fluid_type = 'FLOW'; s = f.flow_settings; s.flow_type = 'LIQUID'; s.flow_behavior = 'INFLOW'; s.use_initial_velocity = True; s.subframes = 2; s.surface_distance = 0
    ay = az = 0
    for t in range(1, POUR + 2):
        # (his aim wanders, quickly, and further at the start and the end of it)
        wild = 1.5 if t < 6 or t > POUR - 7 else 1; ay = ay * .55 + R.uniform(-.14, .14) * wild; az = az * .55 + R.uniform(-.11, .11) * wild; q = t / FPS; g = 1 + .20 * math.sin(q * 31 + k * .5) + .13 * math.sin(q * 63 + k * 1.7) + R.uniform(-.07, .07); w = way + Vector((0, ay + y * 1.5, az + z)); s.velocity_coord = w * SPEED * VK * v * g; s.keyframe_insert('velocity_coord', frame=t)
        s.use_inflow = t < POUR - (0, 2, 5, 1, 8, 4, 3)[k] and (k == 0 and t not in (15, 16) or k > 0 and math.sin(t * .95 + k * 2.1) > -.45); s.keyframe_insert('use_inflow', frame=t)
bpy.context.view_layer.objects.active = box; bpy.ops.object.select_all(action='DESELECT'); box.select_set(True); bpy.ops.fluid.bake_all(); print('baked in %.0f s' % (time.time() - T0), flush=True)

out = []; MOST = 10000; tips = []
for fr in range(1, N + 1):
    sc.frame_set(fr); e = box.evaluated_get(bpy.context.evaluated_depsgraph_get()); me = e.to_mesh(); b = bmesh.new(); b.from_mesh(me); e.to_mesh_clear(); bmesh.ops.triangulate(b, faces=b.faces)
    if len(b.verts) == 8: b.clear()   # (the box itself: there's none yet)
    if len(b.verts) > MOST:
        k = bpy.data.meshes.new('k'); b.to_mesh(k); o = bpy.data.objects.new('k', k); bpy.context.collection.objects.link(o); z = o.modifiers.new('d', 'DECIMATE'); z.ratio = MOST / len(b.verts); q = o.evaluated_get(bpy.context.evaluated_depsgraph_get()); b.free(); b = bmesh.new(); b.from_mesh(q.to_mesh()); bpy.data.objects.remove(o); bmesh.ops.triangulate(b, faces=b.faces)
    b.normal_update(); b.verts.index_update(); tips.append((fr, len(b.verts), max((v.co.x for v in b.verts), default=0), min((v.co.z for v in b.verts), default=0))); out.append(([(v.co + box.location, v.normal.copy()) for v in b.verts], [[v.index for v in f.verts] for f in b.faces])); b.free()
for t in tips: print('frame %d: %d points, x %.2f, z %.2f' % t)
# each: how many points and corners; x, height, y in 1/500ths of the game's units; which way it faces; the corners
with gzip.GzipFile(os.path.join(D, 'boke.gz') if FINE < 200 else os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'data', 'boke.gz'), 'wb', 9, mtime=0) as z:
    z.write(struct.pack('<i', len(out)))
    for v, f in out:
        z.write(struct.pack('<ii', len(v), len(f) * 3))
        for p, n in v: z.write(struct.pack('<hhhbbb', *(max(-32767, min(32767, round(c * 5000))) for c in (p.x, p.z, -p.y)), *(round(c * 127) for c in (n.x, n.z, -n.y))))
        for t in f: z.write(struct.pack('<HHH', *t))
print('boke done in %.0f s' % (time.time() - T0))
