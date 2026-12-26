"""Musik adaptif: tiga stem per dunia. 84 BPM, 4/4. Dasar 8 birama, ritme 4 birama, melodi 16 birama:
panjangnya kelipatan bulat, jadi selalu sejajar bila dimulai pada saat yang sama."""
import os
import numpy as np
from synth import *

BPM = 84
BEAT = 60 / BPM
RATE = 22050


def bars(n): return np.zeros(int(round(n * 4 * BEAT * SR)))


# Suara akor: (bas, [nada bantal]). Pentatonik C ditambah F di bas/bantal, tidak pernah berbenturan dengan nada ikan.
C9, C_E, AM7, FM7, FM9, G6, GS, DM7 = (36, [55, 60, 62, 64]), (40, [55, 60, 62, 67]), (33, [55, 57, 60, 64]), (41, [53, 57, 60, 64]), (41, [57, 60, 64, 67]), (43, [55, 59, 62, 64]), (43, [55, 60, 62, 67]), (38, [53, 57, 60, 62])


def warm(x, drive=1.15, tone=8500):
    """Hangat seperti pita: jenuh lembut dan puncak diredam."""
    y = np.tanh(x * drive) / drive
    return np.stack([spectral(y[:, c], lambda f: lp(tone, 1)(f) * hp(32, 2)(f), True) for c in range(2)], 1)


def add2(buf, x, at, gain=1.0, pan=0.0):
    a = (pan + 1) * np.pi / 4
    add(buf[:, 0], x, at, gain * np.cos(a) * 1.414, True); add(buf[:, 1], x, at, gain * np.sin(a) * 1.414, True)


def human(rng, amount=0.006): return float(rng.normal(0, amount))


def base(chords, air, pulse, seed, swing=0.0, bass_pat=((0, 1.6, 1.0), (2.5, 1.0, 0.65))):
    n = bars(8); buf = np.zeros((len(n), 2)); rng = np.random.default_rng(seed)
    bar = 4 * BEAT
    for i, (root, notes) in enumerate(chords):
        for m in notes:
            p = pad(float(hz(m)), bar * 1.32, 0.115, air, seed + i)
            for c in range(2): add(buf[:, c], p[:, c], i * bar - 0.25, 1.0, True)
        for at, d, v in bass_pat: add2(buf, bass(float(hz(root + (12 if root < 38 else 0))), d * BEAT * 1.15, 0.17 * v), i * bar + at * BEAT + human(rng, .003) + .006)
        add2(buf, bass(float(hz(root)), 2 * BEAT, 0.07), i * bar + .006)
        if pulse == 'epiano':
            pat = [0, 2, 1, 3, 2, 1, 3, 2]
            for k, idx in enumerate(pat):
                at = k * 0.5 + (swing if k % 2 else 0)
                add2(buf, epiano(float(hz(notes[idx] + (12 if k in (3, 6) else 0))), 1.6, 0.052 * (1.25 if k % 4 == 0 else 0.8) * rng.uniform(0.85, 1.1)), i * bar + at * BEAT + human(rng), 1, 0.35 * np.sin(k * 1.7))
        elif pulse == 'bell':
            for k, idx in enumerate((0, 1, 2, 3)):
                add2(buf, epiano(float(hz(notes[idx] + 12)), 2.6, 0.040 * rng.uniform(.8, 1.1)), i * bar + (k * 0.75) * BEAT + human(rng), 1, -0.5 + k / 3)
        elif pulse == 'pluck':
            pat = [0, 1, 2, 3, 2, 1, 2, 1]
            for k, idx in enumerate(pat):
                add2(buf, pluck(float(hz(notes[idx])), 1.7, 0.16 * (1.2 if k % 4 == 0 else 0.8) * rng.uniform(.85, 1.1)), i * bar + (k * 0.5 + (swing if k % 2 else 0)) * BEAT + human(rng), 1, 0.25)
    return warm(reverb(buf, 2.2, 0.28, True, 3200, seed), 1.1, 5200)


