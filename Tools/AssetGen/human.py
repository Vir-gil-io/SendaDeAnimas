# -*- coding: utf-8 -*-
"""Títere humanoide de perfil (mirando a la derecha) para pixel art.

Una Pose describe posiciones absolutas de cadera, hombro, pies y manos; el títere
resuelve rodillas y codos con IK y dibuja cada parte con la paleta del estilo.
"""
import math
from dataclasses import dataclass, field

from px import P, Canvas, ik2, shade


@dataclass
class Style:
    # proporciones (en píxeles)
    thigh: float = 8.0
    shin: float = 8.5
    upper: float = 6.0
    fore: float = 5.5
    torso: float = 11.0
    head_rx: float = 3.0
    head_ry: float = 3.5
    hip_w: float = 2.6     # semiancho de cadera
    sh_w: float = 3.6      # semiancho de hombros
    # colores
    skin: tuple = (P["skin_l"], P["skin"], P["skin_d"])
    top: tuple = (P["shirt_l"], P["shirt"], P["shirt_d"])
    sleeve_full: bool = False          # manga larga hasta la muñeca
    legs: tuple = (P["jean_l"], P["jean"], P["jean_d"])
    shoes: tuple = (P["leather"], P["leather_d"])
    belt: tuple = (P["leather"], P["metal_l"])
    hair: tuple = (P["hair_l"], P["hair"])
    hat: str = "palma"                 # palma | charro | none
    hat_cols: tuple = (P["hat_l"], P["hat"], P["hat_d"])
    mustache: bool = True
    stubble: bool = True
    patch: bool = True                 # remiendo en el hombro
    skirt: tuple = None                # (l, m, d) si viste falda
    rebozo: tuple = None               # chal sobre hombros
    braid: bool = False
    long_hair: bool = False            # pelo largo suelto (Llorona)
    hair_over_face: bool = False
    face_cols: tuple = None            # piel alternativa para la cara
    eye: tuple = None                  # color de ojo visible (ej. brillo)
    buttons: tuple = None              # botonadura (charro)
    outline: tuple = P["outline"]


@dataclass
class Pose:
    hip: tuple = (15.0, 29.0)
    shoulder: tuple = None             # por defecto: sobre la cadera
    ff: tuple = (17.0, 45.0)           # pie delantero
    bf: tuple = (13.0, 45.0)           # pie trasero
    fh: tuple = None                   # mano delantera (lleva el farol)
    bh: tuple = None                   # mano trasera
    look: str = "fwd"                  # fwd | up | down | back
    head_d: tuple = (0, 0)             # desplazamiento extra de cabeza
    hat: str = "on"                    # on | off | tilt
    hat_dy: int = 0
    lantern: bool = True
    lit: bool = True
    lantern_d: tuple = (0, 0)          # oscilación del farol respecto a la mano
    flame: int = 0                     # variante de llama 0..3 ; 9 = estirada hacia atrás
    bottle: str = None                 # None | hand | mouth
    front_toe: bool = False            # pie delantero en punta
    hand_on_side: bool = False         # mano trasera apretando el costado
    extra: list = field(default_factory=list)  # callbacks(canvas) al final, antes del contorno
    under: list = field(default_factory=list)  # callbacks antes del cuerpo
    post: list = field(default_factory=list)   # callbacks después del contorno


def _v(a, b):
    return (b[0] - a[0], b[1] - a[1])


def _n(v):
    d = math.hypot(*v) or 1.0
    return (v[0] / d, v[1] / d)


def limb(c, a, j, b, w1, w2, col1, col2=None):
    c.line(a[0], a[1], j[0], j[1], col1, w1)
    c.line(j[0], j[1], b[0], b[1], col2 or col1, w2)


