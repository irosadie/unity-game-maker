import sys; import os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import *
from mathutils import Matrix
import random
D = -.40                      # driver centre line (Blender -X = right-hand side of the car)
EYE = (-.40, .13, 1.235)
FONTS = ROOT + "/Assets/Driving/Resources/Typography/BarlowSemiCondensed-SemiBold.ttf"
bpy.ops.wm.open_mainfile(filepath=WORK + "/alto_ext.blend", load_ui=False)
trim = bpy.data.objects["InnerPanel"]
P = PH + "/textures/"
soft = mat("k soft", (.030, .031, .034), 0, .62); bump(soft, P + "fabric_leather_02_diff.jpg", 9, .55)
hard = mat("k hard", (.046, .047, .051), 0, .55); bump(hard, P + "fabric_leather_02_diff.jpg", 14, .3)
light = mat("k light", (.29, .27, .245), 0, .6); bump(light, P + "fabric_leather_02_diff.jpg", 9, .4)
head = mat("k ceiling", (.47, .45, .42), 0, .9)
fabric = mat("k fabric", (.055, .058, .064), 0, .9); bump(fabric, P + "poly_wool_herringbone_diff.jpg", 6, .9)
fabric2 = mat("k fabric2", (.17, .165, .16), 0, .9); bump(fabric2, P + "poly_wool_herringbone_diff.jpg", 6, .9)
leather = mat("k leather", (.026, .026, .028), 0, .45); bump(leather, P + "fabric_leather_02_diff.jpg", 22, .7)
rubber = mat("k rubber", (.016, .016, .017), 0, .8); carpet = mat("k carpet", (.03, .03, .033), 0, 1)
silver = mat("k silver", (.42, .425, .43), .1, .4); white = mat("k white", (.8, .8, .78), 0, .5); redm = mat("k red", (.55, .03, .02), 0, .4)
dark = mat("k dark", (.006, .006, .007), 0, .9)
chrome = mat("Cabin chrome", (.62, .63, .65), 1, .24); gloss = mat("Cabin gloss", (.01, .01, .011), .1, .12)
parts = {}   # name -> list of objects
pivot = {}   # name -> matrix
def add(part, *objs): parts.setdefault(part, []).extend(objs); return objs[0]
K = "Cabin"

# ---- trim shells taken from the real body panels, pushed inwards
t = trim; t.hide_render = False; t.name = "trimsrc"
bpy.ops.object.select_all(action='DESELECT'); t.select_set(True); bpy.context.view_layer.objects.active = t; bpy.ops.mesh.customdata_custom_splitnormals_clear()
bm = bmesh.new(); bm.from_mesh(t.data)
bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=.0008)
for h in (.60, .86, .90, 1.05): bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, 0, h), plane_no=(0, 0, 1))
bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.normal_update()
for v in bm.verts:
    n = v.normal.copy(); c = Vector((0, .1, .85)) - v.co
    if n.dot(c) > 0: n = -n
    v.co -= n * .018
# The shell runs on under the bonnet, so no daylight shows between the dashboard and the windscreen foot.
kill = [f for f in bm.faces if f.calc_center_median().y < -1.30 or f.calc_center_median().z < .30 or (f.calc_center_median().y < -.78 and f.calc_center_median().z < .90)]
bmesh.ops.delete(bm, geom=kill, context='FACES')
for f in bm.faces:
    if f.normal.dot(Vector((0, .1, .85)) - f.calc_center_median()) < 0: f.normal_flip()
bm.to_mesh(t.data); bm.free()
t.data.materials.clear()
for m in (hard, head, light): t.data.materials.append(m)
for p in t.data.polygons:
    z, y = p.center.z, p.center.y
    p.material_index = 1 if z > 1.05 else 2 if .60 < z < .86 and abs(p.center.x) > .6 and -.75 < y < 1.05 else 0
decimate(t, 12500)
# A clean horizontal seam at the foot of the front pillars; below it the shell matches the dashboard.
bm = bmesh.new(); bm.from_mesh(t.data); bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, 0, 1.085), plane_no=(0, 0, 1))
for f in bm.faces:
    c_ = f.calc_center_median()
    if c_.y < -.50 and .86 < c_.z < 1.2: f.material_index = 1 if c_.z > 1.085 else 0
bm.to_mesh(t.data); bm.free()
# The rear pillars sit too tight to the body for baked light, so they keep an ordinary lit material.
rear = mat("Rear pillar", (.34, .31, .27), 0, .9); t.data.materials.append(rear)
bm = bmesh.new(); bm.from_mesh(t.data); bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, .37, 0), plane_no=(0, 1, 0))
for f in bm.faces:
    c_ = f.calc_center_median()
    if c_.y > .37 and 1.0 < c_.z < 1.455 and abs(c_.x) > .5: f.material_index = 3
bm.to_mesh(t.data); bm.free()
smooth(t, 45); add(K, t)

# ---- smooth upper door panels, fitted to the shell by ray casting
from mathutils.bvhtree import BVHTree
_dg = bpy.context.evaluated_depsgraph_get(); bodyo = bpy.data.objects["Body"]; tree = BVHTree.FromObject(bodyo, _dg)
bm = bmesh.new(); bm.from_mesh(t.data)
for co_, no_ in (((0, 0, 1.075), (0, 0, 1)), ((0, 0, .98), (0, 0, 1)), ((0, .24, 0), (0, 1, 0)), ((0, .44, 0), (0, 1, 0)), ((0, .52, 0), (0, 1, 0))):      # cut first, so the edges are straight
    bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=co_, plane_no=no_)
bmesh.ops.delete(bm, geom=[f for f in bm.faces if .855 < f.calc_center_median().z < 1.03 and abs(f.calc_center_median().x) > .5 and -.95 < f.calc_center_median().y < 1.12 or .98 < f.calc_center_median().z < 1.075 and abs(f.calc_center_median().x) > .6 and (-.60 < f.calc_center_median().y < .24 or .44 < f.calc_center_median().y < 1.0)], context='FACES')
for _ in range(5): bmesh.ops.smooth_vert(bm, verts=[v for v in bm.verts if not v.is_boundary], factor=.5, use_axis_x=True, use_axis_y=True, use_axis_z=True)
bm.to_mesh(t.data); bm.free()
door_x = {}
for s_ in (-1, 1):
    ys = [-.90 + .05 * i for i in range(41)]; zs = [.845, .87, .90, .93, .96, .985]; col = []
    for y in ys:
        xs = []
        for z in (.90, .95, .98):
            h = tree.ray_cast(Vector((s_ * .30, y, z)), Vector((s_, 0, 0)), 1.0)
            if h[0]: xs.append(abs(h[0].x))
        col.append(min(xs) if xs else .76)
    for _ in range(6): col = [col[0]] + [(col[i - 1] + 2 * min(col[i], .80) + col[i + 1]) / 4 for i in range(1, len(col) - 1)] + [col[-1]]
    door_x[s_] = (ys, col)
    v = []; f = []; rows = [(.80, -.004), (.825, .022), (.845, .030), (.862, .034), (.90, .040), (.94, .042), (.975, .040), (.995, .032), (1.008, .018), (1.016, .0), (1.020, -.03), (1.018, -.06)]
    for y, x in zip(ys, col): v += [(s_ * (x - o), y, z) for z, o in rows]
    q = len(rows)
    for a_ in range(len(ys) - 1):
        for k in range(q - 1): f.append((a_ * q + k, a_ * q + k + 1, (a_ + 1) * q + k + 1, (a_ + 1) * q + k))
    dp = obj_from("doortop", v, f, soft); fix_normals(dp)
    if sum(p.normal.x for p in dp.data.polygons) * s_ > 0: dp.data.flip_normals()
    smooth(dp, 60); add(K, dp)

# ---- dashboard body
prof = [(-1.10, 1.035), (-1.0, 1.035), (-.88, 1.028), (-.77, 1.018), (-.70, 1.004), (-.665, .982), (-.655, .955), (-.648, .90), (-.640, .872), (-.622, .862), (-.612, .848), (-.612, .832), (-.622, .82), (-.632, .79), (-.645, .74), (-.67, .69), (-.72, .63), (-.80, .56), (-.90, .50)]
nx = 57; vs = []; fs = []
for i in range(nx):
    x = -.80 + 1.60 * i / (nx - 1); e = abs(x) / .80
    for j, (y, z) in enumerate(prof):
        vs.append((x, y + .045 * e ** 4 - .012 * (1 - e ** 2) * (j > 4), z - .012 * e ** 4))
