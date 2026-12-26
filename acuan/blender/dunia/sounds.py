"""Synthesises every sound of the game, so all of them are ours."""
import os, wave
import numpy as np
SR = 44100; R = np.random.default_rng(5)
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../Assets/_Project/Audio/Sfx")
T = lambda s: np.arange(int(s*SR))/SR


def save(name, x, peak=0.85):
    x = x/np.max(np.abs(x))*peak
    with wave.open(f"{OUT}/{name}.wav", "wb") as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((x*32767).astype("<i2").tobytes())


def band(x, lo, hi, soft=0.3):
    """Smooth band-pass on a circular signal, so loops stay seamless."""
    f = np.fft.rfftfreq(len(x), 1/SR); l = np.log2(np.maximum(f, 1)); g = 1/(1+np.exp(-(l-np.log2(lo))/soft*3))/(1+np.exp((l-np.log2(hi))/soft*3))
    return np.fft.irfft(np.fft.rfft(x)*g, len(x))


def engine():
    """Small four-cylinder engine at 1500 rpm: 50 firings per second."""
    n = 100; per = SR//50; x = np.zeros(n*per); t = np.arange(per*3)/SR; level = [1.0, 0.86, 0.94, 0.80]
    for k in range(n):
        jitter = int(R.normal(0, per*0.012)); a = level[k % 4]*(1+R.normal(0, 0.05))
        pulse = np.exp(-t*95)*np.sin(2*np.pi*74*t+0.4)+0.55*np.exp(-t*160)*np.sin(2*np.pi*168*t)+0.28*np.exp(-t*240)*np.sin(2*np.pi*395*t)+0.16*np.exp(-t*300)*R.normal(size=len(t))
        x[(k*per+jitter+np.arange(len(t))) % len(x)] += a*pulse
    tt = np.arange(len(x))/SR; x += 0.10*np.sin(2*np.pi*50*tt)+0.07*np.sin(2*np.pi*25*tt); clatter = band(R.normal(size=len(x)), 1400, 4200)*(0.5+0.5*np.sin(2*np.pi*50*tt))**4
    save("Engine_Loop", np.tanh(band(x, 32, 2600)*1.5)+0.10*clatter/np.std(clatter)*0.3)


def tyres():
    n = SR*4; low, mid = band(R.normal(size=n), 60, 380), band(R.normal(size=n), 500, 2400); grit = np.zeros(n)
    for _ in range(900): p, l = R.integers(n), R.integers(60, 260); grit[(p+np.arange(l)) % n] += R.normal(size=l)*np.exp(-np.arange(l)/l*5)*R.uniform(.2, 1)
    save("Tyres_Loop", low/np.std(low)+0.35*mid/np.std(mid)+0.5*band(grit, 700, 5000)/np.std(grit)*0.6, 0.8)


def turbo():
    n = SR*2; t = np.arange(n)/SR; w = band(R.normal(size=n), 700, 5200); w /= np.std(w); hiss = band(R.normal(size=n), 90, 300); save("Turbo_Loop", w*0.7+hiss/np.std(hiss)*0.9+0.5*np.sin(2*np.pi*1180*t)*0.5)


def ambience():
    n = SR*24; wind = band(R.normal(size=n), 90, 700); wind /= np.std(wind); t = np.arange(n)/SR; x = wind*0.10*(1+0.5*np.sin(2*np.pi*t/12)+0.3*np.sin(2*np.pi*t/8+1))
    leaves = band(R.normal(size=n), 2500, 7000); x += leaves/np.std(leaves)*0.018*(1+0.6*np.sin(2*np.pi*t/6)); insects = np.sin(2*np.pi*4650*t)*(np.sin(2*np.pi*17*t) > 0.2)*(0.5+0.5*np.sin(2*np.pi*t/4)); x += band(insects, 3500, 6000)*0.014

    def put(at, s, g): i = (int(at*SR)+np.arange(len(s))) % n; x[i] += s*g

    def chirp(f0, f1, d, bend=0.0): u = T(d)/d; f = f0+(f1-f0)*u+bend*np.sin(np.pi*u); return np.sin(2*np.pi*np.cumsum(f)/SR)*np.sin(np.pi*u)**0.8
    for _ in range(17):  # Several small birds calling in phrases.
        at, base, g, kind = R.uniform(0, 24), R.uniform(2300, 4300), R.uniform(.05, .16), R.integers(3)
        for k in range(R.integers(3, 8)):
            if kind == 0: put(at+k*0.13, chirp(base, base*1.22, .07), g)
            elif kind == 1: put(at+k*0.24, chirp(base*1.15, base*0.85, .16, 300), g)
            else: put(at+k*0.09, chirp(base*(1+.05*(k % 2)), base, .05), g*.8)
    for at in (3.0, 9.5, 17.0):  # Spotted dove.
        for k, d in enumerate((.22, .16, .42)): put(at+k*.34, chirp(560, 520, d, 60), .15)
    for at in (13.0,):  # A rooster far away.
        for k, (a, b, d) in enumerate(((620, 760, .16), (800, 930, .18), (880, 1000, .24), (1050, 640, .75))): s = chirp(a, b, d, 80); put(at+[0, .2, .42, .7][k], np.tanh(s*2.5)*np.linspace(1, .5, len(s)), .045)
    save("Village_Loop", x, 0.7)


