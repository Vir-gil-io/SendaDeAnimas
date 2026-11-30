# -*- coding: utf-8 -*-
"""Motor mínimo de pixel art para Senda de Ánimas.

Todo se dibuja a 1x (un píxel del arte = un píxel de la textura), sin antialiasing.
Los personajes se construyen con un "títere": articulaciones con cinemática inversa
de dos huesos y extremidades dibujadas con pinceles cuadrados, para que todas las
animaciones mantengan proporciones idénticas cuadro a cuadro.
"""
import json
import math
import os

import numpy as np
from PIL import Image, ImageDraw

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
ASSETS = os.path.join(ROOT, "Assets")


def hx(s, a=255):
    s = s.lstrip("#")
    return (int(s[0:2], 16), int(s[2:4], 16), int(s[4:6], 16), a)


# ---------------------------------------------------------------- paleta maestra
# Basada en la paleta del GDD (sección 2.7 y prompt de Juan). Fría y desaturada;
# los únicos acentos cálidos son la llama, el cempasúchil y el paliacate.
P = {
    "outline": hx("1A1218"),
    # piel
    "skin_l": hx("A8744F"), "skin": hx("8C5A3C"), "skin_d": hx("6B4028"),
    # sombrero de palma
    "hat_l": hx("E0C590"), "hat": hx("C9A86A"), "hat_d": hx("9B7B46"),
    # camisa de manta
    "shirt_l": hx("F0E8D8"), "shirt": hx("D8CDBA"), "shirt_d": hx("A89982"),
    # mezclilla
    "jean_l": hx("55657F"), "jean": hx("3E4C63"), "jean_d": hx("2A3547"),
    # cuero
    "leather": hx("4A3426"), "leather_d": hx("2E2017"),
    # pelo
    "hair_l": hx("3A3230"), "hair": hx("1E1A18"),
    # farol
    "metal_l": hx("8A8070"), "metal": hx("5A5248"), "glass_off": hx("3B4250"),
    "flame_c": hx("FFE9A8"), "flame_m": hx("FFB347"), "flame_e": hx("FF7A1A"),
    # botella
    "bottle_l": hx("6FA06A"), "bottle": hx("3F6B45"), "bottle_d": hx("27452E"),
    # Hachi
    "dog_l": hx("4A4440"), "dog": hx("2A2624"), "dog_d": hx("171413"),
    "dog_tan_l": hx("9C7448"), "dog_tan": hx("7A5636"),
    "red_l": hx("E0443C"), "red": hx("B02A2A"), "red_d": hx("7A1C22"),
    "eye_glow": hx("E8D8A0"), "eye_red": hx("FF4A3A"),
    # Lupe / Rosita
    "rebozo_l": hx("6A7FA8"), "rebozo": hx("4A5E86"), "rebozo_d": hx("34446A"),
    "dress_l": hx("C98A8A"), "dress": hx("A86868"), "dress_d": hx("7E4A52"),
    "rosita_l": hx("E6C35A"), "rosita": hx("C9A23E"), "rosita_d": hx("92742A"),
    # Llorona
    "ghost_l": hx("F2F4F8"), "ghost": hx("C8D2E0"), "ghost_d": hx("8C9AB4"), "ghost_dd": hx("5E6A86"),
    "ghost_skin": hx("B8C0CC"), "ghost_skin_d": hx("8A94A6"),
    # Lechuza
    "owl_l": hx("8C7C6A"), "owl": hx("5E5246"), "owl_d": hx("3A322C"), "owl_face": hx("C9BBA6"),
    # Charro
    "black_l": hx("3A3A48"), "black": hx("1E1E28"), "black_d": hx("0E0E14"),
    "silver_l": hx("E8EAF0"), "silver": hx("A8AEBC"), "gold": hx("D8B050"),
    "skull": hx("D8D4C8"), "skull_d": hx("A09A8C"),
    "horse_l": hx("2E2A30"), "horse": hx("18161A"), "horse_d": hx("0A090B"),
    "fire_c": hx("FFE08A"), "fire_m": hx("FF8A2A"), "fire_e": hx("C83A1A"),
    # sombras
    "shadow_l": hx("2C2638", 230), "shadow": hx("16121E", 230), "shadow_d": hx("0A0810", 240),
    "shadow_eye": hx("8AF0E8"),
    # entorno
    "night_1": hx("141824"), "night_2": hx("1E2436"), "night_3": hx("2A3148"), "night_4": hx("3A4260"),
    "dusk_1": hx("4A3A5E"), "dusk_2": hx("6A4A6E"), "dusk_3": hx("8A5A6E"), "dusk_4": hx("B0706A"),
    "fog_l": hx("8A94B0"), "fog": hx("5E6A88"),
    "grass_l": hx("6A7A5A"), "grass": hx("4A5A44"), "grass_d": hx("323E30"),
    "dirt_l": hx("7A6A5A"), "dirt": hx("5A4C42"), "dirt_d": hx("3C3230"), "dirt_dd": hx("28221F"),
    "stone_l": hx("8A8C94"), "stone": hx("62646E"), "stone_d": hx("42444E"), "stone_dd": hx("2C2D36"),
    "adobe_l": hx("B08A6A"), "adobe": hx("8C6A52"), "adobe_d": hx("664C3C"), "adobe_dd": hx("46342A"),
    "wood_l": hx("8A6A4A"), "wood": hx("664C36"), "wood_d": hx("463424"), "wood_dd": hx("2E2218"),
    "teja_l": hx("A85A44"), "teja": hx("844434"), "teja_d": hx("5C2E26"),
    "water_l": hx("6A8AA8"), "water": hx("3E5A7A"), "water_d": hx("2A3E5A"), "water_dd": hx("1C2A40"), "foam": hx("B8CCE0"),
    "mud_l": hx("5E5244"), "mud": hx("443C32"), "mud_d": hx("2E2822"),
    "maguey_l": hx("7A9A84"), "maguey": hx("547464"), "maguey_d": hx("36503F"),
    "corn_l": hx("C8B47A"), "corn": hx("A08E58"), "corn_d": hx("6E6038"),
    "reed_l": hx("8A9A6A"), "reed": hx("627248"), "reed_d": hx("414C30"),
    "cempa_l": hx("FFC24A"), "cempa": hx("F09A1E"), "cempa_d": hx("B86A10"),
    "candle": hx("EDE4D0"), "candle_d": hx("BFB49C"),
    "papel_1": hx("E05A8A"), "papel_2": hx("F0A030"), "papel_3": hx("5AB0D8"), "papel_4": hx("8AD05A"), "papel_5": hx("B07AE0"),
    "copal": hx("D8C8A0"), "copal_d": hx("A89870"), "smoke_l": hx("C8C8D0", 200), "smoke": hx("9898A8", 160),
    "paper": hx("E8DCC0"), "paper_d": hx("C8B898"),
    "white": hx("FFFFFF"), "clear": (0, 0, 0, 0),
}


