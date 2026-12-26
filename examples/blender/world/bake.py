"""Bakes colour, normals, occlusion, roughness and metal of a procedural model into one texture set."""
from kit import *
import numpy as np


def _grime(m, dirt, paint):
    """Adds road dust low on the model and wear, then exposes the channels as emission."""
    nt = m.node_tree; N, L = nt.nodes, nt.links; b = N["Principled BSDF"]
    base, rough, metal = b.inputs["Base Color"].default_value[:], b.inputs["Roughness"].default_value, b.inputs["Metallic"].default_value
    geo = N.new("ShaderNodeNewGeometry"); sep = N.new("ShaderNodeSeparateXYZ"); L.new(geo.outputs["Position"], sep.inputs[0])

    def math_(op, a, c=None, clamp=False):
        n = N.new("ShaderNodeMath"); n.operation = op; n.use_clamp = clamp
        for i, v in enumerate((a, c)):
            if v is None: continue
            if isinstance(v, (int, float)): n.inputs[i].default_value = v
            else: L.new(v, n.inputs[i])
        return n.outputs[0]

    def noise(scale, detail=6):
        n = N.new("ShaderNodeTexNoise"); n.inputs["Scale"].default_value = scale; n.inputs["Detail"].default_value = detail
        L.new(geo.outputs["Position"], n.inputs["Vector"]); return n.outputs[0]

    low = math_("SUBTRACT", 1.0, math_("DIVIDE", sep.outputs[2], 1.25), True)          # 1 at the ground, 0 at 1.25 m
    blotch = math_("ADD", math_("MULTIPLY", noise(3.2), 0.9), math_("MULTIPLY", noise(28), 0.45))
    amount = math_("MULTIPLY", math_("SUBTRACT", math_("ADD", math_("MULTIPLY", low, 1.15), math_("MULTIPLY", blotch, 0.75)), 0.72), dirt, True)
    amount = math_("MINIMUM", math_("ADD", amount, math_("MULTIPLY", noise(1.4), 0.05*dirt)), 0.85)
    mix = N.new("ShaderNodeMix"); mix.data_type = "RGBA"; L.new(amount, mix.inputs[0])
    mix.inputs[6].default_value = base; mix.inputs[7].default_value = (0.24, 0.175, 0.115, 1)
    color = mix.outputs[2]
    r = math_("ADD", math_("MULTIPLY", amount, 0.55), math_("ADD", rough, math_("MULTIPLY", math_("SUBTRACT", noise(9), 0.5), 0.10)), True)
    mt = math_("MULTIPLY", metal, math_("SUBTRACT", 1.0, amount))
    mask = math_("SUBTRACT", 1.0 if paint else 0.0, amount if paint else 0.0, True)
    comb = N.new("ShaderNodeCombineXYZ"); L.new(mask, comb.inputs[0]); L.new(r, comb.inputs[1]); L.new(mt, comb.inputs[2])
    bev = N.new("ShaderNodeBevel"); bev.samples = 8; bev.inputs["Radius"].default_value = 0.006; L.new(bev.outputs[0], b.inputs["Normal"])
    em = N.new("ShaderNodeEmission"); return dict(m=m, color=color, data=comb.outputs[0], em=em, bsdf=b, out=next(n for n in N if n.type == "OUTPUT_MATERIAL"))


def bake(o, folder, size, dirt=1.0, skip=("glass", "lens"), paint=("paint",), ao_distance=0.5, samples=48):
    """Writes <name>_Base (alpha: paint mask), <name>_Normal and <name>_Mask (metal, occlusion, paint, smoothness)."""
    s = bpy.context.scene; cycles(8); s.cycles.use_denoising = False
    bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active = o
    bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=0.0025, area_weight=0.3); bpy.ops.object.mode_set(mode="OBJECT")
    info = [_grime(sl.material, dirt, sl.material.name in paint) for sl in o.material_slots]
    imgs = {}
    for name in ("color", "data", "normal", "ao"):
        im = bpy.data.images.new(o.name+name, size, size, float_buffer=True, is_data=name != "color"); im.generated_color = (0.5, 0.5, 1, 1) if name == "normal" else (0, 0, 0, 1)
        imgs[name] = im
        for i in info:
            nt = i["m"].node_tree; t = nt.nodes.get("bake") or nt.nodes.new("ShaderNodeTexImage"); t.name = "bake"; t.image = im; nt.nodes.active = t; t.select = True
            src = i["em"].outputs[0] if name in ("color", "data") else i["bsdf"].outputs[0]
            if name in ("color", "data"): nt.links.new(i[name], i["em"].inputs[0])
            nt.links.new(src, i["out"].inputs["Surface"])
        w = s.world or bpy.data.worlds.new("w"); s.world = w; w.light_settings.distance = ao_distance
        s.cycles.samples = samples if name == "ao" else 8
        bpy.ops.object.bake(type={"color": "EMIT", "data": "EMIT", "normal": "NORMAL", "ao": "AO"}[name], margin=8, use_clear=True)
    px = {k: np.array(v.pixels[:], dtype=np.float32).reshape(-1, 4) for k, v in imgs.items()}
    srgb = lambda c: np.where(c <= 0.0031308, c*12.92, 1.055*np.clip(c, 1e-6, None)**(1/2.4)-0.055)
    ao = np.clip(px["ao"][:, 0], 0, 1)
    base = np.concatenate([srgb(np.clip(px["color"][:, :3], 0, 1)), np.clip(px["data"][:, :1], 0, 1)], 1)
    mask = np.stack([px["data"][:, 2], ao, px["data"][:, 0], 1-px["data"][:, 1]], 1)
    os.makedirs(folder, exist_ok=True)
    for suffix, a in (("Base", base), ("Normal", px["normal"]), ("Mask", mask)):
        im = bpy.data.images.new("out", size, size, alpha=True, is_data=True); im.alpha_mode = "CHANNEL_PACKED"
        im.pixels.foreach_set(np.clip(a, 0, 1).astype(np.float32).ravel()); im.filepath_raw = f"{folder}/{o.name}_{suffix}.png"; im.file_format = "PNG"; im.save()
    # One opaque material plus glass.
    body, gl = material(o.name+"_Body"), material("VehicleGlass"); names = [sl.material.name for sl in o.material_slots]
    idx = [1 if names[p.material_index] in skip else 0 for p in o.data.polygons]
    o.data.materials.clear(); o.data.materials.append(body)
    if any(idx): o.data.materials.append(gl)
    o.data.polygons.foreach_set("material_index", idx); o.data.update()
    return o


def decimated(o, ratio, name):
    c = copy(o, name); m = c.modifiers.new("d", "DECIMATE"); m.ratio = ratio; apply(c); c.name = name; print(name, tris(c)); return c
