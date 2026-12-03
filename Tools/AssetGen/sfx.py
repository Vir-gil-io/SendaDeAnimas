# -*- coding: utf-8 -*-
"""Efectos de sonido y ambientes de Senda de Ánimas, sintetizados desde cero."""
import os

import numpy as np

from px import ASSETS, write_meta_json
from synth import *  # noqa

AUD = os.path.join(ASSETS, "Audio")
REG = []


def out(group, folder, name, x, loop=False, peak_db=-1.0, stereo=False):
    path = os.path.join(AUD, folder, name + ".wav")
    save_wav(path, x, peak_db)
    REG.append(dict(name=name, path=os.path.relpath(path, os.path.dirname(ASSETS)).replace("\\", "/"),
                    group=group, loop=loop, seconds=round(len(x) / SR, 2)))


def rng(seed):
    return np.random.default_rng(seed)


# ------------------------------------------------------------------ Juan
def pasos():
    for i in range(4):
        r = rng(10 + i)
        d = 0.18
        x = lp(brown(d, r), 500 + i * 60) * env_ad(int(d * SR), 0.003, 0.09, 6)
        x += bp(white(d, r), 1500, 4000) * env_ad(int(d * SR), 0.001, 0.03, 8) * 0.25
        out("Efectos", "SFX/Juan", f"Paso_Tierra_{i + 1:02d}", x)
        # agua: chapoteo
        d = 0.35
        x = bp(white(d, r), 600, 3500) * env_ad(int(d * SR), 0.005, 0.25, 4)
        for k in range(5):
            f = 900 + r.uniform(0, 1500)
            bub = sine(np.linspace(f, f * 1.8, int(0.05 * SR)), 0.05) * env_ad(int(0.05 * SR), 0.001, 0.05, 5)
            place(x, bub * 0.3, 0.03 + k * 0.04)
        out("Efectos", "SFX/Juan", f"Paso_Agua_{i + 1:02d}", reverb(x, 0.4, 0.15))
        # madera
        d = 0.22
        x = wood(160 + i * 15, d, r) * 0.7 + lp(white(len(wood(160, d)) / SR, r), 900) * env_ad(int(d * SR), 0.001, 0.05, 6) * 0.5
        out("Efectos", "SFX/Juan", f"Paso_Madera_{i + 1:02d}", reverb(x, 0.5, 0.2))


def juan_cuerpo():
    r = rng(30)
    d = 0.3
    out("Efectos", "SFX/Juan", "Salto", lp(white(d, r), 1200) * env_ad(int(d * SR), 0.01, 0.15, 5) * 0.6
        + lp(brown(d, r), 300) * env_ad(int(d * SR), 0.002, 0.05, 6))
    d = 0.4
    out("Efectos", "SFX/Juan", "Aterrizaje", sm(kick(d, 90, 35) * 0.8, lp(brown(d, r), 600) * env_ad(int(d * SR), 0.002, 0.2, 5)))
    d = 0.35
    out("Efectos", "SFX/Juan", "Agacharse_Ropa", bp(white(d, r), 800, 5000) * env_ad(int(d * SR), 0.05, 0.2, 3) * 0.6)
    # respiración agitada (bucle)
    buf = silence(4.0)
    for k in range(6):
        inh = bp(pink(0.28, r), 500, 2500) * env_ad(int(0.28 * SR), 0.08, 0.2, 2)
        exh = bp(pink(0.35, r), 300, 1800) * env_ad(int(0.35 * SR), 0.03, 0.3, 3)
        place(buf, inh * 0.6, k * 0.66)
        place(buf, exh * 0.8, k * 0.66 + 0.3)
    out("Efectos", "SFX/Juan", "Respiracion_Agitada_Loop", make_loop(buf, 0.2), loop=True)
    d = 0.9
    out("Efectos", "SFX/Juan", "Contener_Respiracion", bp(pink(d, r), 400, 2000) * env_ad(int(d * SR), 0.3, 0.4, 2) * 0.7)
    d = 1.0
    x = bp(pink(d, r), 300, 2500) * env_ad(int(d * SR), 0.01, 0.5, 2)
    x[int(0.45 * SR):] += bp(pink(d - 0.45, r), 300, 2000) * env_ad(int((d - 0.45) * SR), 0.05, 0.4, 2) * 0.8
    out("Efectos", "SFX/Juan", "Jadeo_Soltar_Aire", x)
    # latidos (bucle a 96 lpm)
    beat = 60 / 96
    buf = silence(beat * 8)
    for k in range(8):
        place(buf, kick(0.25, 70, 38) * 0.9, k * beat)
        place(buf, kick(0.22, 60, 35) * 0.6, k * beat + 0.16)
    out("Efectos", "SFX/Juan", "Latidos_Loop", lp(buf, 400), loop=True)
    beat = 60 / 140
    buf = silence(beat * 8)
    for k in range(8):
        place(buf, kick(0.2, 75, 38), k * beat)
        place(buf, kick(0.18, 62, 35) * 0.6, k * beat + 0.13)
    out("Efectos", "SFX/Juan", "Latidos_Rapidos_Loop", lp(buf, 400), loop=True)
    d = 0.6
    hit = sm(kick(d, 140, 40), lp(white(d, r), 2500) * env_ad(int(d * SR), 0.001, 0.06, 8) * 0.8)
    grunt = voice(np.linspace(150, 110, int(0.35 * SR)), 0.35, "u", 0.2) * env_ad(int(0.35 * SR), 0.01, 0.3, 3) * 0.5
    place(hit, grunt, 0.04)
    out("Efectos", "SFX/Juan", "Golpe_Herido", reverb(hit, 0.6, 0.2))
    d = 0.5
    out("Efectos", "SFX/Juan", "Caer_Rodillas", sm(kick(d, 80, 30), lp(brown(d, r), 500) * env_ad(int(d * SR), 0.002, 0.3, 4) * 0.6))
    # arrastre (bucle)
    d = 3.0
    x = bp(brown(d, r), 120, 900) * (0.6 + 0.4 * np.sin(np.linspace(0, 18, int(d * SR))) ** 2)
    out("Efectos", "SFX/Juan", "Arrastre_Loop", make_loop(x, 0.3), loop=True)


