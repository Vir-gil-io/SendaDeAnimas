# -*- coding: utf-8 -*-
"""Genera Assets/Niveles/Nivel1_Mapa.txt: el Nivel 1, El Río de las Lágrimas (GDD 4.3).
Objetivo: seguir el río hasta el viejo molino. Amenaza: La Llorona (ruido). Recuerdos: dibujo de
Rosita y primer baño de Hachi. Cada carácter es una celda de 32x32 px (1 unidad).

Terreno:  #  lodo (Rule Tile)   R  roca   =  plataforma de madera (un solo sentido)   ~  agua poco profunda
Entidades (sobre el terreno):
  J Juan   H Hachi   A altar   L lata   C copal   B botella   1 2 recuerdos
  K carrizal   k carrizal donde hay que contener la respiración   w carrizal bajo el agua   b barril
  Y La Llorona (patrulla entre las marcas y más cercanas de su fila)   y límite de patrulla
  X La Llorona de la persecución final (aparece al cruzar P)   P disparador de la persecución
  S Sombra   M meta (puerta del molino)   ? pista de tutorial (en orden de izquierda a derecha)
Decorado:  T árbol seco   c choza   t tina   r roca en el río   j juncos   l lirios   s letrero   x cruz
           p piedras   n veladora   O molino viejo
"""
import os

W, ROWS, G = 160, 11, 7   # G = fila donde empieza el suelo (su borde superior es y = 0)
m = [[" "] * W for _ in range(ROWS)]


def ground(x0, x1):
    for x in range(x0, x1 + 1):
        for r in range(G, ROWS):
            m[r][x] = "#"


def rocks(x0, x1, h):
    for x in range(x0, x1 + 1):
        for r in range(G - h, G):
            m[r][x] = "R"


def water(x0, x1):
    for x in range(x0, x1 + 1):
        m[G][x] = "~"


def plat(x0, x1, h=1):
    for x in range(x0, x1 + 1):
        m[G - h][x] = "="


def put(x, ch, h=0):
    r = G - 1 - h
    assert m[r][x] == " ", (x, ch, m[r][x])
    m[r][x] = ch


ground(0, W - 1)
rocks(0, 1, 7)
rocks(W - 2, W - 1, 7)

# --- 1. Orilla de salida: altar inicial y primeros controles
put(4, "H"); put(5, "?"); put(6, "J"); put(9, "A"); put(11, "T")
put(10, "C"); put(12, "?"); put(14, "L"); put(16, "p"); put(18, "?"); put(19, "K"); put(20, "j")

# --- 2. El primer vado: La Llorona patrulla el agua
put(13, "y"); put(22, "?")
water(23, 35)
for x in (24, 31): put(x, "j")
put(27, "l"); put(33, "l"); put(34, "r"); put(28, "w")
put(30, "Y")
put(37, "k"); put(38, "?"); put(45, "y")

# --- 3. Rocas y tablones: saltar
rocks(40, 41, 1); rocks(43, 44, 2); rocks(42, 42, 1)
plat(46, 48, 1)
rocks(49, 50, 1)

# --- 4. Arboleda seca: las Sombras y la primera botella
put(51, "C"); put(52, "?"); put(53, "T"); put(55, "S"); put(56, "?")
rocks(57, 58, 1); put(58, "B", 1)
put(60, "T"); put(61, "S"); put(63, "p")

# --- 5. Segundo altar y el dibujo de Rosita
put(66, "?"); put(67, "A"); put(69, "n"); put(71, "1"); put(73, "T"); put(75, "x")

# --- 6. Choza del pescador
put(78, "c"); put(82, "b"); put(84, "L"); put(85, "y")

# --- 7. El gran vado: muelles silenciosos o agua ruidosa
water(87, 104)
plat(88, 92, 1); plat(97, 101, 1)
m[G][94] = "R"                       # piedra para volver a subir
put(95, "?")
for x in (86, 103): put(x, "j")
put(93, "r"); put(102, "l")
put(96, "Y")
put(106, "k"); put(108, "C"); put(109, "y")

# --- 8. La tina del primer baño de Hachi
put(112, "j"); put(113, "t"); put(114, "2"); put(117, "b")

# --- 9. Peñascos con una Sombra y otra botella
rocks(120, 121, 1); rocks(122, 125, 2); rocks(126, 127, 1)
put(124, "S", 2); put(126, "B", 1)

# --- 10. Último altar y la huida al molino
put(131, "A"); put(133, "n"); put(125, "X", 2)
put(136, "P")
water(140, 143)
put(141, "j"); put(146, "s"); put(151, "O"); put(152, "M"); put(155, "x")

HINTS = [
    "A / D para moverte. F enciende o apaga el farol: alumbra, pero La Llorona percibe su luz.",
    "Mantén SHIFT para correr: te cansas pronto y haces mucho ruido.",
    "E para esconderte en el carrizal. Salta o muévete para salir.",
    "El agua chapotea y se oye lejos. Agáchate (C) para avanzar con menos ruido.",
    "Si una leyenda se acerca a tu escondite, mantén E para contener la respiración.",
    "Hachi gruñe hacia lo que tú no ves: su ladrido disipa a las Sombras. R: ven / quieto.",
    "Una botella... El trago te devuelve el aliento, pero te nubla, hace ruido y aleja a Hachi.",
    "Reza en el altar (E) para guardar la partida y sanar tus heridas.",
    "Los muelles de madera crujen menos que el agua. Salta entre ellos.",
]
PERSECUCION = "¡El lamento está detrás de ti! ¡Corre al molino!"

out = os.path.join(os.path.dirname(__file__), "..", "..", "Assets", "Niveles", "Nivel1_Mapa.txt")
os.makedirs(os.path.dirname(out), exist_ok=True)
with open(out, "w", encoding="utf-8", newline="\n") as f:
    f.write("# Nivel 1 - El Rio de las Lagrimas. Generado por Tools/AssetGen/nivel1_mapa.py (ver la leyenda ahi).\n")
    f.write(f"# ancho={W} filas={ROWS} suelo={G}\n")
    for row in m:
        f.write("".join(row) + "\n")
    f.write("@pistas\n")
    for h in HINTS:
        f.write(h + "\n")
    f.write("@persecucion\n" + PERSECUCION + "\n")
print("mapa:", W, "x", ROWS, "| pistas:", sum(r.count("?") for r in m), "textos:", len(HINTS))
for row in m:
    print("".join(row))
