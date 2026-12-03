# -*- coding: utf-8 -*-
"""Genera Assets/Niveles/Prologo_Mapa.txt: el Prólogo, «La casa vacía» (GDD 2.1 y 4.3).
Juan despierta en su casa (interior, x 0-17), sale al rancho vacío (exterior, x 22-125), se reencuentra
con Hachi, descubre a las Sombras, encuentra un altar y el recuerdo de su boda, y llega al río.

Terreno:  F piso de madera   W pared de adobe (sólida)   w pared de adobe al fondo   t teja (techo, al fondo)
          # tierra del rancho   R roca
Entidades: J Juan   H Hachi (aparece en la escena del reencuentro)   A altar   L lata   1 recuerdo (foto de boda)
           m milpa (escondite)   b barril (escondite)   S Sombra   k charco (hace ruido)
           c cama   r reloj   q mesa con comida   f cuadro de la familia   v ventana   D puerta (salir)
           o donde aparece Juan afuera   u puerta de la fachada   ? pista   e evento del guion (en orden)
Decorado:  g maguey   T árbol seco   x cruz   p piedras   n veladora
"""
import os

W, ROWS, G = 126, 11, 7
m = [[" "] * W for _ in range(ROWS)]


def fill(x0, x1, r0, r1, ch):
    for x in range(x0, x1 + 1):
        for r in range(r0, r1 + 1):
            m[r][x] = ch


def put(x, ch, h=0):
    r = G - 1 - h
    assert m[r][x] == " ", (x, ch, m[r][x])
    m[r][x] = ch


# ---- interior de la casa
fill(0, 17, 0, 0, "W")            # techo
fill(0, 1, 1, 6, "W"); fill(17, 17, 1, 6, "W")
fill(2, 16, 1, 6, "w")            # pared del fondo
fill(0, 17, G, ROWS - 1, "F")     # piso
for x, ch in ((3, "c"), (4, "J"), (7, "r"), (10, "q"), (12, "f"), (14, "v"), (16, "D")):
    m[G - 1][x] = ch              # sobre la pared del fondo (es decorado detrás)

# ---- separación (fuera de cámara) y exterior
fill(18, W - 1, G, ROWS - 1, "#")
fill(18, 22, 0, 6, "W")           # costado de la casa: límite izquierdo del exterior
fill(23, 28, 3, 6, "w")           # fachada
fill(22, 29, 2, 2, "t")           # techo de teja
m[G - 1][27] = "u"
put(29, "o")
fill(W - 2, W - 1, 0, 6, "R")

put(33, "?"); put(35, "L"); put(37, "g")
put(40, "?"); put(42, "m")
put(46, "?"); put(48, "k")
put(52, "e")                      # ladrido lejano
put(58, "e")                      # reencuentro con Hachi
put(61, "x")
put(66, "e"); put(68, "H"); put(71, "S")   # la primera Sombra
put(74, "T")
put(78, "e"); put(81, "A"); put(83, "n")   # altar en el camino
put(86, "1"); put(89, "p")
put(92, "?")
fill(94, 95, G - 1, G - 1, "R"); fill(96, 97, G - 2, G - 1, "R"); fill(98, 98, G - 1, G - 1, "R")
put(102, "T"); put(105, "x"); put(108, "b"); put(110, "L"); put(112, "g")
put(118, "e")                     # el río: final del prólogo

PISTAS = [
    "Mantén SHIFT para correr: te cansas pronto y haces ruido.",
    "E para esconderte en la milpa. Salta o muévete para salir.",
    "Los charcos hacen ruido. Agáchate (C) para avanzar en silencio.",
    "ESPACIO para saltar.",
]
EVENTOS = ["ladrido", "hachi", "sombra", "altar", "final"]

out = os.path.join(os.path.dirname(__file__), "..", "..", "Assets", "Niveles", "Prologo_Mapa.txt")
with open(out, "w", encoding="utf-8", newline="\n") as f:
    f.write("# Prologo - La casa vacia. Generado por Tools/AssetGen/prologo_mapa.py (ver la leyenda ahi).\n")
    f.write(f"# ancho={W} filas={ROWS} suelo={G}\n")
    for row in m:
        f.write("".join(row) + "\n")
    f.write("@pistas\n" + "\n".join(PISTAS) + "\n")
    f.write("@eventos\n" + "\n".join(EVENTOS) + "\n")
print("prologo:", W, "x", ROWS, "| pistas", sum(r.count("?") for r in m), "/", len(PISTAS), "| eventos", sum(r.count("e") for r in m), "/", len(EVENTOS))
for row in m:
    print("".join(row))
