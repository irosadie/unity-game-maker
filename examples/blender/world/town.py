"""Town and market pieces for the busier levels: shophouses, market stalls, a wedding tent, a bridge and a
roadside petrol seller. Front faces -Y, origin at the middle of the front edge, like buildings.py.

Blender -b -P town.py -- [names] [look]
"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from buildings import *

OUT = os.environ.get("TOWN_OUT", ART)
TARP_BLUE, TARP_ORANGE, PLASTIC_RED = (.05, .22, .62), (.85, .38, .05), (.62, .05, .04)
SHOPS = (("GOOD FORTUNE STORE", (.80, .08, .05)), ("HEALTHY PHARMACY", (.05, .45, .22)), ("VICTORY MOTORCYCLE REPAIR", (.08, .18, .55)),
         ("COPY & STATIONERY", (.90, .55, .03)), ("SWEET CAKE SHOP", (.70, .15, .45)), ("PHONE CREDIT", (.10, .45, .70)))


def shutter(B, x0, x1, z0, z1, y, open_to):
    """Rolling door; it hangs down to open_to, the rest is rolled up in the box at the top."""
    for k in range(int((z1-open_to)/.1)): B.box((x0, y+.08, z1-.1*(k+1)), (x1, y+.11, z1-.1*k-.01), "Trim", (.55, .57, .58), .01)
    B.box((x0-.1, y-.05, z1), (x1+.1, y+.22, z1+.32), "Trim", (.6, .61, .62), .02)
    for x in (x0-.06, x1): B.box((x, y-.02, 0), (x+.06, y+.05, z1), "Trim", (.35, .36, .37))


def shelves(B, x0, x1, y, z0, r):
    """Goods on shelves at the back of an open shop."""
    pal = [(.75, .08, .05), (.95, .75, .10), (.05, .30, .62), (.10, .45, .15), (.9, .9, .85), (.55, .15, .40), (.95, .45, .05)]
    B.box((x0, y, z0), (x1, y+.05, z0+2.4), "Trim", (.25, .17, .10))
    for lvl in (.5, 1.05, 1.6, 2.15):
        B.box((x0, y-.4, z0+lvl-.03), (x1, y, z0+lvl), "Trim", (.40, .27, .15))
        x = x0+.05
        while x < x1-.15: w = r.uniform(.12, .3); h = r.uniform(.15, .4); B.box((x, y-.35, z0+lvl), (x+w, y-.05, z0+lvl+h), "Trim", r.choice(pal), .01); x += w+.03


def shophouse(kind):
    """A row of three two-storey shophouses."""
    B = Build(); r = random.Random(10+kind); U, D, H1, H2 = 4.2, 11.0, 3.7, 3.3; n = 3; W = U*n; x0 = -W/2; y0 = 1.6
    walls = ((.93, .91, .85), (.82, .88, .90), (.96, .86, .72))
    B.box((x0-.1, 0, 0), (-x0+.1, y0+D, .22), "Concrete", (.78, .77, .74), .02)
    for k in range(n):
        a = x0+U*k; b = a+U; c = walls[(k+kind) % 3]; name, tint = SHOPS[(k+3*kind) % len(SHOPS)]
        opening = (a+.35, .22, b-.35, H1-.35)
        B.wall(a, b, y0, .22, H1, .2, "Wall", c, [opening])
        shutter(B, opening[0], opening[2], .22, opening[3], y0, (.22, 1.6, opening[3]-.2)[(k+kind) % 3])
        shelves(B, a+.5, b-.5, y0+D-.6, .22, r)
        B.box((a+.4, y0+1.2, .22), (b-.4, y0+1.9, 1.05), "Trim", (.55, .40, .25), .02)  # Counter.
        # Sign board over the door.
        B.box((a+.15, -.05, H1-.25), (b-.15, .12, H1+.55), "Trim", tint, .02); B.label(name, min(.34, 3.6/len(name)*.95), (.97, .96, .92), (.5*(a+b), -.06, H1+.15))
        # Upper floor: windows, a balcony rail and an air conditioner here and there.
        B.wall(a, b, y0+.6, H1+.1, H1+H2, .2, "Wall", c, [(a+.6, H1+.9, b-.6, H1+2.5)])
        B.window(a+.6, H1+.9, b-.6, H1+2.5, y0+.6, WHITE, 3, louvre=False)
        B.box((a, y0-.6, H1+.05), (b, y0+.6, H1+.22), "Concrete", (.85, .85, .82), .01)
        for q in range(int(U/.25)+1): B.pole(a+.1+q*(U-.2)/int(U/.25), y0-.5, H1+.22, H1+1.15, .018, "Trim", (.15, .15, .16), 6)
        B.box((a+.05, y0-.53, H1+1.12), (b-.05, y0-.47, H1+1.18), "Trim", (.15, .15, .16))
        if (k+kind) % 2 == 0: B.box((b-1.3, y0+.4, H1+2.6), (b-.4, y0+.62, H1+3.15), "Trim", (.9, .9, .9), .02)
        B.box((a-.02, y0-.6, H1+H2), (b+.02, y0+D, H1+H2+.12), "Concrete", (.75, .75, .73))  # Flat roof.
        B.box((a, y0+.4, H1+H2+.12), (b, y0+.6, H1+H2+.8), "Wall", c)  # Parapet.
    for x in (x0, -x0-.2): B.box((x, y0, .22), (x+.2, y0+D, H1+H2), "WallOld", (.9, .88, .84))
    B.box((x0, y0+D-.2, .22), (-x0, y0+D, H1+H2), "WallOld", (.9, .88, .84))
    # Canopy over the walkway on thin posts.
    o = box("awning", (x0, -1.6, -.03), (-x0, y0+.05, .03)); o.data.transform(Matrix.Translation((0, 0, H1-.45)) @ Matrix.Rotation(math.radians(-5), 4, "X")); B.add(o, "Iron", (.72, .74, .76))
    for k in range(n+1): B.pole(x0+U*k if k < n else -x0-.1, -1.45, 0, H1-.55, .045, "Trim", (.3, .31, .33), 8)
    water_tank(B, -x0-1.2, y0+D-1.4, H1+H2+.1)
    return B


def produce(B, r, x0, x1, y0, y1, z, kind):
    """Heaps of fruit or vegetables in shallow crates."""
    colours = dict(tomato=(.70, .06, .03), orange=(.92, .45, .04), cabbage=(.42, .62, .22), chili=(.75, .04, .02), banana=(.90, .78, .12), onion=(.55, .20, .25))
    kinds = ("tomato", "orange", "banana") if kind == 0 else ("cabbage", "chili", "onion")
    w = (x1-x0)/3
    for k, what in enumerate(kinds):
        a = x0+w*k+.05; b = a+w-.1; B.box((a, y0, z), (b, y1, z+.12), "Trim", (.52, .35, .18), .01)
        size = .11 if what in ("orange", "tomato", "onion") else .17 if what == "cabbage" else .04
        for i in range(int((b-a)/size/1.6)):
            for j in range(int((y1-y0)/size/1.6)):
                x = a+size*.9+i*size*1.6+r.uniform(-.02, .02); y = y0+size*.9+j*size*1.6+r.uniform(-.02, .02)
                if what == "banana": B.add(tube("b", [(x-.09, y, z+.14), (x, y+.03, z+.2), (x+.09, y, z+.14)], .028, None, 5), "Trim", colours[what])
                elif what == "chili": B.add(tube("c", [(x-.05, y, z+.13), (x+.05, y+.02, z+.15)], .012, None, 4), "Trim", colours[what])
                else: B.add(lathe("f", [(0, z+.12), (size*.55, z+.12+size*.25), (size*.6, z+.12+size*.55), (size*.45, z+.12+size*.95), (0, z+.12+size*1.05)], None, 8, "z", (x, y, 0), False), "Trim", [c*r.uniform(.85, 1.1) for c in colours[what]])


def kiosk(kind):
    """A market stall: a table under a tarp on bamboo poles."""
    B = Build(); r = random.Random(20+kind); W, D = 3.2, 2.2; tarp = (TARP_BLUE, TARP_ORANGE)[kind]
    B.box((-W/2, .3, .78), (W/2, .3+D*.6, .84), "Trim", (.45, .30, .16), .01)
    for x in (-W/2+.08, W/2-.08):
        for y in (.38, .3+D*.6-.08): B.box((x-.04, y-.04, 0), (x+.04, y+.04, .78), "Trim", (.40, .27, .14))
    produce(B, r, -W/2+.05, W/2-.05, .35, .3+D*.6-.05, .84, kind)
    for x in (-W/2-.1, W/2+.1):
        for y, h in ((0, 2.15), (D+.2, 2.55)): B.add(tube("bamboo", [(x, y, 0), (x, y, h)], .04, None, 7), "Trim", (.55, .45, .2))
    bm = bmesh.new(); g = [[bm.verts.new((-W/2-.3+(W+.6)*i/8, -.25+(D+.7)*j/4, 2.1+.5*j/4-.05*math.sin(math.pi*i/8)*math.sin(math.pi*j/4))) for j in range(5)] for i in range(9)]
    for i in range(8):
        for j in range(4): bm.faces.new((g[i][j], g[i+1][j], g[i+1][j+1], g[i][j+1]))
    bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=.01); B.add(obj("tarp", bm), "Trim", tarp)
    B.box((-W/2-.3, -.27, 1.85), (W/2+.3, -.24, 2.1), "Trim", [c*.85 for c in tarp])  # Valance.
    for k in range(3): B.box((.9+.45*k-W/2, D+.4, 0), (1.25+.45*k-W/2, D+.75, .3), "Trim", (.3, .5, .7) if k % 2 else (.75, .65, .5), .02)  # Crates behind.
    B.add(lathe("scale", [(0, .84), (.13, .84), (.13, .9), (.05, .9), (.05, .98), (.16, 1.0), (0, 1.0)], None, 14, "z", (W/2-.35, .55, 0), False), "Trim", (.7, .1, .08))
    return B


def tent():
    """A wedding tent on the roadside: blue tarp, white valance, plastic chairs and yellow palm-leaf decorations."""
    B = Build(); W, D, H = 7.0, 9.0, 3.0
    for x in (-W/2, 0, W/2):
        for y in (0, D/2, D): B.pole(x, y, 0, H, .045, "Trim", (.75, .76, .78), 8)
    bm = bmesh.new(); g = [[bm.verts.new((-W/2-.2+(W+.4)*i/8, -.2+(D+.4)*j/8, H+.9*math.sin(math.pi*i/8))) for j in range(9)] for i in range(9)]
    for i in range(8):
        for j in range(8): bm.faces.new((g[i][j], g[i+1][j], g[i+1][j+1], g[i][j+1]))
    bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=.01); B.add(obj("roof", bm), "Trim", TARP_BLUE)
    for k in range(14):  # Scalloped white valance along the front.
        x = -W/2-.2+(W+.4)*(k+.5)/14; B.add(prism("v", "y", [(x-.25, H), (x+.25, H), (x+.2, H-.25), (x, H-.38), (x-.2, H-.25)], -.22, -.2), "Trim", (.95, .95, .95))
    B.box((-W/2-.2, -.22, H-.05), (W/2+.2, -.2, H+.08), "Trim", (.95, .80, .10))
    for row in range(5):
        for col in range(7):
            x, y = -W/2+.8+col*.9, 2.2+row*1.2
            if abs(x) < .6: continue
            B.box((x-.21, y-.2, .42), (x+.21, y+.2, .47), "Trim", PLASTIC_RED, .02); B.box((x-.21, y+.17, .47), (x+.21, y+.22, .92), "Trim", PLASTIC_RED, .02)
            for dx in (-.18, .18):
                for dy in (-.17, .17): B.add(tube("leg", [(x+dx, y+dy, 0), (x+dx*.9, y+dy*.9, .42)], .015, None, 4), "Trim", PLASTIC_RED)
    B.box((-1.6, D-1.4, 0), (1.6, D-.3, .5), "Concrete", (.9, .9, .9), .02)  # Stage for the couple.
    for x in (-1.0, 1.0): B.box((x-.35, D-1.1, .5), (x+.35, D-.5, 1.4), "Trim", (.85, .70, .25), .03)
    for s in (-1, 1):  # Palm-leaf pole: a tall bending bamboo with hanging yellow leaves.
        x = s*(W/2+.6); path = [(x, -.6, 0), (x, -.6, 3.6), (x-s*.4, -.6, 4.6), (x-s*1.2, -.6, 5.0)]
        B.add(tube("palmpole", path, .04, None, 6), "Trim", (.55, .45, .2))
        for k in range(10):
            t = k/9; p = Vector(path[1]).lerp(Vector(path[3]), t); B.add(tube("leaf", [p, p+Vector((s*.15, 0, -.7-.3*math.sin(k)))], .02, None, 4), "Trim", (.95, .82, .20))
    B.box((-1.3, -.9, 1.7), (1.3, -.85, 2.3), "Trim", (.95, .90, .80), .01); B.label("BEST WISHES TO THE NEWLYWEDS", .13, (.6, .1, .2), (0, -.91, 2.0))
    return B


def bridge():
    """Railings and kerbs of a short bridge. The road runs along Y through the middle, 8 m wide."""
    B = Build(); L = 18.0; edge = 4.25
    for s in (-1, 1):
        x = s*edge; B.box((x-.25 if s > 0 else x-.35, -L/2, -.6), (x+.35 if s > 0 else x+.25, L/2, .25), "Concrete", (.82, .82, .80), .02)
        for k in range(10):
            y = -L/2+.2+k*(L-.4)/9; B.box((x-.13, y-.13, .25), (x+.13, y+.13, 1.15), "Concrete", (.92, .92, .9), .01)
            B.box((x-.135, y-.135, .55), (x+.135, y+.135, .85), "Trim", DARK if k % 2 else (.92, .92, .9), .005)
        for z in (.62, 1.0): B.add(tube("rail", [(x, -L/2, z), (x, L/2, z)], .05, None, 8), "Trim", (.9, .9, .88))
        for y in (-L/2-.4, L/2+.4): B.box((x-.3, y-.3, -.4), (x+.3, y+.3, 1.25), "Concrete", (.88, .88, .86), .03)
    B.box((-edge-1.2, -L/2-.8, -.9), (-edge+.2, -L/2-.75, 1.5), "Concrete", (.85, .85, .83))  # Abutment faces.
    B.box((edge-.2, L/2+.75, -.9), (edge+1.2, L/2+.8, 1.5), "Concrete", (.85, .85, .83))
    B.pole(-edge-.7, -L/2-1.4, 0, 2.4, .035, "Trim", (.45, .46, .47)); B.box((-edge-1.4, -L/2-1.43, 1.75), (-edge, -L/2-1.4, 2.35), "Trim", (.05, .30, .55), .01)
    B.label("ASRI RIVER BRIDGE", .14, (.95, .95, .95), (-edge-.7, -L/2-1.44, 2.05))
    return B


def fuelstand():
    """A roadside petrol seller: a wooden rack of glass bottles and a small hand pump."""
    B = Build(); r = random.Random(5)
    B.box((-.9, 0, 0), (.9, .5, .06), "Trim", (.4, .27, .14))
    for x in (-.85, .85):
        for y in (.05, .45): B.box((x-.03, y-.03, 0), (x+.03, y+.03, 1.5), "Trim", (.42, .28, .15))
    for lvl in (.55, 1.0, 1.45):
        B.box((-.9, 0, lvl-.03), (.9, .5, lvl), "Trim", (.45, .30, .16))
        if lvl > 1.4: continue
        for k in range(6):
            # Amber glass full of petrol, a darker empty neck and a red cap.
            x = -.72+.29*k; B.add(lathe("bottle", [(0, lvl), (.06, lvl), (.065, lvl+.2), (0, lvl+.2)], None, 12, "z", (x, .25, 0), False), "Trim", (.95, .58, .08))
            B.add(lathe("neck", [(.065, lvl+.2), (.03, lvl+.29), (.02, lvl+.34), (0, lvl+.34)], None, 12, "z", (x, .25, 0), False), "Trim", (.55, .45, .30))
            B.add(lathe("cap", [(0, lvl+.34), (.024, lvl+.34), (.024, lvl+.37), (0, lvl+.37)], None, 10, "z", (x, .25, 0), False), "Trim", (.7, .06, .04))
    B.box((-.8, -.04, 1.55), (.8, -.01, 1.95), "Trim", (.95, .93, .88), .01); B.label("FUEL", .2, (.75, .05, .04), (0, -.05, 1.75))
    px = 1.5; B.box((px-.3, 0, 0), (px+.3, .45, .9), "Trim", (.75, .08, .05), .03); B.box((px-.35, -.05, .9), (px+.35, .5, 1.1), "Trim", (.9, .9, .9), .02)
    B.add(lathe("fuel", [(0, 1.1), (.18, 1.1), (.18, 1.45), (0, 1.45)], None, 16, "z", (px, .22, 0), False), "Trim", (.95, .58, .08))
    B.add(lathe("glass", [(.18, 1.45), (.18, 1.65), (0, 1.65)], None, 16, "z", (px, .22, 0), False), "Trim", (.75, .78, .80))
    B.add(tube("hose", [(px+.3, .2, .8), (px+.5, .1, .5), (px+.45, -.1, .3)], .02, None, 5), "Trim", DARK)
    return B


JOBS = dict(Shophouse_A=lambda: shophouse(0), Shophouse_B=lambda: shophouse(1), Kiosk_A=lambda: kiosk(0), Kiosk_B=lambda: kiosk(1), Tent=tent, Bridge=bridge, FuelStand=fuelstand)

if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--")+1:] if "--" in sys.argv else []
    names = [a for a in args if a in JOBS] or list(JOBS)
    for n in names:
        reset(); tight = n.startswith("Shophouse") or n == "Bridge"  # Canopies and balconies would darken a wide bake.
        o = JOBS[n]().finish(n, cells=.9 if n.startswith("Shophouse") or n == "Tent" else 0, ao=not tight)
        if tight: occlusion(o, distance=.8)
        export(f"{OUT}/{n}.fbx", [o])
        if "look" in args: preview([o], f"{os.environ['SHOTS']}/t_{n}.png")
