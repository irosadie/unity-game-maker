"""Dial face, infotainment screen and HUD icons (vector-drawn, supersampled)."""
import math, os
from PIL import Image, ImageDraw, ImageFont, ImageFilter
R = os.environ.get("PROJECT", os.getcwd()) + "/Assets/Driving"; A = R + "/Art"; os.makedirs(A + "/Icons", exist_ok=True); os.makedirs(A + "/Models", exist_ok=True)
F = R + "/Resources/Typography/BarlowSemiCondensed-SemiBold.ttf"
def font(s): return ImageFont.truetype(F, int(s))
# ---- instrument cluster
S = 2; W, H = 1536 * S, 512 * S
im = Image.new("RGB", (W, H), (9, 10, 12)); d = ImageDraw.Draw(im)
def polar(cx, cy, r, a): a = math.radians(a); return cx + r * math.cos(a), cy + r * math.sin(a)
def dial(cx, cy, r, top, step, minor, unit, red=None, scale=1):
    cx, cy, r = cx * S, cy * S, r * S
    for i in range(30): d.ellipse([cx - r + i * S, cy - r + i * S, cx + r - i * S, cy + r - i * S], fill=(int(30 - i * .55), int(32 - i * .55), int(37 - i * .6)))
    d.ellipse([cx - r + 30 * S, cy - r + 30 * S, cx + r - 30 * S, cy + r - 30 * S], fill=(13, 14, 17))
    n = int(top / minor)
    if red:
        d.arc([cx - r + 9 * S, cy - r + 9 * S, cx + r - 9 * S, cy + r - 9 * S], 135 + 270 * red / top, 405, fill=(214, 40, 28), width=9 * S)
    for i in range(n + 1):
        v = i * minor; a = 135 + 270 * v / top; major = abs(v / step - round(v / step)) < 1e-6; c = (236, 72, 52) if red and v >= red else (236, 238, 240)
        d.line([polar(cx, cy, r - 6 * S, a), polar(cx, cy, r - (34 if major else 19) * S, a)], fill=c, width=(6 if major else 3) * S)
        if major:
            t = f"{v:g}"; x, y = polar(cx, cy, r - 66 * S, a); d.text((x, y), t, font=font(40 * S * scale), fill=c, anchor="mm")
    d.text((cx, cy + r * .50), unit, font=font(25 * S), fill=(150, 156, 163), anchor="mm")
dial(357, 273, 226, 8, 1, .25, "x1000 r/min", 6.5, 1.15); dial(1179, 273, 226, 180, 20, 5, "km/j")
d.rounded_rectangle([632 * S, 150 * S, 904 * S, 420 * S], 18 * S, fill=(3, 9, 11), outline=(44, 48, 54), width=3 * S)
im.resize((1536, 512), Image.LANCZOS).save(A + "/Models/Cluster.png")
# ---- infotainment screen: radio and clock-free status page
W, H = 960 * S, 440 * S; im = Image.new("RGB", (W, H), (12, 17, 24)); d = ImageDraw.Draw(im)
for y in range(H): d.line([(0, y), (W, y)], fill=(int(12 + 14 * y / H), int(18 + 22 * y / H), int(28 + 34 * y / H)))
d.rectangle([0, 0, W, 58 * S], fill=(8, 11, 16)); d.text((34 * S, 29 * S), "RADIO", font=font(30 * S), fill=(255, 200, 61), anchor="lm"); d.text((W - 34 * S, 29 * S), "FM", font=font(30 * S), fill=(200, 208, 216), anchor="rm")
d.text((W / 2, 175 * S), "98.7", font=font(150 * S), fill=(240, 243, 246), anchor="mm"); d.text((W / 2 + 205 * S, 212 * S), "MHz", font=font(36 * S), fill=(150, 162, 174), anchor="mm")
for i in range(61):
    x = (120 + i * 12) * S; d.line([(x, 290 * S), (x, (272 if i % 5 else 260) * S)], fill=(110, 124, 138), width=2 * S)
