# -*- coding: utf-8 -*-
"""Hachi (pastor alemán negro con paliacate rojo) y el Nahual en forma de perro.
Celdas de 32x24, mirando a la derecha, patas en y=22."""
import math
import os

from px import P, Canvas, Sheet, ASSETS, shade

W, H = 32, 24
GY = 22


def draw_dog(c, t, *, body_y=0.0, head="up", mouth=0, tail=0.0, legs=None, ears=1,
             paliacate=True, eye=None, stretch=0.0, sit=0.0, hackles=False, nose_down=0.0):
    """t: no usado directamente; parámetros explícitos por cuadro.
    legs: lista de 4 desplazamientos (dx, lift) para [trasera lejana, delantera lejana, trasera cercana, delantera cercana]."""
    d, dl, dd = P["dog"], P["dog_l"], P["dog_d"]
    tan, tanl = P["dog_tan"], P["dog_tan_l"]
    legs = legs or [(0, 0)] * 4
    by = 12 + body_y
    # cuerpo: cadera (x≈9) y pecho (x≈20)
    hipx, chx = 9 - stretch, 20 + stretch
    hipy = by + sit * 4
    chy = by - sit * 2
    # --- patas lejanas (más oscuras)
    def leg(x0, y0, dx, lift, col, back):
        knee = (x0 + (-1 if back else 1) + dx * 0.5, (y0 + GY) / 2 + 1 - lift * 0.5)
        paw = (x0 + dx, GY - lift)
        c.line(x0, y0, knee[0], knee[1], col, 2)
        c.line(knee[0], knee[1], paw[0], paw[1], col, 1 if back else 2)
        c.px(paw[0] + 1, paw[1], col)
    if sit > 0.5:
        # sentado: patas traseras recogidas bajo la cadera
        c.ellipse(hipx + 1, GY - 2, 3, 2, dd)
        leg(chx - 1, chy + 2, 0, 0, dd, False)
    else:
        leg(hipx + 1, hipy + 2, legs[0][0], legs[0][1], dd, True)
        leg(chx - 1, chy + 2, legs[1][0], legs[1][1], dd, False)
    # --- cola tupida
    tx, ty = hipx - 2, hipy - 1
    tail_pts = [(tx, ty), (tx - 3, ty + 1 + tail), (tx - 5, ty + 3 + tail * 1.5), (tx - 6, ty + 6 + tail)]
    if sit > 0.5:
        tail_pts = [(tx, ty + 3), (tx - 3, GY - 1), (tx - 6, GY), (tx - 7, GY)]
    for i in range(len(tail_pts) - 1):
        c.line(*tail_pts[i], *tail_pts[i + 1], d, 2)
    c.px(tail_pts[-1][0], tail_pts[-1][1], dl)
    # --- torso
    c.poly([(hipx - 2, hipy - 2), (hipx + 2, hipy - 3), (chx, chy - 3), (chx + 3, chy), (chx + 2, chy + 4),
            (chx - 3, chy + 4), (hipx + 4, hipy + 3), (hipx - 1, hipy + 3)], d)
    c.line(hipx, hipy - 2, chx, chy - 3, dl, 1)   # lomo con brillo
    if hackles:
        for x in range(int(hipx + 3), int(chx), 2):
            c.px(x, hipy - 3 - (x % 3 == 0), dl)
    c.px(chx + 2, chy + 1, dl); c.px(chx + 1, chy + 3, tan)   # pecho con un toque canela
    # --- patas cercanas
    if sit > 0.5:
        c.ellipse(hipx + 2, GY - 2, 3, 2, d)
        c.hline(int(hipx + 2), int(hipx + 5), GY, d)
        leg(chx + 1, chy + 2, 1, 0, d, False)
    else:
        leg(hipx + 2, hipy + 2, legs[2][0], legs[2][1], d, True)
        leg(chx + 1, chy + 2, legs[3][0], legs[3][1], d, False)
    # --- cuello y cabeza
    nd = nose_down
    hx = chx + 3 + round(nd * 2)
    hy = chy - 5 + nd * 10 + (2 if head == "low" else 0) - (1 if head == "high" else 0)
    c.poly([(chx - 1, chy - 2), (chx + 2, chy - 3), (hx + 1, hy + 1), (hx - 1, hy + 3), (chx, chy + 1)], d)
    c.ellipse(hx + 1, hy, 2.5, 2.2, d)
    # hocico largo
    sx = hx + 3
    c.rect(sx, hy, sx + 3, hy + 1 + (1 if mouth == 0 else 0), d)
    c.px(sx + 3, hy, dd)                     # nariz
    c.px(sx + 1, hy + 2, tan) if mouth == 0 else None
    if mouth:
        c.hline(sx, sx + 3, hy + 3, d)      # mandíbula abierta
        c.px(sx + 1, hy + 2, P["red_d"])
        c.px(sx + 2, hy + 2, P["red_d"])
        if mouth == 2:
            c.px(sx + 1, hy + 1, P["white"])  # colmillos (gruñido)
            c.px(sx + 3, hy + 1, P["white"])
    # orejas erguidas
    if ears:
        c.line(hx, hy - 2, hx - 1, hy - 5, d, 1)
        c.line(hx + 1, hy - 2, hx + 1, hy - 5, d, 1)
        c.px(hx, hy - 4, dl)
    else:
        c.line(hx, hy - 2, hx - 2, hy - 3, d, 1)
    # ojo
    c.px(hx + 2, hy - 1, eye or P["eye_glow"])
    c.outline()
    # paliacate rojo con nudo (después del contorno para que lea limpio)
    if paliacate:
        r, rl, rd = P["red"], P["red_l"], P["red_d"]
        c.line(chx, chy - 2, chx + 2, chy, r, 2)
        c.px(chx + 1, chy - 2, rl)
        c.px(chx + 2, chy + 1, rd); c.px(chx + 2, chy + 2, r); c.px(chx + 3, chy + 2, rd)  # pico


