"""Cuts the dialogue into one clip per beat and synthesizes the extra sound effects.
Run from the project root: python AgentScripts/make_audio.py"""
import os
import wave

import numpy as np

SR = 24000
OUT = "Assets/Audio/Voice"
os.makedirs(OUT, exist_ok=True)


def write(path, a):
    with wave.open(path, "wb") as w:
        w.setnchannels(1), w.setsampwidth(2), w.setframerate(SR)
        w.writeframes((np.clip(a, -1, 1) * 32767).astype(np.int16).tobytes())


CUTS = {
    "intro_dialogue": [(.2, 5.95), (6.4, 11.1), (11.6, 17.2), (17.6, 20.8), (21.05, 24.2)],
    "ending_voice": [(.15, 4.2)],
    "suitup_voice": [(.1, 1.85), (1.95, 4.6), (4.9, 7.0), (7.1, 8.56)],
}
for name, cuts in CUTS.items():
    with wave.open(f"Assets/Audio/{name}.wav") as w:
        a = np.frombuffer(w.readframes(w.getnframes()), dtype=np.int16) / 32768
    for i, (s, e) in enumerate(cuts):
        c = a[int(s * SR):int(e * SR)].copy()
        n = int(.02 * SR)
        c[:n] *= np.linspace(0, 1, n)
        c[-n:] *= np.linspace(1, 0, n)
        write(f"{OUT}/{name.split('_')[0]}_{i + 1}.wav", c)


def tone(f0, f1, d, vol=.4, shape="tri"):
    t = np.arange(int(d * SR)) / SR
    ph = np.cumsum(np.linspace(f0, f1, len(t))) / SR
    x = 2 * np.abs(2 * (ph % 1) - 1) - 1 if shape == "tri" else np.sign(np.sin(2 * np.pi * ph)) * .5
    return x * vol * np.minimum(1, t / .005) * np.exp(-3.2 * t / d)


def seq(notes):
    end = max(s + len(x) / SR for s, x in notes)
    out = np.zeros(int(end * SR) + 1)
    for s, x in notes:
        i = int(s * SR)
        out[i:i + len(x)] += x
    return out


R = "Assets/Resources/Audio"
write(f"{R}/win.wav", seq([(i * .11, tone(f, f, .5 if i == 3 else .2)) for i, f in enumerate((523, 659, 784, 1047))]))
write(f"{R}/lose.wav", seq([(i * .16, tone(f, f * .94, .4)) for i, f in enumerate((392, 330, 262))]))
write(f"{R}/stomp.wav", tone(260, 70, .18, .6))
write(f"{R}/click.wav", tone(900, 1200, .06, .25))
write(f"{R}/blip.wav", tone(330, 300, .045, .22))

# Cutscene effects
F = "Assets/Audio/Sfx"
os.makedirs(F, exist_ok=True)
rng = np.random.default_rng(7)


def noise(d, smooth=1):
    x = rng.uniform(-1, 1, int(d * SR))
    return np.convolve(x, np.ones(smooth) / smooth, "same") * smooth ** .5


def line(d, *pts):
    """Piecewise linear envelope over d seconds from (time, value) pairs."""
    return np.interp(np.arange(int(d * SR)) / SR, [p[0] for p in pts], [p[1] for p in pts])


def engine(d, freq, vol):
    ph = np.cumsum(freq) / SR
    saw = 2 * (ph % 1) - 1
    x = np.convolve(saw + .6 * np.sign(np.sin(np.pi * ph)), np.ones(14) / 14, "same")
    return np.tanh(1.6 * (x + .25 * noise(d, 8))) * vol


def screech(d, vol):
    ph = np.cumsum(line(d, (0, 1250), (d, 820)) * (1 + .03 * noise(d, 60))) / SR
    return (np.sin(2 * np.pi * ph) * .5 + noise(d, 3) * .25) * vol