def rhythm(kind, seed):
    n = bars(4); buf = np.zeros((len(n), 2)); rng = np.random.default_rng(seed); bar = 4 * BEAT
    for i in range(4):
        b = i * bar
        def hit(x, at, g=1.0, pan=0.0, sw=0.0): add2(buf, x, b + (at + sw) * BEAT + max(-.004, human(rng, .004)) + .005, g, pan)
        if kind == 'river':
            for k in range(8): hit(shaker(rng, 0.13 if k % 2 else 0.075, 0.12), k * 0.5, 1, 0.35)
            for at, f, v in ((0.5, 880, .16), (1.5, 1175, .13), (2.75, 880, .12), (3.5, 1175, .15)): hit(woodblock(f, v), at, 1, -0.3)
            for at, v in ((0, .30), (2.5, .24)): hit(kick(v), at)
            for at, v in ((1, .13), (3, .15)) + (((3.75, .09),) if i % 2 else ()): hit(kendang(200, v, .25, rng), at, 1, 0.12)
        elif kind == 'cloud':
            for k in range(8): hit(shaker(rng, 0.07 if k % 2 else 0.040, 0.20, 7400), k * 0.5, 1, 0.45 * (-1) ** k)
            for at, f, v in ((1.5, 1318.5, .085), (3, 1046.5, .085)) + (((3.5, 1568, .06),) if i % 2 else ()): hit(woodblock(f, v), at, 1, -0.4)
            hit(kick(.24), 0)
            if i % 2: hit(kick(.14), 2.75)
            hit(kendang(165, .08, .1, rng), 2, 1, 0.2)
        elif kind == 'dusk':
            sw = 0.09
            for k in range(8): hit(shaker(rng, 0.12 if k % 2 else 0.06, 0.14, 5400), k * 0.5, 1, 0.3, sw if k % 2 else 0)
            for at, v in ((0, .34), (1.5, .20), (2.5, .26)): hit(kick(v), at, 1, 0, sw if at % 1 else 0)
            for at, f, v, s in ((1, 215, .19, .4), (1.75, 160, .10, 0), (3, 215, .21, .45), (3.5, 160, .13, 0)): hit(kendang(f, v, s, rng), at, 1, -0.2)
            for at, f, v in ((0.5, 740, .10), (2, 988, .09), (3.75, 740, .07)): hit(woodblock(f, v), at, 1, 0.4)
    return warm(reverb(buf, 0.9, 0.12, True, 3800, seed), 1.1, 9000)


# ---------- melodi: (birama, ketukan, midi, keras[, lama untuk suling, luncur]) ----------
K1 = [(1,0,76,1),(1,1,79,.8),(1,1.5,81,.9),(1,2.5,79,.8), (2,0,84,1),(2,1,81,.8),(2,1.5,79,.9),(2,3,76,.7),
      (3,0,81,1),(3,1,79,.8),(3,1.5,76,.9),(3,2.5,72,.8), (4,0,74,1),(4,1,76,.7),(4,1.5,74,.8),(4,3,67,.7),
      (5,0,76,1),(5,1,79,.8),(5,1.5,81,.9),(5,2.5,84,.9), (6,0,86,1),(6,1,84,.8),(6,1.5,81,.9),(6,3,79,.8),
      (7,0,74,1),(7,1,76,.8),(7,1.5,79,.9),(7,2.5,81,.8), (8,0,79,1),(8,.5,74,.5),(8,1,72,.5),(8,2,74,.8),
      (9,1.5,72,.4),(9,3.5,76,.4),(10,1.5,76,.4),(10,2.5,72,.4),(11,1.5,72,.4),(11,3.5,69,.4),(12,2.5,74,.4),(12,3,76,.4),(12,3.5,79,.45),
      (13,1.5,76,.45),(13,3.5,79,.45),(14,2.5,76,.45),(14,3.5,72,.4),(15,2.5,81,.45),(15,3,79,.4),(16,2,74,.6),(16,2.5,76,.6),(16,3,79,.7),(16,3.5,74,.5)]