def objetos():
    r = rng(50)
    # farol
    d = 0.7
    strike = bp(white(0.12, r), 2000, 8000) * env_ad(int(0.12 * SR), 0.001, 0.1, 4)
    whoosh = bp(pink(0.5, r), 300, 1500) * env_ad(int(0.5 * SR), 0.05, 0.4, 3)
    x = silence(d)
    place(x, strike, 0); place(x, whoosh * 0.8, 0.1)
    out("Efectos", "SFX/Objetos", "Farol_Encender", x)
    d = 0.35
    out("Efectos", "SFX/Objetos", "Farol_Apagar", sm(bp(pink(d, r), 200, 1200) * env_ad(int(d * SR), 0.005, 0.2, 5),
        wood(1800, 0.08, r) * 0.15))
    d = 4.0
    crack = lp(pink(d, r), 1200) * 0.25
    for _ in range(40):
        t = r.uniform(0, d - 0.05)
        place(crack, hp(white(0.01, r), 2000) * env_ad(int(0.01 * SR), 0.0005, 0.01, 6) * r.uniform(0.2, 0.7), t)
    out("Ambiente", "SFX/Objetos", "Farol_Llama_Loop", make_loop(crack, 0.3), loop=True, peak_db=-8)
    d = 1.2
    sput = silence(d)
    for k in range(5):
        place(sput, bp(pink(0.12, r), 200, 900) * env_ad(int(0.12 * SR), 0.005, 0.1, 5) * (1 - k * 0.15), k * 0.22)
    out("Efectos", "SFX/Objetos", "Farol_Sin_Combustible", sput)
    # recoger lata (metal)
    d = 0.8
    x = sum(sine(f, d) * env_ad(int(d * SR), 0.001, d * w, 5) * g for f, w, g in ((620, 0.6, 0.5), (1430, 0.4, 0.3), (2350, 0.3, 0.2)))
    x += hp(white(d, r), 3000) * env_ad(int(d * SR), 0.001, 0.02, 8) * 0.4
    out("Efectos", "SFX/Objetos", "Recoger_Lata", reverb(x, 0.6, 0.15))
    d = 0.4
    out("Efectos", "SFX/Objetos", "Recoger_Objeto", sm(bp(white(d, r), 600, 4000) * env_ad(int(d * SR), 0.01, 0.15, 4) * 0.5,
        wood(700, 0.15, r) * 0.4))
    # recuerdo (campanitas cálidas)
    d = 2.5
    x = silence(d)
    for k, m in enumerate((74, 78, 81, 86)):
        n = sine(mtof(m), 1.6) * env_ad(int(1.6 * SR), 0.005, 1.4, 4) + sine(mtof(m) * 2.01, 1.6) * env_ad(int(1.6 * SR), 0.005, 0.6, 5) * 0.3
        place(x, n * 0.5, k * 0.12)
    out("Efectos", "SFX/Objetos", "Recoger_Recuerdo", stereo_reverb(x, 2.5, 0.4), stereo=True)
    # beber
    d = 0.4
    out("Efectos", "SFX/Objetos", "Destapar_Botella", sine(np.linspace(500, 900, int(0.06 * SR)), 0.06).tolist() and
        np.concatenate([sine(np.linspace(500, 900, int(0.06 * SR)), 0.06) * env_ad(int(0.06 * SR), 0.001, 0.06, 4), silence(0.05),
                        bp(white(0.25, r), 1000, 5000) * env_ad(int(0.25 * SR), 0.01, 0.2, 4) * 0.4]))
    d = 1.6
    x = silence(d)
    for k in range(5):
        g = sine(np.linspace(260, 160, int(0.18 * SR)), 0.18) * env_ad(int(0.18 * SR), 0.01, 0.15, 3)
        g += bp(white(0.18, r), 300, 1200) * env_ad(int(0.18 * SR), 0.01, 0.12, 4) * 0.3
        place(x, g, 0.1 + k * 0.25)
    place(x, bp(pink(0.4, r), 300, 2000) * env_ad(int(0.4 * SR), 0.01, 0.3, 3) * 0.5, 1.25)
    out("Efectos", "SFX/Objetos", "Beber_Trago", x)
    # copal
    d = 2.2
    x = bp(pink(d, r), 300, 3000) * env_ad(int(d * SR), 0.15, 1.5, 3)
    for _ in range(30):
        place(x, hp(white(0.008, r), 3000) * r.uniform(0.1, 0.4), r.uniform(0.2, d - 0.1))
    out("Efectos", "SFX/Objetos", "Copal_Usar", reverb(x, 1.0, 0.3))
    # altar: campana suave
    d = 4.0
    x = silence(d)
    bell = sum(sine(440 * h, 3.5) * env_ad(int(3.5 * SR), 0.002, 3.5 / (1 + i), 4) * g
               for i, (h, g) in enumerate(((1, 1.0), (2.76, 0.4), (5.4, 0.2), (8.93, 0.1))))
    place(x, bell * 0.7, 0)
    pad = (voice(220, 3.0, "o", 0.02) + voice(277.2, 3.0, "o", 0.02) * 0.7) * env_adsr(int(3.0 * SR), 0.8, 0.5, 0.6, 1.2) * 0.25
    place(x, pad, 0.3)
    out("Efectos", "SFX/Objetos", "Altar_Guardar", stereo_reverb(x, 3.0, 0.45), stereo=True)
    # escondites
    d = 0.6
    out("Efectos", "SFX/Objetos", "Esconderse_Milpa", bp(white(d, r), 1500, 7000) * env_ad(int(d * SR), 0.03, 0.4, 3) * 0.7)
    out("Efectos", "SFX/Objetos", "Salir_Milpa", bp(white(d * 0.8, r), 1200, 6000) * env_ad(int(d * 0.8 * SR), 0.02, 0.3, 3) * 0.6)
    out("Efectos", "SFX/Objetos", "Esconderse_Barril", sm(wood(140, 0.4, r), wood(210, 0.3, r) * 0.5))
    d = 0.7
    creak = sweep_bp(saw(np.linspace(90, 70, int(d * SR)), d), 900, 1600, 10) * env_ad(int(d * SR), 0.05, 0.5, 3)
    out("Efectos", "SFX/Objetos", "Esconderse_Cama", creak * 0.6 + lp(brown(d, r), 400) * 0.3)
    d = 1.4
    x = sweep_bp(saw(np.linspace(80, 60, int(d * SR)), d), 500, 1400, 12) * env_ad(int(d * SR), 0.1, 1.0, 2)
    out("Efectos", "SFX/Objetos", "Puerta_Rechinido", reverb(x, 0.8, 0.25))
    d = 0.35
    out("Efectos", "SFX/Objetos", "Reloj_Tic_Atorado", reverb(wood(2400, 0.05, r) * 0.6, 1.2, 0.4))


