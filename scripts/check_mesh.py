"""Finds holes and stray fragments in a model before it goes into Unity.

/Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup --disable-autoexec -P check_mesh.py -- MODEL.fbx OUTPUT_FOLDER [--from x,y,z] [--hide Name,Name]

The model is photographed in flat, unlit colors, so only its shape shows. Faces pointing away from the camera are culled, as in Unity.
Bright magenta = a surface with only a back side: a hole in Unity. Dark purple = ordinary background.
--from = eye point inside the model (Blender coordinates, Z up), for cabins and rooms.
"""
import bpy, sys, os, math, colorsys, array
from mathutils import Vector

a = sys.argv[sys.argv.index("--") + 1:]
def option(name):
    return a[a.index(name) + 1] if name in a else None
src, out = os.path.abspath(a[0]), os.path.abspath(a[1]); os.makedirs(out, exist_ok=True)
if src.endswith(".blend"): bpy.ops.wm.open_mainfile(filepath=src, load_ui=False)
else:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    if src.lower().endswith(".fbx"): bpy.ops.import_scene.fbx(filepath=src, use_custom_normals=False)
    elif src.lower().endswith((".glb", ".gltf")): bpy.ops.import_scene.gltf(filepath=src)
    else: bpy.ops.wm.obj_import(filepath=src)
hide = set((option("--hide") or "").split(","))
objs = [o for o in bpy.data.objects if o.type == 'MESH' and o.name not in hide and not o.hide_render]
for o in bpy.data.objects: o.hide_render = o not in objs
if not objs: sys.exit("No mesh in " + src)

# Fragments: small islands connected to nothing.
for o in objs:
    me = o.data; parent = list(range(len(me.vertices)))
    def root(i):
        while parent[i] != i: parent[i] = parent[parent[i]]; i = parent[i]
        return i
    # Duplicate vertices at UV seams or sharp edges count as one.
    point = {}
    for v in me.vertices:
        k = tuple(round(c, 5) for c in v.co); parent[root(v.index)] = root(point.setdefault(k, v.index))
    used = {}
    for e in me.edges: parent[root(e.vertices[0])] = root(e.vertices[1])
    islands = {}
    for p in me.polygons: islands.setdefault(root(p.vertices[0]), []).append(p.index)
    for p in me.polygons:
        r = [point[tuple(round(c, 5) for c in me.vertices[i].co)] for i in p.vertices]
        for i in range(len(r)):
            k = (min(r[i], r[i - 1]), max(r[i], r[i - 1])); used[k] = used.get(k, 0) + 1
    small = [f for f in islands.values() if len(f) <= 2]
    print("MESH %-24s triangles %6d  islands %4d  1-2 face islands %3d  open edges %5d" % (
        o.name[:24], sum(len(p.vertices) - 2 for p in me.polygons), len(islands), len(small), sum(1 for n in used.values() if n == 1)))
    for f in small[:5]: print("   fragment at", [round(c, 3) for c in o.matrix_world @ me.polygons[f[0]].center])

mats = sorted({s.material for o in objs for s in o.material_slots if s.material}, key=lambda m: m.name)
for i, m in enumerate(mats): m.diffuse_color = (*colorsys.hsv_to_rgb((.05 + i * .618) % 1 * .72, .35 + .3 * (i % 2), .9), 1)      # no magenta
pts = [o.matrix_world @ Vector(c) for o in objs for c in o.bound_box]
lo, hi = (Vector([f(p[i] for p in pts) for i in range(3)]) for f in (min, max)); mid = (lo + hi) / 2; r = (hi - lo).length / 2
s = bpy.context.scene; s.render.engine = 'BLENDER_WORKBENCH'; sh = s.display.shading
sh.light = 'FLAT'; sh.color_type = 'MATERIAL'; sh.show_cavity = sh.show_shadows = sh.show_object_outline = False
s.display.render_aa = 'OFF'; s.render.film_transparent = True; s.view_settings.view_transform = 'Standard'
s.render.resolution_x, s.render.resolution_y, s.render.resolution_percentage = 960, 640, 100
s.render.image_settings.file_format = 'PNG'; s.render.image_settings.color_mode = 'RGBA'
cam = bpy.data.objects.new("CheckCamera", bpy.data.cameras.new("CheckCamera")); s.collection.objects.link(cam); s.camera = cam
cam.data.clip_start = r / 2000; cam.data.clip_end = r * 20

def photo(name, cull):
    sh.show_backface_culling = cull; s.render.filepath = os.path.join(out, name); bpy.ops.render.render(write_still=True)
    im = bpy.data.images.load(s.render.filepath); px = array.array('f', [0.0]) * len(im.pixels); im.pixels.foreach_get(px); size = tuple(im.size); bpy.data.images.remove(im)
    return px, size

eye_arg = option("--from"); shots = []
if eye_arg:
    eye = Vector([float(c) for c in eye_arg.split(",")]); cam.data.angle = math.radians(90)
    for pitch in (-35, 0, 35):
        for yaw in range(0, 360, 60):
            d = Vector((math.sin(math.radians(yaw)) * math.cos(math.radians(pitch)), -math.cos(math.radians(yaw)) * math.cos(math.radians(pitch)), math.sin(math.radians(pitch))))
            shots.append((f"inside_{pitch + 35:02d}_{yaw:03d}", eye, d))
else:
    cam.data.angle = math.radians(35); distance = r / math.sin(math.radians(35 * 640 / 960) / 2)
    cam.data.clip_start = (distance - r) * .5      # too close = coarse depth, tightly stacked layers turn speckled
    for pitch in (8, 40):
        for yaw in range(0, 360, 45):
            d = Vector((math.sin(math.radians(yaw)) * math.cos(math.radians(pitch)), -math.cos(math.radians(yaw)) * math.cos(math.radians(pitch)), math.sin(math.radians(pitch))))
            shots.append((f"outside_{pitch:02d}_{yaw:03d}", mid + d * distance, -d))
total = 0
for name, at, look in shots:
    cam.location = at; cam.rotation_euler = look.to_track_quat('-Z', 'Y').to_euler()
    full, _ = photo(name + ".png", False); px, (w, h) = photo(name + ".png", True)
    # Hole = a surface exists when both sides are drawn, but nothing with front sides only.
    holes = 0
    for i in range(3, len(px), 4):
        if px[i] < .5:
            through = full[i] > .5; holes += through
            px[i - 3], px[i - 2], px[i - 1], px[i] = (1, 0, 1, 1) if through else (.16, .10, .20, 1)
    im = bpy.data.images.new("result", w, h, alpha=True); im.pixels.foreach_set(px); im.filepath_raw = os.path.join(out, name + ".png"); im.file_format = 'PNG'; im.save(); bpy.data.images.remove(im)
    total += holes; print("PHOTO %-16s hole %6d pixels" % (name, holes))
print("TOTAL hole", total, "pixels in", len(shots), "photos ->", out)