m = len(prof)
for i in range(nx - 1):
    for j in range(m - 1): fs.append((i * m + j, i * m + j + 1, (i + 1) * m + j + 1, (i + 1) * m + j))
dash = obj_from("dash", vs, fs); [dash.data.materials.append(q) for q in (soft, hard, light)]
for p in dash.data.polygons:
    j = p.index % (m - 1); x = p.center.x
    p.material_index = 0 if j < 7 else 2 if 7 <= j <= 7 else 1
fix_normals(dash)
sm = dash.modifiers.new("s", 'SUBSURF'); sm.levels = sm.render_levels = 1; apply(dash); smooth(dash, 50); add(K, dash)
# satin strip that runs across the face
def strip(x0, x1, z, h, material, dy=.0, n=16):
    v = []; f = []
    for i in range(n + 1):
        x = x0 + (x1 - x0) * i / n; e = abs(x) / .8; y = -.640 + .045 * e ** 4 - .012 * (1 - e ** 2) + dy
        for a, b in ((-.004, -h / 2), (.007, -h / 2 + .003), (.007, h / 2 - .003), (-.004, h / 2)): v.append((x, y + a, z + b - .012 * e ** 4))
    for i in range(n):
        for k in range(3): f.append((i * 4 + k, i * 4 + k + 1, (i + 1) * 4 + k + 1, (i + 1) * 4 + k))
    o = obj_from("strip", v, f, material); fix_normals(o)
    if sum((p.normal.y for p in o.data.polygons)) < 0: o.data.flip_normals()
    return o
add(K, strip(.245, .775, .872, .016, silver, .004), strip(-.775, -.60, .872, .016, silver, .004))

# ---- instrument binnacle
def arch(w, zb, zt, n=22, p=2.6):
    o = []
    for i in range(n + 1):
        a = math.pi * i / n; c, s_ = math.cos(a), math.sin(a)
        o.append((math.copysign(abs(c) ** (2 / p), c) * w, zb + (zt - zb) * abs(s_) ** (2 / p)))
    return o
rings = [(-.86, arch(.215, .93, 1.022)), (-.70, arch(.212, .86, 1.030)), (-.575, arch(.205, .845, 1.026)), (-.560, arch(.202, .846, 1.020)), (-.563, arch(.194, .856, 1.010)), (-.60, arch(.188, .858, 1.002)), (-.664, arch(.186, .86, .995))]
v = []; f = []; q = len(rings[0][1])
for y, r in rings:
    v += [(D + x, y, z) for x, z in r]
for a in range(len(rings) - 1):
    for k in range(q - 1): f.append((a * q + k, a * q + k + 1, (a + 1) * q + k + 1, (a + 1) * q + k))
