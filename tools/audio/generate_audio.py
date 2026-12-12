#!/usr/bin/env python3
"""Generates every sound in the game from scratch (pure Python synthesis).

All audio is original: no samples, no third-party recordings.

Usage:  python3 tools/audio/generate_audio.py
Writes WAV files to unity_project/Assets/Resources/Audio/ (Unity imports and compresses
them) and AAC .m4a copies of the menu sounds to assets/audio/ for Flutter
(converted with macOS `afconvert`).
"""
import math
import os
import random
import struct
import subprocess
import wave

SR = 22050
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
UNITY_OUT = os.path.join(ROOT, "unity_project", "Assets", "Resources", "Audio")
FLUTTER_OUT = os.path.join(ROOT, "assets", "audio")
rng = random.Random(42)


# ---------- primitives ----------

def silence(sec):
    return [0.0] * int(sec * SR)


def env_adsr(n, a=0.01, d=0.05, s=0.7, r=0.1):
    out = []
    na, nd, nr = int(a * SR), int(d * SR), int(r * SR)
    ns = max(0, n - na - nd - nr)
    for i in range(n):
        if i < na:
            v = i / max(1, na)
        elif i < na + nd:
            v = 1 - (1 - s) * (i - na) / max(1, nd)
        elif i < na + nd + ns:
            v = s
        else:
            v = s * max(0.0, 1 - (i - na - nd - ns) / max(1, nr))
        out.append(v)
    return out


def osc(freq_fn, sec, shape="sine", phase=0.0):
    n = int(sec * SR)
    out = []
    ph = phase
    for i in range(n):
        f = freq_fn(i / SR) if callable(freq_fn) else freq_fn
        ph += f / SR
        x = ph % 1.0
        if shape == "sine":
            v = math.sin(2 * math.pi * x)
        elif shape == "tri":
            v = 4 * abs(x - 0.5) - 1
        elif shape == "square":
            v = 0.6 if x < 0.5 else -0.6
        else:  # soft saw
            v = (2 * x - 1) * 0.6
        out.append(v)
    return out


def noise(sec):
    return [rng.uniform(-1, 1) for _ in range(int(sec * SR))]


def lowpass(sig, cutoff):
    """One-pole low-pass; cutoff may be a function of time."""
    out, y = [], 0.0
    for i, x in enumerate(sig):
        c = cutoff(i / SR) if callable(cutoff) else cutoff
        a = 1 - math.exp(-2 * math.pi * c / SR)
        y += a * (x - y)
        out.append(y)
    return out


def highpass(sig, cutoff):
    lp = lowpass(sig, cutoff)
    return [x - y for x, y in zip(sig, lp)]


def mul(a, b):
    return [x * y for x, y in zip(a, b)]


def gain(sig, g):
    return [x * g for x in sig]


def mix(*sigs):
    n = max(len(s) for s in sigs)
    out = [0.0] * n
    for s in sigs:
        for i, v in enumerate(s):
            out[i] += v
    return out


def place(dst, src, at_sec, g=1.0):
    start = int(at_sec * SR)
    need = start + len(src)
    if len(dst) < need:
        dst.extend([0.0] * (need - len(dst)))
    for i, v in enumerate(src):
        dst[start + i] += v * g
    return dst


def normalize(sig, peak=0.85):
    m = max(1e-9, max(abs(x) for x in sig))
    return [x * peak / m for x in sig]


def fade(sig, fin=0.005, fout=0.02):
    n = len(sig)
    a, b = int(fin * SR), int(fout * SR)
    out = list(sig)
    for i in range(min(a, n)):
        out[i] *= i / max(1, a)
    for i in range(min(b, n)):
        out[n - 1 - i] *= i / max(1, b)
    return out


def note_hz(semitones_from_a4):
    return 440.0 * 2 ** (semitones_from_a4 / 12)


def tone(freq, sec, shape="sine", a=0.005, d=0.08, s=0.4, r=0.08, vib=0.0):
    f = (lambda t: freq * (1 + vib * math.sin(2 * math.pi * 5.5 * t))) if vib else freq
    sig = osc(f, sec, shape)
    return mul(sig, env_adsr(len(sig), a, d, s, r))


