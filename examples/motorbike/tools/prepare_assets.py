"""Copies models from ArtSource into the Unity project, extracts (deduplicated) textures from the GLB files,
and writes the material list for AssetBaker. Run: python3 tools/prepare_assets.py"""
import json, struct, os, sys, subprocess, hashlib, io, shutil, colorsys
from PIL import Image
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
AS, PH = ROOT + '/ArtSource/asia-3d-assets/assets/', ROOT + '/ArtSource/polyhaven/models/'
DST = ROOT + '/Example/Assets/_Example/Art/'
A = {  # name: (path, LOD list, max texture size)
    **{f'v_{n}': (f'vehicles/{s}', l, 1024) for n, s, l in [
        ('underbone', 'underbone_motorcycle', ('_lod1', '_lod2')), ('maxi', 'maxi_scooter_sport', ('_lod1', '_lod2')),
        ('minibus', 'minibus', ('_lod1', '_lod2')), ('pickup', 'pickup_truck', ('_lod1', '_lod2')), ('mpv', 'luxury_mpv', ('_lod2',)),
        ('bus', 'city_bus', ('_lod1', '_lod2')), ('pedicab', 'pedicab', ('_lod1', '_lod2'))]},
    **{f'c_{n}': (f'characters/{s}', ('',), 1024) for n, s in [('rider', 'ojol_rider'), ('woman', 'villager_woman'), ('worker', 'civil_servant_woman'), ('man', 'civil_servant_man'), ('police', 'police_officer')]},
    **{f'b_{n}': (f'buildings/{n}', ('', '_lod1', '_lod2'), 512) for n in ['stall', 'shophouse', 'village_house', 'pavilion', 'guard_post', 'small_mosque', 'market_stall', 'closed_kiosk', 'cluster_house', 'fuel_station', 'minimarket', 'coffee_kiosk', 'paddy_hut']},
    **{f'n_{n}': (f'nature/{n}', ('_lod1', '_lod2'), 512) for n in ['banana_plant', 'bamboo_clump', 'coconut_palm', 'mango_tree', 'rain_tree', 'grass_clump', 'boulders']},
    'p_traffic_light': ('street/traffic_light', ('',), 512), 'p_bag': ('gear/delivery_bag', ('_lod1',), 512),
    'p_umbrella': ('market/market_umbrella', ('_lod1',), 512), 'p_sack': ('market/goods_sack', ('_lod1',), 512),
}
P = ['plastic_monobloc_chair_01', 'painted_wooden_bench', 'plastic_jerrycan', 'old_tyre', 'concrete_road_barrier_02', 'street_lamp_02', 'utility_box_01', 'rock_07', 'rock_09', 'shrub_04', 'tire_pump', 'plastic_crate_02']
for d in ('Models', 'Textures/Model'):
    shutil.rmtree(DST + d, ignore_errors=True); os.makedirs(DST + d)
seen, used, table = {}, set(), []


