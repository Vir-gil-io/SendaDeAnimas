# -*- coding: utf-8 -*-
"""Objetos del mundo: recogibles, escondites, decorado, altares y partículas.
Cada objeto se guarda como PNG (tira horizontal si está animado) y se describe en
Props.json para que el pipeline de Unity cree su prefab."""
import math
import os
import random

from px import P, Canvas, ASSETS, shade, mix, save_png, write_meta_json
from human import draw_lantern, draw_bottle
from PIL import Image

OUT = os.path.join(ASSETS, "Sprites", "Props")
FX = os.path.join(ASSETS, "Sprites", "FX")
REG = []


def strip(name, frames, folder, *, fps=0, category="decor", collider=None, light=None, pivot=(0.5, 0.0),
          sorting="Props", sub=""):
    w, h = frames[0].w, frames[0].h
    img = Image.new("RGBA", (w * len(frames), h))
    for i, f in enumerate(frames):
        img.paste(f.image(), (i * w, 0))
    rel = os.path.join(folder, sub)
    save_png(img, os.path.join(rel, name + ".png"))
    REG.append(dict(name=name, path=os.path.relpath(os.path.join(rel, name + ".png"), os.path.dirname(ASSETS)).replace("\\", "/"),
                    w=w, h=h, frames=len(frames), fps=fps, category=category, collider=collider, light=light,
                    pivot=list(pivot), sorting=sorting))


def one(name, draw, w, h, **kw):
    c = Canvas(w, h)
    draw(c)
    c.outline()
    strip(name, [c], OUT, **kw)


def anim(name, draw, w, h, n, outline=True, folder=OUT, **kw):
    frames = []
    for i in range(n):
        c = Canvas(w, h)
        draw(c, i)
        if outline:
            c.outline()
        frames.append(c)
    strip(name, frames, folder, **kw)


# ------------------------------------------------------------------ recogibles
def lata(c):
    c.rect(2, 3, 9, 13, P["red_d"]); c.rect(3, 3, 5, 13, P["red"]); c.vline(4, 4, 12, P["red_l"])
    c.hline(2, 9, 3, P["metal_l"]); c.hline(2, 9, 13, P["metal"])
    c.rect(6, 0, 8, 2, P["metal"]); c.px(7, 0, P["metal_l"])           # boquilla
    c.rect(4, 7, 8, 9, P["paper"]); c.hline(5, 7, 8, P["red_d"])        # etiqueta


def botella(c):
    draw_bottle(c, 4, 6)
    c.rect(2, 7, 4, 13, P["bottle"]); c.vline(4, 7, 12, P["bottle_l"]); c.hline(2, 4, 14, P["bottle_d"])
    c.rect(3, 2, 3, 6, P["bottle"]); c.px(3, 1, P["cempa_d"])           # corcho
    c.rect(2, 9, 4, 10, P["paper"])


def copal(c):
    c.ellipse(5, 6, 4, 3, P["copal"]); c.ellipse(4, 5, 2, 1.5, shade(P["copal"], 1.1))
    c.px(7, 7, P["copal_d"]); c.px(3, 8, P["copal_d"]); c.px(6, 4, P["white"])


MEMS = [
    ("Recuerdo_FotoBoda", "foto de boda"), ("Recuerdo_DibujoRosita", "dibujo de Rosita"),
    ("Recuerdo_PrimerBanoHachi", "primer baño de Hachi"), ("Recuerdo_Paliacate", "el paliacate"),
    ("Recuerdo_CosechaPadre", "la cosecha con su padre"), ("Recuerdo_AnilloEmpenado", "anillo empeñado"),
    ("Recuerdo_NacimientoRosita", "nacimiento de Rosita"), ("Recuerdo_CancionCuna", "canción de cuna"),
]


