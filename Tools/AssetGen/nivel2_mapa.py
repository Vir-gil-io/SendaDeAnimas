# -*- coding: utf-8 -*-
"""Genera Assets/Niveles/Nivel2_Mapa.txt: el Nivel 2, El Monte de los Nahuales (GDD 4.3).
Objetivo: cruzar el cerro hasta el pueblo. Regla dominante: la luz. Amenazas: La Lechuza (ve la luz del farol) y el
Nahual (imita a Hachi). Recuerdos: el paliacate y la cosecha con su padre. Momento clave: Hachi se separa en la neblina
y aparecen dos perros negros; el verdadero lleva el paliacate rojo.

Además, el paso está cerrado por ofrendas apagadas: para encenderlas hay que relacionar cada concepto con su respuesta
antes de que se consuma la veladora (presión moderada). Un fallo abre una minipausa con la explicación correcta.
Los textos de los retos están al final de este archivo (RETOS): se pueden cambiar sin tocar el código.

Cada carácter es una celda de 32x32 px (1 unidad).
Terreno:  #  tierra del monte (Rule Tile)   R  roca   =  plataforma de madera (un solo sentido)
Entidades (sobre el terreno):
  J Juan   H Hachi   A altar encendido   o ofrenda apagada con reto (en orden: RETOS[0], RETOS[1], ...)
  W neblina espesa que cierra el paso hasta encender la ofrenda anterior
  L lata   C copal   B botella   1 2 recuerdos   g maguey (escondite)   m milpa (escondite)
  Z La Lechuza (centro de su vuelo en círculos)   S Sombra
  N el Nahual disfrazado de Hachi (el falso)   h donde espera el verdadero Hachi   E evento de la neblina
  X el Nahual de la persecución final (aparece al cruzar P)   P disparador de la persecución
  M meta (las luces del pueblo)   ? pista (en orden de izquierda a derecha)
Decorado:  T árbol seco   p nopal   x cruz de camino   f flores de cempasúchil   v veladora   q piedras
"""
import os

W, ROWS, G = 206, 13, 9   # G = fila donde empieza el suelo (su borde superior es y = 0)
m = [[" "] * W for _ in range(ROWS)]


def ground(x0, x1):
    for x in range(x0, x1 + 1):
        for r in range(G, ROWS):
            m[r][x] = "#"


def rocks(x0, x1, h):
    for x in range(x0, x1 + 1):
        for r in range(G - h, G):
            m[r][x] = "R"


def plat(x0, x1, h=1):
    for x in range(x0, x1 + 1):
        m[G - h][x] = "="


def put(x, ch, h=0):
    r = G - 1 - h
    assert m[r][x] == " ", (x, ch, m[r][x])
    m[r][x] = ch


ground(0, W - 1)
rocks(0, 1, 9)
rocks(W - 2, W - 1, 9)

# --- 1. Inicio: altar encendido y la advertencia de la luz
put(4, "H"); put(5, "?"); put(6, "J"); put(9, "A"); put(11, "C"); put(13, "?"); put(15, "T"); put(17, "p")
put(19, "L"); put(21, "x")

# --- 2. El magueyal: la primera Lechuza
put(24, "?"); put(26, "g"); rocks(30, 31, 1); put(33, "p"); put(34, "Z", 4); put(36, "g"); put(39, "T")
put(41, "p"); put(43, "g"); put(45, "q")

# --- 3. Primera ofrenda apagada (4 parejas, 12 s cada una)
put(49, "?"); put(50, "f"); put(52, "o"); put(54, "f"); put(56, "W")

# --- 4. El cerro: rocas, una plataforma alta con copal, Sombras abajo, la milpa y el recuerdo de la cosecha
put(58, "?")
rocks(59, 60, 1); rocks(61, 63, 2); plat(65, 69, 3); rocks(71, 73, 2); rocks(74, 75, 1)
rocks(64, 64, 1); rocks(70, 70, 1)   # escalones para salir del hoyo si Juan cae de la tabla
put(62, "B", 2); put(67, "C", 3); put(66, "S")
put(77, "T"); put(79, "m"); put(80, "Z", 4); put(83, "m"); put(85, "1"); put(86, "m"); put(88, "q")

