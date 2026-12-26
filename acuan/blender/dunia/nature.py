"""Foliage atlas, rice rows and trees. Leaves come from Poly Haven scans (CC0); palms and bananas are procedural."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
import random, numpy as np
ART = os.path.join(HERE, "../Assets/_Project/Art/Nature"); os.makedirs(ART, exist_ok=True)
SRC = os.path.join(os.environ.get("PH", os.path.join(HERE, ".cache", "polyhaven")), "mod")
CELL = 1/4
#            u0, v0, u1, v1
FROND, BANANA = (0, 0, 0.5, CELL), (0.5, 0, 1, CELL)
cell = lambda c, r: (c*CELL, r*CELL, (c+1)*CELL, (r+1)*CELL)


# ---- Atlas -----------------------------------------------------------------
def leaf_material(name, a, b, rough=0.5):
    m = material(name, a, rough); nt = m.node_tree; att = nt.nodes.new("ShaderNodeAttribute"); att.attribute_name = "t"
    ramp = nt.nodes.new("ShaderNodeValToRGB"); ramp.color_ramp.elements[0].color = (*a, 1); ramp.color_ramp.elements[1].color = (*b, 1)
    nt.links.new(att.outputs["Fac"], ramp.inputs[0]); nt.links.new(ramp.outputs[0], nt.nodes["Principled BSDF"].inputs["Base Color"]); return m


def blades(name, strips, mat):
    """strips: list of (points along the blade, half widths, side vector, tone 0..1)."""
    bm = bmesh.new(); col = bm.loops.layers.float_color.new("t")
    for pts, ws, side, tone in strips:
        vs = [(bm.verts.new(Vector(p)-side*w), bm.verts.new(Vector(p)+side*w)) for p, w in zip(pts, ws)]
        for (a, b), (c, d) in zip(vs, vs[1:]):
            f = bm.faces.new((a, b, d, c))
            for l in f.loops: l[col] = (tone, tone, tone, 1)
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); me.materials.append(mat)
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); return o


def frond(rng):
    """Coconut frond lying along X, 2 long and 1 high."""
    s = []; spine = lambda t: Vector((-0.98+1.94*t, 0, 0.03*math.sin(t*3)))
    s.append(([spine(k/20) for k in range(21)], [0.016*(1-k/21)+0.003 for k in range(21)], Vector((0, 0, 1)), 0.95))
    for k in range(92):
        t = 0.10+0.89*k/92; L = 0.47*math.sin(math.pi*min(1, 0.18+t*0.86))**0.7+0.03
        for sgn in (-1, 1):
            a = math.radians(rng.uniform(48, 60)-26*t); d = Vector((math.cos(a), 0, sgn*math.sin(a))); p = spine(t)+Vector((rng.uniform(-.006, .006), rng.uniform(0.0, 0.05), 0))
            droop = rng.uniform(0.0, 0.10); pts = [p+d*L*q+Vector((droop*q*q, 0, 0)) for q in (0, .3, .65, 1)]
            s.append((pts, [0.006, 0.0125, 0.009, 0.0012], Vector((-d.z, 0, d.x)), min(1, max(0, rng.gauss(0.45, 0.2)))))
    return [blades("frond", s, leaf_material("frond", (0.035, 0.085, 0.012), (0.17, 0.25, 0.045)))]


def banana_leaf(rng):
    s = [([(-0.98+1.94*k/20, -0.05, 0) for k in range(21)], [0.022*(1-k/21)+0.003 for k in range(21)], Vector((0, 0, 1)), 1.0)]
    n = 150
    for sgn in (-1, 1):
        gap = 0
        for k in range(n):
            t = 0.13+0.85*k/n; w = 0.40*math.sin(math.pi*min(1, (t-0.10)/0.93))**0.55
            if rng.random() < 0.045: gap = rng.uniform(0.4, 0.8)
            else: gap *= 0.5
            x = -0.98+1.94*t; lean = 0.05*w; end = w*(1-gap*0.25)
            s.append(([(x+lean*q, -0.0004*k*sgn, sgn*end*q) for q in (0, .5, 1)], [0.0085, 0.0085, 0.0085-0.006*min(1, gap*2)], Vector((1, 0, 0)), 0.36+0.05*math.sin(k*0.7)+rng.uniform(-.04, .04)+(0.12 if gap > .3 else 0)))
    return [blades("banana", s, leaf_material("bananaleaf", (0.045, 0.13, 0.015), (0.24, 0.34, 0.06), 0.35))]


def scan(kind, names):
    bpy.ops.object.select_all(action="DESELECT"); before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=f"{SRC}/{kind}/{kind}.gltf"); new = [o for o in bpy.data.objects if o not in before]
    keep = []
    for o in new:
        if o.type == "MESH" and any(o.name.startswith(n) for n in names):
            o.data.transform(o.matrix_world); o.parent = None; o.matrix_world = Matrix(); keep.append(o)
        else: bpy.data.objects.remove(o)
    for o in keep:  # Center each plant on its own root.
        v = np.array([v.co[:] for v in o.data.vertices]); low = v[v[:, 2] <= v[:, 2].min()+0.03]; o.data.transform(Matrix.Translation((-low[:, 0].mean(), -low[:, 1].mean(), -v[:, 2].min())))
    return keep


def scatter(src, rng, spots):
    out = []
    for p, s, rot in spots:
        o = rng.choice(src).copy(); o.rotation_mode = "XYZ"; bpy.context.scene.collection.objects.link(o); o.location = p; o.scale = (s,)*3; o.rotation_euler = rot; out.append(o)
    for o in src: bpy.data.objects.remove(o)
    return out


def fit(objs, grounded):
    """Camera half width and center so the plant fills its square cell."""
    bpy.context.view_layer.update(); p = np.array([(o.matrix_world @ v.co)[:] for o in objs for v in o.data.vertices[:][::7]])
    lo, hi = np.percentile(p, 0.4, axis=0), np.percentile(p, 99.6, axis=0); x = (lo[0]+hi[0])/2
    for o in objs: o.location.x -= x
    half = max(hi[0]-lo[0], hi[2]-(0 if grounded else lo[2]))/2*1.07; return half, half*0.985 if grounded else (lo[2]+hi[2])/2


def render_cell(objs, path, w, h, half_width, center_z):
    if half_width is None: half_width, center_z = fit(objs, center_z)
    s = bpy.context.scene; cycles(48); s.render.film_transparent = True; s.view_settings.view_transform = "Standard"
    c = bpy.data.objects.new("c", bpy.data.cameras.new("c")); s.collection.objects.link(c); s.camera = c
    c.data.type = "ORTHO"; c.data.ortho_scale = 2*half_width; c.location = (0, -20, center_z); c.rotation_euler = (math.pi/2, 0, 0)
    s.render.resolution_x, s.render.resolution_y = w, h; s.render.image_settings.color_mode = "RGBA"; s.render.filepath = path
    wd = bpy.data.worlds.new("w"); s.world = wd; wd.use_nodes = True; wd.node_tree.nodes["Background"].inputs[0].default_value = (1, 1, 1, 1); wd.node_tree.nodes["Background"].inputs[1].default_value = 1.15
    bpy.ops.render.render(write_still=True)


def cluster(rng, kind, names, n, scale, R):
    """A leafy ball seen from the side, used on tree branches."""
    src = scan(kind, names); spots = []
    for _ in range(n):
        d = Vector((rng.gauss(0, 1), rng.gauss(0, 0.6), rng.gauss(0, 1))).normalized(); r = R*rng.random()**0.45*0.72
        q = d.lerp(Vector((0, 0, 1)), 0.25).to_track_quat("Z", "Y"); q = q @ Matrix.Rotation(rng.uniform(0, 6.28), 3, "Z").to_quaternion()
        spots.append((d*r*0.55, scale*rng.uniform(0.75, 1.1), q.to_euler()))
    return scatter(src, rng, spots)


def ground_tuft(rng, kind, names, n, spread, scale):
    return scatter(scan(kind, names), rng, [((rng.gauss(0, spread), rng.uniform(-0.2, 0.2), 0), scale*rng.uniform(0.7, 1.15), (rng.uniform(-.15, .15), rng.uniform(-.2, .2), rng.uniform(0, 6.28))) for _ in range(n)])


def grass(rng, height, n, dry=0.0):
    s = []
    for _ in range(n):
        x = rng.gauss(0, 0.17); L = height*rng.uniform(0.45, 1); lean = x*1.1+rng.gauss(0, 0.12)
        pts = [(x*0.6+lean*q*q*L*1.4, rng.uniform(-.05, .05), L*(q-0.18*abs(lean)*q*q)) for q in (0, .25, .5, .75, 1)]
        s.append((pts, [0.0032, 0.0042, 0.0038, 0.0024, 0.0004], Vector((1, 0, 0)), min(1, max(0, rng.gauss(0.35+dry, 0.22)))))
    return [blades("grass", s, leaf_material("grass", (0.035, 0.085, 0.010), (0.21, 0.25, 0.055)))]


def rice(rng, ripe):
    """2 m of planted row; blades that cross an edge repeat on the other side so the texture tiles."""
    s = []
    for k in range(11):
        cx = -1+2*(k+0.5)/11+rng.uniform(-.03, .03)
        for _ in range(85):
            a = rng.gauss(0, 0.26); L = rng.uniform(0.62, 0.95); y = rng.uniform(-.1, .1); tone = min(1, max(0, rng.gauss(0.75 if ripe else 0.35, 0.2)))
            b = rng.gauss(0, 0.025); pts = [(cx+b+math.sin(a)*L*q+0.25*a*q**3*L, y, math.cos(a)*L*q*(1-0.12*q*q*(1+abs(a)))) for q in (0, .25, .5, .75, 1)]
            for shift in (-2, 0, 2): s.append(([(p[0]+shift, p[1], p[2]) for p in pts], [0.0028, 0.0042, 0.004, 0.0028, 0.0004], Vector((1, 0, 0)), tone))
    return [blades("rice", s, leaf_material("rice", (0.07, 0.17, 0.018), (0.36, 0.40, 0.08)) if not ripe else leaf_material("ripe", (0.20, 0.22, 0.03), (0.62, 0.42, 0.10)))]


def bleed(a):
    """Spreads leaf colour into empty texels so mipmaps have no dark outline."""
    rgb, w = a[..., :3]*a[..., 3:], a[..., 3:].copy(); levels = [(rgb, w)]
    while min(levels[-1][0].shape[:2]) > 1:
        r, k = levels[-1]; f = lambda x: (x[0::2, 0::2]+x[1::2, 0::2]+x[0::2, 1::2]+x[1::2, 1::2])/4; levels.append((f(r), f(k)))
    r, k = levels[-1]; fill = r/np.maximum(k, 1e-6)
    for r, k in reversed(levels[:-1]):
        up = np.repeat(np.repeat(fill, 2, 0), 2, 1); fill = np.where(k > 1e-3, r/np.maximum(k, 1e-6)*np.minimum(k*4, 1)+up*(1-np.minimum(k*4, 1)), up)
    return np.concatenate([np.clip(fill, 0, 1), a[..., 3:]], -1)


def pixels(path):
    im = bpy.data.images.load(path); im.alpha_mode = "STRAIGHT"; w, h = im.size; a = np.empty(w*h*4, np.float32); im.pixels.foreach_get(a); return a.reshape(h, w, 4)


def save(path, a):
    h, w = a.shape[:2]; im = bpy.data.images.new("o", w, h, alpha=True, is_data=True); im.alpha_mode = "CHANNEL_PACKED"
    im.pixels.foreach_set(a.astype(np.float32).ravel()); im.filepath_raw = path; im.file_format = "PNG"; im.save()


def atlas():
    os.makedirs(CACHE, exist_ok=True); tmp = CACHE+"/cell_"; big = np.zeros((2048, 2048, 4), np.float32); C = 512
    jobs = {  # name: (cell, size, half width, center height, builder)
        "frond": ((0, 0), (1024, 512), 1.0, 0, lambda r: frond(r)), "banana": ((2, 0), (1024, 512), 1.0, 0, lambda r: banana_leaf(r)),
        "grass0": ((0, 1), (C, C), 0.42, 0.40, lambda r: grass(r, 0.62, 620)), "grass1": ((1, 1), (C, C), 0.42, 0.40, lambda r: grass(r, 0.75, 480, 0.08)),
        "grass3": ((2, 1), (C, C), 0.42, 0.40, lambda r: grass(r, 0.45, 760, 0.04)),
        "grass2": ((3, 1), (C, C), 0.50, 0.48, lambda r: grass(r, 0.95, 460, 0.22)),
        "fern": ((0, 2), (C, C), None, True, lambda r: ground_tuft(r, "fern_02", ["fern_02"], 6, 0.10, 1.1)),
        "flower": ((1, 2), (C, C), None, True, lambda r: ground_tuft(r, "periwinkle_plant", ["periwinkle"], 16, 0.10, 1.2)),
        "broad": ((2, 2), (C, C), None, True, lambda r: ground_tuft(r, "anthurium_botany_01", ["anthurium_botany_01"], 5, 0.12, 1.3)),
        "shrub": ((3, 2), (C, C), None, True, lambda r: ground_tuft(r, "pachira_aquatica_01", ["pachira_aquatica_01_leaves_c", "pachira_aquatica_01_leaves_d"], 7, 0.30, 1.0)),
        "tree0": ((0, 3), (C, C), None, False, lambda r: cluster(r, "pachira_aquatica_01", ["pachira_aquatica_01_leaves_c", "pachira_aquatica_01_leaves_b"], 26, 0.62, 1.0)),
        "tree1": ((1, 3), (C, C), None, False, lambda r: cluster(r, "pachira_aquatica_01", ["pachira_aquatica_01_leaves_c", "pachira_aquatica_01_leaves_a"], 15, 0.62, 1.0)),
        "tree2": ((2, 3), (C, C), None, False, lambda r: cluster(r, "shrub_04", ["shrub_04"], 60, 1.5, 0.9)),
        "tree3": ((3, 3), (C, C), None, False, lambda r: cluster(r, "shrub_04", ["shrub_04"], 46, 1.5, 0.9))}
    for i, (name, ((cx, cy), (w, h), hw, cz, make)) in enumerate(jobs.items()):
        reset(); render_cell(make(random.Random(i+7)), tmp+name+".png", w, h, hw, cz); a = pixels(tmp+name+".png")
        if name in ("tree2", "tree3"): a[..., :3] *= np.array([0.72, 1.12, 0.55])  # The scan is a dry-season shrub; ours has had rain.
        big[cy*C:cy*C+h, cx*C:cx*C+w] = bleed(a); print(name, "coverage %.2f" % a[..., 3].mean())
    save(ART+"/Foliage_Base.png", big)
    for name, ripe in (("Rice", False), ("RiceRipe", True)):
        reset(); render_cell(rice(random.Random(3), ripe), tmp+name+".png", 1024, 512, 1.0, 0.5); save(f"{ART}/{name}_Base.png", bleed(pixels(tmp+name+".png")))


# ---- Trees -----------------------------------------------------------------
class Plant:
    """Collects bark tubes and leaf cards with explicit normals, tint and wind weight."""
    def __init__(self): self.v, self.n, self.c, self.uv, self.f, self.m = [], [], [], [], [], []

    def vert(self, p, n, c, uv): self.v.append(tuple(p)); self.n.append(tuple(Vector(n).normalized())); self.c.append(c); self.uv.append(uv); return len(self.v)-1

    def tube(self, pts, radii, sides, tint=(1, 1, 1), wind=(0, 0), vscale=0.5):
        up, loops, run = None, [], 0
        for i, p in enumerate(pts):
            d = (pts[min(i+1, len(pts)-1)]-pts[max(i-1, 0)]).normalized(); up = up or d.orthogonal().normalized(); up = (up-d*up.dot(d)).normalized(); s = d.cross(up)
            if i: run += (p-pts[i-1]).length
            w = wind[0]+(wind[1]-wind[0])*i/(len(pts)-1); ring = []
            for k in range(sides+1):
                a = 2*math.pi*k/sides; n = up*math.cos(a)+s*math.sin(a); ring.append(self.vert(p+n*radii[i], n, (*tint, w), (k/sides*max(1, round(radii[0]*6)), run*vscale)))
            loops.append(ring)
        for a, b in zip(loops, loops[1:]):
            for k in range(sides): self.f.append((a[k], b[k], b[k+1], a[k+1])); self.m.append(0)

    def ball(self, c, r, tint):
        for i in range(5):
            for j in range(8):
                pass
        rings = []
        for i in range(5):
            t = math.pi*i/4; rings.append([self.vert(c+(d := Vector((math.sin(t)*math.cos(a), math.sin(t)*math.sin(a), math.cos(t))))*r, d, (*tint, 0.2), (a/6.3*.3, t*.1)) for a in (2*math.pi*k/7 for k in range(8))])
        for a, b in zip(rings, rings[1:]):
            for k in range(7): self.f.append((a[k], b[k], b[k+1], a[k+1])); self.m.append(0)

    def card(self, c, right, up, uv, tint, normal, wind):
        u0, v0, u1, v1 = uv; e = 0.004; q = []
        for sx, sy, u, v in ((-1, -1, u0+e, v0+e), (1, -1, u1-e, v0+e), (1, 1, u1-e, v1-e), (-1, 1, u0+e, v1-e)):
            p = c+right*sx+up*sy; q.append(self.vert(p, normal(p), (*tint(p), wind), (u, v)))
        self.f.append(tuple(q)); self.m.append(1)

    def frond(self, base, yaw, pitch, length, width, droop, uv, tint, wind, seg=6, vee=0.45):
        """Leaf bending under its own weight, folded along the middle."""
        u0, v0, u1, v1 = uv; h = Vector((math.cos(yaw), math.sin(yaw), 0)); side = Vector((-h.y, h.x, 0)); p, a, prev = Vector(base), pitch, None
        for i in range(seg+1):
            t = i/seg; d = h*math.cos(a)+Vector((0, 0, 1))*math.sin(a); n = (Vector((0, 0, 1))*math.cos(a)-h*math.sin(a)); lift = n*vee
            s = 0.55+0.45*t; col = tuple(x*s for x in tint); row = []
            for sgn, v in ((-1, v0+.003), (0, (v0+v1)/2), (1, v1-.003)):
                e = (side*sgn+lift*abs(sgn)*(-0.9 if t > 0.25 else -0.3))*width/2
                row.append(self.vert(p+e, n+Vector((0, 0, 0.8))+side*sgn*0.35, (*col, wind*t), (u0+(u1-u0)*(0.005+0.985*t), v)))
            if prev:
                for k in range(2): self.f.append((prev[k], row[k], row[k+1], prev[k+1])); self.m.append(1)
            prev = row; p = p+d*(length/seg); a -= droop/seg*(0.5+t)

    def build(self, name):
        me = bpy.data.meshes.new(name); me.from_pydata(self.v, [], self.f)
        me.materials.append(material("Bark")); me.materials.append(material("Foliage")); me.polygons.foreach_set("material_index", self.m)
        uv = me.uv_layers.new(name="UVMap"); ca = me.color_attributes.new("Color", "BYTE_COLOR", "POINT")
        idx = np.empty(len(me.loops), int); me.loops.foreach_get("vertex_index", idx); uv.data.foreach_set("uv", np.array(self.uv)[idx].ravel())
        ca.data.foreach_set("color", np.clip(np.array(self.c, float), 0, 1).ravel()); me.polygons.foreach_set("use_smooth", [True]*len(me.polygons)); me.update()
        me.normals_split_custom_set_from_vertices(self.n); o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); print(name, tris(o)); return o


def palm(seed, lod=0):
    r = random.Random(seed); P = Plant(); H = r.uniform(7.5, 11); lean = Vector((r.uniform(-1, 1), r.uniform(-1, 1), 0)).normalized()*r.uniform(0.8, 2.4)
    n = 9 if lod == 0 else 4; pts = [lean*(k/n)**1.7+Vector((0, 0, H*k/n)) for k in range(n+1)]
    P.tube(pts, [0.24 if k == 0 else 0.165-0.06*k/n for k in range(n+1)], 9 if lod == 0 else 5, (0.80, 0.78, 0.74), (0, 0.12), 0.7); top = pts[-1]
    N = 22 if lod == 0 else 12
    for k in range(N):
        t = k/N; pitch = math.radians(74-88*t); P.frond(top+Vector((0, 0, 0.1-0.25*t)), k*2.4+r.uniform(-.2, .2), pitch, r.uniform(3.2, 4.0), r.uniform(1.35, 1.65) if lod == 0 else 2.2, math.radians(62+25*t), FROND, [x*r.uniform(0.85, 1.1) for x in (0.92, 0.95, 0.85)], 0.55, 6 if lod == 0 else 3)
    for k in range(4 if lod == 0 else 0): P.frond(top+Vector((0, 0, -0.25)), k*1.7+0.8, math.radians(-38), 2.7, 1.2, math.radians(48), FROND, (1.0, 0.72, 0.42), 0.4, 4)
    for k in range(9 if lod == 0 else 0): a = k*2.1; P.ball(top+Vector((0.24*math.cos(a), 0.24*math.sin(a), -0.28-0.13*(k % 3))), 0.13, (0.55, 0.62, 0.22) if k % 3 else (0.62, 0.42, 0.2))
    return P


def banana(seed, lod=0):
    r = random.Random(seed); P = Plant()
    for s in range(3 if lod == 0 else 2):
        a = s*2.2+r.random(); b = Vector((0.55*math.cos(a), 0.55*math.sin(a), 0))*(s > 0); H = r.uniform(1.9, 2.7)*(1 if s == 0 else 0.65)
        P.tube([b, b+Vector((0.03, 0.02, H*0.5)), b+Vector((0.05, 0, H))], [0.13, 0.11, 0.07], 8 if lod == 0 else 4, (0.62, 0.72, 0.34), (0, 0.15), 0.5); n = 9 if lod == 0 else 6
        for k in range(n):
            t = k/n; P.frond(b+Vector((0.05, 0, H-0.1)), k*2.4+a, math.radians(78-62*t), r.uniform(1.9, 2.4)*(1 if s == 0 else 0.7), 0.72 if s == 0 else 0.5, math.radians(70+40*t), BANANA, [x*r.uniform(0.85, 1.1) for x in (0.95, 1, 0.8)], 0.5, 6 if lod == 0 else 3, 0.35)
    return P


def broadleaf(seed, height, spread, flat, cells, tint, lod=0, clusters=92, size=1.05):
    """Mango, rain tree, etc.: branches carrying cards whose normals point out of the crown."""
    r = random.Random(seed); P = Plant(); trunk = height*0.32; center = Vector((0, 0, height*0.66)); R = Vector((spread, spread, height*0.36*flat)); ends = []
    pts = [Vector((r.uniform(-.12, .12)*k, r.uniform(-.12, .12)*k, trunk*k/3)) for k in range(4)]; w = height*0.032
    P.tube([pts[0]+Vector((0, 0, -0.2))]+pts, [w*1.7, w*1.35, w, w*0.92, w*0.9], 9 if lod == 0 else 5, (0.85, 0.82, 0.78))
    for i in range(6):
        a = 2*math.pi*i/6+r.uniform(-.3, .3); e = center+Vector((math.cos(a)*R.x*0.62, math.sin(a)*R.y*0.62, r.uniform(-0.1, 0.5)*R.z)); m = pts[-1].lerp(e, 0.5)+Vector((0, 0, 0.25*R.z))
        P.tube([pts[-1], m, e], [w*0.62, w*0.36, w*0.14], 6 if lod == 0 else 3, (0.8, 0.77, 0.72), (0, 0.1))
        if lod == 0:
            for _ in range(3): q = m.lerp(e, r.random()); P.tube([q, q+Vector((r.uniform(-1, 1)*R.x*0.35, r.uniform(-1, 1)*R.y*0.35, r.uniform(0.1, 0.7)*R.z))], [w*0.24, w*0.06], 4, (0.75, 0.72, 0.68), (0.05, 0.12))
    inside = lambda p: Vector(((p.x-center.x)/R.x, (p.y-center.y)/R.y, (p.z-center.z)/R.z))
    # Separate clumps of leaves leave gaps in the crown and shadow each other.
    clumps = []
    for i in range(11):
        z = 0.92-1.35*(i+0.5)/11; rad = math.sqrt(max(0, 1-z*z)); a = i*2.39996+r.uniform(-.3, .3); q = r.uniform(0.52, 0.80)
        clumps.append((center+Vector((math.cos(a)*rad*R.x*q, math.sin(a)*rad*R.y*q, z*R.z*q)), r.uniform(0.34, 0.50), r.uniform(0.80, 1.06)))
    n = clusters if lod == 0 else clusters//3
    for k in range(n):
        o, radius, tone = clumps[k % len(clumps)]; j = k//len(clumps); per = max(1, n//len(clumps))
        z = 1-1.6*(j+0.5)/(per+1); a = j*2.39996+k*0.7; rad = math.sqrt(max(0, 1-z*z)); size3 = Vector((R.x, R.y, max(R.z, 0.55*R.x)))*radius
        out = Vector((math.cos(a)*rad, math.sin(a)*rad, z)); c = o+Vector((out.x*size3.x, out.y*size3.y, out.z*size3.z))*r.uniform(0.7, 1.0); s = size*r.uniform(0.75, 1.2)*(1 if lod == 0 else 1.7)
        def shade(p, o=o, h=size3.z, tone=tone):
            t = tone*min(1, max(0.30, 0.66+0.34*(p.z-o.z)/h))*min(1, 0.55+0.5*inside(p).length); return tuple(x*t for x in tint)
        normal = lambda p, o=o: ((p-o).normalized()*0.65+inside(p)*0.6+Vector((0, 0, 0.35)))
        for j in range(2 if lod == 0 else 1):
            y = r.uniform(0, math.pi)+j*math.pi/2; right = Vector((math.cos(y), math.sin(y), r.uniform(-.35, .35))).normalized(); up = Vector((r.uniform(-.7, .7), r.uniform(-.7, .7), 1)); up = (up-right*up.dot(right)).normalized()
            P.card(c, right*s, up*s, r.choice(cells), shade, normal, 0.35)
    return P


def bush(seed, cells, tint, lod=0):
    r = random.Random(seed); P = Plant(); n = 9 if lod == 0 else 3
    for k in range(n):
        a = k*2.4; c = Vector((math.cos(a)*0.45*(k > 0), math.sin(a)*0.45*(k > 0), 0.50+0.12*(k % 3))); y = r.uniform(0, 3.14); s = r.uniform(0.55, 0.75)*(1 if lod == 0 else 1.4)
        P.card(c, Vector((math.cos(y), math.sin(y), 0))*s, Vector((0, 0, s)), r.choice(cells), lambda p: tuple(x*min(1, 0.45+0.55*p.z) for x in tint), lambda p: Vector((p.x, p.y, p.z*0.5+0.5)), 0.3)
    return P


def trees():
    reset(); T = [cell(0, 3), cell(1, 3)]; F = [cell(2, 3), cell(3, 3)]
    kinds = dict(Palm_A=lambda l: palm(1, l), Palm_B=lambda l: palm(5, l), Banana=lambda l: banana(2, l),
                 Tree_Mango=lambda l: broadleaf(3, 7.5, 3.6, 1.0, T, (0.86, 0.92, 0.62), l, 176, 0.86),
                 Tree_Rain=lambda l: broadleaf(4, 10.5, 6.6, 0.62, F, (0.98, 0.74, 0.72), l, 220, 1.18),
                 Tree_Young=lambda l: broadleaf(6, 5.2, 1.9, 1.25, F, (1.0, 0.80, 0.75), l, 88, 0.62),
                 Bush_A=lambda l: bush(1, T, (0.85, 0.9, 0.75), l), Bush_B=lambda l: bush(2, F, (0.95, 0.74, 0.7), l))
    for name, make in kinds.items(): export(f"{ART}/{name}.fbx", [make(0).build(name), make(1).build(name+"_LOD1")])


if __name__ == "__main__":
    if "atlas" in sys.argv: atlas()
    if "trees" in sys.argv: trees()
    if "look" in sys.argv:
        trees(); objs = [o for o in bpy.data.objects if not o.name.endswith("LOD1")]
        for m, tex in (("Foliage", ART+"/Foliage_Base.png"), ("Bark", SRC+"/jacaranda_tree/textures/jacaranda_tree_trunk_diff_1k.jpg")):
            nt = material(m).node_tree; t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(tex); vc = nt.nodes.new("ShaderNodeVertexColor"); mx = nt.nodes.new("ShaderNodeMix"); mx.data_type = "RGBA"; mx.blend_type = "MULTIPLY"; mx.inputs[0].default_value = 1
            b = nt.nodes["Principled BSDF"]; nt.links.new(t.outputs[0], mx.inputs[6]); nt.links.new(vc.outputs[0], mx.inputs[7]); nt.links.new(mx.outputs[2], b.inputs["Base Color"])
            if m == "Foliage":
                g = nt.nodes.new("ShaderNodeMath"); g.operation = "GREATER_THAN"; g.inputs[1].default_value = 0.45; nt.links.new(t.outputs[1], g.inputs[0]); nt.links.new(g.outputs[0], b.inputs["Alpha"])
        for o in bpy.data.objects:
            if o.name.endswith("LOD1"): o.hide_render = True
        for i, o in enumerate(objs): o.location = (-24+i*7.2, 0, 0)
        bpy.ops.mesh.primitive_plane_add(size=200); bpy.context.object.data.materials.append(material("floor", (0.10, 0.12, 0.05), 0.9))
        studio(os.environ["HDRI"]); shot(os.environ["SHOTS"]+"/trees.png", (0, -34, 5), (0, 0, 4.4), 75, (1800, 700), 32)
