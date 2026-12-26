"""The truck cab seen from the driver's seat: dashboard, instruments, steering wheel, wipers. Original design, no real brand.

Modelled in the same space as vehicles.py (x right, y forward, z up), so it drops into either truck body without offsets.
Parts the game turns are separate objects with their origin on the axis they turn about.
Run: blender -b --python ArtSource/cockpit.py [-- look]   (look also renders the driver's view to $SHOTS)
"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
import numpy as np
from buildings import Build, MATS

OUT = os.path.join(HERE, "../Assets/_Project/Resources/Cockpit.fbx")

# name: (colour, roughness, metal). CockpitView gives the game's materials the same values.
LOOKS = dict(Soft=((0.030, 0.032, 0.035), 0.78, 0.0), Trim2=((0.085, 0.088, 0.094), 0.55, 0.0), Gloss=((0.006, 0.006, 0.007), 0.22, 0.0),
             Silver=((0.55, 0.56, 0.58), 0.25, 1.0), Fabric=((0.34, 0.33, 0.30), 0.9, 0.0), Panel=((0.055, 0.056, 0.060), 0.65, 0.0),
             Mark=((0.80, 0.80, 0.78), 0.5, 0.0), Needle=((0.75, 0.045, 0.02), 0.4, 0.0), Glow=((0.02, 0.10, 0.16), 0.15, 0.0), Mirror=((0.45, 0.52, 0.60), 0.04, 1.0))
for name, (color, rough, metal) in LOOKS.items():
    MATS[name] = (None, 1, color, rough, metal)

EYE = (0.36, 0.72, 1.55)
WHEEL, WHEEL_TILT, WHEEL_R = Vector((0.36, 1.24, 1.18)), 35, 0.19
CLUSTER, CLUSTER_TILT = Vector((0.36, 1.545, 1.135)), 20
SPEEDO, FUEL = Vector((0.335, 1.528, 1.138)), Vector((0.458, 1.528, 1.108))
GLASS_FOOT, GLASS_TOP = Vector((0, 1.985, 1.10)), Vector((0, 1.515, 1.80))
UP_GLASS = (GLASS_TOP-GLASS_FOOT).normalized()
OUT_GLASS = Vector((0, UP_GLASS.z, -UP_GLASS.y))


def part(b, o, mat): return b.add(o, mat)
def block(b, lo, hi, mat, r=0.008): return b.add(box("b", lo, hi, None, r, 2), mat)
def pipe(b, path, r, mat, sides=10, closed=False): return b.add(tube("t", path, r, None, sides, closed), mat)


def ring(center, radius, plane="xz", n=36):
    c = Vector(center)
    return [c+Vector((radius*math.cos(a), 0, radius*math.sin(a)) if plane == "xz" else (radius*math.cos(a), radius*math.sin(a), 0)) for a in (2*math.pi*k/n for k in range(n))]


def tilted(o):
    """Leans a cluster part back so the dials face the driver's eyes."""
    return move(o, rot=(-CLUSTER_TILT, "X"), pivot=CLUSTER)


def on_cluster(p): return CLUSTER+Matrix.Rotation(math.radians(-CLUSTER_TILT), 3, "X") @ (Vector(p)-CLUSTER)


def label(b, body, size, pos, mat="Mark"):
    m = Matrix.Translation(pos) @ Matrix.Rotation(math.radians(-CLUSTER_TILT), 4, "X") @ Matrix.Rotation(math.pi/2, 4, "X")
    font = "/System/Library/Fonts/Supplemental/Arial Bold.ttf"
    b.add(text("t", body, size, material(mat), 0.0008, m, font if os.path.exists(font) else None), mat)


def dial_ticks(b, center, radius, start, sweep, count, big_every):
    for k in range(count+1):
        a = math.radians(start-sweep*k/count); big = k % big_every == 0
        d = Vector((math.cos(a), 0, math.sin(a)))
        pipe(b, [on_cluster(center+d*radius*(0.80 if big else 0.87)), on_cluster(center+d*radius*0.95)], 0.0011 if big else 0.0007, "Mark", 5)


