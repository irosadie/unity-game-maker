"""Indonesian street buildings modelled from tiling Poly Haven surfaces (box-projected UVs in metres)."""
import sys; import os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import *
import random
FB = ROOT + "/Assets/Driving/Resources/Typography/BarlowSemiCondensed-SemiBold.ttf"
def tile(n, tex, m, color=(1, 1, 1), rough=.85, metallic=0): return mat(n, color, metallic, rough, map=f"../Textures/{tex}_diff.jpg", normal=f"../Textures/{tex}_nor.jpg", scale=m)
def T():
    d = {}
    d["cream"] = tile("Cream wall", "beige_wall_001", 3.0, (1, .96, .86)); d["white"] = tile("White wall", "beige_wall_001", 3.0, (1.0, 1.0, 1.0)); d["green"] = tile("Green wall", "beige_wall_001", 3.0, (.62, .80, .66)); d["blue"] = tile("Blue wall", "beige_wall_001", 3.0, (.60, .74, .86)); d["salmon"] = tile("Salmon wall", "beige_wall_001", 3.0, (.96, .68, .54))
    d["rooftile"] = tile("RoofTile", "clay_roof_tiles_02", 2.0, (1, .92, .88)); d["zinc"] = tile("Zinc", "corrugated_iron_02", 2.0, (1, 1, 1), .5, .3); d["rolling"] = tile("Rolling door", "painted_metal_shutter", 2.2, (1, 1, 1), .5); d["brick"] = tile("Brick", "brick_pavement_02", 2.0); d["concrete"] = tile("Cast concrete", "concrete_floor_worn_001", 3.0)
    d["glass"] = mat("Window glass", (.05, .075, .09), .5, .08); d["windowframe"] = mat("White frame", (.78, .78, .76), 0, .5); d["alum"] = mat("Aluminium frame", (.18, .19, .20), .6, .35); d["wood"] = mat("Wooden door", (.24, .125, .06), 0, .6); d["dark"] = mat("Dark parts", (.03, .032, .035), 0, .8); d["floor"] = mat("Porch tiles", (.62, .60, .56), 0, .25)
    return d
def quadbox(name, size, loc, m, rot=(0, 0, 0)): return box(name, size, loc, m, 0, 1, rot)
def uvbox(o):
    """UV = metres / tile size, projected on the dominant axis."""
    u = o.data.uv_layers.get("RK") or o.data.uv_layers.new(name="RK")
    for l in [x for x in o.data.uv_layers if x.name != "RK"]: o.data.uv_layers.remove(l)
    for p in o.data.polygons:
        n = p.normal; s = {"clay_roof_tiles_02": 2.0}.get("", 1)
        for li in p.loop_indices:
            c = o.data.vertices[o.data.loops[li].vertex_index].co
            if abs(n.z) > .92: q = (c.x, c.y)
            elif abs(n.x) > abs(n.y): q = (c.y, c.z / max(.25, math.sqrt(1 - n.z ** 2)) if abs(n.z) < .3 else c.x / max(.2, abs(n.z)))
            else: q = (c.x, c.z if abs(n.z) < .3 else c.y / max(.2, abs(n.z)))
            o.data.uv_layers["RK"].data[li].uv = q
