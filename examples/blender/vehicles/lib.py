"""Shared helpers for the Example Blender -> Unity pipeline.
Car/props face Blender -Y, which becomes Unity +Z.  Blender -X is the car's right side."""
import bpy, bmesh, json, math, os, sys
from mathutils import Vector, Matrix, Euler
ROOT = os.environ.get("PROJECT", os.getcwd())   # Unity project folder
OUT = ROOT + "/Assets/Driving/Art"
SRC = ROOT + "/Art/BlenderKit"
PH = ROOT + "/Art/PolyHaven"
WORK = ROOT + "/Art/work"
os.makedirs(WORK, exist_ok=True)

def args():
    return sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []

def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)

def open_blend(key):
    bpy.ops.wm.open_mainfile(filepath=f"{SRC}/{key}.blend", load_ui=False)

def meshes(): return [o for o in bpy.data.objects if o.type == 'MESH']

def evaluated(o, skip=()):
    """World-space copy of an object with its modifiers applied."""
    state = {}
    for m in o.modifiers:
        state[m.name] = m.show_viewport
        m.show_viewport = m.show_render and m.type not in skip and m.name not in skip
    dg = bpy.context.evaluated_depsgraph_get(); dg.update()
    me = bpy.data.meshes.new_from_object(o.evaluated_get(dg), preserve_all_data_layers=True, depsgraph=dg)
    for m in o.modifiers: m.show_viewport = state[m.name]
    flip = o.matrix_world.determinant() < 0
    me.transform(o.matrix_world)
    if flip: me.flip_normals()
    n = bpy.data.objects.new(o.name + "_ev", me)
    bpy.context.scene.collection.objects.link(n)
    return n

def tris(o): return sum(len(p.vertices) - 2 for p in o.data.polygons)

def decimate(o, target, uv=False):
    t = tris(o)
    if t <= target: return o
    m = o.modifiers.new("dec", 'DECIMATE'); m.ratio = target / t; m.use_collapse_triangulate = True
    apply(o); return o

def apply(o):
    dg = bpy.context.evaluated_depsgraph_get(); dg.update()
    me = bpy.data.meshes.new_from_object(o.evaluated_get(dg), preserve_all_data_layers=True, depsgraph=dg)
    o.modifiers.clear(); o.data = me

def join(objs, name):
    objs = [o for o in objs if o and len(o.data.polygons)]
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    if len(objs) > 1: bpy.ops.object.join()
    o = bpy.context.view_layer.objects.active; o.name = o.data.name = name
    return o

def only(objs):
    keep = set(objs)
    for o in list(bpy.data.objects):
        if o not in keep: bpy.data.objects.remove(o, do_unlink=True)

def smooth(o, angle=35):
    for p in o.data.polygons: p.use_smooth = True
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o
    bpy.ops.object.shade_smooth_by_angle(angle=math.radians(angle))
    apply(o)

def mat(name, color=(.5, .5, .5), metallic=0, rough=.5, **kw):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    b = next((n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None)
    if not b:
        m.node_tree.nodes.clear()
        b = m.node_tree.nodes.new("ShaderNodeBsdfPrincipled"); o = m.node_tree.nodes.new("ShaderNodeOutputMaterial")
        m.node_tree.links.new(b.outputs[0], o.inputs[0])
    b.inputs['Base Color'].default_value = (*color, 1); b.inputs['Metallic'].default_value = metallic
    b.inputs['Roughness'].default_value = rough
    if 'emit' in kw:
        b.inputs['Emission Color'].default_value = (*kw['emit'], 1); b.inputs['Emission Strength'].default_value = kw.get('power', 1)
    if 'trans' in kw: b.inputs['Transmission Weight'].default_value = kw['trans']
    if 'coat' in kw: b.inputs['Coat Weight'].default_value = kw['coat']
    if kw.get('mode') == 'glass': b.inputs['Transmission Weight'].default_value = 1; b.inputs['IOR'].default_value = 1.08
    m['rk'] = json.dumps(dict(color=list(color), metallic=metallic, smooth=1 - rough, **{k: v for k, v in kw.items() if k in ('emit', 'mode', 'alpha', 'map', 'normal', 'double', 'emitMap')}))
    m.diffuse_color = (*color, 1)
    return m

def bump(m, path, scale, strength=.3, coord='Object'):
    """Procedural surface grain that survives baking."""
    nt = m.node_tree; b = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')
    tc = nt.nodes.new("ShaderNodeTexCoord"); mp = nt.nodes.new("ShaderNodeMapping"); mp.inputs['Scale'].default_value = (scale,) * 3
    im = nt.nodes.new("ShaderNodeTexImage"); im.image = bpy.data.images.load(path, check_existing=True); im.projection = 'BOX'; im.projection_blend = .2
    bp = nt.nodes.new("ShaderNodeBump"); bp.inputs['Strength'].default_value = strength; bp.inputs['Distance'].default_value = .002
    nt.links.new(tc.outputs[coord], mp.inputs[0]); nt.links.new(mp.outputs[0], im.inputs[0]); nt.links.new(im.outputs[0], bp.inputs['Height']); nt.links.new(bp.outputs[0], b.inputs['Normal'])
    return im, mp

def obj_from(name, verts, faces, material=None):
    me = bpy.data.meshes.new(name); me.from_pydata(verts, [], faces); me.validate(); me.update()
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o)
    if material: me.materials.append(material)
    return o