hood = obj_from("hood", v, f, soft); fix_normals(hood)
if hood.data.polygons[q * 1 + q // 2].normal.z < 0: hood.data.flip_normals()
smooth(hood, 60); add(K, hood)
add(K, box("binlow", (.40, .12, .03), (D, -.62, .846), soft, .010, 3), box("binback", (.33, .01, .15), (D, -.645, .915), dark, 0))
# dial wells
cl = Matrix.Translation((D, -.630, .912)) @ Euler((math.radians(12), 0, 0)).to_matrix().to_4x4()
for sx in (-1, 1):
    ring = tube("ring", [(sx * .098 + .056 * math.cos(a), -.004 + .004, .056 * math.sin(a)) for a in [2 * math.pi * i / 40 for i in range(40)]], .0035, chrome, 6, True)
    ring.data.transform(cl); add(K, ring)
# ---- centre stack
def on(o, y, z, x=0, rx=0): return place(o, (x, y, z), (rx, 0, 0))
bez = on(prism("bez", rounded(.262, .150, .014), .030, gloss, .004, 2), -.642, .925, .005, -6); add(K, bez)
for kx in (-.075, .085): add(K, cyl("vol", .0095, .014, (kx, -.622, .864), silver, (84, 0, 0), 20, .002))
hvac = on(prism("hvac", rounded(.250, .080, .012), .028, hard, .004, 2), -.632, .776, .005, 8); add(K, hvac)
for i, kx in enumerate((-.075, .005, .085)):
    add(K, cyl("knob", .0235, .024, (kx, -.606, .778), rubber, (98, 0, 0), 32, .003), cyl("knobc", .0195, .006, (kx, -.592, .780), silver, (98, 0, 0), 32, .002),
        box("tick", (.0025, .003, .012), (kx, -.588, .792), white, 0, rot=(8, 0, 0)))
add(K, cyl("hazard", .011, .012, (.005, -.624, .842), redm, (90, 0, 0), 24, .002))
# round vents
def vent(x, y, z, yaw=0, r=.041):
    M = Matrix.Translation((x, y, z)) @ Euler((0, 0, math.radians(yaw))).to_matrix().to_4x4(); o = []
    o.append(tube("vr", [(r * math.cos(a), .010, r * math.sin(a)) for a in [2 * math.pi * i / 36 for i in range(36)]], .0052, silver, 8, True))
    o.append(cyl("vb", r, .006, (0, -.014, 0), dark, (90, 0, 0), 32))
    o.append(tube("vw", [(r * .98 * math.cos(a), -.004, r * .98 * math.sin(a)) for a in [2 * math.pi * i / 36 for i in range(36)]], .006, rubber, 6, True, 1.8))
    for k in range(-2, 3):
        h = k * r * .36; w = 2 * math.sqrt(max(.0001, (r * .95) ** 2 - h * h)); o.append(box("sl", (w, .016, .0022), (0, .002, h), hard, .0008, 1, (-18, 0, 0)))
    o.append(box("sv", (.012, .010, .020), (0, .012, 0), silver, .003, 2))
    for a in o: a.data.transform(M)
    add(K, *o)
vent(-.158, -.640, .935, 4); vent(.176, -.640, .935, -4); vent(.70, -.618, .940, 14); vent(-.70, -.618, .940, -14)
# glovebox and lower driver panel
add(K, on(prism("glove", rounded(.40, .150, .02), .022, hard, .005, 3), -.634, .765, .43, 9), on(prism("gh", rounded(.10, .022, .008), .016, silver, .003), -.616, .815, .43, 9))
add(K, on(prism("knee", rounded(.36, .10, .02), .020, hard, .005, 3), -.640, .735, D, 12))
for i in range(3): add(K, box("sw", (.026, .008, .018), (-.695 + i * .034, -.606, .828), gloss, .002))
# ---- steering column
add(K, on(prism("shroud", rounded(.115, .095, .028), .20, hard, .012, 3), -.475, .855, D, 24))
SC = Matrix.Translation((D, -.335, .900)) @ Euler((math.radians(24), 0, 0)).to_matrix().to_4x4()
pivot["SteeringWheel"] = SC
R = .189; w = []
ringpts = [(R * math.cos(a), 0, R * math.sin(a)) for a in [2 * math.pi * i / 80 for i in range(80)]]
rad = [.0148 + .0026 * max(0, math.cos(2 * (math.atan2(p[2], p[0]) - .42 if p[0] > 0 else math.pi - math.atan2(p[2], p[0]) - .42))) ** 6 for p in ringpts]
w.append(tube("rim", ringpts, rad, leather, 14, True))
w.append(tube("stitch", [((R - .0142) * math.cos(a), .0052, (R - .0142) * math.sin(a)) for a in [2 * math.pi * i / 80 for i in range(80)]], .0011, silver, 4, True))
hub = [(-.070, .040), (-.052, .058), (.052, .058), (.070, .040), (.074, -.018), (.050, -.062), (.020, -.074), (-.020, -.074), (-.050, -.062), (-.074, -.018)]
h = prism("hub", hub, .042, soft, .014, 4); place(h, (0, .010, 0)); w.append(h)
w.append(place(prism("hubb", [(x * 1.10, z * 1.08) for x, z in hub], .03, hard, .008, 3), (0, -.008, 0)))
for s_ in (-1, 1):
    w.append(place(prism("sp", [(s_ * .060, .034), (s_ * .172, .026), (s_ * .176, -.016), (s_ * .060, -.030)], .018, hard, .005, 3), (0, 0, 0)))
    w.append(place(prism("spi", [(s_ * .078, .024), (s_ * .148, .019), (s_ * .150, -.010), (s_ * .078, -.018)], .010, gloss, .003, 2), (0, .009, 0)))
    for bx in (.094, .113, .132): w.append(cyl("btn", .0068, .006, (s_ * bx, .016, .004), silver, (90, 0, 0), 16, .0015))
    w.append(place(prism("lo", [(s_ * .022, -.060), (s_ * .046, -.054), (s_ * .078, -.158), (s_ * .056, -.168)], .014, silver, .004, 3), (0, 0, 0)))
w.append(tube("emb", [(.0165 * math.cos(a), .0325, .0165 * math.sin(a)) for a in [2 * math.pi * i / 32 for i in range(32)]], .0019, chrome, 6, True))
def text(body, size, material, M, ext=.0006):
    cu = bpy.data.curves.new("t", 'FONT'); cu.body = body; cu.size = size; cu.align_x = cu.align_y = 'CENTER'; cu.extrude = ext; cu.resolution_u = 2; cu.font = bpy.data.fonts.load(FONTS, check_existing=True)
    o = bpy.data.objects.new("t", cu); bpy.context.scene.collection.objects.link(o); e = evaluated(o); bpy.data.objects.remove(o)
    e.data.transform(M @ Euler((math.radians(90), 0, math.radians(180))).to_matrix().to_4x4()); e.data.materials.clear(); e.data.materials.append(material); return e
w.append(text("RK", .016, chrome, Matrix.Translation((0, .032, 0))))
for o in w: o.data.transform(SC)
add("SteeringWheel", *w)
# stalks: indicator on the right, wiper on the left (usual for Indonesian right-hand-drive cars)
for nm, s_ in (("SignalLever", -1), ("LeverWiper", 1)):
    piv = Matrix.Translation((D + s_ * .05, -.42, .90)); pivot[nm] = piv
    o = [tube("st", [(0, 0, 0), (s_ * .06, .012, .008), (s_ * .125, .018, .014), (s_ * .135, .019, .015)], [.0075, .0072, .0085, .005], rubber, 10),
         tube("sr", [(s_ * .095, .0155, .0115), (s_ * .108, .0165, .0125)], .0094, silver, 12)]
    for a in o: a.data.transform(piv)
    add(nm, *o)
# ---- console
sec = [(-.66, .70, .105), (-.56, .705, .100), (-.46, .665, .092), (-.34, .565, .085), (-.20, .505, .082), (.05, .495, .082), (.34, .50, .085), (.42, .47, .08)]
v = []; f = []; ns = 7
for y, z, hw in sec:
    v += [(-hw, y, .28), (-hw, y, z - .018), (-hw + .008, y, z - .004), (0, y, z), (hw - .008, y, z - .004), (hw, y, z - .018), (hw, y, .28)]
for a in range(len(sec) - 1):
    for k in range(ns - 1): f.append((a * ns + k, a * ns + k + 1, (a + 1) * ns + k + 1, (a + 1) * ns + k))
con = obj_from("console", v, f, hard); fix_normals(con)
if sum(p.normal.z * p.area for p in con.data.polygons) < 0: con.data.flip_normals()
smooth(con, 40); add(K, con)
for y in (-.13, -.035): add(K, tube("cup", [(.0 + .036 * math.cos(a), y, .503 + .036 * math.sin(a) * 0) for a in [0]], .001, dark) if False else cyl("cup", .037, .012, (0, y, .505), rubber, (0, 0, 0), 28, .003), cyl("cup_inner", .032, .013, (0, y, .506), dark, (0, 0, 0), 28))
# shifter pod, sits high on the dash like Indonesian city cars
GP = Matrix.Translation((0, -.475, .705)) @ Euler((math.radians(-30), 0, 0)).to_matrix().to_4x4()
def onpod(o): o.data.transform(GP); return o
def flat(outline, d, material, b): o = prism("p", outline, d, material, b, 2); o.data.transform(Euler((math.radians(-90), 0, 0)).to_matrix().to_4x4()); return o
add(K, onpod(place(flat(rounded(.150, .150, .02), .050, hard, .010), (0, 0, -.018))))
for nm in ("GateManual", "GateAuto"):
    pivot[nm] = GP; add(nm, onpod(place(flat(rounded(.124, .124, .016), .006, gloss, .002), (0, 0, .009))))
def lay(body, size, x, y, m=white): return text(body, size, m, Matrix.Translation((x, y, .0125)) @ Euler((math.radians(-90), 0, 0)).to_matrix().to_4x4() @ Matrix.Identity(4), .0002)
# manual lever
pivot["LeverManual"] = GP
boot = []; prev = None; v = []; f = []; n = 28; lv = [(.050, .012), (.047, .022), (.038, .030), (.035, .037), (.027, .044), (.0245, .051), (.018, .059), (.0145, .070), (.0125, .080)]
for r, z in lv:
    for k in range(n): a = 2 * math.pi * k / n; q_ = r * (1 + .05 * math.cos(4 * a)); v.append((q_ * math.cos(a), q_ * math.sin(a), z))
for a in range(len(lv) - 1):
    for k in range(n): f.append((a * n + k, a * n + (k + 1) % n, (a + 1) * n + (k + 1) % n, (a + 1) * n + k))
bt = obj_from("boot", v, f, leather); fix_normals(bt); smooth(bt, 60)
kn = ball("kn", .0265, (0, 0, .165), leather, (1, 1, 1.12), 28); cap = cyl("cap", .0165, .003, (0, 0, .1945), gloss, seg=28, bevel=.001)
lev = [bt, cyl("rod", .006, .07, (0, 0, .110), chrome, seg=16), cyl("col", .0125, .012, (0, 0, .084), chrome, seg=24, bevel=.003), kn, cap, cyl("cr", .0178, .002, (0, 0, .1935), chrome, seg=28)]
for i, (g, x, y) in enumerate((("1", 1, -1), ("3", 0, -1), ("5", -1, -1), ("2", 1, 1), ("4", 0, 1), ("R", -1, 1))):
    e = text(g, .0085, white, Matrix.Identity(4)); e.data.transform(Matrix.Translation((x * .0085, y * .0072, .1965)) @ Euler((math.radians(-90), 0, 0)).to_matrix().to_4x4()); lev.append(e)
add("LeverManual", *[onpod(o) for o in lev])
# automatic selector
pivot["LeverAuto"] = GP
add("GateAuto", onpod(box("slot", (.013, .092, .003), (0, 0, .0125), dark, .001)))
for i, g in enumerate("PRNDL"):
    e = text(g, .0125, white, Matrix.Identity(4)); e.data.transform(Matrix.Translation((-.030, -.036 + i * .018, .0128)) @ Euler((math.radians(-90), 0, 0)).to_matrix().to_4x4()); add("GateAuto", onpod(e))
add("LeverAuto", *[onpod(o) for o in (box("stem", (.011, .016, .10), (0, 0, .062), chrome, .003), box("grip", (.030, .042, .078), (0, .002, .138), leather, .012, 4), box("gcap", (.024, .036, .006), (0, .002, .178), gloss, .0025), box("gb", (.006, .018, .012), (-.016, .0, .155), silver, .002))])
# hand brake
HB = Matrix.Translation((.0, .235, .515)) ; pivot["Handbrake"] = HB
hb = [tube("hb", [(0, .03, 0), (0, -.04, .012), (0, -.10, .024), (0, -.215, .040)], [.012, .011, .0125, .0145], leather, 14, oval=1.15), cyl("hbb", .0075, .016, (0, -.222, .041), chrome, (80, 0, 0), 18, .002), box("hbg", (.045, .14, .012), (0, -.02, -.012), rubber, .005)]
for o in hb: o.data.transform(HB)
add("Handbrake", *hb)
# pedals: gas on the right, brake in the middle, clutch on the left as seen by the driver
for nm, x, wd, ht, z in (("PedalGas", D - .115, .050, .125, .36), ("PedalBrake", D - .010, .080, .058, .405), ("PedalClutch", D + .115, .068, .058, .405)):
    pm = Matrix.Translation((x, -.86, .60)); pivot[nm] = pm
    o = [tube("arm", [(0, 0, 0), (0, .035, z - .60 + .10), (0, .075, z - .60)], .0075, hard, 8), box("pad", (wd, .014, ht), (0, .085, z - .60), rubber, .005, 2, (-28, 0, 0))]
    for k in range(4): o.append(box("gr", (wd * .82, .004, .0045), (0, .093 + (k - 1.5) * ht * .2 * math.sin(math.radians(28)) , z - .60 + (k - 1.5) * ht * .23), silver, .001, 1, (-28, 0, 0)))
    for a in o: a.data.transform(pm)
    add(nm, *o)
# ---- floor, firewall, seats
add(K, box("floor", (1.53, 1.71, .02), (0, .005, .322), carpet, 0), box("floor", (1.0, .11, .02), (0, -.905, .322), carpet, 0), box("floor", (1.0, .49, .02), (0, 1.095, .322), carpet, 0),
    box("fire2", (1.0, .02, .42), (0, -.868, .43), carpet, 0), box("fire", (1.0, .02, .30), (0, -.93, .37), carpet, 0), box("fire", (1.50, .02, .50), (0, -.93, .77), carpet, 0),
    box("kick", (.02, .22, .60), (-.755, -.75, .59), carpet, 0), box("kick", (.02, .22, .60), (.755, -.75, .59), carpet, 0), 
    box("kick", (.02, .08, .24), (-.755, -.895, .53), carpet, 0), box("kick", (.02, .08, .24), (.755, -.895, .53), carpet, 0),      # corner above the wheel hump
    box("foot", (1.0, .35, .02), (0, -.86, .37), carpet, 0, rot=(-32, 0, 0)))
def seat(x):
    c = box("sc", (.47, .50, .15), (x, .06, .475), fabric, .055, 5, (-7, 0, 0)); b = box("sb", (.455, .135, .56), (x, .37, .79), fabric, .05, 5, (-14, 0, 0))
    hd = box("sh", (.25, .085, .165), (x, .465, 1.145), fabric, .035, 4, (-8, 0, 0)); o = [c, b, hd]
    for s_ in (-1, 1):
        o += [box("sbol", (.085, .46, .105), (x + s_ * .195, .06, .545), fabric2, .038, 4, (-7, 0, 0)), box("sbb", (.085, .10, .46), (x + s_ * .188, .315, .79), fabric2, .038, 4, (-14, 0, 0)), cyl("post", .006, .10, (x + s_ * .05, .445, 1.05), chrome, (-8, 0, 0), 10)]
    o.append(box("base", (.42, .46, .14), (x, .08, .36), rubber, .02)); return o
add(K, *seat(D), *seat(-D))
add(K, box("rb", (1.30, .48, .16), (0, .95, .50), fabric, .055, 4, (-6, 0, 0)), box("rbb", (1.30, .13, .55), (0, 1.22, .80), fabric, .05, 4, (-18, 0, 0)))
# seat belt on the driver side B pillar
belt = [(-.655, .40, 1.17), (-.60, .30, 1.0), (-.48, .19, .80), (-.30, .10, .58)]
# ---- door furniture
for s_ in (-1, 1):
    add(K, box("arm", (.075, .46, .055), (s_ * .735, -.12, .735), soft, .02, 4), box("pull", (.018, .16, .022), (s_ * .724, -.36, .80), silver, .007, 3), box("inh", (.012, .085, .028), (s_ * .752, -.50, .885), chrome, .005, 3),
        cyl("spk", .075, .012, (s_ * .765, -.50, .50), rubber, (0, 90, 0), 28, .004), box("pocket", (.035, .55, .11), (s_ * .745, -.20, .44), hard, .015, 3))
    for k in range(4): add(K, box("win", (.018, .022, .008), (s_ * .728, -.24 + k * .032, .766), gloss, .002)) if s_ < 0 else None
    add(K, box("visor", (.33, .12, .012), (s_ * .35, -.215, 1.449), head, .005, 3, (13, 0, 0)))
    if s_ > 0: add(K, tube("grab", [(.545, -.05, 1.462), (.528, -.03, 1.44), (.528, .11, 1.44), (.545, .13, 1.462)], .008, head, 8))
add(K, box("dome", (.11, .15, .016), (0, -.12, 1.452), white, .006))
# rear-view mirror
MM = Matrix.Translation((0, -.505, 1.342)) @ Euler((math.radians(-6), 0, math.radians(20))).to_matrix().to_4x4()
add(K, *[ (o.data.transform(MM), o)[1] for o in (place(prism("mb", rounded(.236, .070, .026), .022, rubber, .007, 3), (0, -.008, 0)),)], tube("mst", [(0, -.52, 1.345), (0, -.545, 1.375), (0, -.52, 1.42)], .008, rubber, 8))

# ---- front pillar trim, lofted between the windscreen edge and the door glass edge
pfab = mat("k pilar", (.56, .54, .49), 0, .95); bump(pfab, P + "poly_wool_herringbone_diff.jpg", 7, .8)
pside = mat("k pilar2", (.40, .378, .34), 0, .6); bump(pside, P + "fabric_leather_02_diff.jpg", 16, .5)
nt_ = pfab.node_tree; bs_ = next(n for n in nt_.nodes if n.type == 'BSDF_PRINCIPLED')      # woven speckle that survives the bake
tc_ = nt_.nodes.new("ShaderNodeTexCoord"); nz_ = nt_.nodes.new("ShaderNodeTexNoise"); nz_.inputs['Scale'].default_value = 260; nz_.inputs['Detail'].default_value = 1
rp_ = nt_.nodes.new("ShaderNodeValToRGB"); rp_.color_ramp.elements[0].position = .38; rp_.color_ramp.elements[1].position = .62
rp_.color_ramp.elements[0].color = (.45, .432, .39, 1); rp_.color_ramp.elements[1].color = (.66, .638, .58, 1)
nt_.links.new(tc_.outputs['Object'], nz_.inputs['Vector']); nt_.links.new(nz_.outputs['Fac'], rp_.inputs[0]); nt_.links.new(rp_.outputs[0], bs_.inputs['Base Color'])

def islands(o):
    b = bmesh.new(); b.from_mesh(o.data); seen = set(); res = []
    for f in b.faces:
        if f in seen: continue
        st = [f]; fs = []; seen.add(f)
        while st:
            q = st.pop(); fs.append(q)
            for e in q.edges:
                for g in e.link_faces:
                    if g not in seen: seen.add(g); st.append(g)
        c = sum((q.calc_center_median() for q in fs), Vector()) / len(fs)
        res.append((c, o.material_slots[fs[0].material_index].material.name, [[v.co.copy() for v in q.verts] for q in fs]))
    b.free(); return res
glass_ = islands(bpy.data.objects["OuterGlass"])
windscreen = next(fs for c, m, fs in glass_ if c.y < -.3 and abs(c.x) < .1 and len(fs) > 800)
def doorglass(s_): return next(fs for c, m, fs in glass_ if c.x * s_ > .5 and c.y < .2 and len(fs) > 300)
def cut(polys, z):
    pts = []
    for poly in polys:
        for a_, b_ in zip(poly, poly[1:] + poly[:1]):
            if (a_.z - z) * (b_.z - z) < 0: pts.append(a_.lerp(b_, (z - a_.z) / (b_.z - a_.z)))
    return pts

ZS = [1.02 + .465 * i / 30 for i in range(31)]
def edges(s_):
    """Windscreen side edge and door glass front edge, sampled at the heights in ZS."""
    ws = doorglass(s_); A = []; B = []
    for z in ZS:
        a_ = [p for p in cut(windscreen, max(z, 1.085)) if p.x * s_ > 0]
        a_ = max(a_, key=lambda p: p.x * s_).copy() if a_ else Vector((s_ * .559, -.373, z))
        if z < 1.085: a_.y -= (1.085 - z) * .7; a_.z = z
        a_.z = z; A.append(a_)
        if z <= 1.35: b_ = min(cut(ws, z), key=lambda p: p.y).copy()
        else:
            k = (z - 1.35) / .105; b_ = Vector((s_ * (.625 - .05 * k), -.385 + .115 * k, z))
        b_.z = z; B.append(b_)
    for L in (A, B):
        for _ in range(3): L[1:-1] = [(L[i - 1] + 2 * L[i] + L[i + 1]) / 4 for i in range(1, len(L) - 1)]
    return A, B

# cross-section: u runs from the windscreen (0) to the door glass (1), h stands proud into the cabin
US = [-.04, .03, .10, .22, .38, .52, .62, .665, .685, .705, .74, .86, .95, 1.04]
HS = [.004, .017, .028, .037, .041, .039, .035, .033, .022, .031, .032, .025, .015, .004]
def lerp_tab(xs, ys, x):
    if x <= xs[0]: return ys[0]
    for i in range(1, len(xs)):
        if x <= xs[i]:
            k = (x - xs[i - 1]) / (xs[i] - xs[i - 1]); return ys[i - 1] + (ys[i] - ys[i - 1]) * k
    return ys[-1]
EYEV = Vector(EYE)
def pillar(s_):
    A, B = edges(s_); N = []
    for i in range(len(ZS)):
        axis = ((A[min(i + 1, 30)] + B[min(i + 1, 30)]) - (A[max(i - 1, 0)] + B[max(i - 1, 0)])).normalized()
        n = axis.cross((B[i] - A[i]).normalized()).normalized(); mid = (A[i] + B[i]) / 2
        if n.dot(Vector((0, .1, 1.15)) - mid) < 0: n = -n
        N.append(n)
    def base(u, z):
        i = min(29, max(0, int((z - ZS[0]) / (ZS[1] - ZS[0])))); k = (z - ZS[i]) / (ZS[i + 1] - ZS[i])
        a_ = A[i].lerp(A[i + 1], k); b_ = B[i].lerp(B[i + 1], k); n = N[i].lerp(N[i + 1], k).normalized()
        return a_.lerp(b_, u), n
    # how far each height has to come forward so the body never pokes through
    lift = []
    for z in ZS:
        need = 0
        for u, h in zip(US, HS):
            p, n = base(u, z); p += n * h; d = (p - EYEV).length
            hit = tree.ray_cast(EYEV, (p - EYEV).normalized(), d + .006)
            if hit[0] is not None: need = max(need, min(.03, d + .006 - hit[3]))
        lift.append(need)
    for _ in range(4): lift = [max(lift[i], (lift[max(i - 1, 0)] + 2 * lift[i] + lift[min(i + 1, 30)]) / 4) for i in range(31)]
    print("pillar", s_, "lift max", round(max(lift), 4))
    def surf(u, z, off=0.0):
        p, n = base(u, z); return p + n * (lerp_tab(US, HS, u) + lerp_tab(ZS, lift, z) + off)
    def normal(u, z):
        du = surf(u + .01, z) - surf(u - .01, z); dz = surf(u, min(z + .008, ZS[-1])) - surf(u, max(z - .008, ZS[0]))
        n = du.cross(dz).normalized(); return n if n.dot(base(u, z)[1]) > 0 else -n
    return surf, normal, base

def patch(name, surf, us, zs, material, inward, off=0.0):
    v = [surf(u, z, off) for z in zs for u in us]; q = len(us)
    f = [(a_ * q + k, a_ * q + k + 1, (a_ + 1) * q + k + 1, (a_ + 1) * q + k) for a_ in range(len(zs) - 1) for k in range(q - 1)]
    o = obj_from(name, v, f, material)
    if sum(p.normal.dot(inward) * p.area for p in o.data.polygons) < 0: o.data.flip_normals()
    return o

def words(t, size, material, surf, normal, u0, z0, s_, off):
    """Lettering wrapped onto the pillar; it runs up the right pillar and down the left so both read left to right."""
    cu = bpy.data.curves.new("t", 'FONT'); cu.body = t; cu.size = size; cu.align_x = 'CENTER'; cu.align_y = 'CENTER'; cu.resolution_u = 3
    cu.font = bpy.data.fonts.load(FONTS, check_existing=True)
    to = bpy.data.objects.new("t", cu); bpy.context.scene.collection.objects.link(to); o = evaluated(to); bpy.data.objects.remove(to)
    per_z = (surf(u0, z0 + .01) - surf(u0, z0 - .01)).length / .02; per_u = (surf(u0 + .05, z0) - surf(u0 - .05, z0)).length / .1
    for v in o.data.vertices:
        u = u0 - v.co.y / per_u; z = z0 - s_ * v.co.x / per_z; v.co = surf(u, z, off)
    o.data.materials.clear(); o.data.materials.append(material)
    if sum(p.normal.dot(normal(u0, z0)) for p in o.data.polygons) < 0: o.data.flip_normals()
    return o

# clear the lumpy shell out of both front corners
bm = bmesh.new(); bm.from_mesh(t.data); gone = []
for s_ in (-1, 1):
    A, B = edges(s_)
    for f in bm.faces:
        c = f.calc_center_median()
        if c.x * s_ < .45 or not 1.078 < c.z < 1.445: continue
        a_y = lerp_tab(ZS, [p.y for p in A], c.z); b_y = lerp_tab(ZS, [p.y for p in B], c.z)
        if a_y - .13 < c.y < b_y + .075: gone.append(f)
    for f in bm.faces:      # ragged shell ends around the mirror foot, all behind the corner trim
        c = f.calc_center_median()
        if c.x * s_ > .56 and 1.03 < c.z < 1.15 and -.90 < c.y < -.58: gone.append(f)
bmesh.ops.delete(bm, geom=list(set(gone)), context='FACES'); bm.to_mesh(t.data); bm.free()

def glass_loop(polys, i, j, k, start, way):
    """Closed outline of a pane in the (i, j) plane, laid back onto the glass along axis k."""
    pts = sorted({(round(v[i], 4), round(v[j], 4), v[k]) for p in polys for v in p})
    def half(seq):
        h = []
        for q in seq:
            while len(h) > 1 and (h[-1][0] - h[-2][0]) * (q[1] - h[-2][1]) - (h[-1][1] - h[-2][1]) * (q[0] - h[-2][0]) <= 0: h.pop()
            h.append(q)
        return h[:-1]
    hull = half(pts) + half(pts[::-1])
    pane = BVHTree.FromPolygons([v for p in polys for v in p], [list(range(n - len(p), n)) for p, n in zip(polys, __import__("itertools").accumulate(map(len, polys)))])
    loop = []
    for a_, b_ in zip(hull, hull[1:] + hull[:1]):
        n = max(1, int(math.hypot(b_[0] - a_[0], b_[1] - a_[1]) / .03))
        for m in range(n):
            u = a_[0] + (b_[0] - a_[0]) * m / n; w = a_[1] + (b_[1] - a_[1]) * m / n
            o = [0, 0, 0]; o[i] = u; o[j] = w; o[k] = start; d = [0, 0, 0]; d[k] = way
            hit = pane.ray_cast(Vector(o), Vector(d)); co = list(o); co[k] = hit[0][k] if hit[0] else a_[2] + (b_[2] - a_[2]) * m / n
            if not loop or (Vector(co) - loop[-1]).length > .008: loop.append(Vector(co))
    return loop
def reardoor(s_): return next(fs for c, m, fs in glass_ if c.x * s_ > .5 and .4 < c.y < 1.1 and len(fs) > 300)
rearpane = next(fs for c, m, fs in glass_ if c.y > 1.1 and abs(c.x) < .1)

# everything above the belt behind the front pillars is rebuilt below, so no ragged shell stays
def stale(c):
    if c.z < .96: return False
    if c.y > 1.05: return not (c.z > 1.465 and c.y < 1.12 and abs(c.x) < .45)
    return abs(c.x) > .45 and c.y > -.80
bm = bmesh.new(); bm.from_mesh(t.data)
for c_ in (.96,):
    bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, 0, c_), plane_no=(0, 0, 1))
