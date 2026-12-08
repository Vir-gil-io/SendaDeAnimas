# -*- coding: utf-8 -*-
"""Ilustraciones a pantalla completa (480x270): ocho recuerdos en sepia, los dos finales y
la portada. Se componen a 240x135 con los mismos títeres del juego y se escalan 2x."""
import math
import os
import random

import numpy as np
from PIL import Image

from px import P, Canvas, ASSETS, shade, mix, save_png
from human import Style, Pose, draw_human, draw_hat_palma
from juan import JUAN
from people import LUPE, ROSITA, CHARRO
from hachi import draw_dog
from world import BAYER, periodic_noise

SW, SH = 240, 135
OUT = os.path.join(ASSETS, "Sprites", "Scenes")

JUAN_BODA = Style(top=(P["white"], P["shirt_l"], P["shirt"]), patch=False, stubble=False,
                  legs=(P["black_l"], P["black"], P["black_d"]), hat="palma")
LUPE_BODA = Style(**{**LUPE.__dict__, "top": (P["white"], P["ghost_l"], P["ghost"]), "skirt": (P["white"], P["ghost_l"], P["ghost"]),
                     "rebozo": (P["white"], P["ghost_l"], P["ghost"])})
PADRE = Style(hair=(P["stone_l"], P["stone"]), top=(P["paper"], P["paper_d"], P["shirt_d"]), patch=True,
              hat_cols=(P["corn_l"], P["corn"], P["corn_d"]))