def write_wav(path, sig):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    sig = fade(normalize(sig))
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(b"".join(struct.pack("<h", int(max(-1, min(1, x)) * 32767)) for x in sig))


# ---------- sound designs ----------

def sfx_click():
    return mix(tone(1320, 0.06, "sine", d=0.03, s=0.0, r=0.02),
               gain(tone(2640, 0.03, "sine", d=0.02, s=0.0, r=0.01), 0.3))


def sfx_pop():
    sig = osc(lambda t: 300 + 900 * math.exp(-t * 40), 0.12, "sine")
    return mul(sig, env_adsr(len(sig), 0.002, 0.05, 0.2, 0.05))


def sfx_star():
    out = []
    for k, semi in enumerate([7, 11, 14, 19]):
        place(out, tone(note_hz(semi), 0.25, "tri", d=0.1, s=0.2, r=0.1), k * 0.05, 0.6)
    return out


def sfx_reward():
    out = []
    melody = [0, 4, 7, 12, 16, 19, 24]
    for k, semi in enumerate(melody):
        place(out, tone(note_hz(semi + 3), 0.3, "tri", d=0.12, s=0.3, r=0.12, vib=0.004), k * 0.07, 0.7)
    shimmer = mul(highpass(noise(0.9), 4000), env_adsr(int(0.9 * SR), 0.2, 0.3, 0.3, 0.3))
    return place(out, shimmer, 0.1, 0.15)


def sfx_cut():
    n = noise(0.09)
    n = highpass(n, 1800)
    thud = tone(140, 0.09, "sine", d=0.04, s=0.0, r=0.03)
    return mix(mul(n, env_adsr(len(n), 0.001, 0.03, 0.1, 0.04)), gain(thud, 0.8))


def sfx_pour():
    sec = 1.4
    n = noise(sec)
    n = lowpass(n, lambda t: 900 + 500 * math.sin(2 * math.pi * 3 * t))
    gurgle = osc(lambda t: 180 + 60 * math.sin(2 * math.pi * 7 * t), sec, "sine")
    sig = mix(n, gain(gurgle, 0.25))
    return mul(sig, env_adsr(len(sig), 0.08, 0.1, 0.8, 0.3))


def sfx_syrup():
    sec = 1.2
    sig = osc(lambda t: 220 - 60 * t + 20 * math.sin(2 * math.pi * 4 * t), sec, "sine")
    n = lowpass(noise(sec), 500)
    sig = mix(gain(sig, 0.5), n)
    return mul(sig, env_adsr(len(sig), 0.1, 0.1, 0.8, 0.3))


def sfx_mix():
    sec = 1.6
    n = lowpass(noise(sec), lambda t: 700 + 400 * abs(math.sin(2 * math.pi * 2.5 * t)))
    clink = []
    for k in range(5):
        place(clink, tone(2100 + 150 * k, 0.05, "sine", d=0.03, s=0, r=0.02), 0.3 * k + 0.1, 0.2)
    return mix(mul(n, env_adsr(len(n), 0.1, 0.1, 0.8, 0.3)), clink)


def sfx_blender():
    sec = 1.8
    motor = osc(lambda t: 95 + 40 * min(1, t * 2), sec, "saw")
    whir = lowpass(noise(sec), 1500)
    sig = mix(gain(lowpass(motor, 900), 0.7), gain(whir, 0.5))
    return mul(sig, env_adsr(len(sig), 0.2, 0.1, 0.8, 0.4))


def sfx_freezer():
    sec = 1.5
    hum = osc(60, sec, "tri")
    hiss = lowpass(highpass(noise(sec), 2000), 6000)
    sparkle = []
    for k in range(8):
        place(sparkle, tone(note_hz(rng.choice([19, 23, 26, 31])), 0.15, "sine", d=0.05, s=0, r=0.08), 0.15 * k, 0.15)
    sig = mix(gain(hum, 0.25), gain(hiss, 0.35), sparkle)
    return mul(sig, env_adsr(len(sig), 0.2, 0.1, 0.8, 0.4))


def sfx_scoop():
    sec = 0.35
    n = lowpass(noise(sec), lambda t: 2500 - 6000 * t)
    plop = osc(lambda t: 420 - 500 * t, sec, "sine")
    sig = mix(n, gain(plop, 0.4))
    return mul(sig, env_adsr(len(sig), 0.01, 0.1, 0.4, 0.15))


