# -*- coding: utf-8 -*-
"""Tilesets (32x32, PPU 32) y fondos de parallax (480x270, continuos en horizontal)."""
import math
import os
import random

import numpy as np
from PIL import Image

from px import P, Canvas, ASSETS, shade, mix, write_meta_json, save_png

T = 32
TILES = os.path.join(ASSETS, "Sprites", "Tiles")
BGS = os.path.join(ASSETS, "Sprites", "Backgrounds")


def periodic_noise(w, h, seed, octaves=((4, 1.0), (8, 0.5), (16, 0.25))):
    """Ruido suave periódico (se repite en w y h) a partir de sumas de senos."""
    rnd = np.random.RandomState(seed)
    yy, xx = np.mgrid[0:h, 0:w]
    out = np.zeros((h, w))
    for f, amp in octaves:
        for _ in range(3):
            fx, fy = rnd.randint(1, f + 1), rnd.randint(0, f + 1)
            ph = rnd.rand() * 2 * math.pi
            out += amp * np.sin(2 * math.pi * (fx * xx / w + fy * yy / h) + ph)
    out -= out.min()
    return out / max(1e-6, out.max())


BAYER = np.array([[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]) / 16.0


def ramp_pick(v, cols, x, y, dither=True):
    """Elige color de una rampa con tramado ordenado (dithering Bayer)."""
    n = len(cols)
    t = v * (n - 1)
    i = int(t)
    f = t - i
    if dither and i < n - 1 and f > BAYER[y % 4, x % 4]:
        i += 1
    return cols[min(i, n - 1)]


# ------------------------------------------------------------------ texturas de relleno (32x32, sin costuras)
def fill_texture(kind, seed=1):
    c = Canvas(T, T)
    rnd = random.Random(seed)
    n = periodic_noise(T, T, seed)
    if kind == "tierra":
        cols = [P["dirt_dd"], P["dirt_d"], P["dirt"], P["dirt_l"]]
        for y in range(T):
            for x in range(T):
                c.px(x, y, ramp_pick(0.15 + n[y, x] * 0.6, cols, x, y))
        for _ in range(7):  # piedritas
            x, y = rnd.randrange(T), rnd.randrange(T)
            c.px(x, y, P["stone"]); c.px((x + 1) % T, y, P["stone_l"]); c.px(x, (y + 1) % T, P["dirt_dd"])
    elif kind == "lodo":
        cols = [P["mud_d"], P["mud"], P["mud_l"]]
        for y in range(T):
            for x in range(T):
                c.px(x, y, ramp_pick(n[y, x] * 0.9, cols, x, y))
        for _ in range(5):
            x, y = rnd.randrange(T), rnd.randrange(T)
            c.rect(x, y, x + 2, y + 1, P["stone_d"]); c.px(x, y, P["stone"])
    elif kind == "roca":
        cols = [P["stone_dd"], P["stone_d"], P["stone"], P["stone_l"]]
        for y in range(T):
            for x in range(T):
                c.px(x, y, ramp_pick(0.2 + n[y, x] * 0.6, cols, x, y))
        # grietas
        for _ in range(3):
            x, y = rnd.randrange(T), rnd.randrange(T)
            for k in range(6):
                c.px((x + k) % T, (y + k // 2) % T, P["stone_dd"])
    elif kind == "empedrado":
        c.rect(0, 0, T - 1, T - 1, P["stone_dd"])
        for row in range(4):
            off = 4 if row % 2 else 0
            for col in range(4):
                x0 = (col * 8 + off) % T
                y0 = row * 8
                tone = [P["stone_d"], P["stone"], P["stone_d"], P["stone_l"]][(row * 3 + col) % 4]
                for yy in range(1, 7):
                    for xx in range(1, 7):
                        if (xx in (1, 6) and yy in (1, 6)):
                            continue
                        c.px((x0 + xx) % T, y0 + yy, tone)
                c.px((x0 + 2) % T, y0 + 2, shade(tone, 1.2))
    elif kind == "madera":
        for y in range(T):
            plank = y // 8
            base = [P["wood"], P["wood_d"], P["wood"], P["wood_l"]][plank % 4]
            for x in range(T):
                v = n[y, x]
                col = base if v > 0.3 else shade(base, 0.85)
                if y % 8 == 0:
                    col = P["wood_dd"]
                c.px(x, y, col)
            nail_x = (plank * 11) % T
            if y % 8 == 3:
                c.px(nail_x, y, P["metal_l"]); c.px((nail_x + 16) % T, y, P["metal_l"])
    elif kind == "adobe":
        c.rect(0, 0, T - 1, T - 1, P["adobe_dd"])
        for row in range(4):
            off = 8 if row % 2 else 0
            for col in range(2):
                x0 = (col * 16 + off) % T
                y0 = row * 8
                tone = P["adobe"] if (row + col) % 3 else P["adobe_d"]
                for yy in range(1, 7):
                    for xx in range(1, 15):
                        col_ = tone
                        if n[(y0 + yy) % T, (x0 + xx) % T] > 0.75:
                            col_ = P["adobe_l"]
                        c.px((x0 + xx) % T, y0 + yy, col_)
    elif kind == "teja":
        for y in range(T):
            for x in range(T):
                k = (x % 8)
                row = y // 6
                xs = (x + (4 if row % 2 else 0)) % 8
                col = P["teja"] if 1 < xs < 7 else P["teja_d"]
                if y % 6 == 0:
                    col = P["teja_d"]
                if xs in (2, 3) and y % 6 in (1, 2):
                    col = P["teja_l"]
                c.px(x, y, col)
    return c


# ------------------------------------------------------------------ juego de 16 piezas (vecindad N,E,S,O)
CAPS = {
    "tierra": ("pasto_seco", P["grass_l"], P["grass"], P["grass_d"]),
    "lodo": ("pasto_rio", P["reed_l"], P["reed"], P["reed_d"]),
    "roca": ("pasto", P["grass_l"], P["grass"], P["grass_d"]),
    "empedrado": ("guarnicion", P["stone_l"], P["stone"], P["stone_d"]),
    "madera": ("tabla", P["wood_l"], P["wood"], P["wood_d"]),
    "adobe": ("enjarre", P["adobe_l"], P["adobe"], P["adobe_d"]),
    "teja": ("caballete", P["teja_l"], P["teja"], P["teja_d"]),
}


def rule16(kind, seed):
    """Devuelve 16 lienzos indexados por máscara N=8,E=4,S=2,O=1 (1 = hay vecino igual)."""
    base = fill_texture(kind, seed)
    cap_kind, cl, cm, cd = CAPS[kind]
    rnd = random.Random(seed * 7)
    blades = [rnd.randint(0, 3) for _ in range(T)]
    out = []
    for mask in range(16):
        N, E, S, Wn = bool(mask & 8), bool(mask & 4), bool(mask & 2), bool(mask & 1)
        c = base.copy()
        o = P["outline"]
        if not Wn:
            c.vline(1, 0, T - 1, shade(c.get(1, 8), 0.75)); c.vline(0, 0, T - 1, o)
        if not E:
            c.vline(T - 2, 0, T - 1, shade(c.get(T - 2, 8), 0.75)); c.vline(T - 1, 0, T - 1, o)
        if not S:
            c.hline(0, T - 1, T - 2, shade(c.get(8, T - 2), 0.7)); c.hline(0, T - 1, T - 1, o)
        if not N:
            # remate superior según el material
            if cap_kind in ("pasto_seco", "pasto_rio", "pasto"):
                for x in range(T):
                    h = 3 + blades[x]
                    for y in range(0, h + 1):
                        col = cl if y <= 1 else (cm if y < h else cd)
                        c.px(x, y, col)
                    if blades[x] == 3:
                        c.px(x, h + 1, cd)
                c.hline(0, T - 1, 0, cl)
            elif cap_kind == "tabla":
                c.rect(0, 0, T - 1, 3, cm); c.hline(0, T - 1, 0, cl); c.hline(0, T - 1, 4, P["wood_dd"])
            else:
                c.rect(0, 0, T - 1, 2, cm); c.hline(0, T - 1, 0, cl); c.hline(0, T - 1, 3, cd)
            c.hline(0, T - 1, 0, cl)
            # esquinas exteriores redondeadas
            if not Wn:
                c.px(0, 0, (0, 0, 0, 0)); c.px(1, 0, o); c.px(0, 1, o)
            if not E:
                c.px(T - 1, 0, (0, 0, 0, 0)); c.px(T - 2, 0, o); c.px(T - 1, 1, o)
        if not S and not Wn:
            c.px(0, T - 1, (0, 0, 0, 0))
        if not S and not E:
            c.px(T - 1, T - 1, (0, 0, 0, 0))
        out.append(c)
    return out


def save_rule16(name, kind, seed, folder, bg_variant=True):
    tiles = rule16(kind, seed)
    sheet = Image.new("RGBA", (T * 4, T * 4))
    for m, t in enumerate(tiles):
        sheet.paste(t.image(), ((m % 4) * T, (m // 4) * T))
    save_png(sheet, os.path.join(folder, name + ".png"))
    meta = dict(type="rule16", cell=T, ppu=32, order="mask = N*8 + E*4 + S*2 + W*1 (1 = mismo tile al lado)",
                tiles=[dict(index=m, N=bool(m & 8), E=bool(m & 4), S=bool(m & 2), W=bool(m & 1)) for m in range(16)])
    write_meta_json(os.path.join(folder, name + ".tiles.json"), meta)
    if bg_variant:
        a = np.array(sheet).astype(float)
        g = a[:, :, :3].mean(axis=2, keepdims=True)
        a[:, :, :3] = (a[:, :, :3] * 0.6 + g * 0.4) * 0.5 + np.array([8, 10, 22]) * 0.5
        save_png(Image.fromarray(a.clip(0, 255).astype(np.uint8), "RGBA"), os.path.join(folder, name + "_Fondo.png"))
        write_meta_json(os.path.join(folder, name + "_Fondo.tiles.json"), meta)


def water_tiles(folder):
    """Agua animada: superficie y cuerpo, 4 cuadros cada una."""
    frames_s, frames_b = [], []
    n = periodic_noise(T, T, 77)
    for f in range(4):
        s = Canvas(T, T)
        b = Canvas(T, T)
        for y in range(T):
            for x in range(T):
                v = n[y, (x + f * 8) % T]
                b.px(x, y, ramp_pick(0.2 + v * 0.5 - y / T * 0.2, [P["water_dd"], P["water_d"], P["water"]], x, y))
                if y >= 6:
                    s.px(x, y, ramp_pick(0.25 + v * 0.5, [P["water_dd"], P["water_d"], P["water"]], x, y))
        for x in range(T):
            wy = 5 + round(math.sin((x + f * 8) * 2 * math.pi / 16) * 1.2)
            for y in range(wy, 7):
                s.px(x, y, P["water"])
            s.px(x, wy, P["water_l"])
            if (x + f * 5) % 11 == 0:
                s.px(x, wy - 1, P["foam"])
        for k in range(3):  # reflejos
            x = (5 + k * 11 + f * 3) % T
            s.px(x, 12 + k * 5, P["water_l"]); s.px(x + 1, 12 + k * 5, P["water_l"])
        frames_s.append(s)
        frames_b.append(b)
    sheet = Image.new("RGBA", (T * 4, T * 2))
    for i in range(4):
        sheet.paste(frames_s[i].image(), (i * T, 0))
        sheet.paste(frames_b[i].image(), (i * T, T))
    save_png(sheet, os.path.join(folder, "Agua.png"))
    write_meta_json(os.path.join(folder, "Agua.tiles.json"),
                    dict(type="animated", cell=T, ppu=32, fps=5,
                         tiles=[dict(name="Agua_Superficie", row=0, frames=4), dict(name="Agua_Profunda", row=1, frames=4)]))


def platform_tiles(folder):
    """Plataforma de madera de un solo sentido: izquierda, centro, derecha y pieza suelta (h=12 px útiles)."""
    sheet = Image.new("RGBA", (T * 4, T))
    for i, part in enumerate(("izq", "centro", "der", "suelta")):
        c = Canvas(T, T)
        c.rect(0, 0, T - 1, 3, P["wood"]); c.hline(0, T - 1, 0, P["wood_l"]); c.rect(0, 4, T - 1, 5, P["wood_d"])
        for x in range(0, T, 8):
            c.px(x + 3, 2, P["metal_l"])
        if part in ("izq", "suelta"):
            c.line(3, 6, 3, 14, P["wood_d"], 2); c.line(4, 6, 10, 12, P["wood_dd"], 1)
        if part in ("der", "suelta"):
            c.line(T - 4, 6, T - 4, 14, P["wood_d"], 2); c.line(T - 5, 6, T - 11, 12, P["wood_dd"], 1)
        c.outline()
        sheet.paste(c.image(), (i * T, 0))
    save_png(sheet, os.path.join(folder, "Plataforma_Madera.png"))
    write_meta_json(os.path.join(folder, "Plataforma_Madera.tiles.json"),
                    dict(type="row", cell=T, ppu=32, names=["Plataforma_Izq", "Plataforma_Centro", "Plataforma_Der", "Plataforma_Suelta"]))


def bridge_tiles(folder):
    """Puente del Alba: tablones con barandal, tres piezas."""
    sheet = Image.new("RGBA", (T * 3, T))
    for i in range(3):
        c = Canvas(T, T)
        c.rect(0, 20, T - 1, 25, P["wood"]); c.hline(0, T - 1, 20, P["wood_l"]); c.hline(0, T - 1, 25, P["wood_dd"])
        for x in range(0, T, 6):
            c.vline(x, 20, 25, P["wood_d"])
        c.hline(0, T - 1, 8, P["wood_l"]); c.hline(0, T - 1, 9, P["wood_d"])          # pasamanos
        if i != 1:
            px_ = 3 if i == 0 else T - 4
            c.rect(px_ - 1, 6, px_ + 1, 26, P["wood_d"]); c.vline(px_ - 1, 6, 26, P["wood"])
        c.vline(16, 10, 19, P["wood_dd"])
        for x in range(2, T, 9):  # cuerdas colgando
            c.px(x, 26, P["hat_d"]); c.px(x, 27, P["hat_d"])
        c.outline()
        sheet.paste(c.image(), (i * T, 0))
    save_png(sheet, os.path.join(folder, "Puente_Alba.png"))
    write_meta_json(os.path.join(folder, "Puente_Alba.tiles.json"),
                    dict(type="row", cell=T, ppu=32, names=["Puente_Inicio", "Puente_Centro", "Puente_Fin"]))


def build_tiles():
    z = {
        "Rancho": [("Rancho_Tierra", "tierra", 3), ("Rancho_Adobe", "adobe", 4), ("Rancho_Teja", "teja", 5), ("Rancho_PisoMadera", "madera", 6)],
        "Rio": [("Rio_Lodo", "lodo", 11), ("Rio_Roca", "roca", 12)],
        "Monte": [("Monte_Roca", "roca", 21), ("Monte_Tierra", "tierra", 22)],
        "Pueblo": [("Pueblo_Empedrado", "empedrado", 31), ("Pueblo_Adobe", "adobe", 32), ("Pueblo_Teja", "teja", 33), ("Pueblo_PisoMadera", "madera", 34)],
    }
    for zone, items in z.items():
        for name, kind, seed in items:
            save_rule16(name, kind, seed, os.path.join(TILES, zone))
    water_tiles(os.path.join(TILES, "Rio"))
    platform_tiles(os.path.join(TILES, "Comun"))
    bridge_tiles(os.path.join(TILES, "Puente"))


# ------------------------------------------------------------------ fondos de parallax
BW, BH = 480, 270


def sky(top, mid, bot, seed, stars=True, moon=None, sun=None):
    c = Canvas(BW, BH)
    cols = [top, mix(top, mid, 0.5), mid, mix(mid, bot, 0.33), mix(mid, bot, 0.66), bot]
    rnd = random.Random(seed)
    for y in range(BH):
        t = y / (BH - 1)
        for x in range(BW):
            c.px(x, y, ramp_pick(t, cols, x, y))
    if stars:
        for _ in range(70):
            x, y = rnd.randrange(BW), rnd.randrange(int(BH * 0.55))
            c.px(x, y, mix(P["fog_l"], P["white"], rnd.random() * 0.6))
    if moon:
        mx, my, r = moon
        c.ellipse(mx, my, r, r, P["fog_l"])
        c.ellipse(mx - 2, my - 1, r - 2, r - 2, mix(P["fog_l"], P["white"], 0.5))
        c.ellipse(mx + r * 0.5, my - r * 0.4, r * 0.7, r * 0.7, top)  # luna menguante
    if sun:
        sx, sy, r = sun
        for k in range(r * 3, 0, -6):
            c.ellipse(sx, sy, k, k * 0.6, mix(bot, P["cempa_l"], 0.25 * (1 - k / (r * 3))))
        c.ellipse(sx, sy, r, r, P["cempa_l"])
    return c


def ridge(c, base_y, amp, freqs, col, col_top=None, seed=0, decor=None):
    """Silueta continua en x (periódica en 480 px)."""
    rnd = random.Random(seed)
    phs = [rnd.random() * 6.28 for _ in freqs]
    heights = []
    for x in range(BW):
        h = sum(a * math.sin(2 * math.pi * f * x / BW + p) for (f, a), p in zip(freqs, phs))
        heights.append(int(base_y - amp * h))
    for x, top in enumerate(heights):
        for y in range(max(0, top), BH):
            c.px(x, y, col)
        if col_top:
            c.px(x, top, col_top)
    if decor:
        for _ in range(decor[1]):
            x = rnd.randrange(BW)
            decor[0](c, x, heights[x], col)
    return heights


def deco_maguey(c, x, y, col):
    for a in (-60, -35, -10, 10, 35, 60):
        r = math.radians(a)
        for k in range(10):
            c.px((x + math.sin(r) * k) % BW, y - math.cos(r) * k, col)


def deco_nopal(c, x, y, col):
    c.ellipse(x, y - 6, 3, 5, col); c.ellipse(x + 4, y - 12, 3, 4, col); c.ellipse(x - 4, y - 11, 2, 4, col)


def deco_tree(c, x, y, col):
    c.line(x, y, x, y - 30, col, 2)
    for k, (dx, dy) in enumerate(((-8, -18), (7, -22), (-5, -28), (6, -32), (0, -36))):
        c.line(x, y - 14 - k * 4, x + dx, y + dy - 4, col, 1)


def deco_cross(c, x, y, col):
    c.vline(x, y - 14, y, col); c.hline(x - 3, x + 3, y - 10, col)


def deco_house(c, x, y, col):
    w = 22
    c.rect(x, y - 14, x + w, y, col)
    c.poly([(x - 3, y - 14), (x + w // 2, y - 22), (x + w + 3, y - 14)], col)


def deco_church(c, x, y, col):
    c.rect(x, y - 30, x + 26, y, col); c.rect(x + 18, y - 52, x + 26, y - 30, col)
    c.poly([(x + 17, y - 52), (x + 22, y - 60), (x + 27, y - 52)], col); c.vline(x + 22, y - 66, y - 60, col)
    c.hline(x + 20, x + 24, y - 63, col)


def deco_reeds(c, x, y, col):
    for k in range(5):
        c.line(x + k * 2, y, x + k * 2 + (k % 2), y - 10 - (k * 3) % 7, col, 1)


def fog_layer(seed, alpha=110, bands=3):
    c = Canvas(BW, BH)
    n = periodic_noise(BW, 64, seed, octaves=((3, 1.0), (7, 0.5), (15, 0.3)))
    for b in range(bands):
        y0 = 120 + b * 45
        for y in range(64):
            fall = 1 - abs(y - 32) / 32
            for x in range(BW):
                v = n[y, x] * fall
                if v > 0.35 + BAYER[y % 4, x % 4] * 0.3:
                    c.px(x, y0 + y - 32 + b * 2, P["fog_l"][:3] + (int(alpha * (0.6 + 0.4 * v)),))
    return c


def build_backgrounds():
    zones = {
        "Rancho": dict(sky=(P["night_1"], P["dusk_1"], P["dusk_3"]), moon=(380, 50, 12),
                       ridges=[(170, 18, ((2, 1), (5, 0.4)), P["night_3"], None, None),
                               (200, 10, ((3, 1), (7, 0.5)), P["night_2"], (deco_maguey, 14), None),
                               (232, 6, ((4, 1), (9, 0.4)), P["night_1"], (deco_house, 3), None)]),
        "Rio": dict(sky=(P["night_1"], P["night_3"], P["dusk_2"]), moon=(120, 40, 10),
                    ridges=[(160, 16, ((2, 1), (6, 0.5)), P["night_3"], None, None),
                            (205, 8, ((3, 1), (8, 0.3)), P["night_2"], (deco_tree, 6), None),
                            (238, 4, ((5, 1), (11, 0.4)), P["night_1"], (deco_reeds, 40), None)]),
        "Monte": dict(sky=(P["night_1"], P["night_2"], P["dusk_1"]), moon=None,
                      ridges=[(140, 30, ((2, 1), (5, 0.6)), P["night_3"], None, None),
                              (185, 20, ((3, 1), (7, 0.5)), P["night_2"], (deco_nopal, 18), None),
                              (230, 10, ((4, 1), (10, 0.5)), P["night_1"], (deco_cross, 4), None)]),
        "Pueblo": dict(sky=(P["night_1"], P["dusk_2"], P["dusk_4"]), moon=(70, 60, 9),
                       ridges=[(175, 10, ((2, 1), (5, 0.3)), P["night_3"], (deco_church, 1), None),
                               (210, 6, ((3, 1), (8, 0.3)), P["night_2"], (deco_house, 9), None),
                               (240, 4, ((5, 1), (9, 0.4)), P["night_1"], (deco_house, 6), None)]),
        "Puente": dict(sky=(P["dusk_1"], P["dusk_3"], P["cempa_l"]), moon=None, sun=(240, 230, 18),
                       ridges=[(200, 14, ((2, 1), (4, 0.5)), P["dusk_2"], None, None),
                               (228, 8, ((3, 1), (7, 0.4)), P["dusk_1"], (deco_maguey, 8), None)]),
    }
    for zone, cfg in zones.items():
        folder = os.path.join(BGS, zone)
        top, mid, bot = cfg["sky"]
        s = sky(top, mid, bot, seed=hash(zone) % 1000, stars=zone != "Puente", moon=cfg.get("moon"), sun=cfg.get("sun"))
        save_png(s, os.path.join(folder, f"{zone}_0_Cielo.png"))
        for i, (by, amp, freqs, col, decor, _) in enumerate(cfg["ridges"], start=1):
            c = Canvas(BW, BH)
            ridge(c, by, amp, freqs, col, shade(col, 1.25), seed=i * 13 + len(zone), decor=decor)
            save_png(c, os.path.join(folder, f"{zone}_{i}_Capa.png"))
        save_png(fog_layer(seed=len(zone) * 3, alpha=90 if zone != "Puente" else 60),
                 os.path.join(folder, f"{zone}_9_Neblina.png"))
    write_meta_json(os.path.join(BGS, "Fondos.json"), dict(
        ppu=32, size=[BW, BH], note="Capa 0 = cielo (fija). Capas 1..3 de lejos a cerca. 9 = neblina al frente.",
        parallax={"0": 0.0, "1": 0.15, "2": 0.35, "3": 0.6, "9": 1.15}))


def build_nivel1_background():
    """Fondo dedicado del Nivel 1, El Río de las Lágrimas: cielo con luna, cerros, arboleda
    de sauces secos, la orilla opuesta y el río ancho que corre detrás de Juan."""
    folder = os.path.join(BGS, "Nivel1")
    s = sky(P["night_1"], P["night_3"], P["dusk_2"], seed=501, stars=True, moon=(330, 58, 13))
    save_png(s, os.path.join(folder, "Nivel1_0_Cielo.png"))
    # 1: cerros lejanos
    c = Canvas(BW, BH)
    ridge(c, 150, 22, ((2, 1), (5, 0.5)), P["night_3"], shade(P["night_3"], 1.2), seed=511)
    save_png(c, os.path.join(folder, "Nivel1_1_Cerros.png"))
    # 2: arboleda de sauces secos sobre la orilla opuesta
    c = Canvas(BW, BH)
    hs = ridge(c, 182, 8, ((3, 1), (8, 0.4)), P["night_2"], shade(P["night_2"], 1.2), seed=521, decor=(deco_tree, 9))
    rnd = random.Random(522)
    for _ in range(0):  # (sauces desactivados: se leían como manchas)
        x = rnd.randrange(BW)
        for k in range(14):
            c.px((x + k) % BW, hs[(x + k) % BW] - 26 + abs(7 - k), P["night_2"])
            c.vline((x + k) % BW, hs[(x + k) % BW] - 26 + abs(7 - k), hs[(x + k) % BW] - 14 + (k % 4), P["night_2"])
    save_png(c, os.path.join(folder, "Nivel1_2_Arboleda.png"))
    # 3: el río ancho con el reflejo de la luna, y la orilla cercana con carrizos
    c = Canvas(BW, BH)
    n = periodic_noise(BW, 60, 531, octaves=((6, 1.0), (14, 0.5), (30, 0.3)))
    top = 200
    for y in range(top, BH):
        for x in range(BW):
            v = n[(y - top) % 60, x] * 0.5 + (y - top) / (BH - top) * 0.4
            c.px(x, y, ramp_pick(v, [P["water_dd"], P["water_d"], P["water"]], x, y))
    for y in range(top, BH, 3):                                   # brillo de luna sobre el agua
        w = 6 + (y - top) // 6
        x0 = 330 - w // 2 + random.Random(y).randint(-3, 3)
        c.hline(x0, x0 + w, y, P["fog_l"] if (y // 3) % 2 else P["water_l"])
    for x in range(BW):
        c.px(x, top, P["water_l"]) if (x * 7) % 11 < 6 else None
    ridge(c, 246, 3, ((5, 1), (12, 0.5)), P["night_1"], shade(P["night_1"], 1.3), seed=532, decor=(deco_reeds, 60))
    save_png(c, os.path.join(folder, "Nivel1_3_Rio.png"))
    save_png(fog_layer(seed=541, alpha=100), os.path.join(folder, "Nivel1_9_Neblina.png"))


def build():
    build_tiles()
    build_backgrounds()
    build_nivel1_background()


if __name__ == "__main__":
    build()
    print("ok")