def finish_bm(name, bm, material):
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o)
    if material: me.materials.append(material)
    return o

def place(o, loc=(0, 0, 0), rot=(0, 0, 0)):
    o.data.transform(Matrix.Translation(loc) @ Euler([math.radians(r) for r in rot]).to_matrix().to_4x4()); return o

def box(name, size, loc, material, bevel=.004, seg=2, rot=(0, 0, 0)):
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1)
    bmesh.ops.scale(bm, vec=size, verts=bm.verts)
    if bevel: bmesh.ops.bevel(bm, geom=bm.edges[:], offset=min(bevel, min(size) * .49), segments=seg, profile=.5, affect='EDGES', clamp_overlap=True)
    return place(finish_bm(name, bm, material), loc, rot)

def cyl(name, r, h, loc, material, rot=(0, 0, 0), seg=24, bevel=.0, r2=None):
    bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=r, radius2=r if r2 is None else r2, depth=h)
    if bevel:
        e = [e for e in bm.edges if e.is_boundary or abs(e.calc_face_angle(0)) > 1]
        bmesh.ops.bevel(bm, geom=e, offset=bevel, segments=2, profile=.5, affect='EDGES')
    return place(finish_bm(name, bm, material), loc, rot)

def ball(name, r, loc, material, scale=(1, 1, 1), seg=20):
    bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=seg // 2, radius=r); bmesh.ops.scale(bm, vec=scale, verts=bm.verts)
    return place(finish_bm(name, bm, material), loc)

def tube(name, pts, r, material, seg=10, closed=False, oval=1):
    """Swept tube through points; r may be a list."""
    pts = [Vector(p) for p in pts]; n = len(pts); rs = r if hasattr(r, '__len__') else [r] * n
    v = []; f = []; up = None
    for i, p in enumerate(pts):
        a = pts[(i - 1) % n] if closed or i > 0 else p; b = pts[(i + 1) % n] if closed or i < n - 1 else p
        t = (b - a).normalized()
        if up is None: up = Vector((0, 0, 1)) if abs(t.z) < .9 else Vector((1, 0, 0))
        s = t.cross(up).normalized(); up = s.cross(t).normalized()
        for k in range(seg):
            w = 2 * math.pi * k / seg; v.append(p + s * math.cos(w) * rs[i] + up * math.sin(w) * rs[i] * oval)
    for i in range(n if closed else n - 1):
        for k in range(seg):
            j = (i + 1) % n; f.append((i * seg + k, i * seg + (k + 1) % seg, j * seg + (k + 1) % seg, j * seg + k))
    if not closed: f += [tuple(range(seg))[::-1], tuple((n - 1) * seg + k for k in range(seg))]
    o = obj_from(name, v, f, material); fix_normals(o); return o

def fix_normals(o):
    bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(o.data); bm.free()