def sfx_sprinkle():
    out = []
    for k in range(18):
        place(out, tone(rng.uniform(2500, 5000), 0.03, "sine", d=0.02, s=0, r=0.01), k * 0.035 + rng.uniform(0, 0.02), rng.uniform(0.3, 0.7))
    return out


def sfx_decorate():
    return mix(sfx_pop(), place([], tone(note_hz(15), 0.18, "tri", d=0.08, s=0.2, r=0.08), 0.04, 0.5))


def sfx_wash():
    sec = 1.0
    n = lowpass(noise(sec), lambda t: 1400 + 800 * math.sin(2 * math.pi * 6 * t))
    bubbles = []
    for k in range(10):
        place(bubbles, osc(lambda t, b=rng.uniform(500, 900): b + 2000 * t, 0.05, "sine"), rng.uniform(0, 0.9), 0.25)
    return mul(mix(n, bubbles), env_adsr(int(sec * SR) + 2000, 0.05, 0.1, 0.8, 0.3))[: int(sec * SR)]


def sfx_drop():
    sec = 0.25
    sig = osc(lambda t: 600 * math.exp(-t * 9), sec, "sine")
    thump = lowpass(noise(sec), 300)
    return mul(mix(sig, gain(thump, 0.6)), env_adsr(int(sec * SR), 0.002, 0.08, 0.2, 0.1))


def sfx_ding():
    return mix(tone(note_hz(15), 0.6, "sine", d=0.3, s=0.1, r=0.3), gain(tone(note_hz(27), 0.6, "sine", d=0.2, s=0.0, r=0.2), 0.3))


def sfx_customer_happy():
    out = []
    for k, semi in enumerate([4, 9, 12]):
        place(out, tone(note_hz(semi), 0.18, "tri", d=0.08, s=0.3, r=0.06, vib=0.01), k * 0.09, 0.7)
    return out


def sfx_customer_hello():
    sig = osc(lambda t: 520 + 200 * math.sin(math.pi * min(1, t / 0.3)), 0.35, "tri")
    return mul(sig, env_adsr(len(sig), 0.02, 0.1, 0.6, 0.1))


def sfx_truck_bell():
    out = []
    for k in range(3):
        place(out, mix(tone(1568, 0.4, "sine", d=0.25, s=0, r=0.15), gain(tone(3136, 0.3, "sine", d=0.15, s=0, r=0.1), 0.4)), k * 0.16, 0.8)
    return out


# ---------- music ----------

def music(bpm, chords, melody, bars_repeat=2, lead="tri", bass_shape="sine"):
    """Loopable tune. chords: list of root semitones (from A4) per bar.
    melody: list of (semitone or None, beats) for the whole progression."""
    beat = 60.0 / bpm
    bar = beat * 4
    total = len(chords) * bar * bars_repeat
    out = silence(total)
    for rep in range(bars_repeat):
        base = rep * len(chords) * bar
        for bi, root in enumerate(chords):
            t0 = base + bi * bar
            # bass: root on 1 and 3, fifth on 2 and 4
            for b in range(4):
                semi = root - 24 + (7 if b % 2 else 0)
                place(out, tone(note_hz(semi), beat * 0.9, bass_shape, a=0.005, d=0.1, s=0.5, r=0.08), t0 + b * beat, 0.45)
            # soft chord pad (root, major third, fifth)
            for iv in (0, 4, 7):
                place(out, tone(note_hz(root - 12 + iv), bar, "sine", a=0.15, d=0.3, s=0.35, r=0.3), t0, 0.12)
            # off-beat "pluck"
            for b in range(4):
                place(out, tone(note_hz(root + 7), beat * 0.25, "sine", d=0.05, s=0.0, r=0.04), t0 + b * beat + beat / 2, 0.12)
        t = base
        for semi, beats in melody:
            if semi is not None:
                place(out, tone(note_hz(semi), beats * beat * 0.95, lead, a=0.01, d=0.1, s=0.55, r=0.08, vib=0.006), t, 0.42)
            t += beats * beat
    # light shaker on 8ths
    for k in range(int(total / (beat / 2))):
        hat = mul(highpass(noise(0.03), 5000), env_adsr(int(0.03 * SR), 0.001, 0.02, 0.0, 0.005))
        place(out, hat, k * beat / 2, 0.06 if k % 2 else 0.1)
    return out[: int(total * SR)]


