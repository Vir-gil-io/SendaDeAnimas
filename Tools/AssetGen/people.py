# -*- coding: utf-8 -*-
"""Lupe, Rosita, La Llorona, El Charro Negro (a pie) y la forma revelada del Nahual,
todos con el mismo títere humanoide que Juan."""
import math
import os

from px import P, Canvas, Sheet, ASSETS, shade
from human import Style, Pose, draw_human

LUPE = Style(skin=(P["skin_l"], shade(P["skin"], 1.04), P["skin_d"]), top=(P["dress_l"], P["dress"], P["dress_d"]),
             sleeve_full=True, skirt=(P["dress_l"], P["dress"], P["dress_d"]), rebozo=(P["rebozo_l"], P["rebozo"], P["rebozo_d"]),
             hat="none", mustache=False, stubble=False, patch=False, braid=True, sh_w=3.0, hip_w=2.6, torso=10.5)

ROSITA = Style(thigh=5.0, shin=5.5, upper=4.0, fore=3.5, torso=7.0, head_rx=2.8, head_ry=3.0, hip_w=2.0, sh_w=2.4,
               top=(P["rosita_l"], P["rosita"], P["rosita_d"]), sleeve_full=False,
               skirt=(P["rosita_l"], P["rosita"], P["rosita_d"]), hat="none", mustache=False, stubble=False,
               patch=False, braid=True)

LLORONA = Style(skin=(P["ghost_skin"], P["ghost_skin"], P["ghost_skin_d"]), top=(P["ghost_l"], P["ghost"], P["ghost_d"]),
                sleeve_full=True, skirt=(P["ghost_l"], P["ghost"], P["ghost_d"]), hat="none", mustache=False, stubble=False,
                patch=False, long_hair=True, hair_over_face=True, torso=12.0, thigh=9, shin=9, sh_w=3.0, hip_w=2.4,
                outline=P["ghost_dd"])

CHARRO = Style(skin=(P["skull"], P["skull"], P["skull_d"]), top=(P["black_l"], P["black"], P["black_d"]), sleeve_full=True,
               legs=(P["black_l"], P["black"], P["black_d"]), shoes=(P["black_d"], P["black_d"]),
               belt=(P["silver"], P["gold"]), hat="charro", hat_cols=(P["black_l"], P["black"], P["black_d"]),
               mustache=True, stubble=False, patch=False, eye=P["fire_m"], buttons=P["silver_l"], torso=12.0,
               thigh=9, shin=9, sh_w=4.0, outline=P["outline"])

NAHUAL = Style(skin=(P["dog_l"], P["dog"], P["dog_d"]), top=(P["owl_d"], P["dog_l"], P["dog"]), sleeve_full=True,
               legs=(P["dog_l"], P["dog"], P["dog_d"]), shoes=(P["dog_d"], P["dog_d"]), hat="none", mustache=False,
               stubble=False, patch=False, eye=P["eye_red"], sh_w=4.2, hip_w=2.8)


def cells(style, poses, w=32, h=48):
    out = []
    for p in poses:
        c = Canvas(w, h)
        draw_human(c, style, Pose(**p))
        out.append(c)
    return out


def walk_poses(n, hx, hipy, gy, stride, lift, lean=0, torso=11, arm=2, hand_dy=10, extra=None):
    res = []
    for i in range(n):
        ph = 2 * math.pi * i / n
        bob = 1 if abs(math.cos(ph)) > 0.7 else 0
        hy = hipy + bob
        d = dict(hip=(hx, hy), shoulder=(hx + 1 + lean, hy - torso),
                 ff=(round(hx + 1 + stride * math.cos(ph)), round(gy - lift * max(0, -math.sin(ph)))),
                 bf=(round(hx + stride * math.cos(ph + math.pi)), round(gy - lift * max(0, -math.sin(ph + math.pi)))),
                 fh=(hx + 3 + lean + round(-arm * math.cos(ph)), hy - torso + hand_dy),
                 bh=(hx - 1 + lean + round(arm * math.cos(ph)), hy - torso + hand_dy + 1), lantern=False)
        if extra:
            d.update(extra(i))
        res.append(d)
    return res