def mem_icon(i):
    def d(c):
        if i == 0:   # foto enmarcada
            c.rect(2, 2, 13, 13, P["wood"]); c.rect(4, 4, 11, 11, P["paper"])
            c.rect(5, 6, 6, 10, P["shirt_d"]); c.rect(8, 6, 10, 10, P["ghost"]); c.px(5, 5, P["hair"]); c.px(9, 5, P["hair"])
        elif i == 1:  # dibujo infantil
            c.rect(1, 3, 14, 13, P["paper"])
            c.ellipse(5, 7, 1.5, 1.5, P["skin"]); c.vline(5, 9, 11, P["papel_3"])
            c.ellipse(10, 7, 1.5, 1.5, P["skin"]); c.vline(10, 9, 11, P["papel_1"])
            c.ellipse(12, 4, 1.2, 1.2, P["cempa_l"])
        elif i == 2:  # tina con espuma
            c.rect(2, 8, 13, 13, P["metal"]); c.hline(2, 13, 8, P["metal_l"])
            for x in (4, 7, 10, 12):
                c.ellipse(x, 7, 1.5, 1.2, P["foam"])
            c.px(8, 5, P["dog"]); c.px(9, 5, P["dog"]); c.px(8, 4, P["dog"])
        elif i == 3:  # paliacate rojo
            c.poly([(2, 4), (13, 4), (8, 13)], P["red"]); c.line(2, 4, 13, 4, P["red_l"]); c.px(7, 7, P["white"]); c.px(9, 6, P["white"])
        elif i == 4:  # mazorca
            c.ellipse(8, 8, 2.5, 5, P["corn_l"]); c.line(4, 13, 8, 4, P["maguey"], 1); c.line(11, 13, 9, 5, P["maguey_d"], 1)
            for y in range(4, 13, 2):
                c.px(8, y, P["corn"])
        elif i == 5:  # anillo
            c.ellipse(8, 9, 4, 4, P["gold"]); c.ellipse(8, 9, 2, 2, (0, 0, 0, 0)); c.px(8, 4, P["white"]); c.px(7, 5, P["silver_l"])
        elif i == 6:  # cobija de bebé
            c.ellipse(8, 9, 5, 4, P["papel_3"]); c.ellipse(10, 7, 2, 2, P["skin_l"]); c.line(4, 9, 12, 11, P["white"], 1)
        else:        # nota musical sobre papel
            c.rect(2, 2, 13, 13, P["paper"]); c.vline(9, 4, 10, P["outline"]); c.ellipse(8, 10, 1.5, 1.2, P["outline"])
            c.line(9, 4, 12, 6, P["outline"])
    return d


# ------------------------------------------------------------------ escondites
def milpa(c, i):
    rnd = random.Random(3)
    for k in range(5):
        x = 4 + k * 6 + rnd.randint(-1, 1)
        sway = (1 if (i + k) % 2 else 0)
        c.line(x, 47, x + sway, 6 + rnd.randint(0, 6), P["corn_d"], 1)
        for j in range(4):
            y = 14 + j * 8 + rnd.randint(0, 3)
            d = -1 if j % 2 else 1
            c.line(x, y, x + d * 6 + sway, y + 3, P["corn"] if j % 2 else P["corn_l"], 1)
        c.ellipse(x + 1, 24 + k % 3 * 3, 1.2, 3, P["corn_l"])
        c.px(x + sway, 5 + rnd.randint(0, 6), P["corn_l"])


def carrizal(c, i):
    rnd = random.Random(5)
    for k in range(9):
        x = 2 + k * 3 + rnd.randint(0, 1)
        top = 2 + rnd.randint(0, 12)
        sway = 1 if (i + k) % 3 == 0 else 0
        col = [P["reed_d"], P["reed"], P["reed_l"]][k % 3]
        c.line(x, 47, x + sway, top, col, 1)
        for y in range(top + 6, 47, 7):
            c.px(x, y, P["reed_d"])
        if k % 3 == 0:
            c.ellipse(x + sway, top - 2, 1, 3, P["leather"])  # espiga


def maguey(c):
    cx, by = 20, 31
    for a, L, col in ((-70, 16, P["maguey_d"]), (70, 16, P["maguey_d"]), (-45, 20, P["maguey"]), (45, 20, P["maguey"]),
                      (-20, 24, P["maguey_l"]), (20, 24, P["maguey_l"]), (0, 26, P["maguey"])):
        r = math.radians(a)
        tip = (cx + math.sin(r) * L, by - math.cos(r) * L)
        c.poly([(cx - 3, by), (cx + 3, by), tip], col)
        c.px(tip[0], tip[1], P["leather_d"])


def barril(c):
    c.rect(2, 2, 17, 27, P["wood"]); c.rect(2, 2, 5, 27, P["wood_d"]); c.vline(12, 2, 27, P["wood_l"])
    for y in (5, 14, 24):
        c.hline(1, 18, y, P["metal"]); c.hline(1, 18, y + 1, P["metal_l"] if y != 24 else P["metal"])
    c.hline(3, 16, 1, P["wood_d"])


