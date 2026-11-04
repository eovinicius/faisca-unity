"""
Sintetizador chiptune do jogo FAÍSCA: gera todos os efeitos sonoros e as
trilhas musicais (WAV 22.05 kHz, 16 bits, mono). Áudio 100% original.
"""
import math
import os
import random
import sys
import wave

import numpy as np

SR = 22050


def t_axis(dur):
    return np.arange(int(SR * dur)) / SR


def note_freq(n):
    """n = número MIDI."""
    return 440.0 * 2 ** ((n - 69) / 12)


def osc(freq, dur, kind="square", duty=0.5):
    t = t_axis(dur)
    if callable(freq):
        f = freq(t)
        phase = np.cumsum(f) / SR
    else:
        phase = freq * t
    ph = phase % 1.0
    if kind == "square":
        return np.where(ph < duty, 1.0, -1.0)
    if kind == "triangle":
        return 4 * np.abs(ph - 0.5) - 1
    if kind == "saw":
        return 2 * ph - 1
    if kind == "sine":
        return np.sin(2 * np.pi * ph)
    raise ValueError(kind)


def noise(dur, seed=0, lowpass=1.0):
    rnd = np.random.RandomState(seed)
    n = rnd.uniform(-1, 1, int(SR * dur))
    if lowpass < 1.0:
        out = np.zeros_like(n)
        acc = 0.0
        for i, v in enumerate(n):
            acc += lowpass * (v - acc)
            out[i] = acc
        n = out / max(1e-6, np.max(np.abs(out)))
    return n


def env(n, a=0.005, d=0.05, s=0.6, r=0.05, total=None):
    total = total or n / SR
    t = np.arange(n) / SR
    e = np.ones(n) * s
    e[t < a] = t[t < a] / a
    m = (t >= a) & (t < a + d)
    e[m] = 1 - (1 - s) * (t[m] - a) / d
    rel = t > total - r
    e[rel] *= np.clip((total - t[rel]) / r, 0, 1)
    return e


def decay(n, k=8.0):
    return np.exp(-k * np.arange(n) / SR)


def cat(*parts):
    return np.concatenate(parts)


def write(path, data, vol=0.6):
    data = np.asarray(data, dtype=np.float64)
    peak = np.max(np.abs(data)) or 1.0
    data = data / peak * vol
    pcm = (np.clip(data, -1, 1) * 32767).astype(np.int16)
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(pcm.tobytes())


# ------------------------------------------------------------------ efeitos
def sfx_jump():
    d = 0.16
    s = osc(lambda t: 280 + 900 * (t / d) ** 0.7, d, "square", 0.25)
    return s * decay(len(s), 9)


def sfx_land():
    n = noise(0.07, 1, lowpass=0.15)
    return n * decay(len(n), 45) * 0.8


def sfx_step():
    n = noise(0.035, 2, lowpass=0.25)
    return n * decay(len(n), 90) * 0.5


def sfx_collect():
    a = osc(note_freq(88), 0.05, "square", 0.5)
    b = osc(note_freq(95), 0.16, "square", 0.5)
    b = b * decay(len(b), 14)
    return cat(a * 0.8, b)


def sfx_life():
    seq = [72, 76, 79, 84, 88, 91]
    parts = [osc(note_freq(n), 0.07, "square", 0.5) * decay(int(SR * 0.07), 6) for n in seq]
    tail = osc(note_freq(96), 0.25, "triangle") * decay(int(SR * 0.25), 7)
    return cat(*parts, tail)


def sfx_stomp():
    d = 0.14
    s = osc(lambda t: 650 - 520 * (t / d), d, "square", 0.5) * decay(int(SR * d), 12)
    n = noise(d, 3, 0.3) * decay(int(SR * d), 30)
    return s * 0.8 + n * 0.5


def sfx_hurt():
    d = 0.32
    a = osc(lambda t: 520 - 300 * (t / d), d, "square", 0.5)
    b = osc(lambda t: 545 - 300 * (t / d), d, "square", 0.25)
    n = noise(d, 4, 0.5)
    e = decay(int(SR * d), 7)
    return (a * 0.5 + b * 0.4 + n * 0.3) * e


def sfx_fall():
    d = 0.7
    s = osc(lambda t: 900 * np.exp(-3.2 * t / d * 1.0), d, "square", 0.5)
    return s * env(len(s), 0.01, 0.1, 0.8, 0.2)


def sfx_checkpoint():
    seq = [60, 64, 67, 72, 76]
    parts = [osc(note_freq(n + 12), 0.06, "triangle") * 1.0 for n in seq]
    tail = osc(note_freq(84 + 12), 0.3, "square", 0.25) * decay(int(SR * 0.3), 8)
    return cat(*parts, tail)


def sfx_menu_move():
    s = osc(note_freq(84), 0.04, "square", 0.5)
    return s * decay(len(s), 40)


