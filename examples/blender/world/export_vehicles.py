import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from vehicles import *; from bake import bake, decimated
ART = os.path.join(HERE, "../Assets/_Project/Art/Vehicles")


def window(o):
    """The glass of the driver's door as a separate object, so that it can be wound down."""
    pane = copy(o, o.name+"_Window"); pane.data.name = pane.name
    for part, keep in ((o, False), (pane, True)):
        bm = bmesh.new(); bm.from_mesh(part.data)
        inside = lambda f: f.material_index == 1 and (c := f.calc_center_median()).x > 0.66 and 0.40 < c.y < 1.63 and 1.05 < c.z < 1.80 and abs(f.normal.y) < 0.9
        bmesh.ops.delete(bm, geom=[f for f in bm.faces if inside(f) != keep], context="FACES"); bm.to_mesh(part.data); bm.free()
    print("WINDOW", tris(pane)); return pane


for which in sys.argv[sys.argv.index("--")+1:]:
    reset(); m = mats()
    if which == "Pickup": o = pickup(m); size, dirt = 2048, 0.75
    elif which == "BoxTruck": o = box_truck(m); size, dirt = 2048, 0.55
    elif which == "Van": o = van(m); size, dirt = 1024, 0.9
    elif which == "Wheel": o = wheel(m); size, dirt = 1024, 0.55
    else: o = parcel(m); size, dirt = 512, 0.0
    o.name = which; o.data.name = which
    bake(o, ART, size, dirt, ao_distance=0.08 if which == "Parcel" else 0.5)
    lods = [o]
    if which in ("Pickup", "BoxTruck"): lods.append(window(o))
    if which in ("Pickup", "BoxTruck", "Van"): lods += [decimated(o, 0.22, which+"_LOD1"), decimated(o, 0.06, which+"_LOD2")]
    if which == "Wheel": lods += [decimated(o, 0.12, "Wheel_LOD1")]
    export(f"{ART}/{which}.fbx", lods); print("OK", which, tris(o))
