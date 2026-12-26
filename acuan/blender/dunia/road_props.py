"""Traffic light, pedestrian crossing, fuel can and the fittings of the patrol car. Original designs, no real agency."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from buildings import *

BLACK, YELLOW, PAINT = (0.012, 0.012, 0.013), (0.80, 0.50, 0.02), (0.72, 0.72, 0.68)


def lamp_disc(name, mat, centers, r=0.115):
    """One object per colour, so the game can switch it on and off. Faces -Y, towards the driver."""
    B = Build()  # Vertex colours too: the game's shader multiplies by them.
    parts = [B.add(lathe(name, [(0, y-0.022), (r*0.6, y-0.018), (r, y), (0, y)], material(mat), 24, "y", (x, 0, z), closed=False), mat) for x, y, z in centers]
    return smooth(join(name, parts), 40)


def traffic_light():
    """Stands on the left shoulder; the arm reaches along +X over the lane."""
    B = Build()
    for k in range(5): B.pole(0, 0, k*0.3, (k+1)*0.3, .085, "Trim", YELLOW if k % 2 == 0 else BLACK, 12)
    B.pole(0, 0, 1.5, 6.75, .075, "Trim", (.20, .21, .22), 12)
    B.add(tube("arm", [(0, 0, 6.55), (2.75, 0, 6.55)], .055, None, 10), "Trim", (.20, .21, .22))
    B.add(tube("brace", [(0, 0, 5.7), (1.0, 0, 6.5)], .03, None, 8), "Trim", (.20, .21, .22))
    heads = ((2.45, 0.0, 5.98), (0.0, -0.20, 3.0))  # Hanging over the lane, and low on the pole.
    for x, y, z in heads:
        B.box((x-.19, y-.13, z-.50), (x+.19, y+.13, z+.50), "Trim", BLACK, .05)
        B.box((x-.23, y+.10, z-.54), (x+.23, y+.12, z+.54), "Trim", YELLOW, .01)  # Backboard edge, visible against the sky.
        for dz in (.31, 0, -.31):  # Hoods over the lenses.
            B.add(tube("hood", [(x+.14*math.cos(a), y-.20, z+dz+.14*math.sin(a)) for a in (math.pi*k/8 for k in range(9))], .016, None, 6), "Trim", BLACK)
    body = B.finish("TrafficLight", cells=1.2, ao=False)
    lamps = [lamp_disc(n, n, [(x, y-.13, z+dz) for x, y, z in heads]) for n, dz in (("LampRed", .31), ("LampYellow", 0), ("LampGreen", -.31))]
    return [body]+lamps


def crossing():
    """Origin is the stop line for traffic going +Y; the other direction stops 5 m further on."""
    B = Build()
    for k in range(10): B.box((-3.75+.78*k, 1.0, -.012), (-3.31+.78*k, 4.0, .012), "Trim", PAINT)
    B.box((-3.85, -.18, -.012), (-.12, .18, .012), "Trim", PAINT); B.box((.12, 4.82, -.012), (3.85, 5.18, .012), "Trim", PAINT)
    return [B.finish("Crossing", cells=1.0, ao=False)]


def fuel_can():
    B = Build(); red = (0.55, 0.02, 0.012)
    B.box((-.24, -.12, -.30), (.24, .12, .20), "Trim", red, .06)
    for s in (-1, 1):  # Pressed cross on both faces.
        for a, b in (((-.17, -.23), (.17, .13)), ((-.17, .13), (.17, -.23))):
            B.add(tube("rib", [(a[0], s*.122, a[1]), (b[0], s*.122, b[1])], .016, None, 8), "Trim", [c*.75 for c in red])
    B.add(tube("handle", [(-.14, 0, .19), (-.14, 0, .31), (.06, 0, .31), (.06, 0, .19)], .028, None, 8), "Trim", red)
    B.add(tube("neck", [(.15, 0, .18), (.21, 0, .30)], .04, None, 10), "Trim", red)
    B.add(tube("cap", [(.20, 0, .285), (.235, 0, .345)], .05, None, 10), "Trim", BLACK)
    for s in (-1, 1):
        B.box((-.17, min(s*.121, s*.137), -.095), (.17, max(s*.121, s*.137), .005), "Trim", YELLOW, .006)
        B.label("BENSIN", .072, BLACK, (0, s*.140, -.045), 0 if s < 0 else 180, .006)
    return [B.finish("Fuel", cells=0, ao=False)]


def police_kit():
    """Light bar, side stripes and lettering that turn the van into a patrol car."""
    B = Build(); blue = (0.008, 0.03, 0.22)
    B.box((-.62, .20, 1.91), (.62, .52, 1.99), "Trim", BLACK, .03)
    for s in (-1, 1):
        lo, hi = sorted((s*.822, s*.842))
        B.box((lo, -.93, .90), (hi, .88, 1.05), "Trim", blue, .004)
        B.box((lo, -.93, .86), (hi, .88, .885), "Trim", YELLOW)
        # Faces outwards on each side.
        B.add(text("t", "PATROLI", .24, material("Trim"), .01, Matrix.Translation((s*.846, -.30, .66)) @ Matrix.Rotation(math.radians(90*s), 4, "Z") @ Matrix.Rotation(math.pi/2, 4, "X"),
                   "/System/Library/Fonts/Supplemental/Arial Bold.ttf"), "Trim", blue)
    B.add(text("t", "PATROLI", .24, material("Trim"), .01, Matrix.Translation((0, -2.06, 1.16)) @ Matrix.Rotation(math.pi/2, 4, "X"),
               "/System/Library/Fonts/Supplemental/Arial Bold.ttf"), "Trim", blue)
    body = B.finish("PoliceKit", cells=0, ao=False)
    bars = []
    for name, x0, x1 in (("BarRed", -.58, -.06), ("BarBlue", .06, .58)):
        o = Build().add(box(name, (x0, .22, 1.98), (x1, .50, 2.12), None, .055, 3), name); o.name = name; bars.append(smooth(o, 40))
    return [body]+bars


if __name__ == "__main__":
    for name, make in (("TrafficLight", traffic_light), ("Crossing", crossing), ("Fuel", fuel_can), ("PoliceKit", police_kit)):
        reset(); export(f"{ART}/{name}.fbx", make())
    if "look" in sys.argv:
        reset(); objs = []
        for make, at in ((traffic_light, (-2.5, 0, 0)), (fuel_can, (1.5, -2, .4)), (police_kit, (3.0, 0, 0))):
            for o in make(): o.location = at; objs.append(o)
        lit = dict(LampRed=(1, .02, .01), BarRed=(1, .02, .01), BarBlue=(.02, .1, 1), LampYellow=(.08, .05, 0), LampGreen=(0, .05, .02))
        for name, c in lit.items():
            m = bpy.data.materials.get(name)
            if m: m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (*c, 1)
        preview(objs, f"{os.environ['SHOTS']}/props.png")
        nt = bpy.data.materials["Trim"].node_tree; vc = nt.nodes.new("ShaderNodeVertexColor"); vc.layer_name = "Color"
        nt.links.new(vc.outputs[0], nt.nodes["Principled BSDF"].inputs["Base Color"])
        shot(f"{os.environ['SHOTS']}/props.png", (2.0, -13, 4.5), (0.3, 0, 2.6), 46, (1400, 900), 32)
