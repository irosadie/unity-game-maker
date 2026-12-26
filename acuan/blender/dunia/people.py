"""Dresses the two people of the game: a traffic police officer and the driver of the delivery truck.

Bodies, faces and motion capture come from Microsoft Rocketbox (MIT licence, see
Assets/_Project/Art/Characters/LICENSE-Rocketbox.txt). This script recolours their clothes, paints the
safety vest and copies what the game needs into Assets/_Project/Art/Characters.

1. python3 people.py fetch                downloads the sources into .cache/rocketbox
2. Blender -b -P people.py                works out where every texel of the clothes sits on the body
3. python3 people.py                      writes the textures and copies the models and motions
"""
import os, shutil, subprocess, sys

HERE = os.path.dirname(os.path.abspath(__file__))
CACHE = os.path.join(HERE, ".cache", "rocketbox")
OUT = os.environ.get("PEOPLE_OUT", os.path.join(HERE, "../Assets/_Project/Art/Characters"))
FONT = os.path.join(HERE, "../Assets/_Project/UI/Fonts/Barlow-Bold.ttf")
SOURCE = "https://raw.githubusercontent.com/microsoft/Microsoft-Rocketbox/master/"
BODIES = {"Officer": ("Professions/Police_Male_05", "m169"), "Driver": ("Adults/Male_Adult_10", "m024"),
          "DriverSari": ("Adults/Female_Adult_05", "f005")}
MOTIONS = dict(Walk="m_walk_neutral_01", Idle="m_idle_neutral_01", Write="m_documents_note",
               StandUp="m_sit_stand_up_chair_left", Sit="m_sit_chair_breathe_01")
SIZE = 2048


def fetch():
    jobs = [("LICENSE", "LICENSE")]
    for folder, code in BODIES.values():
        name = folder.split("/")[1]
        jobs.append((f"Assets/Avatars/{folder}/Export/{name}.fbx", f"{name}.fbx"))
        for part in ("body", "head"):
            jobs += [(f"Assets/Avatars/{folder}/Textures/{code}_{part}_{kind}.tga", f"tex/{code}_{part}_{kind}.tga") for kind in ("color", "normal", "specular")]
    for folder, code in (BODIES["Driver"], BODIES["DriverSari"]):  # Their hair.
        jobs.append((f"Assets/Avatars/{folder}/Textures/{code}_opacity_color.tga", f"tex/{code}_opacity_color.tga"))
    jobs += [(f"Assets/Animations/all_animations_max_motextr_static/{m}.max.fbx", f"anim/{m}.fbx") for m in MOTIONS.values()]
    for url, path in jobs:
        path = os.path.join(CACHE, path)
        if os.path.exists(path): continue
        os.makedirs(os.path.dirname(path), exist_ok=True)
        subprocess.run(["curl", "-sfL", "--retry", "3", SOURCE+url, "-o", path], check=True)


def map_positions():
    """For every texel of the body texture: the point of the standing body it covers."""
    import bpy, numpy as np
    for who, (folder, _) in BODIES.items():
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.import_scene.fbx(filepath=f"{CACHE}/{folder.split('/')[1]}.fbx")
        o = next(o for o in bpy.context.scene.objects if o.type == "MESH"); me = o.data; me.calc_loop_triangles()
        points = np.array([o.matrix_world @ v.co for v in me.vertices]); uv = np.array([l.uv[:] for l in me.uv_layers[0].data])
        image = np.full((SIZE, SIZE, 3), np.nan)
        for t in me.loop_triangles:
            if me.polygons[t.polygon_index].material_index: continue
            a = uv[list(t.loops)]*SIZE; a[:, 1] = SIZE-a[:, 1]; p = points[list(t.vertices)]
            lo = np.maximum(np.floor(a.min(0)).astype(int)-1, 0); hi = np.minimum(np.ceil(a.max(0)).astype(int)+1, SIZE)
            d = (a[1, 1]-a[2, 1])*(a[0, 0]-a[2, 0])+(a[2, 0]-a[1, 0])*(a[0, 1]-a[2, 1])
            if (hi <= lo).any() or abs(d) < 1e-9: continue
            x, y = np.meshgrid(np.arange(lo[0], hi[0])+.5, np.arange(lo[1], hi[1])+.5)
            w0 = ((a[1, 1]-a[2, 1])*(x-a[2, 0])+(a[2, 0]-a[1, 0])*(y-a[2, 1]))/d
            w1 = ((a[2, 1]-a[0, 1])*(x-a[2, 0])+(a[0, 0]-a[2, 0])*(y-a[2, 1]))/d
            inside = (w0 > -.06) & (w1 > -.06) & (1-w0-w1 > -.06)
            image[lo[1]:hi[1], lo[0]:hi[0]][inside] = (w0[..., None]*p[0]+w1[..., None]*p[1]+(1-w0-w1)[..., None]*p[2])[inside]
        np.save(f"{CACHE}/{who}_pos.npy", image)
        print("OK", who)