def prism(name, outline, depth, material, bevel=.002, seg=2):
    """Extrudes an XZ outline along Y, centred on y=0."""
    bm = bmesh.new(); vs = [bm.verts.new((x, -depth / 2, z)) for x, z in outline]; f = bm.faces.new(vs)
    r = bmesh.ops.extrude_face_region(bm, geom=[f]); bmesh.ops.translate(bm, vec=(0, depth, 0), verts=[g for g in r['geom'] if isinstance(g, bmesh.types.BMVert)])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if bevel:
        e = [e for e in bm.edges if e.calc_face_angle(0) > .6]
        bmesh.ops.bevel(bm, geom=e, offset=bevel, segments=seg, profile=.5, affect='EDGES', clamp_overlap=True)
    return finish_bm(name, bm, material)

def rounded(w, h, r, n=6, cx=0, cz=0):
    p = []
    for sx, sz, a in ((1, 1, 0), (-1, 1, 90), (-1, -1, 180), (1, -1, 270)):
        for i in range(n + 1):
            t = math.radians(a + 90 * i / n); p.append((cx + sx * (w / 2 - r) + r * math.cos(t), cz + sz * (h / 2 - r) + r * math.sin(t)))
    return p

def gpu(samples=64):
    s = bpy.context.scene; s.render.engine = 'CYCLES'; s.cycles.samples = samples; s.cycles.use_denoising = True
    p = bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type = 'METAL'; p.get_devices()
    for d in p.devices: d.use = True
    s.cycles.device = 'GPU'; return s

def sky(strength=1, color=None, rot=0):
    s = bpy.context.scene; w = bpy.data.worlds.new("Sky"); s.world = w; w.use_nodes = True
    nt = w.node_tree; nt.nodes.clear(); b = nt.nodes.new("ShaderNodeBackground"); o = nt.nodes.new("ShaderNodeOutputWorld"); nt.links.new(b.outputs[0], o.inputs[0])
    b.inputs[1].default_value = strength
    if color: b.inputs[0].default_value = (*color, 1)
    else:
        e = nt.nodes.new("ShaderNodeTexEnvironment"); e.image = bpy.data.images.load(PH + "/hdri/kloofendal_48d_partly_cloudy_puresky_2k.hdr", check_existing=True)
        tc = nt.nodes.new("ShaderNodeTexCoord"); mp = nt.nodes.new("ShaderNodeMapping"); mp.inputs['Rotation'].default_value[2] = math.radians(rot)
        nt.links.new(tc.outputs['Generated'], mp.inputs[0]); nt.links.new(mp.outputs[0], e.inputs[0]); nt.links.new(e.outputs[0], b.inputs[0])

def render(path, eye, target, fov, w=960, h=600, samples=32, film=False, ortho=None):
    s = gpu(samples); s.render.film_transparent = film; s.view_settings.view_transform = 'AgX'
    s.render.resolution_x, s.render.resolution_y, s.render.resolution_percentage = w, h, 100
    s.render.image_settings.file_format = 'PNG'; s.render.image_settings.color_mode = 'RGBA' if film else 'RGB'
    c = bpy.data.objects.get("RCam") or bpy.data.objects.new("RCam", bpy.data.cameras.new("RCam"))
    if c.name not in s.collection.objects: s.collection.objects.link(c)
    s.camera = c; c.data.clip_start = .01; c.location = eye
    c.rotation_euler = (Vector(target) - Vector(eye)).to_track_quat('-Z', 'Y').to_euler()
    if ortho: c.data.type = 'ORTHO'; c.data.ortho_scale = ortho
    else: c.data.type = 'PERSP'; c.data.angle = math.radians(fov)
    s.render.filepath = path; bpy.ops.render.render(write_still=True)

def unwrap(o, margin=.004, angle=60, name="RK"):
    for u in list(o.data.uv_layers):
        if u.name == name: o.data.uv_layers.remove(u)
    u = o.data.uv_layers.new(name=name); o.data.uv_layers.active = u
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(angle), island_margin=margin, area_weight=0, correct_aspect=True, scale_to_bounds=False)
    bpy.ops.object.mode_set(mode='OBJECT')

