"""Speaks the ending lines with the same Gemini TTS voices as the original recordings (Hero = Puck, Lina = Zephyr).
Needs the GEMINI_API_KEY environment variable. Only the lines and styles below are sent to Google.
Run from the project root:
    python AgentScripts/make_voice.py              all lines
    python AgentScripts/make_voice.py ending_4     only the named lines
    python AgentScripts/make_voice.py tn           all Tunisian lines, or name the groups after tn (see TUNISIAN)
The Tunisian text comes from Assets/Resources/tunisian.txt. One request speaks a whole group, which is then cut at the pauses. Listen to the result.
The free tier allows about 10 lines a day per model. GEMINI_TTS_MODEL=gemini-3.8-flash-lite-tts uses the lighter model."""
import base64
import io
import itertools
import json
import os
import sys
import time
import urllib.error
import urllib.request
import wave

import numpy as np

OUT = "Assets/Audio/Voice"
MODEL = os.environ.get("GEMINI_TTS_MODEL", "gemini-3.8-flash-tts")
URL = os.environ.get("GEMINI_TTS_URL", "https://generativelanguage.googleapis.com/v1beta/interactions")
LONGEST = {"ending_laugh_2": 5.4}  # seconds; cut there with a fade
VOICES = {"lina": "Zephyr", "hero": "Puck", "kidnapper": "Algenib"}
LINES = {
    "ending_2": ("lina", "Thank you for saving me. But... I don't love you.", "gentle and sad, a pause before the second sentence"),
    "ending_3": ("hero", "After everything I did for you?", "hurt and disbelieving, quiet"),
    "ending_4": ("hero", "Not again.", "cold, low and slow, barely holding back anger"),
    "ending_5": ("kidnapper", "Five hits. You throw hard.", "deep, dry and tired, half amused"),
    "ending_6": ("hero", "You took her from me.", "flat and empty"),
    "ending_7": ("kidnapper", "She said no to me too, you know.", "deep, quiet, confessing"),
    "ending_8": ("kidnapper", "Well... she won't be saying no to anyone now.", "deep, slow, a wicked joke, starting to chuckle at the end"),
    "ending_9": ("hero", "Then pour another one.", "grinning, catching his breath after laughing hard"),
    "ending_laugh_1": ("kidnapper", "Mwah ha ha ha ha ha! Ah ha ha ha ha ha!", "a loud, hard, evil villain laugh from the belly, only laughing, no words"),
    "ending_laugh_2": ("hero", "Heh... ha ha ha ha ha! Ah ha ha ha ha!", "a dark laugh that starts low and bursts out loud and unhinged, only laughing, no words"),
    "ending_gasp": ("lina", "Ah!", "a short, shocked gasp of pain"),
}

TN_OUT = "Assets/Resources/Audio/tn"
TUNISIAN = {  # group: who, then each clip with its style
    "intro_hero": ("hero", {"intro_1": "nervous, tender, a marriage proposal", "intro_3": "hurt but gentle", "intro_5": "shouting after her, desperate"}),
    "intro_lina": ("lina", {"intro_2": "kind and sorry", "intro_4": "screaming, frightened"}),
    "suitup": ("hero", {"suitup_1": "quiet, wounded", "suitup_2": "growing resolve", "suitup_3": "warm and determined", "suitup_4": "low, heroic, final"}),
    "park_lina": ("lina", {"ending_1": "relieved, out of breath", "ending_2": "gentle and sad"}),
    "park_hero": ("hero", {"ending_3": "hurt and disbelieving, quiet", "ending_4": "cold, low and slow, barely holding back anger"}),
    "bar_kidnapper": ("kidnapper", {"ending_5": "deep, dry and tired, half amused", "ending_7": "deep, quiet, confessing", "ending_8": "deep, slow, a wicked joke, starting to chuckle at the end"}),
    "bar_hero": ("hero", {"ending_6": "flat and empty", "ending_9": "grinning, catching his breath after laughing hard"}),
}