def modes(f, d, partials, strike=0.02): t = T(d); return sum(a*np.exp(-t*q)*np.sin(2*np.pi*f*r*t+R.uniform(0, 6)) for r, a, q in partials)+strike*R.normal(size=len(t))*np.exp(-t*300)


def one_shots():
    c = np.concatenate([modes(1568, .07, [(1, 1, 8), (2.01, .4, 14)]), modes(2093, .55, [(1, 1, 7), (2.0, .45, 11), (3.01, .2, 18)])]); save("Coin", c*np.minimum(1, np.arange(len(c))/60), 0.7)
    for k in range(3):  # Stainless trays hitting the road.
        x = np.zeros(int(SR*1.1)); f = [640, 780, 560][k]
        for h, (at, g) in enumerate(((0, 1), (.13, .6), (.24, .42), (.31, .3), (.36, .2), (.40, .12))):
            s = modes(f*R.uniform(.96, 1.05), .5, [(1, .8, 13), (1.58, .9, 16), (2.31, .8, 20), (3.17, .7, 24), (4.42, .5, 30), (5.9, .4, 38)], .5); i = int(at*SR); x[i:i+len(s)] += s[:len(x)-i]*g
        save(f"Tray_{k+1}", x)
    n = SR*1; t = np.arange(n)/SR; h = sum(np.sin(2*np.pi*f*k*t)/k**0.9 for f in (415, 523) for k in range(1, 9)); save("Horn_Loop", np.tanh(h*0.7), 0.6)
    u = T(.6); f = 300+1500*(u/.6)**2; w = np.sin(2*np.pi*np.cumsum(f)/SR)*np.exp(-u*2)+0.5*band(R.normal(size=len(u)), 800, 6000)*(u/.6); save("Turbo_Pickup", w*np.minimum(1, (0.6-u)*20), 0.7)
    bar = lambda f, d=1.4: modes(f, d, [(1, 1, 3.2), (2.76, .35, 7), (5.4, .15, 14), (1.004, .6, 3.0)], .05)

    def tune(notes, total):
        x = np.zeros(int(SR*total))
        for at, f, g in notes: s = bar(f); i = int(at*SR); m = min(len(s), len(x)-i); x[i:i+m] += s[:m]*g
        return x
    # Metallophone in slendro-like steps.
    save("Success", tune([(0, 523, .8), (.14, 602, .8), (.28, 693, .8), (.42, 802, .9), (.60, 1046, 1), (.60, 523, .6), (.84, 802, .6), (.98, 1046, 1), (.98, 693, .6)], 2.6)); save("Failure", tune([(0, 602, .8), (.24, 523, .8), (.48, 451, .8), (.80, 347, 1), (.80, 173, .6)], 2.4))


def horns():
    """The horns sold in the garage. Each is a seamless loop, held for as long as the button."""
    def blast(f, d, partials=8):
        u = T(d); x = sum(np.sin(2*np.pi*f*k*u)/k**0.9 for k in range(1, partials))
        return np.tanh(x*0.8)*np.minimum(1, u*90)*np.minimum(1, (d-u)*60)
    # "Te-lo-let": the bus horn children shout for, two air horns taking turns.
    notes = ((784, .16), (988, .16), (1175, .30), (0, .06), (988, .16), (784, .16), (880, .34), (0, .22))
    save("Horn_Telolet", np.concatenate([blast(f, d)+0.6*blast(f*1.26, d) if f else np.zeros(int(SR*d)) for f, d in notes]), 0.55)
    # A ship: two low notes slightly out of tune with each other. Whole cycles keep the loop seamless.
    u = T(2.0); x = sum(np.sin(2*np.pi*f*k*u)/k**0.8 for f in (110, 146.5) for k in range(1, 14))
    save("Horn_Ship", np.tanh(x*0.6)*(1+0.12*np.sin(2*np.pi*3*u)), 0.65)


