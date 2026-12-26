"""Models the on-screen steering wheel and renders it seen from the driver's seat. Original design, no real brand.
The game turns the picture, so the light comes from straight above: a side light would visibly orbit the wheel."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *

OUT = os.path.join(HERE, "../Assets/_Project/UI/Icons/Wheel.png")
FONT = os.path.join(HERE, "../Assets/_Project/UI/Fonts/Barlow-Bold.ttf")
SIZE = 512
R, THICK = 1.0, 0.118  # Ring radius and half thickness.


def grained(name, color, rough, grain, scale):
    """A material with a fine bump, so leather and soft plastic do not look like flat paint."""
    m = material(name, color, rough); nt = m.node_tree; b = nt.nodes["Principled BSDF"]
    co = nt.nodes.new("ShaderNodeTexCoord"); cells = nt.nodes.new("ShaderNodeTexVoronoi"); cells.inputs["Scale"].default_value = scale
    bump = nt.nodes.new("ShaderNodeBump"); bump.inputs["Strength"].default_value = grain; bump.inputs["Distance"].default_value = 0.015
    nt.links.new(co.outputs["Object"], cells.inputs["Vector"]); nt.links.new(cells.outputs["Distance"], bump.inputs["Height"])
    nt.links.new(bump.outputs["Normal"], b.inputs["Normal"])
    return m


def angle_between(a, b): return abs((a-b+180) % 360-180)


def ring_radius(deg):
    """Thicker where the thumbs rest, at ten and two o'clock."""
    return THICK+sum(0.032*math.exp(-(angle_between(deg, grip)/11)**2) for grip in (30, 150))


def on_ring(deg, radius=R, z=0.0):
    a = math.radians(deg); return (radius*math.cos(a), radius*math.sin(a), z)


def arc(name, start, end, mat, extra=0.0, steps=96):
    degs = [start+(end-start)*i/steps for i in range(steps+1)]
    return tube(name, [on_ring(d) for d in degs], [ring_radius(d)+extra for d in degs], mat, sides=28, closed=end-start >= 360)


def stitches(mat):
    """Short dashes of thread along both shoulders of the ring."""
    out = []
    for side in (-1, 1):
        for i in range(130):
            deg = i*360/130
            if angle_between(deg, 90) < 9: continue  # Covered by the top marker.
            r = ring_radius(deg); tilt = math.radians(48)
            a, b = (on_ring(d, R+side*r*math.sin(tilt), r*math.cos(tilt)-0.002) for d in (deg-0.8, deg+0.8))
            out.append(tube(f"stitch{side}{i}", [a, b], 0.0062, mat, sides=6))
    return out


def spoke(name, deg, inner_half, outer_half, mat, z=-0.045, thick=0.075, start=0.2, end=R):
    """A tapered bar from the hub to the ring, pointing along +x before it is turned into place."""
    outline = fillet([(start, -inner_half), (end, -outer_half), (end, outer_half), (start, inner_half)], 0.04)
    o = slab(name, "z", outline, z-thick/2, z+thick/2, 0.03, mat, seg=4)
    o.data.transform(Matrix.Rotation(math.radians(deg), 4, "Z"))
    return o


def wheel():
    leather = grained("leather", (0.026, 0.023, 0.021), 0.33, 0.28, 70)
    soft = grained("soft", (0.016, 0.016, 0.018), 0.45, 0.14, 100)
    silver = material("silver", (0.30, 0.31, 0.33), 0.34, 1.0)
    thread = material("thread", (0.42, 0.27, 0.10), 0.55)
    marker = grained("marker", (0.72, 0.36, 0.010), 0.36, 0.28, 70)

    parts = [arc("ring", 0, 360, leather), arc("marker", 83, 97, marker, extra=0.004, steps=16)]
    parts += stitches(thread)

    for deg, inner, outer in ((-6, 0.25, 0.15), (186, 0.25, 0.15), (270, 0.20, 0.135)):
        bar = spoke(f"spoke{deg}", deg, inner, outer, soft)
        inlay = spoke(f"inlay{deg}", deg, inner*0.30, outer*0.36, silver, z=-0.012, thick=0.022, start=0.46, end=R-0.22)
        parts += [bar, inlay]

    # Horn pad: wider above than below, with a chrome badge.
    pad = fillet([(-0.40, 0.25), (0.40, 0.25), (0.31, -0.25), (-0.31, -0.25)], [0.17, 0.17, 0.2, 0.2], seg=10)
    parts.append(slab("pad", "z", pad, -0.09, 0.085, 0.07, soft, seg=6))
    parts.append(tube("seam", [(x, y, 0.086) for x, y in grow(pad, -0.085)], 0.006, material("seam", (0.004, 0.004, 0.004), 0.7), sides=6, closed=True))
    parts.append(lathe("bezel", [(0.118, 0.078), (0.150, 0.088), (0.142, 0.108), (0.118, 0.104)], silver, seg=64, axis="z"))
    parts.append(lathe("badge", [(0.0, 0.078), (0.118, 0.078), (0.108, 0.100), (0.0, 0.108)], soft, seg=64, axis="z", closed=False))
    parts.append(text("letters", "AO", 0.125, silver, depth=0.012, matrix=Matrix.Translation((0, 0, 0.108)), font=FONT))

    for o in parts: smooth(o, 40)


def render(path):
    s = bpy.context.scene
    world = bpy.data.worlds.new("w"); s.world = world; world.use_nodes = True
    back = world.node_tree.nodes["Background"]; back.inputs[0].default_value = (0.55, 0.60, 0.68, 1); back.inputs[1].default_value = 0.6

    def lamp(name, energy, size, height, color):
        light = bpy.data.lights.new(name, "AREA"); light.shape = "DISK"; light.size = size; light.energy = energy; light.color = color
        o = bpy.data.objects.new(name, light); s.collection.objects.link(o); o.location = (0, 0, height)

    lamp("key", 80, 0.7, 2.0, (1.0, 0.94, 0.86))
    lamp("fill", 45, 6.0, 3.0, (0.85, 0.90, 1.0))

    camera = bpy.data.cameras.new("cam"); camera.type = "ORTHO"; camera.ortho_scale = 2*(R+THICK+0.05)
    eye = bpy.data.objects.new("cam", camera); s.collection.objects.link(eye); eye.location = (0, 0, 5); s.camera = eye
    cycles(160)
    s.render.film_transparent = True; s.view_settings.view_transform = "AgX"; s.view_settings.look = "AgX - Medium High Contrast"
    s.render.resolution_x = s.render.resolution_y = SIZE
    s.render.image_settings.file_format = "PNG"; s.render.image_settings.color_mode = "RGBA"; s.render.filepath = os.path.abspath(path)
    bpy.ops.render.render(write_still=True)


reset(); wheel(); render(sys.argv[sys.argv.index("--")+1] if "--" in sys.argv and sys.argv[-1] != "--" else OUT)
