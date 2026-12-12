"""Speaks the ending lines that have no recording, with the local open-source Kokoro voices (Apache 2.0).
Needs: pip install kokoro-onnx, and kokoro-v1.0.onnx + voices-v1.0.bin from the kokoro-onnx releases page.
Run from the project root: python AgentScripts/make_voice.py <folder with the two model files>"""
import sys
import wave

import numpy as np
from kokoro_onnx import Kokoro

OUT = "Assets/Audio/Voice"
LINES = {
    "ending_2": ("lina", "Thank you for saving me. But... I don't love you.", .92),
    "ending_3": ("hero", "After everything I did for you?", .9),
    "ending_4": ("hero", "Not again.", .78),
    "ending_5": ("boss", "Five hits. You throw hard.", .92),
    "ending_6": ("hero", "You took her from me.", .85),
    "ending_7": ("boss", "She said no to me too, you know.", .9),
    "ending_8": ("boss", "And now... there is nobody left to save.", .85),
    "ending_9": ("hero", "Then pour another one.", .85),
    "ending_gasp": ("lina", "Ah!", 1.2),
}
VOICES = {"lina": "af_heart", "hero": "am_puck", "boss": "am_onyx"}

folder = sys.argv[1]
tts = Kokoro(f"{folder}/kokoro-v1.0.onnx", f"{folder}/voices-v1.0.bin")
for name, (who, text, speed) in LINES.items():
    a, sr = tts.create(text, voice=VOICES[who], speed=speed, lang="en-us")
    if who == "boss":  # deeper, and slightly boxed in by the mask
        n = int(len(a) * 1.1)
        a = np.interp(np.linspace(0, len(a) - 1, n), np.arange(len(a)), a)
        d = int(.011 * sr)
        a = a + .35 * np.concatenate([np.zeros(d), a[:-d]])
    loud = np.abs(a) > .02
    a = a[max(0, loud.argmax() - int(.03 * sr)):len(a) - loud[::-1].argmax() + int(.12 * sr)]
    a = a * min(.11 / np.sqrt((a ** 2).mean()), .95 / np.abs(a).max())
    with wave.open(f"{OUT}/{name}.wav", "wb") as w:
        w.setnchannels(1), w.setsampwidth(2), w.setframerate(sr)
        w.writeframes((a * 32767).astype(np.int16).tobytes())
    print(name, f"{len(a) / sr:.1f}s")
