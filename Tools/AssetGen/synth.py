# -*- coding: utf-8 -*-
"""Síntesis de audio desde cero (numpy/scipy): osciladores, ruido, filtros, cuerda pulsada
(Karplus-Strong), voz por formantes, percusiones, reverberación y bucles sin clic."""
import math
import os

import numpy as np
from scipy import signal
from scipy.io import wavfile

SR = 44100
RNG = np.random.default_rng(1234)


def t_axis(dur):
    return np.arange(int(dur * SR)) / SR


def silence(dur):
    return np.zeros(int(dur * SR))


# ------------------------------------------------------------------ ruido
def white(dur, rng=None):
    return (rng or RNG).uniform(-1, 1, int(dur * SR))


def pink(dur, rng=None):
    w = white(dur, rng)
    b, a = [0.049922035, -0.095993537, 0.050612699, -0.004408786], [1, -2.494956002, 2.017265875, -0.522189400]
    x = signal.lfilter(b, a, w)
    return x / (np.max(np.abs(x)) + 1e-9)


def brown(dur, rng=None):
    x = np.cumsum(white(dur, rng))
    x = signal.lfilter([1, -1], [1, -0.995], x)
    return x / (np.max(np.abs(x)) + 1e-9)


# ------------------------------------------------------------------ filtros
def lp(x, f, order=2):
    sos = signal.butter(order, min(f, SR * 0.45), "low", fs=SR, output="sos")
    return signal.sosfilt(sos, x)


def hp(x, f, order=2):
    sos = signal.butter(order, max(10, f), "high", fs=SR, output="sos")
    return signal.sosfilt(sos, x)


def bp(x, f1, f2, order=2):
    sos = signal.butter(order, [max(10, f1), min(f2, SR * 0.45)], "band", fs=SR, output="sos")
    return signal.sosfilt(sos, x)


def peak(x, f, q=8.0):
    b, a = signal.iirpeak(min(f, SR * 0.45), q, fs=SR)
    return signal.lfilter(b, a, x)


