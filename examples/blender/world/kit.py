"""Small hard-surface modelling kit for the Blender scripts in this folder.
Blender axes match the game: X right, Y forward, Z up, 1 unit = 1 m."""
import bpy, bmesh, math, os
from mathutils import Vector, Matrix

HERE = os.path.dirname(os.path.abspath(__file__))
CACHE = os.environ.get("ART_CACHE", os.path.join(HERE, ".cache"))


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def material(name, color=(0.8, 0.8, 0.8), rough=0.5, metal=0.0, **extra):
    m = bpy.data.materials.get(name)
    if m: return m
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*color, 1)
    b.inputs["Roughness"].default_value = rough
    b.inputs["Metallic"].default_value = metal
    if "alpha" in extra: b.inputs["Alpha"].default_value = extra["alpha"]
    if "emission" in extra:
        b.inputs["Emission Color"].default_value = (*extra["emission"], 1)
        b.inputs["Emission Strength"].default_value = extra.get("strength", 1)
    m.diffuse_color = (*color, 1)
    return m


def obj(name, bm, mat=None):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(o)
    if mat: me.materials.append(mat)
    return o


# ---- 2D outlines -----------------------------------------------------------
def area(p): return sum(p[i-1][0]*p[i][1]-p[i][0]*p[i-1][1] for i in range(len(p)))/2


def fillet(pts, r, seg=5):
    """Round every corner. r is a number or one radius per point."""
    out, n = [], len(pts)
    for i in range(n):
        a, b, c = Vector(pts[i-1]), Vector(pts[i]), Vector(pts[(i+1) % n])
        rad = r[i] if isinstance(r, (list, tuple)) else r
        u, v = (a-b).normalized(), (c-b).normalized()
        ang = u.angle(v)
        if rad <= 0 or ang > math.pi-0.02: out.append(tuple(b)); continue
        d = min(rad/math.tan(ang/2), (a-b).length*0.49, (c-b).length*0.49)
        rad = d*math.tan(ang/2)
        center = b+(u+v).normalized()*(rad/math.sin(ang/2))
        s, e = b+u*d-center, b+v*d-center
        sweep = math.atan2(s.x*e.y-s.y*e.x, s.dot(e))
        for k in range(seg+1):
            t = sweep*k/seg
            out.append((center.x+s.x*math.cos(t)-s.y*math.sin(t), center.y+s.x*math.sin(t)+s.y*math.cos(t)))
    return out


def grow(pts, d):
    """Offset an outline outwards (negative: inwards), keeping the point count."""
    sign, out, n = (1 if area(pts) > 0 else -1), [], len(pts)
    for i in range(n):
        a, b, c = Vector(pts[i-1]), Vector(pts[i]), Vector(pts[(i+1) % n])
        e1, e2 = (b-a).normalized(), (c-b).normalized()
        n1, n2 = Vector((e1.y, -e1.x))*sign, Vector((e2.y, -e2.x))*sign
        m = (n1+n2).normalized()
        out.append(tuple(b+m*(d/max(0.35, m.dot(n1)))))
    return out


def rect(x0, y0, x1, y1): return [(x0, y0), (x1, y0), (x1, y1), (x0, y1)]


# ---- Solids ----------------------------------------------------------------
def place(axis, p, t):
    return {"x": (t, p[0], p[1]), "y": (p[0], t, p[1]), "z": (p[0], p[1], t)}[axis]


def loft(name, axis, rings, mat=None):
    """rings: list of (position along axis, outline); all outlines have the same point count."""
    bm = bmesh.new()
    loops = [[bm.verts.new(place(axis, p, t)) for p in pts] for t, pts in rings]
    n = len(loops[0])
    for a, b in zip(loops, loops[1:]):
        for i in range(n): bm.faces.new((a[i-1], a[i], b[i], b[i-1]))
    bm.faces.new(loops[0]); bm.faces.new(loops[-1])
    return obj(name, bm, mat)


def prism(name, axis, outline, lo, hi, mat=None): return loft(name, axis, [(lo, outline), (hi, outline)], mat)


