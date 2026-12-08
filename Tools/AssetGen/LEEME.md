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

## Nivel 1: El Río de las Lágrimas

Para jugarlo, abre `Assets/Scenes/MenuPrincipal.unity` y dale Play. También puedes abrir `Nivel1_RioDeLasLagrimas.unity` para entrar directo al nivel.

### Reconstruir

- **Solo el mapa:** edita `Assets/Niveles/Nivel1_Mapa.txt` o `Tools/AssetGen/nivel1_mapa.py`. Luego usa el menú **Senda de Ánimas → Construir menú y Nivel 1**. La leyenda de caracteres está al inicio de `nivel1_mapa.py`.
- **Los assets:** si cambias el arte o el audio, corre primero **Importar y configurar assets** y después **Construir menú y Nivel 1**.

### Código (C#, en `Assets/Scripts`)

| Carpeta | Contenido |
|---|---|
| `Core` | `Controles` (Input System, teclado y mando), `Juego` (música adaptativa, muerte y reaparición, recuerdos, pausa y fin), `DatosPartida` (variables del GDD 4.6 y guardado), `CamaraSeguimiento`, `CatalogoRecuerdos` |
| `Jugador` | `JuanControlador` (movimiento, estamina, ruido, escondites, salud, forcejeo, tentación, copal) y `Farol` |
| `Hachi` | `HachiIA`: seguir, «ven / quieto», gruñir, ladrar a las Sombras, olfatear recuerdos |
| `Enemigos` | `LloronaIA` (patrulla, alerta, persecución, búsqueda, aturdida) y `SombraIA` (deriva, acercamiento, arrastre, disipación) |
| `Mundo` | `Escondite`, `Altar`, `Recogible`, `ZonaAgua`, `ZonaSegura`, `DisparadorZona` (pistas, persecución y meta), bus de `Ruido` |
| `Audio` | `AudioJuego` (efectos, música con fundido y volúmenes) y `BancoSonidos` (`Assets/Resources`) |
| `UI` | `HUD`, `MenuPrincipal`, `EscaladoPixel`, `OpcionesVolumen`, `SonidoBoton` |
| `Pruebas` | `PruebaNivel1`, `PruebaLlorona` y `PruebaPrologo`: pruebas automáticas en Play Mode, solo en el Editor |

### Valores del GDD aplicados

| Elemento | Valor |
|---|---|
| Caminar | 2.6 u/s |
| Correr | 5.5 u/s (4 s de estamina, 6 s de recarga) |
| Agachado | 1.2 u/s |
| Ruido | caminar 2 · correr 6 · agua 8 · agua agachado 4 · agachado 0 (×2 si está ebrio) |
| Farol | 120 s de combustible; cada lata +45 s |
| Voluntad | empieza en 50; recuerdo +10; trago −15 (efecto de 25 s) |
| La Llorona | patrulla 1.1 u/s, persecución 5.0 u/s, oído máximo 8 u, búsqueda 6 s; ve a Juan de frente hasta 4.2 u y a su altura, o la luz del farol hasta 6 u |
| Copal | aturde 5 s en un radio de 3.5 u |
| Ladrido de Hachi | revela 2 s y disipa; recarga de 12 s |
| Salud | primer golpe: herido; segundo: muerte y reaparición en el último altar |

## Prólogo: La casa vacía

Es la primera escena del juego («Nueva partida» empieza aquí). Narra la historia del GDD (2.1): Juan despierta solo en su casa, examina la mesa, el reloj detenido, el cuadro y la ventana, y sale al rancho vacío. Ahí se reencuentra con Hachi, ve a la primera Sombra, encuentra un altar y el recuerdo de su boda, y llega al río. Al terminar se guarda la partida y se carga el Nivel 1.

- **Mapa:** `Assets/Niveles/Prologo_Mapa.txt`, generado por `Tools/AssetGen/prologo_mapa.py`. La leyenda de caracteres está al inicio del script.
- **Guion:** `Assets/Scripts/Prologo/PrologoDirector.cs` contiene los diálogos, la narración, la música y los eventos (`ladrido`, `hachi`, `sombra`, `altar`, `final`). Los objetos de la casa usan `Inspeccionable` y la puerta usa `PuertaPrologo`.
- **Diálogos:** `DialogoUI` muestra los cuadros de diálogo con nombre, la narración sobre negro y las tarjetas de título. E o ESPACIO avanzan.
- **Reconstruir:** menú **Senda de Ánimas → Construir menú y Nivel 1**; el mismo paso construye también el prólogo.

## Pruebas automáticas (solo en el Editor)

Se lanzan en Play Mode desde la escena correspondiente. Como Play empieza siempre en el menú principal (menú
**Senda de Ánimas → Play empieza en el menú principal**, activado por defecto), antes de una prueba hay que desactivar esa
opción o poner `InicioEnMenu.JugarEscenaAbierta = true`, y al terminar volver a dejarla en `false`.

- `PruebaNivel1.Iniciar(carpeta)`: recorre las mecánicas del Nivel 1 (35 comprobaciones) y guarda capturas.
- `PruebaLlorona.Iniciar()`: revisa la visión de La Llorona (de frente, a su altura y la luz del farol), la muerte en tierra y en el agua, el escondite bajo el agua y el copal inicial.
- `PruebaPrologo.Iniciar(carpeta)`: juega el prólogo completo pulsando E en los diálogos y comprueba que al final se carga el Nivel 1.
- `TecladoPrueba.Obtener()`: teclado virtual compartido por las tres pruebas. Funciona aunque el Editor no tenga el foco: si Unity desactivó el dispositivo al perder el foco, lo vuelve a crear.
- Las pruebas esperan condiciones del juego (por ejemplo, «Hachi ya sigue a Juan» o «se cargó el Nivel 1») y no tiempos fijos, porque el guion corre en tiempo de juego y el Editor en segundo plano puede ir lento.