d.line([(W / 2 + 33 * S, 250 * S), (W / 2 + 33 * S, 298 * S)], fill=(255, 92, 60), width=5 * S)
for i, t in enumerate(("1", "2", "3", "4", "5", "6")):
    x = (60 + i * 142) * S; d.rounded_rectangle([x, 330 * S, x + 128 * S, 404 * S], 12 * S, fill=(30, 42, 56) if i != 2 else (255, 200, 61)); d.text((x + 64 * S, 367 * S), t, font=font(38 * S), fill=(216, 224, 232) if i != 2 else (20, 22, 26), anchor="mm")
im.resize((960, 440), Image.LANCZOS).save(A + "/Models/Screen.png")
# ---- icons, white on transparent, 256 px canvas drawn at 4x
Z = 4
class I:
    def __init__(s, name): s.n = name; s.m = Image.new("L", (256 * Z, 256 * Z), 0); s.d = ImageDraw.Draw(s.m)
    def p(s, pts, f=255): s.d.polygon([(x * Z, y * Z) for x, y in pts], fill=f)
    def l(s, pts, w=16, f=255):
        q = [(x * Z, y * Z) for x, y in pts]; s.d.line(q, fill=f, width=int(w * Z), joint="curve")
        for x, y in (q[0], q[-1]): s.d.ellipse([x - w * Z / 2, y - w * Z / 2, x + w * Z / 2, y + w * Z / 2], fill=f)
    def e(s, x, y, r, w=0, f=255, ry=None):
        ry = ry or r; b = [(x - r) * Z, (y - ry) * Z, (x + r) * Z, (y + ry) * Z]
        s.d.ellipse(b, outline=f, width=int(w * Z)) if w else s.d.ellipse(b, fill=f)
    def a(s, x, y, r, t0, t1, w=16, f=255): s.d.arc([(x - r) * Z, (y - r) * Z, (x + r) * Z, (y + r) * Z], t0, t1, fill=f, width=int(w * Z))
    def r(s, x0, y0, x1, y1, rad=0, w=0, f=255):
        b = [x0 * Z, y0 * Z, x1 * Z, y1 * Z]; s.d.rounded_rectangle(b, rad * Z, outline=f, width=int(w * Z)) if w else s.d.rounded_rectangle(b, rad * Z, fill=f)
    def t(s, x, y, body, size): s.d.text((x * Z, y * Z), body, font=font(size * Z), fill=255, anchor="mm")
    def save(s):
        m = s.m.resize((256, 256), Image.LANCZOS); o = Image.new("RGBA", (256, 256), (255, 255, 255, 0)); o.putalpha(m); o.save(f"{A}/Icons/{s.n}.png")