def hachi():
    r = rng(70)
    for i, f0 in enumerate((520, 470, 560)):
        d = 0.32
        f = np.concatenate([np.linspace(f0 * 0.8, f0 * 1.15, int(0.06 * SR)), np.linspace(f0 * 1.15, f0 * 0.7, int((d - 0.06) * SR))])
        x = voice(f, len(f) / SR, "a", 0.35, vowel_to="u") * env_ad(len(f), 0.005, 0.22, 4)
        x += bp(white(len(f) / SR, r), 800, 3000) * env_ad(len(f), 0.002, 0.05, 6) * 0.3
        out("Voces", "SFX/Hachi", f"Ladrido_{i + 1:02d}", reverb(x, 0.6, 0.15))
    d = 0.3
    f = np.concatenate([np.linspace(420, 610, int(0.05 * SR)), np.linspace(610, 380, int(0.25 * SR))])
    x = voice(f, len(f) / SR, "a", 0.3) * env_ad(len(f), 0.003, 0.25, 4)
    out("Voces", "SFX/Hachi", "Ladrido_Revelar", stereo_reverb(x, 2.2, 0.5), stereo=True)
    d = 2.0
    f = 95 + 8 * np.sin(np.linspace(0, 30, int(d * SR)))
    x = voice(f, d, "o", 0.6) * env_adsr(int(d * SR), 0.15, 0.2, 0.8, 0.4)
    x *= 0.7 + 0.3 * np.sign(np.sin(np.linspace(0, 160, int(d * SR))))
    out("Voces", "SFX/Hachi", "Grunido", lp(x, 1800))
    d = 1.0
    x = silence(d)
    for k in range(4):
        place(x, bp(pink(0.09, r), 1500, 6000) * env_ad(int(0.09 * SR), 0.01, 0.07, 4), k * 0.2)
    out("Voces", "SFX/Hachi", "Olfatear", x)
    d = 1.1
    out("Voces", "SFX/Hachi", "Gemido", voice(np.linspace(900, 700, int(d * SR)) * (1 + 0.03 * np.sin(np.linspace(0, 40, int(d * SR)))),
                                              d, "i", 0.25, vowel_to="u") * env_adsr(int(d * SR), 0.1, 0.2, 0.7, 0.4))
    d = 2.4
    x = silence(d)
    for k in range(8):
        place(x, bp(pink(0.12, r), 700, 3000) * env_ad(int(0.12 * SR), 0.01, 0.1, 3) * (0.8 if k % 2 else 0.5), k * 0.3)
    out("Voces", "SFX/Hachi", "Jadeo_Perro_Loop", make_loop(x, 0.1), loop=True)
    for i in range(3):
        d = 0.08
        out("Efectos", "SFX/Hachi", f"Paso_Perro_{i + 1:02d}", lp(brown(d, rng(80 + i)), 900) * env_ad(int(d * SR), 0.002, 0.05, 6))


