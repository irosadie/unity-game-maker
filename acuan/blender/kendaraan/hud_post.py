from PIL import Image, ImageDraw, ImageFilter, ImageEnhance
import glob, os
A = os.environ.get("PROYEK", os.getcwd()) + "/Assets/Driving/Art"
for f in glob.glob(A + "/../Resources/Hud/*.png"):
    n = os.path.basename(f)[:-4]
    if n in ("Pelatih", "DialKecepatan", "DialRpm", "Jarum"): continue
    i = Image.open(f).convert("RGBA"); a = i.getchannel("A"); c = ImageEnhance.Color(i.convert("RGB")).enhance(1 if n in ("TombolNyala", "GerbangManual", "GerbangMatic") else .35); c.putalpha(a); c.save(f)
k = Image.open(A + "/Models/Kluster.png").convert("RGB")
for n, cx in (("DialRpm", 357), ("DialKecepatan", 1179)):
    S = 1024; d = k.crop((cx - 236, 273 - 236, cx + 236, 273 + 236)).resize((S, S), Image.LANCZOS); m = Image.new("L", (S, S), 0); ImageDraw.Draw(m).ellipse((14, 14, S - 14, S - 14), fill=255)
    out = Image.new("RGBA", (S, S)); out.paste(d, (0, 0), m); dr = ImageDraw.Draw(out)
    for q in range(26): v = int(40 + 150 * (1 - abs(q - 9) / 17) ** 2); dr.ellipse((q + 2, q + 2, S - 3 - q, S - 3 - q), outline=(v, v, v + 3, 255), width=2)
    out.resize((512, 512), Image.LANCZOS).save(A + f"/../Resources/Hud/{n}.png")
S = 1024; j = Image.new("RGBA", (S, S)); d = ImageDraw.Draw(j); c = S / 2
d.polygon([(c - 15, c + 80), (c + 15, c + 80), (c + 7, 95), (c - 7, 95)], fill=(255, 92, 40, 255)); d.ellipse((c - 62, c - 62, c + 62, c + 62), fill=(22, 23, 26, 255), outline=(96, 98, 104, 255), width=5)
j.resize((512, 512), Image.LANCZOS).save(A + "/../Resources/Hud/Jarum.png")
fs = sorted(glob.glob(A + "/../Resources/Hud/*.png")); W = Image.new("RGB", (1500, 1000), (110, 120, 116)); x = y = 0
for f in fs:
    i = Image.open(f).convert("RGBA"); i.thumbnail((290, 320)); W.paste(i, (x, y), i); x += 300
    if x >= 1500: x = 0; y += 330
W.save(os.environ.get("PROYEK", os.getcwd()) + "/Art/work/hud.png")
