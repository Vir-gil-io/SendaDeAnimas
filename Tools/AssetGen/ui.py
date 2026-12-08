# -*- coding: utf-8 -*-
"""Interfaz: HUD mínimo (farol, copal, paliacate, barra de respiración), menús en 9-slice,
iconos de teclas y el logotipo del título."""
import os

from px import P, Canvas, ASSETS, shade, mix, save_png, write_meta_json
from font import render_text, text_width
from human import draw_lantern

OUT = os.path.join(ASSETS, "Sprites", "UI")
REG = []


def save(name, c, border=None, sub=""):
    path = os.path.join(OUT, sub, name + ".png")
    save_png(c, path)
    REG.append(dict(name=name, path=os.path.relpath(path, os.path.dirname(ASSETS)).replace("\\", "/"),
                    border=border))   # border = [izq, abajo, der, arriba] para 9-slice


def hud():
    # farol: marco y relleno (el relleno se usa con Image.fillAmount vertical)
    frame = Canvas(16, 22)
    draw_lantern(frame, 8, 1, lit=False)
    # escalar 2x verticalmente no: dibujamos uno mayor a mano
    frame = Canvas(16, 22)
    m, ml, g = P["metal"], P["metal_l"], P["glass_off"]
    frame.px(8, 0, m); frame.hline(7, 9, 1, m); frame.px(6, 2, m); frame.px(10, 2, m)
    frame.hline(5, 11, 3, ml); frame.hline(4, 12, 4, m)
    frame.rect(4, 5, 12, 17, g); frame.vline(4, 5, 17, m); frame.vline(12, 5, 17, m)
    frame.hline(3, 13, 18, ml); frame.hline(4, 12, 19, m)
    frame.outline()
    save("HUD_Farol_Marco", frame)
    fill = Canvas(16, 22)
    for y in range(6, 17):
        t = (y - 6) / 10
        col = mix(P["flame_c"], P["flame_e"], t)
        fill.hline(5, 11, y, col)
    fill.px(8, 9, P["white"])
    save("HUD_Farol_Relleno", fill)
    # copal disponible / vacío
    for name, full in (("HUD_Copal", True), ("HUD_Copal_Vacio", False)):
        c = Canvas(12, 12)
        col = P["copal"] if full else P["stone_dd"]
        c.ellipse(6, 7, 4, 3, col)
        if full:
            c.ellipse(5, 6, 2, 1.5, shade(col, 1.12)); c.px(7, 3, P["smoke_l"]); c.px(6, 1, P["smoke"])
        c.outline()
        save(name, c)
    # paliacate de Hachi (listo / en recarga)
    for name, ready in (("HUD_Paliacate", True), ("HUD_Paliacate_Recarga", False)):
        c = Canvas(18, 12)
        r = P["red"] if ready else shade(P["red_d"], 0.6)
        c.poly([(1, 2), (16, 2), (9, 11)], r)
        c.hline(1, 16, 2, P["red_l"] if ready else shade(P["red"], 0.5))
        c.px(6, 5, P["white"] if ready else P["stone_d"]); c.px(11, 4, P["white"] if ready else P["stone_d"])
        c.px(9, 7, P["white"] if ready else P["stone_d"])
        c.outline()
        save(name, c)
    # barra de respiración (contener el aliento)
    bar = Canvas(50, 8)
    bar.rect(0, 0, 49, 7, P["outline"]); bar.rect(1, 1, 48, 6, P["night_2"])
    save("HUD_Respiracion_Marco", bar, border=[3, 3, 3, 3])
    f = Canvas(48, 6)
    for x in range(48):
        f.vline(x, 0, 5, mix(P["foam"], P["water_l"], x / 47))
    f.hline(0, 47, 0, P["white"])
    save("HUD_Respiracion_Relleno", f, border=[1, 1, 1, 1])
    # relleno de la estamina: casi blanco para teñirlo desde el HUD (ámbar, rojo al agotarse)
    s = Canvas(48, 6)
    for x in range(48):
        s.vline(x, 0, 5, mix(P["paper_d"], P["white"], x / 47))
    s.hline(0, 47, 0, P["white"])
    save("HUD_Estamina_Relleno", s, border=[1, 1, 1, 1])
    # aviso de interacción y de forcejeo
    c = Canvas(14, 14)
    c.ellipse(7, 7, 6, 6, P["paper"]); c.ellipse(7, 7, 5, 5, P["night_2"]); c.outline()
    save("HUD_Aviso", c)
    # viñeta de herido (para una Image a pantalla completa)
    vig = Canvas(64, 36)
    for y in range(36):
        for x in range(64):
            dx, dy = (x - 31.5) / 32, (y - 17.5) / 18
            d = (dx * dx + dy * dy) ** 0.5
            if d > 0.62:
                a = min(230, int((d - 0.62) * 600))
                vig.px(x, y, (40, 6, 10, a))
    save("HUD_Vineta_Herido", vig)