def cama(c):
    c.rect(1, 6, 54, 12, P["wood"]); c.rect(3, 4, 52, 8, P["shirt"]); c.rect(3, 4, 14, 7, P["paper"])   # colchón y almohada
    c.rect(16, 5, 52, 9, P["rebozo"]); c.hline(16, 52, 5, P["rebozo_l"])                                  # cobija
    c.rect(0, 0, 3, 27, P["wood_d"]); c.rect(52, 3, 55, 27, P["wood_d"])                                 # cabeceras
    c.rect(1, 13, 54, 14, P["wood_d"])


# ------------------------------------------------------------------ decorado
def charco(c, i):
    c.ellipse(16, 3, 15, 2.2, P["water_d"]); c.ellipse(15, 2, 11, 1.2, P["water"])
    c.hline(8 + i * 2, 12 + i * 2, 2, P["water_l"])


def mesa_comida(c):
    c.rect(0, 10, 39, 12, P["wood"]); c.hline(0, 39, 10, P["wood_l"])
    c.rect(2, 13, 4, 23, P["wood_d"]); c.rect(35, 13, 37, 23, P["wood_d"])
    c.ellipse(10, 8, 5, 2, P["paper"]); c.ellipse(10, 7, 3, 1, P["dirt"])           # plato con frijoles
    c.ellipse(24, 8, 4, 2, P["paper"]); c.ellipse(24, 7, 3, 1, P["corn_l"])         # tortillas
    c.rect(31, 3, 34, 9, P["teja"]); c.px(32, 2, P["teja_d"])                         # jarro
    c.px(12, 3, P["smoke"]); c.px(11, 1, P["smoke"])                                   # vapor (la comida sigue servida)


def silla(c):
    c.rect(1, 10, 11, 11, P["wood"]); c.rect(1, 0, 2, 19, P["wood_d"]); c.rect(10, 12, 11, 19, P["wood_d"])
    for y in (2, 5, 8):
        c.hline(1, 3, y, P["corn_d"])


def reloj(c):
    c.rect(1, 0, 12, 19, P["wood_d"]); c.ellipse(6.5, 6, 4, 4, P["paper"]); c.vline(6, 3, 6, P["outline"])
    c.line(6, 6, 8, 7, P["outline"]); c.vline(6, 11, 16, P["gold"]); c.ellipse(6, 16, 1.5, 1.5, P["gold"])


def puerta(c):
    c.rect(0, 0, 23, 43, P["wood_dd"]); c.rect(2, 2, 21, 43, P["wood_d"])
    for x in (6, 11, 16):
        c.vline(x, 2, 43, P["wood_dd"])
    c.hline(2, 21, 12, P["wood"]); c.hline(2, 21, 32, P["wood"]); c.px(18, 24, P["metal_l"])


def ventana(c):
    c.rect(0, 0, 23, 23, P["wood_d"]); c.rect(2, 2, 21, 21, P["night_2"])
    c.vline(11, 2, 21, P["wood_d"]); c.hline(2, 21, 11, P["wood_d"]); c.px(5, 5, P["fog_l"]); c.px(16, 15, P["fog"])


def cuadro(c):
    c.rect(0, 0, 11, 11, P["gold"]); c.rect(2, 2, 9, 9, P["paper_d"]); c.px(4, 5, P["hair"]); c.px(7, 5, P["hair"])
    c.rect(4, 6, 4, 8, P["shirt_d"]); c.rect(7, 6, 7, 8, P["dress"])


def cruz(c):
    c.rect(7, 0, 9, 31, P["wood"]); c.rect(1, 8, 15, 10, P["wood"]); c.vline(7, 0, 31, P["wood_d"])
    c.ellipse(8, 29, 6, 2, P["stone_d"])
    for x in (3, 12):
        c.ellipse(x, 11, 1.5, 1.5, P["cempa"])


def nopal(c):
    for (x, y, rx, ry) in ((12, 20, 5, 7), (6, 10, 4, 6), (18, 8, 4, 5), (13, 3, 3, 3)):
        c.ellipse(x, y, rx, ry, P["maguey"]); c.ellipse(x - 1, y - 1, rx - 2, ry - 2, P["maguey_l"])
        c.px(x + 1, y + 1, P["red"]) if (x + y) % 3 == 0 else None
    c.rect(11, 25, 13, 27, P["maguey_d"])