def enemigos():
    r = rng(90)
    # La Llorona: lamentos "¡aaay!" con caída y vibrato
    for i, (f0, f1) in enumerate(((620, 380), (700, 330), (560, 300))):
        d = 2.6
        f = np.geomspace(f0, f1, int(d * SR)) * (1 + 0.025 * np.sin(np.linspace(0, 2 * np.pi * 6 * d, int(d * SR))))
        x = voice(f, d, "a", 0.25, vowel_to="i") * env_adsr(int(d * SR), 0.25, 0.3, 0.8, 0.9)
        out("Voces", "SFX/Enemigos/Llorona", f"Llorona_Lamento_{i + 1:02d}", stereo_reverb(x, 3.0, 0.55), stereo=True)
    d = 1.4
    f = np.concatenate([np.geomspace(500, 1300, int(0.4 * SR)), np.geomspace(1300, 900, int(1.0 * SR))])
    x = voice(f, d, "a", 0.5) * env_adsr(int(d * SR), 0.05, 0.2, 0.8, 0.5)
    x += sweep_bp(white(d, r), 1500, 3000, 4) * 0.3
    out("Voces", "SFX/Enemigos/Llorona", "Llorona_Grito_Alerta", stereo_reverb(x, 2.5, 0.45), stereo=True)
    d = 8.0
    buf = silence(d)
    for k in range(5):
        seg = voice(np.geomspace(480 + k * 20, 340, int(1.5 * SR)) * (1 + 0.04 * np.sin(np.linspace(0, 60, int(1.5 * SR)))),
                    1.5, "u", 0.3) * env_adsr(int(1.5 * SR), 0.2, 0.2, 0.7, 0.6)
        place(buf, seg * 0.6, k * 1.6)
    out("Voces", "SFX/Enemigos/Llorona", "Llorona_Llanto_Loop", make_loop(stereo_reverb(buf, 3.0, 0.6), 0.6), loop=True, stereo=True)
    d = 1.5
    out("Voces", "SFX/Enemigos/Llorona", "Llorona_Aturdida",
        voice(np.geomspace(800, 200, int(d * SR)), d, "o", 0.4) * env_ad(int(d * SR), 0.01, 1.2, 3))
    # La Lechuza
    d = 2.0
    buf = silence(d)
    for k in range(4):
        place(buf, lp(pink(0.3, r), 700) * env_ad(int(0.3 * SR), 0.06, 0.2, 3), k * 0.5)
    out("Efectos", "SFX/Enemigos/Lechuza", "Lechuza_Aleteo_Loop", make_loop(buf, 0.1), loop=True)
    d = 1.3
    f = np.geomspace(1800, 1100, int(d * SR)) * (1 + 0.05 * np.sin(np.linspace(0, 200, int(d * SR))))
    x = voice(f, d, "i", 0.7) * env_adsr(int(d * SR), 0.02, 0.2, 0.7, 0.5) + sweep_bp(white(d, r), 2500, 4000, 3) * 0.4
    out("Voces", "SFX/Enemigos/Lechuza", "Lechuza_Chillido", stereo_reverb(x, 2.0, 0.4), stereo=True)
    d = 1.0
    out("Efectos", "SFX/Enemigos/Lechuza", "Lechuza_Picada", sweep_bp(pink(d, r), 300, 2500, 3) * env_ad(int(d * SR), 0.6, 0.4, 3))
    # El Nahual
    d = 0.4
    f = np.concatenate([np.linspace(400, 600, int(0.06 * SR)), np.linspace(600, 300, int(0.34 * SR))])
    x = voice(f, d, "a", 0.4, vowel_to="u") * env_ad(len(f), 0.005, 0.3, 4)
    out("Voces", "SFX/Enemigos/Nahual", "Nahual_Ladrido_Falso", reverb(wobble(bitcrush(x, 7, 2), 0.002, 9), 1.2, 0.35))
    d = 2.2
    f = np.geomspace(110, 70, int(d * SR))
    x = voice(f, d, "o", 0.8) * env_adsr(int(d * SR), 0.3, 0.3, 0.8, 0.6)
    x += voice(f * 1.5, d, "a", 0.4) * env_adsr(int(d * SR), 0.6, 0.3, 0.6, 0.6) * 0.5
    out("Voces", "SFX/Enemigos/Nahual", "Nahual_Revelacion", stereo_reverb(lp(x, 2500), 2.0, 0.4), stereo=True)
    d = 1.6
    out("Voces", "SFX/Enemigos/Nahual", "Nahual_Grunido", lp(voice(85 + 10 * np.sin(np.linspace(0, 40, int(d * SR))), d, "o", 0.8), 1500)
        * env_adsr(int(d * SR), 0.1, 0.2, 0.8, 0.4))
    # El Charro Negro
    d = 2.2
    buf = silence(d)
    for k in range(5):
        seg = voice(np.linspace(150 - k * 6, 120 - k * 6, int(0.22 * SR)), 0.22, "a", 0.3) * env_ad(int(0.22 * SR), 0.01, 0.18, 3)
        place(buf, seg, k * 0.3)
    out("Voces", "SFX/Enemigos/Charro", "Charro_Risa", stereo_reverb(buf, 2.5, 0.4), stereo=True)
    beat = 0.42
    buf = silence(beat * 8)
    for k in range(8):
        for j, dt in enumerate((0, 0.07, 0.14)):
            place(buf, sm(wood(260 - j * 25, 0.12, r) * (0.9 - j * 0.2), lp(brown(0.1, r), 400) * 0.4), k * beat + dt)
    out("Efectos", "SFX/Enemigos/Charro", "Charro_Cascos_Loop", make_loop(buf, 0.05), loop=True)
    d = 1.6
    f = np.concatenate([np.geomspace(500, 1100, int(0.4 * SR)), 1100 * (1 + 0.06 * np.sin(np.linspace(0, 120, int(0.8 * SR)))),
                        np.geomspace(1100, 400, int(0.4 * SR))])
    out("Voces", "SFX/Enemigos/Charro", "Caballo_Relincho", stereo_reverb(voice(f, len(f) / SR, "i", 0.6, vowel_to="a")
                                                                            * env_adsr(len(f), 0.05, 0.2, 0.8, 0.4), 2.0, 0.35), stereo=True)
    d = 0.8
    x = silence(d)
    for k in range(6):
        place(x, sum(sine(f * r.uniform(0.98, 1.02), 0.4) for f in (3100, 4300, 5700)) * env_ad(int(0.4 * SR), 0.001, 0.3, 5) * 0.2, k * 0.06)
    out("Efectos", "SFX/Enemigos/Charro", "Charro_Espuelas", x)
    # Sombras
    d = 6.0
    wh = bp(pink(d, r), 1500, 6000) * (0.4 + 0.6 * np.abs(np.sin(np.linspace(0, 20, int(d * SR)))) ** 3)
    wh = wh + bp(pink(d, rng(91)), 900, 3000) * (0.4 + 0.6 * np.abs(np.sin(np.linspace(1, 27, int(d * SR)))) ** 3) * 0.6
    out("Voces", "SFX/Enemigos/Sombras", "Sombras_Susurros_Loop", make_loop(stereo_reverb(wh, 2.5, 0.5), 0.5), loop=True, stereo=True)
    d = 0.9
    out("Efectos", "SFX/Enemigos/Sombras", "Sombra_Agarrar", reverb(sm(sweep_bp(brown(d, r), 150, 600, 3) * env_ad(int(d * SR), 0.05, 0.6, 3),
                                                                    kick(d, 60, 30) * 0.5), 1.5, 0.4))
    d = 1.6
    x = sweep_bp(white(d, r), 400, 5000, 4) * env_ad(int(d * SR), 0.02, 1.2, 3)
    out("Efectos", "SFX/Enemigos/Sombras", "Sombra_Disipar", stereo_reverb(x, 2.5, 0.5), stereo=True)