def sweep_bp(x, f_start, f_end, q=6.0, steps=64):
    """Paso-banda que se desliza en el tiempo (por bloques con fundido)."""
    n = len(x)
    out = np.zeros(n)
    blk = max(256, n // steps)
    win = np.hanning(blk * 2)
    for i in range(0, n, blk):
        f = f_start * (f_end / f_start) ** (i / max(1, n))
        seg = x[max(0, i - blk // 2): i + blk + blk // 2]
        y = peak(seg, f, q)
        s0 = max(0, i - blk // 2)
        w = np.hanning(len(y))
        out[s0:s0 + len(y)] += y * w
    return out


# ------------------------------------------------------------------ envolventes
def env_ad(n, a, d, curve=4.0):
    a_n, d_n = int(a * SR), int(d * SR)
    e = np.zeros(n)
    a_n = max(1, min(a_n, n))
    e[:a_n] = np.linspace(0, 1, a_n)
    rest = n - a_n
    if rest > 0:
        k = np.linspace(0, 1, rest)
        e[a_n:] = np.exp(-curve * k * (rest / max(1, d_n)))
    return e


def env_adsr(n, a, d, s, r):
    e = np.ones(n) * s
    a_n, d_n, r_n = int(a * SR), int(d * SR), int(r * SR)
    a_n = max(1, min(a_n, n))
    e[:a_n] = np.linspace(0, 1, a_n)
    d_end = min(n, a_n + d_n)
    e[a_n:d_end] = np.linspace(1, s, d_end - a_n)
    r_n = min(r_n, n)
    if r_n > 0:
        e[-r_n:] *= np.linspace(1, 0, r_n)
    return e


def fade(x, fi=0.005, fo=0.01):
    x = x.copy()
    a, b = int(fi * SR), int(fo * SR)
    if a:
        x[:a] *= np.linspace(0, 1, a)
    if b:
        x[-b:] *= np.linspace(1, 0, b)
    return x


# ------------------------------------------------------------------ osciladores (frecuencia variable)
def phase(freq, n):
    f = np.asarray(freq, dtype=float)
    if f.ndim and len(f) != n:   # tolera diferencias de redondeo en la duración
        f = np.interp(np.linspace(0, len(f) - 1, n), np.arange(len(f)), f)
    f = np.broadcast_to(f, (n,))
    return 2 * np.pi * np.cumsum(f) / SR


def sine(freq, dur):
    n = int(dur * SR)
    return np.sin(phase(freq, n))


def saw(freq, dur, harmonics=24):
    n = int(dur * SR)
    ph = phase(freq, n)
    f0 = float(np.max(np.asarray(freq)))
    out = np.zeros(n)
    for k in range(1, harmonics + 1):
        if f0 * k > SR * 0.45:
            break
        out += np.sin(ph * k) / k
    return out * 0.6


def square(freq, dur, harmonics=20):
    n = int(dur * SR)
    ph = phase(freq, n)
    f0 = float(np.max(np.asarray(freq)))
    out = np.zeros(n)
    for k in range(1, harmonics * 2, 2):
        if f0 * k > SR * 0.45:
            break
        out += np.sin(ph * k) / k
    return out * 0.8


def vibrato(base, dur, rate=5.5, depth=0.012, delay=0.15):
    t = t_axis(dur)
    ramp = np.clip((t - delay) / 0.3, 0, 1)
    return base * (1 + depth * ramp * np.sin(2 * np.pi * rate * t))


def mtof(m):
    return 440.0 * 2 ** ((m - 69) / 12.0)


# ------------------------------------------------------------------ cuerda pulsada (guitarra) Karplus-Strong
def pluck(freq, dur, bright=0.5, decay=0.996, detune=0.0, rng=None):
    n = int(dur * SR)
    f = freq * (1 + detune)
    p = max(2, int(SR / f))
    buf = (rng or RNG).uniform(-1, 1, p)
    buf = lp(buf, 800 + bright * 6000, 1) if p > 16 else buf
    out = np.zeros(n)
    idx = 0
    b = buf.copy()
    for i in range(n):
        out[i] = b[idx]
        nxt = (idx + 1) % p
        b[idx] = decay * 0.5 * (b[idx] + b[nxt])
        idx = nxt
    # cuerpo de guitarra
    body = peak(out, 110, 2) * 0.4 + peak(out, 210, 3) * 0.3 + out
    return fade(body, 0.001, 0.05)


# ------------------------------------------------------------------ voz por formantes
VOWELS = {
    "a": [(800, 1.0, 80), (1150, 0.5, 90), (2900, 0.25, 120)],
    "e": [(400, 1.0, 70), (1600, 0.4, 80), (2700, 0.2, 100)],
    "i": [(270, 1.0, 60), (2300, 0.3, 90), (3000, 0.2, 100)],
    "o": [(450, 1.0, 70), (800, 0.5, 80), (2830, 0.15, 100)],
    "u": [(325, 1.0, 50), (700, 0.3, 60), (2530, 0.1, 100)],
    "m": [(250, 1.0, 60), (1000, 0.05, 100), (2500, 0.02, 100)],
}


def glottal(freq, dur, breath=0.05):
    n = int(dur * SR)
    if np.ndim(freq):
        n = len(freq)
        dur = n / SR
    ph = phase(freq, n) / (2 * np.pi)
    x = (ph % 1.0)
    pulse = np.where(x < 0.6, np.sin(np.pi * x / 0.6) ** 2, 0.0)
    pulse = np.diff(pulse, prepend=0) * 20
    return pulse + RNG.uniform(-1, 1, n) * breath


def fit(x, n):
    """Ajusta la longitud exacta (rellena o recorta)."""
    if len(x) >= n:
        return x[:n]
    return np.concatenate([x, np.zeros((n - len(x),) + x.shape[1:])])


def voice(freq, dur, vowel="a", breath=0.05, vowel_to=None):
    return fit(_voice(freq, dur, vowel, breath, vowel_to), int(dur * SR))


def _voice(freq, dur, vowel="a", breath=0.05, vowel_to=None):
    src = glottal(freq, dur, breath)
    out = np.zeros_like(src)
    forms = VOWELS[vowel]
    if vowel_to:
        a = VOWELS[vowel]
        b = VOWELS[vowel_to]
        half = len(src) // 2
        for (f1, g1, bw1), (f2, g2, bw2) in zip(a, b):
            out[:half] += peak(src[:half], f1, f1 / bw1) * g1
            out[half:] += peak(src[half:], f2, f2 / bw2) * g2
        return out / (np.max(np.abs(out)) + 1e-9)
    for f, g, bw in forms:
        out += peak(src, f, f / bw) * g
    return out / (np.max(np.abs(out)) + 1e-9)


# ------------------------------------------------------------------ percusión
def kick(dur=0.5, f0=120, f1=40):
    t = t_axis(dur)
    f = f1 + (f0 - f1) * np.exp(-t * 25)
    return sine(f, dur) * env_ad(len(t), 0.002, dur, 5)


def tom(freq, dur=0.6, noise=0.2, rng=None):
    t = t_axis(dur)
    f = freq * (1 + 0.6 * np.exp(-t * 18))
    x = sine(f, dur) + sine(f * 1.6, dur) * 0.3
    x += bp(white(dur, rng), freq, freq * 4) * noise
    return x * env_ad(len(t), 0.002, dur * 0.8, 4)


def wood(freq, dur=0.35, rng=None):
    """Teponaztli / bloque de madera."""
    t = t_axis(dur)
    x = sine(freq, dur) * 0.7 + sine(freq * 2.76, dur) * 0.3 + bp(white(dur, rng), freq, freq * 3) * 0.2
    return x * env_ad(len(t), 0.001, dur * 0.5, 7)


def snare(dur=0.25, rng=None):
    t = t_axis(dur)
    tone = sine(190 * (1 + 0.3 * np.exp(-t * 30)), dur) * 0.4
    nz = hp(white(dur, rng), 1500) * 0.8
    return (tone * env_ad(len(t), 0.001, 0.08, 6) + nz * env_ad(len(t), 0.001, dur, 5))


def hat(dur=0.08, rng=None):
    return hp(white(dur, rng), 6000) * env_ad(int(dur * SR), 0.001, dur, 6)


def shaker(dur=0.12, rng=None):
    return bp(white(dur, rng), 3000, 9000) * env_ad(int(dur * SR), 0.02, dur, 4)


def cymbal(dur=1.2, rng=None):
    x = hp(white(dur, rng), 4000) + hp(square(np.full(int(dur * SR), 523.0), dur), 3000) * 0.1
    return x * env_ad(len(x), 0.002, dur, 4)


# ------------------------------------------------------------------ espacio y mezcla
_IR_CACHE = {}


def reverb(x, size=1.6, wet=0.3, damp=4000, seed=7):
    key = (size, damp, seed)
    if key not in _IR_CACHE:
        rng = np.random.default_rng(seed)
        n = int(size * SR)
        ir = rng.uniform(-1, 1, n) * np.exp(-np.linspace(0, 7, n))
        ir = lp(ir, damp, 1)
        ir[0] = 0
        _IR_CACHE[key] = ir / np.sqrt(np.sum(ir ** 2))
    ir = _IR_CACHE[key]
    y = signal.fftconvolve(x, ir)[: len(x) + len(ir)]
    out = np.zeros(len(y))
    out[: len(x)] += x * (1 - wet * 0.5)
    out += y * wet
    return out


def stereo_reverb(x, size=2.0, wet=0.35, damp=4000):
    l = reverb(x, size, wet, damp, seed=7)
    r = reverb(x, size, wet, damp, seed=11)
    n = max(len(l), len(r))
    return np.stack([np.pad(l, (0, n - len(l))), np.pad(r, (0, n - len(r)))], axis=1)


def pan(x, p):
    """p: -1 izquierda .. +1 derecha. Devuelve estéreo."""
    a = (p + 1) * math.pi / 4
    return np.stack([x * math.cos(a), x * math.sin(a)], axis=1)


def place(buf, x, t, gain=1.0):
    """Suma x en buf a partir del segundo t (buf mono o estéreo)."""
    i = int(t * SR)
    if i >= len(buf):
        return
    n = min(len(x), len(buf) - i)
    if buf.ndim == 2 and x.ndim == 1:
        x = np.stack([x, x], axis=1)
    buf[i:i + n] += x[:n] * gain


def make_loop(x, xfade=0.5):
    """Bucle sin clic: el final se funde con el principio y se recorta."""
    n = int(xfade * SR)
    if len(x) <= 2 * n:
        return x
    head, body, tail = x[:n], x[n:-n] if x.ndim == 1 else x[n:-n], x[-n:]
    w = np.linspace(0, 1, n)
    if x.ndim == 2:
        w = w[:, None]
    mixed = tail * (1 - w) + head * w
    return np.concatenate([body, mixed])


def bitcrush(x, bits=6, down=4):
    q = 2 ** bits
    y = np.round(x * q) / q
    y = np.repeat(y[::down], down, axis=0)[: len(x)]
    return y


def wobble(x, depth=0.004, rate=0.7):
    """Desafina/tambalea la reproducción (efecto de ebriedad y de casete viejo)."""
    n = len(x)
    t = np.arange(n) / SR
    idx = np.arange(n) + depth * SR * np.sin(2 * np.pi * rate * t)
    idx = np.clip(idx, 0, n - 1)
    if x.ndim == 1:
        return np.interp(idx, np.arange(n), x)
    return np.stack([np.interp(idx, np.arange(n), x[:, c]) for c in range(x.shape[1])], axis=1)


def normalize(x, peak_db=-1.0):
    m = np.max(np.abs(x)) + 1e-9
    return x / m * (10 ** (peak_db / 20))


def save_wav(path, x, peak_db=-1.0):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    y = normalize(np.nan_to_num(x), peak_db)
    wavfile.write(path, SR, (y * 32767).astype(np.int16))


def sm(*xs):
    """Suma señales de distinta duración rellenando con silencio."""
    n = max(len(x) for x in xs)
    out = np.zeros((n,) + xs[0].shape[1:])
    for x in xs:
        out[: len(x)] += x
    return out