def draw_lantern(c, hx, hy, lit=True, flame=0, swing=(0, 0), tipped=False):
    """Farol de petróleo colgando de la mano en (hx,hy)."""
    x, y = int(round(hx + swing[0])), int(round(hy + swing[1]))
    m, ml = P["metal"], P["metal_l"]
    if tipped:  # tirado de lado en el suelo
        c.rect(x - 3, y - 2, x + 3, y, P["glass_off"] if not lit else P["flame_m"])
        c.vline(x - 4, y - 2, y, m)
        c.vline(x + 4, y - 3, y + 1, m)
        c.hline(x - 3, x + 3, y - 3, ml)
        return
    # asa
    c.px(x, y, m)
    c.px(x - 1, y + 1, m)
    c.px(x + 1, y + 1, m)
    # tapa
    c.hline(x - 1, x + 1, y + 2, ml)
    c.hline(x - 2, x + 2, y + 3, m)
    # vidrio
    glass = P["glass_off"]
    c.rect(x - 2, y + 4, x + 2, y + 7, glass)
    c.vline(x - 2, y + 4, y + 7, m)
    c.vline(x + 2, y + 4, y + 7, m)
    if lit:
        fc, fm, fe = P["flame_c"], P["flame_m"], P["flame_e"]
        c.rect(x - 1, y + 4, x + 1, y + 7, mix_glass())
        if flame == 9:  # estirada hacia atrás (corriendo)
            c.px(x, y + 6, fc); c.px(x - 1, y + 6, fm); c.px(x - 1, y + 5, fe); c.px(x, y + 5, fm)
        else:
            dx = (0, 0, -1, 1)[flame % 4]
            c.px(x, y + 6, fc); c.px(x, y + 7, fm)
            c.px(x + dx, y + 5, fm); c.px(x + dx, y + 4, fe if flame % 2 == 0 else fm)
    # base
    c.hline(x - 2, x + 2, y + 8, ml)
    c.hline(x - 1, x + 1, y + 9, m)


def mix_glass():
    # vidrio iluminado: ámbar oscuro
    return (150, 96, 52, 255)


def draw_bottle(c, x, y, angle=0):
    """Botella verde. angle: 0 vertical, 1 inclinada (bebiendo), 2 horizontal."""
    b, bl, bd = P["bottle"], P["bottle_l"], P["bottle_d"]
    if angle == 0:
        c.rect(x - 1, y, x, y + 4, b); c.vline(x, y, y + 3, bl); c.vline(x - 1, y + 4, y + 4, bd)
        c.px(x - 1, y - 1, b); c.px(x - 1, y - 2, bd)
    elif angle == 1:
        for i in range(5):
            c.px(x - i, y + i, b); c.px(x - i + 1, y + i, bl if i < 3 else b)
        c.px(x + 1, y - 1, bd); c.px(x + 2, y - 2, bd)
    else:
        c.rect(x - 4, y, x, y + 1, b); c.hline(x - 4, x, y, bl); c.px(x + 1, y, bd); c.px(x + 2, y, bd)


def draw_hat_palma(c, hx, hy, tilt=0, cols=None):
    """Sombrero de palma centrado sobre la cabeza (hx,hy = centro de cabeza).
    tilt: -1 ala hacia arriba al frente (mirar arriba), +1 hacia abajo (mirar abajo)."""
    l, m, d = cols or (P["hat_l"], P["hat"], P["hat_d"])
    x, y = int(round(hx)), int(round(hy))
    by = y - 3
    # ala (15 px), inclinada según tilt
    for i in range(-7, 8):
        off = int(tilt * i / 3) if tilt else 0   # ala recta inclinada, sin escalones sueltos
        yy = by + off
        c.px(x + i, yy, m)
        c.px(x + i, yy + 1, d if abs(i) < 6 else None)
        if abs(i) == 7:
            c.px(x + i, yy, d)  # borde deshilachado
    # copa
    cy = by - 1
    for i in range(-3, 4):
        top = 4 if abs(i) < 3 else 3
        for k in range(1, top + 1):
            yy = cy - k + 1 + (int(tilt * i / 3) if tilt else 0)
            col = l if i <= -1 else m
            if k == 1:
                col = d  # cinta
            c.px(x + i, yy, col)
    # abolladura en la copa
    c.px(x, cy - 3, d)