def dashboard(b):
    # Top and face, one rounded profile across the cab.
    profile = fillet([(1.455, 0.80), (1.445, 1.02), (1.50, 1.085), (1.64, 1.108), (1.99, 1.085), (1.99, 0.76), (1.52, 0.76)], 0.035, 5)
    part(b, slab("dash", "x", profile, -0.815, 0.815, 0.02), "Soft")
    # Stitched seam and a lighter band along the face.
    pipe(b, [(-0.80, 1.492, 1.082), (0.80, 1.492, 1.082)], 0.0035, "Trim2", 6)
    block(b, (-0.80, 1.433, 0.965), (0.80, 1.458, 1.005), "Trim2", 0.01)
    # Glovebox on the passenger side.
    block(b, (-0.66, 1.428, 0.81), (-0.18, 1.45, 0.945), "Panel", 0.015)
    block(b, (-0.47, 1.414, 0.895), (-0.37, 1.432, 0.918), "Silver", 0.006)
    # Radio with its screen, knobs and buttons, in the middle.
    block(b, (-0.13, 1.415, 0.835), (0.12, 1.45, 0.955), "Gloss", 0.012)
    block(b, (-0.095, 1.409, 0.882), (0.085, 1.418, 0.940), "Glow", 0.004)
    for x in (-0.108, 0.098):
        pipe(b, [(x, 1.414, 0.858), (x, 1.396, 0.858)], 0.015, "Silver", 16)
    for k in range(5):
        block(b, (-0.075+0.032*k, 1.405, 0.848), (-0.053+0.032*k, 1.418, 0.864), "Trim2", 0.003)
    # Round air vents with slats.
    for x, z in ((-0.72, 1.035), (-0.065, 1.035), (0.055, 1.035), (0.72, 1.035)):
        pipe(b, ring((x, 1.437, z), 0.046), 0.007, "Silver", 8, True)
        part(b, lathe("hole", [(0, 0), (0.044, 0), (0.044, 0.004), (0, 0.004)], None, 28, "y", (x, 1.440, z)), "Gloss")
        for dz in (-0.022, -0.007, 0.008, 0.023):
            w = math.sqrt(0.041**2-dz**2)
            block(b, (x-w, 1.429, z+dz-0.0025), (x+w, 1.441, z+dz+0.0025), "Trim2", 0.001)
    # Speaker slots on top, and the demister along the glass.
    for k in range(14):
        for x in (-0.62, 0.62):
            block(b, (x-0.07+0.011*k, 1.74, 1.103), (x-0.064+0.011*k, 1.83, 1.112), "Gloss", 0.001)
    for x in (-0.40, 0.14):
        block(b, (x, 1.89, 1.085), (x+0.26, 1.915, 1.100), "Gloss", 0.004)


def cluster(b):
    # Hood over the instruments.
    cx, cz = CLUSTER.x, 1.105
    outer = [(cx+0.185*math.cos(a), cz+0.135*math.sin(a)) for a in (math.pi*k/20 for k in range(21))]
    inner = [(cx+0.170*math.cos(a), cz+0.120*math.sin(a)) for a in (math.pi*(20-k)/20 for k in range(21))]
    part(b, prism("hood", "y", outer+inner, 1.49, 1.63), "Soft")
    part(b, tilted(slab("face", "y", fillet([(cx-0.165, 1.045), (cx+0.165, 1.045), (cx+0.165, 1.16), (cx+0.09, 1.222), (cx-0.09, 1.222), (cx-0.165, 1.16)], 0.02), 1.543, 1.56, 0.004)), "Gloss")
    # Speedometer: 0 to 140 km/h over three quarters of a turn.
    c = SPEEDO+Vector((0, 0.012, 0))
    pipe(b, [on_cluster(p) for p in ring(c, 0.072)], 0.0036, "Silver", 8, True)
    dial_ticks(b, c, 0.070, 225, 270, 28, 4)
    for k in range(8):
        a = math.radians(225-270*k/7)
        label(b, str(20*k), 0.0125, on_cluster(c+Vector((0.043*math.cos(a), -0.001, 0.043*math.sin(a)-0.001))))
    label(b, "km/j", 0.0095, on_cluster(c+Vector((0, -0.001, -0.040))))
    # Fuel: empty at the left, full at the right.
    c = FUEL+Vector((0, 0.012, 0))
    pipe(b, [on_cluster(p) for p in ring(c, 0.034)], 0.0026, "Silver", 8, True)
    dial_ticks(b, c, 0.033, 140, 100, 4, 2)
    label(b, "E", 0.011, on_cluster(c+Vector((-0.019, -0.001, 0.002))))
    label(b, "F", 0.011, on_cluster(c+Vector((0.019, -0.001, 0.002))))
    label(b, "BENSIN", 0.0062, on_cluster(c+Vector((0, -0.001, -0.017))))


