import sys; import os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import *
from vehicles import bake_model, show_atlas, dedupe
from mathutils import Matrix
open_blend("538a771b")
arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE'); pb = arm.pose.bones
for s in "LR":
    for n in ("thigh_parent.", "upper_arm_parent."): pb[n + s]["IK_FK"] = 1.0
def clear():
    for b in pb: b.matrix_basis.identity()
def rot(n, x=0, y=0, z=0):
    b = pb[n]; b.rotation_mode = 'XYZ'; b.rotation_euler = [math.radians(v) for v in (x, y, z)]
def update(): arm.update_tag(); bpy.context.view_layer.update()
keep = {"Human": 5200, "Human.afro01": 500, "Human.shoes04": 420, "Human.toigo_male_suit_3": 3400}
def base(limit):
    """Decimated copies that still carry bone weights."""
    clear(); update(); out = []
    for n, t in keep.items():
        src = bpy.data.objects[n]
        for m in src.modifiers:
            if m.type in ('ARMATURE', 'SUBSURF'): m.show_viewport = False; m.show_render = False
        dg = bpy.context.evaluated_depsgraph_get(); dg.update()
        me = bpy.data.meshes.new_from_object(src.evaluated_get(dg), preserve_all_data_layers=True, depsgraph=dg)
        o = bpy.data.objects.new(n + "_lo", me); bpy.context.scene.collection.objects.link(o); o.matrix_world = src.matrix_world
        for g in src.vertex_groups: o.vertex_groups.new(name=g.name) if g.name not in o.vertex_groups else None
        if n == "Human":  # the suit hides most of the body
            pass
        decimate(o, int(t * limit)); out.append(o)
    return out
def posed(parts, name):
    out = []
    for o in parts:
        c = o.copy(); c.data = o.data.copy(); bpy.context.scene.collection.objects.link(c); m = c.modifiers.new("a", 'ARMATURE'); m.object = arm; m.use_deform_preserve_volume = True
        e = evaluated(c); bpy.data.objects.remove(c); out.append(e)
    return join(out, name)
def sit(knee=88, thigh=-84, lean=-8, arms=(0, 0, 0), fore=0, spread=6):
    clear()
    for s, k in (("L", 1), ("R", -1)):
        rot("thigh_fk." + s, thigh, 0, k * spread); rot("shin_fk." + s, knee); rot("foot_fk." + s, 0)
        rot("upper_arm_fk." + s, arms[0], arms[1] * k, arms[2] * k); rot("forearm_fk." + s, fore)
    rot("torso", 0); rot("chest", lean)
    update()
def walk(t):
    clear(); w = 2 * math.pi * t
    for s, ph in (("L", 0), ("R", math.pi)):
        a = math.sin(w + ph); rot("thigh_fk." + s, -26 * a + 3); rot("shin_fk." + s, max(0, 48 * math.sin(w + ph + 1.9)) + 4); rot("foot_fk." + s, -8 * a)
        k = 1 if s == "L" else -1; rot("upper_arm_fk." + s, -20 * a, 0, ARM * k); rot("forearm_fk." + s, 14)
    update()
ARM = -26
mode = args()[0]
if mode == "probe":
    p = base(1); shots = []
    clear(); update(); a = posed(p, "rest"); sit(); b = posed(p, "sit"); b.location.x = 1.6; walk(.25); c = posed(p, "walk"); c.location.x = 3.0
    rot("upper_arm_fk.L", 40); update(); d = posed(p, "armx"); d.location.x = 4.4; rot("upper_arm_fk.L", 0, 0, 40); update(); e = posed(p, "armz"); e.location.x = 5.8
    for o in bpy.data.objects: o.hide_render = o not in (a, b, c, d, e) if o.type == 'MESH' else o.hide_render
    sky(1); render(WORK + "/people.png", (2.9 - 2.5, -9, 1.5), (2.9, 0, .9), 42, 1500, 520, 16)

def ground(o, z=0):
    m = min(v.co.z for v in o.data.vertices); o.data.transform(Matrix.Translation((0, 0, z - m)))
