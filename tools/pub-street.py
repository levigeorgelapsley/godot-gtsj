# What's outside the windows of The Wee Cannon: a street of houses over the way, by day and by night, that meets itself at the ends. 40 metres of it and 13.33 high, as flat as a map, for shaders/room.gdshader to put 10 metres off.
#   blender --background --factory-startup --python tools/pub-street.py -- FOLDER      (writes day.png and night.png there; tools/pub-panes.mjs puts them on the sheet)
import bpy, math, os, random, sys
from mathutils import Vector
D = os.path.abspath(sys.argv[sys.argv.index('--') + 1]); os.makedirs(D, exist_ok=True); bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; C = bpy.context.collection; R = random.Random(12)
def stuff(c, rough=.85, glow=None, scale=0, how='noise', other=None):
    m = bpy.data.materials.new('m'); m.use_nodes = True; t = m.node_tree; b = next(n for n in t.nodes if n.type == 'BSDF_PRINCIPLED'); b.inputs['Base Color'].default_value = (*c, 1); b.inputs['Roughness'].default_value = rough
    if glow: b.inputs['Emission Color'].default_value = (*glow, 1); b.inputs['Emission Strength'].default_value = 0; m['lit'] = 1
    if scale:
        g = t.nodes.new('ShaderNodeNewGeometry'); s = t.nodes.new('ShaderNodeSeparateXYZ'); j = t.nodes.new('ShaderNodeCombineXYZ'); t.links.new(g.outputs['Position'], s.inputs[0]); t.links.new(s.outputs[0], j.inputs[0]); t.links.new(s.outputs[2], j.inputs[1]); n = t.nodes.new('ShaderNodeTexBrick' if how == 'brick' else 'ShaderNodeTexNoise'); t.links.new(j.outputs[0], n.inputs['Vector']); n.inputs['Scale'].default_value = scale
        if how == 'brick': n.inputs['Color1'].default_value = (*c, 1); n.inputs['Color2'].default_value = (*[v * .7 for v in c], 1); n.inputs['Mortar'].default_value = (*(other or (.3, .27, .24)), 1); n.inputs['Mortar Size'].default_value = .012; t.links.new(n.outputs[0], b.inputs['Base Color'])
        else: n.inputs['Detail'].default_value = 8; x = t.nodes.new('ShaderNodeMix'); x.data_type = 'RGBA'; x.inputs[6].default_value = (*[v * .62 for v in c], 1); x.inputs[7].default_value = (*[min(1, v * 1.25) for v in c], 1); t.links.new(n.outputs['Fac'], x.inputs[0]); t.links.new(x.outputs[2], b.inputs['Base Color'])
    return m
def box(x0, x1, z0, z1, y0, y1, mat, bev=0):
    for off in (-40, 0, 40):
        if x1 + off < -21 or x0 + off > 21: continue
        m = bpy.data.meshes.new('b'); v = [(x + off, y, z) for x in (x0, x1) for y in (y0, y1) for z in (z0, z1)]; m.from_pydata(v, [], [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]); m.materials.append(mat); o = bpy.data.objects.new('b', m); C.objects.link(o)
        if bev: q = o.modifiers.new('b', 'BEVEL'); q.width = bev; q.segments = 4