def sfx_menu_select():
    a = osc(note_freq(79), 0.05, "square", 0.5)
    b = osc(note_freq(91), 0.12, "square", 0.5) * decay(int(SR * 0.12), 15)
    return cat(a, b)


def sfx_drone_hit():
    d = 0.2
    s = osc(lambda t: 1200 - 900 * (t / d), d, "saw") * decay(int(SR * d), 10)
    return s


def jingle(notes, bpm, lead="square", bass=None):
    beat = 60 / bpm
    out = []
    for n, l in notes:
        d = l * beat
        if n is None:
            out.append(np.zeros(int(SR * d)))
        else:
            s = osc(note_freq(n), d, lead, 0.5) * env(int(SR * d), 0.005, 0.08, 0.7, min(0.08, d / 2))
            out.append(s)
    mel = cat(*out)
    if bass:
        bo = []
        for n, l in bass:
            d = l * beat
            bo.append(osc(note_freq(n), d, "triangle") * env(int(SR * d), 0.005, 0.05, 0.9, 0.03))
        b = cat(*bo)
        L = max(len(mel), len(b))
        mel = np.pad(mel, (0, L - len(mel)))
        b = np.pad(b, (0, L - len(b)))
        mel = mel * 0.6 + b * 0.5
    return mel


def sfx_level_complete():
    notes = [(72, .25), (76, .25), (79, .25), (84, .5), (79, .25), (84, 1.5)]
    bass = [(48, 1), (55, .5), (48, 1.5)]
    return jingle(notes, 150, bass=bass)


def sfx_game_over():
    notes = [(67, .5), (66, .5), (65, .5), (64, 1.5)]
    bass = [(43, .5), (42, .5), (41, .5), (40, 1.5)]
    return jingle(notes, 110, bass=bass)


def sfx_victory():
    notes = [(72, .25), (72, .25), (72, .25), (72, .75), (68, .75), (70, .75), (72, .5), (70, .25), (72, 2)]
    bass = [(48, 1.5), (44, .75), (46, .75), (48, 2.75)]
    return jingle(notes, 140, bass=bass)


# ------------------------------------------------------------------ música
class Song:
    def __init__(self, bpm, bars, seed):
        self.bpm = bpm
        self.step = 60 / bpm / 4  # semicolcheia
        self.n = int(round(bars * 16 * self.step * SR))
        self.buf = np.zeros(self.n + SR)
        self.rnd = random.Random(seed)

    def add(self, step_i, dur_steps, wave_data, vol):
        start = int(round(step_i * self.step * SR))
        end = start + len(wave_data)
        self.buf[start:end] += wave_data * vol

    def tone(self, step_i, dur_steps, midi, kind, vol, duty=0.5, rel=0.03):
        d = dur_steps * self.step
        s = osc(note_freq(midi), d, kind, duty)
        s = s * env(len(s), 0.004, 0.06, 0.65, min(rel, d / 2))
        self.add(step_i, dur_steps, s, vol)

    def kick(self, i, vol=0.9):
        d = 0.12
        s = osc(lambda t: 150 * np.exp(-25 * t) + 45, d, "sine") * decay(int(SR * d), 22)
        self.add(i, 2, s, vol)

    def snare(self, i, vol=0.5):
        d = 0.12
        n = noise(d, self.rnd.randint(0, 999), 0.6) * decay(int(SR * d), 25)
        self.add(i, 2, n, vol)

    def hat(self, i, vol=0.18):
        d = 0.03
        n = noise(d, self.rnd.randint(0, 999)) * decay(int(SR * d), 120)
        self.add(i, 1, n, vol)

    def render(self):
        return self.buf[: self.n]


SCALES = {"minor": [0, 2, 3, 5, 7, 8, 10], "major": [0, 2, 4, 5, 7, 9, 11]}


