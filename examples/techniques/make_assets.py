"""Everything the courtyard needs: CC0 photo textures and a sky from Poly Haven, plus pictures drawn here (flame sheet, leaves, lattice, mural, hills).
Run: python3 make_assets.py PROJECT/Assets/Game/Courtyard   (needs NumPy)"""
import json, os, struct, subprocess, sys, zlib
import numpy as np
OUT = os.path.abspath(sys.argv[1]); os.makedirs(OUT, exist_ok=True)
CURL = ["curl", "-sfL", "--retry", "3", "-A", "asset-fetch/1.0"]
TEXTURES = {"Floor": "rectangular_paving", "Wall": "japanese_stone_wall", "Wood": "dark_wooden_planks"}
SKY = "evening_road_01_puresky"

def files(name): return json.loads(subprocess.run(CURL+["https://api.polyhaven.com/files/"+name], capture_output=True, check=True).stdout)
def get(url, name):
    p = os.path.join(OUT, name)
    if not os.path.exists(p): subprocess.run(CURL+[url, "-o", p], check=True)
def png(name, a):
    a = (np.clip(a, 0, 1)*255+.5).astype(np.uint8); h, w, c = a.shape
    raw = b"".join(b"\0"+a[y].tobytes() for y in range(h)); chunk = lambda k, d: struct.pack(">I", len(d))+k+d+struct.pack(">I", zlib.crc32(k+d))
    open(os.path.join(OUT, name), "wb").write(b"\x89PNG\r\n\x1a\n"+chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, {3: 2, 4: 6}[c], 0, 0, 0))+chunk(b"IDAT", zlib.compress(raw, 9))+chunk(b"IEND", b""))
def smooth(a, b, x): t = np.clip((x-a)/(b-a), 0, 1); return t*t*(3-2*t)

def flame(cell=128, grid=6):
    """The noise climbs exactly one of its own periods in one round, so picture 36 runs into picture 1 without a jump."""
    rng = np.random.default_rng(3); sheet = np.zeros((cell*grid, cell*grid, 4)); v, u = np.mgrid[0:cell, 0:cell]/(cell-1); v = 1-v; x = u*2-1
    layers = [(n, rng.random((n, n)), a, s) for n, a, s in ((4, .5, 1), (8, .3, 2), (16, .2, 2))]
    def noise(px, py, n, g):
        px, py = px*n, py*n; i, j = np.floor(px).astype(int), np.floor(py).astype(int); f, k = px-i, py-j; f, k = f*f*(3-2*f), k*k*(3-2*k); q = lambda a, b: g[b % n, a % n]
        return (q(i, j)*(1-f)+q(i+1, j)*f)*(1-k)+(q(i, j+1)*(1-f)+q(i+1, j+1)*f)*k
    for m in range(grid*grid):
        t = m/(grid*grid); n = sum(a*noise(u*.8, v*.7-t*s, c, g) for c, g, a, s in layers); sway = (n-.5)*.9*v
        body = 1-np.abs(x+sway)/(0.55*(1-v)**.65*smooth(-.08, .12, v)+1e-3); heat = np.clip(body*1.4+(n-.55)*1.6*v-v*.35, 0, 1)*smooth(1, .8, v)*smooth(0, .04, v)
        r, c = divmod(m, grid); sheet[r*cell:(r+1)*cell, c*cell:(c+1)*cell] = np.dstack([smooth(0, .35, heat), smooth(.15, .8, heat)*.85, smooth(.6, 1, heat)*.6, smooth(.02, .4, heat)])
    png("Flame.png", sheet)

