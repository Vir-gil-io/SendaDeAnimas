# Assets de Senda de Ánimas

Todo el arte, la fuente, la música y los efectos de sonido se generan **desde cero por código** con los scripts de esta carpeta (Python + numpy/scipy/Pillow/fontTools). No hay assets de terceros, así que no hay licencias que registrar en los créditos.

## Regenerar

```powershell
python -X utf8 Tools/AssetGen/build_all.py
```

Después, en Unity: **menú Senda de Ánimas → Importar y configurar assets**. El menú vuelve a cortar los sprites y regenera las animaciones, los tiles, los prefabs y la escena de muestra. Los ID de los sprites se conservan, así que las referencias no se rompen.

## Dónde está cada cosa

| Carpeta | Contenido |
|---|---|
| `Assets/Sprites/Characters` | Juan (32×48, 21 animaciones + variante con el farol apagado), Hachi, Lupe, Rosita |
| `Assets/Sprites/Enemies` | La Llorona, La Lechuza, el Nahual (perro y brujo), el Charro Negro (a pie y a caballo), las Sombras |
| `Assets/Sprites/Tiles` | Rule Tiles de 16 piezas por zona (Rancho, Río, Monte, Pueblo), versiones `_Fondo`, agua animada, plataformas, Puente del Alba |
| `Assets/Sprites/Backgrounds` | Parallax de 480×270 por zona: `0` cielo, `1-3` de lejos a cerca, `9` neblina |
| `Assets/Sprites/Props` | Recogibles, 8 recuerdos, escondites, altar, decorado, cantina/kermés |
| `Assets/Sprites/UI` | HUD (farol, copal, paliacate, respiración, viñeta), menús en 9-slice, teclas, logotipo |
| `Assets/Sprites/Scenes` | 8 recuerdos en sepia, 2 finales y la portada (480×270) |
| `Assets/Audio` | 85 efectos y ambientes + 10 pistas de música; `SendaDeAnimas.mixer` |
| `Assets/Animations` | Clips y Animator Controllers |
| `Assets/Tiles` | Tiles listos para pintar y `Paletas/Paleta_<Zona>` |
| `Assets/Prefabs` | Personajes, Enemigos, Objetos (Recogibles, Recuerdos, Escondites), Decorado, FX |
| `Assets/Settings/Volumes` | Postproceso: Entremedio, Herido, Ebrio, Recuerdo, Cantina, Amanecer |
| `Assets/Fonts` | `SendaPixel.ttf` y `SendaPixel SDF` (TextMeshPro, raster a 11 px) |
| `Assets/Scenes/Muestra_Assets.unity` | Escena de referencia con todo armado |

Configuración común: **PPU 32**, Filter Mode Point, sin compresión, cámara Pixel Perfect a **480×270**. Capas de orden: Fondo, Escenario, Props, Personajes, FrentePlano, FX.

## Parámetros de los Animator

**Juan:**
- `Velocidad` (float), `VelocidadVertical` (float), `Mirada` (int: -1 abajo, 0 frente, 1 arriba)
- Bools: `Corriendo`, `Agachado`, `EnSuelo`, `Herido`
- Triggers: `Saltar`, `Beber`, `Recoger`, `Arrastrado`, `Esconderse`, `Salir`
- Mirar a la izquierda: `SpriteRenderer.flipX = true`

**Juan, farol:** el componente `SpriteVariantSwap` alterna la hoja normal y la de `FarolApagado`, y mueve la `LuzFarol` al farol en cada cuadro. Para apagarlo: `usarVariante = true` y desactivar la Light2D.

**Hachi y Nahual_Perro:**
- `Velocidad` (float)
- Bools: `Corriendo`, `Sentado`, `Olfateando`, `Gruniendo`
- Trigger: `Ladrar`

**El resto:** un Trigger con el nombre de cada animación (`chase`, `alert`, `dive`, `offer`…). Las animaciones que no se repiten vuelven solas a la inicial.

## Audio

- Música y ambientes largos: Streaming, Vorbis.
- Efectos: Decompress On Load, ADPCM.
- El mixer expone `VolMaster`, `VolMusica`, `VolEfectos`, `VolAmbiente`, `VolVoces` y `VolUI` para el menú de opciones (en dB).
- Los bucles (`*_Loop`) no tienen corte al repetirse.