S1 = [(9,0,79,1,1.9,-2),(9,2,81,.9,.95,0),(9,3,84,1,.95,0),(10,0,81,1,2.7,0),(10,3,79,.8,.9,0),(11,0,76,1,1.9,-2),(11,2,79,.9,.95,0),(11,3,81,.9,.9,0),(12,0,79,1,2.4,0),
      (13,0,84,1,1.9,-3),(13,2,86,.95,.95,0),(13,3,84,.9,.9,0),(14,0,81,1,1.9,0),(14,2,79,.9,1.8,0),(15,0,74,1,1.4,0),(15,1.5,76,.8,.45,0),(15,2,79,1,1.8,-2),(16,0,74,1,1.7,0)]
K2 = [(1,0,84,.8),(1,1.5,79,.6),(1,3,76,.5),(2,.5,81,.7),(2,2,79,.6),(3,0,88,.8),(3,1.5,84,.6),(3,3,79,.5),(4,.5,81,.7),(4,2,76,.6),(4,3.5,79,.4),
      (5,0,84,.8),(5,1.5,88,.6),(5,3,84,.5),(6,.5,86,.7),(6,2,83+3,.0),(6,2.5,79,.6),(7,0,81,.8),(7,1.5,84,.6),(7,3,88,.5),(8,.5,86,.7),(8,2,79,.6),
      (9,3,88,.35),(10,1.5,84,.35),(11,3,91,.35),(12,2,88,.35),(12,3.5,84,.3),(13,3,88,.35),(14,1.5,91,.35),(14,3,86,.3),(15,2.5,84,.35),(16,1,86,.4),(16,2,79,.4),(16,3,81,.4)]
S2 = [(2,2.5,72,.5,1.4,-2),(4,2.5,72,.5,1.4,0),(8,2.5,74,.6,1.4,0),(9,0,76,.9,2.8,-2),(9,3,79,.8,.95,0),(10,0,81,1,3.4,0),(11,0,84,1,2.3,-3),(11,2.5,81,.8,.7,0),(11,3.25,79,.8,.7,0),(12,0,76,.9,3.0,0),
      (13,0,81,.9,1.9,-2),(13,2,84,.95,1.9,0),(14,0,86,1,2.8,-2),(14,3,84,.8,.9,0),(15,0,81,.9,1.9,0),(15,2,79,.85,1.8,0),(16,0,74,.9,3.0,-2)]
K3 = [(1,0,69,1),(1,.5,72,.7),(1,1.5,76,.9),(1,2.5,74,.7),(1,3,72,.8),(2,0,69,.9),(2,1.5,72,.8),(2,2.5,69,.6),(3,0,67,1),(3,.5,72,.7),(3,1.5,76,.9),(3,2.5,79,.8),(3,3,76,.7),(4,0,74,.9),(4,1.5,72,.7),(4,2,74,.8),
      (5,0,74,1),(5,.5,77-1,.7),(5,1.5,79,.9),(5,2.5,81,.8),(5,3,79,.7),(6,0,76,.9),(6,1.5,72,.8),(6,2.5,69,.7),(7,0,72,1),(7,.5,76,.7),(7,1.5,79,.9),(7,2.5,76,.7),(8,0,74,.9),(8,1.5,67,.7),(8,2.5,69,.7),(8,3.5,72,.6),
      (9,1.5,69,.45),(9,2.5,72,.4),(10,1.5,69,.45),(10,3,64,.4),(11,1.5,72,.45),(11,2.5,67,.4),(12,1.5,74,.45),(12,3,67,.4),(13,1.5,74,.45),(13,2.5,69,.4),(14,1.5,72,.45),(14,3,69,.4),(15,1.5,76,.45),(15,2.5,72,.4),(16,2,74,.6),(16,2.5,72,.6),(16,3.5,67,.5)]
S3 = [(9,0,76,1,1.4,-2),(9,1.5,79,.8,.45,0),(9,2,81,1,1.9,0),(10,0,79,.9,1.4,0),(10,1.5,76,.8,.45,0),(10,2,72,.9,1.9,0),(11,0,76,1,1.9,-2),(11,2,79,.9,.9,0),(11,3,84,1,.95,0),(12,0,86,1,1.4,-2),(12,1.5,84,.8,.45,0),(12,2,79,.9,1.8,0),
      (13,0,81,1,2.4,-2),(13,2.5,79,.8,.45,0),(13,3,76,.8,.9,0),(14,0,79,.9,1.4,0),(14,1.5,76,.8,.45,0),(14,2,72,.9,1.8,0),(15,0,74,.9,.9,0),(15,1,76,.8,.9,0),(15,2,79,.95,1.8,0),(16,0,74,1,1.8,-2)]