def mix(d, *parts):
    out = np.zeros(int(d * SR))
    for at, x in parts:
        i = int(at * SR)
        x = x[:len(out) - i]
        out[i:i + len(x)] += x
    return out


thud = tone(150, 45, .16, .8) + noise(.16, 10)[:int(.16 * SR)] * line(.16, (0, .4), (.06, 0))
write(f"{F}/car_in.wav", mix(2.4, (0, engine(2, line(2, (0, 150), (1.2, 90), (2, 45)), line(2, (0, .05), (1, .5), (1.6, .3), (2, 0)))),
                             (.75, screech(.75, line(.75, (0, 0), (.08, .4), (.5, .3), (.75, 0)))), (1.75, thud)))
write(f"{F}/car_out.wav", mix(3.2, (0, thud), (.25, engine(2.9, line(2.9, (0, 50), (.5, 150), (.9, 110), (2.9, 210)), line(2.9, (0, .4), (.6, .6), (1.6, .4), (2.9, 0)))),
                              (.35, screech(.7, line(.7, (0, 0), (.06, .4), (.45, .3), (.7, 0))))))
ring = sum(np.sin(2 * np.pi * f * np.arange(int(.5 * SR)) / SR) * v for f, v in ((1870, .3), (2730, .22), (4110, .14)))
write(f"{F}/clank.wav", ring * line(.5, (0, 1), (.08, .5), (.5, 0)) + mix(.5, (0, tone(300, 120, .1, .4))))
write(f"{F}/clink.wav", sum(np.sin(2 * np.pi * f * np.arange(int(.7 * SR)) / SR) * v for f, v in ((2640, .25), (3960, .16), (5280, .08))) * line(.7, (0, 1), (.15, .4), (.7, 0)))
write(f"{F}/whoosh.wav", noise(.35, 5) * line(.35, (0, 0), (.14, .5), (.35, 0)))
write(f"{F}/draw.wav", mix(.9, (0, noise(.35, 2) * line(.35, (0, 0), (.25, .35), (.35, 0))), (.22, ring * line(.5, (0, .7), (.5, 0)))))
write(f"{F}/thud.wav", mix(.5, (0, thud)))
write(f"{F}/pour.wav", sum(tone(f, f * 1.5, .9, .05) for f in (500, 740)) * line(.9, (0, 0), (.1, 1), (.9, .6)) + noise(.9, 6) * .05)
write(f"{F}/steps.wav", mix(2.4, *[(i * .37, tone(120, 70, .06, .16) + noise(.06, 8)[:int(.06 * SR)] * .05) for i in range(6)]))

# Looping music for the ending. Notes ring past the end and wrap around, so the loops are seamless.
M = "Assets/Audio/Music"
os.makedirs(M, exist_ok=True)


def hz(n):
    return 440 * 2 ** ((n - 69) / 12)


def piano(n, d, vol):
    t = np.arange(int(d * SR)) / SR
    x = sum(np.sin(2 * np.pi * hz(n) * k * t * (1 + .0004 * k * k)) * a * np.exp(-t * (1.1 + .9 * k)) for k, a in ((1, 1), (2, .42), (3, .2), (4, .1), (5, .05)))
    return x * vol * np.minimum(1, t / .006) * np.minimum(1, (d - t) / .08)


def loop(d, *parts):
    out = np.zeros(int(d * SR))
    for at, x in parts:
        np.add.at(out, (int(at * SR) + np.arange(len(x))) % len(out), x)
    return out


def air(d, smooth, vol, swell):
    """Noise whose loudness breathes a whole number of times per loop."""
    t = np.arange(int(d * SR)) / SR
    return noise(d, smooth) * vol * (.6 + .4 * np.sin(2 * np.pi * swell * t / d))


def soft_peak(a, peak):
    return a * peak / np.abs(a).max()


