"""Street furniture, plants and buildings."""
import sys; import os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import *
from vehicles import bake_model, show_atlas, dedupe
from mathutils import Matrix
def grab(key, skip=()):
    open_blend(key); ev = []
    for o in [o for o in meshes() if not o.hide_render]:
        for m in o.modifiers:
            if m.type == 'SUBSURF': m.levels = min(1, m.render_levels)
        e = evaluated(o, skip)
        if tris(e): ev.append(e)
        else: bpy.data.objects.remove(e)
    only(ev); return ev
def bounds(ev): return [min(v.co[i] for o in ev for v in o.data.vertices) for i in range(3)], [max(v.co[i] for o in ev for v in o.data.vertices) for i in range(3)]
def base(ev, scale=1, turn=0, center=True, tilt=None):
    if tilt: [o.data.transform(Matrix.Rotation(math.radians(tilt), 4, 'X')) for o in ev]
    lo, hi = bounds(ev); c = Matrix.Translation((-(lo[0] + hi[0]) / 2 if center else 0, -(lo[1] + hi[1]) / 2 if center else 0, -lo[2]))
    M = Matrix.Scale(scale, 4) @ Matrix.Rotation(math.radians(turn), 4, 'Z') @ c; [o.data.transform(M) for o in ev]
    print("bounds", [[round(x, 2) for x in b] for b in bounds(ev)])
def shot(name, o, dist=1.5, el=.35):
    show_atlas(o) if o else None
    lo, hi = bounds([o]); c = [(a + b) / 2 for a, b in zip(lo, hi)]; s = max(b - a for a, b in zip(lo, hi))
    sky(1, rot=40); render(WORK + f"/r_{name}.png", (c[0] - s * dist * .55, c[1] - s * dist, c[2] + s * el), c, 40, 420, 420, 12)
JOBS = {}
def job(f): JOBS[f.__name__] = f; return f
@job
def Kerucut(): ev = grab("e64bc5c3"); ev = [e for e in ev]; base(ev, 1); lo, hi = bounds(ev); base(ev, .70 / (hi[2] - lo[2])); o = bake_model(ev, "Kerucut", 900, 256); export("Kerucut", [o]); shot("Kerucut", o)
@job
def LampuJalan(): ev = grab("a6e8d711"); base(ev, 7.6 / 9.1, center=False); o = bake_model(ev, "LampuJalan", 1500, 256); export("LampuJalan", [o]); shot("LampuJalan", o)
@job
def PagarJalan(): ev = grab("a040dfd4"); base(ev, 1); o = bake_model(ev, "PagarJalan", 900, 512); export("PagarJalan", [o]); shot("PagarJalan", o)
@job
def AC(): ev = grab("435842dd"); base(ev, 1, tilt=90); lo, hi = bounds(ev); base(ev, .85 / max(hi[0] - lo[0], hi[1] - lo[1])); o = bake_model(ev, "AC", 400, 256); export("AC", [o]); shot("AC", o)
@job
def TiangListrik():
    ev = grab("22c729b0"); ev2 = [e for e in ev if max(e.dimensions) < 14 and min(v.co.x for v in e.data.vertices) > -4 and max(v.co.x for v in e.data.vertices) < 4]; [bpy.data.objects.remove(e) for e in ev if e not in ev2]
    p = next(e for e in ev2 if e.name.startswith("Concrete_Pole")); c = [(min(v.co[i] for v in p.data.vertices) + max(v.co[i] for v in p.data.vertices)) / 2 for i in range(2)]
    [e.data.transform(Matrix.Diagonal((.78, .78, .78, 1)) @ Matrix.Translation((-c[0], -c[1], 0))) for e in ev2]
    ins = [(round(v[0], 2), round(v[1], 2), round(v[2], 2)) for e in ev2 if "nsulator" in e.name for v in [sum((Vector(b) for b in e.bound_box), Vector()) / 8 * .78]]; print("isolator", ins[:12])
    o = bake_model(ev2, "TiangListrik", 3200, 512); export("TiangListrik", [o]); shot("TiangListrik", o)
