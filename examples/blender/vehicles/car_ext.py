import sys; import os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import *
SX, SY, SZ, DY = 1.04, .957, .975, -.055
FONT = ROOT + "/Assets/Driving/Resources/Typography/BarlowSemiCondensed-SemiBold.ttf"
DROP = {"Circle", "Cylinder.002", "Cylinder.003", "Cylinder.004", "Cube.002", "Cube.004", "Cube.024", "Cube.026", "Cube.048", "Cube.049", "Cube.050"} | {f"Cube.{i:03d}" for i in range(27, 46) if i != 44}

def spec():
    return dict(
        paint=mat("Cat", (.55, .035, .03), .25, .22, coat=1), black=mat("Black plastic", (.018, .019, .02), 0, .5),
        gloss=mat("Glossy black", (.008, .008, .009), .1, .12), glass=mat("Glass", (.012, .016, .018), .1, .05, mode="blend", alpha=.72),
        chrome=mat("Chrome", (.72, .73, .74), 1, .16), alloy=mat("Aloi", (.55, .56, .58), 1, .28), rim=mat("Black rim", (.03, .031, .034), .7, .32),
        tyre=mat("Tire", (.022, .022, .023), 0, .82), lens=mat("Front lens", (.42, .45, .49), .85, .07), red=mat("Red lens", (.33, .008, .006), 0, .24),
        amber=mat("Amber lens", (.75, .26, .02), 0, .18), steel=mat("Disc", (.35, .35, .36), 1, .4), plate=mat("Plate", (.86, .86, .84), 0, .4),
        ink=mat("Plate text", (.015, .015, .015), 0, .5), inner=mat("Dark interior", (.012, .012, .013), 0, .9),
        clear=mat("Clear lens", (.8, .86, .92), 0, .03, mode="glass", alpha=.1), reflector=mat("Reflector", (.3, .32, .35), 1, .2),
        projector=mat("Projector lens", (.09, .11, .14), .6, .04),
        bowl=mat("Lamp housing", (.07, .075, .085), .7, .35))

