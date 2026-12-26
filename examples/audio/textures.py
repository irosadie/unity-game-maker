"""Particle and foam textures, made with numpy + PIL. All of them tile seamlessly or have empty edges."""
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter


def fbm(n, rng, beta=1.8, lo=2, hi=200):
    f = np.hypot(*np.meshgrid(np.fft.fftfreq(n) * n, np.fft.rfftfreq(n) * n, indexing='ij'))
    amp = np.where((f >= lo) & (f <= hi), np.maximum(f, 1) ** -beta, 0)
    y = np.fft.irfft2(np.fft.rfft2(rng.standard_normal((n, n))) * amp, (n, n))
    return equal(y)


def equal(y):
    """Flattens the histogram to 0..1 so the erosion threshold feels linear."""
    r = np.empty(y.size); r[np.argsort(y, axis=None)] = np.linspace(0, 1, y.size); return r.reshape(y.shape)


def worley(n, cells, rng, warp=None):
    """Wrapping F1 and F2."""
    p = (np.stack(np.meshgrid(np.arange(cells), np.arange(cells), indexing='ij'), -1) + rng.uniform(0.08, 0.92, (cells, cells, 2))) / cells
    g = (np.arange(n) + .5) / n; Y, X = np.meshgrid(g, g, indexing='ij')
    if warp is not None: Y = Y + warp[0]; X = X + warp[1]
    cy, cx = np.floor(Y * cells).astype(int), np.floor(X * cells).astype(int)
    D = []
    for a in (-2, -1, 0, 1, 2):
        for b in (-2, -1, 0, 1, 2):
            q = p[(cy + a) % cells, (cx + b) % cells] + np.stack([np.floor((cy + a) / cells), np.floor((cx + b) / cells)], -1)
            D.append(np.hypot(q[..., 0] - Y, q[..., 1] - X) * cells)
    D = np.sort(np.array(D), 0); return D[0], D[1]


def rng_size(n, c, rng, w):
    """Varied hole sizes so it does not look uniform."""
    return .45 + .55 * fbm(n, rng, 1.0, 2, c)


