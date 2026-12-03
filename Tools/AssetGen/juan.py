# -*- coding: utf-8 -*-
"""Juan: protagonista. Celdas de 32x48, pies a 3 px del borde inferior (y=45)."""
import math
import os

from px import P, Canvas, Sheet, ASSETS, shade
from human import Style, Pose, draw_human, draw_lantern, draw_hat_palma

W, H = 32, 48
GY = 45          # línea base (pies)
HX = 15          # x de la cadera en reposo
HIPY = 29

JUAN = Style()


def frame(pose, style=JUAN):
    c = Canvas(W, H)
    info = draw_human(c, style, pose)
    c.meta = info
    return c


def stand(by=0, sh=0, **kw):
    hip = (HX, HIPY + by)
    return dict(hip=hip, shoulder=(HX + 1, HIPY - 11 + by + sh), ff=(HX + 2, GY), bf=(HX - 2, GY), **kw)


def dust(x, y, n=2):
    def f(c):
        for i in range(n):
            c.px(x - i * 2, y - (i % 2), (120, 112, 104, 200))
            c.px(x - i * 2 - 1, y, (90, 84, 80, 160))
    return f


def shadow_hands(xs, y):
    def f(c):
        for x in xs:
            for k in range(4):
                c.px(x + (k % 2), y - k, P["shadow"])
            c.px(x - 1, y - 3, P["shadow_d"]); c.px(x + 2, y - 3, P["shadow_d"])
    return f


