"""Builds the pickup "Si Engkel" and the traffic vehicles. Original design, no real brand."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *

W = 0.83            # Half width of the body.
FRONT_AXLE, REAR_AXLE, WHEEL_R, TRACK = 1.35, -1.30, 0.36, 0.72
BOX_W, BOX_REAR, BOX_FRONT, BOX_FLOOR, BOX_TOP = 0.90, -2.07, -0.06, 0.80, 2.30


def mats():
    return dict(
        paint=material("paint", (0.80, 0.80, 0.80), 0.22), rubber=material("rubber", (0.018, 0.018, 0.019), 0.75),
        plastic=material("plastic", (0.035, 0.036, 0.038), 0.55), glass=material("glass", (0.02, 0.025, 0.028), 0.04, alpha=0.55),
        lens=material("lens", (0.55, 0.58, 0.60), 0.03, alpha=0.18), chrome=material("chrome", (0.75, 0.76, 0.78), 0.12, 1.0), steel=material("steel", (0.33, 0.34, 0.35), 0.42, 0.85),
        frame=material("frame", (0.03, 0.03, 0.032), 0.6, 0.2), bed=material("bed", (0.16, 0.17, 0.18), 0.55, 0.35),
        red=material("red", (0.55, 0.012, 0.01), 0.12), amber=material("amber", (0.75, 0.22, 0.01), 0.12),
        clear=material("clear", (0.78, 0.80, 0.82), 0.08, 0.35), white=material("white", (0.85, 0.85, 0.83), 0.45),
        black=material("black", (0.01, 0.01, 0.01), 0.5), interior=material("interior", (0.05, 0.05, 0.055), 0.8),
        seat=material("seat", (0.10, 0.09, 0.08), 0.85), yellow=material("yellow", (0.85, 0.50, 0.03), 0.4))


def width_at(z):
    t = max(0.0, z-1.02)/0.9
    return W-0.012*max(0, 0.75-z)/0.35-0.125*t**1.25


def body_warp(v):
    k = min(1, max(0, (v.y-0.9)/0.7)); k = k*k*(3-2*k)
    return Vector((v.x*width_at(v.z), v.y-0.10*k*v.x**2-0.03*k*v.x**6, v.z))


CAB = [(-0.02, 0.40), (1.98, 0.40), (2.03, 0.62), (2.045, 0.90), (1.99, 1.06), (1.47, 1.80), (1.26, 1.885), (0.62, 1.925), (0.10, 1.885), (0.0, 1.78)]
CAB_R = [0.03, 0.08, 0.2, 0.2, 0.12, 0.13, 0.3, 0.5, 0.13, 0.12]


def shell(profile, radii, inset=0.0, name="body"):
    base = grow(fillet(profile, radii, 6), -inset); r = 0.085; e = 1-inset/W; rings = []
    for k in range(7):
        a = math.pi/2*k/6; rings.append((-e+r*(1-math.cos(a)), grow(base, -r*(1-math.sin(a)))))
    rings += [(-e+r+(2*(e-r))*k/14, base) for k in range(1, 14)]
    rings += [(-t, o) for t, o in reversed(rings[:7])]
    o = loft(name, "x", rings); slice_mesh(o, "z", [0.45+0.09*k for k in range(17)]); return warp(o, body_warp)


def opening(body, profile, radii, axis, outline, lo, hi, m, parts, seal=0.022, depth=0.055, glass="glass", corner=0.06):
    """Cuts a window with a rubber seal and an inset pane that follows the bodywork."""
    o = fillet(outline, corner, 5)
    ring = boolean(boolean(boolean(shell(profile, radii, -0.004), shell(profile, radii, 0.018), "DIFFERENCE"),
                   prism("p", axis, grow(o, seal), lo, hi), "INTERSECT"), prism("p", axis, o, lo-1, hi+1))
    ring.data.materials.clear(); ring.data.materials.append(m["rubber"]); parts.append(ring)
    pane = boolean(boolean(shell(profile, radii, 0.012), shell(profile, radii, 0.017)), prism("p", axis, grow(o, 0.004), lo, hi), "INTERSECT")
    pane.data.materials.clear(); pane.data.materials.append(m[glass]); parts.append(pane)
    boolean(body, prism("p", axis, o, lo, hi))


def groove(body, axis, outline, lo, hi, w=0.007, r=0.05):
    o = fillet(outline, r, 5)
    boolean(body, boolean(prism("g", axis, grow(o, w/2), lo, hi), prism("g", axis, grow(o, -w/2), lo-1, hi+1)))


def wheel(m, name="Wheel"):
    R, hw = WHEEL_R, 0.092
    tyre = lathe("tyre", [(0.200, -hw*0.80), (0.215, -hw*0.98), (0.255, -hw*1.10), (0.300, -hw*1.08), (0.335, -hw*0.98), (0.351, -hw*0.84), (R, -hw*0.62),
                          (R+.001, -0.034), (0.350, -0.031), (0.350, -0.025), (R+.001, -0.022), (R+.001, 0.022), (0.350, 0.025), (0.350, 0.031), (R+.001, 0.034),
                          (R, hw*0.62), (0.351, hw*0.84), (0.335, hw*0.98), (0.300, hw*1.08), (0.255, hw*1.10), (0.215, hw*0.98), (0.200, hw*0.80)], m["rubber"], 60)
    # Shoulder blocks: every other segment sits a little lower.
    for v in tyre.data.vertices:
        r = math.hypot(v.co.y, v.co.z); a = round((math.atan2(v.co.z, v.co.y) % (2*math.pi))/(2*math.pi)*60)
        if r > 0.345 and abs(v.co.x) > 0.04 and a % 3 == 0: v.co.y *= 0.972; v.co.z *= 0.972
    parts = [tyre]
    # Pressed steel rim; the outside is +X.
    parts.append(lathe("rim", [(0.200, -0.075), (0.216, -0.085), (0.216, -0.078), (0.198, -0.060), (0.190, 0.030), (0.205, 0.062), (0.219, 0.074), (0.219, 0.084), (0.205, 0.080),
                               (0.186, 0.052), (0.176, 0.030), (0.150, 0.026), (0.118, 0.045), (0.090, 0.050), (0.072, 0.046), (0.060, 0.050), (0.0, 0.050), (0.0, 0.040), (0.08, 0.030), (0.15, 0.012), (0.17, 0.0), (0.18, -0.055)], m["steel"], 48, closed=False))
    rim = parts[-1]
    for k in range(10):
        a = 2*math.pi*k/10
        h = lathe("vent", [(0.0, -0.06), (0.017, -0.06), (0.017, 0.09), (0.0, 0.09)], m["black"], 12, closed=False, center=(0, 0.147*math.cos(a), 0.147*math.sin(a)))
        parts.append(warp(h, lambda v: Vector((min(v.x, 0.0285), v.y, v.z))))
    for k in range(5):
        a = 2*math.pi*k/5
        parts.append(lathe("nut", [(0, 0.03), (0.0115, 0.03), (0.0115, 0.062), (0.008, 0.066), (0, 0.066)], m["chrome"], 6, closed=False, center=(0, 0.055*math.cos(a), 0.055*math.sin(a))))
    parts.append(lathe("cap", [(0, 0.04), (0.034, 0.04), (0.034, 0.066), (0.026, 0.076), (0, 0.079)], m["chrome"], 24, closed=False))
    return smooth(join(name, parts), 40)


def front_details(b, prof, rad, m, parts):
    for s in (-1, 1):
        x0, x1 = sorted((s*0.40, s*0.665)); opening(b, prof, rad, "y", rect(x0, 0.735, x1, 0.90), 1.6, 2.3, m, parts, 0.012, glass="lens", corner=0.035)
        x0, x1 = sorted((s*0.42, s*0.65)); parts.append(slab("refl", "y", fillet(rect(x0, 0.748, x1, 0.888), 0.03), 1.86, 1.93, 0.02, m["chrome"]))
        parts.append(lathe("bulb", [(0, 1.96), (0.05, 1.955), (0.062, 1.93), (0.062, 1.90), (0, 1.90)], m["clear"], 24, "y", (s*0.52, 0, 0.818), closed=False))
        x0, x1 = sorted((s*0.685, s*0.765)); opening(b, prof, rad, "y", rect(x0, 0.735, x1, 0.90), 1.3, 2.3, m, parts, 0.008, glass="amber", corner=0.02)
    # Grille.
    g = fillet(rect(-0.355, 0.745, 0.355, 0.89), 0.03); boolean(b, prism("g", "y", g, 1.9, 2.3))
    parts.append(prism("gback", "y", grow(g, -0.002), 1.90, 1.955, m["black"]))
    for k in range(4): parts.append(box("slat", (-0.35, 1.955, 0.762+0.031*k), (0.35, 2.028, 0.774+0.031*k), m["plastic"], 0.004))
    parts.append(slab("badge", "y", fillet(rect(-0.09, 0.79, 0.09, 0.845), 0.02), 2.0, 2.046, 0.006, m["chrome"]))
    parts.append(text("t", "ENGKEL", 0.036, m["black"], 0.004, Matrix.Translation((0, 2.047, 0.8175)) @ Matrix.Rotation(math.pi, 4, "Z") @ Matrix.Rotation(math.pi/2, 4, "X")))
    # Bumper follows the curved nose.
    bumper = slab("bumper", "z", fillet([(-0.86, 1.55), (0.86, 1.55), (0.86, 1.90), (0.76, 2.02), (0.4, 2.09), (0, 2.105), (-0.4, 2.09), (-0.76, 2.02), (-0.86, 1.90)], [0.02, 0.02, 0.09, 0.15, 0.6, 0.6, 0.6, 0.15, 0.09]), 0.36, 0.60, 0.035, m["plastic"], 3)
    boolean(bumper, prism("g", "y", fillet(rect(-0.34, 0.40, 0.34, 0.455), 0.02), 2.06, 2.3)); parts.append(bumper)
    for s in (-1, 1): parts.append(lathe("fog", [(0, 2.074), (0.035, 2.07), (0.042, 2.05), (0.042, 1.98), (0, 1.98)], m["clear"], 20, "y", (s*0.54, 0, 0.475), closed=False))
    plate(parts, m, 2.108, 0.53, True)
    # Wipers.
    for s in (-0.42, 0.22):
        parts.append(tube("wiper", [(s, 2.005, 1.075), (s+0.10, 1.905, 1.20), (s+0.33, 1.80, 1.315)], 0.006, m["black"], 5))
        parts.append(tube("blade", [(s+0.10, 1.925, 1.175), (s+0.46, 1.79, 1.33)], 0.007, m["black"], 4))


def plate(parts, m, y, z, front, body="B 1945 MB"):
    lo, hi = (y-0.004, y+0.006) if front else (y-0.006, y+0.004)
    parts.append(slab("plate", "y", fillet(rect(-0.20, z-0.063, 0.20, z+0.063), 0.012), lo, hi, 0.002, m["white"]))
    r = Matrix.Rotation(math.pi/2, 4, "X"); r = Matrix.Rotation(math.pi, 4, "Z") @ r if front else r
    parts.append(text("t", body, 0.078, m["black"], 0.002, Matrix.Translation((0, hi if front else lo, z)) @ r))


def cab_common(b, prof, rad, m, parts):
    opening(b, prof, rad, "y", [(-0.70, 1.115), (0.70, 1.115), (0.615, 1.775), (-0.615, 1.775)], 1.25, 2.4, m, parts, 0.028, corner=0.08)
    door = [(0.36, 0.50), (0.88, 0.50), (0.965, 0.72), (1.62, 0.90), (1.70, 1.06), (1.36, 1.825), (0.36, 1.86)]
    for s in (-1, 1):
        lo, hi = sorted((s*0.55, s*1.0))
        opening(b, prof, rad, "x", [(0.43, 1.10), (1.60, 1.10), (1.31, 1.755), (0.43, 1.785)], lo, hi, m, parts, 0.018, corner=0.05)
        groove(b, "x", door, *sorted((s*0.74, s*1.0)))
        # Handle in a small recess, mirror, step, side lamp.
        boolean(b, prism("g", "x", fillet(rect(0.42, 0.925, 0.60, 0.985), 0.02), *sorted((s*0.805, s*1.0))))
        parts.append(box("handle", (min(s*0.808, s*0.832), 0.43, 0.945), (max(s*0.808, s*0.832), 0.59, 0.972), m["plastic"], 0.008))
        parts.append(tube("arm", [(s*0.79, 1.60, 1.09), (s*0.92, 1.66, 1.13), (s*0.945, 1.665, 1.20)], 0.013, m["plastic"], 8))
        parts.append(slab("mirror", "y", fillet([(s*0.865, 1.17), (s*1.03, 1.17), (s*1.03, 1.42), (s*0.865, 1.42)], 0.035), 1.625, 1.69, 0.018, m["plastic"], 3))
        parts.append(slab("mglass", "y", fillet([(s*0.88, 1.185), (s*1.015, 1.185), (s*1.015, 1.405), (s*0.88, 1.405)], 0.025), 1.6235, 1.64, 0.001, m["chrome"], 1))
        parts.append(slab("lamp", "x", fillet(rect(1.80, 0.66, 1.86, 0.70), 0.012), *sorted((s*0.80, s*0.815)), 0.004, m["amber"]))
    boolean(b, prism("cavity", "x", fillet([(0.10, 0.84), (1.72, 0.84), (1.84, 1.0), (1.42, 1.72), (1.2, 1.80), (0.12, 1.80)], 0.05), -0.60, 0.60))
    # Interior seen through the glass.
    parts.append(box("dash", (-0.62, 1.52, 0.86), (0.62, 1.86, 1.08), m["interior"], 0.05))
    for x in (-0.36, 0.36):
        parts.append(box("seat", (x-0.24, 0.55, 0.80), (x+0.24, 1.05, 0.98), m["seat"], 0.05, 3))
        parts.append(move(box("back", (x-0.23, 0.38, 0.92), (x+0.23, 0.50, 1.45), m["seat"], 0.05, 3), rot=(8, "X"), pivot=(x, 0.44, 0.95)))
        parts.append(box("head", (x-0.13, 0.30, 1.47), (x+0.13, 0.39, 1.62), m["seat"], 0.04, 3))
    w = lathe("steering", [(0.19+0.014*math.cos(a), 0.014*math.sin(a)) for a in (2*math.pi*k/8 for k in range(8))], m["black"], 28, "z")
    hub = slab("hub", "z", fillet(rect(-0.18, -0.035, 0.18, 0.035), 0.02), -0.02, 0.0, 0.004, m["black"])
    for o in (w, hub): parts.append(move(o, 0.36, 1.24, 1.18, rot=(35, "X")))
    parts.append(move(box("column", (0.335, 1.26, 1.13), (0.385, 1.56, 1.18), m["black"], 0.01), rot=(-14, "X"), pivot=(0.36, 1.26, 1.155)))


def arches(b, axles, m, parts):
    for y in axles:
        for s in (-1, 1):
            c = [(y+0.435*math.cos(a), WHEEL_R+0.02+0.435*math.sin(a)) for a in (2*math.pi*k/40 for k in range(40))]
            boolean(b, prism("arch", "x", c, *sorted((s*0.50, s*1.2))))
            pts = [(s*(W+0.004), y+0.437*math.cos(a), WHEEL_R+0.02+0.437*math.sin(a)) for a in (math.radians(5+170*k/20) for k in range(21))]
            pts = [p for p in pts if p[2] > 0.44]
            parts.append(tube("lip", pts, 0.016, m["plastic"], 6))


def chassis(m, parts, rear=-2.02):
    for s in (-1, 1):
        parts.append(box("rail", (s*0.36-0.035, rear, 0.50), (s*0.36+0.035, 1.75, 0.62), m["frame"], 0.008))
        for k in range(4): parts.append(tube("leaf", [(s*0.47, REAR_AXLE-0.52+0.09*k, 0.46-0.022*k), (s*0.47, REAR_AXLE-0.25, 0.37-0.012*k), (s*0.47, REAR_AXLE, 0.335-0.012*k), (s*0.47, REAR_AXLE+0.25, 0.37-0.012*k), (s*0.47, REAR_AXLE+0.52-0.09*k, 0.46-0.022*k)], 0.011, m["frame"], 6))
    for y in (-1.95, -1.6, -0.9, -0.3, 0.3): parts.append(box("cross", (-0.36, y-0.03, 0.52), (0.36, y+0.03, 0.60), m["frame"], 0.006))
    parts.append(lathe("axle", [(0, -0.64), (0.042, -0.64), (0.045, -0.16), (0.12, -0.09), (0.13, 0), (0.12, 0.09), (0.045, 0.16), (0.042, 0.64), (0, 0.64)], m["frame"], 20, "x", (0, REAR_AXLE, WHEEL_R), closed=False))
    parts.append(tube("shaft", [(0, REAR_AXLE+0.12, 0.38), (0, 0.6, 0.50)], 0.035, m["frame"], 10))
    parts.append(tube("exhaust", [(-0.22, 0.4, 0.44), (-0.22, -0.7, 0.44), (-0.20, -1.0, 0.52), (-0.20, -1.55, 0.52), (-0.24, -1.8, 0.42), (-0.24, -2.10, 0.40)], 0.024, m["steel"], 10))
    parts.append(slab("muffler", "y", fillet(rect(-0.32, 0.36, -0.12, 0.50), 0.06), -0.68, -0.2, 0.02, m["steel"]))
    parts.append(box("tank", (0.42, -0.72, 0.36), (0.70, 0.02, 0.62), m["frame"], 0.05, 3))
    parts.append(box("battery", (-0.68, -0.45, 0.40), (-0.42, -0.10, 0.62), m["frame"], 0.02))


def lamps(m, parts, x, y, z0=0.56, z1=0.76):
    """Rear lamp cluster: red, amber, clear."""
    for s in (-1, 1):
        a, b = sorted((s*(x-0.06), s*(x+0.06))); h = (z1-z0)/3
        parts.append(slab("lampbox", "y", fillet(rect(a-0.008, z0-0.008, b+0.008, z1+0.008), 0.015), y, y+0.06, 0.004, m["black"]))
        for k, c in enumerate(("clear", "amber", "red")):
            parts.append(slab("lens", "y", fillet(rect(a, z0+h*k+0.003, b, z0+h*(k+1)-0.003), 0.008), y-0.018, y+0.02, 0.006, m[c]))


def pickup(m):
    parts, b = [], shell(CAB, CAB_R); b.name = "cab"
    arches(b, [FRONT_AXLE], m, parts); front_details(b, CAB, CAB_R, m, parts); cab_common(b, CAB, CAB_R, m, parts)
    opening(b, CAB, CAB_R, "y", rect(-0.50, 1.24, 0.50, 1.68), -0.4, 0.3, m, parts, 0.02, corner=0.07)
    groove(b, "y", rect(-0.62, 1.12, 0.62, 1.78), -0.4, 0.018, 0.006)
    b.data.materials.clear(); b.data.materials.append(m["paint"]); parts.append(b)
    chassis(m, parts); bed(m, parts); rear_end(m, parts)
    return smooth(tidy(join("Pickup", parts)), 35)


def rear_end(m, parts):
    """What both delivery vehicles carry below the back of the load."""
    lamps(m, parts, 0.66, -2.05, 0.50, 0.70)
    parts.append(box("rbumper", (-0.52, -2.09, 0.47), (0.52, -2.01, 0.56), m["frame"], 0.012)); plate(parts, m, -2.092, 0.635, False)
    parts.append(box("platebar", (-0.22, -2.087, 0.55), (0.22, -2.05, 0.70), m["frame"], 0.006))
    for s in (-1, 1):
        parts.append(box("flap", (s*0.72-0.10, REAR_AXLE-0.47, 0.22), (s*0.72+0.10, REAR_AXLE-0.458, 0.70), m["rubber"], 0.004))
        parts.append(slab("reflector", "y", fillet(rect(s*0.40-0.05, 0.50, s*0.40+0.05, 0.535), 0.008), -2.098, -2.085, 0.003, m["red"]))



def bed(m, parts):
    y0, y1, z0, z1 = -2.04, -0.07, 0.80, 1.16
    parts.append(box("floor", (-0.82, y0, z0-0.05), (0.82, y1, z0+0.012), m["bed"], 0.008))
    for k in range(17): parts.append(box("rib", (-0.755+0.09*k, y0+0.05, z0+0.01), (-0.715+0.09*k, y1-0.05, z0+0.024), m["bed"], 0.006))
    for y in (-1.95, -1.5, -1.05, -0.6, -0.15): parts.append(box("bearer", (-0.78, y-0.03, 0.62), (0.78, y+0.03, z0-0.045), m["frame"], 0.006))

    def panel(axis, a0, a1, lo, hi, ribs):
        """Drop side pressed from sheet steel, with a rolled top rail."""
        o = slab("panel", axis, fillet(rect(a0, z0-0.03, a1, z1), 0.012), lo, hi, 0.005, m["paint"])
        mid, n = (lo+hi)/2, (a1-a0)/ribs
        for k in range(ribs):
            r = fillet(rect(a0+n*k+0.055, z0+0.055, a0+n*(k+1)-0.055, z1-0.085), 0.025)
            for l, h, d in ((lo-0.1, lo+0.009, 0), (hi-0.009, hi+0.1, 0)): boolean(o, prism("press", axis, r, l, h))
        parts.append(o)
        rail = {"x": [(mid, a0+0.01, z1), (mid, a1-0.01, z1)], "y": [(a0+0.01, mid, z1), (a1-0.01, mid, z1)]}[axis]
        parts.append(tube("rail", rail, 0.021, m["paint"], 10))

    for s in (-1, 1): panel("x", y0+0.03, y1, *sorted((s*0.800, s*0.835)), 5)
    panel("y", -0.80, 0.80, y0-0.015, y0+0.02, 3); panel("y", -0.80, 0.80, y1-0.01, y1+0.02, 4)
    for s in (-1, 1):
        for y in (y0+0.005, y1): parts.append(box("post", (s*0.82-0.03, y-0.03, z0-0.06), (s*0.82+0.03, y+0.03, z1+0.035), m["paint"], 0.010))
        parts.append(box("latch", (s*0.77-0.035, y0-0.036, z1-0.12), (s*0.77+0.035, y0-0.012, z1-0.05), m["steel"], 0.006))
        parts.append(tube("lever", [(s*0.74, y0-0.042, z1-0.085), (s*0.64, y0-0.046, z1-0.085)], 0.008, m["steel"], 8))
        for y in (-1.62, -1.05, -0.48):
            parts.append(box("hinge", (min(s*0.832, s*0.850), y-0.05, z0-0.045), (max(s*0.832, s*0.850), y+0.05, z0+0.02), m["steel"], 0.005))
            parts.append(tube("hook", [(s*0.842, y+0.24, z0-0.02), (s*0.868, y+0.24, z0-0.045), (s*0.868, y+0.30, z0-0.045), (s*0.842, y+0.30, z0-0.02)], 0.006, m["steel"], 6))
    for x in (-0.45, 0.45): parts.append(box("thinge", (x-0.06, y0-0.032, z0-0.045), (x+0.06, y0-0.012, z0+0.02), m["steel"], 0.005))
    # Headboard protecting the cab, with bars.
    yb = y1-0.005
    parts.append(tube("hoop", [(-0.76, yb, z1), (-0.76, yb, 1.80), (-0.72, yb, 1.86), (0.72, yb, 1.86), (0.76, yb, 1.80), (0.76, yb, z1)], 0.021, m["paint"], 10))
    parts.append(tube("bar", [(-0.76, yb, 1.50), (0.76, yb, 1.50)], 0.014, m["paint"], 8))
    for x in (-0.5, -0.25, 0, 0.25, 0.5): parts.append(tube("vbar", [(x, yb, z1), (x, yb, 1.86)], 0.011, m["paint"], 8))


def cargo_box(m, parts):
    """Closed insulated body with two rear doors."""
    x, y0, y1, z0, z1 = BOX_W, BOX_REAR, BOX_FRONT, BOX_FLOOR, BOX_TOP
    for y in (-1.95, -1.5, -1.05, -0.6, -0.15): parts.append(box("bearer", (-0.78, y-0.03, 0.62), (0.78, y+0.03, z0), m["frame"], 0.006))
    parts.append(box("shell", (-x, y0, z0), (x, y1, z1), m["paint"], 0.025, 3))
    # Aluminium extrusions protect every edge.
    for s in (-1, 1):
        for y in (y0, y1): parts.append(box("corner", (s*x-0.028, y-0.028, z0-0.02), (s*x+0.028, y+0.028, z1+0.01), m["steel"], 0.012))
        for z in (z0, z1): parts.append(box("edge", (s*x-0.028, y0, z-0.028), (s*x+0.028, y1, z+0.028), m["steel"], 0.012))
        for k in range(1, 3): parts.append(box("seam", (s*x-0.002, y0+(y1-y0)*k/3-0.004, z0+0.03), (s*x+0.003, y0+(y1-y0)*k/3+0.004, z1-0.03), m["steel"]))
        for y in (y0+0.14, y1-0.14): parts.append(slab("marker", "x", fillet(rect(y-0.04, z1-0.105, y+0.04, z1-0.07), 0.012), *sorted((s*x, s*(x+0.022))), 0.004, m["amber"]))
    for y in (y0, y1):
        for z in (z0, z1): parts.append(box("rail", (-x, y-0.028, z-0.028), (x, y+0.028, z+0.028), m["steel"], 0.012))
    # Doors: the gap between them, lock rods with their catches, and hinges.
    parts.append(box("gap", (-0.006, y0-0.004, z0+0.04), (0.006, y0+0.004, z1-0.04), m["black"]))
    for s in (-1, 1):
        parts.append(tube("rod", [(s*0.70, y0-0.026, z0+0.01), (s*0.70, y0-0.026, z1-0.01)], 0.014, m["steel"], 8))
        for z in (z0+0.05, z1-0.05): parts.append(box("catch", (s*0.70-0.045, y0-0.045, z-0.025), (s*0.70+0.045, y0-0.004, z+0.025), m["steel"], 0.006))
        parts.append(tube("handle", [(s*0.70, y0-0.040, z0+0.34), (s*0.46, y0-0.044, z0+0.34)], 0.012, m["steel"], 8))
        for z in (z0+0.22, (z0+z1)/2, z1-0.22): parts.append(box("hinge", (s*0.84-0.055, y0-0.018, z-0.035), (s*0.84+0.055, y0+0.004, z+0.035), m["steel"], 0.006))


def box_truck(m):
    """The pickup's cab and chassis with a closed body: the vehicle of the second level."""
    parts, b = [], shell(CAB, CAB_R); b.name = "cab"
    arches(b, [FRONT_AXLE], m, parts); front_details(b, CAB, CAB_R, m, parts); cab_common(b, CAB, CAB_R, m, parts)
    b.data.materials.clear(); b.data.materials.append(m["paint"]); parts.append(b)
    chassis(m, parts); cargo_box(m, parts); rear_end(m, parts)
    return smooth(tidy(join("BoxTruck", parts)), 35)