white = stuff((.75, .74, .7), .5); slate = stuff((.075, .08, .095), .6, scale=5, how='brick', other=(.03, .03, .035)); stone = stuff((.33, .32, .3), scale=2); road = stuff((.075, .075, .08), scale=3); path = stuff((.24, .235, .225), scale=2.2, how='brick'); pot = stuff((.42, .15, .07)); black = stuff((.02, .02, .022), .4); net = stuff((.5, .5, .48))
box(-20, 20, -1, 0, -9, -2.2, road); box(-20, 20, -1, .13, -2.2, 0, path); box(-20, 20, -1, .15, -2.3, -2.1, stone)
x = -20; wide = [5, 4.6, 5.4, 5, 4.8, 5.2, 5, 5]
walls = [stuff((.33, .115, .07), scale=2.4, how='brick'), stuff((.62, .5, .3), scale=.8), stuff((.3, .1, .06), scale=2.4, how='brick'), stuff((.32, .43, .46), scale=.8), stuff((.66, .63, .56), scale=.8), stuff((.36, .13, .08), scale=2.4, how='brick'), stuff((.5, .22, .17), scale=.8), stuff((.34, .12, .075), scale=2.4, how='brick')]; doors = [(.35, .02, .02), (.02, .1, .05), (.02, .04, .14), (.45, .3, .03), (.03, .03, .03), (.25, .02, .06), (.02, .12, .13), (.3, .05, .02)]
for k, w in enumerate(wide):
    h = R.choice((6, 6.3, 8.8 if k in (2, 5) else 6.1)); a, b = x, x + w; box(a, b, 0, h, 0, 6, walls[k]); box(a, b, h - .1, h + .1, -.18, 6, white); box(a, b, h + .1, h + 1.7, .9, 6, slate); box(a, b, .1, .55, -.05, 1, stone)
    for i in range(6): box(a, b, h + .1 + i * .28, h + .1 + (i + 1) * .28, i * .16, 6, slate)
    box(b - .75, b + .1, h, h + 2.6, 1.2, 2.2, walls[k]); [box(b - .7 + i * .27, b - .5 + i * .27, h + 2.6, h + 3.1, 1.5, 1.8, pot) for i in range(3)]; box(b - .08, b, 0, h, -.12, 0, black)
    def window(c, z, ww, hh, on):
        glass = stuff((.05, .06, .075), .05, (1, .55, .2) if on else None); box(c - ww / 2, c + ww / 2, z, z + hh, -.02, .01, glass)
        for p, q, r, s in ((-ww / 2 - .1, ww / 2 + .1, hh, hh + .16), (-ww / 2 - .07, -ww / 2 + .05, 0, hh), (ww / 2 - .05, ww / 2 + .07, 0, hh), (-ww / 2, ww / 2, hh / 2 - .035, hh / 2 + .035), (-.02, .02, 0, hh)): box(c + p, c + q, z + r, z + s, -.07, .02, white)
        box(c - ww / 2 - .15, c + ww / 2 + .15, z - .13, z, -.2, .02, stone); n = R.random()
        if n < .6: [box(c + s * ww / 2 - (.32 if s > 0 else 0), c + s * ww / 2 + (.32 if s < 0 else 0), z, z + hh, -.035, -.02, net) for s in (-1, 1)]
    flip = k % 2; dx = a + (1 if flip else w - 1); wx = a + (w - 1.6 if flip else 1.6); window(wx, 1, 1.45, 1.65, R.random() < .6)
    for f in range(2 if h > 8 else 1): window(wx, 3.7 + f * 2.6, 1.15, 1.6, R.random() < .4); window(dx, 3.7 + f * 2.6, 1, 1.6, R.random() < .4)
    box(dx - .62, dx + .62, .13, 2.95, -.09, .02, white); box(dx - .46, dx + .46, .2, 2.25, -.12, .02, stuff(doors[k], .25)); box(dx - .46, dx + .46, 2.33, 2.8, -.11, .02, stuff((.05, .06, .07), .05, (1, .6, .25) if R.random() < .7 else None)); box(dx - .16, dx + .16, 1.15, 1.2, -.14, -.1, stuff((.6, .45, .15), .2)); box(dx - .7, dx + .7, .1, .22, -.45, 0, stone); x = b
# two lamps
bulb = stuff((.8, .75, .6), .3, (1, .6, .22)); bulb['lit'] = 6; lamps = []
for c in (-9.5, 10.5): box(c - .05, c + .05, 0, 5.4, -2.05, -1.95, black); box(c - .09, c + .09, 0, 1.1, -2.09, -1.91, black); box(c - .2, c + .2, 5.4, 5.95, -2.2, -1.8, bulb); box(c - .27, c + .27, 5.95, 6.08, -2.27, -1.73, black); l = bpy.data.lights.new('l', 'POINT'); l.color = (1, .6, .28); l.shadow_soft_size = .2; o = bpy.data.objects.new('l', l); o.location = (c, -2.6, 5.5); C.objects.link(o); lamps.append(l)
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; t = w.node_tree; bg = next(n for n in t.nodes if n.type == 'BACKGROUND'); no = t.nodes.new('ShaderNodeTexNoise'); no.inputs['Scale'].default_value = 1; co = t.nodes.new('ShaderNodeTexCoord'); ramp = t.nodes.new('ShaderNodeValToRGB'); ramp.color_ramp.elements[0].color = (.5, .56, .64, 1); ramp.color_ramp.elements[1].color = (.95, .95, .94, 1); ramp.color_ramp.elements[0].position = .35; ramp.color_ramp.elements[1].position = .65; bg.inputs[0].default_value = (.72, .76, .82, 1)
sun = bpy.data.lights.new('s', 'SUN'); sun.angle = .5; o = bpy.data.objects.new('s', sun); o.rotation_euler = (Vector((0, 0, 0)) - Vector((-5, -7, 9))).to_track_quat('-Z', 'Y').to_euler(); C.objects.link(o)
cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); C.objects.link(cam); sc.camera = cam; cam.data.type = 'ORTHO'; cam.data.ortho_scale = 40; cam.location = (0, -40, 6.667 - 1); cam.rotation_euler = (math.pi / 2, 0, 0)
sc.render.engine = 'CYCLES'; sc.cycles.samples = 24; sc.cycles.use_denoising = True; sc.render.resolution_x, sc.render.resolution_y = 2048, 683; sc.render.image_settings.file_format = 'PNG'
for name, sky, s, on in (('day', 1, 1.6, 0), ('night', .012, 0, 1)):
    bg.inputs[1].default_value = sky; bg.inputs[0].default_value = (.72, .76, .82, 1) if not on else (.2, .3, .6, 1); sun.energy = s
    for l in lamps: l.energy = 900 * on
    for m in bpy.data.materials:
        if 'lit' in m: next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED').inputs['Emission Strength'].default_value = on * 1.3 * m['lit']
    sc.render.filepath = os.path.join(D, name + '.png'); bpy.ops.render.render(write_still=True)
print('street done')