# --- 5. Segunda ofrenda apagada (5 parejas, 10 s)
put(91, "L"); put(93, "?"); put(95, "o"); put(97, "f"); put(99, "W")

# --- 6. La neblina: Hachi se pierde y aparecen dos perros
put(102, "v"); put(104, "E"); put(106, "?"); put(107, "x")
rocks(108, 109, 1); rocks(110, 111, 2)          # desde aquí: subir a la plataforma o bajar al camino
plat(112, 122, 3)
put(120, "h", 3); put(121, "2", 3)              # arriba, el verdadero Hachi junto al recuerdo del paliacate
put(118, "N")                                    # abajo, el falso Hachi
put(126, "p"); put(129, "T")

# --- 7. Altar encendido: refugio de la persecución del Nahual
put(134, "A"); put(136, "?")

# --- 8. Monte alto: Lechuza, Sombra y magueyes
put(139, "g"); rocks(142, 143, 1); put(145, "T"); put(147, "Z", 4); put(149, "g"); put(152, "S"); put(154, "p")
rocks(156, 157, 1); put(157, "B", 1); put(160, "g"); put(162, "q"); put(164, "T")

# --- 9. Tercera ofrenda apagada: las leyendas (5 parejas, 9 s)
put(167, "?"); put(168, "f"); put(170, "o"); put(172, "f"); put(174, "W")

# --- 10. La bajada al pueblo: el Nahual vuelve y una Lechuza vigila el camino
put(176, "X"); put(184, "P"); put(188, "x"); put(192, "Z", 4); put(195, "x"); put(198, "v"); put(199, "f")
put(201, "v"); put(202, "M")

HINTS = [
    "El monte está más oscuro que el río. El farol (F) alumbra, pero aquí la luz te delata.",
    "¿Oyes un aleteo? La Lechuza caza lo que brilla: cuando chille, apaga el farol (F).",
    "Los magueyes te esconden (E). Escondido, la Lechuza no puede verte.",
    "Una ofrenda apagada cierra el paso. Pulsa E y relaciona cada elemento con su significado antes de que se consuma la veladora.",
    "En lo alto del cerro hay copal. Abajo, entre las rocas, acechan las Sombras.",
    "Otra ofrenda: más elementos y menos tiempo. Si te equivocas, lee bien la explicación.",
    "Dos perros negros te esperan entre la neblina... Rosita le amarró a Hachi un paliacate rojo.",
    "El copal (Q) aturde a cualquier leyenda cercana, también al Nahual. El ladrido de Hachi lo detiene un momento.",
    "La última ofrenda del monte: relaciona cada peligro con la forma de enfrentarlo.",
]
PERSECUCION = "¡El Nahual volvió por ti! ¡Corre hacia las luces del pueblo!"