VAN = [(-1.98, 0.40), (1.98, 0.40), (2.03, 0.62), (2.045, 0.90), (1.99, 1.06), (1.47, 1.80), (1.26, 1.885), (0.0, 1.93), (-1.80, 1.90), (-1.97, 1.72), (-2.03, 1.05)]
VAN_R = [0.08, 0.08, 0.2, 0.2, 0.12, 0.13, 0.3, 0.9, 0.16, 0.2, 0.2]


def van(m):
    """Village minibus (angkot)."""
    parts, b = [], shell(VAN, VAN_R); b.name = "van"
    arches(b, [FRONT_AXLE, REAR_AXLE], m, parts); front_details(b, VAN, VAN_R, m, parts)
    # The seat area is hollow so daylight shows through the windows.
    boolean(b, prism("cavity", "x", fillet([(-1.88, 0.98), (0.2, 0.98), (0.2, 1.80), (-1.72, 1.80)], 0.05), -0.60, 0.60)); cab_common(b, VAN, VAN_R, m, parts)
    for s in (-1, 1):
        lo, hi = sorted((s*0.55, s*1.0))
        for y0, y1 in ((-0.70, 0.22), (-1.72, -0.84)): opening(b, VAN, VAN_R, "x", [(y0, 1.12), (y1, 1.12), (y1, 1.77), (y0+(0.08 if y0 < -1 else 0), 1.77)], lo, hi, m, parts, 0.018, corner=0.05)
        groove(b, "x", [(-0.76, 0.52), (0.29, 0.52), (0.29, 1.85), (-0.76, 1.85)], *sorted((s*0.74, s*1.0)))
    opening(b, VAN, VAN_R, "y", [(-0.60, 1.16), (0.60, 1.16), (0.53, 1.68), (-0.53, 1.68)], -2.4, -1.6, m, parts, 0.02, corner=0.07)
    groove(b, "y", [(-0.68, 0.62), (0.68, 0.62), (0.60, 1.78), (-0.60, 1.78)], -2.4, -1.93, 0.007)
    b.data.materials.clear(); b.data.materials.append(m["paint"]); parts.append(b)
    for y in (-0.25, -1.1): parts.append(box("bench", (-0.62, y-0.2, 0.85), (0.62, y+0.2, 1.22), m["seat"], 0.05))
    chassis(m, parts, -1.9); lamps(m, parts, 0.735, -2.035, 0.72, 0.98)
    parts.append(slab("rbumper", "z", fillet(rect(-0.84, -2.10, 0.84, -1.80), 0.07), 0.38, 0.56, 0.03, m["plastic"], 3)); plate(parts, m, -2.052, 0.80, False, "BM 17 AN")
    return smooth(tidy(join("Van", parts)), 35)