def compose(bpm, root, scale, prog, seed, drums="full", lead_oct=72, motif_density=0.62):
    """
    prog: lista de acordes, cada um (grau_raiz_semitons, [intervalos]) – um por compasso.
    Estrutura: A (4 compassos) A' (4) B (4) A (4) -> 16 compassos, loop perfeito.
    """
    song = Song(bpm, 16, seed)
    rnd = song.rnd
    sc = SCALES[scale]

    def scale_notes(lo, hi):
        out = []
        for octv in range(-2, 4):
            for s in sc:
                n = root + 12 * octv + s
                if lo <= n <= hi:
                    out.append(n)
        return out

    lead_pool = scale_notes(lead_oct - 7, lead_oct + 12)

    def make_motif(bar_chords, density):
        notes = []
        rhythm = []
        i = 0
        while i < 32:
            if rnd.random() < density or i % 8 == 0:
                ln = rnd.choice([2, 2, 2, 4, 1, 1, 3]) if i % 4 else rnd.choice([2, 4, 3])
                ln = min(ln, 32 - i)
                rhythm.append((i, ln))
                i += ln
            else:
                i += 2
        prev = lead_oct
        for st, ln in rhythm:
            chord_root, ints = bar_chords[st // 16]
            chord = [root + chord_root + x for x in ints]
            if st % 4 == 0:
                cands = [n for n in lead_pool if (n - root - chord_root) % 12 in [x % 12 for x in ints]]
            else:
                cands = lead_pool
            cands = sorted(cands, key=lambda n: abs(n - prev) + rnd.random() * 4)
            n = cands[0] if rnd.random() < 0.55 else cands[min(len(cands) - 1, rnd.randint(1, 3))]
            prev = n
            notes.append((st, ln, n))
        return notes

    phrases = []
    for half in range(2):
        chords = prog[half * 2: half * 2 + 2]
        phrases.append(make_motif(chords, motif_density))
    motif_b = [make_motif(prog[i: i + 2], motif_density + 0.1) for i in (0, 2)]

    def place_motif(motif, bar0, transpose=0, vol=0.22):
        for st, ln, n in motif:
            song.tone(bar0 * 16 + st, ln, n + transpose, "square", vol, duty=0.5)
            # eco (canal 2, duty 25%) -> dá "largura"
            song.tone(bar0 * 16 + st + 3, ln, n + transpose, "square", vol * 0.25, duty=0.25)

    # A: compassos 0-3
    place_motif(phrases[0], 0)
    place_motif(phrases[1], 2)
    # A': 4-7 (variação: segunda frase uma oitava acima no fim)
    place_motif(phrases[0], 4)
    place_motif(phrases[1], 6, 12 if scale == "major" else 0)
    # B: 8-11
    place_motif(motif_b[0], 8, 0, 0.2)
    place_motif(motif_b[1], 10, 0, 0.2)
    # A: 12-15
    place_motif(phrases[0], 12)
    place_motif(phrases[1], 14)

    # baixo (triângulo) e arpejo
    for bar in range(16):
        cr, ints = prog[bar % len(prog)]
        bass_root = root - 24 + cr
        pattern = [0, 0, 7, 0, 0, 12, 7, 0] if drums == "full" else [0, None, 7, None, 12, None, 7, None]
        for k, off in enumerate(pattern):
            if off is None:
                continue
            song.tone(bar * 16 + k * 2, 2, bass_root + off, "triangle", 0.42)
        for k in range(16):
            n = root + cr + ints[k % len(ints)] + (12 if (k // len(ints)) % 2 else 0)
            song.tone(bar * 16 + k, 1, n, "square", 0.06 if drums != "none" else 0.08, duty=0.125)
        # bateria
        if drums == "none":
            continue
        for k in range(16):
            if drums == "full":
                if k in (0, 8) or (k == 10 and bar % 2):
                    song.kick(bar * 16 + k)
                if k in (4, 12):
                    song.snare(bar * 16 + k)
                if k % 2 == 0:
                    song.hat(bar * 16 + k)
            else:
                if k == 0:
                    song.kick(bar * 16 + k, 0.5)
                if k in (4, 12):
                    song.hat(bar * 16 + k, 0.12)
    return song.render()


def music_menu():
    prog = [(0, [0, 4, 7, 11]), (9, [0, 3, 7, 10]), (5, [0, 4, 7, 11]), (7, [0, 4, 7, 10])]
    return compose(96, 60, "major", prog, seed=5, drums="light", lead_oct=72, motif_density=0.45)


def music_level():
    prog = [(0, [0, 3, 7]), (-4, [0, 4, 7]), (3, [0, 4, 7]), (-2, [0, 4, 7])]
    return compose(138, 57, "minor", prog, seed=12, drums="full", lead_oct=69)


def music_final():
    prog = [(0, [0, 3, 7]), (-4, [0, 4, 7]), (-2, [0, 4, 7]), (-5, [0, 4, 7])]
    return compose(156, 62, "minor", prog, seed=31, drums="full", lead_oct=74, motif_density=0.7)


SFX = {
    "jump": sfx_jump, "land": sfx_land, "step": sfx_step, "collect": sfx_collect,
    "extra_life": sfx_life, "stomp": sfx_stomp, "hurt": sfx_hurt, "fall": sfx_fall,
    "checkpoint": sfx_checkpoint, "menu_move": sfx_menu_move, "menu_select": sfx_menu_select,
    "drone_hit": sfx_drone_hit, "level_complete": sfx_level_complete,
    "game_over": sfx_game_over, "victory": sfx_victory,
}
MUSIC = {"music_menu": music_menu, "music_level": music_level, "music_final": music_final}


if __name__ == "__main__":
    out = sys.argv[1]
    os.makedirs(out, exist_ok=True)
    for name, fn in SFX.items():
        write(os.path.join(out, name + ".wav"), fn(), 0.55)
    for name, fn in MUSIC.items():
        write(os.path.join(out, name + ".wav"), fn(), 0.5)
        print(name, "ok")
    print("áudio gerado em", out)