bmesh.ops.delete(bm, geom=[f for f in bm.faces if stale(f.calc_center_median())], context='FACES')
bm.to_mesh(t.data); bm.free()

PIL = "Pilar"
ink = mat("Pillar trim", (.02, .019, .017), 0, .9)      # printed, kept out of the bake so it stays sharp
for s_ in (-1, 1):
    surf, normal, base = pillar(s_); inward = Vector((-s_, .6, .1)).normalized()
    zs = ZS
    add(PIL, patch("pilar", surf, US[:9], zs, pfab, inward), patch("pilar", surf, US[8:-1] + [1.09], zs, pside, inward))
    # rubber seals bed the trim against both panes
    add(PIL, tube("tube", [surf(-.03, z, .002) for z in ZS[2:]], .008, rubber, 10))
    add(PIL, tube("tube", [surf(1.035, z, .002) for z in ZS], .0075, rubber, 10))
    # weatherstrips round the door window, so no body paint shows past the trim
    loop = glass_loop(doorglass(s_), 1, 2, 0, s_ * .3, s_)
    add(PIL, tube("tube", [p + Vector((-s_ * .005, 0, 0)) for p in loop], .0125, rubber, 10, True))
    add(PIL, tube("tube", [surf(.685, z, .0015) for z in ZS[3:-2]], .0016, dark, 6))      # moulding split line
    # airbag tag and two trim clips
    add(PIL, patch("tag", surf, [.26 + .34 * i / 6 for i in range(7)], [1.245 + .108 * i / 10 for i in range(11)], light, inward, .0014))
    add(PIL, words("SRS AIRBAG", .018, ink, surf, normal, .43, 1.299, s_, .003))
    for z in (1.165, 1.395):
        c = surf(.36, z, .0005); n = normal(.36, z); q = n.to_track_quat('Z', 'Y').to_matrix().to_4x4()
        for r_, h_, m_ in ((.0085, .003, pside), (.0035, .0042, dark)):
            d = cyl("cap", r_, h_, (0, 0, 0), m_, seg=20, bevel=.0008); d.data.transform(Matrix.Translation(c) @ q); add(PIL, d)
    # corner trim at the mirror foot, with the tweeter
    sail = prism("sail", [(-1.01, .99), (-.565, .99), (-.578, 1.028), (-.69, 1.118), (-.735, 1.135), (-.90, 1.075), (-1.0, 1.035)], .022, hard, .007, 3)
    sail.data.transform(Matrix.Translation((s_ * .722, 0, 0)) @ Euler((0, 0, math.radians(90))).to_matrix().to_4x4()); add(PIL, sail)
    face = s_ * (.722 - .012); c = Vector((face, -.715, 1.048))
    add(PIL, cyl("cap", .031, .006, c, dark, (0, 90, 0), 36, .0015))
    add(PIL, tube("ring", [c + Vector((-s_ * .003, math.cos(i / 36 * 6.2832) * .031, math.sin(i / 36 * 6.2832) * .031)) for i in range(36)], .0032, silver, 8, True))
    for row in range(-7, 8):
        for col in range(-7, 8):
            y = (col + .5 * (row % 2)) * .0062; z = row * .0054
            if y * y + z * z < .0255 ** 2: add(PIL, cyl("cap", .0019, .0016, c + Vector((-s_ * .0036, y, z)), hard, (0, 90, 0), 8))