def silbato_muerte(d=2.4, r=None):
    """Silbato de la muerte: aire turbulento con resonancias desafinadas que gritan."""
    r = r or rng(99)
    n = int(d * SR)
    air = white(d, r)
    scream = np.zeros(n)
    for f0, g in ((1150, 1.0), (1480, 0.7), (1870, 0.5), (2600, 0.3)):
        f_curve = f0 * (1 + 0.08 * np.sin(np.linspace(0, 9, n))) * np.linspace(0.92, 1.06, n)
        scream += sweep_bp(air, f_curve[0], f_curve[-1], 30) * g
    scream *= env_adsr(n, 0.25, 0.3, 0.85, 0.8)
    return scream + bp(air, 300, 1200) * env_adsr(n, 0.2, 0.3, 0.6, 0.8) * 0.3


def ui():
    r = rng(120)
    out("UI", "SFX/UI", "UI_Mover", wood(1400, 0.06, r) * 0.5)
    out("UI", "SFX/UI", "UI_Seleccionar", sm(pluck(mtof(76), 0.5, 0.6) * 0.6, pluck(mtof(83), 0.5, 0.6, rng=r) * 0.4))
    out("UI", "SFX/UI", "UI_Atras", pluck(mtof(64), 0.4, 0.4) * 0.6)
    out("UI", "SFX/UI", "UI_Pausa", lp(pluck(mtof(57), 0.8, 0.3), 2000))
    x = silence(1.5)
    for k, m in enumerate((69, 73, 76)):
        place(x, pluck(mtof(m), 1.2, 0.6, rng=r) * 0.5, k * 0.1)
    out("UI", "SFX/UI", "UI_Recuerdo_Desbloqueado", reverb(x, 1.5, 0.3))


