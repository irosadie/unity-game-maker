"""Downloads the Poly Haven scans (CC0) that buildings.py and nature.py use into .cache/polyhaven."""
import json, os, subprocess
from concurrent.futures import ThreadPoolExecutor

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), ".cache", "polyhaven")
CURL = ["curl", "-sfL", "--retry", "3", "-A", "asset-fetch/1.0"]
TEXTURES = """clean_asphalt asphalt_02 rocky_trail gravel_road forrest_ground_01 grass_path_3 brown_mud_02 clay_roof_tiles_02
roof_tiles_14 painted_plaster_wall worn_plaster_wall white_plaster_rough_01 concrete_floor_worn_001 corrugated_iron tarred_gravel""".split()
MODELS = """jacaranda_tree tree_small_02 island_tree_02 shrub_04 fern_02 pachira_aquatica_01 weed_plant_02 periwinkle_plant
anthurium_botany_01 grass_medium_01""".split()
SKY = "kloofendal_48d_partly_cloudy_puresky"


def files(name): return json.loads(subprocess.run(CURL+[f"https://api.polyhaven.com/files/{name}"], capture_output=True, check=True).stdout)


def download(job):
    url, path = job; path = os.path.join(OUT, path)
    if os.path.exists(path) and os.path.getsize(path): return
    os.makedirs(os.path.dirname(path), exist_ok=True)
    subprocess.run(CURL+[url, "-o", path], check=True)


jobs = []
for name in TEXTURES:
    f = files(name)
    for kind, short in (("Diffuse", "diff"), ("nor_gl", "nor"), ("arm", "arm")): jobs.append((f[kind]["2k"]["jpg"]["url"], f"tex/{name}_{short}.jpg"))
for name in MODELS:
    res = "2k" if name == "grass_medium_01" else "1k"; g = files(name)["gltf"][res]["gltf"]
    jobs.append((g["url"], f"mod/{name}/{name}.gltf")); jobs += [(v["url"], f"mod/{name}/{k}") for k, v in g["include"].items()]
jobs.append((files(SKY)["hdri"]["4k"]["hdr"]["url"], "sky.hdr"))
with ThreadPoolExecutor(8) as pool: list(pool.map(download, jobs))
print(f"{len(jobs)} files ready in {OUT}")
