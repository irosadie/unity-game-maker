"""Basic synthesis tools of Example (numpy only). All filters use FFT; for loops they are circular, so the seam is smooth."""
import wave
import numpy as np

SR = 44100
TAU = 2 * np.pi


def hz(midi): return 440.0 * 2 ** ((np.asarray(midi, float) - 69) / 12)
def tline(dur): return np.arange(int(round(dur * SR))) / SR
def db(x): return 20 * np.log10(max(float(x), 1e-9))


def spectral(x, response, circular=False):
    """Filter with an arbitrary response curve(f)."""
    n = len(x) if circular else int(2 ** np.ceil(np.log2(len(x) + SR // 4)))
    X = np.fft.rfft(x, n)
    return np.fft.irfft(X * response(np.fft.rfftfreq(n, 1 / SR)), n)[:len(x)]


def lp(fc, order=2): return lambda f: 1 / np.sqrt(1 + (f / fc) ** (2 * order))
def hp(fc, order=2): return lambda f: 1 / np.sqrt(1 + (fc / np.maximum(f, 1e-3)) ** (2 * order))
def bell(fc, octaves): return lambda f: np.exp(-0.5 * (np.log2(np.maximum(f, 1.0) / fc) / octaves) ** 2)


def moving(x, response, win=1024):
    """Time-varying filter: response(t, f) is evaluated per STFT slice (hop 1/4)."""
    hop = win // 4
    w = np.sqrt(np.hanning(win + 1)[:-1])
    pad = np.concatenate([np.zeros(win), x, np.zeros(2 * win)])
    out = np.zeros_like(pad)
    f = np.fft.rfftfreq(win, 1 / SR)
    for i in range(0, len(pad) - win, hop):
        out[i:i + win] += np.fft.irfft(np.fft.rfft(pad[i:i + win] * w) * response((i - win / 2) / SR, f), win) * w
    return out[win:win + len(x)] / 2.0


def ramp(t, a, b):
    """Smoothstep 0..1 between a and b."""
    u = np.clip((t - a) / max(b - a, 1e-6), 0, 1)
    return u * u * (3 - 2 * u)


def fade(x, a=0.003, r=0.03):
    n, m = max(1, int(a * SR)), max(1, int(r * SR))
    x = x.copy()
    x[:n] *= 0.5 - 0.5 * np.cos(np.pi * np.arange(n) / n)
    x[-m:] *= 0.5 + 0.5 * np.cos(np.pi * np.arange(1, m + 1) / m)
    return x


def add(buf, x, at, gain=1.0, wrap=False):
    """Adds a sound at second `at`. wrap: a tail past the end folds back to the start (loop)."""
    i = int(round(at * SR))
    if wrap:
        idx = (i + np.arange(len(x))) % len(buf)
        np.add.at(buf, idx, x * gain)
    else:
        n = min(len(x), len(buf) - i)
        if n > 0: buf[i:i + n] += x[:n] * gain


def noise(rng, n): return rng.standard_normal(n) * 0.3


# ---------- instruments ----------
def kalimba(f, vel=1.0, dur=1.8, bright=1.0, rng=None):
    t = tline(dur)
    k = (523.0 / f) ** 0.45
    y = np.sin(TAU * f * t + 0.9 * np.exp(-t / 0.03) * np.sin(TAU * f * t)) * np.exp(-t / (0.62 * k))
    y += 0.30 * np.sin(TAU * f * 1.0018 * t + 0.6) * np.exp(-t / (0.95 * k))         # gentle drift
    y += 0.13 * bright * np.sin(TAU * f * 2.0 * t) * np.exp(-t / (0.26 * k))
    if f * 5.95 < 15000: y += 0.17 * bright * np.sin(TAU * f * 5.95 * t) * np.exp(-t / (0.060 * k))
    rng = rng or np.random.default_rng(int(f))
    tick = spectral(noise(rng, int(0.03 * SR)), bell(2600, 0.7)) * np.exp(-np.arange(int(0.03 * SR)) / SR / 0.004)
    y[:len(tick)] += tick * 0.55 * bright
    y += 0.10 * np.sin(TAU * 190 * t) * np.exp(-t / 0.028)                              # wooden box
    return fade(y * vel, 0.0012, min(0.25, dur * 0.4))


def flute(f, dur, vel=1.0, slide=0.0, rng=None, vib=1.0):
    """slide: start a few semitones off the note, then glide in (ornament)."""
    rng = rng or np.random.default_rng(int(f * 7))
    t = tline(dur + 0.14)
    depth = ramp(t, 0.25, 0.8) * 0.20 * vib
    cents = slide * np.exp(-t / 0.045) + depth * np.sin(TAU * 5.1 * t) - 0.35 * np.exp(-t / 0.03)
    ph = TAU * np.cumsum(f * 2 ** (cents / 12)) / SR
    env = ramp(t, 0, 0.085) * (1 - ramp(t, dur - 0.03, dur + 0.13)) * (0.86 + 0.14 * np.sin(np.pi * np.clip(t / dur, 0, 1)))
    y = np.sin(ph) + 0.24 * np.sin(2 * ph + 0.4) + 0.13 * np.sin(3 * ph + 1.0) + 0.04 * np.sin(4 * ph)
    y *= 1 + 0.10 * depth / 0.2 * np.sin(TAU * 5.1 * t + 1.2)
    br = spectral(noise(rng, len(t)), lambda q: bell(f, 0.10)(q) + 0.5 * bell(2 * f, 0.10)(q) + 0.10 * bell(4200, 0.8)(q))
    chiff = spectral(noise(rng, len(t)), bell(f * 2.6, 0.35)) * np.exp(-t / 0.035)
    return (y * 0.8 + br * 1.1 + chiff * 0.5) * env * vel


def epiano(f, dur=2.4, vel=1.0):
    t = tline(dur)
    mod = 0.9 * vel * np.exp(-t / 0.28)
    y = np.sin(TAU * f * t + mod * np.sin(TAU * f * t)) * np.exp(-t / 1.1) + 0.25 * np.sin(TAU * 2 * f * t) * np.exp(-t / 0.5)
    y += 0.05 * np.sin(TAU * 7 * f * t) * np.exp(-t / 0.05) * (f * 7 < 12000)
    return fade(y * vel, 0.004, 0.4)


def pluck(f, dur=2.0, vel=1.0):
    """Soft nylon string: a harmonic series whose upper partials decay faster."""
    t = tline(dur)
    y = np.zeros_like(t)
    for h in range(1, 12):
        if f * h > 9000: break
        y += np.sin(TAU * f * h * (1 + 0.00012 * h * h) * t) * np.sin(np.pi * h * 0.21) / h ** 1.35 * np.exp(-t * (1.5 + 0.9 * h) * (f / 330) ** 0.4)
    return fade(y * vel, 0.0025, 0.3)


def bass(f, dur=1.2, vel=1.0):
    t = tline(dur)
    y = np.sin(TAU * f * t) + 0.42 * np.sin(TAU * 2 * f * t) * np.exp(-t / 0.6) + 0.18 * np.sin(TAU * 3 * f * t) * np.exp(-t / 0.3) + 0.06 * np.sin(TAU * 4 * f * t) * np.exp(-t / 0.2)
    return fade(np.tanh(y * 0.9) * np.exp(-t / 1.4) * vel, 0.012, 0.18)


def pad(f, dur, vel=1.0, air=0.5, seed=0):
    """Stereo (n, 2): several slightly detuned voices, decaying harmonics, slow attack."""
    t = tline(dur)
    rng = np.random.default_rng(seed + int(f * 13))
    out = np.zeros((len(t), 2))
    for v, cents in enumerate((-7, -2.5, 3, 7.5)):
        fr = f * 2 ** (cents / 1200)
        wob = TAU * fr * t + 0.35 * np.sin(TAU * rng.uniform(0.15, 0.4) * t + rng.uniform(0, 6))
        y = sum(np.sin(h * wob + rng.uniform(0, 6)) / h ** (2.4 - 0.9 * air) for h in range(1, 9) if fr * h < 7000)
        p = 0.22 + 0.56 * v / 3
        out[:, 0] += y * np.cos(p * np.pi / 2); out[:, 1] += y * np.sin(p * np.pi / 2)
    a = min(0.9, dur * 0.35)
    env = ramp(t, 0, a) * (1 - ramp(t, dur - a, dur))
    return out * env[:, None] * vel * 0.25


def woodblock(f=880, vel=1.0):
    t = tline(0.16)
    y = np.sin(TAU * f * t) * np.exp(-t / 0.022) + 0.45 * np.sin(TAU * f * 1.52 * t) * np.exp(-t / 0.012) + 0.2 * np.sin(TAU * f * 0.5 * t) * np.exp(-t / 0.03)
    return fade(y * vel, 0.0012, 0.04)


def shaker(rng, vel=1.0, dur=0.11, tone=6200):
    t = tline(dur)
    return fade(spectral(noise(rng, len(t)), bell(tone, 0.42)) * ramp(t, 0, dur * 0.28) * np.exp(-t / (dur * 0.35)) * vel * 3, 0.004, 0.02)


def kick(vel=1.0):
    t = tline(0.34)
    ph = TAU * np.cumsum(52 + 70 * np.exp(-t / 0.03)) / SR
    return fade(np.tanh(1.3 * np.sin(ph)) * np.exp(-t / 0.11) * vel, 0.002, 0.08)


def drum(f=190, vel=1.0, slap=0.0, rng=None):
    rng = rng or np.random.default_rng(3)
    t = tline(0.32)
    ph = TAU * np.cumsum(f * (1 + 0.22 * np.exp(-t / 0.025))) / SR
    y = np.sin(ph) * np.exp(-t / 0.085) + 0.35 * np.sin(1.59 * ph) * np.exp(-t / 0.04)
    y += slap * spectral(noise(rng, len(t)), bell(1500, 0.8)) * np.exp(-t / 0.02) * 2
    return fade(y * vel, 0.0015, 0.08)


# ---------- room, mastering, file ----------
def reverb(x, seconds=1.8, wet=0.25, circular=True, tone=4200, seed=5):
    """x mono or (n,2) -> (n,2)."""
    if x.ndim == 1: x = np.stack([x, x], 1)
    n = len(x) if circular else len(x) + int(seconds * SR)
    rng = np.random.default_rng(seed)
    m = min(int(seconds * SR), n)
    t = np.arange(m) / SR
    out = np.zeros((n, 2)); out[:len(x)] = x
    for ch in range(2):
        ir = rng.standard_normal(m) * np.exp(-6.9 * t / seconds) * ramp(t, 0.012, 0.03)
        ir = 0.5 * spectral(ir, lp(tone, 1)) + 0.5 * spectral(ir, lp(tone * 0.4, 1)) * ramp(t, 0, seconds * 0.4)
        ir = spectral(ir, hp(180, 1)); ir /= np.sqrt(np.sum(ir ** 2))
        src = x[:, ch] * 0.8 + x[:, 1 - ch] * 0.2
        out[:, ch] += wet * np.fft.irfft(np.fft.rfft(src, n) * np.fft.rfft(ir, n), n)
    return out


def resample(x, rate, circular):
    """Lowers the sample rate through FFT (the length must divide evenly for a loop)."""
    if rate == SR: return x
    n = len(x); m = n * rate / SR
    if circular: assert abs(m - round(m)) < 1e-6, "loop length is not a whole number"
    m = int(round(m))
    X = np.fft.rfft(x, axis=0)[:m // 2 + 1]
    taper = 1 - ramp(np.arange(len(X)) / len(X), 0.93, 1.0)
    return np.fft.irfft(X * (taper if x.ndim == 1 else taper[:, None]), m, axis=0) * (m / n)


def kweight(x, rate):
    """Approximate K-weighting (BS.1770): +4 dB high shelf and a low cut."""
    def r(f):
        shelf = 10 ** (4 / 20 * (1 / (1 + (1500 / np.maximum(f, 1)) ** 2)))
        return shelf / np.sqrt(1 + (38 / np.maximum(f, 1e-3)) ** 4)
    n = len(x)
    return np.fft.irfft(np.fft.rfft(x, axis=0) * (r(np.fft.rfftfreq(n, 1 / rate)) if x.ndim == 1 else r(np.fft.rfftfreq(n, 1 / rate))[:, None]), n, axis=0)


def lufs(x, rate):
    y = kweight(x, rate)
    if y.ndim == 1: y = np.stack([y, y], 1)
    w = int(0.4 * rate)
    if len(y) < w: y = np.pad(y, ((0, w - len(y)), (0, 0)))
    p = np.array([np.sum(np.mean(y[i:i + w] ** 2, 0)) for i in range(0, len(y) - w + 1, w // 4)])
    p = p[p > 10 ** ((-70 + 0.691) / 10)]
    if len(p) == 0: return -99.0
    p2 = p[p > p.mean() * 0.1]
    return -0.691 + 10 * np.log10(p2.mean())


def save(path, x, rate=SR, peak=None, target=None, circular=False):
    y = resample(np.asarray(x, float), rate, circular)
    y = y - (y.mean(0) if circular else 0)
    if target is not None: y *= 10 ** ((target - lufs(y, rate)) / 20)
    if peak is not None:
        p = np.abs(y).max()
        if target is None or p > 10 ** (peak / 20): y *= 10 ** (peak / 20) / p
    if not circular: y = np.concatenate([y[:-32], y[-32:] * np.linspace(1, 0, 32).reshape(-1, *([1] * (y.ndim - 1)))])
    assert np.abs(y).max() < 1.0, path
    d = np.random.default_rng(1).uniform(-0.5, 0.5, y.shape)
    pcm = np.clip(np.round(y * 32767 + d), -32768, 32767).astype('<i2')
    with wave.open(path, 'wb') as w:
        w.setnchannels(1 if y.ndim == 1 else 2); w.setsampwidth(2); w.setframerate(rate); w.writeframes(pcm.tobytes())


def load(path):
    with wave.open(path, 'rb') as w:
        x = np.frombuffer(w.readframes(w.getnframes()), '<i2').astype(float) / 32768
        return (x.reshape(-1, 2) if w.getnchannels() == 2 else x), w.getframerate()
