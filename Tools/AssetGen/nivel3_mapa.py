# -*- coding: utf-8 -*-
"""Genera Assets/Niveles/Nivel3_Mapa.txt: el Nivel 3, El Pueblo de la Fiesta Eterna (GDD 4.3).
Objetivo: atravesar la kermés y salir de la cantina. Amenazas: el Charro Negro y muchas Sombras. Tentación: botellas
por todas partes. Recuerdos: el anillo empeñado, el nacimiento de Rosita y la canción de cuna. En la cantina, el Charro
ofrece la última copa: aceptarla lleva al final «Fiesta eterna»; rechazarla, a la persecución a caballo hasta el
Puente del Alba y al final «Amanecer».

Además, tres ofrendas apagadas cierran el paso: para encenderlas hay que ORDENAR los pasos de un proceso o de una
cadena de causas y efectos. No hay temporizador: el mundo se detiene mientras Juan piensa. Si un paso no puede ir
donde se puso, se explica qué lo hace posible (su causa o requisito). El tiempo solo se muestra al final como dato.
Las secuencias están al final de este archivo (SECUENCIAS): se pueden cambiar sin tocar el código.

Cada carácter es una celda de 32x32 px (1 unidad).
Terreno:  #  empedrado (Rule Tile)   R  adobe   =  plataforma de madera (un solo sentido)
          K  piso de madera de la cantina   U  Puente del Alba (debajo, el vacío)
Entidades (sobre el terreno):
  J Juan   H Hachi   A altar encendido   o ofrenda apagada con secuencia (en orden: SECUENCIAS[0], [1], ...)
  W neblina espesa que cierra el paso hasta encender la ofrenda anterior
  L lata   C copal   B botella   1 2 3 recuerdos   r barril (escondite)   S Sombra
  O la oferta del Charro (al pisarla)   Q donde espera el Charro Negro   P disparador de la persecución a caballo
  M meta (el Puente del Alba)   ? pista (en orden de izquierda a derecha)
Decorado:  k puesto de kermés   t papel picado   c calavera de azúcar   d mesa de comida   n letrero de la cantina
           u puerta   w ventana   e mesa de cantina   s silla   y repisa de botellas   b barra   a arco del alba
           v veladora   f flores de cempasúchil   x cruz de camino
Fachadas de fondo (sin colisión): @fondo  tipo x0 x1 alto   (tipo: adobe | madera)
"""
import os

W, ROWS, G = 200, 13, 9   # G = fila donde empieza el suelo (su borde superior es y = 0)
m = [[" "] * W for _ in range(ROWS)]
FONDOS = []


def ground(x0, x1, ch="#"):
    for x in range(x0, x1 + 1):
        for r in range(G, ROWS):
            m[r][x] = ch


def surface(x0, x1, ch):
    """Cambia la fila de arriba del suelo (p. ej., piso de madera o puente)."""
    for x in range(x0, x1 + 1):
        m[G][x] = ch


def void_below(x0, x1):
    for x in range(x0, x1 + 1):
        for r in range(G + 1, ROWS):
            m[r][x] = " "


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


def fondo(tipo, x0, x1, alto):
    FONDOS.append((tipo, x0, x1, alto))


ground(0, W - 1)
rocks(0, 1, 9)
rocks(W - 2, W - 1, 9)

# --- 1. La entrada del pueblo: altar encendido
put(4, "H"); put(5, "?"); put(6, "J"); put(9, "A"); put(11, "v"); put(12, "?")

# --- 2. La kermés: puestos, papel picado, botellas y Sombras; el nacimiento de Rosita en lo alto
fondo("adobe", 14, 44, 5)
put(15, "k"); put(17, "t", 4); put(19, "B"); put(21, "r"); put(23, "?"); put(25, "S"); put(27, "k"); put(29, "t", 4)
put(30, "B")
rocks(32, 32, 1); rocks(33, 33, 2); plat(34, 39, 3)
put(36, "1", 3); put(38, "c", 3)
put(35, "S"); put(41, "d"); put(43, "C")

# --- 3. Primera ofrenda apagada: el proceso de la siembra (4 pasos)
put(45, "?"); put(46, "f"); put(48, "o"); put(50, "f"); put(52, "W")