i = I("signal-left"); i.p([(28, 128), (124, 46), (124, 92), (226, 92), (226, 164), (124, 164), (124, 210)]); i.save()
i = I("signal-right"); i.p([(228, 128), (132, 46), (132, 92), (30, 92), (30, 164), (132, 164), (132, 210)]); i.save()
i = I("handbrake"); i.e(128, 128, 70, 15); i.a(128, 128, 104, 135, 225, 15); i.a(128, 128, 104, -45, 45, 15); i.t(128, 126, "P", 92); i.save()
i = I("brake-warning"); i.e(128, 128, 70, 15); i.a(128, 128, 104, 135, 225, 15); i.a(128, 128, 104, -45, 45, 15); i.l([(128, 90), (128, 134)], 16); i.e(128, 165, 10); i.save()
i = I("seatbelt"); i.e(128, 58, 30); i.p([(82, 218), (72, 132), (92, 100), (164, 100), (184, 132), (174, 218)]); i.l([(88, 112), (172, 206)], 17, 0); i.l([(196, 74), (72, 226)], 15, 0); i.l([(200, 70), (62, 226)], 11); i.save()
i = I("engine"); i.p([(78, 92), (166, 92), (184, 116), (204, 116), (204, 184), (184, 184), (168, 204), (92, 204), (74, 180), (74, 92)]); i.p([(90, 108), (158, 108), (178, 132), (188, 132), (188, 168), (177, 168), (160, 188), (100, 188), (90, 174)], 0); i.r(98, 58, 152, 74, 4); i.r(118, 66, 132, 96); i.l([(48, 116), (48, 180)], 14); i.l([(48, 148), (80, 148)], 14); i.l([(222, 122), (222, 178)], 14); i.save()
i = I("starter"); i.a(128, 134, 74, -55, 235, 20); i.l([(128, 40), (128, 122)], 20); i.save()
i = I("lamp"); i.p([(118, 62), (150, 62), (190, 78), (214, 108), (214, 148), (190, 178), (150, 194), (118, 194)]); i.p([(134, 78), (150, 78), (180, 90), (198, 114), (198, 142), (180, 166), (150, 178), (134, 178)], 0); [i.l([(92, 76 + k * 26), (34, 88 + k * 26)], 13) for k in range(5)]; i.save()
i = I("wiper"); i.a(128, 206, 138, 212, 328, 14); i.a(128, 206, 52, 212, 328, 14); i.l([(14, 134), (84, 178)], 14); i.l([(242, 134), (172, 178)], 14); i.l([(128, 206), (82, 88)], 14); i.e(128, 206, 14); i.save()
i = I("horn"); i.p([(36, 104), (86, 104), (150, 56), (150, 200), (86, 152), (36, 152)]); i.a(150, 128, 38, -50, 50, 15); i.a(150, 128, 72, -48, 48, 15); i.save()
i = I("camera"); i.r(28, 76, 178, 184, 18); i.p([(188, 118), (232, 88), (232, 172), (188, 142)]); i.save()
i = I("pause"); i.r(70, 56, 110, 200, 10); i.r(146, 56, 186, 200, 10); i.save()
i = I("center"); i.e(128, 128, 62, 16); i.e(128, 128, 14); [i.l(p, 14) for p in ([(128, 26), (128, 74)], [(128, 182), (128, 230)], [(26, 128), (74, 128)], [(182, 128), (230, 128)])]; i.save()
i = I("turn-left"); i.l([(166, 220), (166, 108), (88, 108)], 30); i.p([(30, 108), (104, 48), (104, 168)]); i.save()
i = I("turn-right"); i.l([(90, 220), (90, 108), (168, 108)], 30); i.p([(226, 108), (152, 48), (152, 168)]); i.save()
i = I("straight"); i.l([(128, 224), (128, 104)], 30); i.p([(128, 28), (68, 112), (188, 112)]); i.save()
i = I("u-turn"); i.l([(176, 222), (176, 110)], 28); i.a(130, 112, 60, 180, 360, 28); i.l([(84, 112), (84, 150)], 28); i.p([(84, 212), (34, 144), (134, 144)]); i.save()
i = I("lock"); i.r(58, 112, 198, 214, 16); i.a(128, 112, 48, 180, 360, 18); i.save()
i = I("check"); i.l([(52, 134), (106, 188), (206, 76)], 28); i.save()
i = I("cross"); i.l([(66, 66), (190, 190)], 26); i.l([(190, 66), (66, 190)], 26); i.save()
i = I("left"); i.l([(158, 52), (86, 128), (158, 204)], 26); i.save()
i = I("right"); i.l([(98, 52), (170, 128), (98, 204)], 26); i.save()
i = I("restart"); i.a(128, 132, 76, -30, 270, 22); i.p([(128, 18), (128, 96), (188, 56)]); i.save()
i = I("sound"); i.p([(30, 100), (74, 100), (124, 54), (124, 202), (74, 156), (30, 156)]); i.a(124, 128, 44, -50, 50, 15); i.a(124, 128, 82, -48, 48, 15); i.save()
i = I("mute"); i.p([(30, 100), (74, 100), (124, 54), (124, 202), (74, 156), (30, 156)]); i.l([(158, 98), (222, 162)], 16); i.l([(222, 98), (158, 162)], 16); i.save()
i = I("parking-failed"); i.r(40, 40, 216, 216, 28, 16); i.t(128, 128, "P", 140); i.save()
os.rename(f"{A}/Icons/parking-failed.png", f"{A}/Icons/parking.png")