def needle(center, length):
    """Points straight up; the game turns it."""
    b = Build()
    outline = [(center.x-0.0032, center.z-0.012), (center.x+0.0032, center.z-0.012), (center.x+0.0007, center.z+length), (center.x-0.0007, center.z+length)]
    part(b, tilted_about(prism("needle", "y", outline, center.y-0.0015, center.y), center), "Needle")
    part(b, tilted_about(lathe("cap", [(0, 0), (0.0085, 0), (0.0065, 0.006), (0, 0.007)], None, 20, "y", (center.x, center.y-0.005, center.z)), center), "Gloss")
    return b, on_cluster(center)


def tilted_about(o, center):
    move(o, rot=(-CLUSTER_TILT, "X"), pivot=center)
    return move(o, *(on_cluster(center)-center))


def steering_wheel():
    b = Build()
    flat = lambda deg, r, z=0.0: Vector((r*math.cos(math.radians(deg)), r*math.sin(math.radians(deg)), z))
    pipe(b, [flat(k*5, WHEEL_R) for k in range(72)], 0.0175, "Gloss", 14, True)
    for side in (30, 150):  # Grips where the thumbs rest.
        pipe(b, [flat(side+k*4, WHEEL_R) for k in range(-6, 7)], 0.022, "Soft", 14)
    pipe(b, [flat(k*5, WHEEL_R-0.0172, 0.008) for k in range(72)], 0.0012, "Trim2", 5, True)
    for deg in (6, 174, 270):
        pipe(b, [flat(deg, 0.035, -0.012), flat(deg, 0.11, -0.006), flat(deg, WHEEL_R-0.008)], 0.017, "Soft", 10)
    part(b, slab("pad", "z", fillet([(-0.070, -0.050), (0.070, -0.050), (0.080, 0.035), (-0.080, 0.035)], 0.03), -0.028, 0.012, 0.012), "Soft")
    pipe(b, [flat(k*10, 0.022, 0.014) for k in range(36)], 0.0022, "Silver", 6, True)
    for p in b.parts:
        p.data.transform(Matrix.Translation(WHEEL) @ Matrix.Rotation(math.radians(WHEEL_TILT), 4, "X"))
    return b, WHEEL


def column(b):
    pipe(b, [WHEEL+Vector((0, 0.02, -0.015)), WHEEL+Vector((0, 0.24, -0.17))], 0.032, "Panel", 16)
    block(b, (0.305, 1.34, 1.035), (0.415, 1.46, 1.11), "Panel", 0.025)
    for s in (-1, 1):  # Stalks for the signal and the wipers.
        pipe(b, [(0.36+s*0.05, 1.37, 1.09), (0.36+s*0.17, 1.33, 1.105)], 0.009, "Gloss", 10)
        pipe(b, [(0.36+s*0.15, 1.336, 1.103), (0.36+s*0.19, 1.323, 1.108)], 0.012, "Gloss", 10)