class B:
    def __init__(s, name): s.n = name; s.o = []; s.t = T(); s.signs = []
    def b(s, size, loc, m, rot=(0, 0, 0)): o = quadbox("b", size, loc, s.t[m] if isinstance(m, str) else m, rot); s.o.append(o); return o
    def window(s, x, z, w, h, y, m="glass", frame="alum", div=2, sill=True):
        s.b((w, .04, h), (x, y - .01, z), m); f = .055
        for dx in (-w / 2, w / 2): s.b((f, .11, h + f), (x + dx, y - .04, z), frame)
        for dz in (-h / 2, h / 2): s.b((w + f, .11, f), (x, y - .04, z + dz), frame)
        for i in range(1, div): s.b((.04, .08, h), (x - w / 2 + w * i / div, y - .035, z), frame)
        if sill: s.b((w + .24, .22, .06), (x, y - .09, z - h / 2 - .06), "windowframe")
    def sign(s, x, z, w, h, y, idx, d=.12):
        """Lit shop board; its face uses one row of the shared sign atlas."""
        s.b((w, d, h), (x, y - d / 2, z), "dark"); q = obj_from("board", [(x - w / 2 + .03, y - d - .006, z - h / 2 + .03), (x + w / 2 - .03, y - d - .006, z - h / 2 + .03), (x + w / 2 - .03, y - d - .006, z + h / 2 - .03), (x - w / 2 + .03, y - d - .006, z + h / 2 - .03)], [(0, 1, 2, 3)], mat("Shop sign", (1, 1, 1), 0, .5, map="ShopSign.png")); s.signs.append((q, idx))
    def ac(s, x, z, y): s.b((.80, .28, .55), (x, y - .22, z), "windowframe"); s.b((.42, .02, .42), (x - .12, y - .365, z), "dark"); s.b((.85, .32, .03), (x, y - .2, z - .29), "alum")
    def done(s, extra=None):
        o = join(s.o, s.n); uvbox(o)
        for q, idx in s.signs:
            u = q.data.uv_layers.new(name="RK"); r = 8; [setattr(u.data[l], 'uv', c) for l, c in zip(q.data.polygons[0].loop_indices, ((0, 1 - (idx + 1) / r), (1, 1 - (idx + 1) / r), (1, 1 - idx / r), (0, 1 - idx / r)))]
        if s.signs: o = join([o] + [q for q, _ in s.signs], s.n)
        # drop faces that never show
        bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.normal.z < -.9 and f.calc_center_median().z < .02], context='FACES'); bm.to_mesh(o.data); bm.free()
        lo = [min(v.co[i] for v in o.data.vertices) for i in range(3)]; hi = [max(v.co[i] for v in o.data.vertices) for i in range(3)]
        export(s.n, [o], "Buildings", dict(min=[-hi[0], lo[2], -hi[1]], max=[-lo[0], hi[2], -lo[1]]))
        o["w"] = hi[0] - lo[0]; ALL.append(o)
ALL = []
def preview():
    x = 0; row = 0
    for i, o in enumerate(ALL):
        if i == 5 or i == 9: row += 1; x = 0
        w = o["w"]; o.location = (x + w / 2, row * 0, -row * 0); o.location.y = row * 30; x += w + 1.5; o["row"] = row
        for s_ in o.material_slots:
            rk = json.loads(s_.material['rk'])
            if rk.get('map') and not s_.material.get('shown'):
                s_.material['shown'] = 1; nt = s_.material.node_tree; b = next(q for q in nt.nodes if q.type == 'BSDF_PRINCIPLED'); t = nt.nodes.new("ShaderNodeTexImage"); f = os.path.basename(rk['map']); p = PH + "/textures/" + f if f.endswith("diff.jpg") else f"{OUT}/Buildings/{f}"
                im = bpy.data.images.load(p, check_existing=True); im.scale(512, 512) if im.size[0] > 1024 else None; t.image = im; mp = nt.nodes.new("ShaderNodeMapping"); uv = nt.nodes.new("ShaderNodeUVMap"); uv.uv_map = "RK"; k = 1 / SC.get(s_.material.name, 1); mp.inputs['Scale'].default_value = (k, k, 1); nt.links.new(uv.outputs[0], mp.inputs[0]); nt.links.new(mp.outputs[0], t.inputs[0])
                mx = nt.nodes.new("ShaderNodeMix"); mx.data_type = 'RGBA'; mx.blend_type = 'MULTIPLY'; mx.inputs['Factor'].default_value = 1; mx.inputs[7].default_value = (*rk['color'], 1); nt.links.new(t.outputs[0], mx.inputs[6]); nt.links.new(mx.outputs[2], b.inputs['Base Color'])
    quadbox("g", (200, 200, .02), (0, 0, -.02), _mat("ground", (.3, .3, .29), 0, 1)); sky(1, rot=150)
    for r in range(3):
        for o in ALL: o.hide_render = o["row"] != r
        n = sum(o["w"] + 1.5 for o in ALL if o["row"] == r); render(WORK + f"/b{r}.png", (n / 2 - 6, r * 30 - n * .95, 4.5), (n / 2, r * 30, 4.2), 60, 1300, 620, 16)
SC = {}
_mat = mat
def mat(n, color, metallic=0, rough=.5, **k):
    sc = k.pop("scale", None); m = _mat(n, color, metallic, rough, **k)
    if sc: SC[n] = sc; rk = json.loads(m['rk']); rk['tile'] = sc; m['rk'] = json.dumps(rk)
    return m