def speak(key, voice, text, style):
    """text and style can also be lists: the lines are spoken in order."""
    parts = [(text, style)] if isinstance(text, str) else zip(text, style)
    body = {
        "model": MODEL,
        "input": [{"type": "user_input", "content": [{"type": "text", "text": t, "annotations": [{"type": "speech_metadata", "style": st}]} for t, st in parts]}],
        "response_format": {"type": "audio"},
        "generation_config": {"speech_config": [{"voice": voice}]},
    }
    request = urllib.request.Request(URL, json.dumps(body).encode(), {"Content-Type": "application/json", "x-goog-api-key": key})
    for attempt in range(4):
        try:
            with urllib.request.urlopen(request, timeout=120) as r:
                reply = json.load(r)
            break
        except urllib.error.HTTPError as e:
            if e.code not in (429, 500, 503) or attempt == 3:
                sys.exit(f"Gemini answered {e.code}: {e.read().decode(errors='replace')[:600]}")
            time.sleep(15 * (attempt + 1))
    audio = [c["data"] for s in reply.get("steps", []) if s.get("type") == "model_output" for c in s.get("content", []) if c.get("type") == "audio"]
    if not audio:
        sys.exit("No audio in the reply: " + json.dumps(reply)[:600])
    with wave.open(io.BytesIO(base64.b64decode(audio[-1]))) as w:
        return np.frombuffer(w.readframes(w.getnframes()), np.int16) / 32768, w.getframerate()


def tidy(a, sr):
    """Trims silence and matches the loudness of the original lines."""
    loud = np.flatnonzero(np.abs(a) > .02)
    a = a[max(0, loud[0] - int(.03 * sr)):loud[-1] + int(.12 * sr)]
    return a * min(.11 / np.sqrt((a ** 2).mean()), .95 / np.abs(a).max())


def cut(a, sr, texts):
    """Splits a recording into its lines. Picks the pauses that are long and leave each line a share of the speech that fits its text."""
    step = sr // 50
    loud = np.array([np.abs(a[i:i + step]).max() >= .02 for i in range(0, len(a) - step, step)])
    edges = np.flatnonzero(np.diff(loud.astype(int))) + 1
    gaps = [(i, j) for i, j in zip(edges, edges[1:]) if not loud[i] and j - i >= 15]
    letters = np.array([sum(c.isalpha() for c in t) for t in texts], float)

    def misfit(chosen):
        spoken = np.array([part.sum() for part in np.split(loud, [i for i, _ in chosen])], float)
        return np.abs(spoken / spoken.sum() - letters / letters.sum()).sum() - .01 * sum(j - i for i, j in chosen)

    options = list(itertools.combinations(gaps, len(texts) - 1))
    if not options:
        sys.exit("Too few pauses to cut the lines apart.")
    return np.split(a, [(i + j) // 2 * step for i, j in min(options, key=misfit)])


def save(path, a, sr):
    with wave.open(path, "wb") as w:
        w.setnchannels(1), w.setsampwidth(2), w.setframerate(sr)
        w.writeframes((a * 32767).astype(np.int16).tobytes())


def tunisian(key, groups):
    with open("Assets/Resources/tunisian.txt", encoding="utf-8") as f:
        rows = [row.rstrip("\n").split("\t") for row in f if not row.startswith("#")]
    words = {row[2]: row[1] for row in rows if len(row) > 2}
    os.makedirs(TN_OUT, exist_ok=True)
    for group in groups or TUNISIAN:
        who, lines = TUNISIAN[group]
        texts = [words[n] + " [long pause]" for n in lines]
        styles = ["Tunisian Arabic (Derja), native speaker from Tunis, not Egyptian and not Standard Arabic; " + st for st in lines.values()]
        a, sr = speak(key, VOICES[who], texts, styles)
        for name, part in zip(lines, cut(a, sr, [words[n] for n in lines])):
            part = tidy(part, sr)
            save(f"{TN_OUT}/{name}.wav", part, sr)
            print(f"{name}: {VOICES[who]}, {len(part) / sr:.1f}s")


if __name__ == "__main__":
    key = os.environ.get("GEMINI_API_KEY")
    if not key:
        sys.exit("Set the GEMINI_API_KEY environment variable first.")
    if sys.argv[1:2] == ["tn"]:
        tunisian(key, sys.argv[2:])
        sys.exit()
    for name in sys.argv[1:] or LINES:
        who, text, style = LINES[name]
        a, sr = speak(key, VOICES[who], text, style)
        a = tidy(a, sr)
        if name in LONGEST and len(a) > LONGEST[name] * sr:
            a, fade = a[:int(LONGEST[name] * sr)].copy(), int(.6 * sr)
            a[-fade:] *= np.linspace(1, 0, fade)
        save(f"{OUT}/{name}.wav", a, sr)
        print(f"{name}: {VOICES[who]}, {len(a) / sr:.1f}s")