def cab(b):
    # Windscreen surround: pillars, header, seals.
    for s in (-1, 1):
        foot, top = Vector((s*0.755, 1.985, 1.085)), Vector((s*0.665, 1.515, 1.81))
        pipe(b, [foot, top], 0.040, "Panel", 14)
        pipe(b, [foot+Vector((-s*0.036, 0, 0.006)), top+Vector((-s*0.036, 0, -0.01))], 0.011, "Gloss", 8)
    pipe(b, [(-0.73, 1.975, 1.102), (0.73, 1.975, 1.102)], 0.016, "Gloss", 10)
    block(b, (-0.71, 1.42, 1.785), (0.71, 1.545, 1.90), "Fabric", 0.035)
    pipe(b, [(-0.66, 1.53, 1.787), (0.66, 1.53, 1.787)], 0.011, "Gloss", 8)
    block(b, (-0.80, 0.20, 1.875), (0.80, 1.44, 1.93), "Fabric", 0.02)  # Headliner.
    block(b, (0.14, 1.36, 1.845), (0.56, 1.49, 1.872), "Panel", 0.012)  # Sun visors.
    block(b, (-0.56, 1.36, 1.845), (-0.14, 1.49, 1.872), "Panel", 0.012)
    # Doors, window sills, pillars behind the seats, grab handle.
    for s in (-1, 1):
        lo, hi = sorted((s*0.80, s*0.86))
        block(b, (lo, 0.20, 0.55), (hi, 1.72, 1.09), "Panel", 0.02)
        lo, hi = sorted((s*0.775, s*0.865))
        block(b, (lo, 0.20, 1.085), (hi, 1.90, 1.125), "Soft", 0.015)
        block(b, (min(s*0.74, s*0.80), 0.55, 0.90), (max(s*0.74, s*0.80), 1.15, 0.96), "Soft", 0.02)  # Armrest.
        pipe(b, [(s*0.795, 1.20, 1.015), (s*0.77, 1.24, 1.02), (s*0.77, 1.34, 1.02), (s*0.795, 1.38, 1.015)], 0.009, "Silver", 8)
        lo, hi = sorted((s*0.74, s*0.86))
        block(b, (lo, 0.20, 1.10), (hi, 0.34, 1.90), "Panel", 0.02)
        pipe(b, [(s*0.76, 0.30, 1.83), (s*0.70, 1.50, 1.83)], 0.035, "Panel", 10)  # Above the door window.
    # Side mirrors outside the windows.
    for s in (-1, 1):
        pipe(b, [(s*0.84, 1.80, 1.12), (s*0.97, 1.86, 1.16), (s*0.99, 1.86, 1.24)], 0.014, "Gloss", 8)
        part(b, slab("housing", "y", fillet([(s*0.90, 1.21), (s*1.09, 1.21), (s*1.09, 1.50), (s*0.90, 1.50)], 0.04), 1.85, 1.91, 0.018), "Gloss")
    # Rear-view mirror.
    pipe(b, [(0.0, 1.53, 1.80), (0.0, 1.55, 1.74)], 0.008, "Gloss", 8)
    part(b, slab("rearview", "y", fillet(rect(-0.11, 1.69, 0.11, 1.755), 0.025), 1.53, 1.565, 0.012), "Gloss")


def mirror(s):
    """A glass as an object of its own (s: -1 left, 1 right, 0 the one inside), for the game to show the road behind in."""
    b = Build()
    if s: part(b, slab("glass", "y", fillet([(s*0.915, 1.225), (s*1.075, 1.225), (s*1.075, 1.485), (s*0.915, 1.485)], 0.03), 1.845, 1.852, 0.001), "Mirror")
    else: block(b, (-0.095, 1.526, 1.70), (0.095, 1.531, 1.745), "Mirror", 0.002)
    return b, None


def lay_view(o):
    """Maps the whole picture across a glass, left to right and bottom to top as the driver sees it."""
    corners = [v.co for v in o.data.vertices]
    lo_x, hi_x = min(c.x for c in corners), max(c.x for c in corners)
    lo_z, hi_z = min(c.z for c in corners), max(c.z for c in corners)
    layer = o.data.uv_layers[0] if o.data.uv_layers else o.data.uv_layers.new(name="UVMap")
    for loop in o.data.loops:
        c = o.data.vertices[loop.vertex_index].co
        layer.data[loop.index].uv = ((c.x-lo_x)/(hi_x-lo_x), (c.z-lo_z)/(hi_z-lo_z))


def wiper(x):
    """Rests along the foot of the glass, pointing left; the game sweeps it about the glass normal."""
    b = Build()
    pivot = Vector((x, GLASS_FOOT.y, GLASS_FOOT.z))+UP_GLASS*0.035+OUT_GLASS*0.028
    end = pivot+Vector((-0.55, 0, 0))+UP_GLASS*0.015
    pipe(b, [pivot, pivot.lerp(end, 0.5)+OUT_GLASS*0.012, end], 0.006, "Gloss", 8)
    pipe(b, [pivot+Vector((-0.12, 0, 0))+UP_GLASS*0.018, end+Vector((-0.03, 0, 0))+UP_GLASS*0.012], 0.009, "Gloss", 6)
    part(b, lathe("boss", [(0, 0), (0.020, 0), (0.016, 0.018), (0, 0.02)], None, 14, "y", pivot-Vector((0, 0.01, 0))), "Gloss")
    return b, pivot