def foam(out):
    """R: foam lace (cell walls with holes), G: large clumps, B: fine bubbles."""
    n = 512; rng = np.random.default_rng(7)
    w = [(fbm(n, rng, 2.2, 2, 20) - .5) * 0.035 for _ in range(2)]
    # Round holes (distance to the cell center) look more like foam than angular cracks; the cell walls only add thin fibers.
    lace = np.ones((n, n))
    for c, g in ((8, 1.0), (15, .8), (27, .55)):
        a, b = worley(n, c, rng, w)
        hole = np.exp(-(a / .46) ** 3.2) * rng_size(n, c, rng, w)
        lace *= 1 - g * .85 * hole
        lace += .10 * g * np.exp(-((b - a) / .12) ** 2)
    big = fbm(n, rng, 1.9, 2, 60)
    R = equal(lace * 1.0 + big * 0.36)
    a, b = worley(n, 46, rng); a2, _ = worley(n, 90, rng)
    B = equal(np.maximum(np.clip(1 - a / .42, 0, 1) ** .5, .7 * np.clip(1 - a2 / .42, 0, 1) ** .5) + .5 * big)
    R = np.asarray(Image.fromarray((np.tile(R, (3, 3)) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(.9)))[n:2 * n, n:2 * n] / 255
    Image.fromarray((np.stack([R, big, B], -1) * 255).astype(np.uint8)).save(f'{out}/foam.png')


S = 128; Q = 4   # cell size and supersampling
def grid(): g = (np.arange(S) + .5) / S * 2 - 1; Y, X = np.meshgrid(-g, g, indexing='ij'); return X, Y, np.hypot(X, Y)
def ss(a, b, x): u = np.clip((x - a) / (b - a), 0, 1); return u * u * (3 - 2 * u)
def cell(L, A): return np.concatenate([np.repeat(np.clip(L, 0, 1)[..., None], 3, -1), np.clip(A, 0, 1)[..., None]], -1)


def drawn(paint, blur=0.6):
    """Vector picture: paint(draw, u) with coordinates -1..1."""
    im = Image.new('RGBA', (S * Q, S * Q), (255, 255, 255, 0)); d = ImageDraw.Draw(im)
    paint(d, lambda pts: [((x * .5 + .5) * S * Q, (.5 - y * .5) * S * Q) for x, y in pts])
    return np.asarray(im.filter(ImageFilter.GaussianBlur(blur * Q)).resize((S, S), Image.LANCZOS)).astype(float) / 255


def puff(rng):
    """Splash clump: small stacked balls with an uneven edge and a thin shadow below."""
    X, Y, R = grid(); A = np.zeros((S, S)); L = np.zeros((S, S))
    for _ in range(26):
        r = rng.uniform(.10, .30); d = rng.uniform(0, .80 - r) ; a = rng.uniform(0, 6.28); x, y = d * np.cos(a), d * np.sin(a)
        q = np.hypot(X - x, Y - y) / r; m = ss(1.0, .55, q) * rng.uniform(.55, 1)
        L = L * (1 - m) + m * (.965 + .035 * np.clip((Y - y) / r, -1, 1)); A = 1 - (1 - A) * (1 - m * .75)
    for _ in range(34):
        r = rng.uniform(.012, .045); d = rng.uniform(.5, .9); a = rng.uniform(0, 6.28)
        A = np.maximum(A, ss(1.2, .5, np.hypot(X - d * np.cos(a), Y - d * np.sin(a)) / r) * .9)
    L = np.where(A > .02, np.maximum(L, .93), 1); return cell(L, A * ss(.98, .80, R))


def atlas(out):
    rng = np.random.default_rng(3); X, Y, R = grid(); T = np.arctan2(Y, X); one = np.ones((S, S)); C = []
    C.append(cell(one, np.exp(-R * R * 5.5) * ss(1, .7, R)))                                        # 0 soft dot
    C += [puff(rng) for _ in range(3)]                                                             # 1-3 foam clumps
    r = np.hypot(X, Y) / .62                                                                      # 4 shiny round drop
    C.append(cell(.93 + .07 * ss(.35, .1, np.hypot(X + .18, Y - .22)), ss(1.05, .75, r) * (.86 + .14 * ss(.3, .1, np.hypot(X + .18, Y - .22)))))
    v = np.clip((Y + .85) / 1.7, 0, 1); wd = .26 * np.sqrt(np.clip(v, 0, 1)) * np.sqrt(np.clip(1 - v, 0, 1)) * 2 * (.45 + .75 * v)
    C.append(cell(.95 + .05 * ss(.1, 0, np.abs(X + .06)), ss(1, .6, np.abs(X) / np.maximum(wd, 1e-3)) * (v > 0) * (v < 1)))    # 5 long drops
    C.append(cell(one, np.exp(-((R - .78) / .045) ** 2)))                                          # 6 thin ring
    st = np.exp(-np.abs(X) * 22) * np.exp(-np.abs(Y) * 3.4) + np.exp(-np.abs(Y) * 22) * np.exp(-np.abs(X) * 3.4) + .9 * np.exp(-R * R * 60)
    C.append(cell(one, st * ss(1, .75, R)))                                                        # 7 four-sided glint
    def petal(notch, wide):
        def p(d, u):
            pts = [(0, -.82)]
            for t in np.linspace(0, 1, 40): pts.append((wide * np.sin(np.pi * t ** .75) * (1 - .1 * t), -.82 + 1.62 * t))
            pts.append((0, .80 - notch))
            for t in np.linspace(1, 0, 40): pts.append((-wide * np.sin(np.pi * t ** .75) * (1 - .1 * t), -.82 + 1.62 * t))
            d.polygon(u(pts), fill=(255, 255, 255, 255))
        return p
    for notch, wide in ((.24, .60), (.05, .46)):                                                    # 8-9 petals
        c = drawn(petal(notch, wide)); c[..., :3] = (.80 + .20 * ss(-.8, .5, Y) - .07 * np.exp(-(X / .03) ** 2) * ss(.5, -.2, Y))[..., None]; C.append(c)
    def leaf(d, u):
        a = [(.40 * np.sin(np.pi * t) ** .9, -.8 + 1.6 * t) for t in np.linspace(0, 1, 40)]
        d.polygon(u(a + [(-x, y) for x, y in a[::-1]]), fill=(255, 255, 255, 255))
    c = drawn(leaf); c[..., :3] = (np.where(X > 0, .86, 1.0) - .2 * np.exp(-(X / .025) ** 2))[..., None]; C.append(c)   # 10 leaf
    def blade(d, u): d.polygon(u([(-.10, -.85), (.10, -.85), (.16, -.1), (.42, .85), (.0, .05)]), fill=(255, 255, 255, 255))
    c = drawn(blade); c[..., :3] = (.75 + .25 * ss(-.8, .6, Y))[..., None]; C.append(c)              # 11 grass
    C.append(cell(one, np.exp(-(X / .16) ** 2) * ss(-.95, -.2, Y) * ss(.95, .2, Y)))                # 12 wind line
    def star(d, u):
        d.polygon(u([((.80 if i % 2 == 0 else .40) * np.sin(i * np.pi / 5), (.80 if i % 2 == 0 else .40) * np.cos(i * np.pi / 5)) for i in range(10)]), fill=(255, 255, 255, 255))
    c = drawn(star, 2.2); c[..., 3] = ss(.15, .75, c[..., 3]); c[..., :3] = (.88 + .12 * ss(.6, .1, R))[..., None]; C.append(c)  # 13 chubby star
    C.append(cell(one, .55 * np.exp(-R * R * 7) + 1.0 * np.exp(-R * R * 90)))                       # 14 firefly
    C[-1][..., 3] *= ss(1, .7, R)
    C.append(cell(one, np.exp(-((R - .66) / .16) ** 2) * ss(1, .85, R)))                            # 15 soft ring
    sheet = np.concatenate([np.concatenate(C[i * 4:i * 4 + 4], 1) for i in range(4)], 0)
    Image.fromarray((np.clip(sheet, 0, 1) * 255).round().astype(np.uint8), 'RGBA').save(f'{out}/atlas.png')


def build(out): foam(out); atlas(out)
