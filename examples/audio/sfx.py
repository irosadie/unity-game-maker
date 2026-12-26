"""Every sound effect of Example. Notes are always C pentatonic (C D E G A) so they fit any of the music."""
import os
import numpy as np
from synth import *

FISH = [67, 69, 72, 74, 76, 79, 81, 84, 86, 88, 91, 93, 96, 98, 100]


def bubbles(rng, n, count, lo=350, hi=1700, wrap=True, spread=None):
    """Small bubble: a short rising tone, the signature of water sounds."""
    y = np.zeros(n)
    for _ in range(count):
        f = np.exp(rng.uniform(np.log(lo), np.log(hi))); d = rng.uniform(0.012, 0.05) * (700 / f) ** 0.4
        t = tline(d * 4)
        b = np.sin(TAU * (f * t + f * rng.uniform(0.6, 3) * t * t)) * np.exp(-t / d) * ramp(t, 0, 0.0025)
        at = rng.uniform(0, n / SR) if spread is None else spread(rng)
        add(y, fade(b, 0.001, 0.005), at % (n / SR), rng.uniform(0.15, 1) ** 2, wrap)
    return y


def loop_noise(rng, n): return np.random.default_rng(rng.integers(1 << 30)).standard_normal(n) * 0.3
def lfo(n, cycles, phase=0.0): return np.sin(TAU * cycles * np.arange(n) / n + phase)


def water_loop(rng):
    n = 6 * SR
    body = spectral(loop_noise(rng, n), lambda f: bell(420, 1.0)(f) * 1.0 + 0.35 * bell(1300, 0.8)(f), True)
    hiss = spectral(loop_noise(rng, n), bell(4200, 0.75), True)
    slosh = spectral(loop_noise(rng, n), bell(750, 0.5), True)
    y = body * (1 + 0.18 * lfo(n, 7) + 0.12 * lfo(n, 11, 1)) + 0.42 * hiss * (1 + 0.30 * lfo(n, 5, 2) + 0.18 * lfo(n, 13))
    y += 0.8 * slosh * (0.5 + 0.5 * lfo(n, 4, 0.7)) ** 2
    return y + 0.10 * bubbles(rng, n, 420)


def wind_loop(rng):
    n = 8 * SR
    y = 0.9 * spectral(loop_noise(rng, n), bell(260, 0.9), True) * (1 + 0.25 * lfo(n, 3))
    for fc, cyc, ph, g in ((480, 2, 0, .55), (760, 3, 2, .40), (1150, 5, 4, .22), (1900, 4, 1, .10)):
        y += g * spectral(loop_noise(rng, n), bell(fc, 0.20), True) * (0.45 + 0.55 * (0.5 + 0.5 * lfo(n, cyc, ph)))
    return y + 0.10 * spectral(loop_noise(rng, n), bell(4500, 0.8), True)


def dive(rng):
    t = tline(1.25)
    def r(s, f):
        u = float(ramp(np.array(s), 0, 0.75)); c = 260 * 2 ** (u * 2.5)
        return bell(c, 0.42)(f) + 0.35 * bell(c * 2.1, 0.3)(f) * u + 0.10 * bell(5000, 0.7)(f) * u
    env = ramp(t, 0, 0.42) * np.exp(-np.maximum(0, t - 0.5) / 0.30)
    return fade(moving(noise(rng, len(t)), r) * env, 0.01, 0.2)


def takeoff(rng):
    """Water tearing away: a hiss falling off into the distance, droplets, leftover air."""
    t = tline(1.1)
    def r(s, f):
        u = float(ramp(np.array(s), 0.02, 0.6))
        return bell(3200 * 2 ** (-3.2 * u), 0.9 - 0.3 * u)(f)
    y = moving(noise(rng, len(t)), r) * ramp(t, 0, 0.02) * np.exp(-t / 0.23)
    y += 0.45 * spectral(noise(rng, len(t)), bell(600, 0.5)) * ramp(t, 0.05, 0.35) * np.exp(-np.maximum(0, t - 0.35) / 0.25)
    y += 0.20 * bubbles(rng, len(t), 34, 700, 2600, False, lambda g: 0.08 + g.exponential(0.22))
    return fade(y, 0.004, 0.2)


