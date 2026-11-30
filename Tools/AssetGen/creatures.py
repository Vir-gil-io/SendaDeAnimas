# -*- coding: utf-8 -*-
"""La Lechuza (48x48), el Charro Negro a caballo (64x64) y las Sombras (24x40)."""
import math
import os
import random

from px import P, Canvas, Sheet, ASSETS, shade, mix
from human import Pose, draw_human
from people import CHARRO


# ------------------------------------------------------------------ La Lechuza
def draw_lechuza(c, wing=0.0, dive=0.0, screech=False, perch=False, bob=0):
    """wing: -1 (alas abajo) .. +1 (alas arriba). dive: 0..1 inclina el cuerpo hacia abajo."""
    o, ol, od, face = P["owl"], P["owl_l"], P["owl_d"], P["owl_face"]
    cx, cy = 24, 24 + bob
    ang = dive * 0.9
    # ala lejana
    def wing_poly(side_dy, col, scale):
        base = (cx - 1, cy - 2)
        tip_y = cy - 2 - wing * 14 * scale
        pts = [base, (cx - 6, tip_y - 2), (cx - 14 * scale, tip_y + 3), (cx - 18 * scale, tip_y + 8 + wing * 3),
               (cx - 12, cy + 3), (cx - 4, cy + 3)]
        pts = [(x + side_dy, y) for x, y in pts]
        c.poly(pts, col)
        # plumas en el borde
        for k in range(4):
            fx = cx - 8 - k * 3 * scale + side_dy
            fy = tip_y + 4 + k * 2 + wing * k
            c.px(fx, fy + 1, od)
    if not perch:
        wing_poly(2, od, 0.8)
    # cola
    c.poly([(cx - 7, cy + 1), (cx - 13, cy + 4 + dive * 6), (cx - 12, cy + 6 + dive * 6), (cx - 6, cy + 4)], od)
    # cuerpo
    dy = dive * 5
    c.ellipse(cx, cy + dy * 0.3, 7, 5, o)
    c.ellipse(cx + 1, cy + 1 + dy * 0.3, 5, 3, ol)
    for k in range(-4, 5, 2):
        c.px(cx + k, cy + 2 + dy * 0.3, od)
    # garras
    if perch:
        c.line(cx - 1, cy + 4, cx - 1, cy + 9, od, 1); c.line(cx + 2, cy + 4, cx + 2, cy + 9, od, 1)
        c.hline(cx - 3, cx + 4, cy + 10, P["skull_d"])
    else:
        c.line(cx - 2, cy + 4, cx - 4 + dive * 6, cy + 8, P["skull_d"], 1)
        c.line(cx + 1, cy + 4, cx - 1 + dive * 6, cy + 8, P["skull_d"], 1)
    # cabeza: rostro humano pálido con cabello ralo
    hx, hy = cx + 7 + dive * 2, cy - 6 + dive * 6
    c.ellipse(hx, hy, 4, 4, od)                          # cabello
    c.ellipse(hx + 1, hy + 1, 3, 3.5, face)              # rostro
    c.px(hx + 2, hy, P["outline"]); c.px(hx + 3, hy, P["eye_glow"])   # ojo hundido con brillo
    c.px(hx + 4, hy + 2, shade(face, 0.8))               # nariz
    if screech:
        c.rect(hx + 2, hy + 3, hx + 3, hy + 4, P["outline"])
    else:
        c.hline(hx + 2, hx + 3, hy + 3, shade(face, 0.7))
    for k in range(5):                                   # mechones colgando
        c.px(hx - 3 + k % 2, hy + 3 + k, od)
    # ala cercana
    if not perch:
        wing_poly(-2, o, 1.0)
        c.line(cx - 2, cy - 2, cx - 7, cy - 2 - wing * 12, ol, 1)
    else:
        c.poly([(cx - 4, cy - 4), (cx + 3, cy - 3), (cx + 2, cy + 4), (cx - 6, cy + 5)], o)
    c.outline()