def road_rules():
    # Two-tone siren that rises and falls; a whole number of sweeps keeps the loop seamless.
    t = T(2.0); phase = 2*np.pi*np.cumsum(960+360*np.sin(2*np.pi*1.0*t-np.pi/2))/SR; phase *= np.round(phase[-1]/(2*np.pi))*2*np.pi/phase[-1]
    save("Siren_Loop", np.tanh(1.8*(np.sin(phase)+0.45*np.sin(2*phase)+0.25*np.sin(3*phase))), 0.55)
    # Fuel poured from a can: bubbles that climb as it fills.
    x = np.zeros(int(SR*0.9))
    for k in range(9):
        u = T(0.09); f = (240+38*k)*(1+2.2*u/0.09*0.35); g = np.sin(2*np.pi*np.cumsum(f)/SR)*np.sin(np.pi*u/0.09)**2; i = int((0.02+0.088*k)*SR); x[i:i+len(g)] += g
    x += 0.12*band(R.normal(size=len(x)), 900, 3000); save("Fuel", x*np.minimum(1, (len(x)-np.arange(len(x)))/2000), 0.7)
    beep = lambda f: modes(f, .16, [(1, 1, 6), (2, .4, 9), (3, .2, 12)], .1)
    save("Warning", np.concatenate([beep(880), np.zeros(int(SR*.05)), beep(660)]), 0.6)


def weather():
    n = SR*6; t = np.arange(n)/SR
    # Rain: a steady hiss with thousands of separate drops on the roof and road.
    hiss = band(R.normal(size=n), 1200, 9000); body = band(R.normal(size=n), 250, 1200); drops = np.zeros(n)
    for _ in range(5200): p, l = R.integers(n), R.integers(40, 180); drops[(p+np.arange(l)) % n] += np.sin(2*np.pi*R.uniform(1500, 5200)*np.arange(l)/SR)*np.exp(-np.arange(l)/l*6)*R.uniform(.1, 1)**2
    save("Rain_Loop", hiss/np.std(hiss)*0.55+body/np.std(body)*0.4+drops/np.std(drops)*0.55, 0.7)
    gust = 1+0.55*np.sin(2*np.pi*t/3)+0.3*np.sin(2*np.pi*t/2+1.3); howl = band(R.normal(size=n), 260, 620, 0.15); low = band(R.normal(size=n), 60, 300)
    save("Wind_Loop", (low/np.std(low)+0.5*howl/np.std(howl)*np.maximum(0, gust-0.8))*gust, 0.75)
    for k, (length, crack) in enumerate(((3.6, 1.0), (4.4, 0.35))):  # A close strike and a distant one.
        u = T(length); noise = R.normal(size=len(u))
        rumble = band(noise, 28, 170); roll = np.exp(-u*1.1)*(1+0.8*np.clip(band(R.normal(size=len(u)), 1, 7), -2, 2)/np.std(band(R.normal(size=len(u)), 1, 7))*0.5)
        x = rumble/np.std(rumble)*np.maximum(roll, 0)+crack*band(noise, 400, 3500)/1.0*np.exp(-u*9)*2.2
        save(f"Thunder_{k+1}", np.tanh(x*0.8)*np.minimum(1, u*200)*np.minimum(1, (length-u)*3), 0.9)
    u = T(1.0); spray = band(R.normal(size=len(u)), 500, 6000); thump = band(R.normal(size=len(u)), 70, 350)
    save("Splash", (spray/np.std(spray)*np.exp(-u*4.5)+1.2*thump/np.std(thump)*np.exp(-u*9))*np.minimum(1, u*120)*np.minimum(1, (1-u)*10), 0.75)


