"""Village buildings and roadside objects. UVs are in metres so tiling photo textures keep their real size."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
import random, numpy as np
ART = os.path.join(HERE, "../Assets/_Project/Art/Environment"); PHT = os.path.join(os.environ.get("PH", os.path.join(HERE, ".cache", "polyhaven")), "tex")
# name: (texture or None, metres per tile, colour, roughness, metal)
MATS = dict(Wall=("painted_plaster_wall", 2.5, (1, 1, 1), .8, 0), WallOld=("worn_plaster_wall", 3, (1, 1, 1), .8, 0), Roof=("clay_roof_tiles_02", 2.0, (1, 1, 1), .8, 0), RoofDark=("roof_tiles_14", 2.0, (1, 1, 1), .8, 0),
            Concrete=("concrete_floor_worn_001", 2.5, (1, 1, 1), .8, 0), Iron=("corrugated_iron", 2.0, (1, 1, 1), .45, .6), Trim=(None, 1, (1, 1, 1), .55, 0), Glass=(None, 1, (.03, .04, .045), .06, 0))
WOOD, WHITE, GREEN, DARK = (0.17, 0.075, 0.03), (0.75, 0.74, 0.70), (0.03, 0.16, 0.10), (0.03, 0.03, 0.032)


class Build:
    def __init__(self): self.parts = []

    def add(self, o, mat, tint=(1, 1, 1)):
        o.data.materials.clear(); o.data.materials.append(material(mat)); a = o.data.color_attributes.new("Color", "FLOAT_COLOR", "CORNER")
        a.data.foreach_set("color", list((*tint, 1))*len(o.data.loops)); self.parts.append(o); return o

    def box(self, lo, hi, mat, tint=(1, 1, 1), r=0.0): return self.add(box("b", lo, hi, None, r, 1), mat, tint)

    def wall(self, x0, x1, y, z0, z1, thick, mat, tint, holes=(), side=-1):
        """Wall along X with window or door holes: (x0, z0, x1, z1)."""
        o = box("w", (x0, min(y, y-side*thick), z0), (x1, max(y, y-side*thick), z1))
        for h in holes: boolean(o, box("h", (h[0], y-1, h[1]), (h[2], y+1, h[3])))
        return self.add(o, mat, tint)

    def window(self, x0, z0, x1, z1, y, frame=WOOD, panes=2, side=-1, sill=True, louvre=True):
        d = 0.05; f = lambda a, b, c, e, p=0.03: self.box((a, min(y+side*p, y-side*d), b), (c, max(y+side*p, y-side*d), e), "Trim", frame, 0.006)
        f(x0-.05, z0-.05, x1+.05, z0+.02); f(x0-.05, z1-.02, x1+.05, z1+.06); n = (x1-x0)/panes
        for k in range(panes+1): f(x0+n*k-.03, z0, x0+n*k+.03, z1)
        self.box((x0, min(y-side*.05, y-side*.06), z0), (x1, max(y-side*.05, y-side*.06), z1), "Glass")
        for k in range(panes): self.box((x0+n*k+.03, min(y-side*.045, y-side*.02), (z0+z1)/2-.012), (x0+n*(k+1)-.03, max(y-side*.045, y-side*.02), (z0+z1)/2+.012), "Trim", frame)
        if sill: self.box((x0-.12, min(y, y+side*.12), z0-.11), (x1+.12, max(y, y+side*.12), z0-.05), "Concrete", (.9, .9, .9), .01)
        if louvre:  # Typical air vents above Indonesian windows.
            for k in range(panes*2): c = x0+(x1-x0)*(k+.5)/(panes*2); self.box((c-.09, min(y+side*.004, y), z1+.14), (c+.09, max(y+side*.004, y), z1+.30), "Trim", DARK)

    def door(self, x0, x1, z0, z1, y, color=WOOD, leaves=1, side=-1):
        lo, hi = lambda a, b: min(y+side*a, y+side*b), lambda a, b: max(y+side*a, y+side*b)
        for a, b in ((x0-.07, x0), (x1, x1+.07)): self.box((a, lo(.03, -.08), z0), (b, hi(.03, -.08), z1+.07), "Trim", [c*.8 for c in color], .006)
        self.box((x0-.07, lo(.03, -.08), z1), (x1+.07, hi(.03, -.08), z1+.07), "Trim", [c*.8 for c in color], .006); n = (x1-x0)/leaves
        for k in range(leaves):
            a, b = x0+n*k, x0+n*(k+1); self.box((a+.005, lo(-.05, -.02), z0), (b-.005, hi(-.05, -.02), z1), "Trim", color)
            for p, q in ((.08, .42), (.50, .93)): self.box((a+.1, lo(-.02, -.004), z0+(z1-z0)*p), (b-.1, hi(-.02, -.004), z0+(z1-z0)*q), "Trim", [c*1.25 for c in color], .012)
            self.box((b-.10 if k % 2 == 0 else a+.06, lo(-.02, .03), z0+1.0), (b-.06 if k % 2 == 0 else a+.10, hi(-.02, .03), z0+1.14), "Trim", (.5, .5, .5), .008)

    def roof(self, x0, x1, y0, y1, z, pitch, over, mat, hip=0.0, tint=(1, 1, 1), gable=None, thick=0.07):
        """Ridge runs along X. hip=0 is a gable roof, hip=1 a full hip."""
        X0, X1, Y0, Y1 = x0-over, x1+over, y0-over, y1+over; ym = (y0+y1)/2; h = (Y1-Y0)/2*math.tan(math.radians(pitch)); e = z-over*math.tan(math.radians(pitch)); cut = hip*(Y1-Y0)/2
        bm = bmesh.new(); V = lambda x, y, zz: bm.verts.new((x, y, zz))
        a, b, c, d = V(X0, Y0, e), V(X1, Y0, e), V(X1, Y1, e), V(X0, Y1, e); r0, r1 = V(X0+cut, ym, e+h), V(X1-cut, ym, e+h)
        fs = [bm.faces.new(f) for f in ((a, b, r1, r0), (c, d, r0, r1))]
        if hip: fs += [bm.faces.new((b, c, r1)), bm.faces.new((d, a, r0))]
        ret = bmesh.ops.solidify(bm, geom=fs, thickness=thick); o = obj("roof", bm)
        if sum(p.area*p.normal.z for p in o.data.polygons if p.normal.z > 0) == 0: o.data.flip_normals()
        self.add(o, mat, tint); ridge = [(X0+cut-.05, ym, e+h+.03), (X1-cut+.05, ym, e+h+.03)]; cap = [c*.85 for c in tint]
        self.add(tube("ridge", ridge, .11, None, 8), mat if mat != "Iron" else "Trim", cap if mat != "Iron" else (.4, .4, .42))
        if hip:
            for cx, cy, r in ((X0, Y0, X0+cut), (X0, Y1, X0+cut), (X1, Y0, X1-cut), (X1, Y1, X1-cut)): self.add(tube("hipcap", [(cx, cy, e+.03), (r, ym, e+h+.03)], .085, None, 6), mat, cap)
        elif gable:
            for x, s in ((x0, 1), (x1-.12, 1)): self.add(prism("gable", "x", [(y0, z-.02), (y1, z-.02), (ym, z+(y1-y0)/2*math.tan(math.radians(pitch))-.02)], x, x+.12), gable[0], gable[1])
        for y in (Y0, Y1): self.box((X0, y-.015, e-.15), (X1, y+.015, e+.01), "Trim", WHITE if mat != "Iron" else WOOD)  # Fascia.
        self.box((x0-over*.9, y0-over*.9, e-.03), (x1+over*.9, y1+over*.9, e-.01), "Wall", (.8, .8, .78)) if hip else None

    def pole(self, x, y, z0, z1, r, mat="Trim", tint=WHITE, sides=10): return self.add(tube("p", [(x, y, z0), (x, y, z1)], r, None, sides), mat, tint)

    def label(self, body, size, color, pos, rot=0, depth=.012, bold=True):
        p = "/System/Library/Fonts/Supplemental/Arial Bold.ttf" if bold else "/System/Library/Fonts/Supplemental/Arial.ttf"
        m = Matrix.Translation(pos) @ Matrix.Rotation(math.radians(rot), 4, "Z") @ Matrix.Rotation(math.pi/2, 4, "X")
        return self.add(text("t", body, size, material("Trim"), depth, m, p if os.path.exists(p) else None), "Trim", color)

    def finish(self, name, cells=1.0, ao=True):
        o = join(name, self.parts); lo = np.min([v.co[:] for v in o.data.vertices], 0); hi = np.max([v.co[:] for v in o.data.vertices], 0)
        for axis, i in (("x", 0), ("y", 1), ("z", 2)):
            if cells: slice_big(o, axis, np.arange(lo[i]+cells*.5, hi[i], cells))
        bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4]); bm.to_mesh(o.data); bm.free()
        metres_uv(o); smooth(o, 30)
        if ao: occlusion(o)
        print(name, tris(o)); return o


def slice_big(o, axis, values):
    """Adds vertices to large faces only, so occlusion has somewhere to live."""
    bm = bmesh.new(); bm.from_mesh(o.data); n = Vector([axis == a for a in "xyz"]); i = "xyz".index(axis)
    for t in values:
        fs = [f for f in bm.faces if f.calc_area() > 0.7 and min(v.co[i] for v in f.verts) < t-.05 and max(v.co[i] for v in f.verts) > t+.05]
        if fs: bmesh.ops.bisect_plane(bm, geom=fs+list({e for f in fs for e in f.edges})+list({v for f in fs for v in f.verts}), plane_co=n*float(t), plane_no=n, dist=1e-4)
    bm.to_mesh(o.data); bm.free()


def metres_uv(o):
    me = o.data; uv = me.uv_layers.new(name="UVMap") if not me.uv_layers else me.uv_layers[0]; co = np.empty(len(me.vertices)*3); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3); out = np.zeros((len(me.loops), 2))
    for p in me.polygons:
        n = p.normal; u = Vector((1, 0, 0)) if abs(n.z) > .985 else Vector((-n.y, n.x, 0)).normalized(); v = n.cross(u); s = MATS[me.materials[p.material_index].name][1]
        for li in p.loop_indices: c = co[me.loops[li].vertex_index]; out[li] = (c @ np.array(u)/s, c @ np.array(v)/s)
    uv.data.foreach_set("uv", out.ravel())


def occlusion(o, distance=2.2, extra_ground=True):
    """Bakes ambient occlusion and multiplies it into the vertex tint."""
    s = bpy.context.scene; cycles(64); s.world = s.world or bpy.data.worlds.new("w"); s.world.light_settings.distance = distance
    g = None
    if extra_ground: bpy.ops.mesh.primitive_plane_add(size=120, location=(0, 0, -.002)); g = bpy.context.object
    me = o.data; ao = me.color_attributes.new("AO", "FLOAT_COLOR", "CORNER"); me.color_attributes.active_color = ao; me.attributes.active_color = ao
    bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active = o
    bpy.ops.object.bake(type="AO", target="VERTEX_COLORS"); a = np.empty(len(me.loops)*4, np.float32); c = a.copy(); me.color_attributes["AO"].data.foreach_get("color", a); me.color_attributes["Color"].data.foreach_get("color", c)
    a, c = a.reshape(-1, 4), c.reshape(-1, 4); k = np.maximum(np.clip(a[:, :1], 0, 1)**0.9, .22)
    up = np.zeros(len(me.loops), bool)  # Open sky above roofs: leave them evenly lit.
    for p in me.polygons:
        if p.normal.z > .3 and me.materials[p.material_index].name in ("Roof", "RoofDark", "Iron"): up[list(p.loop_indices)] = True
    k[up] = 1; c[:, :3] *= .25+.75*k; me.color_attributes["Color"].data.foreach_set("color", c.ravel()); me.color_attributes.remove(me.color_attributes["AO"])
    if g: bpy.data.objects.remove(g)


# ---- Buildings (front faces -Y, origin at the middle of the front edge) ------------------------------
def house(kind):
    B = Build(); r = random.Random(kind); W, D, H, f = ((8.0, 8.5, 3.2, .35), (9.5, 7.5, 3.3, .45), (6.6, 8.0, 3.1, .30))[kind]; x0, x1, y0, y1 = -W/2, W/2, 2.2, 2.2+D
    color = ((.62, .78, .66), (.92, .80, .55), (.60, .74, .86))[kind]; low = ((.10, .22, .16), (.33, .12, .06), (.10, .16, .30))[kind]; frame = (WHITE, WOOD, WHITE)[kind]; roof = ("Roof", "RoofDark", "Roof")[kind]; z = f
    B.box((x0-.15, 0, 0), (x1+.15, y1+.1, f), "Concrete", (.85, .83, .8), .02); B.box((x0+1.2, -.35, 0), (x1-1.2, 0, f*.5), "Concrete", (.8, .8, .78), .02)
    cx = (-.9, 0, .8)[kind]; wins = [(x0+.7, z+.9, cx-1.05, z+2.2), (cx+1.05, z+.9, x1-.7, z+2.2)]; wins = [w for w in wins if w[2]-w[0] > .8]
    B.wall(x0, x1, y0, z, z+H, .14, "Wall", color, [(cx-.75, z, cx+.75, z+2.15)]+wins)
    B.wall(x0, x1, y0-.012, z, z+.75, .10, "Wall", low, [(cx-.75, z-.1, cx+.75, z+2.15)])
    B.door(cx-.75, cx+.75, z, z+2.1, y0, WOOD if kind != 2 else GREEN, 2)
    for w in wins: B.window(*w, y0, frame, 3 if w[2]-w[0] > 1.8 else 2)
    for x, s in ((x0, -1), (x1, 1)):
        o = box("side", (min(x, x-s*.14), y0+.03, z), (max(x, x-s*.14), y1, z+H)); B.add(o, "Wall" if kind != 1 else "WallOld", color if kind != 1 else (.95, .9, .8))
        for y in (y0+1.6, y0+5.0):  # Side windows sit on the surface.
            for a, b, c, d in ((y-.62, z+.9, y-.55, z+2.1), (y+.55, z+.9, y+.62, z+2.1), (y-.04, z+.9, y+.04, z+2.1), (y-.62, z+.83, y+.62, z+.9), (y-.62, z+2.1, y+.62, z+2.17)): B.box((min(x, x+s*.05), a, b), (max(x, x+s*.05), c, d), "Trim", frame)
            B.box((min(x, x+s*.015), y-.55, z+.9), (max(x, x+s*.015), y+.55, z+2.1), "Glass")
    B.wall(x0, x1, y1, z, z+H, .14, "WallOld", (.95, .92, .85), side=1)
    # Terrace.
    for x in (x0+.25, cx-1.4, cx+1.4, x1-.25):
        B.box((x-.17, .15, z), (x+.17, .49, z+.8), "Wall", low, .01); B.box((x-.11, .21, z+.8), (x+.11, .43, z+H-.25), "Wall", (.95, .95, .92), .01)
    B.box((x0+.1, .18, z+H-.3), (x1-.1, .46, z+H), "Wall", (.95, .95, .92))
    for a, b in ((x0+.42, cx-1.57), (cx+1.57, x1-.42)):
        if b-a > .6:
            B.box((a, .28, z+.62), (b, .36, z+.70), "Concrete", (.95, .95, .95), .01)
            for k in range(int((b-a)/.22)): B.pole(a+.11+k*.22, .32, z, z+.63, .035, "Trim", WHITE, 6)
    if kind == 1: B.roof(x0, x1, .1, y1, z+H, 30, .75, roof, .85)
    else: B.roof(x0, x1, .1, y1, z+H, 32, .7, roof, 0, gable=("Wall", color))
    B.box((x0, .1, z+H-.02), (x1, y0, z+H), "Wall", (.85, .85, .83))
    # Everyday things on the terrace and roof.
    B.box((x1-1.7, 1.2, z+.38), (x1-.5, 1.75, z+.44), "Trim", WOOD, .01); [B.box((x1-1.7+dx, 1.25+dy, z), (x1-1.63+dx, 1.32+dy, z+.38), "Trim", WOOD) for dx in (0, 1.13) for dy in (0, .4)]
    for x in (x0+.7, x0+1.15): B.add(lathe("pot", [(0, z), (.12, z), (.18, z+.3), (.15, z+.3), (.13, z+.26), (0, z+.26)], None, 14, "z", (x, .75, 0), False), "Trim", (.42, .13, .05))
    B.pole(x1-.4, y1-1, z+H, z+H+4.2, .02, "Trim", (.5, .5, .5), 6); [B.add(tube("ant", [(x1-.4-w, y1-1, z+H+q), (x1-.4+w, y1-1, z+H+q)], .008, None, 4), "Trim", (.55, .55, .55)) for w, q in ((.7, 4.1), (.5, 3.9), (.35, 3.7))]
    if kind != 1: water_tank(B, x0-1.0, y1-1.5)
    return B


def water_tank(B, x, y, h=3.0):
    for dx in (-.5, .5):
        for dy in (-.5, .5): B.box((x+dx-.06, y+dy-.06, 0), (x+dx+.06, y+dy+.06, h), "Concrete", (.8, .8, .8))
    B.box((x-.7, y-.7, h), (x+.7, y+.7, h+.1), "Concrete", (.85, .85, .85), .01)
    B.add(lathe("tank", [(0, h+.1), (.55, h+.1), (.57, h+.16)]+[(.57+(.018 if k % 2 else 0), h+.25+.11*k) for k in range(9)]+[(.50, h+1.28), (.24, h+1.42), (.24, h+1.48), (0, h+1.48)], None, 24, "z", (x, y, 0), False), "Trim", (.75, .22, .02))


def stall():
    B = Build(); W, D = 4.6, 3.4; B.box((-W/2-.2, 0, 0), (W/2+.2, D+1.4, .16), "Concrete", (.8, .8, .78), .02); y0 = 1.4; teal = (.30, .62, .58)
    B.wall(-W/2, W/2, y0, .16, 2.7, .10, "Wall", teal, [(-1.9, 1.05, .75, 2.2), (1.05, .16, 1.9, 2.15)]); B.door(1.05, 1.9, .16, 2.12, y0, (.10, .22, .30))
    for x, s in ((-W/2, 1), (W/2-.1, 1)): B.box((x, y0+.03, .16), (x+.1, y0+D, 2.9), "WallOld", (.95, .95, .9))
    B.box((-W/2, y0+D-.1, .16), (W/2, y0+D, 2.9), "WallOld", (.95, .95, .9)); B.box((-1.85, y0+.7, .2), (.7, y0+.75, 2.6), "Trim", (.10, .07, .05))
    B.box((-2.0, y0-.35, .98), (.85, y0+.25, 1.05), "Trim", WOOD, .01); r = random.Random(4)
    for lvl in (1.25, 1.62, 1.98): B.box((-1.8, y0+.45, lvl-.03), (.65, y0+.7, lvl), "Trim", (.3, .18, .09))
    pal = [(.7, .05, .03), (.85, .5, .03), (.05, .25, .55), (.08, .4, .12), (.8, .78, .7), (.5, .1, .3)]
    for lvl in (1.25, 1.62, 1.98):
        x = -1.75
        while x < .55: w = r.uniform(.06, .13); h = r.uniform(.12, .26); B.box((x, y0+.5, lvl), (x+w, y0+.62, lvl+h), "Trim", r.choice(pal), .004); x += w+.015
    for k in range(9): B.add(tube("sachet", [(-1.75+.27*k, y0+.02, 2.2), (-1.75+.27*k, y0+.02, 1.72)], .035, None, 4), "Trim", r.choice(pal))
    for k in range(5): B.add(lathe("jar", [(0, 1.05), (.08, 1.05), (.08, 1.22), (.06, 1.25), (0, 1.25)], None, 12, "z", (-1.7+.3*k, y0-.2, 0), False), "Trim", r.choice(pal))
    # Lean-to roof of corrugated iron, propped by wood posts.
    o = box("iron", (-W/2-.5, -1.2, -.03), (W/2+.5, D+1.9, .03)); o.data.transform(Matrix.Translation((0, 0, 2.62)) @ Matrix.Rotation(math.radians(8), 4, "X")); B.add(o, "Iron", (.75, .72, .68))
    for x in (-W/2, W/2): B.pole(x, -.55, 0, 2.52, .05, "Trim", WOOD, 7)
    B.box((-1.5, -.60, 2.12), (1.5, -.56, 2.55), "Trim", (.62, .03, .02), .01); B.label("MRS SRI'S DINER", .27, (.95, .93, .85), (0, -.61, 2.33))
    B.box((-2.1, -.5, .42), (-.3, -.15, .47), "Trim", WOOD, .01); [B.box((x, -.45, .16), (x+.06, -.2, .42), "Trim", WOOD) for x in (-2.0, -.45)]
    for k in range(3): B.add(lathe("gas", [(0, .16), (.13, .16), (.15, .24), (.15, .42), (.08, .52), (.08, .58), (0, .58)], None, 14, "z", (1.2+.36*k, .9, 0), False), "Trim", (.12, .45, .10))
    return B


def school():
    B = Build(); W, D, H, f = 30.0, 7.5, 3.5, .45; x0, x1, y0 = -W/2, W/2, 9.0; cream, red = (.96, .90, .74), (.42, .06, .04)
    B.box((x0-.3, y0-2.4, 0), (x1+.3, y0+D+.2, f), "Concrete", (.9, .88, .85), .02); B.box((-3, y0-2.9, 0), (3, y0-2.4, f*.5), "Concrete", (.85, .85, .82), .02); holes, z = [], f
    for k in range(4):
        c = x0+3.75+7.5*k; holes += [(c-3.2, z, c-2.1, z+2.2), (c-1.6, z+1.0, c+1.0, z+2.3), (c+1.4, z+1.0, c+3.3, z+2.3)]
    B.wall(x0, x1, y0, z, z+H, .15, "Wall", cream, holes); B.wall(x0, x1, y0-.012, z, z+.85, .1, "Wall", red, [h for h in holes if h[1] == z])
    for k, h in enumerate(holes): B.door(*h[0:1], h[2], z, z+2.15, y0, (.10, .20, .33)) if h[1] == z else B.window(*h, y0, WHITE, 3)
    for k in range(4): B.box((x0+.75+7.5*k, y0-.03, z+2.45), (x0+1.55+7.5*k, y0, z+2.72), "Trim", (.05, .10, .25)); B.label(("I", "II", "III", "IV")[k]+" A", .17, (.95, .95, .95), (x0+1.15+7.5*k, y0-.034, z+2.58))
    for x in (x0, x1-.15): B.box((x, y0+.03, z), (x+.15, y0+D, z+H), "Wall", cream)
    B.box((x0, y0+D-.15, z), (x1, y0+D, z+H), "WallOld", cream)
    for k in range(13): x = x0+.2+(W-.4)*k/12; B.box((x-.14, y0-2.2, z), (x+.14, y0-1.92, z+.9), "Wall", red, .01); B.box((x-.10, y0-2.16, z+.9), (x+.10, y0-1.96, z+H-.3), "Wall", (.95, .94, .9), .01)
    B.box((x0, y0-2.2, z+H-.32), (x1, y0-1.92, z+H), "Wall", (.95, .94, .9)); B.box((x0, y0-2.1, z+H-.03), (x1, y0, z+H), "Wall", (.9, .9, .88)); B.roof(x0, x1, y0-2.2, y0+D, z+H, 29, .8, "Roof", .75)
    # Paved yard, fence, gate and flag.
    B.box((x0-1, .4, 0), (x1+1, y0-2.4, .05), "Concrete", (.78, .76, .72))
    for a, b in ((x0-1, -4.2), (4.2, x1+1)):
        B.box((a, .2, 0), (b, .38, .75), "Wall", cream); B.box((a, .16, .75), (b, .42, .83), "Wall", red); n = int((b-a)/2.4)
        for k in range(n+1): x = a+(b-a)*k/n; B.box((x-.13, .12, 0), (x+.13, .46, 1.65), "Wall", (.96, .95, .9), .01)
        for k in range(int((b-a)/.16)): B.box((a+.08+.16*k, .28, .83), (a+.10+.16*k, .30, 1.5), "Trim", (.05, .12, .28))
        for q in (1.0, 1.42): B.box((a, .27, q), (b, .31, q+.03), "Trim", (.05, .12, .28))
    for s in (-1, 1): B.box((s*3.9-.3, 0, 0), (s*3.9+.3, .6, 4.3), "Wall", cream, .02); B.box((s*3.9-.36, -.06, 0), (s*3.9+.36, .66, .9), "Wall", red, .02)
    B.box((-4.5, .05, 4.3), (4.5, .55, 5.4), "Wall", red, .03); B.label("SUKAMAJU ELEMENTARY SCHOOL 1", .52, (.95, .92, .80), (0, .04, 4.98)); B.label("Tirta Asri District", .26, (.95, .92, .80), (0, .04, 4.55), bold=False)
    fx, fy = -7.0, 4.0; B.box((fx-.7, fy-.7, 0), (fx+.7, fy+.7, .3), "Concrete", (.9, .9, .9), .02); B.box((fx-.4, fy-.4, .3), (fx+.4, fy+.4, .55), "Concrete", (.9, .9, .9), .02); B.pole(fx, fy, .5, 8.2, .035, "Trim", (.8, .8, .8))
    for tint, z0 in (((.72, .02, .02), 7.55), ((.95, .95, .95), 7.05)):
        bm = bmesh.new(); g = [[bm.verts.new((fx+.04+1.5*i/8, fy+.10*math.sin(i*.95)*i/8, z0+.5*j-.12*(i/8)**2)) for j in range(2)] for i in range(9)]; [bm.faces.new((a[0], b[0], b[1], a[1])) for a, b in zip(g, g[1:])]; bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=.008); B.add(obj("flag", bm), "Trim", tint)
    return B


def kitchen():
    """The cooking hub where the trip starts."""
    B = Build(); W, D, H = 16.0, 10.0, 4.4; x0, x1, y0 = -W/2, W/2, 6.0; white, blue = (.95, .95, .93), (.05, .20, .42)
    B.box((x0-1.5, -1.0, 0), (x1+1.5, y0+D+.5, .06), "Concrete", (.85, .84, .82)); B.box((x0-.1, y0-.1, 0), (x1+.1, y0+D, .25), "Concrete", (.8, .8, .8), .02)
    holes = [(-6.8, .1, -3.2, 3.2), (-2.2, .1, 1.4, 3.2), (2.6, 1.2, 4.6, 2.5), (5.3, .25, 6.5, 2.45)]
    B.wall(x0, x1, y0, 0, H, .2, "Wall", white, holes); B.wall(x0, x1, y0-.012, 0, .9, .1, "Wall", blue, [h for h in holes if h[1] < 1])
    for a, b, c, d in holes[:2]:  # Roller doors, the second one half open.
        bottom = b+.15 if a < -5 else 1.5
        for k in range(int((d-bottom)/.1)): B.box((a, y0+.08, bottom+.1*k), (c, y0+.11, bottom+.1*k+.09), "Trim", (.45, .47, .48), .012)
        B.box((a-.1, y0-.06, d), (c+.1, y0+.2, d+.35), "Trim", (.55, .56, .57), .02)
        for x in (a-.06, c): B.box((x, y0-.03, .06), (x+.06, y0+.05, d), "Trim", (.8, .55, .04))
    B.box((-2.2, y0+1.8, .1), (1.4, y0+1.85, 3.2), "Trim", (.10, .10, .10))
    for k in range(3): B.box((-1.9+1.1*k, y0+.9, .25), (-1.0+1.1*k, y0+1.5, 1.15), "Trim", (.55, .56, .58), .02)
    B.window(*holes[2], y0, WHITE, 3); B.door(5.3, 6.5, .25, 2.4, y0, (.35, .45, .5), 2)
    for x in (x0, x1-.2): B.box((x, y0+.03, 0), (x+.2, y0+D, H), "Wall", white)
    B.box((x0, y0+D-.2, 0), (x1, y0+D, H), "Wall", white); B.box((x0-.2, y0-.25, H), (x1+.2, y0+.1, H+1.1), "Wall", blue, .02); B.box((x0, y0, H-.02), (x1, y0+D, H+.12), "Concrete", (.75, .75, .75))
    # The lettering and emblem on the blue band are a sticker on the prefab (decals.py).
    o = box("canopy", (-7.6, -3.0, -.04), (2.2, .05, .04)); o.data.transform(Matrix.Translation((0, y0, 3.95)) @ Matrix.Rotation(math.radians(6), 4, "X")); B.add(o, "Iron", (.55, .68, .85))
    for x in (-7.4, -2.7, 2.0): B.pole(x, y0-2.85, 0, 3.62, .06, "Trim", (.35, .37, .4)); B.add(tube("brace", [(x, y0-2.85, 2.9), (x, y0-1.9, 3.72)], .03, None, 6), "Trim", (.35, .37, .4))
    for k in range(2): B.add(tube("chimney", [(4.2+1.4*k, y0+5, H), (4.2+1.4*k, y0+5, H+2.2)], .2, None, 14), "Trim", (.6, .61, .62)); B.add(lathe("cowl", [(0, H+2.75), (.38, H+2.4), (.36, H+2.38), (0, H+2.5)], None, 16, "z", (4.2+1.4*k, y0+5, 0), False), "Trim", (.6, .61, .62))
    water_tank(B, x1+1.0, y0+7, 3.6); return B


def mosque():
    B = Build(); W, H = 8.0, 4.0; y0 = 3.0; green, white = (.10, .38, .25), (.95, .95, .92)
    B.box((-W/2-.6, y0-2.3, 0), (W/2+.6, y0+W+.4, .5), "Concrete", (.92, .92, .9), .02); B.box((-1.6, y0-2.8, 0), (1.6, y0-2.3, .25), "Concrete", (.9, .9, .9), .02)
    arch = lambda c, w, z0, h: [(c-w, z0), (c+w, z0), (c+w, z0+h*.6), (c+w*.75, z0+h*.8), (c, z0+h), (c-w*.75, z0+h*.8), (c-w, z0+h*.6)]
    o = box("front", (-W/2, y0, .5), (W/2, y0+.18, .5+H))
    for c, w, z, h in ((0, .8, .4, 2.9), (-2.4, .5, 1.3, 1.9), (2.4, .5, 1.3, 1.9)): boolean(o, prism("a", "y", arch(c, w, z, h), y0-1, y0+1)); B.add(prism("g", "y", arch(c, w, z, h), y0+.12, y0+.14), "Glass" if c else "Trim", (1, 1, 1) if c else WOOD)
    B.add(o, "Wall", white)
    for x in (-W/2, W/2-.18): B.box((x, y0+.03, .5), (x+.18, y0+W, .5+H), "Wall", white)
    B.box((-W/2, y0+W-.18, .5), (W/2, y0+W, .5+H), "Wall", white); B.box((-W/2-.5, y0-2.2, .5+H), (W/2+.5, y0+W+.3, .8+H), "Wall", white, .03); B.box((-W/2-.55, y0-2.25, .72+H), (W/2+.55, y0+W+.35, .84+H), "Trim", green, .02)
    for x in (-3.9, -1.5, 1.5, 3.9): B.box((x-.14, y0-2.0, .5), (x+.14, y0-1.72, .5+H), "Wall", white, .02)
    z, cy = .84+H, y0+W/2; B.add(lathe("drum", [(0, z), (2.1, z), (2.1, z+.7), (2.25, z+.75), (2.25, z+.85), (0, z+.85)], None, 28, "z", (0, cy, 0), False), "Wall", white)
    dome = [(2.0*math.sin(a)*(1+.12*math.sin(2*a)), z+.85+1.15*(1-math.cos(a))) for a in (math.pi*k/14 for k in range(15))]; dome = [(2.05*math.cos(t)**.8+.02, z+.85+2.5*math.sin(t)**1.05) for t in (math.pi/2*k/12 for k in range(12))]+[(0, z+3.45)]
    B.add(lathe("dome", dome, None, 28, "z", (0, cy, 0), False), "Trim", green); B.pole(0, cy, z+3.3, z+4.3, .03, "Trim", (.8, .65, .2)); B.add(lathe("star", [(.16*math.cos(t)+.0, z+4.4+.16*math.sin(t)) for t in (math.pi*k/6-math.pi/2 for k in range(7))], None, 10, "z", (0, cy, 0), False), "Trim", (.8, .65, .2))
    mx, my = W/2+1.6, y0+.5; B.box((mx-.8, my-.8, 0), (mx+.8, my+.8, 7.5), "Wall", white, .03); B.box((mx-1.05, my-1.05, 7.5), (mx+1.05, my+1.05, 7.75), "Trim", green, .02)
    for dx in (-.6, .6):
        for dy in (-.6, .6): B.box((mx+dx-.1, my+dy-.1, 7.75), (mx+dx+.1, my+dy+.1, 9.3), "Wall", white)
    B.box((mx-.9, my-.9, 9.3), (mx+.9, my+.9, 9.5), "Wall", white, .02); B.add(lathe("mdome", [(.85*math.cos(t)**.8+.01, 9.5+1.3*math.sin(t)) for t in (math.pi/2*k/8 for k in range(8))]+[(0, 10.85)], None, 18, "z", (mx, my, 0), False), "Trim", green); return B


def gate():
    """Village gateway spanning the road; the road runs along Y."""
    B = Build(); red, cream = (.60, .03, .02), (.95, .92, .84)
    for s in (-1, 1):
        x = s*6.1; B.box((x-.55, -.55, 0), (x+.55, .55, 1.0), "Concrete", (.8, .8, .8), .03); B.box((x-.4, -.4, 1.0), (x+.4, .4, 5.6), "Wall", cream, .02)
        for z in (1.6, 2.8, 4.0): B.box((x-.42, -.42, z), (x+.42, .42, z+.5), "Wall", red, .01)
        B.roof(x-.5, x+.5, -.5, .5, 5.6, 38, .28, "Roof", .9)
    B.box((-6.0, -.22, 5.0), (6.0, .22, 6.15), "Wall", red, .02); B.box((-6.0, -.26, 6.15), (6.0, .26, 6.28), "Trim", (.85, .62, .12), .01); B.box((-6.0, -.26, 4.9), (6.0, .26, 5.0), "Trim", (.85, .62, .12), .01)
    B.label("WELCOME TO SUKAMAJU VILLAGE", .46, cream, (0, -.23, 5.72)); B.label("Careful, many school children", .28, (.95, .75, .2), (0, -.23, 5.26), bold=False); B.label("SAFE TRAVELS", .5, cream, (0, .23, 5.55), 180)
    B.roof(-3.0, 3.0, -.5, .5, 6.25, 35, .3, "Roof", .6); return B


def small(name):
    B = Build()
    if name == "Pole":  # Concrete power pole; the crossarm is parallel to X.
        B.add(tube("p", [(0, 0, 0), (0, 0, 9)], [.17, .10], None, 10), "Concrete", (.95, .95, .93)); B.box((-1.0, -.05, 8.35), (1.0, .05, 8.47), "Trim", (.32, .33, .34)); B.box((-.6, -.05, 7.5), (.6, .05, 7.6), "Trim", (.32, .33, .34))
        for x, z in ((-.92, 8.47), (0, 9.0), (.92, 8.47), (-.5, 7.6), (.5, 7.6)): B.add(lathe("i", [(0, z), (.05, z), (.055, z+.05), (.035, z+.07), (.055, z+.11), (.03, z+.16), (0, z+.17)], None, 10, "z", (x, 0, 0), False), "Trim", (.30, .10, .04))
        B.box((-.16, -.14, 1.6), (.16, -.12, 1.95), "Trim", (.8, .65, .05))
    if name == "Fence":  # 3 m of low wall with pickets.
        B.box((-1.5, -.08, 0), (1.5, .08, .55), "Wall", (.92, .92, .86)); B.box((-1.5, -.12, .55), (1.5, .12, .62), "Concrete", (.9, .9, .9))
        for x in (-1.38, 0, 1.38): B.box((x-.12, -.13, 0), (x+.12, .13, 1.15), "Wall", (.95, .95, .9), .01)
        for k in range(16): B.box((-1.22+.16*k, -.012, .62), (-1.19+.16*k, .012, 1.05), "Trim", (.09, .09, .10))
        B.box((-1.4, -.015, .98), (1.4, .015, 1.01), "Trim", (.09, .09, .10))
    if name == "Bamboo":
        r = random.Random(2)
        for k in range(13): x = -1.45+.24*k; B.add(tube("b", [(x, 0, 0), (x+r.uniform(-.04, .04), 0, r.uniform(.95, 1.2))], .032, None, 6), "Trim", (.42+r.uniform(-.08, .08), .33, .14))
        for z in (.35, .85): B.add(tube("b", [(-1.55, .045, z), (1.55, .045, z+.03)], .03, None, 6), "Trim", (.46, .36, .15))
    if name in ("Sign_School", "Sign_Bump", "Sign_Curve"):
        B.pole(0, .03, 0, 2.6, .032, "Trim", (.45, .46, .47)); c = [(0, 1.88), (.40, 2.28), (0, 2.68), (-.40, 2.28)]; B.add(slab("s", "y", fillet(c, .04), -.015, .0, .003), "Trim", (.85, .55, .02)); B.add(slab("s", "y", fillet(grow(c, -.03), .04), -.019, -.01, .001), "Trim", DARK); B.add(slab("s", "y", fillet(grow(c, -.05), .04), -.022, -.01, .001), "Trim", (.85, .55, .02))
        if name == "Sign_Bump": B.add(prism("g", "y", [(-.2, 2.2), (.2, 2.2), (.12, 2.24), (.06, 2.32), (-.06, 2.32), (-.12, 2.24)], -.027, -.01), "Trim", DARK)
        elif name == "Sign_Curve": B.add(tube("g", [(-.10, -.02, 2.1), (-.10, -.02, 2.25), (-.02, -.02, 2.34), (.10, -.02, 2.42)], .025, None, 6), "Trim", DARK); B.add(prism("g", "y", [(.04, 2.46), (.18, 2.48), (.12, 2.35)], -.03, -.01), "Trim", DARK)
        else:
            for x, h in ((-.09, .30), (.08, .25)): B.add(lathe("h", [(0, -.024), (.04, -.024), (.04, -.01), (0, -.01)], None, 12, "y", (x, 0, 2.13+h), False), "Trim", DARK); B.add(prism("g", "y", [(x-.05, 2.12), (x+.05, 2.12), (x+.03, 2.09+h), (x-.03, 2.09+h)], -.027, -.01), "Trim", DARK)
    if name == "Marker": B.box((-.13, -.09, 0), (.13, .09, .75), "Concrete", (1, 1, .97), .03); B.box((-.135, -.095, .52), (.135, .095, .70), "Trim", (.75, .55, .04), .02)
    if name == "Coin":
        for r, t, c in ((.42, .045, (.95, .62, .10)),): B.add(lathe("c", [(0, -t*.6), (r*.80, -t*.6), (r*.84, -t), (r, -t*.8), (r, t*.8), (r*.84, t), (r*.80, t*.6), (0, t*.6)], None, 24, "y", (0, 0, 0), False), "Trim", c)
        for s in (-1, 1): B.label("Rp", .40, (.70, .36, .02), (0, s*.03, .0), 0 if s < 0 else 180, .02)
    if name == "Turbo":  # Nitro bottle.
        B.add(lathe("n", [(0, -.42), (.15, -.42), (.18, -.36), (.18, .20), (.14, .32), (.07, .38), (.07, .44), (0, .44)], None, 24, "z", (0, 0, 0), False), "Trim", (.02, .22, .75)); B.add(lathe("n", [(.182, -.18), (.185, -.18), (.185, .08), (.182, .08)], None, 24, "z"), "Trim", (.95, .95, .95)); B.box((-.06, -.05, .42), (.06, .05, .54), "Trim", (.6, .6, .62), .01); B.label("TURBO", .10, (.75, .05, .03), (0, -.188, -.05))
    return B


JOBS = dict(House_A=lambda: house(0), House_B=lambda: house(1), House_C=lambda: house(2), Stall=stall, School=school, Kitchen=kitchen, Mosque=mosque, Gate=gate,
            **{n: (lambda n=n: small(n)) for n in ("Pole", "Fence", "Bamboo", "Sign_School", "Sign_Bump", "Sign_Curve", "Marker", "Coin", "Turbo")})


def preview(objs, path):
    for n, (tex, _, c, rough, metal) in MATS.items():
        m = bpy.data.materials.get(n)
        if not m: continue
        nt = m.node_tree; b = nt.nodes["Principled BSDF"]; b.inputs["Roughness"].default_value = rough; b.inputs["Metallic"].default_value = metal; vc = nt.nodes.new("ShaderNodeVertexColor"); vc.layer_name = "Color"; mx = nt.nodes.new("ShaderNodeMix"); mx.data_type = "RGBA"; mx.blend_type = "MULTIPLY"; mx.inputs[0].default_value = 1; mx.inputs[6].default_value = (*c, 1)
        if tex: t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(f"{PHT}/{tex}_diff.jpg"); nt.links.new(t.outputs[0], mx.inputs[6])
        nt.links.new(vc.outputs[0], mx.inputs[7]); nt.links.new(mx.outputs[2], b.inputs["Base Color"])
    bpy.ops.mesh.primitive_plane_add(size=300); bpy.context.object.data.materials.append(material("floor", (.12, .13, .06), .9)); studio(os.environ["HDRI"])
    o = objs[0]; d = max(o.dimensions.x, o.dimensions.z*1.4); shot(path, (-d*.55, -d*1.05, 1.7+d*.12), (0, o.dimensions.y*.3, o.dimensions.z*.38), 50, (960, 600), 24)


if __name__ == "__main__":
    names = [a for a in sys.argv[sys.argv.index("--")+1:] if a in JOBS] or list(JOBS)
    for n in names:
        reset(); o = JOBS[n]().finish(n, cells=.9 if n in ("House_A", "House_B", "House_C", "FoodStall", "Mosque", "Kitchen") else 1.5 if n in ("School", "Gate") else 0, ao=n not in ("Coin", "Turbo"))
        export(f"{ART}/{n}.fbx", [o])
        if "look" in sys.argv: preview([o], f"{os.environ['SHOTS']}/b_{n}.png")