def put_tex(raw, name, size):
    h = hashlib.sha1(raw).hexdigest()
    if h in seen: return seen[h]
    im = Image.open(io.BytesIO(raw)); im.load()
    if max(im.size) > size: im = im.resize((max(4, im.width * size // max(im.size)), max(4, im.height * size // max(im.size))), Image.LANCZOS)
    alpha = im.mode in ('RGBA', 'LA', 'P') and im.convert('RGBA').getextrema()[3][0] < 250
    base, i = name, 1
    while name in used: i += 1; name = f'{base}_{i}'
    used.add(name)
    f = name + ('.png' if alpha else '.jpg')
    (im.convert('RGBA') if alpha else im.convert('RGB')).save(DST + 'Textures/Model/' + f, quality=92)
    seen[h] = f
    return f


def materials(asset, g, image, size):
    def tex(t): return image(g['textures'][t['index']]['source'], size) if t else ''
    out = []
    for m in g.get('materials', []):
        p = m.get('pbrMetallicRoughness', {}); e = m.get('extensions', {})
        em = [c * e.get('KHR_materials_emissive_strength', {}).get('emissiveStrength', 1) for c in m.get('emissiveFactor', [0, 0, 0])]
        out.append(dict(name=m['name'], color=p.get('baseColorFactor', [1, 1, 1, 1]), metallic=p.get('metallicFactor', 1), roughness=p.get('roughnessFactor', 1), emissive=em,
                        baseMap=tex(p.get('baseColorTexture')), normalMap=tex(m.get('normalTexture')), hasOrm='metallicRoughnessTexture' in p,
                        alpha=m.get('alphaMode', 'OPAQUE'), cutoff=m.get('alphaCutoff', 0.5), doubleSided=m.get('doubleSided', False)))
    table.append(dict(asset=asset, mats=out))


for name, (path, lods, size) in A.items():
    stem = path.split('/')[1]
    for i, l in enumerate(lods):
        src = f'{AS}{path}/{stem}{l}.glb'; b = open(src, 'rb').read(); n = struct.unpack('<I', b[12:16])[0]
        g = json.loads(b[20:20 + n]); bin0 = 20 + n + 8

        def image(k, size, g=g, b=b, bin0=bin0):
            im = g['images'][k]; v = g['bufferViews'][im['bufferView']]; o = bin0 + v.get('byteOffset', 0)
            return put_tex(b[o:o + v['byteLength']], f"{name[2:]}_{im.get('name', k)}".replace(' ', '_'), size)
        materials(f'{name}_L{i}', g, image, size); shutil.copy(src, f'{DST}Models/{name}_L{i}.glb')

for n in P:
    src = PH + n; g = json.load(open(f'{src}/{n}_1k.gltf'))
    materials('p_' + n, g, lambda k, s, g=g, src=src: put_tex(open(f"{src}/{g['images'][k]['uri']}", 'rb').read(), os.path.basename(g['images'][k]['uri']).rsplit('.', 1)[0], s), 512)
    # Compact GLB without images, so the importer does not duplicate the textures
    assert len(g['buffers']) == 1
    blob = open(f"{src}/{g['buffers'][0]['uri']}", 'rb').read(); blob += b'\0' * (-len(blob) % 4)
    g['buffers'] = [{'byteLength': len(blob)}]
    for k in ('images', 'textures', 'samplers'): g.pop(k, None)
    for m in g['materials']:
        for k in ('normalTexture', 'occlusionTexture', 'emissiveTexture'): m.pop(k, None)
        for k in ('baseColorTexture', 'metallicRoughnessTexture'): m.get('pbrMetallicRoughness', {}).pop(k, None)
    j = json.dumps(g).encode(); j += b' ' * (-len(j) % 4)
    open(f'{DST}Models/p_{n}.glb', 'wb').write(struct.pack('<4sII', b'glTF', 2, 28 + len(j) + len(blob)) + struct.pack('<I4s', len(j), b'JSON') + j + struct.pack('<I4s', len(blob), b'BIN\0') + blob)

# Rider jacket: the green is replaced so it does not resemble existing ride-hailing brands.
body = next(m for t in table if t['asset'] == 'c_rider_L0' for m in t['mats'] if m['name'] == 'body_main')['baseMap']
im = Image.open(DST + 'Textures/Model/' + body).convert('RGB')
for tag, hue in (('blue', .60), ('orange', .06), ('red', .985)):
    o = im.copy(); px = o.load(); c = 0
    for y in range(o.height):
        for x in range(o.width):
            r, gg, b = px[x, y]
            if gg > r * 1.12 and gg > b * 1.12:
                h, s, v = colorsys.rgb_to_hsv(r / 255, gg / 255, b / 255); c += 1
                px[x, y] = tuple(int(255 * q) for q in colorsys.hsv_to_rgb(hue, min(1, s * 1.05), v))
    o.save(DST + f'Textures/Model/jacket_{tag}.jpg', quality=93)
print('green pixels replaced', c, 'of', im.width * im.height, body)
json.dump(dict(items=table), open(DST + 'Models/materials.json', 'w'))

# Surface and sky textures
T = ROOT + '/ArtSource/polyhaven/textures/'; os.makedirs(DST + 'Textures/Surface', exist_ok=True)
for t in ('asphalt_02', 'concrete_pavement', 'aerial_grass_rock', 'forrest_ground_01', 'brown_mud_03', 'gravel_floor'):
    for k in ('diff', 'nor'): Image.open(f'{T}{t}/{t}_{k}_1k.jpg').convert('RGB').save(f'{DST}Textures/Surface/{t}_{k}.jpg', quality=92)
H = ROOT + '/ArtSource/polyhaven/hdri/'
for h in os.listdir(H): shutil.copy(H + h, DST + 'Sky/' + h)
print(len(table), 'model,', len(used), 'texture', sum(os.path.getsize(DST + 'Textures/Model/' + f) for f in os.listdir(DST + 'Textures/Model')) // 1024, 'KB')

# Player motorbike: extra detail on top of the LOD0 model (needs Blender), writes v_*_P.glb and its material entries
subprocess.run([sys.executable, ROOT + '/tools/detail_motorbike.py'], check=True)