def pulled_over():
    """The police stop: brakes, a car door, boots on the road, a radio, a pen, and quiet tension under it."""
    u = T(1.1); f = 1150-260*u/1.1+18*np.sin(2*np.pi*31*u); squeal = np.sin(2*np.pi*np.cumsum(f)/SR)+0.5*np.sin(2*np.pi*np.cumsum(f*1.51)/SR)
    grind = band(R.normal(size=len(u)), 300, 2200); save("Brakes", (0.35*squeal+0.6*grind/np.std(grind)*0.5)*np.minimum(1, u*9)*np.minimum(1, (1.1-u)*3.5)**1.5, 0.6)
    u = T(0.55); latch = np.zeros(len(u))
    for at, g in ((0.0, 1.0), (0.055, 0.7)): s = modes(1900, .12, [(1, 1, 40), (1.7, .7, 55), (2.6, .5, 70)], .8); i = int(at*SR); latch[i:i+len(s)] += s*g
    hinge = band(R.normal(size=len(u)), 180, 900); save("Door_Open", latch+0.5*hinge/np.std(hinge)*0.25*np.sin(np.pi*np.minimum(1, u/0.55))**2, 0.7)
    u = T(0.7); thump = np.sin(2*np.pi*(78-22*u)*u)*np.exp(-u*17)*1.6; slap = band(R.normal(size=len(u)), 120, 1400); rattle = band(R.normal(size=len(u)), 1500, 5000)
    save("Door_Close", thump+slap/np.std(slap)*np.exp(-u*32)*0.8+rattle/np.std(rattle)*np.exp(-np.abs(u-0.03)*60)*0.25, 0.9)
    for k in range(3):   # Heel, then sole, on grit.
        u = T(0.34); heel = np.sin(2*np.pi*(105+12*k)*u)*np.exp(-u*48); x = band(R.normal(size=len(u)), 350, 3200); grit = band(R.normal(size=len(u)), 2200, 8000)
        sole = np.exp(-((u-0.085-0.01*k)/0.022)**2); save(f"Step_{k+1}", heel+x/np.std(x)*(np.exp(-u*75)*0.55+sole*0.30)+grit/np.std(grit)*sole*0.16, 0.75)
    n = int(SR*2.1); u = np.arange(n)/SR; x = np.zeros(n); hiss = band(R.normal(size=n), 700, 3000); hiss /= np.std(hiss)   # Two bursts of speech too garbled to follow.
    for a, b in ((0.10, 0.85), (1.05, 1.85)):
        on = (u > a) & (u < b); f0 = 125+18*np.sin(2*np.pi*2.3*u)+10*np.sin(2*np.pi*5.1*u); voice = np.tanh(3*np.sin(2*np.pi*np.cumsum(f0)/SR)+2*np.sin(4*np.pi*np.cumsum(f0)/SR))
        syllables = np.clip(np.sin(2*np.pi*4.6*u+a*9)+0.35, 0, 1); x += on*(voice*syllables+0.10*hiss)
    x = np.tanh(band(x, 480, 2700, 0.15)*3)
    for at in (0.02, 0.88, 1.88): i = int(at*SR); m = int(0.05*SR); x[i:i+m] += hiss[i:i+m]*0.5
    save("Radio", x, 0.45)
    n = int(SR*2.4); u = np.arange(n)/SR; scratch = band(R.normal(size=n), 1800, 6500); strokes = np.zeros(n); at = 0.15
    while at < 2.1: d = R.uniform(0.06, 0.16); w = (u > at) & (u < at+d); strokes[w] += np.sin(np.pi*(u[w]-at)/d)*R.uniform(.5, 1); at += d+R.uniform(0.02, 0.12)
    save("Writing", scratch*strokes, 0.4)
    n = SR*24; u = np.arange(n)/SR; x = np.zeros(n)     # Low strings and a slow heartbeat; whole numbers of cycles keep the loop seamless.
    for f, g, slow in ((55, 1.0, 1/12), (82.5, .55, 1/8), (110, .45, 1/6), (130.5, .28, 1/24), (165, .18, 1/12)):
        for detune in (-1, 0, 1): c = round((f+detune*0.25)*24)/24; x += g*(0.65+0.35*np.sin(2*np.pi*slow*u+f))*sum(np.sin(2*np.pi*c*h*u+detune*h)/h**1.7 for h in range(1, 6))
    x = band(x, 40, 900); x /= np.max(np.abs(x))
    for k in range(16):
        for lag, g in ((0, 1.0), (0.24, .6)): i = int((k*1.5+lag)*SR); t = T(0.4); x[(i+np.arange(len(t))) % n] += 0.55*g*np.sin(2*np.pi*(52-14*t)*t)*np.exp(-t*13)
    save("Tension_Loop", x, 0.7)


# Without arguments everything; otherwise only what is named, as in: python3 sounds.py pulled_over
import sys
for f in (engine, tyres, turbo, ambience, one_shots, horns, road_rules, weather, pulled_over):
    if len(sys.argv) == 1 or f.__name__ in sys.argv: f()