# ------------------------------------------------------------------ Lupe y Rosita
def build_family():
    lupe = Sheet("Lupe", 32, 48, pivot=(0.5, 1 / 48))
    idle = [dict(hip=(15, 29), shoulder=(16, 18 - b), ff=(17, 45), bf=(14, 45), fh=(18, 27), bh=(17, 28), lantern=False)
            for b in (0, 1, 1, 0)]
    lupe.add("idle", cells(LUPE, idle), 4, True)
    lupe.add("walk", cells(LUPE, walk_poses(8, 15, 29, 45, 2.5, 1, torso=10.5)), 9, True)
    # arrullando (brazos al frente, como cargando a un bebé)
    cradle = [dict(hip=(15, 29), shoulder=(16, 18 - b), ff=(17, 45), bf=(14, 45), fh=(20, 24 + b), bh=(19, 25 + b),
                   lantern=False, look="down") for b in (0, 1, 0, -0)]
    lupe.add("cradle", cells(LUPE, cradle), 3, True)
    lupe.save(os.path.join(ASSETS, "Sprites", "Characters", "Lupe"))

    ros = Sheet("Rosita", 24, 32)
    gy = 30
    ridle = [dict(hip=(11, 20), shoulder=(12, 13 - b), ff=(13, gy), bf=(10, gy), fh=(14, 19), bh=(10, 19), lantern=False)
             for b in (0, 1, 1, 0)]
    ros.add("idle", cells(ROSITA, ridle, 24, 32), 4, True)
    ros.add("walk", cells(ROSITA, walk_poses(8, 11, 20, gy, 2, 1, torso=7, hand_dy=6), 24, 32), 10, True)
    wave = [dict(hip=(11, 20), shoulder=(12, 13), ff=(13, gy), bf=(10, gy), fh=(15, 6 + k), bh=(10, 19), lantern=False)
            for k in (0, 1, 0, 1)]
    ros.add("wave", cells(ROSITA, wave, 24, 32), 6, True)
    ros.save(os.path.join(ASSETS, "Sprites", "Characters", "Rosita"))


# ------------------------------------------------------------------ La Llorona
def build_llorona():
    sh = Sheet("Llorona", 32, 48)
    gy = 46  # flota: el vestido toca casi el suelo y oculta los pies

    def drip(i):
        def f(c):
            for k, x in enumerate((12, 16, 19)):
                y = 30 + ((i * 3 + k * 5) % 14)
                c.px(x, y, P["water_l"])
        return f

    def base(i, hipy=27, lean=0, fh=None, bh=None, look="fwd", hover=0):
        y = hipy + hover
        return dict(hip=(15, y), shoulder=(16 + lean, y - 12), ff=(17, gy + hover), bf=(14, gy + hover),
                    fh=fh or (17 + lean, y + 1), bh=bh or (15 + lean, y + 2), lantern=False, look=look,
                    extra=[drip(i)])

    hov = [0, -1, -1, 0, 0, -1]
    sh.add("patrol", cells(LLORONA, [dict(base(i, hover=hov[i], lean=1), ff=(17 + (i % 3) - 1, gy + hov[i]),
                                            bf=(13 + ((i + 1) % 3) - 1, gy + hov[i])) for i in range(6)]), 6, True)
    sh.add("alert", cells(LLORONA, [base(0), base(1, look="back"), base(2, look="back", hover=-1),
                                    base(3, lean=2, fh=(22, 22), bh=(21, 23))]), 6, False)
    sh.add("chase", cells(LLORONA, [dict(base(i, hipy=27, lean=4, fh=(25, 20 + (i % 2)), bh=(24, 22 - (i % 2)),
                                              hover=hov[i]), ff=(18 + (i % 2), gy - 1), bf=(12, gy)) for i in range(6)]), 12, True)
    sh.add("search", cells(LLORONA, [base(i, look="back" if i in (2, 3) else "fwd", lean=(1 if i < 3 else -1),
                                          fh=(19, 24 + (i % 2)), hover=hov[i]) for i in range(6)]), 5, True)
    sh.add("stunned", cells(LLORONA, [dict(base(i, lean=-2, fh=(19, 14 + (i % 2)), bh=(18, 15)), hip=(14 + (i % 2), 28))
                                      for i in range(4)]), 8, True)
    sh.add("wail", cells(LLORONA, [base(i, look="up", fh=(18, 16), bh=(17, 17), hover=-(i % 2)) for i in range(4)]), 5, True)
    grab = [base(0, lean=3, fh=(25, 22), bh=(24, 23)), base(1, lean=4, fh=(27, 21), bh=(26, 22), hover=-1),
            base(2, lean=4, fh=(27, 22), bh=(26, 23), look="up", hover=-1), base(3, lean=1, fh=(22, 24), bh=(21, 25), look="up"),
            base(4, lean=-1, fh=(19, 25), bh=(18, 26), look="up", hover=-1), base(5, lean=-2, fh=(18, 25), bh=(17, 26), look="up", hover=-2)]
    sh.add("grab", cells(LLORONA, grab), 8, False)
    sh.save(os.path.join(ASSETS, "Sprites", "Enemies", "Llorona"))