def subdivide(o, step=0.09):
    """Vertices along long faces, so the baked shading does not smear across the whole dashboard."""
    bm = bmesh.new(); bm.from_mesh(o.data)
    lo = np.min([v.co[:] for v in bm.verts], 0); hi = np.max([v.co[:] for v in bm.verts], 0)
    for i in (0, 1):
        normal = Vector((i == 0, i == 1, 0))
        for t in np.arange(lo[i]+step*.5, hi[i], step):
            faces = [f for f in bm.faces if f.calc_area() > 0.012 and min(v.co[i] for v in f.verts) < t-.02 and max(v.co[i] for v in f.verts) > t+.02]
            if faces:
                bmesh.ops.bisect_plane(bm, geom=faces+list({e for f in faces for e in f.edges})+list({v for f in faces for v in f.verts}), plane_co=normal*float(t), plane_no=normal, dist=1e-4)
    bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4])
    bm.to_mesh(o.data); bm.free()


def shade(o):
    """Bakes how much light reaches each corner into the vertex colour."""
    s = bpy.context.scene; cycles(48); s.world = s.world or bpy.data.worlds.new("w"); s.world.light_settings.distance = 0.35
    me = o.data; ao = me.color_attributes.new("AO", "FLOAT_COLOR", "CORNER"); me.color_attributes.active_color = ao; me.attributes.active_color = ao
    bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active = o
    bpy.ops.object.bake(type="AO", target="VERTEX_COLORS")
    a = np.empty(len(me.loops)*4, np.float32); c = a.copy()
    me.color_attributes["AO"].data.foreach_get("color", a); me.color_attributes["Color"].data.foreach_get("color", c)
    a, c = a.reshape(-1, 4), c.reshape(-1, 4)
    c[:, :3] *= 0.45+0.55*np.clip(a[:, :1], 0, 1); c[:, 3] = 0
    me.color_attributes["Color"].data.foreach_set("color", c.ravel()); me.color_attributes.remove(me.color_attributes["AO"])


def finish(name, b, pivot=None):
    o = join(name, b.parts); o.name = name
    subdivide(o); smooth(o, 35); shade(o)
    if pivot is not None:
        o.data.transform(Matrix.Translation(-pivot)); o.location = pivot
    print(name, tris(o))
    return o


def preview(path):
    for name, (color, rough, metal) in LOOKS.items():
        m = bpy.data.materials.get(name)
        if m:
            p = m.node_tree.nodes["Principled BSDF"]
            p.inputs["Base Color"].default_value = (*color, 1); p.inputs["Roughness"].default_value = rough; p.inputs["Metallic"].default_value = metal
    s = bpy.context.scene
    s.world = bpy.data.worlds.new("sky"); s.world.use_nodes = True
    s.world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.45, 0.6, 0.85, 1)
    sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN")); sun.data.energy = 3; sun.rotation_euler = (math.radians(-40), math.radians(20), 0); s.collection.objects.link(sun)
    bpy.ops.mesh.primitive_plane_add(size=400, location=(0, 0, 0)); bpy.context.object.data.materials.append(material("road", (0.08, 0.08, 0.08), 0.9))
    shot(path, EYE, (0.30, 2.72, 1.16), 92, (1600, 720), 48)


if __name__ == "__main__":
    reset()
    for name, (color, rough, metal) in LOOKS.items():
        material(name, color, rough, metal)
    body = Build()
    dashboard(body); cluster(body); column(body); cab(body)
    parts = [("Cab", body, None), ("SteeringWheel", *steering_wheel()), ("NeedleSpeed", *needle(SPEEDO, 0.055)), ("NeedleFuel", *needle(FUEL, 0.026)),
             ("WiperRight", *wiper(0.56)), ("WiperLeft", *wiper(-0.04)),
             ("MirrorRight", *mirror(1)), ("MirrorLeft", *mirror(-1)), ("MirrorCentre", *mirror(0))]
    objects = [finish(*p) for p in parts]
    for o in objects:
        if o.name.startswith("Mirror"): lay_view(o)
    export(OUT, objects)
    if "look" in sys.argv:
        preview(os.path.join(os.environ["SHOTS"], "cockpit.png"))