def build():
    sh = Sheet("Juan", W, H, pivot=(0.5, 1 / 48))
    frames_meta = {}

    def add(name, poses, fps, loop, **extra):
        fr = [frame(Pose(**p)) for p in poses]
        lx = [round(f.meta["lantern"][0], 1) if p.get("lantern", True) else -999 for f, p in zip(fr, poses)]
        ly = [round(f.meta["lantern"][1], 1) if p.get("lantern", True) else -999 for f, p in zip(fr, poses)]
        sh.add(name, fr, fps, loop, lanternX=lx, lanternY=ly, **extra)

    # ---------------- reposo (respiración + temblor de la mano en 4 y 5)
    def idle_set(look="fwd", fh_base=(HX + 4, 30)):
        out = []
        for i in range(6):
            chest = [0, -1, -1, 0, 0, 0][i]
            trem = [0, 0, 0, 1, -1, 0][i]
            fh = (fh_base[0] + trem, fh_base[1] + (1 if chest == 0 else 0) - (1 if look == "up" else 0) * 0)
            out.append(stand(sh=chest, fh=fh, bh=(HX - 2, 30 + (0 if chest else 1)), look=look,
                             flame=[0, 1, 2, 3, 2, 1][i], lantern_d=(trem, 0)))
        return out

    add("idle", idle_set(), 6, True)
    add("idle_up", idle_set("up", (HX + 6, 21)), 6, True)
    add("idle_down", idle_set("down", (HX + 5, 34)), 6, True)

    # ---------------- caminar (8)
    def gait(n, stride, lift, lean, bob, arm, hand_y, flame_back=False, crouch=0.0, fh=None, back_hand=None):
        out = []
        for i in range(n):
            ph = 2 * math.pi * i / n
            hipy = HIPY + crouch + (bob if abs(math.cos(ph)) > 0.7 else 0)
            fx = HX + 1 + stride * math.cos(ph)
            fy = GY - lift * max(0.0, -math.sin(ph))
            bx = HX - 0 + stride * math.cos(ph + math.pi)
            by_ = GY - lift * max(0.0, -math.sin(ph + math.pi))
            swing = arm * math.cos(ph)
            hand_f = fh or (HX + 4 + lean + round(-swing * 0.3), hand_y)
            hand_b = back_hand(i) if back_hand else (HX - 1 + lean + round(swing), hand_y + 1)
            p = dict(hip=(HX, hipy), shoulder=(HX + 1 + lean, hipy - 11 + (crouch * 0.4)),
                     ff=(round(fx), round(fy)), bf=(round(bx), round(by_)),
                     fh=hand_f, bh=hand_b, lantern_d=(round(swing * -0.5), 0),
                     flame=9 if flame_back else i % 4)
            out.append(p)
        return out

    add("walk", gait(8, 3.5, 2, 0, 1, 2, 30), 10, True)
    run = gait(8, 5.5, 4, 2, 1, 4, 28, flame_back=True)
    for i, p in enumerate(run):
        if i in (0, 4):
            p["under"] = [dust(int(p["bf"][0]) - 2, GY)]
    add("run", run, 14, True)

    # ---------------- agacharse (4) y caminar agachado (6)
    def crouch_pose(k, breath=0):
        hy = HIPY + 7 * k
        return dict(hip=(HX - k, hy), shoulder=(HX + 1 + 2 * k, hy - 11 + 3 * k + breath),
                    ff=(HX + 3 + k * 2, GY), bf=(HX - 3, GY),
                    fh=(HX + 5 + 2 * k, min(GY - 9, 30 + 7 * k)), bh=(HX + 1, 31 + 6 * k),
                    look="fwd" if k < 0.5 else "fwd")
    add("crouch", [crouch_pose(0), crouch_pose(0.45), crouch_pose(0.9), crouch_pose(0.9, 1)], 12, False)
    add("crouch_idle", [crouch_pose(0.9), crouch_pose(0.9, 1)], 3, True)
    cw = []
    for i in range(6):
        ph = 2 * math.pi * i / 6
        k = 0.9
        hy = HIPY + 7 * k
        cw.append(dict(hip=(HX - 1, hy), shoulder=(HX + 2, hy - 8),
                       ff=(round(HX + 3 + 2.5 * math.cos(ph)), GY - (1 if math.sin(ph) < -0.3 else 0)),
                       bf=(round(HX - 2 + 2.5 * math.cos(ph + math.pi)), GY - (1 if math.sin(ph + math.pi) < -0.3 else 0)),
                       fh=(HX + 6, GY - 9), bh=(HX + 4 + round(math.cos(ph)), GY - 2), flame=i % 4))
    add("crouch_walk", cw, 8, True)

    # ---------------- salto (6): anticipación, despegue, ascenso, cima, caída, aterrizaje
    jump = [
        crouch_pose(0.5),
        dict(hip=(HX, HIPY - 1), shoulder=(HX + 1, HIPY - 12), ff=(HX + 1, GY), bf=(HX - 1, GY),
             fh=(HX + 4, 27), bh=(HX - 3, 26)),
        dict(hip=(HX, HIPY - 1), shoulder=(HX + 1, HIPY - 12), ff=(HX + 4, GY - 4), bf=(HX - 1, GY - 3),
             fh=(HX + 5, 26), bh=(HX - 2, 24)),
        dict(hip=(HX, HIPY - 1), shoulder=(HX + 1, HIPY - 12), ff=(HX + 4, GY - 5), bf=(HX - 2, GY - 4),
             fh=(HX + 5, 22), bh=(HX - 3, 20), hat_dy=-1),
        dict(hip=(HX, HIPY - 1), shoulder=(HX + 1, HIPY - 12), ff=(HX + 2, GY - 1), bf=(HX - 2, GY),
             fh=(HX + 5, 25), bh=(HX - 3, 24)),
        dict(crouch_pose(0.6), under=[dust(HX + 6, GY, 2), dust(HX - 3, GY, 2)]),
    ]
    add("jump", jump, 12, False, note="cuadros 0-2 despegue/ascenso, 3 cima, 4 caída, 5 aterrizaje")
    add("jump_rise", [jump[1], jump[2]], 10, False)
    add("jump_apex", [jump[3]], 1, True)
    add("jump_fall", [jump[4]], 1, True)
    add("land", [jump[5], crouch_pose(0.2)], 14, False)

    # ---------------- esconderse (5) y escondido (2)
    def curled(breath=0):
        return dict(hip=(HX - 1, 41), shoulder=(HX + 2, 32 + breath), ff=(HX + 5, GY), bf=(HX + 3, GY),
                    fh=(HX + 6, 37), bh=(HX + 5, 38), lantern=False, look="down")
    hide = [
        dict(stand(look="back")),
        dict(hip=(HX, HIPY + 1), shoulder=(HX - 1, HIPY - 10), ff=(HX + 2, GY), bf=(HX - 2, GY),
             fh=(HX + 2, 31), bh=(HX - 3, 30), look="back"),
        dict(crouch_pose(0.7), look="down"),
        curled(),
        curled(1),
    ]
    add("hide", hide, 10, False)
    add("hidden", [curled(), curled(), curled(1), curled(1)], 3, True)
    add("unhide", list(reversed(hide[:3])) + [stand()], 10, False)

    # ---------------- herido: reposo (4) y cojear (8)
    hurt = []
    for i in range(4):
        b = [0, 1, 0, 1][i]
        hurt.append(dict(hip=(HX - 1, HIPY + 1), shoulder=(HX + 2, HIPY - 9 + b), ff=(HX + 3, GY), bf=(HX - 2, GY),
                         front_toe=True, hand_on_side=True, fh=(HX + 4, 32), hat="tilt", flame=i))
    add("hurt_idle", hurt, 5, True)
    limp = []
    for i in range(8):
        ph = i / 8
        # pierna sana (trasera) da el paso rápido; la delantera se arrastra
        good_x = HX - 3 + 6 * min(1, ph * 2) if ph < 0.5 else HX + 3 - 6 * (ph - 0.5) * 2
        good_lift = 2 if 0.1 < ph < 0.4 else 0
        hurt_x = HX + 3 - 4 * ph
        dip = 1 if ph >= 0.5 else 0
        limp.append(dict(hip=(HX - 1, HIPY + 1 + dip), shoulder=(HX + 2, HIPY - 9 + dip * 2),
                         ff=(round(hurt_x), GY), bf=(round(good_x), GY - good_lift), front_toe=False,
                         hand_on_side=True, fh=(HX + 4, 33), hat="tilt", flame=i % 4))
    add("limp", limp, 8, True)

    # ---------------- beber (7)
    drink = [
        dict(stand(bh=(HX + 1, 29), bottle="hand")),
        dict(stand(bh=(HX + 4, 24), bottle="hand", look="down")),
        dict(stand(bh=(HX + 5, 25), bottle="hand", look="down", lantern_d=(1, 0)), fh=(HX + 5, 30)),
        dict(stand(bh=(HX + 4, 20), bottle="hand")),
        dict(stand(sh=0, look="up", bh=(HX + 4, 15), bottle="hand", hat="tilt")),
        dict(stand(bh=(HX + 5, 18), bottle=None)),
        dict(hip=(HX + 1, HIPY + 1), shoulder=(HX + 3, HIPY - 9), ff=(HX + 3, GY), bf=(HX - 2, GY),
             fh=(HX + 6, 32), bh=(HX, 31), hat="tilt", look="down"),
    ]
    add("drink", drink, 7, False)

    # ---------------- interactuar / recoger (5)
    def item(x, y, glow=True):
        def f(c):
            c.px(x, y, P["paper"])
            if glow:
                c.px(x + 1, y, P["flame_c"])
        return f
    pick = [
        dict(hip=(HX, HIPY + 1), shoulder=(HX + 3, HIPY - 9), ff=(HX + 3, GY), bf=(HX - 2, GY), fh=(HX + 4, 31), bh=(HX + 4, 33)),
        dict(crouch_pose(0.6), bh=(HX + 8, GY - 1)),
        dict(crouch_pose(0.6), bh=(HX + 8, GY - 1), extra=[item(HX + 9, GY - 1)]),
        dict(stand(bh=(HX + 4, 24), look="down"), extra=[item(HX + 5, 23)]),
        dict(stand()),
    ]
    add("pickup", pick, 9, False)

    # ---------------- arrastrado a la oscuridad (8)
    def prone(dx=0, sink=0, hat_on_ground=True, lantern_ground=None, lit=True, hands=True):
        def puddle(c):
            if sink:
                for y in range(GY - sink, GY + 2):
                    for x in range(0, 24 + dx):
                        if (x * 7 + y * 3) % 5 or y > GY - sink + 1:
                            c.px(x, y, P["shadow_d"])
        p = dict(hip=(10 + dx, 41), shoulder=(21 + dx, 41), ff=(1 + dx, GY), bf=(2 + dx, GY - 1),
                 fh=(28 + dx, GY), bh=(26 + dx, GY - 1), lantern=False, hat="off", look="down")
        extra = []
        if hat_on_ground:
            extra.append(lambda c: draw_hat_palma(c, 25, GY + 2))
        if lantern_ground:
            extra.append(lambda c: draw_lantern(c, lantern_ground, GY, lit=lit, tipped=True))
        if hands:
            extra.append(shadow_hands([1 + dx, 4 + dx], GY))
        p["extra"] = extra
        p["post"] = [puddle]
        return p
    drag = [
        dict(stand(fh=(HX + 6, 28), bh=(HX - 4, 28), look="back")),
        dict(stand(fh=(HX + 6, 28), bh=(HX - 4, 28), extra=[shadow_hands([HX - 3, HX + 1], GY)])),
        dict(hip=(HX, 38), shoulder=(HX + 2, 27), ff=(HX + 5, GY), bf=(HX - 4, GY), fh=(HX + 6, 34), bh=(HX + 4, 35),
             extra=[shadow_hands([HX - 5, HX - 2], GY)]),
        dict(prone(0, 0, hat_on_ground=False), hat="off"),
        prone(-3, 0, hat_on_ground=True, lantern_ground=None),
        prone(-5, 2, lantern_ground=26),
        prone(-8, 5, lantern_ground=26, lit=False),
    ]
    # cuadro final: solo el sombrero y el farol apagado en el suelo
    def final_frame(c):
        draw_hat_palma(c, 25, GY + 2)
        draw_lantern(c, 26, GY, lit=False, tipped=True)
        for x in range(2, 14):
            if x % 3:
                c.px(x, GY + 1, P["shadow_d"])
        c.outline()
    fr = [frame(Pose(**p)) for p in drag]
    last = Canvas(W, H)
    final_frame(last)
    fr.append(last)
    sh.add("dragged", fr, 8, False, lanternX=[round(f.meta["lantern"][0], 1) if i < 3 else -999 for i, f in enumerate(fr[:7])] + [-999],
           lanternY=[round(f.meta["lantern"][1], 1) if i < 3 else -999 for i, f in enumerate(fr[:7])] + [-999])

    # ---------------- atrapado por La Llorona y hundido en el río (8)
    def ghost_hands(x, y):
        def f(c):
            for dx in (0, 3):
                c.px(x + dx, y, P["ghost_l"]); c.px(x + dx + 1, y, P["ghost"]); c.px(x + dx, y + 1, P["ghost"])
                c.px(x + dx - 1, y - 1, P["ghost_skin"])
        return f

    def water_band(level, f):
        def g(c):
            top = GY + 2 - level
            for y in range(max(0, top), H):
                for x in range(W):
                    col = P["water"] if y > top + 1 else P["water_l"]
                    if y == top and (x + f * 3) % 7 == 0:
                        col = P["foam"]
                    c.px(x, y, col[:3] + (235,))
        return g

    caught = [
        dict(stand(look="back", fh=(HX + 6, 27), bh=(HX - 3, 27)), extra=[ghost_hands(HX - 3, 19)]),
        dict(hip=(HX - 1, HIPY - 1), shoulder=(HX - 1, HIPY - 12), ff=(HX + 3, GY - 1), bf=(HX - 1, GY), front_toe=True,
             fh=(HX + 7, 24), bh=(HX + 5, 22), look="up", hat="tilt", extra=[ghost_hands(HX - 4, 18)]),
        dict(hip=(HX - 3, HIPY - 1), shoulder=(HX - 4, HIPY - 12), ff=(HX + 1, GY - 2), bf=(HX - 4, GY - 1), front_toe=True,
             fh=(HX + 5, 22), bh=(HX + 4, 20), look="up", hat="off", extra=[ghost_hands(HX - 7, 18)],
             post=[lambda c: draw_hat_palma(c, HX + 9, GY + 1)]),
        dict(hip=(HX - 3, 38), shoulder=(HX - 2, 27), ff=(HX + 2, GY), bf=(HX - 6, GY), fh=(HX + 4, 31), bh=(HX + 3, 30),
             hat="off", look="up", lit=False, post=[water_band(6, 0), lambda c: draw_hat_palma(c, HX + 9, GY - 3)]),
        dict(hip=(HX - 4, 40), shoulder=(HX - 3, 30), ff=(HX + 1, GY), bf=(HX - 7, GY), fh=(HX + 6, 22), bh=(HX + 2, 32),
             hat="off", look="up", lantern=False, post=[water_band(12, 1), lambda c: draw_hat_palma(c, HX + 8, GY - 9)]),
        dict(hip=(HX - 4, 42), shoulder=(HX - 3, 33), ff=(HX + 1, GY), bf=(HX - 7, GY), fh=(HX + 5, 20), bh=(HX + 2, 34),
             hat="off", look="up", lantern=False, post=[water_band(17, 2), lambda c: draw_hat_palma(c, HX + 7, GY - 14)]),
        dict(hip=(HX - 4, 44), shoulder=(HX - 3, 36), ff=(HX + 1, GY), bf=(HX - 7, GY), fh=(HX + 4, 23), bh=(HX + 2, 36),
             hat="off", look="up", lantern=False, post=[water_band(22, 3), lambda c: draw_hat_palma(c, HX + 6, GY - 19)]),
    ]
    frc = [frame(Pose(**p)) for p in caught]
    end = Canvas(W, H)
    water_band(22, 0)(end)
    draw_hat_palma(end, HX + 5, GY - 19)
    for x in (HX - 6, HX - 2, HX + 9):
        end.px(x, GY - 21, P["foam"])
    frc.append(end)
    sh.add("caught", frc, 8, False, lanternX=[round(f.meta["lantern"][0], 1) if i < 3 else -999 for i, f in enumerate(frc[:7])] + [-999],
           lanternY=[round(f.meta["lantern"][1], 1) if i < 3 else -999 for i, f in enumerate(frc[:7])] + [-999])

    # ---------------- atrapado por La Llorona en tierra firme: se desvanece en neblina (8)
    import random as _r

    def dissolve(k, seed):
        def f(c):
            rnd = _r.Random(seed)
            for y in range(c.h):
                for x in range(c.w):
                    if c.a[y, x, 3] and y < GY - 1 and rnd.random() < k:
                        c.a[y, x, 3] = 0
                        if rnd.random() < 0.12:
                            c.px(x + rnd.randint(-1, 1), y - int(k * 8) - rnd.randint(0, 3), P["ghost"][:3] + (150,))
        return f

    def ground_props(lit=True, hat=True):
        def f(c):
            if hat:
                draw_hat_palma(c, HX + 9, GY + 2)
            draw_lantern(c, HX + 11, GY, lit=lit, tipped=True)
        return f

    land = [
        dict(stand(look="back", fh=(HX + 6, 27), bh=(HX - 3, 27)), extra=[ghost_hands(HX - 3, 19)]),
        dict(hip=(HX - 1, HIPY - 1), shoulder=(HX - 1, HIPY - 12), ff=(HX + 3, GY - 1), bf=(HX - 1, GY), front_toe=True,
             fh=(HX + 7, 24), bh=(HX + 5, 22), look="up", hat="tilt", extra=[ghost_hands(HX - 4, 18)]),
        dict(hip=(HX - 3, HIPY), shoulder=(HX - 4, HIPY - 11), ff=(HX + 1, GY), bf=(HX - 4, GY), front_toe=True,
             fh=(HX + 4, 24), bh=(HX + 3, 23), look="up", hat="off", lantern=False, extra=[ghost_hands(HX - 7, 19)],
             post=[ground_props(True)]),
        dict(hip=(HX - 1, 38), shoulder=(HX, 28), ff=(HX + 4, GY), bf=(HX - 5, GY), fh=(HX + 3, 31), bh=(HX + 1, 32),
             hat="off", look="down", lantern=False, post=[ground_props(True)]),
        dict(hip=(HX - 6, 41), shoulder=(HX + 4, 41), ff=(HX - 14, GY), bf=(HX - 13, GY - 1), fh=(HX + 9, GY), bh=(HX + 7, GY - 1),
             hat="off", look="down", lantern=False, post=[ground_props(True)]),
        dict(hip=(HX - 6, 41), shoulder=(HX + 4, 41), ff=(HX - 14, GY), bf=(HX - 13, GY - 1), fh=(HX + 9, GY), bh=(HX + 7, GY - 1),
             hat="off", look="down", lantern=False, post=[dissolve(0.35, 1), ground_props(True)]),
        dict(hip=(HX - 6, 41), shoulder=(HX + 4, 41), ff=(HX - 14, GY), bf=(HX - 13, GY - 1), fh=(HX + 9, GY), bh=(HX + 7, GY - 1),
             hat="off", look="down", lantern=False, post=[dissolve(0.7, 2), ground_props(False)]),
    ]
    frl = [frame(Pose(**p)) for p in land]
    resto = Canvas(W, H)
    ground_props(False)(resto)
    for x, y in ((HX - 8, GY - 4), (HX - 4, GY - 7), (HX, GY - 5), (HX - 10, GY - 9)):
        resto.px(x, y, P["ghost"][:3] + (120,))
    resto.outline()
    frl.append(resto)
    sh.add("caught_land", frl, 8, False, lanternX=[round(f.meta["lantern"][0], 1) if i < 2 else -999 for i, f in enumerate(frl[:7])] + [-999],
           lanternY=[round(f.meta["lantern"][1], 1) if i < 2 else -999 for i, f in enumerate(frl[:7])] + [-999])

    # ---------------- reaparecer en el altar: de rodillas a de pie (5)
    revive = [
        dict(hip=(HX, 39), shoulder=(HX + 3, 30), ff=(HX + 5, GY), bf=(HX - 4, GY), fh=(HX + 6, 36), bh=(HX + 4, 37), look="down", lit=False),
        dict(hip=(HX, 38), shoulder=(HX + 3, 28), ff=(HX + 5, GY), bf=(HX - 4, GY), fh=(HX + 6, 35), bh=(HX + 4, 36), look="down", lit=False),
        dict(crouch_pose(0.7), lit=True, flame=1),
        dict(crouch_pose(0.35), lit=True, flame=2),
        dict(stand(), flame=0),
    ]
    frv = [frame(Pose(**p)) for p in revive]
    sh.add("revive", frv, 6, False, lanternX=[round(f.meta["lantern"][0], 1) for f in frv],
           lanternY=[round(f.meta["lantern"][1], 1) for f in frv])

    # ---------------- variantes: farol apagado (misma rejilla y nombres)
    def lantern_off(c):
        o = c.copy()
        o.recolor({P["flame_c"]: P["glass_off"], P["flame_m"]: P["glass_off"], P["flame_e"]: P["glass_off"],
                   (150, 96, 52, 255): P["glass_off"]})
        return o
    folder = os.path.join(ASSETS, "Sprites", "Characters", "Juan")
    return sh.save(folder, variants={"FarolApagado": lantern_off})


if __name__ == "__main__":
    m = build()
    print("Juan:", len(m["animations"]), "animaciones")