def keycap(label, w=12):
    c = Canvas(w, 13)
    c.rect(0, 0, w - 1, 11, P["outline"]); c.rect(1, 0, w - 2, 9, P["paper"]); c.rect(1, 10, w - 2, 11, P["paper_d"])
    c.hline(1, w - 2, 0, P["white"])
    tw = text_width(label)
    render_text(c, (w - tw) // 2 + 1, -2, label, P["outline"])
    return c


def keys():
    for k in ["E", "F", "Q", "R", "C", "A", "D", "Esc"]:
        w = 12 if len(k) == 1 else 20
        save(f"Tecla_{k}", keycap(k, w), sub="Teclas")
    for lab in ("Shift", "Espacio"):
        save(f"Tecla_{lab}", keycap(lab, text_width(lab) + 5), sub="Teclas")
    # botones de control (A, B, X, Y) con colores neutros
    for lab, col in (("A", P["papel_4"]), ("B", P["red_l"]), ("X", P["papel_3"]), ("Y", P["cempa_l"])):
        c = Canvas(13, 13)
        c.ellipse(6, 6, 6, 6, P["outline"]); c.ellipse(6, 6, 5, 5, P["night_3"])
        render_text(c, 4, -2, lab, col)
        save(f"Boton_{lab}", c, sub="Teclas")


def panels():
    # panel con orilla de papel picado (9-slice 12 px)
    c = Canvas(48, 48)
    c.rect(0, 0, 47, 47, P["outline"]); c.rect(1, 1, 46, 46, (20, 22, 34, 235))
    cols = [P["papel_1"], P["papel_2"], P["papel_3"], P["papel_4"], P["papel_5"]]
    for x in range(2, 46, 4):
        col = cols[(x // 4) % 5]
        c.rect(x, 2, x + 2, 6, col); c.px(x + 1, 4, (20, 22, 34, 235)); c.px(x + 1, 7, col)
    c.hline(2, 45, 9, P["cempa_d"]); c.hline(2, 45, 44, P["cempa_d"])
    c.vline(2, 10, 43, P["cempa_d"]); c.vline(45, 10, 43, P["cempa_d"])
    save("Panel_PapelPicado", c, border=[12, 12, 12, 12])
    # botones
    for name, base, top, txt in (("Boton_Normal", P["night_3"], P["night_4"], None),
                                 ("Boton_Resaltado", P["cempa_d"], P["cempa"], None),
                                 ("Boton_Presionado", P["night_2"], P["night_3"], None),
                                 ("Boton_Deshabilitado", P["stone_dd"], P["stone_d"], None)):
        b = Canvas(48, 16)
        b.rect(0, 0, 47, 15, P["outline"]); b.rect(1, 1, 46, 14, base); b.hline(1, 46, 1, top)
        b.hline(1, 46, 14, shade(base, 0.7))
        save(name, b, border=[4, 4, 4, 4])
    # deslizador y casilla
    s = Canvas(48, 6); s.rect(0, 0, 47, 5, P["outline"]); s.rect(1, 1, 46, 4, P["night_2"]); save("Slider_Fondo", s, border=[2, 2, 2, 2])
    s = Canvas(48, 6); s.rect(0, 1, 47, 4, P["cempa"]); s.hline(0, 47, 1, P["cempa_l"]); save("Slider_Relleno", s, border=[2, 2, 2, 2])
    h = Canvas(8, 10); h.rect(1, 0, 6, 9, P["paper"]); h.vline(1, 0, 9, P["paper_d"]); h.outline(); save("Slider_Manija", h)
    for name, on in (("Casilla_Si", True), ("Casilla_No", False)):
        t = Canvas(10, 10); t.rect(0, 0, 9, 9, P["outline"]); t.rect(1, 1, 8, 8, P["night_2"])
        if on:
            t.line(2, 5, 4, 7, P["cempa_l"]); t.line(4, 7, 7, 2, P["cempa_l"])
        save(name, t)
    # marco de foto para la galería y recuerdo bloqueado
    f = Canvas(44, 34)
    f.rect(0, 0, 43, 33, P["paper"]); f.rect(3, 3, 40, 26, (0, 0, 0, 0)); f.rect(0, 0, 43, 1, P["white"])
    f.outline(); save("Galeria_Marco", f, border=[4, 8, 4, 4])
    lk = Canvas(16, 16)
    lk.rect(5, 9, 10, 14, P["candle"]); lk.rect(5, 11, 10, 12, P["papel_1"]); lk.px(7, 8, P["flame_c"]); lk.px(7, 7, P["flame_m"])
    lk.outline(); save("Galeria_Bloqueado", lk)
    # cursor: pétalo de cempasúchil
    cur = Canvas(9, 9)
    cur.poly([(0, 0), (7, 3), (3, 4), (2, 8)], P["cempa"]); cur.line(0, 0, 6, 3, P["cempa_l"]); cur.outline()
    save("Cursor_Petalo", cur)
    blk = Canvas(4, 4); blk.rect(0, 0, 3, 3, (0, 0, 0, 255)); save("Fundido_Negro", blk)


def logo():
    title = "Senda de Ánimas"
    scale = 3
    w = text_width(title, scale) + 12
    c = Canvas(w, 11 * scale + 14)
    # sombra profunda y contorno
    for dx, dy in ((2, 2), (3, 3)):
        render_text(c, 6 + dx, 2 + dy, title, P["outline"], scale)
    render_text(c, 6, 2, title, P["cempa"], scale)
    # brillo superior en cada letra
    for y in range(c.h):
        for x in range(c.w):
            if c.get(x, y) == P["cempa"] and c.get(x, y - 1)[3] == 0:
                c.px(x, y, P["cempa_l"])
    c.outline()
    # pétalos sueltos
    for x, y in ((4, c.h - 6), (w - 10, c.h - 8), (w // 2, c.h - 4)):
        c.px(x, y, P["cempa"]); c.px(x + 1, y, P["cempa_l"])
    save("Logo_SendaDeAnimas", c)
    sub = "Survival horror 2D inspirado en leyendas mexicanas"
    s = Canvas(text_width(sub) + 4, 12)
    render_text(s, 2, 0, sub, P["paper"], shadow=P["outline"])
    save("Logo_Subtitulo", s)


def build():
    REG.clear()
    hud()
    keys()
    panels()
    logo()
    write_meta_json(os.path.join(OUT, "UI.json"), dict(ppu=32, items=REG))


if __name__ == "__main__":
    build()
    print(len(REG), "sprites de UI")