def slab(name, axis, outline, lo, hi, r, mat=None, seg=2):
    """Prism with rounded rims."""
    steps = [(r*(1-math.cos(t)), -r*(1-math.sin(t))) for t in (math.pi/2*k/seg for k in range(seg+1))]
    rings = [(lo+d, grow(outline, g)) for d, g in steps] + [(hi-d, grow(outline, g)) for d, g in reversed(steps)]
    return loft(name, axis, rings, mat)


def box(name, lo, hi, mat=None, r=0.0, seg=2):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1)
    s = [hi[i]-lo[i] for i in range(3)]; c = [(hi[i]+lo[i])/2 for i in range(3)]
    for v in bm.verts: v.co = Vector((v.co.x*s[0]+c[0], v.co.y*s[1]+c[1], v.co.z*s[2]+c[2]))
    if r: bmesh.ops.bevel(bm, geom=bm.edges[:], offset=min(r, min(s)*0.45), segments=seg, affect="EDGES", profile=0.5)
    return obj(name, bm, mat)


def tube(name, path, r, mat=None, sides=8, closed=False):
    """Round bar along a list of 3D points."""
    bm = bmesh.new(); pts = [Vector(p) for p in path]; loops = []; n = len(pts); up = None
    for i, p in enumerate(pts):
        prev = pts[i-1] if i or closed else p
        nxt = pts[(i+1) % n] if i < n-1 or closed else p
        d = (nxt-prev).normalized()
        if up is None: up = d.orthogonal().normalized()
        up = (up-d*up.dot(d)).normalized(); side = d.cross(up)
        rad = r[i] if isinstance(r, (list, tuple)) else r
        loops.append([bm.verts.new(p+(up*math.cos(a)+side*math.sin(a))*rad) for a in (2*math.pi*k/sides for k in range(sides))])
    pairs = list(zip(loops, loops[1:]))+([(loops[-1], loops[0])] if closed else [])
    for a, b in pairs:
        for i in range(sides): bm.faces.new((a[i-1], a[i], b[i], b[i-1]))
    if not closed: bm.faces.new(loops[0]); bm.faces.new(loops[-1])
    return obj(name, bm, mat)


def lathe(name, profile, mat=None, seg=32, axis="x", center=(0, 0, 0), closed=True):
    """profile: list of (radius, position along axis)."""
    bm = bmesh.new(); loops = []
    for k in range(seg):
        a = 2*math.pi*k/seg; ring = []
        for r, t in profile:
            c, s = r*math.cos(a), r*math.sin(a)
            v = {"x": (t, c, s), "y": (c, t, s), "z": (c, s, t)}[axis]
            ring.append(bm.verts.new(Vector(v)+Vector(center)))
        loops.append(ring)
    n = len(profile)
    for k in range(seg):
        a, b = loops[k-1], loops[k]
        for i in range(0 if closed else 1, n): bm.faces.new((a[i-1], a[i], b[i], b[i-1]))
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    return obj(name, bm, mat)


def text(name, body, size, mat, depth=0.004, matrix=None, font=None, align="CENTER"):
    c = bpy.data.curves.new(name, "FONT"); c.body = body; c.size = size; c.extrude = depth/2
    c.align_x = align; c.align_y = "CENTER"; c.resolution_u = 3
    if font: c.font = bpy.data.fonts.load(font, check_existing=True)
    o = bpy.data.objects.new(name, c); bpy.context.scene.collection.objects.link(o)
    if matrix: o.matrix_world = matrix
    bpy.context.view_layer.update()
    me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    me.transform(o.matrix_world); bpy.data.objects.remove(o)
    r = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(r)
    me.materials.clear(); me.materials.append(mat)
    return r


# ---- Operations ------------------------------------------------------------
def apply(o):
    dg = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new_from_object(o.evaluated_get(dg))
    old = o.data; o.modifiers.clear(); o.data = me
    if old.users == 0: bpy.data.meshes.remove(old)


def boolean(a, b, op="DIFFERENCE", keep=False):
    m = a.modifiers.new("b", "BOOLEAN"); m.object = b; m.operation = op; m.solver = "MANIFOLD"
    bpy.context.view_layer.update()
    before = len(a.data.polygons); apply(a)
    if not keep: bpy.data.objects.remove(b)
    mm = a.data.materials
    if len(mm) and None in mm[:]:  # Cut faces take the material of the body.
        empty = {i for i, x in enumerate(mm) if x is None}
        for p in a.data.polygons:
            if p.material_index in empty: p.material_index = 0
        for i in sorted(empty, reverse=True): mm.pop(index=i)
    if len(a.data.polygons) == 0: print("EMPTY BOOLEAN", a.name, op, before)
    return a