# ---- the greenhouse behind the front pillars: one smooth wall per side, the rear window surround and seals
from mathutils.geometry import delaunay_2d_cdt
import numpy as np
def tucked(v):
    """Pull a point back inside the body if the skin is in front of it."""
    a_ = Vector((0, v.y, min(max(v.z, .9), 1.25))); d = v - a_; h = tree.ray_cast(a_, d.normalized(), d.length + .006)
    return a_ + d.normalized() * (h[3] - .008) if h[0] is not None and h[3] < d.length + .006 else v
def facing(o, centre):
    if sum(p.normal.dot(centre - p.center) * p.area for p in o.data.polygons) < 0: o.data.flip_normals()
def within(q, poly):
    inside = False
    for a_, b_ in zip(poly, poly[1:] + poly[:1]):
        if (a_[1] > q[1]) != (b_[1] > q[1]) and q[0] < a_[0] + (q[1] - a_[1]) / (b_[1] - a_[1]) * (b_[0] - a_[0]): inside = not inside
    return inside
def near(q, poly):
    best = 9
    for a_, b_ in zip(poly, poly[1:] + poly[:1]):
        ax, ay = b_[0] - a_[0], b_[1] - a_[1]; L = ax * ax + ay * ay
        k = max(0, min(1, ((q[0] - a_[0]) * ax + (q[1] - a_[1]) * ay) / L)) if L else 0
        best = min(best, math.hypot(q[0] - a_[0] - ax * k, q[1] - a_[1] - ay * k))
    return best