def build_lechuza():
    sh = Sheet("Lechuza", 48, 48, pivot=(0.5, 0.5))
    wings = [1.0, 0.5, -0.2, -0.8, -0.3, 0.4]
    def mk(params):
        out = []
        for prm in params:
            c = Canvas(48, 48)
            draw_lechuza(c, **prm)
            out.append(c)
        return out
    sh.add("fly", mk([dict(wing=w, bob=[0, 1, 2, 1, 0, -1][i]) for i, w in enumerate(wings)]), 10, True)
    sh.add("alert", mk([dict(wing=0.8, screech=True), dict(wing=1.0, screech=True), dict(wing=0.6, screech=False),
                        dict(wing=1.0, screech=True)]), 8, False)
    sh.add("dive", mk([dict(wing=1.0, dive=0.4), dict(wing=0.9, dive=0.7), dict(wing=0.8, dive=1.0),
                       dict(wing=0.8, dive=1.0, screech=True)]), 10, True)
    sh.add("retreat", mk([dict(wing=w, bob=-i // 2) for i, w in enumerate([-0.8, 0.2, 1.0, -0.6, 0.3, 1.0])]), 12, True)
    sh.add("perch", mk([dict(perch=True), dict(perch=True, screech=True), dict(perch=True), dict(perch=True, bob=1)]), 3, True)
    sh.save(os.path.join(ASSETS, "Sprites", "Enemies", "Lechuza"))


# ------------------------------------------------------------------ El Charro a caballo
def draw_horse(c, ph, rear=0.0, gy=62):
    h, hl, hd = P["horse"], P["horse_l"], P["horse_d"]
    bx, by = 30, 38 - rear * 4
    # patas (galope): fases desfasadas
    phases = [0.0, 0.15, 0.5, 0.65]
    roots = [(bx - 9, by + 3), (bx - 7, by + 3), (bx + 9, by + 2), (bx + 11, by + 2)]
    cols = [hd, h, hd, h]
    for k in (0, 2, 1, 3):
        a = 2 * math.pi * (ph + phases[k])
        rx, ry = roots[k]
        if rear and k >= 2:
            knee = (rx + 4, ry + 4); hoof = (rx + 6, ry + 2 - rear * 6)
        else:
            reach = 6 * math.cos(a)
            lift = max(0, -math.sin(a)) * 5
            knee = (rx + reach * 0.5 + (2 if k >= 2 else -1), ry + 8 - lift * 0.6)
            hoof = (rx + reach, gy - lift)
        c.line(rx, ry, knee[0], knee[1], cols[k], 3)
        c.line(knee[0], knee[1], hoof[0], hoof[1], cols[k], 2)
        c.px(hoof[0], hoof[1], P["metal_l"])
    # cuerpo
    c.ellipse(bx, by, 14, 7, h)
    c.ellipse(bx + 2, by - 2, 10, 3, hl)
    # cola de fuego oscuro
    tw = math.sin(2 * math.pi * ph) * 2
    for k in range(8):
        c.px(bx - 14 - k, by - 3 + k * 0.6 + tw * (k / 8), P["horse_d"])
        c.px(bx - 14 - k, by - 2 + k * 0.6 + tw * (k / 8), P["fire_e"] if k % 3 == 0 else h)
    # cuello y cabeza
    nx, ny = bx + 12, by - 4 - rear * 4
    c.poly([(nx - 3, ny + 4), (nx + 1, ny + 3), (nx + 7, ny - 9), (nx + 3, ny - 11), (nx - 2, ny - 2)], h)
    hx, hy = nx + 6, ny - 10
    c.poly([(hx - 2, hy - 2), (hx + 2, hy - 2), (hx + 9, hy + 3), (hx + 8, hy + 6), (hx + 1, hy + 4)], h)
    c.px(hx + 1, hy - 4, h); c.px(hx + 2, hy - 3, h)            # oreja
    c.px(hx + 2, hy, P["fire_m"]); c.px(hx + 3, hy, P["fire_c"])  # ojo de fuego
    c.px(hx + 8, hy + 4, P["fire_e"])                          # ollar
    for k in range(6):                                         # crin con brasas
        c.px(nx + 1 + k, ny - 9 + k * 0.5 - 2, P["fire_e"] if k % 2 else hd)
    # silla
    c.rect(bx - 4, by - 8, bx + 4, by - 6, P["leather"])
    c.px(bx + 5, by - 9, P["silver"])


def build_charro_horse():
    sh = Sheet("Charro_Caballo", 64, 64)
    frames = []
    for i in range(6):
        ph = i / 6
        c = Canvas(64, 64)
        draw_horse(c, ph)
        bob = round(math.sin(2 * math.pi * ph) * 1)
        draw_human(c, CHARRO, Pose(hip=(29, 29 + bob), shoulder=(31, 17 + bob), ff=(34, 41), bf=(31, 42),
                                   fh=(38, 26 + bob), bh=(35, 27 + bob), lantern=False))
        frames.append(c)
    sh.add("gallop", frames, 12, True)
    rear = []
    for i, r in enumerate([0.0, 0.5, 1.0, 1.0, 0.5, 0.0]):
        c = Canvas(64, 64)
        draw_horse(c, 0.25, rear=r)
        draw_human(c, CHARRO, Pose(hip=(29, 29 - r * 4), shoulder=(30 - r, 17 - r * 5), ff=(34, 41 - r * 3), bf=(31, 42 - r * 3),
                                   fh=(37, 12 - r * 3) if r > 0.4 else (38, 26), bh=(35, 27 - r * 4), lantern=False,
                                   look="up" if r > 0.4 else "fwd"))
        rear.append(c)
    sh.add("rear", rear, 8, False)
    sh.save(os.path.join(ASSETS, "Sprites", "Enemies", "Charro"))


# ------------------------------------------------------------------ Las Sombras (los Olvidados)
def draw_sombra(c, t, reach=0.0, lunge=0.0, fade=0.0, seed=0):
    rnd = random.Random(seed)
    s, sl, sd = P["shadow"], P["shadow_l"], P["shadow_d"]
    cx = 11 + lunge * 3
    top = 6 + lunge * 8
    wob = math.sin(t * 2 * math.pi) * 1.0
    # cuerpo: lágrima invertida que termina en jirones
    for y in range(int(top), 38):
        k = (y - top) / (38 - top)
        half = 3.5 + 2.5 * math.sin(min(1, k * 1.6) * math.pi * 0.9) - k * 3
        off = math.sin(y * 0.4 + t * 6.3) * (1.2 * k) + wob * k
        for x in range(int(cx - half + off), int(cx + half + off) + 1):
            if k > 0.75 and (x + y + int(t * 6)) % 3 == 0:
                continue
            c.px(x, y, sd if x < cx + off - half * 0.3 else s)
    # cabeza
    hy = top + 2
    c.ellipse(cx + 1, hy, 3.5, 3.5, s)
    c.px(cx + 2, hy, P["shadow_eye"]); c.px(cx + 4, hy, shade(P["shadow_eye"], 0.6))
    # brazos largos
    ax, ay = cx + 2, hy + 6
    tx = ax + 4 + reach * 7
    ty = ay + 4 - reach * 2 + lunge * 6
    c.line(ax, ay, tx, ty, sl, 1)
    c.line(ax - 1, ay + 1, tx - 2, ty + 2, s, 1)
    for k in range(3):
        c.px(tx + 1, ty - 1 + k, sl)
    # disipación: huecos y partículas que suben
    if fade > 0:
        for y in range(c.h):
            for x in range(c.w):
                if c.a[y, x, 3] and rnd.random() < fade:
                    c.a[y, x, 3] = 0
                    if rnd.random() < 0.08:
                        c.px(x + rnd.randint(-2, 2), y - int(fade * 10), P["shadow_l"])


def build_sombras():
    sh = Sheet("Sombra", 24, 40, pivot=(0.5, 1 / 40))
    def mk(params):
        out = []
        for i, prm in enumerate(params):
            c = Canvas(24, 40)
            draw_sombra(c, **prm)
            out.append(c)
        return out
    sh.add("drift", mk([dict(t=i / 6) for i in range(6)]), 6, True)
    sh.add("approach", mk([dict(t=i / 6, reach=0.5 + 0.5 * (i % 2)) for i in range(6)]), 8, True)
    sh.add("grab", mk([dict(t=i / 4, reach=1.0, lunge=0.4 + 0.2 * (i % 2)) for i in range(4)]), 10, True)
    sh.add("dissipate", mk([dict(t=i / 6, fade=0.12 + i * 0.15, seed=i) for i in range(6)]), 12, False)
    sh.add("reveal", mk([dict(t=i / 4, fade=max(0, 0.6 - i * 0.2), seed=10 + i) for i in range(4)]), 12, False)
    sh.save(os.path.join(ASSETS, "Sprites", "Enemies", "Sombra"))


def build():
    build_lechuza()
    build_charro_horse()
    build_sombras()


if __name__ == "__main__":
    build()
    print("ok")