KH = [(1,0,79,.9),(1,1.5,76,.7),(1,2.5,74,.6),(1,3,72,.7),(2,0,76,.8),(2,2,72,.6),(3,0,81,.9),(3,1.5,79,.7),(3,2.5,76,.6),(3,3,72,.7),(4,0,74,.8),(4,2,79,.6),
      (5,0,79,.9),(5,1.5,84,.8),(5,2.5,81,.6),(5,3,79,.7),(6,0,81,.8),(6,2,76,.6),(7,0,74,.9),(7,1.5,76,.7),(7,2.5,79,.6),(7,3,76,.7),(8,0,74,.8),(8,2,72,.5),
      (9,0,84,.8),(9,2,79,.6),(10,1,81,.7),(10,3,76,.5),(11,0,84,.8),(11,2,76,.6),(12,1,79,.7),(12,3,74,.5),(13,0,76,.8),(13,1.5,79,.7),(13,3,84,.6),(14,0,81,.8),(14,2,79,.6),(15,0,76,.8),(15,1.5,74,.7),(15,3,72,.6),(16,0,74,.8),(16,2,67,.5)]


def melody(kal, sul, seed, swing=0.0, echo=0.0, sul_gain=0.20, kal_gain=0.26, bright=0.9):
    n = bars(16); wet = np.zeros(len(n)); rng = np.random.default_rng(seed); bar = 4 * BEAT
    sw = lambda b: swing if abs(b % 1 - 0.5) < 0.01 else 0
    for b, at, m, v in kal:
        if v <= 0: continue
        t0 = (b - 1) * bar + (at + sw(at)) * BEAT + human(rng) + .012
        x = kalimba(float(hz(m)), kal_gain * v * rng.uniform(.9, 1.06), 2.0, bright * (.6 + .5 * v))
        add(wet, x, t0, 1, True)
        for k in range(1, 4 if echo else 1): add(wet, spectral(x, lp(2600 / k)), t0 + 0.75 * k * BEAT, echo ** k, True)
    for b, at, m, v, d, s in sul:
        add(wet, suling(float(hz(m)), d * BEAT, sul_gain * v, s, np.random.default_rng(seed + b * 40 + int(at * 4))), (b - 1) * bar + (at + sw(at)) * BEAT + .004, 1, True)
    return warm(reverb(wet, 2.0, 0.26, True, 4200, seed), 1.1, 8200).mean(1)


def build(out):
    def s(name, x, target): save(os.path.join(out, name + '.wav'), x, RATE, -3, target, True)
    s('w1_base', base([C9, AM7, FM7, GS, C_E, AM7, DM7, GS], .45, 'epiano', 11), -22)
    s('w1_rhythm', rhythm('river', 12), -25); s('w1_melody', melody(K1, S1, 13), -22)
    s('w2_base', base([FM9, FM9, C_E, AM7, FM9, G6, AM7, GS], .85, 'bell', 21, 0, ((0, 3.2, .9),)), -22)
    s('w2_rhythm', rhythm('cloud', 22), -27); s('w2_melody', melody(K2, S2, 23, 0, .42, .19, .22, .8), -22.5)
    s('w3_base', base([AM7, FM9, C9, GS, DM7, AM7, FM9, GS], .25, 'pluck', 31, .09, ((0, 1.3, 1), (1.59, .8, .6), (2.59, 1.2, .8))), -22)
    s('w3_rhythm', rhythm('dusk', 32), -24.5); s('w3_melody', melody(K3, S3, 33, .09, 0, .20, .28, .7), -22)
    h = base([C9, FM9, AM7, GS, C_E, FM9, DM7, GS], .35, 'pluck', 41, 0, ((0, 2.6, .8),))
    m = melody(KH, [], 43, 0, .25, .2, .26, .6)
    s('home', np.concatenate([h, h]) * .8 + m[:, None], -21)