def stingers():
    r = rng(140)
    s = silbato_muerte(2.2, r)
    hit = np.zeros(len(s)); place(hit, sm(kick(1.2, 80, 30), tom(70, 1.2, 0.5, r)), 0.05)
    out("Efectos", "Musica/Stingers", "Stinger_Susto", stereo_reverb(s * 0.7 + hit, 3.0, 0.5), stereo=True)
    d = 4.0
    x = silence(d)
    place(x, sm(tom(55, 2.5, 0.4, r), kick(2.0, 60, 25)), 0)
    drone = (saw(55, 3.5) * 0.3 + saw(55 * 1.06, 3.5) * 0.2) * env_adsr(int(3.5 * SR), 0.3, 0.5, 0.6, 1.5)
    place(x, lp(drone, 500), 0.2)
    out("Efectos", "Musica/Stingers", "Stinger_Muerte", stereo_reverb(x, 3.5, 0.5), stereo=True)


def ambientes():
    r = rng(160)
    d = 20.0
    wind = lp(brown(d, r), 500) * (0.5 + 0.5 * np.sin(np.linspace(0, 6 * np.pi, int(d * SR))) ** 2)
    wind += sweep_bp(pink(d, r), 400, 900, 2) * 0.3
    out("Ambiente", "Ambiente", "Amb_Viento_Loop", make_loop(np.stack([wind, np.roll(wind, 9000)], 1), 2.0), loop=True, stereo=True, peak_db=-4)
    d = 16.0
    cr = silence(d)
    for k in range(int(d * 3)):
        t0 = r.uniform(0, d - 0.3)
        f = r.uniform(4200, 5200)
        chirp = sine(f, 0.12) * (np.sin(np.linspace(0, 2 * np.pi * 30 * 0.12, int(0.12 * SR))) > 0) * env_ad(int(0.12 * SR), 0.005, 0.1, 3)
        place(cr, chirp * r.uniform(0.1, 0.3), t0)
    cr += lp(pink(d, r), 300) * 0.05
    out("Ambiente", "Ambiente", "Amb_Grillos_Loop", make_loop(stereo_reverb(cr, 1.0, 0.25)[: int(d * SR)], 1.0), loop=True, stereo=True, peak_db=-6)
    d = 16.0
    riv = bp(pink(d, r), 300, 4000) * 0.6 + lp(brown(d, r), 300) * 0.4
    for k in range(120):
        f = r.uniform(600, 2000)
        place(riv, sine(np.linspace(f, f * 1.5, int(0.04 * SR)), 0.04) * env_ad(int(0.04 * SR), 0.001, 0.04, 5) * 0.15, r.uniform(0, d - 0.1))
    out("Ambiente", "Ambiente", "Amb_Rio_Loop", make_loop(np.stack([riv, np.roll(riv, 13000)], 1), 1.5), loop=True, stereo=True, peak_db=-4)
    d = 20.0
    m = lp(brown(d, r), 350) * 0.6
    for k in range(4):  # búhos lejanos
        t0 = 2 + k * 4.7
        hoot = voice(np.full(int(0.4 * SR), 380.0), 0.4, "u", 0.1) * env_adsr(int(0.4 * SR), 0.05, 0.1, 0.7, 0.2)
        place(m, hoot * 0.15, t0); place(m, hoot * 0.12, t0 + 0.6)
    out("Ambiente", "Ambiente", "Amb_Monte_Loop", make_loop(stereo_reverb(m, 2.5, 0.4)[: int(d * SR)], 1.5), loop=True, stereo=True, peak_db=-5)
    d = 20.0
    crowd = bp(pink(d, r), 250, 2000) * 0.35
    fiesta = silence(d)
    beat = 60 / 120
    for k in range(int(d / beat)):
        place(fiesta, lp(tom(80 if k % 2 == 0 else 110, 0.3, 0.1, r), 600) * 0.5, k * beat)
    for k in range(int(d / (beat * 2))):
        place(fiesta, lp(saw(mtof(60 + (0, 4, 7, 4)[k % 4]), beat * 1.8), 900) * env_ad(int(beat * 1.8 * SR), 0.02, 0.5, 2) * 0.12, k * beat * 2)
    amb = lp(crowd + fiesta, 1500)
    out("Ambiente", "Ambiente", "Amb_Pueblo_Fiesta_Lejana_Loop", make_loop(stereo_reverb(amb, 3.0, 0.6)[: int(d * SR)], 1.5), loop=True,
        stereo=True, peak_db=-5)
    d = 15.0
    room = lp(pink(d, r), 200) * 0.3 + lp(brown(d, r), 120) * 0.3
    out("Ambiente", "Ambiente", "Amb_Casa_Vacia_Loop", make_loop(room, 1.5), loop=True, peak_db=-8)
    d = 12.0
    mon = silence(d)
    for k in range(int(d)):
        place(mon, sine(1000, 0.12) * env_adsr(int(0.12 * SR), 0.005, 0.02, 0.8, 0.03) * 0.3, k * 1.0)
    mon += lp(pink(d, r), 400) * 0.05
    out("Ambiente", "Ambiente", "Amb_Hospital_Monitor_Loop", make_loop(reverb(mon, 0.8, 0.2)[: int(d * SR)], 0.3), loop=True, peak_db=-6)
    d = 18.0
    cant = bp(pink(d, r), 300, 2500) * 0.4
    for k in range(25):
        place(cant, sum(sine(f, 0.3) for f in (2600, 3900)) * env_ad(int(0.3 * SR), 0.001, 0.2, 5) * 0.06, r.uniform(0, d - 0.4))
    out("Ambiente", "Ambiente", "Amb_Cantina_Loop", make_loop(stereo_reverb(cant, 1.5, 0.35)[: int(d * SR)], 1.0), loop=True, stereo=True, peak_db=-6)