# Retos de relacionar (uno por cada «o», de izquierda a derecha). Cada pareja: concepto | respuesta | explicación.
# Las respuestas caben en una línea (unos 38 caracteres). La explicación se muestra en la minipausa tras un fallo.
RETOS = [
    dict(titulo="Ofrenda apagada", segundos=12,
         instrucciones="Relaciona cada elemento de la ofrenda con su significado.",
         pares=[
             ("Cempasúchil", "Su color y aroma guían a las ánimas",
              "La flor de cempasúchil, naranja y muy olorosa, marca el camino para que las ánimas encuentren su ofrenda."),
             ("Vaso de agua", "Calma la sed del largo viaje",
              "Las ánimas llegan cansadas y sedientas después de su viaje desde el más allá: el agua las refresca."),
             ("Sal", "Purifica y protege el alma",
              "La sal se usa para purificar: protege al alma para que no se corrompa en su ida y vuelta."),
             ("Veladora", "Su luz alumbra el camino de regreso",
              "La llama de la veladora es luz y guía: alumbra el camino de las ánimas y representa la fe y la esperanza."),
         ]),
    dict(titulo="Ofrenda apagada", segundos=10,
         instrucciones="Relaciona cada elemento de la ofrenda con su significado.",
         pares=[
             ("Copal", "Su humo aleja a los malos espíritus",
              "El copal es una resina que se quema: su humo aromático limpia el lugar y aleja a los malos espíritus. Por eso aturde a las leyendas."),
             ("Pan de muerto", "Se comparte con quienes ya se fueron",
              "El pan de muerto es una ofrenda de alimento: se comparte con las ánimas como muestra de cariño y generosidad."),
             ("Papel picado", "Representa el viento y la fiesta",
              "El papel picado se mueve con el aire: representa el viento, uno de los cuatro elementos, y la alegría del reencuentro."),
             ("Fotografía", "Dice a quién se dedica la ofrenda",
              "La foto muestra a quién está dedicada la ofrenda; por eso se coloca en el lugar más alto del altar."),
             ("Calaverita de azúcar", "Recuerda a la muerte con dulzura",
              "Las calaveritas llevan el nombre de alguien: recuerdan que la muerte es parte de la vida y se celebra sin miedo."),
         ]),
    dict(titulo="Ofrenda de los caminantes", segundos=9,
         instrucciones="Relaciona cada peligro del Entremedio con la forma de enfrentarlo.",
         pares=[
             ("La Llorona oye un ruido", "Agáchate y avanza en silencio",
              "La Llorona se guía por el oído: correr y chapotear se oye lejos. Agachado (C) no haces ruido."),
             ("La Lechuza vuela en círculos", "Apaga el farol hasta que se aleje",
              "La Lechuza solo te encuentra por la luz: con el farol apagado (F) no puede verte."),
             ("Dos perros negros iguales", "Busca el paliacate rojo de Hachi",
              "El Nahual imita a Hachi, pero no lleva el paliacate rojo que le amarró Rosita."),
             ("Una Sombra te sujeta", "Forcejea y espera el ladrido de Hachi",
              "Pulsa salto o E rápido para soltarte; el ladrido de Hachi disipa a las Sombras."),
             ("El Nahual te persigue", "Corre a la luz de un altar",
              "El Nahual no soporta la luz de los altares: al entrar en ella, huye."),
         ]),
]

n_ofrendas = sum(r.count("o") for r in m)
assert n_ofrendas == len(RETOS), (n_ofrendas, len(RETOS))
for r in RETOS:
    for c, a, e in r["pares"]:
        assert "|" not in c + a + e and len(a) <= 38, (a, len(a))

out = os.path.join(os.path.dirname(__file__), "..", "..", "Assets", "Niveles", "Nivel2_Mapa.txt")
os.makedirs(os.path.dirname(out), exist_ok=True)
with open(out, "w", encoding="utf-8", newline="\n") as f:
    f.write("# Nivel 2 - El Monte de los Nahuales. Generado por Tools/AssetGen/nivel2_mapa.py (ver la leyenda ahi).\n")
    f.write(f"# ancho={W} filas={ROWS} suelo={G}\n")
    for row in m:
        f.write("".join(row) + "\n")
    f.write("@pistas\n")
    for h in HINTS:
        f.write(h + "\n")
    f.write("@persecucion\n" + PERSECUCION + "\n")
    for r in RETOS:
        f.write("@reto\n")
        f.write(f"titulo={r['titulo']}\n")
        f.write(f"instrucciones={r['instrucciones']}\n")
        f.write(f"segundos={r['segundos']}\n")
        for c, a, e in r["pares"]:
            f.write(f"{c} | {a} | {e}\n")
print("mapa:", W, "x", ROWS, "| pistas:", sum(r.count("?") for r in m), "textos:", len(HINTS), "| retos:", len(RETOS))
for row in m:
    print("".join(row))
