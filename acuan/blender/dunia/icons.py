"""Draws the white HUD icons."""
import math, os
from PIL import Image, ImageDraw
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../Assets/_Project/UI/Icons"); Z = 1024


def icon(name, draw):
    im = Image.new("L", (Z, Z), 0); draw(ImageDraw.Draw(im)); a = im.resize((192, 192), Image.LANCZOS)
    o = Image.new("RGBA", a.size, (255, 255, 255, 0)); o.putalpha(a); o.save(f"{OUT}/{name}.png")


def left(d): d.line([(640, 220), (350, 512), (640, 804)], fill=255, width=130, joint="curve"); [d.ellipse([x-65, y-65, x+65, y+65], fill=255) for x, y in ((640, 220), (640, 804))]
def right(d): d.line([(384, 220), (674, 512), (384, 804)], fill=255, width=130, joint="curve"); [d.ellipse([x-65, y-65, x+65, y+65], fill=255) for x, y in ((384, 220), (384, 804))]
def gas(d): d.rounded_rectangle([340, 90, 684, 934], 90, fill=255); [d.rounded_rectangle([410, y, 614, y+56], 28, fill=0) for y in range(190, 850, 124)]
def brake(d): d.rounded_rectangle([130, 270, 894, 754], 100, fill=255); [d.rounded_rectangle([x, 350, x+60, 674], 30, fill=0) for x in range(238, 800, 122)]
def bolt(d): d.polygon([(590, 60), (220, 580), (480, 580), (420, 964), (810, 420), (545, 420)], fill=255)
def star(d): d.polygon([(512+(470 if k % 2 == 0 else 200)*math.sin(math.pi*k/5), 540-(470 if k % 2 == 0 else 200)*math.cos(math.pi*k/5)) for k in range(10)], fill=255)
def coin(d): d.ellipse([90, 90, 934, 934], fill=255); d.ellipse([180, 180, 844, 844], fill=0); d.ellipse([225, 225, 799, 799], fill=255); d.rounded_rectangle([462, 340, 562, 684], 30, fill=0)
def horn(d): d.polygon([(170, 390), (340, 390), (700, 150), (700, 874), (340, 634), (170, 634)], fill=255); [d.arc([700-r, 512-r, 700+r, 512+r], -48, 48, fill=255, width=70) for r in (150, 260)]
def camera(d): d.rounded_rectangle([90, 280, 934, 830], 90, fill=255); d.polygon([(330, 290), (400, 170), (624, 170), (694, 290)], fill=255); d.ellipse([342, 385, 682, 725], fill=0); d.ellipse([412, 455, 612, 655], fill=255)
def pause(d): d.rounded_rectangle([250, 200, 440, 824], 60, fill=255); d.rounded_rectangle([584, 200, 774, 824], 60, fill=255)


def tray(d):
    d.rounded_rectangle([70, 250, 954, 774], 110, fill=255)
    for b in ([140, 320, 480, 500], [520, 320, 884, 500], [140, 540, 380, 704], [420, 540, 620, 704], [660, 540, 884, 704]): d.rounded_rectangle(b, 36, fill=0)


def truck(d):
    d.rounded_rectangle([60, 420, 600, 690], 30, fill=255); d.polygon([(630, 690), (630, 300), (800, 300), (960, 520), (960, 690)], fill=255); d.polygon([(690, 500), (690, 370), (780, 370), (870, 500)], fill=0)
    for x in (230, 780): d.ellipse([x-115, 590, x+115, 820], fill=0); d.ellipse([x-85, 620, x+85, 790], fill=255)


def school(d): d.rectangle([150, 480, 874, 860], fill=255); d.polygon([(90, 500), (512, 250), (934, 500)], fill=255); d.rectangle([440, 640, 584, 860], fill=0); [d.rectangle([x, 580, x+110, 690], fill=0) for x in (240, 674)]; d.rectangle([496, 60, 526, 260], fill=255); d.polygon([(526, 60), (720, 115), (526, 170)], fill=255)


os.makedirs(OUT, exist_ok=True)
for f in (left, right, gas, brake, bolt, star, coin, pause, tray, truck, school, horn, camera): icon(f.__name__.capitalize(), f)
