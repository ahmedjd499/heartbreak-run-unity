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