def draw_hat_charro(c, hx, hy, cols=None):
    l, m, d = cols or (P["black_l"], P["black"], P["black_d"])
    x, y = int(round(hx)), int(round(hy))
    by = y - 3
    for i in range(-9, 10):
        up = 1 if abs(i) >= 8 else 0  # ala levantada en los bordes
        c.px(x + i, by - up, m)
        c.px(x + i, by + 1 - up, d)
    c.px(x - 9, by - 2, m); c.px(x + 9, by - 2, m)
    for i in range(-3, 4):
        for k in range(1, 6 if abs(i) < 2 else 5):
            c.px(x + i, by - k, l if i < 0 else m)
    # galón plateado
    for i in range(-3, 4):
        c.px(x + i, by - 1, P["silver"])
    for i in range(-8, 9, 3):
        c.px(x + i, by, P["silver"])


def draw_human(c, s: Style, p: Pose):
    """Dibuja el personaje completo en el Canvas c."""
    for fn in p.under:
        fn(c)
    H = p.hip
    S = p.shoulder or (H[0] + 1.0, H[1] - s.torso)
    u = _n(_v(H, S))                # eje del torso (de cadera a hombro)
    nrm = (-u[1], u[0])             # perpendicular: frente del personaje
    if nrm[0] < 0 and u[1] < 0:
        nrm = (-nrm[0], -nrm[1])
    skl, skm, skd = s.skin
    tl, tm, td = s.top
    ll, lm, ld = s.legs

    # ---- puntos de cabeza
    look_off = {"fwd": (0, 0), "up": (-1, -1), "down": (1, 1), "back": (-1, 0)}[p.look]
    head = (S[0] + u[0] * 5 + nrm[0] * 1 + look_off[0] + p.head_d[0],
            S[1] + u[1] * 5 + nrm[1] * 1 + look_off[1] + p.head_d[1])

    # ---- manos por defecto
    fh = p.fh or (S[0] + 2, S[1] + 10)
    bh = p.bh or (S[0] - 1, S[1] + 10)
    if p.hand_on_side:
        bh = (H[0] + 2, H[1] - 3)

    # ---- pierna trasera
    hipb = (H[0] - nrm[0] * 0.5, H[1])
    kneeb = ik2(hipb, p.bf, s.thigh, s.shin, bend=+1 if u[1] < 0 else -1)
    if not s.skirt:
        limb(c, hipb, kneeb, p.bf, 3, 2, ld, ld)
    draw_foot(c, p.bf, s, back=True)

    # ---- brazo trasero
    shb = (S[0] - nrm[0] * 1.0, S[1] + 1)
    elb = ik2(shb, bh, s.upper, s.fore, bend=-1)
    sleeve_b = shade(td, 0.9)
    c.line(shb[0], shb[1], elb[0], elb[1], sleeve_b, 2)
    c.line(elb[0], elb[1], bh[0], bh[1], sleeve_b if s.sleeve_full else skd, 2)
    c.px(bh[0], bh[1], skd)

    # ---- torso
    hw, sw = s.hip_w, s.sh_w
    # hombro trasero redondeado hacia atrás (encorvado)
    pts = [(H[0] - nrm[0] * hw, H[1] - nrm[1] * hw), (H[0] + nrm[0] * hw, H[1] + nrm[1] * hw),
           (S[0] + nrm[0] * (sw - 1), S[1] + nrm[1] * (sw - 1)), (S[0] + nrm[0] * 0.5 - u[0], S[1] + nrm[1] * 0.5 - u[1]),
           (S[0] - nrm[0] * sw, S[1] - nrm[1] * sw + 1)]
    c.poly(pts, tm)
    # sombreado de la espalda (luz desde el frente: el farol)
    back = [(H[0] - nrm[0] * hw, H[1] - nrm[1] * hw), (H[0] - nrm[0] * (hw - 1.5), H[1]),
            (S[0] - nrm[0] * (sw - 1.5), S[1] + 1), (S[0] - nrm[0] * sw, S[1] - nrm[1] * sw + 1)]
    c.poly(back, td)
    # luz en el pecho
    c.line(S[0] + nrm[0] * (sw - 1.5), S[1] + 2, H[0] + nrm[0] * (hw - 0.5), H[1] - 3, tl, 1)
    if s.buttons:
        for k in range(2, int(s.torso) - 1, 2):
            c.px(S[0] + nrm[0] * (sw - 1.2) + u[0] * -k, S[1] + u[1] * -k, s.buttons)
    if s.patch:
        px_ = S[0] - nrm[0] * 1.5
        c.rect(px_ - 1, S[1] + 1, px_, S[1] + 2, shade(tm, 0.86))
    if s.rebozo:
        rl, rm, rd = s.rebozo
        rpts = [(S[0] - nrm[0] * (sw + 0.5), S[1] - 1), (S[0] + nrm[0] * sw, S[1] - 1),
                (S[0] + nrm[0] * 1, S[1] + 6), (S[0] - nrm[0] * (sw + 1), S[1] + 8)]
        c.poly(rpts, rm)
        c.line(S[0] - nrm[0] * (sw + 1), S[1], S[0] - nrm[0] * (sw + 1), S[1] + 8, rd, 1)
        c.line(S[0] + nrm[0] * (sw - 1), S[1] - 1, S[0] + nrm[0] * 1, S[1] + 5, rl, 1)
    # falda (cubre las piernas)
    if s.skirt:
        kl, km, kd = s.skirt
        bot = max(p.ff[1], p.bf[1]) - 2
        fx = max(p.ff[0], p.bf[0]) + 1
        bx = min(p.ff[0], p.bf[0]) - 1
        c.poly([(H[0] - hw - 0.5, H[1] - 2), (H[0] + hw + 0.5, H[1] - 2), (fx + 1, bot), (bx - 1, bot)], km)
        c.poly([(H[0] - hw - 0.5, H[1] - 2), (H[0] - hw + 1, H[1] - 2), (bx + 1, bot), (bx - 1, bot)], kd)
        c.hline(bx - 1, fx + 1, bot, kd)
        c.line(H[0] + hw, H[1], fx, bot - 1, kl, 1)
    else:
        # cinturón
        bl, bk = s.belt
        c.line(H[0] - nrm[0] * hw, H[1] - 1 - nrm[1] * hw, H[0] + nrm[0] * hw, H[1] - 1 + nrm[1] * hw, bl, 1)
        c.px(H[0] + nrm[0] * (hw - 0.5), H[1] - 1 + nrm[1] * (hw - 0.5), bk)

    # ---- pierna delantera
    hipf = (H[0] + nrm[0] * 0.5, H[1])
    ff = p.ff
    kneef = ik2(hipf, ff, s.thigh, s.shin, bend=+1 if u[1] < 0 else -1)
    if not s.skirt:
        limb(c, hipf, kneef, ff, 3, 2, lm, lm)
        # luz frontal en el muslo
        c.line(hipf[0] + 1, hipf[1] + 1, kneef[0] + 1, kneef[1] - 1, ll, 1)
    draw_foot(c, ff, s, back=False, toe=p.front_toe)

    # ---- cabeza
    draw_head(c, s, head, p)

    # ---- mano trasera con botella: el antebrazo cruza por delante del cuerpo
    if p.bottle == "hand":
        c.line(elb[0], elb[1], bh[0], bh[1], skm, 2)
        draw_bottle(c, bh[0] + 1, bh[1] - 4)
        c.px(bh[0], bh[1], skl)

    # ---- brazo delantero (farol)
    shf = (S[0] + nrm[0] * 1.0, S[1] + 1)
    elf = ik2(shf, fh, s.upper, s.fore, bend=-1)
    c.line(shf[0], shf[1], elf[0], elf[1], tm, 2)
    c.px(shf[0], shf[1], tl)
    c.line(elf[0], elf[1], fh[0], fh[1], tm if s.sleeve_full else skm, 2)
    if not s.sleeve_full:
        c.px(elf[0], elf[1], tl)  # manga remangada
    c.px(fh[0], fh[1], skl)
    if p.bottle == "mouth":
        draw_bottle(c, fh[0] + 2, fh[1] - 3, angle=1)
    if p.lantern:
        draw_lantern(c, fh[0], fh[1] + 1, lit=p.lit, flame=p.flame, swing=p.lantern_d)

    for fn in p.extra:
        fn(c)
    c.outline(s.outline)
    for fn in p.post:
        fn(c)
    return dict(head=head, fh=fh, bh=bh, lantern=(fh[0] + p.lantern_d[0], fh[1] + 1 + p.lantern_d[1] + 6))