if __name__ == "__main__":
    open_blend("9a08c3db")
    from mathutils import Matrix
    M = spec()
    alias = {"Material": "paint", "Material.003": "glass", "Material.004": "lens", "Material.007": "red", "Material.005": "amber", "Material.006": "chrome",
             "Material.001": "chrome", "Material.002": "amber", "Material.008": "red", "Logo1.001": "alloy", "Cromium.001": "black", "Metal-Black.001": "rim",
             "Logo.rim center.001": "alloy", "Car rubber wheel.001": "tyre", "Car paint.002": "black", "Material.012": "plate", "Material.015": "gloss", "Material.011": "black"}
    byname = {"Cube.023": "black", "Cylinder": "black", "Cylinder.001": "black", "Cube.018": "clear", "Cube.019": "reflector", "Cube.054": "projector", "Cube.003": "chrome", "Cube.010": "paint", "Cube.011": "paint", "Cube.051": "inner", "Plane.001": "black", "Plane.008": "black"}
    ev = {}
    for o in [o for o in meshes()]:
        if o.name in DROP or o.name.startswith(("Text", "Bolt", "Circle")): continue
        skip = ('SUBSURF',) if o.name.startswith("Plane") else ('SOLIDIFY',) if o.name in ("Cube", "Cube.044") else ()
        for m in o.modifiers:
            if m.type == 'SUBSURF': m.levels = min(2, m.render_levels)
            if m.type == 'BEVEL': m.segments = min(2, m.segments)
        e = evaluated(o, skip); e["src"] = o.name
        # The headlamp bowl is modelled facing into the body; through a clear lens the inside must be the front.
        if o.name == "Cube.019": e.data.flip_normals()
        for i, s in enumerate(e.material_slots):
            old = s.material.name if s.material else ""
            e.data.materials[i] = M[byname.get(o.name) or alias.get(old, "black" if old else "gloss")]
        if not len(e.data.materials): e.data.materials.append(M[byname.get(o.name, "gloss")])
        ev[o.name] = e
    only(list(ev.values()))
    S = Matrix.Diagonal((SX, SY, SZ, 1)); S = Matrix.Translation((0, DY, 0)) @ S
    wheels = {"FR": "003", "FL": "001", "RR": "002", "RL": ""}
    out = []
    WR = .29
    src = {tag: (ev.pop("rubber" + ("." + suf if suf else "")), ev.pop("rim" + ("." + suf if suf else ""))) for tag, suf in wheels.items()}
    mid = lambda o: sum((Vector(b) for b in o.bound_box), Vector()) / 8
    donor = {"FR": "FR", "FL": "FL", "RR": "FR", "RL": "FL"}      # the rear rims are doubled meshes and break when reduced
    rims = {}
    for tag, (t, r) in src.items():
        d = donor[tag]; dt, dr = src[d]; c = mid(t)
        m = dr.copy(); m.data = dr.data.copy(); bpy.context.scene.collection.objects.link(m)
        m.data.transform(Matrix.Translation(c - mid(dt))); rims[tag] = m
    def tyre(c, R, r_in, half):
        rim_side = [(r_in, -.80), (r_in + (R - r_in) * .22, -.97), (r_in + (R - r_in) * .55, -1.0), (R - .022, -.96), (R - .006, -.85), (R, -.70)]
        tread = [(R, -.44), (R - .007, -.41), (R - .007, -.32), (R, -.29), (R, -.06), (R - .007, -.035), (R - .007, .035), (R, .06), (R, .29), (R - .007, .32), (R - .007, .41), (R, .44)]
        prof = rim_side + tread + [(r, -x) for r, x in rim_side[::-1]]
        n = 72; v = []; f = []; q = len(prof)
        for a in range(n):
            th = 2 * math.pi * a / n
            for k, (r, x) in enumerate(prof):
                sipe = .006 if a % 3 == 0 and .5 < abs(x) < .9 and r > R - .01 else 0
                v.append((c.x + x * half, c.y + (r - sipe) * math.cos(th), c.z + (r - sipe) * math.sin(th)))
        for a in range(n):
            b = (a + 1) % n
            for k in range(q - 1): f.append((a * q + k, a * q + k + 1, b * q + k + 1, b * q + k))
        o = obj_from("tire", v, f, M["tyre"])
        if sum((p.center - c).dot(p.normal) * p.area for p in o.data.polygons) < 0: o.data.flip_normals()
        smooth(o, 38); return o
    for tag, (t, r) in src.items():
        c = mid(t); R = max(abs(v.co.z - c.z) for v in t.data.vertices); half = (max(v.co.x for v in t.data.vertices) - min(v.co.x for v in t.data.vertices)) / 2
        r = rims[tag]; decimate(r, 8000); smooth(r, 40)
        r_rim = max(math.hypot(v.co.y - c.y, v.co.z - c.z) for v in r.data.vertices)
        rubber_ = tyre(c, R, r_rim - .01, half)
        side = -1 if c.x < 0 else 1
        disc = cyl("d", .16, .02, (c.x - side * .03, c.y, c.z), M["steel"], (0, 90, 0), 28)
        back = cyl("b", .238, .03, (c.x - side * .075, c.y, c.z), M["inner"], (0, 90, 0), 28)
        w = join([rubber_, r, disc, back], "Wheel" + tag)
        w.data.transform(Matrix.Translation(-c)); k = WR / R; w.data.transform(Matrix.Diagonal((k, k, k, 1)))
        loc = S @ c; w.location = (math.copysign(.695, c.x), loc.y, WR); print("wheel", tag, loc, R, "rim", round(r_rim, 3)); out.append(w)
    for t, r in src.values(): bpy.data.objects.remove(t); bpy.data.objects.remove(r)
    for e in ev.values(): e.data.transform(S)
    # lamps that switch on and off are separate, slightly raised copies
    def glow(srcs, name, color, side=None, grow=.004):
        cs = []
        for s in srcs:
            c = ev[s].copy(); c.data = ev[s].data.copy(); bpy.context.scene.collection.objects.link(c); c.data.materials.clear()
            bm = bmesh.new(); bm.from_mesh(c.data)
            if side: bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.calc_center_median().x * side < 0], context='FACES')
            bm.normal_update()
            for v in bm.verts: v.co += v.normal * grow
            bm.to_mesh(c.data); bm.free(); cs.append(c)
        o = join(cs, name); o.data.materials.clear(); o.data.materials.append(mat("Lit " + color[0], color[1], 0, .4, emit=color[1], power=4)); return o
    def band(src_, name, lo, hi, material):
        c = src_.copy(); c.data = src_.data.copy(); bpy.context.scene.collection.objects.link(c); c.name = name
        bm = bmesh.new(); bm.from_mesh(c.data)
        for x in (lo, -lo, hi, -hi):
            if 0 < abs(x) < 2: bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(x, 0, 0), plane_no=(1, 0, 0))
        bmesh.ops.delete(bm, geom=[f for f in bm.faces if not lo <= abs(f.calc_center_median().x) < hi], context='FACES'); bm.to_mesh(c.data); bm.free()
        c.data.materials.clear(); c.data.materials.append(material)
        for p in c.data.polygons: p.material_index = 0
        return c
    tail = ev.pop("Cube.001")
    print("BBOX tail", [round(a, 3) for a in (min(abs(v.co.x) for v in tail.data.vertices), max(abs(v.co.x) for v in tail.data.vertices))])
    ev["tailReverse"] = band(tail, "tailReverse", 0, .37, M["lens"]); ev["tailSignal"] = band(tail, "tailSignal", .37, .455, M["amber"]); ev["tailBrake"] = band(tail, "tailBrake", .455, 2, M["red"])
    bpy.data.objects.remove(tail)
    hot = [glow(["tailBrake", "Cube.056"], "BrakeLight", ("red", (1, .05, .02)))]
    hot += [glow(["Cube.052"], "SignalFrontRight", ("signal", (1, .42, .03)), -1), glow(["Cube.052"], "SignalFrontLeft", ("signal", (1, .42, .03)), 1)]
    for sd, nm in ((-1, "Right"), (1, "Left")):
        ev["fs" + nm] = box("fs", (.03, .03, .11), (sd * .665, -1.605, .45), M["amber"], .008, rot=(0, 0, sd * 40))
        hot += [glow(["tailSignal"], "SignalRear" + nm, ("signal", (1, .42, .03)), -sd)]
        a = next(h for h in hot if h.name == "SignalFront" + nm); b = glow(["fs" + nm], "x", ("signal", (1, .42, .03))); hot.remove(a); hot.append(join([a, b], "SignalFront" + nm))
    hot.append(glow(["Cube.054"], "Headlight", ("white", (1, .97, .88)), None, .01))
    from mathutils.bvhtree import BVHTree
    lens = BVHTree.FromObject(ev["Cube.018"], bpy.context.evaluated_depsgraph_get())
    for sd in (-1, 1):
        pts = sorted({(round(v.co.x, 4), round(v.co.z, 4), v.co.y) for v in ev["Cube.018"].data.vertices if v.co.x * sd > 0})
        def half(seq):
            h = []
            for q in seq:
                while len(h) > 1 and (h[-1][0] - h[-2][0]) * (q[1] - h[-2][1]) - (h[-1][1] - h[-2][1]) * (q[0] - h[-2][0]) <= 0: h.pop()
                h.append(q)
            return h[:-1]
        hull = half(pts) + half(pts[::-1])
        cx = sum(q[0] for q in hull) / len(hull); cz = sum(q[1] for q in hull) / len(hull); deep = max(q[2] for q in pts) + .05
        front = []
        for x, z, y in hull:
            xi = cx + (x - cx) * 1.015; zi = cz + (z - cz) * 1.015 + (.010 if z > cz else 0)      # up to the edge of the paint, so nothing shows through above the lens
            hit = lens.ray_cast(Vector((xi, -3, zi)), Vector((0, 1, 0)))
            front.append((xi, (hit[0].y if hit[0] else y) + .006, zi))
        back = [(cx + (x - cx) * .8, deep, cz + (z - cz) * .8) for x, y, z in front]
        n = len(front); v = front + back
        f = [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)] + [tuple(range(n, 2 * n))]
        o = obj_from("ember", v, f, M["bowl"])
        centre = Vector((cx, (min(q[1] for q in front) + deep) / 2, cz))
        bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        if sum((centre - q.calc_center_median()).dot(q.normal) * q.calc_area() for q in bm.faces) < 0: bmesh.ops.reverse_faces(bm, faces=bm.faces)
        bm.to_mesh(o.data); bm.free(); ev["ember" + str(sd)] = o
    # Indonesian-style civil plate: white base, black characters
    for y, r, z in ((-1.757, 0, .43), (1.684, 180, .455)):
        p = prism("plate", rounded(.43, .135, .012), .008, M["plate"], .002); place(p, (0, y, z), (0, 0, r)); ev[f"pl{r}"] = p
        for t, s, dz in (("B 1204 RKD", .082, .013), ("12 · 29", .028, -.046)):
            cu = bpy.data.curves.new("t", 'FONT'); cu.body = t; cu.size = s; cu.align_x = 'CENTER'; cu.align_y = 'CENTER'; cu.font = bpy.data.fonts.load(FONT, check_existing=True); cu.resolution_u = 2
            to = bpy.data.objects.new("t", cu); bpy.context.scene.collection.objects.link(to)
            to.matrix_world = Euler((0, 0, math.radians(r))).to_matrix().to_4x4() @ Matrix.Translation((0, -.0055, dz)) @ Euler((math.radians(90), 0, 0)).to_matrix().to_4x4()
            e = evaluated(to); bpy.data.objects.remove(to); e.data.transform(Matrix.Translation((0, y, z))); e.data.materials.clear(); e.data.materials.append(M["ink"]); ev[f"t{r}{t}"] = e
    for n in ("Plane.001", "Plane.008"): decimate(ev[n], 300)
    for n, e in ev.items():
        lim = {"Cube": 15000, "Cube.021": 9000, "Cube.044": 13000, "Cube.006": 5000, "Cube.008": 5000, "Cube.014": 1800, "Cube.018": 1600, "Cube.020": 1200, "Cube.007": 1400, "Cube.009": 1400, "Cube.018": 900, "Cube.019": 1400, "tailBrake": 900, "tailSignal": 900, "tailReverse": 900}.get(n, 9999 if n.startswith("pl") else 420)
        if n in ("Cube", "Cube.006", "Cube.008", "Cube.021", "Cube.044"):      # shell, doors, bumpers: copied normals drew a false dent on the doors and pale seams on the bumpers
            if tris(e) > lim: decimate(e, lim)
            bpy.ops.object.select_all(action='DESELECT'); e.select_set(True); bpy.context.view_layer.objects.active = e
            bpy.ops.mesh.customdata_custom_splitnormals_clear(); smooth(e, 30)
            w = e.modifiers.new("w", 'WEIGHTED_NORMAL'); w.keep_sharp = True; w.weight = 80; apply(e)      # the big flat panels set the shading, not the slivers at their rims
        elif tris(e) > lim:
            hi = e.copy(); hi.data = e.data.copy(); bpy.context.scene.collection.objects.link(hi)
            decimate(e, lim); t = e.modifiers.new("n", 'DATA_TRANSFER'); t.object = hi; t.use_loop_data = True; t.data_types_loops = {'CUSTOM_NORMAL'}; t.loop_mapping = 'POLYINTERP_NEAREST'
            apply(e); bpy.data.objects.remove(hi)
    g = ev["Cube.021"]; g.data.materials.append(M["black"]); bi = len(g.data.materials) - 1
    for p in g.data.polygons:
        if abs(p.center.x) < .50 and .30 < p.center.z < .53: p.material_index = bi
    wip = [ev.pop("Cylinder"), ev.pop("Cylinder.001")]
    for i, w in enumerate(wip):
        decimate(w, 700); w.name = "Wiper" + str(i)
        xs = [v.co for v in w.data.vertices]; piv = min(xs, key=lambda c: c.y); print("wiper", i, piv, [tuple(round(a, 3) for a in b) for b in (w.bound_box[0], w.bound_box[6])])
    trim = []
    for n in ("Cube", "Cube.006", "Cube.008"):
        c = ev[n].copy(); c.data = ev[n].data.copy(); bpy.context.scene.collection.objects.link(c); trim.append(c)
    trim = join(trim, "InnerPanel"); trim.hide_render = True
    glassy = join([e for n, e in ev.items() if any(s.material == M["glass"] for s in e.material_slots)], "OuterGlass")
    body = join([e for n, e in ev.items() if n in ev and not e.name.startswith("OuterGlass") and e.name in bpy.data.objects] if False else [o for o in meshes() if o is not glassy and o is not trim and o not in out and o not in hot and o not in wip], "Body")
    # The luggage cover inside the tailgate is modelled in body paint; from the seats it must read as dark trim.
    body.data.materials.append(M["inner"]) if M["inner"].name not in [q.material.name for q in body.material_slots] else None
    dark = [q.material.name for q in body.material_slots].index(M["inner"].name); bm = bmesh.new(); bm.from_mesh(body.data); seen = set(); mirrors = set()
    for f in bm.faces:
        if f.index in seen: continue
        st = [f]; isl = []; seen.add(f.index)
        while st:
            q = st.pop(); isl.append(q)
            for e in q.edges:
                for g in e.link_faces:
                    if g.index not in seen: seen.add(g.index); st.append(g)
        ys = [v.co.y for q in isl for v in q.verts]; zs = [v.co.z for q in isl for v in q.verts]; xs = [v.co.x for q in isl for v in q.verts]
        if max(abs(x) for x in xs) > .9: mirrors.update(q.index for q in isl)
        if .95 < min(ys) < 1.1 and max(ys) < 1.65 and .6 < min(zs) and max(zs) < 1.06 and max(xs) - min(xs) > 1.4:
            print("luggage cover", len(isl))
            for q in isl:
                if q.calc_center_median().y < 1.5: q.material_index = dark
    bm.to_mesh(body.data); bm.free()
    # Paint that faces into the cabin round the windows is finished dark, like the frames of a real door; red there reads as shards.
    bm = bmesh.new(); bm.from_mesh(body.data); bm.faces.ensure_lookup_table(); tr = BVHTree.FromBMesh(bm)
    def visible(face, eye):      # the middle or any corner of the face: these triangles are large
        mid = face.calc_center_median()
        for point in [mid] + [mid.lerp(v.co, .85) for v in face.verts]:
            aim = point - eye; far = aim.length; aim.normalize(); start = eye.copy()
            if face.normal.dot(aim) >= 0: continue
            for _ in range(8):      # step over back faces, which the game does not draw
                hit = tr.ray_cast(start, aim, far - (start - eye).length - .002)
                if hit[0] is None: return True
                if bm.faces[hit[2]].normal.dot(aim) < 0: break
                start = hit[0] + aim * .001
        return False
    eyes = [Vector((x, y, z)) for x in (-.40, .40) for y, z in ((.13, 1.235), (-.05, 1.30))] + [Vector((0, .6, 1.25))]
    dark = [q.material.name for q in body.material_slots].index(M["inner"].name); n = 0
    for q in bm.faces:
        c = q.calc_center_median()
        if .50 < abs(c.x) < .80 and -.82 < c.y < 1.70 and .94 < c.z < 1.52 and q.index not in mirrors and any(visible(q, e) for e in eyes): q.material_index = dark; n += 1
    print("window frame faces darkened", n); bm.to_mesh(body.data); bm.free()
    arch = BVHTree.FromObject(body, bpy.context.evaluated_depsgraph_get()); wells = []
    for w in out:
        sd = 1 if w.location.x > 0 else -1; yc = w.location.y
        reach = []
        for i in range(1, 18):
            a = math.radians(i * 10); hit = arch.ray_cast(Vector((sd * .775, yc, WR)), Vector((0, math.cos(a), math.sin(a))), .6)
            if hit[0] is not None: reach.append(hit[3])
        R = min(.352, max(.338, sorted(reach)[len(reach) // 3] - .012)) if reach else .34
        angs = [math.radians(-6 + 192 * i / 32) for i in range(33)]      # no lower, or the liner hangs under the sill
        def skin(a, r):      # how far out the painted skin is, just past the edge of the opening
            h = arch.ray_cast(Vector((sd * 1.4, yc + r * math.cos(a), WR + r * math.sin(a))), Vector((-sd, 0, 0)), 1.4)
            return abs(h[0].x) if h[0] is not None and abs(h[0].x) > .62 else .74
        outer = [min(.778, skin(a, R + .015) - .006) for a in angs]
        v = [(sd * x, yc + R * math.cos(a), WR + R * math.sin(a)) for a, xa in zip(angs, outer) for x in (.50, xa)]
        f = [(2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2) for i in range(32)]
        hub = len(v); v.append((sd * .50, yc, WR)); f += [(hub, 2 * i, 2 * i + 2) for i in range(32)]
        # a flange behind the skin closes the slot between the liner and the edge of the opening; it only shows from outside
        lip_a = [a for a in angs if .12 < a < math.pi - .12]; fv = []
        for a in lip_a:
            x = min(skin(a, R + .015), skin(a, R + .045)) - .012
            fv += [(sd * x, yc + r * math.cos(a), WR + r * math.sin(a)) for r in (R - .004, R + .045)]
        lip = obj_from("lip", fv, [(2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2) for i in range(len(lip_a) - 1)], M["inner"])
        bm = bmesh.new(); bm.from_mesh(lip.data)
        bmesh.ops.reverse_faces(bm, faces=[q for q in bm.faces if q.normal.x * sd < 0]); bm.to_mesh(lip.data); bm.free(); wells.append(lip)
        o = obj_from("well", v, f, M["inner"])
        bm = bmesh.new(); bm.from_mesh(o.data); bm.faces.ensure_lookup_table()
        flip = [q for q in bm.faces if q.normal.dot(Vector((sd * .63, yc, WR)) - q.calc_center_median()) < 0]
        bmesh.ops.reverse_faces(bm, faces=flip); bm.to_mesh(o.data); bm.free(); wells.append(o); print("well", w.name, round(R, 3))
    body = join([body, *wells], "Body")
    for o in (body, glassy): print(o.name, tris(o), [s.material.name for s in o.material_slots])
    bpy.ops.wm.save_as_mainfile(filepath=WORK + "/alto_ext.blend")
    if "export" in args():
        export("Car", [body, glassy, *out, *hot, *wip], extra=dict(wheelbase=2.45))
        sys.exit()
    for h in hot: h.hide_render = "lamp" not in args()
    sky(1, rot=40)
    a = args()
    if "close" in a: render(WORK + "/lamp.png", (-1.05, -2.75, 1.0), (-.53, -1.68, .76), 90, 900, 600, 48); sys.exit()
    render(WORK + "/ext0.png", (-1.7, -3.9, .95), (0, -.9, .55), 34, 1000, 560, 16)
    render(WORK + "/ext1.png", (1.5, 4.1, 1.0), (0, .9, .62), 34, 1000, 560, 16)