# Park: slow broken chords, Am F C G, with a small melody and crickets
beat = .62
part = []
for bar, (chord, tune) in enumerate([((45, 52, 57, 60), 76), ((41, 48, 53, 57), 72), ((48, 55, 60, 64), 79), ((43, 50, 55, 59), 74),
                                     ((45, 52, 57, 60), 72), ((41, 48, 53, 57), 69), ((38, 45, 50, 53), 77), ((40, 47, 52, 56), 71)]):
    for i, n in enumerate((0, 1, 2, 3, 2, 1)):
        part.append(((bar * 6 + i) * beat / 1.5, piano(chord[n], 3, .16)))
    part.append((bar * 6 * beat / 1.5, piano(tune, 3.5, .2)))
    part.append(((bar * 6 + 4) * beat / 1.5, piano(tune - 2 if bar % 2 else tune - 4, 2.5, .12)))
d = 48 * beat / 1.5
t = np.arange(int(.5 * SR)) / SR
chirp = np.sin(2 * np.pi * 4300 * t) * (np.sin(2 * np.pi * 26 * t) > 0) * np.interp(t, (0, .05, .3, .34, .5), (0, 1, 1, 0, 0)) * .012
write(f"{M}/ending_park.wav", soft_peak(loop(d, *part, *[(x, chirp) for x in np.arange(0, d - .6, 1.7)]), .8))

# Tension: heartbeat over a low, slightly detuned drone
d = 8
t = np.arange(d * SR) / SR
drone = sum(np.sin(2 * np.pi * f * t) for f in (55, 55.25, 82.5, 110.125)) * .09 * (.7 + .3 * np.sin(2 * np.pi * t / 4))
thump = tone(78, 42, .2, .9)
write(f"{M}/ending_tension.wav", soft_peak(drone + loop(d, *[(i * .8 + o, thump * v) for i in range(10) for o, v in ((0, 1), (.2, .65))]), .9))

# Mourning: wind and single low piano notes
d = 14
write(f"{M}/ending_mourn.wav", soft_peak(air(d, 40, .05, 2) + loop(d, *[(at, piano(n, 5, v)) for at, n, v in
      ((0, 45, .3), (.05, 57, .2), (2.2, 64, .22), (4.2, 60, .2), (6.5, 41, .3), (6.55, 53, .2), (8.6, 60, .2), (10.4, 59, .22), (12.2, 57, .18))]), .8))

# Bar: walking bass, brushed cymbal and lazy chords, with room murmur
beat = .52
bass = [38, 41, 45, 48, 43, 47, 50, 53, 48, 52, 55, 57, 45, 49, 52, 43]
chords = [(60, 64, 65, 69), (59, 64, 65, 69), (59, 62, 64, 67), (61, 64, 67, 70)]
part = []
for rep in range(2):
    for i, n in enumerate(bass):
        at = (rep * 16 + i) * beat
        tt = np.arange(int(.5 * SR)) / SR
        part.append((at, (np.sin(2 * np.pi * hz(n) * tt) + .35 * np.sin(4 * np.pi * hz(n) * tt)) * np.exp(-4.5 * tt) * np.minimum(1, tt / .008) * .5))
        hat = noise(.16, 1) * np.exp(-np.arange(int(.16 * SR)) / SR * 26)
        part.append((at, hat * (.05 if i % 2 else .025)))
        if i % 2:
            part.append((at + beat * .66, hat * .025))
    for c, notes in enumerate(chords):
        for off in (.66, 2.66) if (c + rep) % 2 else (1.66,):
            for n in notes:
                part.append(((rep * 16 + c * 4 + off) * beat, piano(n, 1.1, .07)))
for at, n in ((2, 74), (3.66, 72), (5, 69), (9, 71), (10.66, 67), (13, 73), (18, 76), (19.66, 74), (20.33, 72), (22, 69), (26, 67), (29, 69)):
    part.append((at * beat, piano(n, 1.6, .13)))
d = 32 * beat
write(f"{M}/ending_bar.wav", soft_peak(loop(d, *part) + air(d, 26, .012, 5), .8))