def shade(c, f):
    """Aclara (f>1) u oscurece (f<1) un color conservando alfa."""
    return tuple(int(max(0, min(255, round(v * f)))) for v in c[:3]) + (c[3],)


def mix(a, b, t):
    return tuple(int(round(a[i] * (1 - t) + b[i] * t)) for i in range(4))


# ---------------------------------------------------------------- lienzo
class Canvas:
    def __init__(self, w, h):
        self.w, self.h = w, h
        self.a = np.zeros((h, w, 4), dtype=np.uint8)

    # -- primitivas básicas
    def px(self, x, y, c):
        x, y = int(round(x)), int(round(y))
        if 0 <= x < self.w and 0 <= y < self.h and c is not None:
            if c[3] == 0:                      # alfa 0 = borrar
                self.a[y, x] = (0, 0, 0, 0)
            elif c[3] == 255 or self.a[y, x, 3] == 0:
                self.a[y, x] = c
            else:
                t = c[3] / 255.0
                self.a[y, x, :3] = (self.a[y, x, :3] * (1 - t) + np.array(c[:3]) * t).astype(np.uint8)
                self.a[y, x, 3] = max(self.a[y, x, 3], c[3])

    def get(self, x, y):
        if 0 <= x < self.w and 0 <= y < self.h:
            return tuple(int(v) for v in self.a[y, x])
        return (0, 0, 0, 0)

    def rect(self, x0, y0, x1, y1, c):
        """Rectángulo relleno inclusivo."""
        x0, x1 = sorted((int(round(x0)), int(round(x1))))
        y0, y1 = sorted((int(round(y0)), int(round(y1))))
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                self.px(x, y, c)

    def hline(self, x0, x1, y, c):
        self.rect(x0, y, x1, y, c)

    def vline(self, x, y0, y1, c):
        self.rect(x, y0, x, y1, c)

    def line(self, x0, y0, x1, y1, c, w=1):
        x0, y0, x1, y1 = (int(round(v)) for v in (x0, y0, x1, y1))
        dx, dy = abs(x1 - x0), -abs(y1 - y0)
        sx, sy = (1 if x0 < x1 else -1), (1 if y0 < y1 else -1)
        err = dx + dy
        off = -(w // 2)
        while True:
            for by in range(w):
                for bx in range(w):
                    self.px(x0 + bx + off, y0 + by + off, c)
            if x0 == x1 and y0 == y1:
                break
            e2 = 2 * err
            if e2 >= dy:
                err += dy
                x0 += sx
            if e2 <= dx:
                err += dx
                y0 += sy

    def ellipse(self, cx, cy, rx, ry, c):
        """Elipse rellena con borde duro."""
        for y in range(int(cy - ry) - 1, int(cy + ry) + 2):
            for x in range(int(cx - rx) - 1, int(cx + rx) + 2):
                if rx <= 0 or ry <= 0:
                    continue
                if ((x - cx) / (rx + 0.35)) ** 2 + ((y - cy) / (ry + 0.35)) ** 2 <= 1.0:
                    self.px(x, y, c)

    def poly(self, pts, c):
        img = Image.new("L", (self.w, self.h), 0)
        ImageDraw.Draw(img).polygon([(round(x), round(y)) for x, y in pts], fill=255)
        m = np.array(img) > 0
        ys, xs = np.nonzero(m)
        for y, x in zip(ys, xs):
            self.px(x, y, c)

    def paste(self, other, ox, oy, flip=False):
        src = other.a[:, ::-1] if flip else other.a
        for y in range(other.h):
            for x in range(other.w):
                c = src[y, x]
                if c[3]:
                    self.px(ox + x, oy + y, tuple(int(v) for v in c))

    # -- post-proceso
    def outline(self, c=None, inner_dark=None):
        """Contorno exterior de 1 px (4-vecindad) alrededor de lo opaco."""
        c = c or P["outline"]
        alpha = self.a[:, :, 3] > 0
        pad = np.pad(alpha, 1)
        neigh = pad[:-2, 1:-1] | pad[2:, 1:-1] | pad[1:-1, :-2] | pad[1:-1, 2:]
        edge = neigh & ~alpha
        self.a[edge] = c
        return self

    def recolor(self, mapping):
        for src, dst in mapping.items():
            m = np.all(self.a == np.array(src, dtype=np.uint8), axis=-1)
            self.a[m] = dst
        return self

    def copy(self):
        c = Canvas(self.w, self.h)
        c.a = self.a.copy()
        return c

    def image(self):
        return Image.fromarray(self.a, "RGBA")


# ---------------------------------------------------------------- utilidades de títere
def ik2(root, target, l1, l2, bend=1):
    """Cinemática inversa de dos huesos. Devuelve la articulación media (rodilla/codo).
    bend=+1 dobla hacia +x (rodilla hacia adelante si el personaje mira a la derecha)."""
    rx, ry = root
    tx, ty = target
    dx, dy = tx - rx, ty - ry
    d = max(1e-6, math.hypot(dx, dy))
    d = min(d, l1 + l2 - 1e-3)
    a = (l1 * l1 - l2 * l2 + d * d) / (2 * d)
    h = math.sqrt(max(0.0, l1 * l1 - a * a))
    ux, uy = dx / max(1e-6, math.hypot(dx, dy)), dy / max(1e-6, math.hypot(dx, dy))
    mx, my = rx + ux * a, ry + uy * a
    # perpendicular
    px_, py_ = -uy, ux
    if px_ * bend < 0:
        px_, py_ = -px_, -py_
    return (mx + px_ * h, my + py_ * h)


def lerp(a, b, t):
    return a + (b - a) * t


def cyc(t, n):
    """Fase 0..1 del cuadro t de n."""
    return (t % n) / n


# ---------------------------------------------------------------- hojas de sprites y manifiesto
class Sheet:
    """Acumula animaciones (filas) de celdas del mismo tamaño y escribe PNG + manifiesto."""

    def __init__(self, name, cw, ch, ppu=32, pivot=(0.5, 0.0)):
        self.name, self.cw, self.ch, self.ppu, self.pivot = name, cw, ch, ppu, pivot
        self.rows = []  # (anim, [Canvas], fps, loop, extra)

    def add(self, anim, frames, fps=8, loop=True, **extra):
        for f in frames:
            assert (f.w, f.h) == (self.cw, self.ch), (anim, f.w, f.h)
        self.rows.append((anim, frames, fps, loop, extra))

    def save(self, folder, variants=None):
        """variants: dict nombre -> función(Canvas)->Canvas aplicada a cada cuadro."""
        cols = max(len(r[1]) for r in self.rows)
        W, H = cols * self.cw, len(self.rows) * self.ch
        outs = {self.name: None}
        if variants:
            for v in variants:
                outs[f"{self.name}_{v}"] = variants[v]
        os.makedirs(folder, exist_ok=True)
        anims = []
        for r, (anim, frames, fps, loop, extra) in enumerate(self.rows):
            anims.append(dict(name=anim, row=r, frames=len(frames), fps=fps, loop=loop, **extra))
        for oname, fn in outs.items():
            sheet = Image.new("RGBA", (W, H), (0, 0, 0, 0))
            for r, (anim, frames, fps, loop, extra) in enumerate(self.rows):
                for i, f in enumerate(frames):
                    g = fn(f) if fn else f
                    sheet.paste(g.image(), (i * self.cw, r * self.ch))
            sheet.save(os.path.join(folder, oname + ".png"))
        man = dict(sheet=self.name, cellWidth=self.cw, cellHeight=self.ch, ppu=self.ppu,
                   pivot=list(self.pivot), animations=anims,
                   variants=[k for k in outs if k != self.name])
        with open(os.path.join(folder, self.name + ".sheet.json"), "w", encoding="utf-8") as fh:
            json.dump(man, fh, indent=1, ensure_ascii=False)
        return man


def save_png(canvas_or_img, path):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    img = canvas_or_img.image() if isinstance(canvas_or_img, Canvas) else canvas_or_img
    img.save(path)


def write_meta_json(path, data):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "w", encoding="utf-8") as fh:
        json.dump(data, fh, indent=1, ensure_ascii=False)


def contact_sheet(png_path, out_path, scale=4, bg=(40, 44, 60)):
    """Vista previa ampliada para revisión (no va a Assets)."""
    im = Image.open(png_path).convert("RGBA")
    base = Image.new("RGBA", im.size, bg + (255,))
    base.alpha_composite(im)
    base = base.resize((im.width * scale, im.height * scale), Image.NEAREST)
    os.makedirs(os.path.dirname(out_path), exist_ok=True)
    base.save(out_path)