def draw_foot(c, f, s, back=False, toe=False):
    sm, sd = s.shoes
    x, y = int(round(f[0])), int(round(f[1]))
    col = sd if back else sm
    if toe:
        c.px(x, y, col); c.px(x + 1, y, col); c.px(x, y - 1, col)
        return
    c.hline(x - 1, x + 2, y, col)
    c.hline(x - 1, x + 1, y - 1, col)


def draw_head(c, s, head, p):
    hx, hy = head
    skl, skm, skd = s.face_cols or s.skin
    hl, hm = s.hair
    x, y = int(round(hx)), int(round(hy))
    # cuello
    c.rect(x - 1, y + 3, x, y + 4, skd)
    # cabeza
    c.ellipse(hx, hy, s.head_rx, s.head_ry, skm)
    c.vline(x - 3, y - 1, y + 1, skd)               # nuca en sombra
    # pelo: nuca y patilla
    if s.long_hair:
        c.rect(x - 4, y - 3, x - 1, y + 8, hm)
        c.rect(x - 3, y - 4, x + 2, y - 2, hm)
        if s.hair_over_face:
            c.rect(x - 1, y - 2, x + 3, y + 6, hm)
            c.vline(x + 1, y - 1, y + 7, hl)
    else:
        c.rect(x - 3, y - 3, x - 1, y - 1, hm)
        c.px(x - 2, y, hm)
    if s.braid:
        for k in range(0, 9):
            c.px(x - 3 - (k // 4), y + 1 + k, hm if k % 2 else hl)
    # rostro (perfil a la derecha)
    nose = (x + 3, y)
    if p.look == "up":
        nose = (x + 3, y - 1)
    if p.look == "down":
        nose = (x + 3, y + 1)
    if not s.hair_over_face:
        c.px(nose[0], nose[1], skm)
        c.px(nose[0] + 1, nose[1], skl if p.look != "down" else skm)   # nariz ancha
        c.px(x + 1, y - 1, skl)                                           # pómulo con luz
        # ojo
        ey = y - 1 if p.look != "down" else y
        eye_col = s.eye or P["outline"]
        if p.look == "up":
            c.px(x + 2, ey - 1, P["shirt_l"]); c.px(x + 2, ey, eye_col)   # ojos muy abiertos
        elif p.look != "back":
            c.px(x + 2, ey, eye_col)
        if s.mustache:
            c.hline(nose[0] - 1, nose[0] + 1, nose[1] + 1, hm)
            c.px(nose[0] - 1, nose[1] + 2, hm)
        else:
            c.px(nose[0], nose[1] + 2, skd)  # boca
        if s.stubble:
            c.px(x + 1, y + 3, skd); c.px(x + 2, y + 2, skd); c.px(x - 1, y + 3, skd)
    # oreja
    c.px(x - 1, y, skd)
    # sombrero
    if s.hat == "palma" and p.hat in ("on", "tilt"):
        tilt = {"up": -1, "down": 1}.get(p.look, 0)
        if p.hat == "tilt":
            tilt = 1
        draw_hat_palma(c, hx, hy + p.hat_dy, tilt=tilt, cols=s.hat_cols)
        # sombra del ala sobre los ojos
        if p.look in ("fwd", "back") and not s.hair_over_face:
            c.px(x + 2, y - 2, skd); c.px(x + 1, y - 2, skd)
    elif s.hat == "charro" and p.hat == "on":
        draw_hat_charro(c, hx, hy + p.hat_dy, cols=s.hat_cols)
