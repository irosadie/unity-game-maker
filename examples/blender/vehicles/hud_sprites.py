import sys; import os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import *
from mathutils import Matrix
import math
bpy.ops.wm.open_mainfile(filepath=WORK + "/alto_int.blend", load_ui=False)
H = ROOT + "/Assets/Driving/Resources/Hud"; os.makedirs(H, exist_ok=True)
whole = bpy.data.objects["Everything"]
for o in bpy.data.objects: o.hide_render = True
def part(i):
    bm = bmesh.new(); bm.from_mesh(whole.data); la = bm.faces.layers.int["part"]
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f[la] != i], context='FACES')
    o = finish_bm("P%d" % i, bm, None); o.data.materials.clear(); [o.data.materials.append(s.material) for s in whole.material_slots]; o.matrix_world = whole.matrix_world.copy(); return o
def shot(name, objs, eye, target, ortho, w, h, n=64):
    for o in objs: o.hide_render = False
    bpy.context.scene.view_settings.view_transform = 'AgX'; bpy.context.scene.view_settings.look = LOOK[0]; bpy.context.scene.view_settings.exposure = LOOK[1]
    render(f"{H}/{name}.png", eye, target, 30, w, h, n, True, ortho)
    for o in objs: o.hide_render = True
sky(1.5, rot=40)
LOOK = ['AgX - Punchy', 0]
FONT = bpy.data.fonts.load(ROOT + "/Assets/Driving/Resources/Typography/BarlowSemiCondensed-SemiBold.ttf")
def txt(s, size, x, y, z, m):
    c = bpy.data.curves.new("t", 'FONT'); c.body = s; c.font = FONT; c.size = size; c.extrude = .0008; c.align_x = 'CENTER'; c.align_y = 'CENTER'; o = bpy.data.objects.new("t", c); bpy.context.scene.collection.objects.link(o); o.location = (x, y, z); o.data.materials.append(m); return o
alu = mat("h alu", (.55, .56, .58), 1, .33); rub = mat("h rubber", (.012, .012, .013), 0, .6); blk = mat("h black", (.012, .013, .015), .2, .28); soft = mat("h soft", (.022, .024, .028), 0, .5); white = mat("h white", (.86, .86, .84), 0, .5); yel = mat("h yellow", (.95, .52, .03), 0, .45); void = mat("h void", (.001, .001, .001), 0, 1); chrome = mat("h chrome", (.7, .71, .73), 1, .16)
# ---- steering wheel straight on
st = part(1); c = Vector((-.40, -.335, .90)); t = math.radians(24); n = Vector((0, math.cos(t), math.sin(t)))
vs = [st.matrix_world @ v.co for v in st.data.vertices]; r = n.cross(Vector((1, 0, 0))); 
up = Vector((0, -math.sin(t), math.cos(t))); xs = [v.x for v in vs]; us = [v.dot(up) for v in vs]; mid = Vector(((min(xs) + max(xs)) / 2, 0, 0)) + up * ((min(us) + max(us)) / 2) + n * c.dot(n)
shot("SteeringWheel", [st], mid + n * 1.2, mid, max(max(xs) - min(xs), max(us) - min(us)) * 1.02, 768, 768, 96)
# ---- flat plates: x right, y up, seen from +z
def plate(w, h, r, d, m, z=0, bev=.003): 
    p = prism("pl", rounded(w, h, r, 10), d, m, bev, 3); p.data.transform(Matrix.Rotation(math.radians(-90), 4, 'X')); bpy.context.view_layer.update()
    zz = [v.co.z for v in p.data.vertices]; p.data.transform(Matrix.Translation((0, 0, z - min(zz)))); return p
def pedal(name, w, h, ribs, cols):
    o = [plate(w, h, .016, .008, alu, 0, .0025), plate(w * .84, h * .88, .012, .004, blk, .0065, .001)]
    for i in range(ribs):
        for k in range(cols):
            y = (i - (ribs - 1) / 2) * h * .8 / ribs; x = (k - (cols - 1) / 2) * w * .74 / cols
            q = plate(w * .74 / cols * .82, h * .8 / ribs * .62, .0035, .006, alu if False else rub, .009, .0016); q.location = (x, y, 0); o.append(q)
            q = plate(w * .74 / cols * .66, h * .8 / ribs * .2, .0012, .002, alu, .0148, .0006); q.location = (x, y, 0); o.append(q)
    shot(name, o, (0, -.055, 1), (0, 0, 0), max(w, h) * 1.10, int(560 * w / max(w, h)), int(560 * h / max(w, h)))
pedal("PedalGas", .070, .130, 6, 1); pedal("PedalBrake", .104, .094, 4, 2); pedal("PedalClutch", .088, .094, 4, 2)
# ---- shift gates, 0.2 m = one tile
def slot(x0, y0, x1, y1, r=.0085, m=void, z=.0085, d=.0012):
    w, h = abs(x1 - x0) + 2 * r, abs(y1 - y0) + 2 * r; p = plate(w, h, r * .98, d, m, z, .0003); p.location = ((x0 + x1) / 2, (y0 + y1) / 2, 0); return p