def shophouse(name, wall, floors, sign, w=4.6, d=9.5, open_=False, balcony=True):
    """One shop-house bay.  Front faces -Y and sits at y = 0."""
    b = B(name); H = 3.6 + 3.2 * (floors - 1); b.b((w, d, H), (0, d / 2, H / 2), wall); b.b((w + .02, .25, .95), (0, .10, H + .40), wall); b.b((w + .1, .35, .1), (0, .08, H + .92), "windowframe"); b.b((w, d, .12), (0, d / 2, H + .06), "concrete")
    for sx in (-1, 1): b.b((.30, .30, H + .9), (sx * (w / 2 - .15), -.02, (H + .9) / 2), "windowframe" if wall != "white" else "cream")
    b.b((w - .6, .12, 2.75), (0, -.03, 1.40), "dark" if open_ else "rolling")
    if open_:
        b.b((w - .6, .06, .95), (0, -.06, .50), "alum"); b.b((w - .7, .30, .06), (0, -.16, 1.0), "wood")
        for i in range(4): b.b((.62, .05, .42), (-1.35 + i * .9, -.11, 1.95), ("salmon", "cream", "blue", "green")[i])
    else: b.b((w - .55, .20, .30), (0, -.09, 2.88), "alum")
    b.b((w + .1, 1.35, .12), (0, -.62, 3.32), "concrete"); b.sign(0, 3.62 if floors == 1 else 3.80, w - .35, .80, -1.18 if False else -.22, sign)
    b.b((w, 1.3, .14), (0, -.62, .07), "floor")
    for f in range(1, floors):
        z = 3.6 + 3.2 * (f - 1)
        if balcony and f == 1:
            b.b((w - .5, .05, 1.9), (0, -.02, z + 1.45), "glass"); [b.b((.06, .09, 1.9), (-w / 2 + .35 + i * (w - .7) / 4, -.05, z + 1.45), "alum") for i in range(5)]; b.b((w - .4, .10, .07), (0, -.05, z + 2.42), "alum")
        else: [b.window(sx * w * .24, z + 1.55, w * .36, 1.35, 0) for sx in (-1, 1)]
        b.b((w, .22, .16), (0, -.08, z + 2.95), "windowframe")
    if floors > 1: b.ac(w * .28, 3.6 + 1.62, 0 if balcony else 0)
    b.b((.95, .95, 1.1), (-w * .2, d * .7, H + 1.1), "blue"); b.done()
def house(name, wall, roof="rooftile", w=7.2, d=6.6):
    b = B(name); H = 2.9; b.b((w, d, H), (0, d / 2 + 1.9, H / 2), wall); b.b((w + .3, 2.2, .18), (0, 1.0, .09), "floor"); b.b((w + .02, d + .02, .5), (0, d / 2 + 1.9, .25), "brick")
    for x in (-w / 2 + .2, -.6, w / 2 - .2): b.b((.20, .20, 2.55), (x, .15, 1.40), "windowframe")
    b.b((w, .16, .22), (0, .15, 2.72), "windowframe"); y = 1.9; b.b((.95, .08, 2.08), (-1.6, y - .02, 1.20), "wood"); [b.b((.09, .12, 2.16), (-1.6 + s * .52, y - .03, 1.22), "windowframe") for s in (-1, 1)]
    b.window(.75, 1.55, 1.7, 1.25, y, frame="windowframe", div=3); b.window(2.65, 1.55, 1.0, 1.25, y, frame="windowframe", div=2); b.window(-3.0, 1.55, .7, 1.25, y, frame="windowframe", div=1)
    # hipped roof with overhang
    W, D0, D1, z0, z1 = w / 2 + .65, -.45, d + 2.5, 2.78, 5.05; r = (D1 - D0) / 2; yc = (D0 + D1) / 2; rx = max(.6, W - r * .82); t_ = .10
    v = [(-W, D0, z0), (W, D0, z0), (W, D1, z0), (-W, D1, z0), (-rx, yc, z1), (rx, yc, z1)]; o = obj_from("roof", v + [(x, y, z - t_) for x, y, z in v], [(0, 1, 5, 4), (1, 2, 5), (2, 3, 4, 5), (3, 0, 4), (7, 6, 9, 8), (0, 6, 7, 1), (1, 7, 8, 2), (2, 8, 9, 3), (3, 9, 6, 0)], b.t[roof]); fix_normals(o); b.o.append(o)
    b.b((2 * rx, .22, .14), (0, yc, z1), "rooftile"); b.b((w + 2.4, .16, .95), (0, -2.6, .475), wall) if False else None; b.done()