@job
def LampuLaluLintas():
    # Post 3.4 m with a side arm: two three-light heads.  Lenses are kept as separate meshes named by colour.
    ev = {e.name.split("_ev")[0]: e for e in grab("f08d0b36")}
    lens = {"Merah1": "Circle.001", "Kuning1": "Circle.007", "Hijau1": "Circle.005", "Merah2": "Circle.010", "Kuning2": "Circle.014", "Hijau2": "Circle.012"}
    K = 1.45; M = Matrix.Scale(K, 4); [e.data.transform(M) for e in ev.values()]
    col = {"Merah": (1, .06, .03), "Kuning": (1, .55, .04), "Hijau": (.05, 1, .35)}; out = []
    for n, k in lens.items():
        l = ev.pop(k); g = "".join(c for c in n if c.isalpha()); l.data.materials.clear(); l.data.materials.append(mat("Lampu " + g, col[g], 0, .5, emit=col[g], power=3.2)); l.data.polygons.foreach_set("material_index", [0] * len(l.data.polygons)); l.name = l.data.name = n; drop_uv(l, ""); l.data.uv_layers.new(name="RK")
        d = l.copy(); d.data = l.data.copy(); bpy.context.scene.collection.objects.link(d); d.data.transform(Matrix.Translation((0, .006, 0))); d.data.materials.clear(); d.data.materials.append(mat("mati " + g, tuple(c * .09 for c in col[g]), 0, .25)); d.name = "x" + n; ev["x" + n] = d; l.data.transform(Matrix.Translation((0, -.004, 0))); out.append(l)
    o = bake_model(list(ev.values()), "LampuLaluLintas", 2600, 512); export("LampuLaluLintas", [o] + out); shot("LampuLaluLintas", o, 1.3, .1)
def leaves(ev, name, height, tris_total, size, keep=1.0, grow=1.0, alpha_mats=(), smooth_v=.12, turn=0):
    """Plants: thin out leaf cards (enlarging the rest), then reuse the original UVs per texture."""
    base(ev, 1, turn); lo, hi = bounds(ev); base(ev, height / hi[2]); return ev
@job
def Kelapa():
    ev = grab("29ae795b"); base(ev, 1); lo, hi = bounds(ev); base(ev, 8.2 / hi[2]); plant(ev, "Kelapa", 1.0)
@job
def Peneduh():
    ev = grab("c1ff7e7c"); base(ev, 1); lo, hi = bounds(ev); base(ev, 6.4 / hi[2]); plant(ev, "Peneduh", .032, 3.6, trunk=1100)
@job
def Pisang():
    ev = grab("f677ac0e"); ev = [e for e in ev if e.material_slots and any(k in (s.material.name if s.material else "") for s in e.material_slots for k in ("20259", "200259"))]; only(ev); base(ev, 1); lo, hi = bounds(ev); base(ev, 3.1 / hi[2]); plant(ev, "Pisang", 1, 1, trunk=500)
def tex(m):
    fs, c = source(m, 'Base Color'); al, _ = source(m, 'Alpha')
    def img(sk, d=0):
        if not sk or d > 6: return None
        n = sk.node
        if n.type == 'TEX_IMAGE': return n.image
        for i in n.inputs:
            if i.is_linked:
                r = img(i.links[0].from_socket, d + 1)
                if r: return r
    return img(fs), img(al), c
