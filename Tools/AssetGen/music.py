# -*- coding: utf-8 -*-
"""Música original de Senda de Ánimas: composiciones propias renderizadas con los
instrumentos sintéticos de synth.py (guitarra pulsada desafinada, violín, tambores
prehispánicos, banda de cantina y la canción de cuna tarareada por Lupe)."""
import os

import numpy as np

from px import ASSETS, write_meta_json
from synth import *  # noqa

AUD = os.path.join(ASSETS, "Audio", "Musica")
REG = []
R = np.random.default_rng(2026)


def out(name, x, loop):
    path = os.path.join(AUD, name + ".wav")
    save_wav(path, x, -2.0)
    REG.append(dict(name=name, path=os.path.relpath(path, os.path.dirname(ASSETS)).replace("\\", "/"),
                    group="Musica", loop=loop, seconds=round(len(x) / SR, 2)))


# ------------------------------------------------------------------ instrumentos
def guitar(m, dur, vel=0.7, detune=0.0, bright=0.5):
    return pluck(mtof(m), dur, bright, 0.9965, detune, rng=R) * vel


def violin(m, dur, vel=0.5, vib=0.012):
    f = vibrato(mtof(m), dur, 5.2, vib, 0.2)
    x = saw(f, dur, 18)
    x = lp(x, 3200) + peak(x, 450, 2) * 0.3 + peak(x, 2500, 3) * 0.2
    return x * env_adsr(int(dur * SR), 0.09, 0.1, 0.85, min(0.25, dur * 0.4)) * vel


def drone(m, dur, vel=0.4):
    x = saw(mtof(m), dur, 10) + saw(mtof(m) * 1.004, dur, 10) * 0.8 + sine(mtof(m) / 2, dur) * 0.5
    return lp(x, 380) * env_adsr(int(dur * SR), dur * 0.3, 0.2, 0.9, dur * 0.3) * vel


def tuba(m, dur, vel=0.7):
    x = square(mtof(m), dur, 8) * 0.6 + sine(mtof(m), dur) * 0.6
    return lp(x, 650) * env_adsr(int(dur * SR), 0.015, 0.08, 0.6, 0.06) * vel


def clarinet(m, dur, vel=0.5):
    f = vibrato(mtof(m), dur, 5.0, 0.008, 0.25)
    x = lp(square(f, dur, 10), 2600)
    return x * env_adsr(int(dur * SR), 0.03, 0.08, 0.8, min(0.08, dur * 0.3)) * vel


def trumpet(m, dur, vel=0.45):
    f = vibrato(mtof(m), dur, 5.5, 0.006, 0.2)
    x = lp(saw(f, dur, 20), 3800)
    return x * env_adsr(int(dur * SR), 0.025, 0.06, 0.75, 0.05) * vel


def reed_chord(ms, dur, vel=0.25):
    x = sum(square(mtof(m) * d, dur, 8) for m in ms for d in (0.997, 1.003))
    return lp(x, 2000) * env_adsr(int(dur * SR), 0.01, 0.05, 0.6, 0.05) * vel / len(ms)


def hum(m, dur, vel=0.5, vowel="m"):
    f = vibrato(mtof(m), dur, 4.8, 0.01, 0.25)
    x = voice(f, dur, vowel, 0.04)
    return x * env_adsr(int(dur * SR), 0.12, 0.1, 0.85, min(0.3, dur * 0.4)) * vel


class Song:
    def __init__(self, bpm, beats, tail=3.0):
        self.spb = 60.0 / bpm
        self.len = beats * self.spb
        self.buf = np.zeros((int((self.len + tail) * SR), 2))

    def add(self, x, beat, p=0.0, gain=1.0):
        place(self.buf, pan(x, p), beat * self.spb, gain)

    def notes(self, inst, seq, p=0.0, gain=1.0, **kw):
        """seq: lista de (beat, midi, duración_en_beats)."""
        for b, m, d in seq:
            if m is None:
                continue
            self.add(inst(m, d * self.spb + 0.05, **kw), b, p, gain)

    def render(self, wet=0.3, size=2.2, loop=True, xfade=1.0):
        mono_l, mono_r = self.buf[:, 0], self.buf[:, 1]
        l = reverb(mono_l, size, wet, 4000, seed=7)
        r = reverb(mono_r, size, wet, 4000, seed=11)
        n = min(len(l), len(r))
        st = np.stack([l[:n], r[:n]], axis=1)
        if loop:
            body = int(self.len * SR)
            # el eco que sobra al final se superpone al inicio: bucle sin corte
            tail = st[body:]
            st = st[:body].copy()
            k = min(len(tail), len(st))
            st[:k] += tail[:k]
            st = make_loop(np.concatenate([st, st[: int(xfade * SR)]]), xfade)
        return st