def stall(name, sign):
    b = B(name); b.b((4.2, 2.6, 2.5), (0, 1.5, 1.25), "cream"); b.b((3.6, .10, 1.25), (0, .18, 1.62), "dark"); b.b((4.0, .7, .08), (0, -.05, .98), "wood"); b.b((4.0, .06, .9), (0, .14, .5), "blue")
    b.b((4.9, 4.4, .06), (0, .75, 2.72), "zinc", (7, 0, 0)); [b.b((.08, .08, 2.45), (x, -1.25, 1.22), "wood") for x in (-2.2, 2.2)]; b.sign(0, 2.28, 3.6, .55, -.0, sign, .08)
    b.b((2.2, .34, .06), (0, -.95, .46), "wood"); [b.b((.06, .3, .44), (x, -.95, .22), "wood") for x in (-.95, .95)]
    for i in range(6): b.b((.30, .22, .34), (-1.5 + i * .6, .02, 1.20), ("salmon", "green", "white", "blue", "cream", "salmon")[i])
    b.done()
def minimarket(name, sign):
    b = B(name); w, d, H = 13, 10, 4.4; b.b((w, d, H), (0, d / 2, H / 2), "white"); b.b((w + .3, .5, 1.15), (0, -.05, 3.75), "blue"); b.b((w + .32, .52, .16), (0, -.05, 3.10), "salmon"); b.sign(0, 3.80, 6.8, .86, -.30, sign)
    b.b((w - 1, .05, 2.6), (0, -.03, 1.5), "glass"); [b.b((.09, .13, 2.7), (-w / 2 + .5 + i * (w - 1) / 7, -.06, 1.5), "alum") for i in range(8)]; b.b((w - 1, .13, .10), (0, -.06, 2.82), "alum"); b.b((w + .2, 2.2, .16), (0, -1.0, .08), "floor"); b.b((w + .2, d + .2, .14), (0, d / 2, H + .4), "concrete"); b.ac(-4, 3.0, d + .5) if False else None; b.done()
def office(name):
    b = B(name); w, d, f = 15, 11, 6; H = f * 3.5 + 1; b.b((w, d, H), (0, d / 2, H / 2), "white")
    for i in range(f):
        z = 3.5 * i + 2.1; b.b((w - 1.2, .10, 2.1), (0, -.02, z), "glass"); b.b((.10, d - 1.2, 2.1), (w / 2, d / 2, z), "glass"); b.b((.10, d - 1.2, 2.1), (-w / 2, d / 2, z), "glass"); b.b((w + .5, .55, .22), (0, -.14, z + 1.32), "concrete")
        for k in range(9): b.b((.12, .22, 2.1), (-w / 2 + .6 + k * (w - 1.2) / 8, -.08, z), "alum")
        for s in (-1, 1): [b.b((.20, .12, 2.1), (s * w / 2, .6 + k * (d - 1.2) / 5, z), "alum") for k in range(6)]
    b.b((5.2, 2.6, .25), (0, -1.3, 3.45), "alum"); [b.b((.22, .22, 3.3), (x, -2.3, 1.65), "concrete") for x in (-2.3, 2.3)]; b.b((w + .2, d + .2, .9), (0, d / 2, H + .3), "concrete"); b.done()
def signs():
    from PIL import Image
if __name__ == "__main__":
    jobs = {"ShophouseA": lambda: shophouse("ShophouseA", "cream", 3, 0), "ShophouseB": lambda: shophouse("ShophouseB", "green", 2, 1, open_=True), "ShophouseC": lambda: shophouse("ShophouseC", "salmon", 3, 2, balcony=False), "ShophouseD": lambda: shophouse("ShophouseD", "blue", 2, 3), "ShophouseE": lambda: shophouse("ShophouseE", "white", 2, 4, open_=True, balcony=False),
     "HouseA": lambda: house("HouseA", "cream"), "HouseB": lambda: house("HouseB", "green", w=8.2, d=6), "HouseC": lambda: house("HouseC", "salmon", "zinc", 7.4, 5.6), "FoodStall": lambda: stall("FoodStall", 5), "Minimarket": lambda: minimarket("Minimarket", 6), "Office": lambda: office("Office")}
    for j in jobs: jobs[j]()
    preview()