def fwoomp(rng):
    t = tline(0.95)
    def r(s, f):
        u = np.exp(-max(0.0, s - 0.06) / 0.10) * float(ramp(np.array(s), 0, 0.06))
        return bell(170 * 2 ** (2.0 * u), 0.75)(f) + 0.08 * u * bell(2400, 0.8)(f)
    y = 1.5 * moving(noise(rng, len(t)), r) * ramp(t, 0, 0.05) * np.exp(-np.maximum(0, t - 0.06) / 0.13)
    ph = TAU * np.cumsum(78 + 85 * ramp(t, 0, 0.09) - 60 * ramp(t, 0.1, 0.35)) / SR
    y += 0.62 * np.sin(ph) * ramp(t, 0, 0.035) * np.exp(-np.maximum(0, t - 0.05) / 0.10)
    y += 0.25 * np.sin(2 * ph) * ramp(t, 0, 0.03) * np.exp(-np.maximum(0, t - 0.04) / 0.07)
    flap = 0.5 + 0.5 * np.sin(TAU * np.cumsum(24 - 10 * t) / SR)
    y += 0.55 * spectral(noise(rng, len(t)), bell(900, 0.7)) * flap ** 3 * ramp(t, 0.10, 0.18) * np.exp(-np.maximum(0, t - 0.15) / 0.16)
    for i, m in enumerate((72, 79, 88)): add(y, kalimba(float(hz(m)), 0.07, 0.8, 0.5), 0.07 + 0.045 * i)
    return fade(y, 0.004, 0.2)


def swoop(rng):
    """Bloom: air opening up with a very soft rising sweep of notes."""
    t = tline(1.7)
    def r(s, f):
        u = float(ramp(np.array(s), 0, 0.5))
        return bell(1500 * 2 ** (-1.2 * u), 0.5)(f) + 0.25 * bell(5200, 0.6)(f) * (1 - u)
    y = moving(noise(rng, len(t)), r) * ramp(t, 0, 0.16) * np.exp(-np.maximum(0, t - 0.16) / 0.33)
    for i, m in enumerate((67, 72, 74, 76, 79, 84, 86, 88)): add(y, kalimba(float(hz(m)), 0.10 + 0.012 * i, 0.9, 0.5), 0.05 + 0.062 * i)
    return fade(y, 0.01, 0.3)


def swish(rng, dur, start=2600, drop=2.2, peak_at=0.10):
    t = tline(dur)
    def r(s, f):
        u = float(np.clip(s / dur, 0, 1)) ** 0.6
        return bell(start * 2 ** (-drop * u), 0.8)(f)
    return moving(noise(rng, len(t)), r) * ramp(t, 0, peak_at) * np.exp(-np.maximum(0, t - peak_at) / (dur * 0.26))


def land_smooth(rng, chord):
    y = 0.42 * swish(rng, 2.3, 3000, 1.8, 0.14)
    y += 0.05 * bubbles(rng, len(y), 30, 600, 2000, False, lambda g: 0.05 + g.exponential(0.4))
    t = tline(2.3)
    for i, m in enumerate(chord):
        f = float(hz(m))
        add(y, kalimba(f, 0.24, 2.0, 0.5) + 0.0, 0.012 * i)
        y += 0.075 * np.sin(TAU * f * t + i) * ramp(t, 0, 0.12) * np.exp(-t / 0.75)          # warm body
    return fade(y, 0.004, 0.5)


def land_okay(rng):
    t = tline(0.9)
    y = 0.75 * swish(rng, 0.9, 2400, 2.6, 0.02)
    ph = TAU * np.cumsum(70 + 90 * np.exp(-t / 0.03)) / SR
    y += 0.42 * np.sin(ph) * np.exp(-t / 0.07) + 0.16 * bubbles(rng, len(t), 40, 450, 1800, False, lambda g: 0.03 + g.exponential(0.17))
    add(y, kalimba(float(hz(67)), 0.12, 0.8, 0.4), 0.01); add(y, kalimba(float(hz(72)), 0.10, 0.8, 0.4), 0.03)
    return fade(y, 0.003, 0.2)


def splash(rng, big=1.0):
    """'Splash': a thud, a rising curtain of water, then falling droplets."""
    t = tline(1.9)
    ph = TAU * np.cumsum(46 + 130 * np.exp(-t / 0.045)) / SR
    y = 0.95 * np.tanh(1.5 * np.sin(ph)) * np.exp(-t / 0.12)
    def r(s, f):
        u = np.exp(-max(0.0, s) / 0.22)
        return bell(520 + 2600 * u, 1.15)(f) + 0.35 * bell(300, 0.7)(f)
    y += 1.5 * moving(noise(rng, len(t)), r) * ramp(t, 0, 0.012) * (0.65 * np.exp(-t / 0.10) + 0.55 * ramp(t, 0.05, 0.16) * np.exp(-np.maximum(0, t - 0.16) / 0.30))
    y += 0.34 * bubbles(rng, len(t), int(130 * big), 260, 1500, False, lambda g: 0.05 + g.exponential(0.30))
    y += 0.12 * bubbles(rng, len(t), int(70 * big), 1500, 4200, False, lambda g: 0.45 + g.exponential(0.35))
    return fade(np.tanh(y * 0.9), 0.002, 0.4)