if mode == "make":
    parts = base(1); one = bake_model(parts, "Orang", 99999, 1024, smooth_v=.2, angle=70); rk = one.material_slots[0].material
    bpy.data.objects["Human.rigify"].hide_viewport = False
    def pose(name):
        o = posed([one], name); o.data.name = name; return o
    outs = []
    N = 12
    for i in range(N): walk(i / N); o = pose(f"Jalan{i:02d}"); ground(o); outs.append(o)
    clear(); 
    for s in "LR": k = 1 if s == "L" else -1; rot("upper_arm_fk." + s, 0, 0, ARM * k); rot("forearm_fk." + s, 10)
    update(); o = pose("Berdiri"); ground(o); outs.append(o)
    export("Orang", outs)
    # instructor on the left-hand seat
    clear()
    for s, k in (("L", 1), ("R", -1)): rot("thigh_fk." + s, -88, 0, k * 5); rot("shin_fk." + s, 66); rot("upper_arm_fk." + s, 22, 0, ARM * k); rot("forearm_fk." + s, 48)
    rot("chest", 7); rot("spine_fk", 5) if "spine_fk" in pb else None; update()
    hip = (arm.matrix_world @ pb["DEF-thigh.L"].head + arm.matrix_world @ pb["DEF-thigh.R"].head) / 2; print("hip", hip, "head", arm.matrix_world @ pb["head"].tail)
    o = pose("Pelatih"); o.data.transform(Matrix.Translation(Vector((.40, .235, .655)) - hip)); export("Pelatih", [o]); inst = o
    # rider
    clear()
    for s, k in (("L", 1), ("R", -1)): rot("thigh_fk." + s, -64, 0, -k * 13); rot("shin_fk." + s, 88); rot("foot_fk." + s, -8); rot("upper_arm_fk." + s, 46, 0, ARM * k * .45); rot("forearm_fk." + s, 12)
    rot("chest", 10); update(); hip = (arm.matrix_world @ pb["DEF-thigh.L"].head + arm.matrix_world @ pb["DEF-thigh.R"].head) / 2; hd = arm.matrix_world @ pb["head"].head; ht = arm.matrix_world @ pb["head"].tail
    r = pose("Pengendara"); print("rider hip", hip, "head", hd, ht)
    with bpy.data.libraries.load(SRC + "/f4a639ac.blend") as (a, b): b.objects = a.objects
    hs = []
    for h in b.objects:
        if h and h.type == 'MESH': bpy.context.scene.collection.objects.link(h)
    bpy.context.view_layer.update()
    for h in b.objects:
        if h and h.type == 'MESH': hs.append(evaluated(h)); bpy.data.objects.remove(h)
    print("helmet", [(h.name, tris(h)) for h in hs])
    hel = join(hs, "helm"); zs = [v.co.z for v in hel.data.vertices]; hel.data.transform(Matrix.Diagonal((1.02, 1.02, 1.02, 1)) @ Matrix.Translation((0, 0, -max(zs)))); decimate(hel, 1500); smooth(hel, 50)
    hel.data.transform(Matrix.Translation((hd.x, hd.y - .012, ht.z + .035))); dk = mat("Helm", (.03, .032, .036), .1, .2); hel.data.materials.clear(); hel.data.materials.append(dk); hel.data.polygons.foreach_set("material_index", [0] * len(hel.data.polygons)); drop_uv(hel, ""); hel.data.uv_layers.new(name="RK")
    r = join([r, hel], "Pengendara"); r.data.transform(Matrix.Translation(Vector((0, .33, .88)) - hip)); export("Pengendara", [r])
    before = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=OUT + "/Models/Motor.fbx"); mot = [o for o in bpy.data.objects if o not in before]
    for q in bpy.data.objects:
        if q.type == 'MESH': q.hide_render = q is not r and q not in mot
    show_atlas(one); sky(1); render(WORK + "/ride0.png", (-6, 0, .9), (0, 0, .9), 40, 700, 560, 12, ortho=2.6); render(WORK + "/ride1.png", (-1.5, -5, 1.1), (0, 0, .9), 26, 700, 560, 12)
    for o in mot: o.hide_render = True
    bpy.ops.wm.append(directory=WORK, filename="") if False else None
    inst.location.x = 1.2; 
    for i, w in enumerate(outs[:12:2]): w.location.x = 2.6 + i * .75
    for q in bpy.data.objects:
        if q.type == 'MESH': q.hide_render = q not in (inst, *outs[:12:2])
    sky(1); render(WORK + "/people.png", (3.2 - 3.4, -9.5, 1.5), (3.2, 0, .85), 46, 1500, 520, 16)