def arp(chords, start, beats_per_chord, pattern, octave_shift=0, step=0.5):
    """Arpegios: chords = lista de acordes (midis); pattern = índices dentro del acorde."""
    seq = []
    b = start
    for ch in chords:
        k = 0
        t = 0.0
        while t < beats_per_chord - 1e-6:
            idx = pattern[k % len(pattern)]
            seq.append((b + t, ch[idx % len(ch)] + 12 * (idx // len(ch)) + octave_shift, step * 2.5))
            t += step
            k += 1
        b += beats_per_chord
    return seq


Dm, Bb, Gm, A7, Eb, C, F, Am, G7, Cm = ([50, 57, 62, 65], [46, 53, 58, 62], [43, 50, 55, 58], [45, 52, 57, 61],
                                       [51, 58, 63, 67], [48, 55, 60, 64], [41, 48, 53, 57], [45, 52, 57, 60],
                                       [43, 50, 55, 59], [48, 55, 60, 63])


# ------------------------------------------------------------------ 1. Entremedio (ambiente de exploración)
def entremedio():
    s = Song(66, 48)
    prog = [Dm, Dm, Eb, Dm, Bb, Gm, A7, A7, Dm, Dm, Eb, Eb, Gm, Bb, A7, Dm]
    for i, ch in enumerate(prog):
        b = i * 3
        for j, idx in enumerate((0, 2, 3, 1, 2, 3)):
            if (i + j) % 7 == 6:
                continue  # silencios: la guitarra "se pierde"
            m = ch[idx % 4]
            s.add(guitar(m, 2.2, 0.55, detune=R.uniform(-0.012, 0.012), bright=0.35), b + j * 0.5, p=-0.25)
    s.add(drone(38, s.len * 0.5), 0, 0.0, 0.8)
    s.add(drone(38, s.len * 0.5), 24, 0.0, 0.8)
    for b in range(0, 48, 6):
        s.add(tom(62, 1.6, 0.25, R), b, 0.2, 0.55)
    # violín lejano en la segunda mitad
    s.notes(violin, [(24, 74, 5), (30, 75, 4), (36, 74, 3), (40, 72, 3), (44, 73, 4)], p=0.35, gain=0.35)
    out("Musica_Entremedio_Ambiente", s.render(0.35, 3.0), True)


# ------------------------------------------------------------------ 2. Tensión (amenaza cercana)
def tension():
    s = Song(88, 32)
    for b in range(32):
        s.add(wood(330 if b % 4 in (0, 3) else 250, 0.3, R), b, -0.3, 0.6 if b % 4 == 0 else 0.4)
        if b % 2 == 0:
            s.add(tom(55, 0.9, 0.2, R), b, 0.0, 0.6)
    s.add(drone(38, s.len), 0, 0, 0.7)
    for b in (0, 8, 16, 24):
        s.add(violin(62, 7.5 * s.spb, 0.35, vib=0.02), b, 0.4)
        s.add(violin(63, 7.5 * s.spb, 0.3, vib=0.025), b + 2, -0.4)   # segunda menor que roza
    for b in range(0, 32, 1):
        s.add(guitar(38, 0.6, 0.35, bright=0.2), b + 0.5, -0.1)
    out("Musica_Tension", s.render(0.3, 2.5), True)


# ------------------------------------------------------------------ 3. Persecución
def persecucion():
    s = Song(140, 64)
    for b in np.arange(0, 64, 0.5):
        if b % 1 == 0:
            s.add(kick(0.3, 110, 40), b, 0, 0.8)
        s.add(tom(90 if (b * 2) % 4 < 2 else 120, 0.3, 0.3, R), b, 0.25, 0.5)
        if b % 2 == 1:
            s.add(snare(0.2, R), b, -0.1, 0.45)
    riff = [62, 63, 66, 63, 62, 61, 62, 69]   # re menor armónico
    seq = []
    for bar in range(16):
        shift = [0, 0, -2, -4][bar // 2 % 4]
        for k in range(8):
            seq.append((bar * 4 + k * 0.5, riff[k] + shift + 12, 0.45))
    s.notes(violin, seq, p=0.3, gain=0.5, vib=0.004)
    for bar in range(16):
        root = [38, 38, 36, 34][bar // 2 % 4]
        for k in (0, 1.5, 2, 3):
            s.add(guitar(root, 0.5, 0.6, bright=0.6), bar * 4 + k, -0.35)
    s.add(silbato_corto(), 0, 0.0, 0.25)
    s.add(silbato_corto(), 32, 0.0, 0.25)
    out("Musica_Persecucion", s.render(0.22, 1.8), True)


def silbato_corto():
    n = int(1.6 * SR)
    air = white(1.6, R)
    x = sum(sweep_bp(air, f, f * 1.05, 30) * g for f, g in ((1150, 1.0), (1480, 0.6), (1870, 0.4)))
    return x * env_adsr(n, 0.2, 0.3, 0.8, 0.6)


# ------------------------------------------------------------------ 4. Canción de cuna (tema de la familia)
CUNA = [  # (beat, midi, duración) en 3/4, fa mayor — melodía original
    (0, 69, 2), (2, 67, 1), (3, 65, 3), (6, 67, 1), (7, 69, 1), (8, 70, 1), (9, 69, 3),
    (12, 72, 2), (14, 70, 1), (15, 69, 1), (16, 67, 1), (17, 65, 1), (18, 67, 6),
    (24, 69, 2), (26, 67, 1), (27, 65, 2), (29, 62, 1), (30, 64, 1), (31, 65, 1), (32, 67, 1), (33, 69, 3),
    (36, 70, 1), (37, 69, 1), (38, 67, 1), (39, 65, 1), (40, 64, 1), (41, 67, 1), (42, 65, 6),
]
CUNA_CH = [F, F, C, F, F, Dm, C, C, F, Dm, C, F, Bb, C, F, F]


def guitar_bed(s, chords, beats=3, gain=0.45, p=-0.3, detune=0.0):
    for i, ch in enumerate(chords):
        b = i * beats
        s.add(guitar(ch[0] - 12 if ch[0] > 47 else ch[0], 2.5, 0.6, detune), b, p, gain)
        for j, idx in enumerate((1, 2, 3, 2)[: beats + 1]):
            if j == 0:
                continue
            s.add(guitar(ch[idx] + 12, 1.6, 0.4, detune, 0.45), b + j, p, gain)


def cuna():
    s = Song(72, 48)
    guitar_bed(s, CUNA_CH)
    s.notes(hum, CUNA, p=0.1, gain=0.8, vowel="m")
    out("Musica_CancionDeCuna", s.render(0.35, 2.8), True)


def menu():
    s = Song(58, 48)
    prog = [Dm, Dm, Gm, Dm, Bb, Gm, A7, A7, Dm, Dm, Gm, Dm, Bb, A7, Dm, Dm]
    guitar_bed(s, prog, gain=0.4, detune=0.006)
    mel = [(b, m - 3 if m in (69, 72) else m - 3, d) for b, m, d in CUNA[:13]]   # el tema en modo menor
    mel = [(b + 12, m - 2, d) for b, m, d in CUNA[:13]]
    s.notes(violin, mel, p=0.3, gain=0.35, vib=0.015)
    s.add(drone(38, s.len), 0, 0, 0.5)
    out("Musica_MenuPrincipal", s.render(0.4, 3.0), True)


# ------------------------------------------------------------------ 5. Cantina (la fiesta eterna)
CANTINA_MEL = [  # 2/4 a 126 bpm, do mayor — melodía original estilo polca norteña
    (0, 67, 0.5), (0.5, 72, 0.5), (1, 76, 0.5), (1.5, 74, 0.5), (2, 72, 1), (3, 67, 0.5), (3.5, 69, 0.5),
    (4, 71, 0.5), (4.5, 74, 0.5), (5, 77, 0.5), (5.5, 76, 0.5), (6, 74, 1), (7, 71, 0.5), (7.5, 72, 0.5),
    (8, 74, 0.5), (8.5, 76, 0.5), (9, 77, 0.5), (9.5, 79, 0.5), (10, 76, 0.5), (10.5, 74, 0.5), (11, 72, 0.5), (11.5, 71, 0.5),
    (12, 72, 1), (13, 79, 0.5), (13.5, 77, 0.5), (14, 76, 0.5), (14.5, 74, 0.5), (15, 72, 1),
]
CANTINA_CH = [C, C, G7, G7, G7, G7, C, C]


def cantina_song(bars_rep=4):
    s = Song(126, 16 * bars_rep)
    for rep in range(bars_rep):
        base = rep * 16
        for i, ch in enumerate(CANTINA_CH):
            b = base + i * 2
            root, fifth = ch[0] - 12, ch[1] - 12
            s.add(tuba(root, 0.4), b, -0.1, 0.9)
            s.add(tuba(fifth, 0.4), b + 1, -0.1, 0.8)
            s.add(reed_chord(ch[1:], 0.25), b + 0.5, 0.35, 1.0)
            s.add(reed_chord(ch[1:], 0.25), b + 1.5, 0.35, 1.0)
            s.add(snare(0.18, R), b + 0.5, 0.1, 0.35)
            s.add(snare(0.18, R), b + 1.5, 0.1, 0.35)
            s.add(kick(0.25, 90, 45), b, 0, 0.6)
        inst = clarinet if rep % 2 == 0 else trumpet
        s.notes(inst, [(base + b, m, d) for b, m, d in CANTINA_MEL], p=0.2, gain=0.55)
        if rep % 2 == 1:
            s.notes(clarinet, [(base + b, m - 4, d) for b, m, d in CANTINA_MEL], p=-0.25, gain=0.3)   # segunda voz
        s.add(cymbal(1.0, R), base, 0.3, 0.2)
    return s


def cantina():
    s = cantina_song(4)
    clean = s.render(0.18, 1.2)
    out("Musica_Cantina", clean, True)
    # versión distorsionada: tambaleante, sucia y más lenta
    slow = wobble(clean, 0.006, 0.45)
    idx = np.arange(0, len(slow), 0.94)
    slow = np.stack([np.interp(idx, np.arange(len(slow)), slow[:, c]) for c in range(2)], axis=1)
    dirty = bitcrush(slow, 7, 3) * 0.5 + lp(slow, 1800) * 0.6
    dirty = np.stack([reverb(dirty[:, 0], 2.5, 0.35, 2500)[: len(dirty)], reverb(dirty[:, 1], 2.5, 0.35, 2500, seed=11)[: len(dirty)]], 1)
    out("Musica_Cantina_Distorsionada", make_loop(dirty, 0.8), True)
    return clean


# ------------------------------------------------------------------ 6. Finales
def final_amanecer():
    s = Song(66, 60, tail=4.0)
    guitar_bed(s, CUNA_CH + [F, Bb, C, F], gain=0.4)
    s.notes(hum, CUNA, p=0.0, gain=0.7, vowel="u")
    s.notes(violin, [(b + 0.5, m - 5, d) for b, m, d in CUNA[::2]], p=0.35, gain=0.25, vib=0.01)
    s.add(guitar(53, 4.0, 0.6), 48); s.add(guitar(57, 4.0, 0.5), 48.3); s.add(guitar(60, 4.0, 0.5), 48.6); s.add(guitar(65, 4.0, 0.5), 48.9)
    s.notes(hum, [(48, 65, 6), (54, 69, 6)], gain=0.6, vowel="o")
    x = s.render(0.4, 3.0, loop=False)
    out("Musica_FinalAmanecer", fade(x[:, 0], 0.5, 3.0)[:, None] * [1, 1] if False else np.stack([fade(x[:, 0], 0.3, 3.0), fade(x[:, 1], 0.3, 3.0)], 1), False)


def final_fiesta(clean):
    seg = clean[: int(24 * SR)]
    n = len(seg)
    # la fiesta se va frenando hasta detenerse
    rate = np.linspace(1.0, 0.35, n)
    pos = np.cumsum(rate)
    pos = pos[pos < n - 1]
    slow = np.stack([np.interp(pos, np.arange(n), seg[:, c]) for c in range(2)], axis=1)
    slow = slow * np.linspace(1, 0.15, len(slow))[:, None]
    slow = np.stack([lp(slow[:, c], 1500) for c in range(2)], 1)
    tail = np.zeros((int(8 * SR), 2))
    dr = drone(26, 7.5, 0.6)
    tail[: len(dr)] += np.stack([dr, dr], 1)
    out("Musica_FinalFiestaEterna", np.concatenate([slow, tail]), False)


def stinger_recuerdo():
    s = Song(72, 12, tail=3.0)
    s.notes(hum, CUNA[:5], gain=0.8, vowel="m")
    s.add(guitar(53, 3.0, 0.5), 0); s.add(guitar(60, 3.0, 0.4), 0.5); s.add(guitar(65, 3.0, 0.4), 1.0)
    x = s.render(0.45, 3.0, loop=False)
    out("Stinger_Recuerdo", np.stack([fade(x[:, 0], 0.05, 1.5), fade(x[:, 1], 0.05, 1.5)], 1), False)


def build():
    REG.clear()
    entremedio(); tension(); persecucion(); cuna(); menu()
    clean = cantina()
    final_amanecer(); final_fiesta(clean); stinger_recuerdo()
    write_meta_json(os.path.join(AUD, "Musica.json"), dict(items=REG))


if __name__ == "__main__":
    build()
    for r in REG:
        print(r["name"], r["seconds"], "s")