def copy(o, name=None, mat=None):
    c = o.copy(); c.data = o.data.copy(); c.name = name or o.name
    bpy.context.scene.collection.objects.link(c)
    if mat: c.data.materials.clear(); c.data.materials.append(mat)
    return c


def mirror(o):
    """Returns a copy mirrored across X."""
    c = copy(o); c.data.transform(Matrix.Scale(-1, 4, (1, 0, 0))); c.data.flip_normals()
    return c


def move(o, x=0, y=0, z=0, rot=None, pivot=(0, 0, 0)):
    m = Matrix.Translation((x, y, z))
    if rot: m = m @ Matrix.Translation(pivot) @ Matrix.Rotation(math.radians(rot[0]), 4, rot[1]) @ Matrix.Translation(-Vector(pivot))
    o.data.transform(m); return o


def warp(o, f):
    for v in o.data.vertices: v.co = f(v.co)
    return o


def slice_mesh(o, axis, values):
    bm = bmesh.new(); bm.from_mesh(o.data); n = Vector([axis == a for a in "xyz"])
    for t in values:
        bmesh.ops.bisect_plane(bm, geom=bm.verts[:]+bm.edges[:]+bm.faces[:], plane_co=n*t, plane_no=n, dist=1e-5)
    bm.to_mesh(o.data); bm.free(); return o


def join(name, objs):
    objs = [o for o in objs if o]
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.join(); o = objs[0]; o.name = name; o.data.name = name
    return o


def smooth(o, angle=32):
    bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active = o
    bpy.ops.object.shade_smooth_by_angle(angle=math.radians(angle)); return o


def tidy(o, dist=2e-4):
    bm = bmesh.new(); bm.from_mesh(o.data)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=dist)
    bmesh.ops.dissolve_degenerate(bm, edges=bm.edges, dist=dist)
    bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4])
    bm.to_mesh(o.data); bm.free(); return o


def tris(o): return sum(len(p.vertices)-2 for p in o.data.polygons)


# ---- Preview and export ----------------------------------------------------
def studio(hdri, strength=1.0):
    s = bpy.context.scene
    w = bpy.data.worlds.new("w"); s.world = w; w.use_nodes = True
    n = w.node_tree; e = n.nodes.new("ShaderNodeTexEnvironment"); e.image = bpy.data.images.load(hdri)
    n.links.new(e.outputs[0], n.nodes["Background"].inputs[0]); n.nodes["Background"].inputs[1].default_value = strength
    s.view_settings.view_transform = "AgX"; s.render.film_transparent = False


def cycles(samples):
    s = bpy.context.scene; s.render.engine = "CYCLES"; s.cycles.samples = samples; s.cycles.use_denoising = True
    try:
        p = bpy.context.preferences.addons["cycles"].preferences; p.compute_device_type = "METAL"; p.get_devices()
        for d in p.devices: d.use = True
        s.cycles.device = "GPU"
    except Exception as ex: print("CPU render:", ex)


def shot(path, eye, target, fov=40, size=(1280, 720), samples=48):
    s = bpy.context.scene; cycles(samples)
    c = bpy.data.objects.get("cam")
    if not c: c = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); s.collection.objects.link(c)
    c.data.angle = math.radians(fov); c.data.clip_end = 2000; c.location = eye
    c.rotation_euler = (Vector(target)-Vector(eye)).to_track_quat("-Z", "Y").to_euler()
    s.camera = c; s.render.resolution_x, s.render.resolution_y = size; s.render.filepath = path
    bpy.ops.render.render(write_still=True)


def export(path, objs):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs: o.hide_set(False); o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, axis_forward="Z", axis_up="Y", bake_space_transform=True,
                             apply_scale_options="FBX_SCALE_ALL", object_types={"MESH", "EMPTY"}, mesh_smooth_type="FACE",
                             use_tspace=False, add_leaf_bones=False, bake_anim=False, path_mode="STRIP", colors_type="LINEAR")