def person(c, style, x, base, pose_kw, w=32, h=48):
    """Dibuja un personaje en un lienzo intermedio y lo pega con los pies en (x, base)."""
    t = Canvas(w, h)
    draw_human(t, style, Pose(**pose_kw))
    c.paste(t, int(x - w // 2), int(base - (h - 3)))


def stand_kw(**kw):
    d = dict(hip=(15, 29), shoulder=(16, 18), ff=(17, 45), bf=(13, 45), fh=(18, 29), bh=(14, 29), lantern=False)
    d.update(kw)
    return d


def dog(c, x, base, flip=False, **kw):
    t = Canvas(32, 24)
    draw_dog(t, 0, **kw)
    c.paste(t, int(x - 16), int(base - 22), flip=flip)


def baby(c, x, y):
    c.ellipse(x, y, 4, 2.5, P["papel_3"]); c.ellipse(x + 3, y - 1, 2, 2, P["skin_l"]); c.px(x + 4, y - 1, P["skin_d"])


def floor_room(c, wall=P["adobe"], floor=P["wood"], y=110):
    c.rect(0, 0, SW - 1, y, wall)
    for yy in range(0, y, 8):
        off = 8 if (yy // 8) % 2 else 0
        for xx in range(-off, SW, 16):
            c.hline(xx, xx + 14, yy, shade(wall, 0.9))
    c.rect(0, y, SW - 1, SH - 1, floor)
    for yy in range(y, SH, 5):
        c.hline(0, SW - 1, yy, shade(floor, 0.85))


def to_sepia(img, keep_red=False, dark=1.0):
    """Mapea luminancia a una rampa sepia con tramado; opcionalmente conserva los rojos."""
    a = np.array(img).astype(float)
    lum = (a[:, :, 0] * 0.3 + a[:, :, 1] * 0.59 + a[:, :, 2] * 0.11) / 255.0
    lum = np.clip(lum * 1.25 * dark + 0.06, 0, 1)
    ramp = [P["dirt_dd"], P["dirt_d"], P["adobe_d"], P["adobe"], P["adobe_l"], P["paper_d"], P["paper"]]
    h, w = lum.shape
    out = np.zeros_like(a)
    for y in range(h):
        for x in range(w):
            v = lum[y, x] * (len(ramp) - 1)
            i = int(v)
            if i < len(ramp) - 1 and (v - i) > BAYER[y % 4, x % 4]:
                i += 1
            col = ramp[min(i, len(ramp) - 1)]
            if keep_red:
                r, g, b = a[y, x, :3]
                if r > 150 and g < 90 and b < 90:
                    col = (int(r), int(g), int(b), 255)
            out[y, x] = col
    return Image.fromarray(out.astype(np.uint8), "RGBA")


def photo_frame(img, worn=True, seed=0):
    """Borde de fotografía antigua con esquinas gastadas y viñeta."""
    a = np.array(img).copy()
    h, w = a.shape[:2]
    rnd = random.Random(seed)
    for y in range(h):
        for x in range(w):
            dx, dy = (x - w / 2) / (w / 2), (y - h / 2) / (h / 2)
            d = (dx * dx * 0.8 + dy * dy) ** 0.5
            if d > 0.78:
                k = min(1.0, (d - 0.78) * 2.2)
                if k > BAYER[y % 4, x % 4]:
                    a[y, x, :3] = (a[y, x, :3] * 0.55).astype(np.uint8)
    border = 6
    a[:border, :] = P["paper"]; a[-border:, :] = P["paper"]; a[:, :border] = P["paper"]; a[:, -border:] = P["paper"]
    a[border - 1, border - 1:w - border + 1] = P["paper_d"]; a[h - border, border - 1:w - border + 1] = P["paper_d"]
    a[border - 1:h - border + 1, border - 1] = P["paper_d"]; a[border - 1:h - border + 1, w - border] = P["paper_d"]
    if worn:
        for cx, cy in ((0, 0), (w - 1, 0), (0, h - 1), (w - 1, h - 1)):
            for k in range(14):
                for j in range(14 - k):
                    if rnd.random() < 0.8:
                        x = cx + (k if cx == 0 else -k)
                        y = cy + (j if cy == 0 else -j)
                        a[y, x] = (0, 0, 0, 0)
        for _ in range(60):  # rayones
            x, y = rnd.randrange(border, w - border), rnd.randrange(border, h - border)
            for k in range(rnd.randint(2, 6)):
                if y + k < h - border:
                    a[y + k, x] = P["paper_d"]
    return Image.fromarray(a, "RGBA")


def finish(c, name, sepia=True, keep_red=False, dark=1.0, frame=True, seed=0):
    img = c.image()
    if sepia:
        img = to_sepia(img, keep_red, dark)
    if frame:
        img = photo_frame(img, seed=seed)
    img = img.resize((SW * 2, SH * 2), Image.NEAREST)
    save_png(img, os.path.join(OUT, name + ".png"))


def sky_band(c, top, bot, y1):
    for y in range(y1):
        for x in range(SW):
            t = y / max(1, y1 - 1)
            c.px(x, y, top if t < BAYER[y % 4, x % 4] else bot)


# ------------------------------------------------------------------ recuerdos
def boda():
    c = Canvas(SW, SH)
    sky_band(c, P["dusk_3"], P["dusk_4"], 100)
    c.rect(60, 20, 180, 112, P["adobe_l"]); c.rect(100, 50, 140, 112, P["wood_d"])          # fachada y puerta de la iglesia
    c.poly([(95, 50), (120, 32), (145, 50)], P["adobe_l"]); c.ellipse(120, 40, 4, 4, P["white"])
    for x in range(0, SW, 8):
        c.rect(x, 8, x + 5, 14, [P["papel_1"], P["papel_2"], P["papel_3"], P["papel_4"]][(x // 8) % 4])
    c.hline(0, SW - 1, 7, P["outline"])
    c.rect(0, 112, SW - 1, SH - 1, P["stone"])
    person(c, JUAN_BODA, 108, 124, stand_kw(fh=(19, 27), look="fwd"))
    person(c, LUPE_BODA, 128, 124, stand_kw(fh=(18, 27), bh=(13, 27), look="fwd"))
    for x, y in ((112, 104), (126, 103), (119, 98)):
        c.px(x, y, P["cempa"])
    finish(c, "Recuerdo_FotoBoda", seed=1)


def dibujo():
    c = Canvas(SW, SH)
    floor_room(c)
    c.rect(150, 30, 190, 62, P["paper"])                                                     # dibujo pegado en la pared
    for i, (x, col) in enumerate(((158, P["papel_3"]), (168, P["papel_1"]), (180, P["papel_4"]))):
        c.ellipse(x, 42, 3, 3, P["skin"]); c.rect(x - 2, 46, x + 2, 56, col)
    c.ellipse(184, 34, 3, 3, P["cempa_l"])
    c.rect(60, 92, 140, 96, P["wood"]); c.rect(64, 97, 67, 112, P["wood_d"]); c.rect(133, 97, 136, 112, P["wood_d"])
    c.rect(95, 88, 112, 92, P["paper"])
    rt = Canvas(24, 32)
    draw_human(rt, ROSITA, Pose(hip=(11, 20), shoulder=(13, 13), ff=(13, 30), bf=(10, 30), fh=(17, 17), bh=(16, 18), lantern=False, look="down"))
    c.paste(rt, 88, 82)
    person(c, JUAN, 150, 124, stand_kw(look="down", fh=(19, 27)), )
    finish(c, "Recuerdo_DibujoRosita", seed=2)


def bano():
    c = Canvas(SW, SH)
    sky_band(c, P["dusk_4"], P["paper_d"], 80)
    c.rect(0, 80, SW - 1, SH - 1, P["dirt"])
    # tina de lámina: cuerpo claro con contorno, aros y sombra oscuros para que destaque sobre la tierra en sepia
    c.ellipse(123, 120, 34, 3, P["dirt_dd"])                                                # sombra en el suelo
    c.ellipse(123, 99, 29, 4, P["dirt_dd"]); c.ellipse(123, 99, 27, 3, P["water_dd"])      # boca de la tina y agua
    dog(c, 124, 100, head="high", mouth=1, paliacate=False)
    cuerpo = [(94, 100), (152, 100), (147, 119), (99, 119)]
    c.poly(cuerpo, P["paper_d"])
    for x in range(102, 148, 7):                                                            # costillas de la lámina
        c.line(x, 102, x + (1 if x > 123 else -1), 117, P["metal_l"], 1)
    for y in (104, 114):                                                                    # aros
        c.hline(95 + (y - 100) // 4, 151 - (y - 100) // 4, y, P["metal"])
    c.line(94, 100, 99, 119, P["dirt_dd"], 1); c.line(152, 100, 147, 119, P["dirt_dd"], 1)  # contorno
    c.hline(99, 147, 119, P["dirt_dd"])
    c.hline(92, 154, 100, P["paper"]); c.hline(93, 153, 101, P["dirt_dd"])                 # borde
    c.rect(90, 99, 92, 102, P["dirt_dd"]); c.rect(154, 99, 156, 102, P["dirt_dd"])          # asas
    for x in range(97, 151, 6):                                                             # espuma sobre el borde
        c.ellipse(x, 98, 3, 2, P["paper"])
    for x, y in ((108, 92), (139, 90), (131, 94)):                                          # burbujas
        c.ellipse(x, y, 1, 1, P["paper"])
    person(c, JUAN, 80, 124, dict(hip=(15, 38), shoulder=(18, 27), ff=(20, 45), bf=(10, 45), fh=(26, 34), bh=(24, 35), lantern=False))
    rt = Canvas(24, 32)
    draw_human(rt, ROSITA, Pose(hip=(11, 20), shoulder=(12, 13), ff=(13, 30), bf=(10, 30), fh=(15, 6), bh=(14, 7), lantern=False, look="up"))
    c.paste(rt, 160, 94, flip=True)
    finish(c, "Recuerdo_PrimerBanoHachi", seed=3)


def paliacate():
    c = Canvas(SW, SH)
    floor_room(c, wall=P["adobe_l"])
    c.rect(30, 30, 70, 60, P["night_3"])  # ventana
    dog(c, 118, 120, sit=1.0, paliacate=True)
    rt = Canvas(24, 32)
    draw_human(rt, ROSITA, Pose(hip=(11, 20), shoulder=(13, 13), ff=(13, 30), bf=(10, 30), fh=(18, 15), bh=(17, 16), lantern=False, look="down"))
    c.paste(rt, 96, 92)
    finish(c, "Recuerdo_Paliacate", keep_red=True, seed=4)


def cosecha():
    c = Canvas(SW, SH)
    sky_band(c, P["dusk_4"], P["cempa_l"], 90)
    c.ellipse(190, 70, 14, 14, P["paper"])
    rnd = random.Random(9)
    for k in range(60):
        x = rnd.randrange(SW)
        top = 70 + rnd.randint(0, 20)
        c.line(x, 118, x, top, P["corn"], 1)
        c.line(x, top + 10, x + rnd.choice((-4, 4)), top + 14, P["corn_l"], 1)
    c.rect(0, 112, SW - 1, SH - 1, P["dirt"])
    person(c, PADRE, 96, 126, stand_kw(look="fwd", fh=(20, 25), bh=(18, 26)))
    person(c, Style(**{**JUAN.__dict__, "stubble": False, "mustache": False}), 126, 126, stand_kw(look="back", fh=(19, 26), bh=(17, 27)))
    c.ellipse(115, 101, 6, 3, P["corn_l"])  # canasta de mazorcas
    c.rect(109, 101, 121, 106, P["wood"])
    finish(c, "Recuerdo_CosechaPadre", seed=5)


def anillo():
    c = Canvas(SW, SH)
    floor_room(c, wall=P["night_3"], floor=P["wood_d"])
    c.rect(130, 70, 239, 112, P["wood_d"]); c.hline(130, 239, 70, P["wood_l"])               # mostrador
    for x in range(132, 238, 6):
        c.vline(x, 20, 68, P["metal"])                                                          # rejilla de casa de empeño
    c.rect(150, 30, 175, 40, P["paper"])
    person(c, CHARRO.__class__(**{**CHARRO.__dict__, "hat": "none", "face_cols": (P["skin_l"], P["skin"], P["skin_d"]),
                                  "eye": None}), 190, 70 + 1, stand_kw(look="fwd", fh=(10, 30)))
    person(c, JUAN, 110, 124, stand_kw(fh=(26, 25), look="down", hat="tilt"))
    c.ellipse(128, 97, 2, 2, P["gold"])
    finish(c, "Recuerdo_AnilloEmpenado", dark=0.7, seed=6)


def nacimiento():
    c = Canvas(SW, SH)
    floor_room(c, wall=P["adobe_l"])
    c.rect(80, 88, 170, 100, P["paper"]); c.rect(78, 70, 82, 112, P["wood_d"]); c.rect(168, 84, 172, 112, P["wood_d"])
    c.rect(80, 100, 170, 104, P["wood"])
    c.ellipse(96, 84, 4, 4, P["skin"]); c.rect(92, 79, 98, 83, P["hair"])                      # Lupe recostada
    c.rect(100, 84, 150, 92, P["rebozo"])
    baby(c, 108, 82)
    person(c, JUAN, 186, 124, dict(hip=(15, 38), shoulder=(13, 27), ff=(9, 45), bf=(20, 45), fh=(4, 30), bh=(6, 31), lantern=False, look="down"))
    c.rect(200, 30, 230, 60, P["night_4"])
    finish(c, "Recuerdo_NacimientoRosita", seed=7)


def cuna():
    c = Canvas(SW, SH)
    floor_room(c, wall=P["night_2"], floor=P["wood_d"])
    c.rect(150, 25, 200, 70, P["night_4"]); c.ellipse(180, 40, 6, 6, P["paper"]); c.ellipse(183, 38, 5, 5, P["night_4"])
    c.vline(175, 25, 70, P["wood_d"]); c.hline(150, 200, 47, P["wood_d"])
    person(c, LUPE, 110, 124, stand_kw(fh=(21, 25), bh=(20, 26), look="down"))
    baby(c, 118, 98)
    c.rect(60, 104, 63, 110, P["candle"]); c.px(61, 102, P["flame_c"]); c.px(61, 101, P["flame_m"])
    for i, (x, y) in enumerate(((128, 70), (138, 62), (148, 58))):
        c.vline(x + 2, y - 5, y, P["paper"]); c.ellipse(x, y, 1.5, 1, P["paper"])
    finish(c, "Recuerdo_CancionCuna", seed=8)


# ------------------------------------------------------------------ finales y portada (a color)
def final_amanecer():
    c = Canvas(SW, SH)
    floor_room(c, wall=P["fog_l"], floor=P["stone_l"])
    c.rect(150, 20, 210, 70, P["cempa_l"])
    for y in range(20, 70):
        for x in range(150, 210):
            if (y - 20) / 50 > BAYER[y % 4, x % 4]:
                c.px(x, y, P["dusk_4"])
    c.ellipse(180, 64, 10, 6, P["flame_c"])
    c.vline(180, 20, 70, P["stone"]); c.hline(150, 210, 45, P["stone"])
    dog(c, 196, 69, sit=1.0, paliacate=True)                                                    # Hachi en la ventana
    c.rect(40, 92, 140, 104, P["white"]); c.rect(40, 104, 140, 108, P["stone"]); c.rect(36, 80, 40, 112, P["stone_d"])
    c.ellipse(52, 88, 4, 4, P["skin"]); c.rect(48, 83, 54, 86, P["hair"]); c.px(56, 89, P["hair"])
    c.rect(58, 88, 136, 96, P["fog"])
    c.rect(20, 70, 26, 84, P["stone_d"]); c.hline(20, 26, 76, P["papel_4"])                    # monitor
    person(c, LUPE, 120, 124, stand_kw(look="down", fh=(8, 27), bh=(10, 28)))
    rt = Canvas(24, 32)
    draw_human(rt, ROSITA, Pose(hip=(11, 20), shoulder=(11, 13), ff=(10, 30), bf=(13, 30), fh=(5, 15), bh=(6, 16), lantern=False))
    c.paste(rt, 136, 94)
    finish(c, "Final_Amanecer", sepia=False, frame=False)


def final_fiesta():
    c = Canvas(SW, SH)
    floor_room(c, wall=P["teja_d"], floor=P["wood_dd"])
    for x in range(0, SW, 8):
        c.rect(x, 4, x + 5, 10, [P["papel_1"], P["papel_2"], P["papel_5"]][(x // 8) % 3])
    c.rect(150, 70, 239, 112, P["wood_d"]); c.hline(150, 239, 70, P["wood_l"])
    person(c, CHARRO, 200, 70, stand_kw(look="up", bh=(13, 24)))
    # Juan convertido en sombra
    t = Canvas(32, 48)
    draw_human(t, JUAN, Pose(**stand_kw(look="down", hat="tilt")))
    m = t.a[:, :, 3] > 0
    t.a[m] = P["shadow"]
    c.paste(t, 90, 79)
    c.px(105, 89, P["shadow_eye"])
    # veladora apagada al frente
    c.rect(30, 110, 36, 122, P["candle_d"]); c.px(33, 108, P["stone_d"]); c.px(34, 105, P["smoke"]); c.px(33, 102, P["smoke"])
    finish(c, "Final_FiestaEterna", sepia=False, frame=False)


def portada():
    c = Canvas(SW, SH)
    sky_band(c, P["dusk_2"], P["cempa_l"], 100)
    c.ellipse(120, 96, 16, 16, P["flame_c"])
    c.rect(0, 100, SW - 1, SH - 1, P["dusk_1"])
    # puente
    for x in range(40, 200):
        c.px(x, 104, P["wood_l"]); c.px(x, 105, P["wood"]); c.px(x, 106, P["wood_d"])
        if x % 6 == 0:
            c.vline(x, 96, 104, P["wood_d"])
    c.hline(40, 199, 96, P["wood_l"])
    # arco del alba
    c.rect(100, 54, 104, 104, P["stone"]); c.rect(136, 54, 140, 104, P["stone"]); c.rect(98, 50, 142, 56, P["stone_l"])
    for x in range(100, 142, 5):
        c.ellipse(x, 50, 2, 2, P["cempa"])
    person(c, JUAN, 70, 104, stand_kw(fh=(20, 28), lantern=True, look="fwd"))
    dog(c, 92, 104, sit=1.0, paliacate=True)
    for k in range(30):
        x, y = random.Random(k).randrange(SW), random.Random(k + 99).randrange(100)
        c.px(x, y, P["cempa"])
    img = c.image().resize((SW * 2, SH * 2), Image.NEAREST)
    save_png(img, os.path.join(OUT, "Portada.png"))


def build():
    for f in (boda, dibujo, bano, paliacate, cosecha, anillo, nacimiento, cuna, final_amanecer, final_fiesta, portada):
        f()


if __name__ == "__main__":
    build()
    print("ok")