def dense(poly, step=.04):
    out_ = []
    for a_, b_ in zip(poly, poly[1:] + poly[:1]):
        n = max(1, int(math.hypot(b_[0] - a_[0], b_[1] - a_[1]) / step))
        out_ += [(a_[0] + (b_[0] - a_[0]) * m / n, a_[1] + (b_[1] - a_[1]) * m / n) for m in range(n)]
    return out_

rw = glass_loop(rearpane, 0, 2, 1, .6, 1)
def reveal(loop_, out_, edge_):
    mid = sum(loop_, Vector()) / len(loop_); v = []
    for p in loop_:
        inw = mid - p; inw -= out_.normalized() * inw.dot(out_.normalized())
        q = p + out_ + inw.normalized() * .018
        if abs(out_.x) > 0:
            h = tree.ray_cast(Vector((math.copysign(.3, q.x), q.y, q.z)), Vector((math.copysign(1, q.x), 0, 0)), 1.0)
            if h[0] and abs(h[0].x) > .55: q.x = math.copysign(min(abs(q.x), abs(h[0].x) - .008), q.x)
        v += [edge_(p), p - out_.normalized() * .006, q]      # trim edge -> glass -> skin
    n = len(loop_); o = obj_from("reveal", v, [(i * 3 + k, i * 3 + k + 1, (i + 1) % n * 3 + k + 1, (i + 1) % n * 3 + k) for i in range(n) for k in range(2)], rubber)
    bm = bmesh.new(); bm.from_mesh(o.data)      # seen from inside the car, so every face looks at the middle of the opening
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if sum(f.normal.dot(mid - f.calc_center_median()) for f in bm.faces) < 0: bmesh.ops.reverse_faces(bm, faces=bm.faces[:])
    bm.to_mesh(o.data); bm.free(); smooth(o, 60); return o
for s_ in (-1, 1):
    A, B = edges(s_)
    front = glass_loop(doorglass(s_), 1, 2, 0, s_ * .3, s_); back = glass_loop(reardoor(s_), 1, 2, 0, s_ * .3, s_)
    side_pts = sorted((p for p in rw if p.x * s_ > .45), key=lambda p: p.z)
    zz_ = [p.z for p in side_pts]
    yr = lambda z: lerp_tab(zz_, [p.y for p in side_pts], z); xr = lambda z: lerp_tab(zz_, [abs(p.x) for p in side_pts], z)
    G = np.array([(v.y, v.z, v.x * s_) for poly in doorglass(s_) + reardoor(s_) for v in poly])
    M_ = lambda y, z: np.stack([np.ones_like(y), y, z, y * y, z * z, y * z], axis=-1)
    fit = np.linalg.lstsq(M_(G[:, 0], G[:, 1]), G[:, 2], rcond=None)[0]
    def side_x(y, z):
        zc = min(max(z, 1.02), 1.40); x = float(M_(np.float64(min(y, 1.0)), np.float64(zc)) @ fit)
        if y > 1.0: x += (xr(zc) - x) * min(1, (y - 1.0) / max(.05, yr(zc) - 1.0)) ** 1.5
        if z > 1.40: x += (.43 - x) * min(1, (z - 1.40) / .092) ** 1.6
        if z < 1.02: x -= (1.02 - z) * .55
        if z < 1.075 and -.90 < y < 1.10: x = min(x, lerp_tab(*door_x[s_], y) - .022 + .013)      # just inside the door card
        return s_ * (x - .013)
    by = lambda z: lerp_tab(ZS, [p.y for p in B], z)
    outer = [(by(1.02) - .06, 1.012), (by(1.08) - .045, 1.08), (by(1.2) - .045, 1.2), (by(1.35) - .045, 1.35), (by(1.41) - .05, 1.42), (by(1.47) - .05, 1.492),
             (1.16, 1.492)] + [(yr(z) + .02, z) for z in (1.44, 1.38, 1.30, 1.22, 1.14, 1.08)] + [(yr(1.08) + .02, .955), (1.10, .955), (1.08, 1.012)]
    loops = [dense(outer), [(p.y, p.z) for p in front], [(p.y, p.z) for p in back]]
    pts = [q for L in loops for q in L]; es = []; base_ = 0
    for L in loops:
        es += [(base_ + m, base_ + (m + 1) % len(L)) for m in range(len(L))]; base_ += len(L)
    y_ = -.95
    while y_ < 1.6:
        z_ = .97
        while z_ < 1.49:
            q = (y_, z_)
            if within(q, loops[0]) and not within(q, loops[1]) and not within(q, loops[2]) and min(near(q, L) for L in loops) > .018: pts.append(q)
            z_ += .033
        y_ += .045
    res = delaunay_2d_cdt([Vector(q) for q in pts], es, [], 0, 1e-6)
    V2, F = res[0], res[2]
    keep = []
    for f_ in F:
        c = (sum(V2[m].x for m in f_) / 3, sum(V2[m].y for m in f_) / 3)
        if within(c, loops[0]) and not within(c, loops[1]) and not within(c, loops[2]): keep.append(list(f_))
    used = sorted({m for f_ in keep for m in f_}); at = {m: n for n, m in enumerate(used)}
    wall = obj_from("wall", [tucked(Vector((side_x(V2[m].x, V2[m].y), V2[m].x, V2[m].y))) for m in used], [[at[m] for m in f_] for f_ in keep], light)
    facing(wall, Vector((0, .35, 1.15))); smooth(wall, 60); add(PIL, wall)
    ys_ = [by(1.47) - .05 + (1.17 - by(1.47) + .05) * i / 20 for i in range(21)]
    v = []; f = []
    for y in ys_: v += [(side_x(y, 1.47) + s_ * .001, y, 1.47), (side_x(y, 1.492), y, 1.492), (s_ * .385, y, 1.522)]
    for i in range(20):
        for k in range(2): f.append((i * 3 + k, i * 3 + k + 1, i * 3 + k + 4, i * 3 + k + 3))
    o = obj_from("cant", v, f, light); facing(o, Vector((0, .35, 1.15))); smooth(o, 60); add(PIL, o)
    # lower quarter trim behind the rear door, its foot following the wheel hump
    yc_, zc_ = 1.23, .33
    for w in bpy.data.objects:
        if w.name.startswith("Wheel") and w.location.y > 0: yc_, zc_ = w.location.y, w.location.z
    v = []; f = []; n = 28
    for i in range(n + 1):
        y = .83 + .77 * i / n; low_ = zc_ + math.sqrt(max(0, .345 ** 2 - (y - yc_) ** 2)) if abs(y - yc_) < .345 else .33
        for k in range(5):
            z = low_ + (.975 - low_) * k / 4
            h = tree.ray_cast(Vector((s_ * .30, y, max(z, .62))), Vector((s_, 0, 0)), 1.0)
            v.append((s_ * min(.764 if k == 0 else .772, (abs(h[0].x) - .03) if h[0] else .72), y, z))
    for i in range(n):
        for k in range(4): f.append((i * 5 + k, i * 5 + k + 1, i * 5 + k + 6, i * 5 + k + 5))
    o = obj_from("quarter", v, f, light); facing(o, Vector((0, 1.2, .8))); smooth(o, 60); add(PIL, o)
    print("wall", s_, len(keep), "faces")
    add(PIL, tube("tube", [p + Vector((-s_ * .005, 0, 0)) for p in back], .0125, rubber, 10, True))
    for loop_ in (front, back):
        add(PIL, reveal(loop_, Vector((s_ * .03, 0, 0)), lambda p: tucked(Vector((side_x(p.y, p.z), p.y, p.z)))))
    # seat-belt anchor on the centre pillar
    near_ = lambda L: [p.y for p in L if abs(p.z - 1.19) < .05]
    ym = (max(near_(front)) + min(near_(back))) / 2
    add(PIL, box("cap", (.018, .05, .085), (side_x(ym, 1.19) - s_ * .012, ym, 1.19), hard, .008, 3))