def leaves(n=512):
    rng = np.random.default_rng(5); y, x = np.mgrid[0:n, 0:n]/n; img = np.zeros((n, n, 4)); img[..., :3] = (.2, .34, .08) # colour also outside the leaf, or its edge turns black
    for _ in range(46):
        a, d = rng.uniform(0, 6.283), rng.uniform(.03, .36); cx, cy, r, s = .5+np.cos(a)*d, .5+np.sin(a)*d, a+rng.uniform(-.7, .7), rng.uniform(.055, .1)
        p, q = (x-cx)*np.cos(r)+(y-cy)*np.sin(r), -(x-cx)*np.sin(r)+(y-cy)*np.cos(r); w = s*.42*np.sqrt(np.clip(1-(p/s)**2, 0, 1))*(1-.35*p/s); inside = (np.abs(p) < s) & (np.abs(q) < w)
        vein = np.exp(-(q/.0025)**2)*.5+np.exp(-((np.abs(q)*1.4-(p % .02))/.0025)**2)*.18; c = np.array([.24, .4, .09])*rng.uniform(.7, 1.25)*np.array([rng.uniform(.8, 1.5), 1, 1])
        img[inside] = np.dstack([*(c[k]*(1+vein) for k in range(3)), np.ones_like(x)])[inside]
    png("Leaves.png", img)

def lattice(n=1024):
    y, x = np.mgrid[0:n, 0:n]/n; f = 4; a, b = (x+y)*f % 1, (x-y)*f % 1; bar = (np.abs(a-.5) > .39) | (np.abs(b-.5) > .39) | (np.minimum(np.minimum(x, 1-x), np.minimum(y, 1-y)) < .03)
    g = .8+.2*np.sin(x*140+np.sin(y*30)*2); png("Lattice.png", np.dstack([.34*g, .2*g, .11*g, bar.astype(float)]))

def mural(w=1024, h=512):
    y, x = np.mgrid[0:h, 0:w].astype(float); x /= h; y = 1-y/h; img = np.ones((h, w, 4))*np.array([.86, .72, .5, 1.]); d = np.hypot(x-1, y-.62); img[d < .2, :3] = (.78, .2, .1); ring = np.abs(d-.235) < .007; img[ring, :3] = (.78, .2, .1)
    for k, c in enumerate(((.36, .5, .52), (.2, .36, .4), (.08, .2, .25))):
        top = .52-.13*k+.1*np.sin(x*(3+k*2)+k*2)+.04*np.sin(x*11+k); img[y < top, :3] = c; img[(np.abs(y-top) < .006), :3] = (.93, .85, .66)
    frame = np.minimum(np.minimum(x, 2-x), np.minimum(y, 1-y)); img[frame < .03, :3] = (.45, .13, .08); img[..., 3] = .92; png("Mural.png", img)

def hills(w=1024, h=256):
    rng = np.random.default_rng(9)
    for name, base, amp, rough, c in (("Mountains", .55, .3, 5, (.42, .42, .55)), ("Hills", .5, .18, 3, (.3, .34, .38)), ("Trees", .45, .1, 6, (.13, .18, .14))):
        x = np.arange(w)/w; line = np.full(w, base)
        for k in range(1, rough+1): line += amp/k*np.sin(6.283*(x*k*(2 if name == "Trees" else 1)+rng.random()))
        if name == "Trees":
            for cx in rng.random(130): line = np.maximum(line, base-.05+rng.uniform(.12, .4)*(1-np.abs((x-cx+.5) % 1-.5)/rng.uniform(.008, .022)))
        y = 1-np.arange(h)[:, None]/h; a = smooth(0, .012, line[None]-y); img = np.zeros((h, w, 4)); img[..., :3] = c; img[..., 3] = a; png(name+".png", img)

flame(); leaves(); lattice(); mural(); hills()
rows = []
for part, name in TEXTURES.items():
    f = files(name)
    for kind, short in (("Diffuse", "Color"), ("nor_gl", "Normal"), ("arm", "Arm")): get(f[kind]["2k"]["jpg"]["url"], part+short+".jpg")
    rows.append(f"| {part}Color, {part}Normal, {part}Arm | https://polyhaven.com/a/{name} | CC0 |")
get(files(SKY)["hdri"]["4k"]["hdr"]["url"], "Sky.hdr"); rows.append(f"| Sky | https://polyhaven.com/a/{SKY} | CC0 |")
rows.append("| Flame, Leaves, Lattice, Mural, Mountains, Hills, Trees | drawn by make_assets.py | own work |")
open(os.path.join(OUT, "SOURCES.md"), "w").write("# Asset sources\n\n| File | Source | License |\n|---|---|---|\n"+"\n".join(rows)+"\n"); print("ready", len(os.listdir(OUT)), "files in", OUT)
