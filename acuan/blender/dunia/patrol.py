"""The patrol car: a traffic police SUV whose driver's door opens. Original design, no real brand.

Blender -b -P patrol.py                      exports Assets/_Project/Art/Vehicles/Patrol.fbx with its textures
Blender -b -P patrol.py -- preview folder    renders it instead
"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import vehicles
from vehicles import *
from bake import bake, decimated

FONT = os.path.join(HERE, "../Assets/_Project/UI/Fonts/Barlow-Bold.ttf")
HALF, IN = 0.87, 0.68                   # Half width outside, and where the cabin begins.
HINGE = (0.80, 0.885, 0.0)              # The driver's door turns about this upright line.
SUV = [(-2.06, 0.42), (2.00, 0.42), (2.09, 0.58), (2.11, 0.84), (2.03, 1.00), (1.05, 1.10), (0.40, 1.70), (0.05, 1.765), (-1.55, 1.765), (-1.88, 1.70), (-2.10, 1.10), (-2.12, 0.62)]
SUV_R = [0.06, 0.08, 0.10, 0.14, 0.14, 0.20, 0.22, 0.6, 0.5, 0.14, 0.22, 0.10]
DOOR = [(-0.09, 0.47), (0.80, 0.47), (0.885, 0.66), (0.885, 1.10), (0.36, 1.655), (0.10, 1.70), (-0.09, 1.70)]
REAR_DOOR = [(-0.76, 0.47), (-0.10, 0.47), (-0.10, 1.70), (-0.99, 1.70), (-0.99, 1.02), (-0.84, 0.80)]


def width(z):
    t = max(0.0, z-1.04)/0.72
    return HALF-0.03*max(0, 0.70-z)/0.3-0.165*t**1.1+0.012*max(0, 1-abs(z-0.98)/0.10)


def warp_body(v):
    k = min(1, max(0, (v.y-0.95)/0.9)); k = k*k*(3-2*k)
    r = min(1, max(0, (-1.2-v.y)/0.9))
    return Vector((v.x*width(v.z)*(1-0.055*k-0.03*r), v.y-0.13*k*v.x**2-0.05*k*v.x**6+0.05*r*v.x**2, v.z))


# The shared modelling functions work on whatever outline they are given; only the cross-section differs.
vehicles.width_at, vehicles.body_warp, vehicles.W = width, warp_body, HALF


def stripe(y):
    """Upper edge of the blue: low along the doors, sweeping up behind them."""
    return 0.70 if y > -0.95 else 0.70+(-0.95-y)*0.42


def livery(o, m):
    """Blue below, a yellow line above it, white for the rest."""
    bm = bmesh.new(); bm.from_mesh(o.data)
    for z in (0.70, 0.735):
        bmesh.ops.bisect_plane(bm, geom=bm.verts[:]+bm.edges[:]+bm.faces[:], plane_co=(0, 0, z), plane_no=(0, 0, 1), dist=1e-5)
        bmesh.ops.bisect_plane(bm, geom=bm.verts[:]+bm.edges[:]+bm.faces[:], plane_co=(0, -0.95, z), plane_no=(0, 0.42, 1), dist=1e-5)
    bmesh.ops.bisect_plane(bm, geom=bm.verts[:]+bm.edges[:]+bm.faces[:], plane_co=(0, -0.95, 0), plane_no=(0, 1, 0), dist=1e-5)
    bm.to_mesh(o.data); bm.free()
    o.data.materials.clear()
    for k in ("paint", "blue", "stripe", "interior"): o.data.materials.append(m[k])
    for p in o.data.polygons:
        c = p.center; edge = stripe(c.y)
        inside = abs(c.x) < IN+0.004 and -1.9 < c.y < 1.02 and c.z > 0.54 and p.normal.z > -0.7
        p.material_index = 3 if inside and c.z < 1.70 and abs(p.normal.y) < 0.98 and abs(c.x) < IN+0.004 and c.y < 0.98 and not outer(c) else 1 if c.z < edge else 2 if c.z < edge+0.035 else 0
    return o


def outer(c):
    """Whether a point lies on the outside of the body rather than in the cabin."""
    top = 1.70 if c.y < 0.36 else 1.70-(c.y-0.36)*0.93
    return c.z > top-0.035 or c.y < -1.86


def nose(b, m, parts):
    for s in (-1, 1):
        lamp = [(s*0.44, 0.79), (s*0.79, 0.81), (s*0.80, 0.94), (s*0.66, 0.95), (s*0.42, 0.90)]
        lamp = lamp if s > 0 else lamp[::-1]
        opening(b, SUV, SUV_R, "y", lamp, 1.55, 2.4, m, parts, 0.010, glass="lens", corner=0.03)
        parts.append(slab("refl", "y", fillet(grow(lamp, -0.012), 0.025), 1.84, 1.90, 0.01, m["black"]))
        for x, r in ((0.53, 0.047), (0.655, 0.047)):
            parts.append(lathe("ring", [(r+.012, 1.965), (r, 1.97), (r*.8, 1.93), (0, 1.915), (0, 1.90), (r+.012, 1.90)], m["chrome"], 28, "y", (s*x, 0, 0.868), closed=False))
            parts.append(lathe("bulb", [(0, 1.955), (r*.5, 1.945), (r*.62, 1.925), (0, 1.915)], m["clear"], 20, "y", (s*x, 0, 0.868), closed=False))
        parts.append(tube("drl", [(s*0.45, 1.965, 0.812), (s*0.60, 1.945, 0.816), (s*0.755, 1.90, 0.826)], 0.009, m["clear"], 8))
        parts.append(lathe("fog", [(0, 2.055), (0.034, 2.05), (0.045, 2.03), (0.045, 1.95), (0, 1.95)], m["clear"], 20, "y", (s*0.60, 0, 0.545), closed=False))
        parts.append(slab("turn", "y", fillet(rect(*sorted((s*0.68, s*0.77))[:1], 0.53, sorted((s*0.68, s*0.77))[1], 0.56), 0.012), 1.90, 1.985, 0.004, m["amber"]))
    grille = fillet([(-0.39, 0.76), (0.39, 0.76), (0.40, 0.905), (-0.40, 0.905)], 0.03)
    boolean(b, prism("g", "y", grille, 1.93, 2.4)); parts.append(prism("gback", "y", grow(grille, -0.002), 1.93, 1.99, m["black"]))
    for k in range(5): parts.append(box("slat", (-0.385, 1.985, 0.774+0.026*k), (0.385, 2.083, 0.784+0.026*k), m["plastic"], 0.003))
    parts.append(slab("star", "y", fillet([(-0.055, 0.862), (0.055, 0.862), (0.05, 0.80), (0, 0.775), (-0.05, 0.80)], 0.008), 2.06, 2.102, 0.005, m["yellow"]))
    bumper = slab("bumper", "z", fillet([(-0.84, 1.62), (0.84, 1.62), (0.845, 1.86), (0.76, 2.02), (0.42, 2.125), (0, 2.15), (-0.42, 2.125), (-0.76, 2.02), (-0.845, 1.86)], [0.02, 0.02, 0.09, 0.15, 0.6, 0.6, 0.6, 0.15, 0.09]), 0.36, 0.66, 0.04, m["plastic"], 3)
    boolean(bumper, prism("g", "y", fillet(rect(-0.46, 0.40, 0.46, 0.50), 0.03), 2.03, 2.4)); parts.append(bumper)
    parts.append(slab("skid", "y", fillet(rect(-0.42, 0.365, 0.42, 0.405), 0.012), 2.02, 2.135, 0.006, m["steel"]))
    parts.append(slab("holder", "y", fillet(rect(-0.23, 0.52, 0.23, 0.66), 0.015), 2.10, 2.152, 0.004, m["black"]))
    parts.append(slab("plate", "y", fillet(rect(-0.20, 0.53, 0.20, 0.65), 0.012), 2.150, 2.158, 0.002, m["black"]))
    parts.append(text("t", "2612-07", 0.10, m["yellow"], 0.002, Matrix.Translation((0, 2.159, 0.59)) @ Matrix.Rotation(math.pi, 4, "Z") @ Matrix.Rotation(math.pi/2, 4, "X"), FONT))
    for s in (-0.40, 0.18):
        parts.append(tube("wiper", [(s, 1.02, 1.125), (s+0.14, 0.965, 1.185), (s+0.42, 0.90, 1.245)], 0.006, m["black"], 5))


def tail(m, parts):
    for s in (-1, 1):
        a, b = sorted((s*0.60, s*0.775))
        for k, c in enumerate(("clear", "amber", "red", "red")):
            parts.append(slab("lens", "y", fillet(rect(a, 0.86+0.075*k, b, 0.93+0.075*k), 0.012), -2.128+0.012*k, -2.02, 0.008, m[c]))
        parts.append(slab("reflector", "y", fillet(rect(s*0.55-0.08, 0.53, s*0.55+0.08, 0.56), 0.008), -2.182, -2.15, 0.003, m["red"]))
    parts.append(slab("rbumper", "z", fillet(rect(-0.83, -2.17, 0.83, -1.80), 0.08), 0.38, 0.62, 0.03, m["plastic"], 3))
    parts.append(slab("plate", "y", fillet(rect(-0.20, 0.72, 0.20, 0.84), 0.012), -2.137, -2.10, 0.002, m["black"]))
    parts.append(text("t", "2612-07", 0.10, m["yellow"], 0.002, Matrix.Translation((0, -2.138, 0.78)) @ Matrix.Rotation(math.pi/2, 4, "X"), FONT))
    parts.append(text("t", "POLISI", 0.15, m["white"], 0.004, Matrix.Translation((0, -2.115, 0.975)) @ Matrix.Rotation(math.pi/2, 4, "X"), FONT))
    parts.append(box("handle", (-0.14, -2.135, 0.865), (0.14, -2.10, 0.885), m["plastic"], 0.006))
    parts.append(slab("spoiler", "x", fillet([(-1.60, 1.755), (-1.93, 1.735), (-1.98, 1.715), (-1.90, 1.700), (-1.60, 1.72)], 0.012), -0.60, 0.60, 0.01, m["paint"]))


def cabin(m, parts):
    parts.append(box("floor", (-0.675, -1.80, 0.56), (0.675, 0.88, 0.60), m["interior"], 0.01))
    parts.append(box("tunnel", (-0.13, -0.6, 0.60), (0.13, 0.86, 0.78), m["interior"], 0.04))
    parts.append(slab("dash", "x", fillet([(0.62, 0.80), (0.98, 0.80), (1.00, 1.07), (0.72, 1.085), (0.62, 1.00)], 0.045), -0.67, 0.67, 0.01, m["interior"]))
    parts.append(slab("cluster", "x", fillet([(0.60, 1.0), (0.72, 1.0), (0.80, 1.115), (0.64, 1.13)], 0.03), 0.20, 0.54, 0.02, m["black"]))
    parts.append(box("radio", (-0.12, 0.605, 0.90), (0.12, 0.64, 1.03), m["black"], 0.01))
    for x in (-0.37, 0.37):
        parts.append(box("seat", (x-0.24, -0.28, 0.66), (x+0.24, 0.26, 0.84), m["seat"], 0.055, 3))
        parts.append(move(box("back", (x-0.235, -0.42, 0.78), (x+0.235, -0.27, 1.38), m["seat"], 0.055, 3), rot=(9, "X"), pivot=(x, -0.34, 0.82)))
        parts.append(move(box("head", (x-0.12, -0.44, 1.41), (x+0.12, -0.35, 1.58), m["seat"], 0.04, 3), rot=(9, "X"), pivot=(x, -0.34, 0.82)))
    parts.append(box("bench", (-0.64, -1.22, 0.66), (0.64, -0.72, 0.86), m["seat"], 0.055, 3))
    parts.append(move(box("bback", (-0.64, -1.36, 0.80), (0.64, -1.20, 1.36), m["seat"], 0.055, 3), rot=(12, "X"), pivot=(0, -1.28, 0.82)))
    w = lathe("steering", [(0.18+0.014*math.cos(a), 0.014*math.sin(a)) for a in (2*math.pi*k/8 for k in range(8))], m["black"], 28, "z")
    hub = slab("hub", "z", fillet(rect(-0.17, -0.035, 0.17, 0.035), 0.02), -0.02, 0.0, 0.004, m["black"])
    for o in (w, hub): parts.append(move(o, 0.37, 0.50, 1.06, rot=(62, "X")))
    parts.append(tube("column", [(0.37, 0.50, 1.055), (0.37, 0.66, 0.97)], 0.03, m["black"], 10))
    parts.append(slab("rear mirror", "y", fillet(rect(-0.11, 1.545, 0.11, 1.61), 0.02), 0.27, 0.30, 0.008, m["black"]))


def furnish(m, s, parts, y, handle, window, rear=False):
    """Handle and window line that belong to one door."""
    parts.append(box("handle", (min(s*0.872, s*0.905), y, 0.985), (max(s*0.872, s*0.905), y+0.17, 1.012), m["plastic"], 0.010))
    parts.append(box("cup", (min(s*0.868, s*0.876), y-0.01, 0.972), (max(s*0.868, s*0.876), y+0.18, 1.022), m["black"], 0.006))
    parts.append(box("sill", (min(s*0.846, s*0.862), window[0], 1.082), (max(s*0.846, s*0.862), window[1], 1.098), m["black"], 0.004))


def words(m, body, size, s, y, z, parts, mat="blue"):
    parts.append(text("t", body, size, m[mat], 0.003, Matrix.Translation((s*0.8720, y, z)) @ Matrix.Rotation(math.radians(90*s), 4, "Z") @ Matrix.Rotation(math.pi/2, 4, "X"), FONT))


def patrol(m):
    """Returns (car without the driver's door, that door), both in place."""
    parts, door_parts = [], []
    b = shell(SUV, SUV_R); b.name = "suv"
    for y in (FRONT_AXLE, REAR_AXLE):
        for s in (-1, 1):
            c = [(y+0.415*math.cos(a), WHEEL_R+0.02+0.415*math.sin(a)) for a in (2*math.pi*k/40 for k in range(40))]
            boolean(b, prism("arch", "x", c, *sorted((s*0.50, s*1.2))))
            pts = [(s*(HALF-0.022 if y > 0 else HALF-0.012), y+0.425*math.cos(a), WHEEL_R+0.02+0.425*math.sin(a)) for a in (math.radians(8+164*k/20) for k in range(21))]
            parts.append(tube("lip", pts, 0.028, m["plastic"], 8))
    nose(b, m, parts); tail(m, parts)
    boolean(b, prism("cavity", "x", fillet([(-1.82, 0.56), (0.89, 0.56), (0.93, 1.03), (0.33, 1.655), (-1.56, 1.70), (-1.80, 1.55)], 0.05), -IN, IN))
    opening(b, SUV, SUV_R, "y", [(-0.70, 1.135), (0.70, 1.135), (0.585, 1.665), (-0.585, 1.665)], 0.2, 1.3, m, parts, 0.026, corner=0.07)
    opening(b, SUV, SUV_R, "y", [(-0.60, 1.17), (0.60, 1.17), (0.53, 1.645), (-0.53, 1.645)], -2.5, -1.65, m, parts, 0.022, corner=0.07)
    for s in (-1, 1):
        lo, hi = sorted((s*0.55, s*1.0)); mine = door_parts if s > 0 else parts
        opening(b, SUV, SUV_R, "x", [(-0.03, 1.11), (0.80, 1.11), (0.335, 1.60), (0.10, 1.64), (-0.03, 1.64)], lo, hi, m, mine, 0.014, corner=0.03)
        opening(b, SUV, SUV_R, "x", [(-0.94, 1.11), (-0.16, 1.11), (-0.16, 1.64), (-0.94, 1.64)], lo, hi, m, parts, 0.014, corner=0.03)
        opening(b, SUV, SUV_R, "x", [(-1.86, 1.14), (-1.05, 1.11), (-1.05, 1.64), (-1.70, 1.625)], lo, hi, m, parts, 0.014, corner=0.03)
        groove(b, "x", REAR_DOOR, *sorted((s*0.80, s*1.0)))
        if s < 0: groove(b, "x", DOOR, *sorted((s*0.80, s*1.0)))
        furnish(m, s, mine, -0.06, None, (-0.05, 0.84)); furnish(m, s, parts, -0.94, None, (-0.96, -0.13))
        mine.append(tube("arm", [(s*0.83, 0.72, 1.10), (s*0.93, 0.74, 1.13)], 0.018, m["plastic"], 8))
        mine.append(slab("mirror", "y", fillet([(s*0.90, 1.09), (s*1.08, 1.10), (s*1.07, 1.23), (s*0.90, 1.24)], 0.04), 0.70, 0.79, 0.025, m["paint"], 3))
        mine.append(slab("mglass", "y", fillet([(s*0.915, 1.105), (s*1.065, 1.115), (s*1.055, 1.215), (s*0.915, 1.225)], 0.03), 0.698, 0.71, 0.001, m["chrome"], 1))
        words(m, "POLISI", 0.235, s, -0.555, 0.862, parts); words(m, "LALU LINTAS", 0.135, s, 0.38, 0.862, mine)
        parts.append(box("step", (min(s*0.70, s*0.88), -0.82, 0.395), (max(s*0.70, s*0.88), 0.86, 0.435), m["plastic"], 0.012))
        parts.append(tube("rack", [(s*0.60, 0.05, 1.77), (s*0.60, -0.05, 1.815), (s*0.60, -1.45, 1.815), (s*0.60, -1.56, 1.765)], 0.016, m["black"], 8))
    hood = Matrix.Translation((0, 1.52, 1.0530)) @ Matrix.Rotation(math.pi, 4, "Z") @ Matrix.Rotation(math.radians(5.6), 4, "X")
    parts.append(text("t", "POLISI", 0.26, m["blue"], 0.004, hood, FONT))

    # The driver's door is cut out of the finished side.
    door = boolean(copy(b, "door"), prism("d", "x", fillet(grow(DOOR, -0.003), 0.04), IN-0.02, 1.2), "INTERSECT")
    boolean(b, prism("d", "x", fillet(grow(DOOR, 0.003), 0.04), IN-0.02, 1.2))
    livery(b, m); livery(door, m)
    door_parts.append(slab("panel", "x", fillet([(-0.06, 0.52), (0.78, 0.52), (0.85, 0.70), (0.84, 1.07), (-0.06, 1.07)], 0.05), IN-0.022, IN+0.006, 0.008, m["interior"]))
    door_parts.append(box("rest", (IN-0.075, 0.02, 0.86), (IN-0.01, 0.52, 0.92), m["black"], 0.02))
    door_parts.append(box("pocket", (IN-0.05, 0.05, 0.56), (IN-0.01, 0.70, 0.70), m["black"], 0.015))
    cabin(m, parts); chassis(m, parts, -1.9)
    # Base of the light bar; its two halves are separate because they flash.
    parts.append(box("barbase", (-0.60, -0.02, 1.775), (0.60, 0.26, 1.805), m["black"], 0.012))
    parts.append(tube("antenna", [(0.0, -1.45, 1.76), (0.0, -1.72, 2.25)], 0.004, m["black"], 6))
    parts.append(b); door_parts.append(door)
    return parts, door_parts


def bars():
    made = []
    for name, x0, x1 in (("PatrolBarRed", -0.59, -0.10), ("PatrolBarBlue", 0.10, 0.59)):
        o = box(name, (x0, 0.0, 1.800), (x1, 0.24, 1.895), material(name), 0.035, 3); made.append(smooth(o, 40))
    return made


def build(size, folder):
    m = mats(); m["blue"] = material("blue", (0.010, 0.028, 0.16), 0.25); m["stripe"] = material("stripe", (0.80, 0.48, 0.02), 0.35)
    parts, door_parts = patrol(m)
    for o in parts+door_parts:
        o.data.attributes.new("door", "INT", "FACE").data.foreach_set("value", [int(o in door_parts)]*len(o.data.polygons))
    car = smooth(tidy(join("Patrol", parts+door_parts)), 35); print("TRIS", tris(car))
    if size: bake(car, folder, size, 0.15, paint=("paint",), ao_distance=0.16)
    return car, m


def split(car):
    """Takes the door off again, with its origin on the hinge."""
    door = copy(car, "PatrolDoor"); door.data.name = "PatrolDoor"
    for o, keep in ((car, 0), (door, 1)):
        bm = bmesh.new(); bm.from_mesh(o.data); layer = bm.faces.layers.int["door"]
        bmesh.ops.delete(bm, geom=[f for f in bm.faces if f[layer] != keep], context="FACES"); bm.to_mesh(o.data); bm.free()
    door.data.transform(Matrix.Translation(-Vector(HINGE))); door.location = HINGE
    return door


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--")+1:] if "--" in sys.argv else []
    reset()
    if args and args[0] == "preview":
        car, m = build(0, None); door = split(car); door.rotation_euler = (0, 0, math.radians(58)) if "open" in args else (0, 0, 0)
        for o, c in zip(bars(), ((0.6, 0.01, 0.01), (0.01, 0.05, 0.7))): o.data.materials[0].node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (*c, 1)
        w = wheel(m)
        for x, y in ((-TRACK, FRONT_AXLE), (-TRACK, REAR_AXLE), (TRACK, REAR_AXLE)): c = copy(w); c.location = (x, y, WHEEL_R); c.rotation_euler = (0, 0, math.pi if x < 0 else 0)
        w.location = (TRACK, FRONT_AXLE, WHEEL_R)
        bpy.ops.mesh.primitive_plane_add(size=60); bpy.context.object.data.materials.append(material("floor", (0.18, 0.18, 0.18), 0.8))
        studio(os.environ["HDRI"])
        shot(f"{args[1]}/patrol0.png", (3.4, 5.0, 1.6), (0, 0.1, 0.9), size=(960, 560), samples=24)
        shot(f"{args[1]}/patrol1.png", (3.6, -4.6, 1.9), (0, -0.1, 0.9), size=(960, 560), samples=24)
        shot(f"{args[1]}/patrol2.png", (2.9, 1.9, 1.35), (0.5, 0.2, 0.95), size=(960, 560), samples=24)
    else:
        ART = os.path.join(HERE, "../Assets/_Project/Art/Vehicles")
        car, _ = build(2048, ART); door = split(car)
        whole = [car, door]+bars()+[decimated(car, 0.12, "Patrol_LOD1")]
        door.data.transform(Matrix.Translation(Vector(HINGE))); door.location = (0, 0, 0)     # The game puts it on its hinge.
        export(f"{ART}/Patrol.fbx", whole); print("OK Patrol", tris(car), tris(door))