# windscreen header: closes the strip between the glass and the roof lining
top_ = sorted((p for p in glass_loop(windscreen, 0, 2, 1, -.9, 1) if p.z > 1.40 and abs(p.x) < .53), key=lambda p: p.x)
xs_ = [p.x for p in top_]
top_ = [Vector((x, lerp_tab(xs_, [p.y for p in top_], x), min(lerp_tab(xs_, [p.z for p in top_], x), 1.47))) for x in (-.51 + 1.02 * i / 24 for i in range(25))]
v = []; f = []
for q in top_: v += [(q.x, q.y + .004, q.z - .012), (q.x * .99, q.y + .045, q.z + .012), (q.x * .96, q.y + .13, q.z + .045)]
for i in range(24):
    for k in range(2): f.append((i * 3 + k, i * 3 + k + 1, i * 3 + k + 4, i * 3 + k + 3))
o = obj_from("header", v, f, head); facing(o, Vector((0, .2, 1.1))); smooth(o, 60); add(PIL, o)

# rear window: header above, pillars beside, sill below, all from the outline of the pane
clamp01 = lambda x: max(0, min(1, x))
rows = []
for p in rw:
    s_ = 1 if p.x > 0 else -1
    side_ = Vector((s_ * min(abs(p.x) + .012, .66), p.y - .055, p.z)); top = Vector((p.x * .9, p.y - .12, 1.492)); low = Vector((p.x * 1.02, p.y - .14, .985))
    q = side_.lerp(top, clamp01((p.z - 1.36) / .07)).lerp(low, clamp01((1.16 - p.z) / .07))
    start = p + Vector((0, -.004, 0)); q = tucked(q); rows.append((start, tucked(start.lerp(q, .5) + Vector((0, -.008, 0))), q))
v = [c for r in rows for c in r]; n = len(rows)
f = [(a_ * 3 + k, a_ * 3 + k + 1, ((a_ + 1) % n) * 3 + k + 1, ((a_ + 1) % n) * 3 + k) for a_ in range(n) for k in range(2)]
o = obj_from("surround", v, f, light)
facing(o, Vector((0, .5, 1.15))); smooth(o, 60); add(PIL, o)
add(PIL, tube("tube", [p + Vector((0, -.008, 0)) for p in rw], .0125, rubber, 10, True))
add(PIL, reveal(rw, Vector((0, .03, 0)), lambda p: tucked(p + Vector((0, -.004, 0)))))
add(PIL, box("shelf", (1.20, .30, .022), (0, 1.34, .975), hard, .008, 2))

# wheel humps inside the cabin, just outside the dark liners of the body
for w in [o for o in bpy.data.objects if o.name.startswith("Wheel")]:
    s_ = 1 if w.location.x > 0 else -1; yc, zc = w.location.y, w.location.z; R = .362
    angs = [math.radians(180 * m / 24) for m in range(25)]
    v = [(s_ * x, yc + R * math.cos(a_), zc + R * math.sin(a_)) for a_ in angs for x in (.50, .765)]
    f = [(2 * m, 2 * m + 1, 2 * m + 3, 2 * m + 2) for m in range(24)]
    hub = len(v); v.append((s_ * .50, yc, zc)); f += [(hub, 2 * m, 2 * m + 2) for m in range(24)]
    o = obj_from("hump", v, f, carpet)
    bm = bmesh.new(); bm.from_mesh(o.data)
    bmesh.ops.reverse_faces(bm, faces=[q for q in bm.faces if (q.normal.dot(q.calc_center_median() - Vector((s_ * .63, yc, zc))) < 0 if abs(q.normal.x) < .9 else q.normal.x * s_ > 0)])
    bm.to_mesh(o.data); bm.free(); add(PIL, o)

# nothing overhead may reach through the roof
through = {}
for o in [o for objs in parts.values() for o in objs]:
    for v in o.data.vertices:
        if v.co.z < 1.40: continue
        a_ = Vector((0, v.co.y, 1.18)); d = v.co - a_; h = tree.ray_cast(a_, d.normalized(), d.length + .004)
        if h[0] is not None and h[3] < d.length + .004:
            v.co = a_ + d.normalized() * (h[3] - .008); n_ = o.name.split(".")[0]; through[n_] = through.get(n_, 0) + 1
print("pushed under the roof", through)

# ---- fuse, unwrap once, bake light, split again
# Big flat panels are cut finely so the parts that stick out of the body can be trimmed after baking.
for o in parts[K]:
    if o.name.split(".")[0] in ("floor", "fire2", "fire", "kick", "foot"):
        b_ = bmesh.new(); b_.from_mesh(o.data); bmesh.ops.subdivide_edges(b_, edges=[e for e in b_.edges if e.calc_length() > .15], cuts=11, use_grid_fill=True); b_.to_mesh(o.data); b_.free()
allp = []; ids = {}
for i, (nm, objs) in enumerate(parts.items()):
    for o in objs:
        if o.name.split(".")[0] in ("hub", "hubb", "kn", "rim", "spi", "sp", "lo", "arm", "sc", "sb", "sh", "sbol", "sbb", "rb", "rbb", "knob", "shroud", "grip", "tube", "ring", "vr", "vw", "emb", "stitch", "st", "sr", "hb", "cup", "mb", "grab", "mst", "console", "binlow", "bez", "glove", "knee", "hvac", "visor", "ball", "col", "rod", "cap", "cr"): smooth(o, 42)
    j = join(objs, nm); a = j.data.attributes.new("part", 'INT', 'FACE'); a.data.foreach_set("value", [i] * len(j.data.polygons)); ids[i] = nm; allp.append(j)
    print("part", nm, tris(j))
for o in list(meshes()):
    if o not in allp: o.hide_render = True
for o in bpy.data.objects:
    if o.name.startswith(("Body", "Wheel")): o.hide_render = False