# Keys in semitones from A4: C5=3, D5=5, E5=7, F5=8, G5=10, A5=12
C, D, E, F, G, A, B = 3, 5, 7, 8, 10, 12, 14

MENU_CHORDS = [C - 12, A - 24, F - 12, G - 12]  # C  Am  F  G
MENU_MELODY = [
    (E, 1), (G, 1), (A, 1), (G, 1),
    (E, 1.5), (D, 0.5), (C, 2),
    (F, 1), (A, 1), (C + 12, 1), (A, 1),
    (G, 3), (None, 1),
]

GAME_CHORDS = [F - 12, G - 12, E - 12, A - 24]  # F  G  Em  Am-ish, bright
GAME_MELODY = [
    (C, 0.5), (D, 0.5), (E, 1), (G, 1), (E, 1),
    (D, 0.5), (E, 0.5), (D, 1), (B - 12, 2),
    (C, 0.5), (E, 0.5), (G, 1), (A, 1), (G, 1),
    (E, 3), (None, 1),
]

TRUCK_CHORDS = [C - 12, F - 12, C - 12, G - 12]
TRUCK_MELODY = [
    (G, 0.5), (G, 0.5), (A, 0.5), (G, 0.5), (E, 1), (C, 1),
    (D, 0.5), (E, 0.5), (F, 0.5), (E, 0.5), (D, 2),
    (G, 0.5), (G, 0.5), (A, 0.5), (G, 0.5), (C + 12, 1), (A, 1),
    (G, 1), (E, 1), (C, 2),
]


def ambience():
    sec = 12.0
    base = lowpass(noise(sec), 400)
    room = gain(lowpass(noise(sec), 1200), 0.3)
    out = mix(base, room)
    for k in range(6):
        place(out, tone(rng.choice([2200, 2600, 3000]), 0.05, "sine", d=0.03, s=0, r=0.02), rng.uniform(0.5, 11), 0.08)
    return gain(out, 0.5)


SFX = {
    "sfx_click": sfx_click,
    "sfx_pop": sfx_pop,
    "sfx_star": sfx_star,
    "sfx_reward": sfx_reward,
    "sfx_cut": sfx_cut,
    "sfx_pour": sfx_pour,
    "sfx_syrup": sfx_syrup,
    "sfx_mix": sfx_mix,
    "sfx_blender": sfx_blender,
    "sfx_freezer": sfx_freezer,
    "sfx_scoop": sfx_scoop,
    "sfx_sprinkle": sfx_sprinkle,
    "sfx_decorate": sfx_decorate,
    "sfx_wash": sfx_wash,
    "sfx_drop": sfx_drop,
    "sfx_ding": sfx_ding,
    "sfx_customer_happy": sfx_customer_happy,
    "sfx_customer_hello": sfx_customer_hello,
    "sfx_truck_bell": sfx_truck_bell,
}

MUSIC = {
    "music_menu": lambda: music(108, MENU_CHORDS, MENU_MELODY),
    "music_game": lambda: music(116, GAME_CHORDS, GAME_MELODY, lead="tri"),
    "music_truck": lambda: music(124, TRUCK_CHORDS, TRUCK_MELODY, lead="square"),
    "ambience_shop": ambience,
}

FLUTTER_SOUNDS = ["sfx_click", "sfx_pop", "sfx_star", "sfx_reward", "music_menu"]


def main():
    os.makedirs(UNITY_OUT, exist_ok=True)
    os.makedirs(FLUTTER_OUT, exist_ok=True)
    for name, fn in {**SFX, **MUSIC}.items():
        path = os.path.join(UNITY_OUT, name + ".wav")
        write_wav(path, fn())
        print("wrote", os.path.relpath(path, ROOT))
        if name in FLUTTER_SOUNDS:
            m4a = os.path.join(FLUTTER_OUT, name + ".m4a")
            subprocess.run(["afconvert", "-f", "m4af", "-d", "aac", "-b", "64000", path, m4a], check=True)
            print("wrote", os.path.relpath(m4a, ROOT))


if __name__ == "__main__":
    main()