def drop_uv(o, keep="RK"):
    for u in [u.name for u in o.data.uv_layers if u.name != keep]: o.data.uv_layers.remove(o.data.uv_layers[u])

def bake(o, path, kind, size=1024, samples=32, margin=6, srgb=True, quality=88):
    s = gpu(samples); img = bpy.data.images.new("bake", size, size, alpha=False, float_buffer=False)
    img.colorspace_settings.name = 'sRGB' if srgb else 'Non-Color'
    tmp = []
    for m in {sl.material for sl in o.material_slots if sl.material}:
        n = m.node_tree.nodes.new("ShaderNodeTexImage"); n.image = img; m.node_tree.nodes.active = n; tmp.append((m, n))
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o
    s.render.bake.margin = margin; s.cycles.use_denoising = kind == 'COMBINED'
    kw = {}
    if kind == 'COMBINED': kw['pass_filter'] = {'EMIT', 'DIRECT', 'INDIRECT', 'COLOR', 'DIFFUSE', 'GLOSSY'}
    bpy.ops.object.bake(type=kind, margin=margin, **kw)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    img.filepath_raw = path; img.file_format = 'PNG' if path.endswith('png') else 'JPEG'
    bpy.context.scene.render.image_settings.quality = quality
    img.save()
    for m, n in tmp: m.node_tree.nodes.remove(n)
    return img

def source(m, socket):
    """(from_socket, constant) that feeds a Principled input, also through group nodes with same-named inputs."""
    nt = m.node_tree
    if not nt: return None, None
    b = [n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED']
    if b:
        i = b[0].inputs[socket]
        return (i.links[0].from_socket, None) if i.is_linked else (None, i.default_value)
    for n in nt.nodes:
        for i in n.inputs:
            if socket == 'Base Color' and i.name in ('Color', 'Base Color', 'Base', 'Diffuse Color') and i.type == 'RGBA':
                return (i.links[0].from_socket, None) if i.is_linked else (None, i.default_value)
    return None, None

def emit_bake(o, path, socket, default, size=1024, override=None, srgb=True):
    """Bakes a material input (any node network) by routing it through an emission shader."""
    undo = []
    for m in {sl.material for sl in o.material_slots if sl.material}:
        nt = m.node_tree; out = next((n for n in nt.nodes if n.type == 'OUTPUT_MATERIAL' and n.is_active_output), None) or next(n for n in nt.nodes if n.type == 'OUTPUT_MATERIAL')
        old = out.inputs['Surface'].links[0].from_socket if out.inputs['Surface'].is_linked else None
        e = nt.nodes.new("ShaderNodeEmission"); ov = (override or {}).get(m.name)
        fs, c = source(m, socket) if ov is None else (None, ov)
        if fs: nt.links.new(fs, e.inputs[0])
        else:
            c = default if c is None else c
            e.inputs[0].default_value = (*c[:3], 1) if hasattr(c, '__len__') else (c, c, c, 1)
        nt.links.new(e.outputs[0], out.inputs['Surface']); undo.append((nt, out, old, e))
    r = bake(o, path, 'EMIT', size, 1, srgb=srgb)
    for nt, out, old, e in undo:
        if old: nt.links.new(old, out.inputs['Surface'])
        nt.nodes.remove(e)
    return r

def export(name, objs, folder="Models", extra=None):
    d = f"{OUT}/{folder}"; os.makedirs(d, exist_ok=True)
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.fbx(filepath=f"{d}/{name}.fbx", use_selection=True, object_types={'MESH', 'EMPTY'}, axis_forward='-Z', axis_up='Y',
        bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', use_mesh_modifiers=True, add_leaf_bones=False, path_mode='STRIP', use_triangles=True)
    ms = {}
    for o in objs:
        if o.type != 'MESH': continue
        for s in o.material_slots:
            if s.material and s.material.get('rk'): ms[s.material.name] = json.loads(s.material['rk'])
            elif s.material: print("!! material without a spec", name, s.material.name)
    json.dump(dict(materials=ms, **(extra or {})), open(f"{d}/{name}.json", "w"), indent=1)
    print("EXPORT", name, sum(tris(o) for o in objs if o.type == 'MESH'), "tris", len(ms), "mats", len(objs), "objs")
