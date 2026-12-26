"""Traffic vehicles: decimate, bake materials to one atlas, keep body paint as its own slot, export."""
import sys; import os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import *
from mathutils import Matrix
CFG = {
 "Van":   dict(key="af57776f", tris=9000, scale=.92, glass=("Windows.001",), paint=()),
 "Suv":   dict(key="84e85e41", tris=19000, skip=("SUBSURF",), scale=.97, glass=("glass.dark.001",), paint=("carPaint_color",), badge=((-.25, -9, .55), (.25, -1.95, 1.02)), chrome=("Metal-gray",),
               color={"plate": (.8, .8, .78), "mirror": (.4, .42, .45), "headlights": (.75, .77, .8), "glass_headlights": (.55, .58, .62), "glass_backlights": (.35, .02, .02), "backights.off": (.3, .02, .02), "backights.red": (.4, .02, .02)}),
 "Bus":   dict(key="a45fd4c9", tris=15000, scale=.80, turn=180, glass=(), paint=()),
 "Motorbike": dict(key="6b631bd7", tris=7500, scale=.80, glass=(), paint=()),
}
MASKS = ((("Y", -.31, .02), ("Z", .825, .915)), (("Y", .13, .42), ("Z", .655, .74)), (("X", -.042, .028), ("Y", -3, -.55), ("Z", .998, 1.072)))
def bake_model(objs, name, tris_total, size=1024, paint=(), glass=(), color=None, smooth_v=.35, rough=True, angle=45, folder="Models", keep_uv=False, extra_slots=None):
    """objs: evaluated meshes. Returns a joined, atlas-baked mesh."""
    objs = [o for o in objs if tris(o)]
    for o in objs:
        bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=.0004); bm.to_mesh(o.data); bm.free()
        if o.data.has_custom_normals: bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o; bpy.ops.mesh.customdata_custom_splitnormals_clear()
    w = {o: math.sqrt(tris(o)) * (3.2 if any(s.material and s.material.name in paint + glass for s in o.material_slots) else 2.4 if any(s.material and s.material.name == 'tyre' for s in o.material_slots) else 1) for o in objs}; left = tris_total; todo = sorted(objs, key=lambda o: tris(o) / w[o]); sw = sum(w.values())
    for o in todo:      # small parts keep their shape, dense ones absorb the reduction
        q = min(tris(o), max(24, int(left * w[o] / sw))); sw -= w[o]; left -= q; decimate(o, q)
    o = join(objs, name)
    if tris(o) > tris_total * 1.15: decimate(o, tris_total)
    smooth(o, angle)
    cat = mat(f"{name} cat", (.6, .6, .6), .25, .22) if paint else None
    glass = mat(f"{name} glass", (.018, .022, .026), .2, .06) if glass else None
    ps = [i for i, s in enumerate(o.material_slots) if s.material and s.material.name in paint]; gs = [i for i, s in enumerate(o.material_slots) if s.material and s.material.name in glass]
    print(name, tris(o), "slots", [s.material.name if s.material else None for s in o.material_slots], ps, gs)
    # separate slots first so the atlas is spent on textured parts only
    solid = [p.index for p in o.data.polygons if p.material_index in ps + gs]
    for i, s in enumerate(o.material_slots):
        if not s.material: o.data.materials[i] = mat("empty", (.05, .05, .05), 0, .6)
    unwrap(o, .003, 66)
    uv = o.data.uv_layers["RK"].data; ss = set(solid)
    if ss:
        for p in o.data.polygons:
            if p.index in ss:
                for l in p.loop_indices: uv[l].uv = (uv[l].uv - Vector((.5, .5))) * .02
        bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.pack_islands(rotate=False, scale=True, margin=.002, shape_method='AABB'); bpy.ops.object.mode_set(mode='OBJECT')
    d = f"{OUT}/{folder}"
    emit_bake(o, f"{d}/{name}.jpg", 'Base Color', (.4, .4, .4, 1), size, color)
    atlas = mat(f"{name} atlas", (1, 1, 1), 0, 1 - smooth_v, map=f"{name}.jpg")
    drop_uv(o)
    for i in range(len(o.material_slots)): o.data.materials[i] = cat if i in ps else glass if i in gs else atlas
    dedupe(o); return o
def dedupe(o):
    names = []; remap = {}
    for i, s in enumerate(o.material_slots):
        if s.material not in names: names.append(s.material)
        remap[i] = names.index(s.material)
    idx = [remap[p.material_index] for p in o.data.polygons]; o.data.materials.clear(); [o.data.materials.append(m) for m in names]; o.data.polygons.foreach_set("material_index", idx); o.data.update()
def show_atlas(o, folder="Models"):
    for s in o.material_slots:
        rk = json.loads(s.material['rk'])
        if rk.get('map'):
            nt = s.material.node_tree; b = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'); t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(f"{OUT}/{folder}/{rk['map']}"); nt.links.new(t.outputs[0], b.inputs['Base Color'])
            if rk.get('mode') == 'clip': nt.links.new(t.outputs[1], b.inputs['Alpha'])