def tray(m, name="Tray"):
    """Stainless ompreng with its lid; the lid is pressed around five compartments."""
    st = material("stainless", (0.62, 0.63, 0.64), 0.24, 1.0); w, d, h = 0.178, 0.148, 0.088
    o = fillet(rect(-w, -d, w, d), 0.035, 3)
    rings = [(0.0, grow(o, -0.020)), (0.004, grow(o, -0.012)), (0.050, grow(o, -0.004)), (0.052, o), (0.061, o), (0.064, grow(o, -0.005)), (h-0.004, grow(o, -0.012)), (h, grow(o, -0.018))]
    b = loft(name, "z", rings, st)
    cells = [rect(-0.145, -0.118, 0.022, -0.006), rect(0.036, -0.118, 0.145, -0.006), rect(-0.145, 0.010, -0.055, 0.118), rect(-0.042, 0.010, 0.050, 0.118), rect(0.063, 0.010, 0.145, 0.118)]
    for c in cells: boolean(b, loft("c", "z", [(h-0.006, grow(fillet(c, 0.02, 2), -0.006)), (h+0.001, fillet(c, 0.02, 2)), (h+0.01, fillet(c, 0.02, 2))]))
    return smooth(tidy(b), 30)


if __name__ == "__main__":
    out = os.environ["SHOTS"]; reset(); m = mats(); which = sys.argv[-1]
    m["paint"].node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.02, 0.10, 0.32, 1)
    v = van(m) if which == "van" else pickup(m); print("TRIS", v.name, tris(v))
    w = wheel(m); print("TRIS wheel", tris(w))
    for x, y in ((-TRACK, FRONT_AXLE), (-TRACK, REAR_AXLE), (TRACK, REAR_AXLE)):
        c = copy(w); c.location = (x, y, WHEEL_R); c.rotation_euler = (0, 0, math.pi if x < 0 else 0)
    w.location = (TRACK, FRONT_AXLE, WHEEL_R)
    if which != "van":
        t = tray(m); print("TRIS tray", tris(t))
        for l in range(5):
            for i in range(4):
                for j in range(3):
                    c = copy(t); c.location = (-0.555+0.37*i, -1.80+0.31*j, 0.825+0.091*l)
        t.hide_render = True
    bpy.ops.mesh.primitive_plane_add(size=60); bpy.context.object.data.materials.append(material("floor", (0.18, 0.18, 0.18), 0.8))
    studio(os.environ["HDRI"])
    shot(out+f"/{which}_rear.png", (-2.6, -5.2, 2.3), (0, -0.2, 0.95)); shot(out+f"/{which}_front.png", (3.2, 4.9, 1.7), (0, 0.1, 0.95))