def piedras(c):
    c.ellipse(5, 7, 4, 3, P["stone"]); c.ellipse(11, 8, 4, 2, P["stone_d"]); c.ellipse(4, 6, 2, 1, P["stone_l"])


def arbol_seco(c):
    c.line(32, 95, 30, 40, P["wood_d"], 4); c.line(31, 95, 29, 50, P["wood"], 1)
    for (x0, y0, x1, y1, w) in ((30, 50, 12, 30, 3), (30, 45, 50, 22, 3), (14, 32, 6, 14, 2), (45, 25, 58, 12, 2),
                                (30, 40, 33, 8, 2), (20, 36, 22, 20, 1), (48, 24, 44, 6, 1), (8, 18, 2, 10, 1)):
        c.line(x0, y0, x1, y1, P["wood_d"], w)
    c.line(28, 95, 22, 95, P["wood_d"], 2); c.line(34, 95, 40, 95, P["wood_d"], 2)


def molino(c):
    c.rect(10, 30, 70, 111, P["stone_d"])
    for y in range(32, 110, 8):
        off = 6 if (y // 8) % 2 else 0
        for x in range(10 + off, 70, 12):
            c.rect(x + 1, y + 1, x + 10, y + 6, P["stone"]); c.hline(x + 1, x + 10, y + 1, P["stone_l"])
    c.poly([(4, 32), (40, 6), (76, 32)], P["teja"]); c.line(4, 32, 40, 6, P["teja_l"])
    c.rect(32, 80, 46, 111, P["wood_dd"]); c.rect(20, 46, 30, 58, P["night_1"]); c.rect(50, 46, 60, 58, P["night_1"])
    c.rect(70, 60, 74, 64, P["wood_d"])  # eje de la rueda


def rueda(c, i):
    cx = cy = 23
    c.ellipse(cx, cy, 22, 22, P["wood_d"]); c.ellipse(cx, cy, 18, 18, (0, 0, 0, 0))
    for k in range(8):
        a = (k / 8 + i / 32) * 2 * math.pi
        c.line(cx, cy, cx + math.cos(a) * 21, cy + math.sin(a) * 21, P["wood"], 2)
        c.rect(cx + math.cos(a) * 21 - 2, cy + math.sin(a) * 21 - 2, cx + math.cos(a) * 21 + 1, cy + math.sin(a) * 21 + 1, P["wood_d"])
    c.ellipse(cx, cy, 3, 3, P["metal"])


def arco_alba(c, i):
    glow = [P["cempa_l"], P["flame_c"], P["cempa_l"], P["cempa"]][i]
    c.rect(4, 10, 11, 95, P["stone"]); c.rect(52, 10, 59, 95, P["stone"])
    c.rect(4, 4, 59, 12, P["stone_l"]); c.hline(4, 59, 12, P["stone_d"])
    from world import BAYER
    for y in range(13, 95):
        for x in range(12, 52):
            # luz cálida que sube desde el suelo, con un brillo que respira según el cuadro
            v = (y - 13) / 82 * 0.8 + 0.15 * math.sin((x / 40 + i / 4) * 2 * math.pi) * 0.3
            if v > BAYER[y % 4, x % 4]:
                c.px(x, y, glow[:3] + (int(60 + 110 * v),))
    for x in range(8, 58, 6):
        c.ellipse(x, 4, 2, 2, P["cempa"])


def puesto_kermes(c):
    c.rect(4, 22, 7, 55, P["wood_d"]); c.rect(56, 22, 59, 55, P["wood_d"])
    stripes = [P["papel_1"], P["paper"]]
    for x in range(0, 64):
        for y in range(10, 24):
            if y - 10 <= 3 + abs(((x // 8) % 2) * 2):
                c.px(x, y, stripes[(x // 8) % 2])
    c.rect(4, 38, 59, 44, P["wood"]); c.hline(4, 59, 38, P["wood_l"])
    for x in range(8, 56, 6):
        c.ellipse(x, 36, 2, 1.5, [P["cempa"], P["papel_3"], P["papel_4"]][(x // 6) % 3])
    c.rect(26, 2, 37, 9, P["paper"]); c.hline(28, 35, 5, P["red"])


def papel_picado(c, i):
    cols = [P["papel_1"], P["papel_2"], P["papel_3"], P["papel_4"], P["papel_5"]]
    c.line(0, 1, 31, 1 + (i % 2), P["outline"], 1)
    for k in range(4):
        x0 = k * 8 + 1
        sway = (1 if (i + k) % 2 else 0)
        col = cols[(k + 1) % 5]
        c.rect(x0, 2, x0 + 5, 9 + sway, col)
        c.px(x0 + 2, 4, (0, 0, 0, 0)); c.px(x0 + 3, 6, (0, 0, 0, 0)); c.px(x0 + 1, 7, (0, 0, 0, 0))
        for x in range(x0, x0 + 6, 2):
            c.px(x, 9 + sway, (0, 0, 0, 0))


def letrero_cantina(c):
    c.rect(0, 0, 47, 15, P["wood_d"]); c.rect(2, 2, 45, 13, P["wood"])
    # "CANTINA" en letras de 3x5
    font = {"C": ["111", "100", "100", "100", "111"], "A": ["010", "101", "111", "101", "101"],
            "N": ["101", "111", "111", "111", "101"], "T": ["111", "010", "010", "010", "010"], "I": ["111", "010", "010", "010", "111"]}
    x = 5
    for ch in "CANTINA":
        g = font[ch]
        for yy, row in enumerate(g):
            for xx, b in enumerate(row):
                if b == "1":
                    c.px(x + xx, 5 + yy, P["cempa_l"])
        x += 5


def barra(c):
    c.rect(0, 6, 63, 31, P["wood_d"]); c.rect(0, 4, 63, 7, P["wood"]); c.hline(0, 63, 4, P["wood_l"])
    for x in range(4, 60, 10):
        c.rect(x, 11, x + 6, 27, P["wood_dd"])
    c.px(20, 2, P["bottle"]); c.rect(19, 0, 21, 3, P["bottle"]); c.rect(40, 1, 42, 3, P["gold"])


def repisa(c):
    for y in (12, 28):
        c.rect(0, y, 47, y + 2, P["wood"])
        for k, x in enumerate(range(3, 46, 6)):
            col = [P["bottle"], P["teja"], P["gold"], P["bottle_d"]][k % 4]
            c.rect(x, y - 8, x + 2, y - 1, col); c.px(x + 1, y - 9, col); c.px(x + 2, y - 7, shade(col, 1.3))


def mesa_cantina(c):
    c.ellipse(16, 4, 15, 3, P["wood"]); c.hline(3, 29, 3, P["wood_l"]); c.rect(15, 6, 17, 19, P["wood_d"]); c.hline(10, 22, 19, P["wood_d"])
    c.rect(6, 0, 7, 3, P["bottle"]); c.rect(22, 1, 24, 3, P["gold"])


def calavera(c):
    c.ellipse(4, 3, 3.5, 3, P["paper"]); c.rect(2, 5, 6, 7, P["paper"])
    c.px(3, 3, P["papel_3"]); c.px(5, 3, P["papel_3"]); c.px(4, 5, P["papel_1"]); c.hline(3, 5, 7, P["outline"])


def lapida(c):
    c.rect(2, 4, 13, 19, P["stone"]); c.ellipse(7.5, 4, 5.5, 4, P["stone"]); c.vline(2, 4, 19, P["stone_d"])
    c.vline(7, 6, 12, P["stone_d"]); c.hline(5, 10, 8, P["stone_d"])


def tumba_flor(c):
    for x in range(1, 15, 3):
        c.vline(x, 4, 9, P["maguey_d"]); c.ellipse(x, 3, 1.5, 1.5, P["cempa"])


# ------------------------------------------------------------------ altar y veladora (fuentes de luz)
def flame_px(c, x, y, i):
    dx = (0, 1, 0, -1)[i % 4]
    c.px(x, y, P["flame_c"]); c.px(x + dx, y - 1, P["flame_m"]); c.px(x, y - 2 - (i % 2), P["flame_e"])


def veladora(c, i):
    c.rect(2, 5, 6, 11, P["candle"]); c.vline(2, 5, 11, P["candle_d"]); c.hline(2, 6, 11, P["cempa_d"])
    c.rect(2, 7, 6, 9, P["papel_1"])  # vaso pintado
    flame_px(c, 4, 4, i)


def altar(c, i):
    # mesa escalonada con mantel morado
    c.rect(2, 30, 45, 47, P["wood_d"]); c.rect(1, 28, 46, 33, P["papel_5"]); c.hline(1, 46, 28, shade(P["papel_5"], 1.2))
    c.rect(8, 18, 39, 29, P["wood"]); c.rect(7, 17, 40, 20, P["papel_5"])
    c.rect(15, 8, 32, 18, P["wood"]); c.rect(14, 7, 33, 9, P["papel_5"])
    # foto familiar
    c.rect(20, 0, 27, 7, P["gold"]); c.rect(21, 1, 26, 6, P["paper_d"]); c.px(22, 3, P["hair"]); c.px(25, 3, P["hair"])
    # cempasúchil
    for x, y in ((4, 27), (9, 26), (38, 26), (43, 27), (11, 16), (36, 16), (17, 6), (30, 6), (24, 26)):
        c.ellipse(x, y, 2, 1.5, P["cempa"]); c.px(x, y - 1, P["cempa_l"])
    # calaveritas y pan
    c.ellipse(15, 26, 2, 1.5, P["paper"]); c.ellipse(32, 26, 2, 1.5, P["paper"]); c.ellipse(24, 15, 3, 2, P["corn"])
    # veladoras
    for x, y in ((6, 24), (41, 24), (13, 13), (34, 13)):
        c.rect(x - 1, y, x + 1, y + 3, P["candle"])
        flame_px(c, x, y - 1, i + x)
    # papel picado arriba
    for k, x in enumerate(range(2, 46, 6)):
        c.rect(x, 0, x + 4, 4, [P["papel_1"], P["papel_2"], P["papel_3"], P["papel_4"]][k % 4])


# ------------------------------------------------------------------ partículas y efectos (sin contorno)
def fx(name, draw, w, h, n=1, fps=0):
    frames = []
    for i in range(n):
        c = Canvas(w, h)
        draw(c, i)
        frames.append(c)
    strip(name, frames, FX, fps=fps, category="fx", pivot=(0.5, 0.5), sorting="FX")


def p_humo(c, i):
    r = 1.5 + i
    c.ellipse(4, 4, r, r, P["smoke"]); c.ellipse(3, 3, max(0.5, r - 1.5), max(0.5, r - 1.5), P["smoke_l"])


def p_polvo(c, i):
    c.ellipse(2, 2, 1.5 - i * 0.5, 1.5 - i * 0.5, (140, 128, 112, 200 - i * 60))


def p_chispa(c, i):
    c.px(1, 1, P["flame_c"]); c.px(0, 1, P["flame_m"][:3] + (140,)); c.px(1, 0, P["flame_m"][:3] + (140,))


def p_gota(c, i):
    c.px(1, 0, P["foam"]); c.px(1, 1, P["water_l"]); c.px(1, 2, P["water"])


def p_brillo(c, i):
    col = P["flame_c"]
    c.px(2, 2, col)
    if i == 0:
        c.px(2, 0, col[:3] + (160,)); c.px(2, 4, col[:3] + (160,)); c.px(0, 2, col[:3] + (160,)); c.px(4, 2, col[:3] + (160,))
    else:
        for d in (1,):
            c.px(2 - d, 2 - d, col[:3] + (180,)); c.px(2 + d, 2 + d, col[:3] + (180,)); c.px(2 - d, 2 + d, col[:3] + (180,)); c.px(2 + d, 2 - d, col[:3] + (180,))


def p_sombra(c, i):
    c.ellipse(2, 2, 2 - i * 0.6, 2 - i * 0.6, P["shadow"])


def p_niebla(c, i):
    import numpy as np
    from world import periodic_noise, BAYER
    n = periodic_noise(64, 32, 90 + i, octaves=((2, 1.0), (4, 0.5)))
    for y in range(32):
        for x in range(64):
            fall = (1 - abs(y - 16) / 16) * (1 - abs(x - 32) / 32)
            v = n[y, x] * fall
            if v > 0.12 + BAYER[y % 4, x % 4] * 0.25:
                c.px(x, y, P["fog_l"][:3] + (int(90 * v + 30),))


def p_petalo(c, i):
    c.px(1, 1, P["cempa"]); c.px(2, 1, P["cempa_l"]); c.px(1, 2, P["cempa_d"])


# ------------------------------------------------------------------ Nivel 1: El Río de las Lágrimas
def tina(c):
    c.poly([(2, 6), (29, 6), (26, 17), (5, 17)], P["metal"]); c.hline(2, 29, 6, P["metal_l"]); c.hline(3, 28, 7, P["metal_d"] if "metal_d" in P else shade(P["metal"], 0.8))
    for x in (6, 12, 18, 24):
        c.vline(x, 8, 16, shade(P["metal"], 0.85))
    c.rect(0, 5, 2, 7, P["metal"]); c.rect(29, 5, 31, 7, P["metal"])        # asas
    c.hline(5, 26, 18, P["mud_d"])


def choza(c):
    c.rect(6, 22, 57, 55, P["wood_d"])
    for x in range(6, 58, 5):
        c.vline(x, 22, 55, P["wood_dd"])
    c.poly([(0, 24), (32, 4), (63, 24)], P["corn_d"])                      # techo de palma
    for x in range(2, 62, 3):
        c.line(x, 24, 32 + (x - 32) * 0.2, 6, P["corn"], 1)
    c.hline(0, 63, 24, P["corn_l"])
    c.rect(24, 34, 37, 55, P["night_1"])                                     # puerta oscura
    c.rect(44, 30, 52, 37, P["night_2"]); c.vline(48, 30, 37, P["wood_d"])  # ventana
    c.line(10, 40, 18, 52, P["leather"], 1)                                  # red de pesca colgada
    for y in range(42, 52, 3):
        c.hline(10, 18, y, P["leather"])


def letrero_molino(c):
    # tablón en forma de flecha que apunta al molino; "MOLINO" (33 px de tinta) cabe completo con margen
    c.rect(21, 14, 23, 31, P["wood_d"])                                       # poste
    c.poly([(1, 2), (38, 2), (43, 8), (38, 14), (1, 14)], P["wood"])
    c.hline(1, 38, 2, P["wood_l"]); c.hline(1, 38, 14, P["wood_d"])
    from font import render_text
    render_text(c, 4, 3, "MOLINO", P["paper"])                                # mayúsculas en las filas 5-11


def juncos(c, i):
    for k, x in enumerate((2, 5, 8, 11, 13)):
        sway = 1 if (i + k) % 2 else 0
        c.line(x, 15, x + sway, 4 + (k * 3) % 6, [P["reed_d"], P["reed"], P["reed_l"]][k % 3], 1)


def roca_rio(c):
    c.ellipse(16, 12, 15, 9, P["stone_d"]); c.ellipse(13, 9, 10, 6, P["stone"]); c.ellipse(10, 7, 5, 3, P["stone_l"])
    c.hline(2, 30, 20, P["water_l"]); c.px(6, 19, P["foam"]); c.px(24, 19, P["foam"])


def lirios(c):
    for x, y in ((4, 5), (12, 4), (20, 6)):
        c.ellipse(x, y, 3, 1.5, P["maguey"]); c.px(x, y - 1, P["papel_5"]); c.px(x + 1, y - 1, P["white"])



def muro_neblina():
    """Neblina espesa que cierra el paso en el Nivel 2 hasta encender la ofrenda (48x288 px = 1.5 x 9 u, sin contorno)."""
    import numpy as np
    from world import BAYER
    w, h = 48, 288
    rnd = np.random.default_rng(41)

    def ruido(celda):
        gw, gh = w // celda + 2, h // celda + 2
        g = rnd.random((gh, gw))
        ys, xs = np.mgrid[0:h, 0:w] / celda
        x0, y0 = xs.astype(int), ys.astype(int)
        fx, fy = xs - x0, ys - y0
        fx, fy = fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy)
        a = g[y0, x0] * (1 - fx) + g[y0, x0 + 1] * fx
        b = g[y0 + 1, x0] * (1 - fx) + g[y0 + 1, x0 + 1] * fx
        return a * (1 - fy) + b * fy

    n = ruido(16) * 0.55 + ruido(8) * 0.3 + ruido(4) * 0.15
    c = Canvas(w, h)
    for y in range(h):
        alto = y / (h - 1)                       # 0 arriba, 1 al ras del suelo
        for x in range(w):
            centro = max(0.0, 1 - abs(x + 0.5 - w / 2) / (w / 2)) ** 0.6
            v = centro * (0.45 + 0.55 * alto) * (0.55 + 0.75 * n[y, x])
            if v > 0.12 + BAYER[y % 4, x % 4] * 0.3:
                col = mix(P["fog"], P["fog_l"], min(1.0, v * 1.2))
                c.px(x, y, col[:3] + (int(110 + 120 * min(1.0, v)),))
    return c


def build():
    REG.clear()
    one("Lata_Petroleo", lata, 12, 15, category="pickup", collider="trigger")
    one("Botella", botella, 8, 16, category="pickup", collider="trigger")
    one("Copal", copal, 10, 10, category="pickup", collider="trigger")
    for i, (name, label) in enumerate(MEMS):
        c = Canvas(16, 16)
        mem_icon(i)(c)
        c.outline()
        strip(name, [c], OUT, category="memory", collider="trigger", light=dict(color="#FFD890", radius=1.2, intensity=0.6), sub="Recuerdos")
    anim("Escondite_Milpa", milpa, 32, 48, 2, fps=2, category="hide", collider="trigger")
    anim("Escondite_Carrizal", carrizal, 32, 48, 2, fps=2, category="hide", collider="trigger")
    one("Escondite_Maguey", maguey, 40, 32, category="hide", collider="trigger")
    one("Escondite_Barril", barril, 20, 28, category="hide", collider="trigger")
    one("Escondite_Cama", cama, 56, 28, category="hide", collider="trigger")
    anim("Charco", charco, 32, 6, 3, fps=3, category="noise", collider="trigger")
    one("Mesa_Comida", mesa_comida, 40, 24)
    one("Silla", silla, 12, 20)
    one("Reloj_Detenido", reloj, 14, 20)
    one("Puerta", puerta, 24, 44, collider="trigger", category="door")
    one("Ventana", ventana, 24, 24)
    one("Cuadro_Familia", cuadro, 12, 12)
    one("Cruz_Camino", cruz, 16, 32)
    one("Nopal", nopal, 24, 28)
    one("Piedras", piedras, 16, 10)
    one("Arbol_Seco", arbol_seco, 64, 96)
    one("Molino_Viejo", molino, 80, 112)
    anim("Molino_Rueda", rueda, 48, 48, 4, fps=4, pivot=(0.5, 0.5))
    anim("Arco_Alba", arco_alba, 64, 96, 4, fps=4, category="goal", collider="trigger",
         light=dict(color="#FFC24A", radius=4.0, intensity=1.2))
    one("Puesto_Kermes", puesto_kermes, 64, 56)
    anim("Papel_Picado", papel_picado, 32, 12, 2, fps=2, pivot=(0.5, 1.0))
    one("Letrero_Cantina", letrero_cantina, 48, 16)
    one("Barra_Cantina", barra, 64, 32, collider="box")
    one("Repisa_Botellas", repisa, 48, 32)
    one("Mesa_Cantina", mesa_cantina, 32, 20)
    one("Calavera_Azucar", calavera, 8, 8)
    one("Lapida", lapida, 16, 20)
    one("Flores_Cempasuchil", tumba_flor, 16, 10)
    anim("Veladora", veladora, 8, 12, 4, fps=8, category="light", light=dict(color="#FFB347", radius=1.6, intensity=0.9))
    anim("Altar", altar, 48, 48, 4, fps=8, category="altar", collider="trigger",
         light=dict(color="#FFB347", radius=3.5, intensity=1.1))
    one("Tina_Bano", tina, 32, 20)
    one("Choza_Pescador", choza, 64, 56)
    one("Letrero_Molino", letrero_molino, 46, 32)
    anim("Juncos", juncos, 16, 16, 2, fps=2)
    one("Roca_Rio", roca_rio, 32, 22)
    one("Lirios_Agua", lirios, 24, 8)
    strip("Muro_Neblina", [muro_neblina()], OUT, sorting="FrentePlano")
    fx("FX_Humo", p_humo, 8, 8, 4)
    fx("FX_Polvo", p_polvo, 4, 4, 3)
    fx("FX_Chispa", p_chispa, 2, 2, 1)
    fx("FX_Gota", p_gota, 3, 3, 1)
    fx("FX_Brillo", p_brillo, 5, 5, 2)
    fx("FX_Sombra", p_sombra, 4, 4, 3)
    fx("FX_Niebla", p_niebla, 64, 32, 2)
    fx("FX_Petalo", p_petalo, 3, 3, 1)
    write_meta_json(os.path.join(OUT, "Props.json"), dict(ppu=32, items=REG))


if __name__ == "__main__":
    build()
    print(len(REG), "objetos")