def ground(rng):
    """Grass and leaves."""
    t = tline(0.75); y = np.zeros(len(t))
    for _ in range(46):
        d = rng.uniform(0.012, 0.05); g = tline(d)
        add(y, fade(spectral(noise(rng, len(g)), bell(rng.uniform(1800, 5200), 0.4)), 0.003, d * 0.5), rng.exponential(0.14), rng.uniform(0.2, 1) * 1.4)
    ph = TAU * np.cumsum(80 + 70 * np.exp(-t / 0.03)) / SR
    return fade(y + 0.5 * np.sin(ph) * np.exp(-t / 0.05), 0.002, 0.15)


def fur_shake(rng):
    t = tline(0.7)
    am = (0.5 + 0.5 * np.sin(TAU * 15 * t)) ** 2
    y = spectral(noise(rng, len(t)), lambda f: bell(1300, 0.8)(f) + 0.3 * bell(4200, 0.6)(f)) * am * ramp(t, 0, 0.08) * (1 - ramp(t, 0.35, 0.7))
    return fade(y + 0.10 * bubbles(rng, len(t), 26, 1400, 3600, False, lambda g: g.uniform(0.05, 0.6)), 0.005, 0.1)


# ---------- cat voices ----------
def curve(t, pts):
    x, y = zip(*pts); u = np.interp(t, x, y)
    k = np.hanning(int(0.03 * SR) | 1); k /= k.sum()
    return np.convolve(np.pad(u, len(k) // 2, mode='edge'), k, 'valid')


def voice(rng, dur, f0, formants, amp, breath=0.05, trill=None, tilt=0.8):
    """Additive glottal source, each harmonic multiplied by a moving formant response."""
    t = tline(dur)
    f = curve(t, f0) * (1 + 0.006 * np.interp(t, np.linspace(0, dur, 24), rng.standard_normal(24)))
    if trill is not None: f = f * (1 + 0.035 * trill(t))
    ph = TAU * np.cumsum(f) / SR
    F = [(curve(t, fc), bw, g) for fc, bw, g in formants]
    y = np.zeros(len(t))
    def resp(q): return sum(g / np.sqrt((1 - (q / fc) ** 2) ** 2 + (q * bw / fc ** 2) ** 2) * bw / fc for fc, bw, g in F)
    for h in range(1, 26):
        q = f * h
        y += np.sin(h * ph + 0.3 * h) / h ** tilt * resp(q) * (1 - ramp(q, 9000, 12500))
    br = spectral(noise(rng, len(t)), bell(3200, 0.8))
    y = y / np.abs(y).max() + breath * br / np.abs(br).max()
    y *= curve(t, amp)
    if trill is not None: y *= 0.55 + 0.45 * trill(t + 0.004)
    return fade(y, 0.012, 0.05)


def meow(rng, pitch=1.0, dur=0.62):
    d = dur
    return voice(rng, d,
        [(0, 470 * pitch), (0.16 * d, 640 * pitch), (0.42 * d, 745 * pitch), (0.75 * d, 610 * pitch), (d, 430 * pitch)],
        [([(0, 420), (0.12 * d, 520), (0.42 * d, 1080), (0.7 * d, 880), (d, 520)], 170, 1.0),
         ([(0, 2100), (0.15 * d, 2650), (0.45 * d, 1900), (0.75 * d, 1350), (d, 1050)], 260, 0.75),
         ([(0, 3500), (0.4 * d, 3500), (d, 3000)], 420, 0.40), ([(0, 5200), (d, 4800)], 700, 0.15)],
        [(0, 0.0), (0.07 * d, 0.32), (0.16 * d, 0.55), (0.38 * d, 1.0), (0.65 * d, 0.75), (0.9 * d, 0.25), (d, 0)])


def mrrp(rng, pitch=1.0, dur=0.40, end=1.55):
    d = dur
    tr = lambda t: np.sin(TAU * 27 * t) * (1 - ramp(t, d * 0.45, d * 0.68))
    return voice(rng, d,
        [(0, 330 * pitch), (0.5 * d, 400 * pitch), (0.8 * d, 400 * end * pitch), (d, 430 * end * pitch)],
        [([(0, 430), (0.5 * d, 560), (0.82 * d, 800), (d, 520)], 170, 1.0),
         ([(0, 1500), (0.5 * d, 1800), (d, 2300)], 280, 0.6), ([(0, 3300), (d, 3600)], 450, 0.3)],
        [(0, 0), (0.10 * d, 0.7), (0.5 * d, 0.75), (0.78 * d, 1.0), (0.93 * d, 0.5), (d, 0)], 0.05, tr, 0.95)


# ---------- notes ----------
def kitten(rng):
    y = np.zeros(int(2.4 * SR))
    for i, (m, at) in enumerate(((76, 0), (79, .10), (84, .20), (88, .34), (91, .34), (96, .50))): add(y, kalimba(float(hz(m)), 0.30, 1.8), at)
    add(y, mrrp(rng, 1.55, 0.30), 0.28, 0.22)
    add(y, meow(rng, 1.65, 0.42), 0.66, 0.34)
    return fade(y, 0.002, 0.3)


def combo(rng):
    y = np.zeros(int(1.2 * SR))
    for i, m in enumerate((79, 84, 91)): add(y, kalimba(float(hz(m)), 0.30, 1.0, 0.8), 0.055 * i)
    add(y, spectral(noise(rng, int(0.5 * SR)), bell(7000, 0.4)) * np.exp(-tline(0.5) / 0.12) * ramp(tline(0.5), 0, 0.06), 0.02, 0.10)
    return fade(y, 0.002, 0.25)


def tick(rng):
    y = np.zeros(int(0.22 * SR))
    add(y, woodblock(1046.5, 0.6), 0); add(y, kalimba(float(hz(84)), 0.20, 0.2, 0.6), 0.004)
    return y


def complete(rng):
    y = np.zeros(int(5.2 * SR)); b = 60 / 84 / 2
    for m, at, v in ((72, 0, .30), (76, 1, .30), (79, 2, .32), (84, 3, .34), (81, 4, .28), (84, 5, .30), (88, 6, .38)): add(y, kalimba(float(hz(m)), v, 1.9), at * b * 0.72)
    end = 6 * b * 0.72
    for i, m in enumerate((48, 60, 67, 72, 74, 79)): add(y, epiano(float(hz(m)), 2.8, 0.13), end + 0.018 * i)
    for m, at, d, s in ((79, 0.0, 0.42, -2), (81, 0.42, 0.22, 0), (84, 0.64, 1.7, -3)): add(y, flute(float(hz(m)), d, 0.17, s), end + at)
    for i, m in enumerate((91, 96, 100)): add(y, kalimba(float(hz(m)), 0.10, 1.4, 0.6), end + 0.45 + 0.09 * i)
    return fade(reverb(y, 1.6, 0.22, False).mean(1)[:int(4.6 * SR)], 0.002, 0.8)


def package(rng):
    """Paper opening, a 'pop', then small happy sparkles."""
    y = np.zeros(int(1.9 * SR))
    for _ in range(40):
        d = rng.uniform(0.006, 0.03)
        add(y, fade(spectral(noise(rng, int(d * SR) + 64), bell(rng.uniform(2200, 6000), 0.5)), 0.001, d * 0.5), rng.uniform(0, 0.42), rng.uniform(0.2, 0.9))
    t = tline(0.12); add(y, np.sin(TAU * np.cumsum(320 + 900 * ramp(t, 0, 0.06)) / SR) * np.exp(-t / 0.035) * ramp(t, 0, 0.004), 0.46, 0.55)
    for i, m in enumerate((84, 88, 91, 96, 93, 100)): add(y, kalimba(float(hz(m)), 0.20, 1.2, 0.8), 0.50 + 0.075 * i)
    return fade(y, 0.003, 0.3)


def build(out):
    R = np.random.default_rng
    def s(name, x, target, peak=-2.0, rate=SR, loop=False): save(os.path.join(out, name + '.wav'), x, rate, peak, target, loop)
    s('water_loop', water_loop(R(1)), -20, -3, 44100, True)
    s('wind_loop', wind_loop(R(2)), -20, -3, 22050, True)
    s('dive', dive(R(3)), -19); s('takeoff', takeoff(R(4)), -18); s('canopy', fwoomp(R(5)), -15); s('swoop', swoop(R(6)), -20)
    for i, c in enumerate(((60, 67, 72, 74, 76), (57, 64, 67, 72, 76), (55, 62, 67, 69, 76))): s(f'land_smooth_{i}', land_smooth(R(10 + i), c), -16)
    s('land_okay', land_okay(R(20)), -16); s('land_ground', ground(R(21)), -19)
    s('splash_0', splash(R(22)), -13); s('splash_1', splash(R(23), 1.3), -13); s('fur_shake', fur_shake(R(24)), -22)
    for i, m in enumerate(FISH): s(f'fish_{i:02d}', kalimba(float(hz(m)), 1.0, 1.1), -17.5, -5)
    s('meow_0', meow(R(30)), -17); s('meow_1', meow(R(31), 1.14, 0.50), -17); s('meow_2', meow(R(32), 0.9, 0.78), -17)
    s('mrrp_0', mrrp(R(33)), -17); s('mrrp_1', mrrp(R(34), 1.16, 0.34, 1.7), -17); s('mrrp_2', mrrp(R(35), 0.92, 0.46, 1.4), -17)
    s('kitten', kitten(R(40)), -16); s('combo', combo(R(41)), -20); s('tick', tick(R(42)), -24); s('complete', complete(R(43)), -15); s('package', package(R(44)), -18)
