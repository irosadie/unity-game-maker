"""Checks without ears: python3 tools/audio/verify.py [image_folder]
Prints peak/LUFS/loop seam/pitch accuracy, and draws spectrograms to PNG."""
import glob, os, sys
import numpy as np
from PIL import Image, ImageDraw
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from synth import *
from sfx import GEMS

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Assets/Example/Feedback/Resources/Feedback')
LOOPS = ('water_loop', 'wind_loop', 'w1', 'w2', 'w3', 'home')
STOPS = np.array([[8, 8, 24], [60, 20, 110], [170, 40, 110], [245, 120, 60], [255, 240, 170]], float)


def spectrogram(x, rate, w=360, h=170, lo=60, hi=None, win=2048):
    if x.ndim == 2: x = x.mean(1)
    hi = hi or min(rate / 2, 14000)
    xs = np.linspace(0, max(1, len(x) - 1), w).astype(int)
    p = np.pad(x, win // 2); han = np.hanning(win)
    S = np.array([np.abs(np.fft.rfft(p[i:i + win] * han)) for i in xs])
    f = np.geomspace(lo, hi, h); b = f / rate * win
    img = 20 * np.log10(np.array([np.interp(b, np.arange(S.shape[1]), s) for s in S]).T[::-1] + 1e-6)
    u = np.clip((img - 36 + 72) / 72, 0, 1) * (len(STOPS) - 1)
    i = np.minimum(u.astype(int), len(STOPS) - 2)
    return (STOPS[i] + (STOPS[i + 1] - STOPS[i]) * (u - i)[..., None]).astype(np.uint8)


def tile(name, x, rate, w=360):
    im = Image.new('RGB', (w, 240), (20, 20, 30)); d = ImageDraw.Draw(im)
    im.paste(Image.fromarray(spectrogram(x, rate, w)), (0, 16))
    y = x if x.ndim == 1 else x.mean(1)
    e = np.array_split(y, w)
    for i, s in enumerate(e): d.line([(i, 213 - s.max() * 26), (i, 213 - s.min() * 26)], fill=(120, 220, 200))
    d.text((4, 2), f'{name}  {len(y) / rate:.2f}s', fill=(255, 255, 255))
    return im


def sheet(path, items, cols=4, w=360):
    rows = -(-len(items) // cols); im = Image.new('RGB', (cols * (w + 6), rows * 246))
    for i, (n, x, r) in enumerate(items): im.paste(tile(n, x, r, w), ((i % cols) * (w + 6), (i // cols) * 246))
    im.save(path)


def pitch(x, rate, expect):
    n = 1 << 18; s = x[int(.05 * rate):int(.6 * rate)]
    X = np.abs(np.fft.rfft(s * np.hanning(len(s)), n)); f = np.fft.rfftfreq(n, 1 / rate)
    m = (f > expect * .9) & (f < expect * 1.1); return 1200 * np.log2(f[m][X[m].argmax()] / expect), X[m].max() / X.max()


def seam(x, rate):
    """Jump at the seam compared with an ordinary jump (99.9th percentile), and the 50 ms loudness difference on both sides (dB)."""
    y = x if x.ndim == 1 else x.mean(1); d = np.abs(np.diff(y)); k = int(.05 * rate)
    return abs(y[0] - y[-1]) / np.percentile(d, 99.9), db(np.sqrt(np.mean(y[:k] ** 2))) - db(np.sqrt(np.mean(y[-k:] ** 2)))


def off_scale(x, rate):
    """Share of the energy (200-1200 Hz) outside the pitch classes C D E F G A B."""
    y = x if x.ndim == 1 else x.mean(1); X = np.abs(np.fft.rfft(y)) ** 2; f = np.fft.rfftfreq(len(y), 1 / rate)
    m = (f > 200) & (f < 1200); c = np.round(69 + 12 * np.log2(f[m] / 440)).astype(int) % 12
    e = np.bincount(c, X[m], 12); return e[[1, 3, 6, 8, 10]].sum() / e.sum()


if __name__ == '__main__':
    out = sys.argv[1] if len(sys.argv) > 1 else '/tmp'; os.makedirs(out, exist_ok=True)
    bad = 0; groups = {'Audio': [], 'Music': []}
    for folder in groups:
        for p in sorted(glob.glob(f'{ROOT}/{folder}/*.wav')):
            n = os.path.basename(p)[:-4]; x, r = load(p); pk = db(np.abs(x).max())
            line = f'{n:15s} {len(x) / r:6.2f}s {r} peak {pk:6.1f} dB  LUFS {lufs(x, r):6.1f}'
            if n.startswith(LOOPS):
                s, dl = seam(x, r); line += f'  seam {s:4.2f}x  difference {dl:+.1f} dB'; bad += s > 1.5
            else:
                line += f'  start {db(abs(x[0])):.0f} end {db(np.abs(x[-20:]).max()):.0f} dB'; bad += db(np.abs(x[-20:]).max()) > -50
            if n.startswith('gems'):
                c, dom = pitch(x, r, float(hz(GEMS[int(n[-2:])]))); line += f'  pitch {c:+.1f} cents (dominant {dom:.2f})'; bad += abs(c) > 6 or dom < .9
            if folder == 'Music': line += f'  out of scale {off_scale(x, r) * 100:.1f}%'
            bad += pk > -1; print(line)
            if not n.startswith('gems') or n in ('gems_00', 'gems_07', 'gems_14'): groups[folder].append((n, x, r))
        sheet(f'{out}/{folder.lower()}.png', groups[folder], 5 if folder == 'Audio' else 2, 360 if folder == 'Audio' else 900)
    M = {n: x if x.ndim == 2 else np.stack([x, x], 1) for n, x, r in groups['Music']}
    for w in ('w1', 'w2', 'w3'):
        b, h, m = (M[f'{w}_{k}'] for k in ('base', 'rhythm', 'melody')); N = len(m)
        assert N % len(b) == 0 and N % len(h) == 0
        s = np.tile(b, (N // len(b), 1)) + np.tile(h, (N // len(h), 1)) + m
        print(f'{w} all stems: peak {db(np.abs(s).max()):.1f} dB, LUFS {lufs(s, 22050):.1f}')
    print('PROBLEMS:', bad)
