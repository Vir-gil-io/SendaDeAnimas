# -*- coding: utf-8 -*-
"""Regenera todos los assets de Senda de Ánimas (arte, fuente, audio).
Uso:  python -X utf8 Tools/AssetGen/build_all.py
Después, en Unity: menú  Senda de Ánimas > Importar y configurar assets."""
import os
import sys
import time

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import juan, hachi, people, creatures, world, props, ui, font, scenes, sfx, music  # noqa: E402

STEPS = [("Juan", juan.build), ("Hachi y Nahual perro", hachi.build), ("Familia, Llorona, Charro, Nahual", people.build),
         ("Lechuza, caballo, Sombras", creatures.build), ("Tilesets y fondos", world.build), ("Objetos y FX", props.build),
         ("Interfaz", ui.build), ("Fuente", font.build), ("Ilustraciones", scenes.build),
         ("Efectos de sonido", sfx.build), ("Música", music.build)]

if __name__ == "__main__":
    for name, fn in STEPS:
        t = time.time()
        fn()
        print(f"{name}: {time.time() - t:.1f} s")