def dress():
    import numpy as np
    from PIL import Image, ImageDraw, ImageFilter, ImageFont
    os.makedirs(OUT, exist_ok=True)

    def load(code, part, kind): return np.asarray(Image.open(f"{CACHE}/tex/{code}_{part}_{kind}.tga").convert("RGB")).astype(np.float32)/255

    def save(name, a, size=2048):
        im = Image.fromarray((np.clip(a, 0, 1)*255+.5).astype(np.uint8))
        (im.resize((size, size), Image.LANCZOS) if im.size[0] != size else im).save(f"{OUT}/{name}.png")

    def soft(mask, r=1.5): return np.asarray(Image.fromarray((mask*255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(r))).astype(np.float32)[..., None]/255

    def lum(a): return a @ np.array([.3, .59, .11], np.float32)

    def cloth(a): return (a.max(-1)-a.min(-1)) < 0.16   # Grey, white or black: fabric. Skin has colour.

    def mix(a, b, m): return a*(1-m)+b*m

    def mask_of(spec, smooth): return np.dstack([np.zeros(spec.shape[:2]), np.ones(spec.shape[:2]), np.zeros(spec.shape[:2]), np.clip(lum(spec)*smooth, 0, .8)])

    tan = np.array([0.86, 0.73, 0.62], np.float32)
    y, x = np.mgrid[0:2048, 0:2048]/2048

    # ---- The officer: brown shirt, dark brown trousers, white cap.
    body = load("m169", "body", "color"); grey = lum(body)[..., None]
    trousers = ((x < .30) | (x > .70)) & (y < .44)
    shoes = (y > .69) & (x > .235) & (x < .765) & ~((x > .32) & (x < .68) & (y < .87))
    shirt = cloth(body) & ~trousers & ~shoes & (grey[..., 0] > .10)
    out = mix(body*tan, np.clip(grey*1.02, 0, 1)**1.15*np.array([.66, .53, .38]), soft(shirt))
    out = mix(out, np.clip(grey*2.1, 0, 1)*np.array([.52, .39, .28])+.012, soft(trousers))
    save("Officer_Body_Base", mix(out, body, soft(shoes)))
    save("Officer_Body_Normal", load("m169", "body", "normal"))
    save("Officer_Body_Mask", mask_of(load("m169", "body", "specular"), .8), 1024)

    head = load("m169", "head", "color")
    colour = (head.max(-1)-head.min(-1)) > .05                       # Cap, badge, teeth and eyes sit below the neck.
    skin = colour & ((y < .53) | ((np.abs(x-.5) < .33) & (y < .62)) | ((np.abs(x-.5) < .14) & (y < .645)))
    out = mix(head, head*tan*1.02, soft(skin, 3))
    im = Image.fromarray((np.clip(out, 0, 1)*255).astype(np.uint8)); d = ImageDraw.Draw(im)
    cx, cy = int(.172*2048), int(.674*2048)                          # The cap badge: a plain gold shield with a star.
    d.rectangle((cx-92, cy-125, cx+92, cy+118), fill=(16, 17, 19))
    d.polygon([(cx-66, cy-84), (cx, cy-104), (cx+66, cy-84), (cx+60, cy+30), (cx, cy+98), (cx-60, cy+30)], fill=(196, 150, 52))
    d.polygon([(cx-52, cy-72), (cx, cy-88), (cx+52, cy-72), (cx+47, cy+24), (cx, cy+78), (cx-47, cy+24)], fill=(92, 58, 18))
    d.polygon([(cx+(44 if k % 2 == 0 else 18)*np.sin(np.pi*k/5), cy-12-(44 if k % 2 == 0 else 18)*np.cos(np.pi*k/5)) for k in range(10)], fill=(232, 190, 88))
    save("Officer_Head_Base", np.asarray(im).astype(np.float32)/255)
    normal = load("m169", "head", "normal"); normal[(np.abs(x-.172) < .05) & (np.abs(y-.674) < .064)] = (.5, .5, 1)
    save("Officer_Head_Normal", normal)
    save("Officer_Head_Mask", mask_of(load("m169", "head", "specular"), .75), 1024)

    # ---- His vest, painted on where the cloth sits on the body. He faces -Y; his right hand is at -X.
    p = np.nan_to_num(np.load(f"{CACHE}/Officer_pos.npy"), nan=-9); px, py, pz = p[..., 0], p[..., 1], p[..., 2]
    v, u = np.mgrid[0:SIZE, 0:SIZE]/SIZE
    torso = (u > .33) & (u < .67) & (v > .09) & (v < .735) & (pz > 0)
    hole = np.interp(pz, [1.02, 1.20, 1.30, 1.40, 1.55], [.40, .40, .165, .150, .150])       # Half width between the armholes.
    front, back = v > .44, v <= .44
    neck = np.where(front, np.interp(np.abs(px), [0, .028, .075, .11], [1.30, 1.38, 1.50, 1.60]), np.interp(np.abs(px), [0, .07, .10], [1.485, 1.50, 1.60]))
    vest = torso & (pz > 1.045) & (np.abs(px) < hole) & (pz < neck)
    colour = np.zeros((SIZE, SIZE, 3), np.float32); colour[:] = (.70, .86, .08)
    shine = np.full((SIZE, SIZE), .22, np.float32)
    rim = vest & ((np.abs(px) > hole-.010) & (pz > 1.27) | (pz > neck-.012) | (pz < 1.058))
    colour[rim] = (.10, .12, .10)
    tape = np.zeros((SIZE, SIZE), bool)
    for low in (1.095, 1.185): tape |= (pz > low) & (pz < low+.042)
    tape |= (np.abs(np.abs(px)-.105) < .019) & (pz > 1.227)
    colour[tape & ~rim] = (.80, .82, .84); shine[tape] = .62
    colour[front & (np.abs(px) < .0045)] = (.12, .12, .12)
    word = ImageFont.truetype(FONT, 400)

    def letters(text, middle, height, side):
        """A word on the back or the front, the right way round for whoever stands there."""
        box = word.getbbox(text); w, h = box[2]-box[0], box[3]-box[1]
        stamp = Image.new("L", (w, h)); ImageDraw.Draw(stamp).text((-box[0], -box[1]), text, font=word, fill=255)
        stamp = np.asarray(stamp).astype(np.float32)/255; width = height*w/h; across, up = middle
        a = (px-across)/width+.5 if side is front else (across-px)/width+.5; b = (up-pz)/height+.5
        within = (a > 0) & (a < 1) & (b > 0) & (b < 1) & side & torso
        a, b = np.clip(a, 0, 1), np.clip(b, 0, 1)
        return np.where(within, stamp[(b*(h-1)).astype(int), (a*(w-1)).astype(int)], 0)[..., None]
    ink = np.array([.02, .03, .03])
    colour = mix(colour, ink, letters("POLISI", (0, 1.335), .041, back))
    folds = Image.fromarray((lum(load("m169", "body", "color"))*255).astype(np.uint8)).resize((SIZE, SIZE), Image.LANCZOS)
    colour *= np.clip(.55+.5*np.asarray(folds).astype(np.float32)/255, .6, 1.05)[..., None]
    alpha = np.asarray(Image.fromarray((vest*255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(.8))).astype(np.float32)/255
    save("Officer_Vest_Base", np.dstack([colour, alpha]), 1024)
    save("Officer_Vest_Mask", np.dstack([np.zeros_like(shine), np.ones_like(shine), np.zeros_like(shine), shine]), 512)

    # ---- The driver: his track suit in the blue of the kitchen.
    body = load("m024", "body", "color"); r, g, b = body[..., 0], body[..., 1], body[..., 2]
    red = (r > g*1.9) & (np.abs(g-b) < .10) & (y < .93)
    blue = np.clip(r*1.5+.10, 0, 1)[..., None]*np.array([.24, .42, .78])
    save("Driver_Body_Base", mix(body*np.where(cloth(body)[..., None], 1, np.array([.98, .90, .82])), blue, soft(red)))
    save("Driver_Body_Normal", load("m024", "body", "normal"), 1024)
    save("Driver_Body_Mask", mask_of(load("m024", "body", "specular"), .7), 512)
    head = load("m024", "head", "color")
    save("Driver_Head_Base", mix(head, head*np.array([.98, .90, .82]), soft(((head.max(-1)-head.min(-1)) > .05) & (y < .71), 3)))
    save("Driver_Head_Normal", load("m024", "head", "normal"), 1024)
    save("Driver_Head_Mask", mask_of(load("m024", "head", "specular"), .7), 512)
    Image.open(f"{CACHE}/tex/m024_opacity_color.tga").convert("RGBA").resize((512, 512), Image.LANCZOS).save(f"{OUT}/Driver_Hair_Base.png")

    # ---- The other driver: her jacket in the same blue.
    body = load("f005", "body", "color"); r, b = body[..., 0], body[..., 2]
    jacket = (r > .35) & (r-b > .02) & (((x > .30) & (x < .70) & (y < .78)) | ((y > .27) & (y < .53)))
    blue = np.clip(lum(body)*1.15, 0, 1)[..., None]*np.array([.28, .47, .88])
    save("DriverSari_Body_Base", mix(body*np.where(jacket[..., None], 1, np.array([.98, .90, .82])), blue, soft(jacket)))
    save("DriverSari_Body_Normal", load("f005", "body", "normal"), 1024)
    save("DriverSari_Body_Mask", mask_of(load("f005", "body", "specular"), .7), 512)
    head = load("f005", "head", "color")
    save("DriverSari_Head_Base", mix(head, head*np.array([.98, .90, .82]), soft(((head.max(-1)-head.min(-1)) > .05) & (y < .71), 3)))
    save("DriverSari_Head_Normal", load("f005", "head", "normal"), 1024)
    save("DriverSari_Head_Mask", mask_of(load("f005", "head", "specular"), .7), 512)
    Image.open(f"{CACHE}/tex/f005_opacity_color.tga").convert("RGBA").resize((512, 512), Image.LANCZOS).save(f"{OUT}/DriverSari_Hair_Base.png")

    for who, (folder, _) in BODIES.items(): shutil.copy(f"{CACHE}/{folder.split('/')[1]}.fbx", f"{OUT}/{who}.fbx")
    os.makedirs(f"{OUT}/Motion", exist_ok=True)
    for name, source in MOTIONS.items(): shutil.copy(f"{CACHE}/anim/{source}.fbx", f"{OUT}/Motion/{name}.fbx")
    shutil.copy(f"{CACHE}/LICENSE", f"{OUT}/LICENSE-Rocketbox.txt")


if __name__ == "__main__":
    if "bpy" in sys.modules: map_positions()
    elif "fetch" in sys.argv: fetch()
    else: dress()