# --- 4. La calle: barriles, más botellas y el anillo empeñado sobre los techos
fondo("adobe", 54, 90, 5)
put(55, "L"); put(57, "w", 2); put(58, "S"); put(61, "r"); rocks(63, 65, 1); put(64, "B", 1); put(67, "k"); put(69, "t", 4)
put(70, "S"); put(72, "?")
rocks(74, 74, 1); rocks(75, 75, 2); plat(76, 84, 3)
put(81, "2", 3)
put(79, "S"); put(86, "r"); put(88, "B"); put(89, "u")

# --- 5. Segunda ofrenda apagada: la cadena de la copa (5 pasos, causa y efecto)
put(91, "?"); put(92, "f"); put(94, "o"); put(96, "f"); put(98, "W")

# --- 6. La cantina: altar antes de entrar, la canción de cuna y la última ofrenda
put(101, "A"); put(103, "?"); put(104, "n", 3)
fondo("madera", 106, 142, 6)
surface(106, 142, "K")
put(106, "u"); put(109, "e"); put(110, "s"); put(112, "S"); put(114, "B"); put(116, "e"); put(117, "s")
put(119, "3"); put(120, "?"); put(122, "w", 2); put(123, "B")
put(125, "?"); put(126, "v"); put(128, "o"); put(130, "v"); put(132, "W")

# --- 7. La barra: el Charro Negro ofrece la última copa
put(134, "y", 1); put(136, "O"); put(138, "Q"); put(140, "b"); put(142, "u")

# --- 8. Afuera: un altar y la persecución a caballo hasta el Puente del Alba
put(145, "A"); put(147, "?"); put(150, "P")
rocks(156, 156, 1); put(160, "x"); rocks(164, 165, 1); put(168, "v"); rocks(172, 172, 1); put(175, "f")

# --- 9. El Puente del Alba
surface(178, 196, "U"); void_below(178, 196)
put(181, "v"); put(186, "f"); put(190, "v"); put(194, "a"); put(196, "M")

HINTS = [
    "El pueblo está de fiesta, pero no hay nadie. La música viene de la cantina, al final de la calle.",
    "Botellas por todas partes: cada trago calma, pero baja tu Voluntad. Al final la vas a necesitar.",
    "La kermés está llena de Sombras. Los barriles te esconden (E) y el ladrido de Hachi las espanta.",
    "Una ofrenda apagada cierra la calle. Aquí no hay prisa: ordena los pasos pensando qué hace posible cada uno.",
    "Sobre los techos brilla algo que Juan perdió hace mucho. Sube por las paredes de adobe.",
    "Otra ofrenda: una cadena de causas y efectos. Cada paso es consecuencia del anterior.",
    "La cantina. Reza en el altar antes de entrar: lo que sigue no tiene vuelta atrás.",
    "Entre la música de la cantina se oye una canción de cuna...",
    "La última ofrenda: el camino de regreso a casa. ¿Qué tiene que pasar primero?",
    "¡Corre al Puente del Alba! El Charro Negro no puede cruzarlo.",
]
PERSECUCION = "¡El Charro Negro viene a caballo! ¡Corre al Puente del Alba!"