if __name__ == "__main__":
    for name in args():
        c = CFG[name]; open_blend(c["key"]); ev = []
        def lettering(e, isl, vs):
            """Small loose metal pieces on the outer skin away from the wheels: rings, model names, engine badges."""
            m = e.material_slots[isl[0].material_index].material
            if not m or m.name not in c.get("chrome", ()): return False
            size = [max(v[i] for v in vs) - min(v[i] for v in vs) for i in range(3)]; y = vs[0].y; z = vs[0].z
            wheel = any(abs(y - k) < .42 for k in (-1.32, 1.34)) and z < .75
            hit = max(size) < .33 and not wheel and size[2] < .12
            if hit: print("lettering", e.name, [round(v, 2) for v in vs[0]], [round(v, 3) for v in size])
            return hit
        for o in [o for o in meshes() if not o.hide_render]:
            for m in o.modifiers:
                if m.type == 'SUBSURF': m.levels = min(1, m.render_levels)
            e = evaluated(o, c.get("skip", ()))
            if len(e.data.polygons): ev.append(e)
        only(ev)
        if c.get("badge"):
            a, b = c["badge"]
            for e in ev:
                bm = bmesh.new(); bm.from_mesh(e.data); seen = set(); kill = []
                for f in bm.faces:
                    if f.index in seen: continue
                    st = [f]; isl = []; seen.add(f.index)
                    while st:
                        q = st.pop(); isl.append(q)
                        for ed in q.edges:
                            for g in ed.link_faces:
                                if g.index not in seen: seen.add(g.index); st.append(g)
                    vs = [v.co for q in isl for v in q.verts]
                    if lettering(e, isl, vs) or all(all(a[i] <= v[i] <= b[i] for i in range(3)) for v in vs) and max(v.z for v in vs) - min(v.z for v in vs) < .2 and max(v.x for v in vs) - min(v.x for v in vs) < .32: kill += isl
                if kill: print("badge", e.name, len(kill), e.material_slots[kill[0].material_index].material.name); bmesh.ops.delete(bm, geom=kill, context='FACES'); bm.to_mesh(e.data)
                bm.free()
        print("raw", [(e.name, tris(e)) for e in sorted(ev, key=tris)[-12:]])
        lo = Vector([min(v.co[i] for o in ev for v in o.data.vertices) for i in range(3)]); hi = Vector([max(v.co[i] for o in ev for v in o.data.vertices) for i in range(3)])
        low = [v.co.x for o in ev for v in o.data.vertices if v.co.z < lo.z + .16]; mid = sum(low) / len(low)
        M = Matrix.Scale(c["scale"], 4) @ Matrix.Rotation(math.radians(c.get("turn", 0)), 4, 'Z') @ Matrix.Translation((-(lo.x + hi.x) / 2 if name != "Motorbike" else -mid, -(lo.y + hi.y) / 2, -lo.z))
        for o in ev: o.data.transform(M)
        for sd in (-1, 1):      # number plate faces: where Unity puts the numbers
            fs = [(o, p) for o in ev for p in o.data.polygons if o.material_slots and o.material_slots[p.material_index].material and o.material_slots[p.material_index].material.name == "plate" and p.normal.y * sd > .5]
            if fs:
                vs = [o.data.vertices[i].co for o, p in fs for i in p.vertices]; n = sum((p.normal * p.area for o, p in fs), Vector()).normalized()
                print("plate", sd, "min", [round(min(v[i] for v in vs), 3) for i in range(3)], "max", [round(max(v[i] for v in vs), 3) for i in range(3)], "normal", [round(v, 3) for v in n])
        if name == "Motorbike":   # paint out the maker's lettering on the tank and side panels
            for sl in ev[0].material_slots:
                nt = sl.material.node_tree; b = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'); sk = b.inputs['Base Color']; fs = sk.links[0].from_socket
                g = nt.nodes.new("ShaderNodeNewGeometry"); sp = nt.nodes.new("ShaderNodeSeparateXYZ"); nt.links.new(g.outputs['Position'], sp.inputs[0])
                for MASK in MASKS:
                    fac = None
                    for ax, lo_, hi_ in MASK:
                        for op, v_ in (('GREATER_THAN', lo_), ('LESS_THAN', hi_)):
                            n = nt.nodes.new("ShaderNodeMath"); n.operation = op; n.inputs[1].default_value = v_; nt.links.new(sp.outputs[ax], n.inputs[0])
                            if fac: q = nt.nodes.new("ShaderNodeMath"); q.operation = 'MULTIPLY'; nt.links.new(fac, q.inputs[0]); nt.links.new(n.outputs[0], q.inputs[1]); fac = q.outputs[0]
                            else: fac = n.outputs[0]
                    mx = nt.nodes.new("ShaderNodeMix"); mx.data_type = 'RGBA'; nt.links.new(fac, mx.inputs['Factor']); nt.links.new(fs, mx.inputs[6]); mx.inputs[7].default_value = (.014, .017, .026, 1) if len(MASK) == 2 else (.07, .075, .085, 1); fs = mx.outputs[2]
                nt.links.new(fs, sk)
        o = bake_model(ev, name, c["tris"], paint=c["paint"], glass=c["glass"], color=c.get("color"))
        dim = [round(max(v.co[i] for v in o.data.vertices) - min(v.co[i] for v in o.data.vertices), 3) for i in range(3)]
        export(name, [o], extra=dict(size=[dim[0], dim[2], dim[1]]))
        show_atlas(o); sky(1); L = dim[1]; render(WORK + f"/s_{name}.png", (-6, 0, dim[2] / 2), (0, 0, dim[2] / 2), 36, 900, 600, 16, ortho=L * 1.05); render(WORK + f"/v_{name}.png", (-L * 1.0, -L * 1.35, L * .5), (0, 0, dim[2] * .45), 36, 700, 460, 16)