def nivel1():
    """Sonidos nuevos del Nivel 1: muertes, reaparición, recogibles y fin del nivel."""
    r = rng(200)
    # La Llorona atrapa a Juan: chillido que se acerca
    d = 1.2
    f = np.concatenate([np.geomspace(700, 1500, int(0.35 * SR)), np.geomspace(1500, 600, int(0.85 * SR))])
    x = voice(f, d, "a", 0.6, vowel_to="i") * env_adsr(int(d * SR), 0.02, 0.2, 0.8, 0.4)
    out("Voces", "SFX/Enemigos/Llorona", "Llorona_Atrapa", stereo_reverb(x, 2.5, 0.5), stereo=True)
    # Muerte por La Llorona: grito ahogado, zambullida y burbujas
    d = 3.2
    x = silence(d)
    cry = voice(np.geomspace(260, 150, int(0.7 * SR)), 0.7, "a", 0.3) * env_adsr(int(0.7 * SR), 0.02, 0.2, 0.7, 0.3)
    place(x, cry * 0.7, 0)
    splash = bp(white(0.9, r), 300, 5000) * env_ad(int(0.9 * SR), 0.005, 0.6, 3)
    place(x, sm(splash, kick(0.6, 90, 40) * 0.6), 0.55)
    for k in range(18):
        fq = r.uniform(250, 900)
        bub = sine(np.linspace(fq, fq * 1.9, int(0.06 * SR)), 0.06) * env_ad(int(0.06 * SR), 0.002, 0.06, 4)
        place(x, bub * r.uniform(0.15, 0.4), 1.2 + k * 0.1 + r.uniform(0, 0.05))
    out("Efectos", "SFX/Juan", "Muerte_Llorona", reverb(lp(x, 4000), 1.5, 0.3))
    # Muerte por La Llorona en tierra: grito, lamento que lo envuelve y un susurro que se disipa
    d = 3.4
    x = silence(d)
    place(x, cry * 0.7, 0)
    f = np.geomspace(620, 300, int(1.8 * SR)) * (1 + 0.03 * np.sin(np.linspace(0, 70, int(1.8 * SR))))
    place(x, voice(f, 1.8, "a", 0.3, vowel_to="u") * env_adsr(int(1.8 * SR), 0.2, 0.3, 0.7, 0.8) * 0.6, 0.45)
    place(x, sweep_bp(white(1.6, r), 4000, 600, 4) * env_ad(int(1.6 * SR), 0.3, 1.2, 3) * 0.5, 1.6)
    out("Efectos", "SFX/Juan", "Muerte_Llorona_Tierra", stereo_reverb(x, 3.0, 0.5), stereo=True)
    # Muerte por las Sombras: tirón, raspado y silencio
    d = 2.6
    x = silence(d)
    place(x, sm(kick(0.8, 70, 30), lp(brown(0.8, r), 400) * 0.5), 0)
    place(x, bp(brown(1.4, r), 120, 800) * env_ad(int(1.4 * SR), 0.1, 1.2, 2) * 0.8, 0.3)
    place(x, voice(np.geomspace(200, 90, int(0.9 * SR)), 0.9, "u", 0.4) * env_ad(int(0.9 * SR), 0.05, 0.8, 3) * 0.5, 0.2)
    out("Efectos", "SFX/Juan", "Muerte_Sombras", stereo_reverb(x, 3.0, 0.5), stereo=True)
    # Forcejear para soltarse
    for i in range(3):
        d = 0.35
        x = voice(np.linspace(170 + i * 15, 130, int(d * SR)), d, "e", 0.5) * env_ad(int(d * SR), 0.01, 0.25, 3) * 0.6
        x = sm(x, bp(white(0.2, r), 800, 4000) * env_ad(int(0.2 * SR), 0.005, 0.15, 4) * 0.4)
        out("Efectos", "SFX/Juan", f"Forcejeo_{i + 1:02d}", x)
    # Reaparecer en el altar: soplo cálido y campanita
    d = 2.4
    x = silence(d)
    place(x, sweep_bp(pink(1.6, r), 300, 1800, 3) * env_ad(int(1.6 * SR), 0.6, 0.9, 3) * 0.6, 0)
    place(x, sum(sine(f0, 1.4) * env_ad(int(1.4 * SR), 0.003, 1.2, 4) * g for f0, g in ((880, 0.5), (1320, 0.25), (1760, 0.12))), 0.7)
    out("Efectos", "SFX/Objetos", "Reaparecer", stereo_reverb(x, 2.5, 0.45), stereo=True)
    # Recoger botella (vidrio) y copal (resina)
    d = 0.6
    x = sum(sine(f0 * r.uniform(0.99, 1.01), d) * env_ad(int(d * SR), 0.001, d * 0.7, 5) * g for f0, g in ((1850, 0.5), (2730, 0.3), (4100, 0.15)))
    out("Efectos", "SFX/Objetos", "Recoger_Botella", reverb(x, 0.6, 0.2))
    d = 0.5
    x = bp(white(d, r), 800, 5000) * env_ad(int(d * SR), 0.005, 0.3, 4) * 0.4
    for _ in range(8):
        place(x, hp(white(0.006, r), 3000) * r.uniform(0.2, 0.5), r.uniform(0.02, d - 0.05))
    out("Efectos", "SFX/Objetos", "Recoger_Copal", x)
    # Fin del nivel: acorde cálido y campanas
    d = 5.0
    x = silence(d)
    for k, m in enumerate((65, 69, 72, 77)):
        place(x, pluck(mtof(m - 12), 3.5, 0.5, rng=r) * 0.5, k * 0.15)
    for k, m in enumerate((81, 84, 89)):
        place(x, sine(mtof(m), 2.5) * env_ad(int(2.5 * SR), 0.004, 2.2, 4) * 0.25, 0.8 + k * 0.25)
    out("Efectos", "Musica/Stingers", "Stinger_NivelCompletado", stereo_reverb(x, 3.0, 0.45), stereo=True)


def build():
    REG.clear()
    pasos(); juan_cuerpo(); objetos(); hachi(); enemigos(); ui(); stingers(); ambientes(); nivel1()
    write_meta_json(os.path.join(AUD, "SFX.json"), dict(items=REG))


if __name__ == "__main__":
    build()
    print(len(REG), "sonidos")
