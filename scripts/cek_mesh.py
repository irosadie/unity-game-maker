"""Mencari lubang dan serpihan pada model sebelum masuk Unity.

/Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup --disable-autoexec -P cek_mesh.py -- MODEL.fbx FOLDER_HASIL [--dari x,y,z] [--sembunyi Nama,Nama]

Model difoto dengan warna rata tanpa cahaya, jadi yang terlihat murni bentuknya. Muka yang membelakangi kamera dibuang seperti di Unity.
Magenta terang = permukaan yang hanya punya sisi belakang: di Unity bagian itu bolong. Ungu gelap = latar biasa.
--dari = titik mata di dalam model (koordinat Blender, Z ke atas), untuk kabin dan ruangan.
"""
import bpy, sys, os, math, colorsys, array
from mathutils import Vector

a = sys.argv[sys.argv.index("--") + 1:]
def opsi(nama):
    return a[a.index(nama) + 1] if nama in a else None
src, out = os.path.abspath(a[0]), os.path.abspath(a[1]); os.makedirs(out, exist_ok=True)
if src.endswith(".blend"): bpy.ops.wm.open_mainfile(filepath=src, load_ui=False)
else:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    if src.lower().endswith(".fbx"): bpy.ops.import_scene.fbx(filepath=src, use_custom_normals=False)
    elif src.lower().endswith((".glb", ".gltf")): bpy.ops.import_scene.gltf(filepath=src)
    else: bpy.ops.wm.obj_import(filepath=src)
hide = set((opsi("--sembunyi") or "").split(","))
objs = [o for o in bpy.data.objects if o.type == 'MESH' and o.name not in hide and not o.hide_render]
for o in bpy.data.objects: o.hide_render = o not in objs
if not objs: sys.exit("Tidak ada mesh di " + src)

# Serpihan: pulau kecil yang tidak menyambung ke apa pun.
for o in objs:
    me = o.data; induk = list(range(len(me.vertices)))
    def akar(i):
        while induk[i] != i: induk[i] = induk[induk[i]]; i = induk[i]
        return i
    # Titik kembar di jahitan UV atau tepi tajam dianggap satu titik.
    titik = {}
    for v in me.vertices:
        k = tuple(round(c, 5) for c in v.co); induk[akar(v.index)] = akar(titik.setdefault(k, v.index))
    pakai = {}
    for e in me.edges: induk[akar(e.vertices[0])] = akar(e.vertices[1])
    pulau = {}
    for p in me.polygons: pulau.setdefault(akar(p.vertices[0]), []).append(p.index)
    for p in me.polygons:
        r = [titik[tuple(round(c, 5) for c in me.vertices[i].co)] for i in p.vertices]
        for i in range(len(r)):
            k = (min(r[i], r[i - 1]), max(r[i], r[i - 1])); pakai[k] = pakai.get(k, 0) + 1
    kecil = [f for f in pulau.values() if len(f) <= 2]
    print("MESH %-24s segitiga %6d  pulau %4d  pulau 1-2 muka %3d  tepi terbuka %5d" % (
        o.name[:24], sum(len(p.vertices) - 2 for p in me.polygons), len(pulau), len(kecil), sum(1 for n in pakai.values() if n == 1)))
    for f in kecil[:5]: print("   serpihan di", [round(c, 3) for c in o.matrix_world @ me.polygons[f[0]].center])

mats = sorted({s.material for o in objs for s in o.material_slots if s.material}, key=lambda m: m.name)
for i, m in enumerate(mats): m.diffuse_color = (*colorsys.hsv_to_rgb((.05 + i * .618) % 1 * .72, .35 + .3 * (i % 2), .9), 1)      # tanpa magenta
pts = [o.matrix_world @ Vector(c) for o in objs for c in o.bound_box]
lo, hi = (Vector([f(p[i] for p in pts) for i in range(3)]) for f in (min, max)); mid = (lo + hi) / 2; r = (hi - lo).length / 2
s = bpy.context.scene; s.render.engine = 'BLENDER_WORKBENCH'; sh = s.display.shading
sh.light = 'FLAT'; sh.color_type = 'MATERIAL'; sh.show_cavity = sh.show_shadows = sh.show_object_outline = False
s.display.render_aa = 'OFF'; s.render.film_transparent = True; s.view_settings.view_transform = 'Standard'
s.render.resolution_x, s.render.resolution_y, s.render.resolution_percentage = 960, 640, 100
s.render.image_settings.file_format = 'PNG'; s.render.image_settings.color_mode = 'RGBA'
cam = bpy.data.objects.new("CekKamera", bpy.data.cameras.new("CekKamera")); s.collection.objects.link(cam); s.camera = cam
cam.data.clip_start = r / 2000; cam.data.clip_end = r * 20

def foto(nama, cull):
    sh.show_backface_culling = cull; s.render.filepath = os.path.join(out, nama); bpy.ops.render.render(write_still=True)
    im = bpy.data.images.load(s.render.filepath); px = array.array('f', [0.0]) * len(im.pixels); im.pixels.foreach_get(px); size = tuple(im.size); bpy.data.images.remove(im)
    return px, size

mata = opsi("--dari"); shots = []
if mata:
    eye = Vector([float(c) for c in mata.split(",")]); cam.data.angle = math.radians(90)
    for pitch in (-35, 0, 35):
        for yaw in range(0, 360, 60):
            d = Vector((math.sin(math.radians(yaw)) * math.cos(math.radians(pitch)), -math.cos(math.radians(yaw)) * math.cos(math.radians(pitch)), math.sin(math.radians(pitch))))
            shots.append((f"dalam_{pitch + 35:02d}_{yaw:03d}", eye, d))
else:
    cam.data.angle = math.radians(35); jauh = r / math.sin(math.radians(35 * 640 / 960) / 2)
    cam.data.clip_start = (jauh - r) * .5      # terlalu dekat = kedalaman kasar, lapisan yang rapat jadi berbintik
    for pitch in (8, 40):
        for yaw in range(0, 360, 45):
            d = Vector((math.sin(math.radians(yaw)) * math.cos(math.radians(pitch)), -math.cos(math.radians(yaw)) * math.cos(math.radians(pitch)), math.sin(math.radians(pitch))))
            shots.append((f"luar_{pitch:02d}_{yaw:03d}", mid + d * jauh, -d))
total = 0
for nama, at, look in shots:
    cam.location = at; cam.rotation_euler = look.to_track_quat('-Z', 'Y').to_euler()
    penuh, _ = foto(nama + ".png", False); px, (w, h) = foto(nama + ".png", True)
    # Bolong = ada permukaan bila dua sisi digambar, kosong bila hanya sisi depan.
    bolong = 0
    for i in range(3, len(px), 4):
        if px[i] < .5:
            tembus = penuh[i] > .5; bolong += tembus
            px[i - 3], px[i - 2], px[i - 1], px[i] = (1, 0, 1, 1) if tembus else (.16, .10, .20, 1)
    im = bpy.data.images.new("hasil", w, h, alpha=True); im.pixels.foreach_set(px); im.filepath_raw = os.path.join(out, nama + ".png"); im.file_format = 'PNG'; im.save(); bpy.data.images.remove(im)
    total += bolong; print("FOTO %-16s bolong %6d piksel" % (nama, bolong))
print("JUMLAH bolong", total, "piksel di", len(shots), "foto ->", out)