# ------------------------------------------------------------------ El Charro Negro (a pie, en la cantina)
def build_charro():
    sh = Sheet("Charro", 32, 48, pivot=(0.5, 1 / 48))

    def copa(x, y):
        def f(c):
            c.px(x, y, P["gold"]); c.px(x + 1, y, P["gold"]); c.px(x - 1, y - 1, P["gold"]); c.px(x + 2, y - 1, P["gold"])
            c.px(x, y - 1, P["fire_c"]); c.px(x + 1, y - 1, P["fire_m"])
            c.px(x, y + 1, P["gold"]); c.px(x, y + 2, P["gold"]); c.hline(x - 1, x + 1, y + 3, P["gold"])
        return f

    def stand(b=0, **kw):
        d = dict(hip=(15, 28), shoulder=(16, 16 - b), ff=(18, 45), bf=(13, 45), fh=(19, 27), bh=(14, 27), lantern=False)
        d.update(kw)
        return d

    sh.add("idle", cells(CHARRO, [stand(b) for b in (0, 0, 1, 1, 1, 0)]), 5, True)
    offer = [stand(), stand(fh=(20, 24)), stand(fh=(23, 22), extra=[copa(24, 19)]),
             stand(fh=(25, 21), extra=[copa(26, 18)]), stand(fh=(25, 21), extra=[copa(26, 18)], b=1),
             stand(fh=(25, 21), extra=[copa(26, 18)])]
    sh.add("offer", cells(CHARRO, offer), 6, False)
    laugh = [stand(b=k, look="up" if k else "fwd", bh=(13, 24)) for k in (0, 1, 0, 1)]
    sh.add("laugh", cells(CHARRO, laugh), 8, True)
    sh.add("walk", cells(CHARRO, walk_poses(8, 15, 28, 45, 3, 1, torso=12, hand_dy=11)), 8, True)
    sh.save(os.path.join(ASSETS, "Sprites", "Enemies", "Charro"))


# ------------------------------------------------------------------ Nahual: forma revelada
def build_nahual():
    sh = Sheet("Nahual_Brujo", 32, 48, pivot=(0.5, 1 / 48))

    def coyote_head(dx=0, dy=0, open_=False):
        def f(c):
            x, y = 21 + dx, 17 + dy
            d, dl = P["dog"], P["dog_l"]
            c.ellipse(x, y, 3, 3, d)
            c.rect(x + 2, y, x + 6, y + 1, d)          # hocico
            if open_:
                c.hline(x + 2, x + 6, y + 3, d); c.px(x + 4, y + 2, P["red_d"]); c.px(x + 3, y + 1, P["white"])
            c.line(x - 1, y - 2, x - 2, y - 6, d, 1); c.line(x + 1, y - 2, x + 1, y - 6, d, 1)
            c.px(x + 2, y - 1, P["eye_red"])
            c.px(x - 1, y - 1, dl)
        return f

    def claws(x, y):
        def f(c):
            for k in range(3):
                c.px(x + k, y + 1, P["skull"])
        return f

    def hunch(i, run=False):
        ph = 2 * math.pi * i / 6
        stride = 5 if run else 0
        return dict(hip=(13, 31), shoulder=(18, 21 + (i % 2 if not run else 0)),
                    ff=(round(15 + stride * math.cos(ph)), 45 - (2 if run and math.sin(ph) < 0 else 0)),
                    bf=(round(11 + stride * math.cos(ph + math.pi)), 45 - (2 if run and math.sin(ph + math.pi) < 0 else 0)),
                    fh=(23 + (2 if run else 0), 32 - (i % 2)), bh=(20, 33), lantern=False, look="down",
                    head_d=(40, 0),  # cabeza humana fuera del cuadro; se dibuja la de coyote
                    extra=[coyote_head(1 if run else 0, 0, open_=run and i % 2 == 0), claws(23 + (2 if run else 0), 32 - (i % 2))])

    sh.add("idle", cells(NAHUAL, [hunch(i) for i in range(4)]), 5, True)
    sh.add("chase", cells(NAHUAL, [hunch(i, run=True) for i in range(6)]), 12, True)
    sh.save(os.path.join(ASSETS, "Sprites", "Enemies", "Nahual"))


def build():
    build_family()
    build_llorona()
    build_charro()
    build_nahual()


if __name__ == "__main__":
    build()
    print("ok")