def gait(n, stride, lift, bob, stretch_amp=0.0):
    out = []
    for i in range(n):
        ph = 2 * math.pi * i / n
        legs = []
        for k, off in enumerate((0.5, 0.0, 0.0, 0.5)):
            a = ph + off * 2 * math.pi + (0.25 if k >= 2 else 0) * 2 * math.pi * (stretch_amp > 0)
            legs.append((round(stride * math.cos(a)), round(lift * max(0, -math.sin(a)))))
        out.append(dict(legs=legs, body_y=bob if abs(math.cos(ph)) > 0.7 else 0,
                        stretch=round(stretch_amp * math.cos(ph)), tail=round(math.sin(ph))))
    return out


def build_dog(name, paliacate, eye, folder):
    sh = Sheet(name, W, H)

    def mk(params_list, **common):
        frames = []
        for prm in params_list:
            c = Canvas(W, H)
            kw = dict(common)
            kw.update(prm)
            draw_dog(c, 0, paliacate=paliacate, eye=eye, **kw)
            frames.append(c)
        return frames

    sh.add("idle", mk([dict(tail=0), dict(tail=1, body_y=0), dict(tail=0, ears=1), dict(tail=-1)]), 5, True)
    sh.add("walk", mk(gait(6, 2, 1, 0)), 9, True)
    sh.add("run", mk(gait(6, 4, 2, 1, stretch_amp=1.5)), 14, True)
    sh.add("growl", mk([dict(head="low", mouth=2, hackles=True, tail=2, body_y=1),
                        dict(head="low", mouth=2, hackles=True, tail=2, body_y=1, legs=[(0, 0), (1, 0), (0, 0), (1, 0)]),
                        dict(head="low", mouth=0, hackles=True, tail=2, body_y=1),
                        dict(head="low", mouth=2, hackles=True, tail=2, body_y=1)]), 8, True)
    sh.add("bark", mk([dict(head="high", mouth=0), dict(head="high", mouth=1, body_y=-1),
                       dict(head="high", mouth=1, body_y=-1, legs=[(0, 0), (0, 1), (0, 0), (0, 1)]),
                       dict(head="up", mouth=0)]), 10, False)
    sh.add("sniff", mk([dict(nose_down=k, legs=l, tail=t) for k, l, t in [
        (0.6, [(0, 0)] * 4, 0), (0.8, [(1, 0), (0, 0), (0, 1), (1, 0)], 1), (0.8, [(0, 0), (1, 0), (1, 0), (0, 1)], 0),
        (0.7, [(0, 0)] * 4, -1), (0.8, [(1, 0), (0, 0), (0, 1), (1, 0)], 0), (0.8, [(0, 0), (1, 0), (1, 0), (0, 1)], 1)]]), 8, True)
    sh.add("sit", mk([dict(sit=0.0), dict(sit=0.4), dict(sit=0.8), dict(sit=1.0)]), 10, False)
    sh.add("sit_idle", mk([dict(sit=1.0), dict(sit=1.0, ears=1, tail=1)]), 2, True)
    return sh.save(folder)


def build():
    build_dog("Hachi", True, None, os.path.join(ASSETS, "Sprites", "Characters", "Hachi"))
    build_dog("Nahual_Perro", False, P["eye_red"], os.path.join(ASSETS, "Sprites", "Enemies", "Nahual"))


if __name__ == "__main__":
    build()
    print("ok")