# Secuencias (una por cada «o», de izquierda a derecha), en el ORDEN CORRECTO. Cada paso: texto | por qué va ahí.
# El «por qué» explica qué lo hace posible (su causa o requisito): se muestra si el paso se pone antes de tiempo.
SECUENCIAS = [
    dict(titulo="La siembra del maíz",
         instrucciones="Ordena los pasos de la siembra. Piensa qué necesita cada paso para poder hacerse.",
         conclusion="Un proceso tiene orden porque cada paso prepara el siguiente: sin tierra floja no hay surco, "
                    "sin surco no hay siembra y sin siembra no hay cosecha.",
         pasos=[
             ("Barbechar: aflojar la tierra", "es lo primero; la tierra dura se afloja con el arado antes de cualquier otra cosa."),
             ("Abrir los surcos", "los surcos se trazan en tierra ya aflojada; en tierra dura el arado no entra."),
             ("Sembrar con las primeras lluvias", "la semilla va dentro de un surco y necesita la humedad de las lluvias para germinar."),
             ("Cosechar las mazorcas secas", "solo se cosecha lo que se sembró y maduró; la mazorca tarda meses en crecer y secarse."),
         ]),
    dict(titulo="La cadena de la copa",
         instrucciones="Ordena la cadena de causas y efectos: cada paso es consecuencia del anterior.",
         conclusion="Causa y efecto: una sola decisión desata una cadena. Para cortarla, lo más fácil es no dar el primer paso.",
         pasos=[
             ("Juan acepta «solo una copa»", "todo empieza con una decisión pequeña que parece inofensiva."),
             ("Una copa lleva a otra", "la segunda copa llega porque ya aceptó la primera; después cuesta más decir que no."),
             ("Se gasta el dinero de la semana", "el dinero se acaba porque las copas se siguen pidiendo una tras otra."),
             ("Empeña el anillo de bodas", "lo empeña porque ya no le queda dinero y quiere seguir bebiendo."),
             ("Lupe y Rosita lo esperan con miedo", "es el último efecto: la familia sufre por todo lo que pasó antes."),
         ]),
    dict(titulo="El camino de regreso",
         instrucciones="Ordena los pasos para dejar el vicio y volver a casa. Pregúntate qué hace posible cada paso.",
         conclusion="Dejar un vicio también es un proceso: no se salta al final. Primero se reconoce, luego se pide ayuda "
                    "y después se sostiene el cambio, un día a la vez.",
         pasos=[
             ("Reconocer que tiene un problema", "nadie busca una salida si antes no reconoce que está atrapado."),
             ("Pedir ayuda a su familia", "pedir ayuda solo es posible después de aceptar que hay un problema."),
             ("Alejarse de la cantina", "con el apoyo de su familia ya tiene fuerzas para apartarse de lo que lo tienta."),
             ("Buscar un grupo de apoyo", "lejos de la cantina, necesita a otros que vivieron lo mismo para no recaer."),
             ("Mantenerse firme un día a la vez", "la constancia llega después de tener ayuda: cada día sin beber se apoya en lo anterior."),
             ("Recuperar la confianza de su familia", "la confianza se recupera al final, con muchos días cumpliendo su palabra."),
         ]),
]

n_ofrendas = sum(r.count("o") for r in m)
assert n_ofrendas == len(SECUENCIAS), (n_ofrendas, len(SECUENCIAS))
assert sum(r.count("?") for r in m) == len(HINTS), (sum(r.count("?") for r in m), len(HINTS))
for s in SECUENCIAS:
    assert 2 <= len(s["pasos"]) <= 6
    for p, e in s["pasos"]:
        assert "|" not in p + e and len(p) <= 36, (p, len(p))

out = os.path.join(os.path.dirname(__file__), "..", "..", "Assets", "Niveles", "Nivel3_Mapa.txt")
os.makedirs(os.path.dirname(out), exist_ok=True)
with open(out, "w", encoding="utf-8", newline="\n") as f:
    f.write("# Nivel 3 - El Pueblo de la Fiesta Eterna. Generado por Tools/AssetGen/nivel3_mapa.py (ver la leyenda ahi).\n")
    f.write(f"# ancho={W} filas={ROWS} suelo={G}\n")
    for row in m:
        f.write("".join(row) + "\n")
    f.write("@pistas\n")
    for h in HINTS:
        f.write(h + "\n")
    f.write("@persecucion\n" + PERSECUCION + "\n")
    for tipo, x0, x1, alto in FONDOS:
        f.write(f"@fondo {tipo} {x0} {x1} {alto}\n")
    for s in SECUENCIAS:
        f.write("@secuencia\n")
        f.write(f"titulo={s['titulo']}\n")
        f.write(f"instrucciones={s['instrucciones']}\n")
        f.write(f"conclusion={s['conclusion']}\n")
        for p, e in s["pasos"]:
            f.write(f"{p} | {e}\n")
print("mapa:", W, "x", ROWS, "| pistas:", len(HINTS), "| secuencias:", len(SECUENCIAS), [len(s["pasos"]) for s in SECUENCIAS])
for row in m:
    print("".join(row))