whole = join(allp, "Everything"); unwrap(whole, .0025, 55)
# give the dashboard more texels than the headliner, seats and floor
low = {soft.name: 1.5, hard.name: 1.15, head.name: .45, fabric.name: .5, fabric2.name: .55, carpet.name: .25, dark.name: .35, light.name: .9, white.name: 1.6, leather.name: 1.5, pfab.name: 2.4, pside.name: 2.0}
uv = whole.data.uv_layers["RK"].data
for p in whole.data.polygons:
    k = low.get(whole.material_slots[p.material_index].material.name, 1)
    if p.center.y > .6: k *= .5
    for l in p.loop_indices: uv[l].uv = uv[l].uv * k
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.select_all(action='SELECT')
bpy.ops.uv.pack_islands(rotate=False, scale=True, margin=.0018, shape_method='AABB'); bpy.ops.object.mode_set(mode='OBJECT')
drop_uv(whole)
bpy.ops.wm.save_as_mainfile(filepath=WORK + "/alto_int.blend")
sky(1.75, (1, .985, .96))
g = box("ground", (30, 30, .02), (0, 0, -.02), mat("ground", (.2, .2, .19), 0, 1), 0)
sz = 1024 if "draft" in args() else 2048
bake(whole, OUT + "/Models/Cabin.jpg", 'COMBINED', sz, 48 if sz == 1024 else 160, 5, quality=93)
metals = {chrome.name, gloss.name, rear.name, ink.name}
baked = mat("Cabin baked", (1, 1, 1), 0, .72, map="Cabin.jpg", mode="baked")
for i, s in enumerate(whole.material_slots):
    if s.material.name not in metals: whole.data.materials[i] = baked
bm = bmesh.new(); bm.from_mesh(whole.data); lay_ = bm.faces.layers.int["part"]; out = []; piv = {}
# Drop cabin faces that reach through the outer skin; they would show from outside the car.
def outside(co):
    s_ = 1 if co.x > 0 else -1
    if abs(co.x) < .45: return False
    h = tree.ray_cast(Vector((s_ * 1.4, co.y, co.z)), Vector((-s_, 0, 0)), 1.4)
    if h[0] is None or co.y > -.85 and abs(h[0].x) < .62: return abs(co.x) > .80
    return abs(co.x) > abs(h[0].x) - .006
# Near the windscreen foot the parts are pushed in instead of cut, so the dashboard corners stay closed.
moved = 0
for v in {v for f in bm.faces if ids[f[lay_]] == K for v in f.verts if v.co.y < -.62 and v.co.z > .80}:
    if not outside(v.co): continue
    s_ = 1 if v.co.x > 0 else -1; h = tree.ray_cast(Vector((s_ * 1.4, v.co.y, v.co.z)), Vector((-s_, 0, 0)), 1.4)
    lim = abs(h[0].x) - .012 if h[0] is not None and abs(h[0].x) > .55 else .79 if v.co.y > -.85 else 0
    if lim and abs(v.co.x) - lim < .16: v.co.x = s_ * lim; moved += 1
print("pushed in", moved)
poke = [f for f in bm.faces if ids[f[lay_]] == K and outside(f.calc_center_median())]
print("trimmed", len(poke)); bmesh.ops.delete(bm, geom=poke, context='FACES')
for i, nm in ids.items():
    b = bm.copy(); la = b.faces.layers.int["part"]; bmesh.ops.delete(b, geom=[f for f in b.faces if f[la] != i], context='FACES')
    o = finish_bm(nm, b, None); [o.data.materials.append(s.material) for s in whole.material_slots]
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o; bpy.ops.object.material_slot_remove_unused()
    M = pivot.get(nm)
    if M:
        o.data.transform(M.inverted()); o.location = M.to_translation(); e = M.to_euler(); piv[nm] = [round(math.degrees(e.x), 3), 0, 0]
    out.append(o)
bm.free(); bpy.data.objects.remove(whole)
# instrument face, screen and mirror quads carry their own textures
def quad(nm, w_, h_, M, material):
    if "Mirror" in nm:
        pts = rounded(w_, h_, h_ * .36, 6); o = obj_from(nm, [(x, 0, z) for x, z in pts], [tuple(range(len(pts)))], material); u = o.data.uv_layers.new(name="RK")
        for l in o.data.polygons[0].loop_indices: x, z = pts[o.data.loops[l].vertex_index]; u.data[l].uv = (.5 - x / w_, .5 + z / h_)
        if o.data.polygons[0].normal.y < 0: o.data.flip_normals()
        e = M.to_euler(); o.location = M.to_translation(); piv[nm] = [round(math.degrees(e.x), 3), round(-math.degrees(e.z), 3), 0]; out.append(o); return o
    o = obj_from(nm, [(-w_ / 2, 0, -h_ / 2), (w_ / 2, 0, -h_ / 2), (w_ / 2, 0, h_ / 2), (-w_ / 2, 0, h_ / 2)], [(0, 3, 2, 1)] if False else [(0, 1, 2, 3)], material); u = o.data.uv_layers.new(name="RK")
    for l, c in zip(o.data.polygons[0].loop_indices, ((1, 0), (0, 0), (0, 1), (1, 1))): u.data[l].uv = c
    if o.data.polygons[0].normal.y < 0: o.data.flip_normals()
    e = M.to_euler(); o.location = M.to_translation(); piv[nm] = [round(math.degrees(e.x), 3), round(-math.degrees(e.z), 3), 0]; out.append(o); return o
face = mat("Instrument panel", (1, 1, 1), 0, .5, map="Cluster.png", mode="unlit"); scr = mat("Screen", (1, 1, 1), 0, .5, map="Screen.png", mode="unlit")
glassm = mat("Rear-view mirror", (1, 1, 1), 0, .1, mode="unlit")
quad("InstrumentPanel", .366, .122, cl, face)
quad("CentreScreen", .222, .102, Matrix.Translation((.005, -.6255, .934)) @ Euler((math.radians(-6), 0, 0)).to_matrix().to_4x4(), scr)
quad("MirrorCentre", .214, .055, MM @ Matrix.Translation((0, .0046, 0)), glassm)
quad("MirrorRight", .172, .092, Matrix.Translation((-.836, -.586, 1.113)) @ Euler((0, 0, math.radians(-8))).to_matrix().to_4x4(), glassm)
quad("MirrorLeft", .172, .092, Matrix.Translation((.836, -.586, 1.113)) @ Euler((0, 0, math.radians(8))).to_matrix().to_4x4(), glassm)
needle = mat("Needle", (1, .16, .05), 0, .5, mode="unlit")
for nm, sx in (("RpmNeedle", 1), ("SpeedNeedle", -1)):
    n = prism(nm, [(-.0016, -.010), (.0016, -.010), (.0007, .044), (-.0007, .044)], .0012, needle, 0); hubc = cyl("nh", .0078, .004, (0, .0006, 0), gloss, (90, 0, 0), 20, .001)
    n = join([n, hubc], nm); M = cl @ Matrix.Translation((sx * .098, .0045, -.004)); n.location = M.to_translation(); piv[nm] = [12, 0, 0]; out.append(n)
eye = bpy.data.objects.new("DriverEye", None); bpy.context.scene.collection.objects.link(eye); eye.location = EYE
export("Cabin", out + [eye], extra=dict(pivots=piv))
if "look" in args():
    for o in bpy.data.objects:
        if o.name in ("GateAuto", "LeverAuto"): o.hide_render = True
    im = baked.node_tree; b = next(n for n in im.nodes if n.type == 'BSDF_PRINCIPLED'); t = im.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(OUT + "/Models/Cabin.jpg"); im.links.new(t.outputs[0], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = 1; b.inputs['Base Color'].default_value = (0, 0, 0, 1)
    for o in out:
        if o.name in piv:
            e = piv[o.name]; o.rotation_euler = [math.radians(e[0]), 0, -math.radians(e[1])]
    for nm in ("OuterGlass",): bpy.data.objects[nm].hide_render = True
    for f_, m_ in (("Cluster.png", face), ("Screen.png", scr)):
        if os.path.exists(OUT + "/Models/" + f_):
            nt = m_.node_tree; b = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'); t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(OUT + "/Models/" + f_); nt.links.new(t.outputs[0], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = 1; b.inputs['Base Color'].default_value = (0, 0, 0, 1)
    sky(1, rot=40)
    render(WORK + "/int0.png", EYE, (EYE[0], EYE[1] - 1, EYE[2] - .07), 100, 1280, 720, 24)
    render(WORK + "/int1.png", EYE, (EYE[0] - .55, EYE[1] - .5, EYE[2] - .22), 80, 1280, 720, 24)