def plant(ev, name, keep, grow=1.0, trunk=900):
    """Every material becomes a cell in one RGBA atlas, original UVs are remapped into it."""
    import random, numpy as np
    random.seed(7); o = join(ev, name); ms = [s.material for s in o.material_slots]; info = [tex(m) for m in ms]
    area = [0] * len(ms)
    for p in o.data.polygons: area[p.material_index] += p.area
    print(name, tris(o), [(m.name, a.name if a else None, b.name if b else None, round(x, 1)) for m, (a, b, _), x in zip(ms, info, area)])
    leafy = [bool(b) and ("runk" not in m.name.lower()) for m, (a, b, _) in zip(ms, info)]
    order = sorted(range(len(ms)), key=lambda i: -area[i]); used = [i for i in order if area[i] > 0]
    cells = [(0, 0, .5), (.5, 0, .5), (0, .5, .5), (.5, .5, .25), (.75, .5, .25), (.5, .75, .25), (.75, .75, .25)]; S = 1024; A = np.zeros((S, S, 4), np.float32); place_ = {}
    for i, c in zip(used, cells):
        a, b, const = info[i]; n = int(c[2] * S)
        if a:
            im = a.copy(); im.scale(n, n); px = np.array(im.pixels[:], np.float32).reshape(n, n, 4)
        else: px = np.ones((n, n, 4), np.float32) * np.array([*(const[:3] if const else (.3, .4, .2)), 1], np.float32)
        if b and leafy[i]:
            q = b.copy(); q.scale(n, n); r = np.array(q.pixels[:], np.float32).reshape(n, n, 4); al = r[..., 3] if (b == a and r[..., 3].min() < .5) else r[..., 0]; px[..., 3] = al
            w = al[..., None] > .4; mean = (px[..., :3] * w).sum((0, 1)) / max(1, w.sum()); px[..., :3] = np.where(w, px[..., :3], mean)
        else: px[..., 3] = 1
        y, x = int(c[1] * S), int(c[0] * S); A[y:y + n, x:x + n] = px; place_[i] = c
    un = o.data.uv_layers.active.name; bm = bmesh.new(); bm.from_mesh(o.data); uv = bm.loops.layers.uv[un]
    kill = []; seen = set(); bm.faces.index_update()
    if keep < 1:
        for f in bm.faces:
            if f.index in seen or not leafy[f.material_index]: continue
            st = [f]; isl = []; seen.add(f.index)
            while st:
                q = st.pop(); isl.append(q)
                for ed in q.edges:
                    for g in ed.link_faces:
                        if g.index not in seen and leafy[g.material_index]: seen.add(g.index); st.append(g)
            if random.random() > keep: kill += isl
            elif grow != 1:
                vs = {v for q in isl for v in q.verts}; c = sum((v.co for v in vs), Vector()) / len(vs)
                for v in vs: v.co = c + (v.co - c) * grow
    if kill: bmesh.ops.delete(bm, geom=kill, context='FACES')
    for f in bm.faces:
        c = place_.get(f.material_index, (0, 0, .5)); e = 3 / S; us = [l[uv].uv.copy() for l in f.loops]; mu = [math.floor(min(u[k] for u in us) + 1e-4) for k in (0, 1)]
        for l in f.loops:
            u = l[uv].uv; l[uv].uv = [c[k] + e + min(1, max(0, (u[k] - mu[k]))) * (c[2] - 2 * e) for k in (0, 1)]
    lf = [leafy[i] for i in range(len(ms))]; bm.to_mesh(o.data)
    for f in bm.faces: pass
    bm.free()
    if name == "Pisang":
        for i in range(len(ms)): lf[i] = lf[i]
    # the trunk can be simplified, leaves must keep their cards
    parts = []
    for want in (True, False):
        b = bmesh.new(); b.from_mesh(o.data); bmesh.ops.delete(b, geom=[f for f in b.faces if lf[f.material_index] != want], context='FACES')
        if len(b.faces): q = finish_bm("p", b, None); [q.data.materials.append(m) for m in ms]; parts.append(q); (decimate(q, 4200) if want and tris(q) > 9000 else None if want else decimate(q, trunk))
        else: b.free()
    bpy.data.objects.remove(o); o = join(parts, name)
    im = bpy.data.images.new(name, S, S, alpha=True); im.pixels.foreach_set(A.ravel()); im.filepath_raw = f"{OUT}/Models/{name}.png"; im.file_format = 'PNG'; im.save()
    for i in range(len(o.material_slots)): o.data.materials[i] = mat(name + " daun", (1, 1, 1), 0, .85, map=name + ".png", mode="clip", double=True)
    dedupe(o)
    for u in [u.name for u in o.data.uv_layers if u.name != un]: o.data.uv_layers.remove(o.data.uv_layers[u])
    for p in o.data.polygons: p.use_smooth = True
    # distant version: two crossed cards with a transparent render
    lo, hi = bounds([o]); w = max(hi[0] - lo[0], hi[1] - lo[1]); h = hi[2]; show_atlas(o); [setattr(q, 'hide_render', q is not o) for q in bpy.data.objects if q.type == 'MESH']
    sky(1.25, (1, 1, 1)); s_ = bpy.context.scene; side = max(w, h); render(f"{OUT}/Models/{name}Jauh.png", (0, -30, h / 2), (0, 0, h / 2), 10, 512, 512, 32, film=True, ortho=side)
    far = mat(name + " jauh", (1, 1, 1), 0, .95, map=name + "Jauh.png", mode="clip", double=True); v = []; f = []
    for a in (0, 90): c, q = math.cos(math.radians(a)) * side / 2, math.sin(math.radians(a)) * side / 2; z0 = h / 2 - side / 2; n = len(v); v += [(-c, -q, z0), (c, q, z0), (c, q, z0 + side), (-c, -q, z0 + side)]; f.append((n, n + 1, n + 2, n + 3))
    L = obj_from(name + "_Jauh", v, f, far); u = L.data.uv_layers.new(name="RK"); [setattr(u.data[l], 'uv', c) for p in L.data.polygons for l, c in zip(p.loop_indices, ((0, 0), (1, 0), (1, 1), (0, 1)))]
    export(name, [o, L]); L.hide_render = True; s_.render.film_transparent = False; shot(name, o)
if __name__ == "__main__":
    for n in args(): JOBS[n]()