def base(w, h): return [plate(w, h, .022, .008, soft, 0, .004), plate(w * .95, h * .95, .018, .001, blk, .0075, .0004)]
S = .2; X = [(.18 - .5) * S, 0, (.82 - .5) * S]; Y = (.5 - .27) * S
g = base(.2, .2); lines = [(X[i], -Y, X[i], Y) for i in range(3)] + [(X[0], 0, X[2], 0)]
g += [slot(*l, r=.0105, m=chrome, z=.0082 + i * .00004) for i, l in enumerate(lines)] + [slot(*l, r=.0088, z=.0090 + i * .00004, d=.0009) for i, l in enumerate(lines)]
for i, (a, b) in enumerate((("1", "2"), ("3", "4"), ("5", "R"))): g += [txt(a, .023, X[i], .0745, .0095, white), txt(b, .023, X[i], -.0745, .0095, yel if b == "R" else white)]
shot("GateManual", g, (0, 0, 1), (0, 0, 0), .2, 640, 640)
g = base(.11, .2); g += [slot(.022, -.072, .022, .072, r=.0105, m=chrome, z=.0082), slot(.022, -.072, .022, .072, r=.0088, z=.0090, d=.0009)]
for i, a in enumerate("PRNDL"): g.append(txt(a, .027, -.022, .072 - i * .036, .0095, yel if a == "R" else white))
shot("GateAuto", g, (0, 0, 1), (0, 0, 0), .2, 352, 640)
for o in bpy.data.objects: 
    if o.name.startswith("pl"): o.hide_render = True
# ---- knobs from the driver's seat: slightly tilted
ball_ = ball("kn", .03, (0, 0, .03), mat("h leather", (.014, .014, .016), 0, .38), (1, 1, 1.05), 48); smooth(ball_, 60)
k = [cyl("kc", .017, .003, (0, 0, .0605), blk, seg=48, bevel=.001), ball_, cyl("kr", .0186, .003, (0, 0, .0592), chrome, seg=48, bevel=.001)]
for i, (a, b) in enumerate((("1", "2"), ("3", "4"), ("5", "R"))): k += [txt(a, .009, (i - 1) * .0088, .0055, .0622, white), txt(b, .009, (i - 1) * .0088, -.0055, .0622, white)]
shot("KnobManual", k, (0, -.30, 1), (0, 0, .035), .068, 256, 256)
gr = box("gr", (.040, .052, .055), (0, 0, .030), mat("h leather2", (.014, .014, .016), 0, .38), .014, 6); k = [gr, box("gc", (.026, .036, .004), (0, 0, .0585), blk, .003, 4), box("gb", (.030, .040, .003), (0, 0, .0578), chrome, .003, 4)]
shot("KnobAuto", k, (0, -.30, 1), (0, 0, .03), .068, 256, 256)
# ---- soft-touch key cap used by every icon button
def key(name, m, lit=None):
    o = [plate(.1, .1, .022, .010, blk, 0, .003), plate(.092, .092, .019, .012, m, .004, .005)]
    if lit: b = plate(.030, .0035, .0015, .002, lit, .0155, .0005); b.location = (0, -.034, 0); o.append(b)
    shot(name, o, (0, -.02, 1), (0, 0, 0), .102, 192, 192)
glow = mat("h lit", (1, .55, .06), 0, .4); b = next(q for q in glow.node_tree.nodes if q.type == 'BSDF_PRINCIPLED'); b.inputs['Emission Color'].default_value = (1, .5, .05, 1); b.inputs['Emission Strength'].default_value = 5
key("Button", soft); key("ButtonOn", mat("h active", (.06, .064, .072), 0, .45), glow)
# ---- instructor portrait
bpy.ops.import_scene.fbx(filepath=OUT + "/Models/Instructor.fbx"); p = [o for o in bpy.context.selected_objects if o.type == 'MESH']
m = mat("h person", (1, 1, 1), 0, .7); nt = m.node_tree; tx = nt.nodes.new("ShaderNodeTexImage"); tx.image = bpy.data.images.load(OUT + "/Models/Person.jpg"); nt.links.new(tx.outputs[0], next(q for q in nt.nodes if q.type == 'BSDF_PRINCIPLED').inputs['Base Color'])
top = Vector((0, 0, -9)); lo = 9
bpy.context.view_layer.update()
for o in p:
    o.data.materials.clear(); o.data.materials.append(m)
    for v in o.data.vertices:
        w = o.matrix_world @ v.co
        if w.z > top.z: top = w.copy()
print("head", top); hd = Vector((.40, top.y, top.z - .15))
LOOK[:] = ['AgX - Medium High Contrast', .9]
shot("Instructor", p, hd + Vector((-.45, -1.6, .08)), hd, .50, 320, 320)

import subprocess
subprocess.run(["python3", "-I", os.path.join(os.path.dirname(os.path.abspath(__file__)), "hud_post.py")])
