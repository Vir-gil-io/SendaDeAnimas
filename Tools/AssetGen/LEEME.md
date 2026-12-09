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
| `Enemigos` | `LloronaIA` (patrulla, alerta, persecución, búsqueda, aturdida), `SombraIA` (deriva, acercamiento, arrastre, disipación), `LechuzaIA` (vuelo en círculos, alerta, picada, retirada) y `NahualIA` (acecho, revelación, persecución, huida) |
| `Mundo` | `Escondite`, `Altar`, `OfrendaReto` (ofrenda apagada con reto de relacionar), `Recogible`, `ZonaAgua`, `ZonaSegura`, `DisparadorZona` (pistas, persecución, eventos y meta), `SeparacionNeblina` (los dos perros del Nivel 2), bus de `Ruido` |
| `Audio` | `AudioJuego` (efectos, música con fundido y volúmenes) y `BancoSonidos` (`Assets/Resources`) |
| `UI` | `HUD`, `RetoUI` (reto de relacionar y minipausa educativa), `MenuPrincipal`, `EscaladoPixel`, `OpcionesVolumen`, `SonidoBoton` |
| `Pruebas` | `PruebaNivel1`, `PruebaNivel2`, `PruebaLlorona` y `PruebaPrologo`: pruebas automáticas en Play Mode, solo en el Editor |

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

## Nivel 2: El Monte de los Nahuales

Juan cruza el cerro hasta el pueblo (GDD 4.3). La regla dominante es **la luz**: el monte es más oscuro que el río, pero
La Lechuza caza la luz del farol. Al terminar el Nivel 1, «Continuar» carga este nivel.

- **La Lechuza:** vuela en círculos. Si ve el farol encendido a menos de 10 u, chilla (alerta) y, si la luz sigue, se
  lanza en picada en línea recta y vuelve a lo alto. Con el farol apagado, escondido o en la luz de un altar no lo ve.
- **El Nahual:** un perro negro idéntico a Hachi, pero sin el paliacate rojo ni su brillo de espíritu, que imita su
  ladrido. Si Juan se le acerca, se revela y lo persigue; lo huele aunque esté escondido. Huye de la luz de los altares.
  El copal lo aturde un momento; Hachi le ladra (y lo aturde) solo cuando ya está por alcanzar a Juan, así que la
  persecución se ve. En la persecución final aparece 6,5 u detrás de Juan, dentro de la cámara, con un resplandor rojo.
- **Momento clave:** en la neblina Hachi se adelanta y se pierde. Arriba espera el verdadero (con el paliacate y el
  recuerdo del paliacate) y abajo el falso. Al final, el Nahual vuelve y persigue a Juan hasta las luces del pueblo.
- **Ofrendas apagadas (retos de relacionar):** tres ofrendas cierran el paso con neblina espesa. Con E se abre el reto:
  a la izquierda los conceptos y a la derecha las respuestas revueltas. Se relaciona en cualquier orden: W/S mueven la
  selección, E toma el concepto y pasa a las respuestas, E otra vez relaciona; A/D cambian de columna. Hay que hacerlo
  antes de que se consuma la veladora (se aviva con cada acierto). Un error o el tiempo agotado abren una **minipausa educativa** (el juego se detiene) que explica
  la respuesta correcta y dice con qué concepto iba la elegida; cada fallo cuesta 8 s de petróleo. Encendida, la
  ofrenda guarda la partida, cura y disipa la neblina.

| Ofrenda | Contenido | Parejas | Tiempo por pareja |
|---|---|---|---|
| 1 | Elementos de la ofrenda y su significado | 4 | 12 s |
| 2 | Elementos de la ofrenda y su significado | 5 | 10 s |
| 3 | Peligros del Entremedio y cómo enfrentarlos | 5 | 9 s |

**Más difícil que el Nivel 1:**
- La luz global baja de 0,52 a 0,42.
- Hay dos leyendas nuevas (4 Lechuzas, el Nahual dos veces) además de las Sombras.
- Solo hay 2 latas y cada fallo cuesta petróleo.
- Los retos dan cada vez menos tiempo y tienen más parejas.
- Termina con una persecución con una Lechuza vigilando el camino.

- **Mapa y retos:** `Assets/Niveles/Nivel2_Mapa.txt`, generado por `Tools/AssetGen/nivel2_mapa.py`. La leyenda de
  caracteres está al inicio del script y los textos de los retos al final (`RETOS`), así que se pueden cambiar sin tocar
  el código.
- **Reconstruir:** menú **Senda de Ánimas → Construir Nivel 2** (solo esta escena y sus prefabs).
- **Prueba:** `PruebaNivel2.Iniciar(carpeta)` recorre la Lechuza, los tres retos (aciertos, minipausa por error y por
  tiempo), la muerte y reaparición en una ofrenda, los dos perros (engaño y elección correcta), la persecución final y
  el resumen.

## Nivel 3: El Pueblo de la Fiesta Eterna

Juan atraviesa la kermés y la calle del pueblo hasta la cantina, donde el Charro Negro le ofrece la última copa.
Hay muchas Sombras y botellas por todas partes. Los recuerdos son el nacimiento de Rosita, el anillo empeñado y la
canción de cuna.

- **Ofrendas apagadas (retos de ordenar secuencias):** tres ofrendas cierran el paso con neblina espesa. Con E se abre
  el reto: a la izquierda los pasos revueltos y a la derecha la secuencia que se va armando. W/S eligen el paso que
  sigue y E lo coloca. **No hay temporizador:** el mundo se detiene mientras Juan piensa y equivocarse no cuesta nada.
  Si un paso no puede ir donde se puso, la retroalimentación explica qué lo hace posible (su causa o requisito); al
  segundo intento fallido en el mismo lugar da una pista más clara. Al terminar se muestra la cadena completa y lo que
  enseña.
- **El tiempo** se registra solo como dato informativo en el resumen del fin del nivel (tiempo total y tiempo
  ordenando secuencias).
- **El Charro Negro:** en la barra ofrece la última copa (`CharroOferta` + `OfertaUI`). Aceptarla basta con una
  pulsación y lleva al final **Fiesta eterna**. Rechazarla exige mantener E: 1 s con Voluntad 100 y hasta 4 s con
  Voluntad 0, mientras la mano tiembla. Si la rechaza, el Charro vuelve a caballo (`CharroJinete`) y lo persigue hasta
  el Puente del Alba. Es una secuencia guiada: va a 4,6 u/s (Juan corre a 5,5) y correr no agota la estamina. Si lo
  alcanza, Juan reaparece en el altar de afuera y la persecución se repite. Al cruzar el puente: final **Amanecer**.

| Ofrenda | Tipo de secuencia | Pasos |
|---|---|---|
| 1. La siembra del maíz | Proceso (cada paso prepara el siguiente) | 4 |
| 2. La cadena de la copa | Causas y efectos | 5 |
| 3. El camino de regreso | Proceso para dejar el vicio | 6 |

- **Mapa y secuencias:** `Assets/Niveles/Nivel3_Mapa.txt`, generado por `Tools/AssetGen/nivel3_mapa.py`. La leyenda
  está al inicio del script y las secuencias al final (`SECUENCIAS`, en el orden correcto, cada paso con su «porqué»).
- **Reconstruir:** menú **Senda de Ánimas → Construir Nivel 3**.
- **Prueba:** `PruebaNivel3.Iniciar(carpeta)` (secuencias, oferta rechazada, persecución y final bueno) y
  `PruebaNivel3.IniciarFinalMalo()` (aceptar la copa).

## Prólogo: La casa vacía

Es la primera escena del juego («Nueva partida» empieza aquí). Narra la historia del GDD (2.1): Juan despierta solo en su casa, examina la mesa, el reloj detenido, el cuadro y la ventana, y sale al rancho vacío. Ahí se reencuentra con Hachi, ve a la primera Sombra, encuentra un altar y el recuerdo de su boda, y llega al río. Al terminar se guarda la partida y se carga el Nivel 1.

- **Mapa:** `Assets/Niveles/Prologo_Mapa.txt`, generado por `Tools/AssetGen/prologo_mapa.py`. La leyenda de caracteres está al inicio del script.
- **Guion:** `Assets/Scripts/Prologo/PrologoDirector.cs` contiene los diálogos, la narración, la música y los eventos (`ladrido`, `hachi`, `sombra`, `altar`, `final`). Los objetos de la casa usan `Inspeccionable` y la puerta usa `PuertaPrologo`.
- **Diálogos:** `DialogoUI` muestra los cuadros de diálogo con nombre, la narración sobre negro y las tarjetas de título. E o ESPACIO avanzan.
- **Reconstruir:** menú **Senda de Ánimas → Construir menú y Nivel 1**; el mismo paso construye también el prólogo.

## Versión para Android (APK)

- **Requisitos:** módulo **Android Build Support** de Unity 6000.6.0f1 con OpenJDK y Android SDK & NDK Tools (Unity Hub → Installs → ⚙ → Add modules).
- **Compilar:** menú **Senda de Ánimas → Compilar APK (Android)**. Hace tres pasos y deja el APK en `Builds/Android/SendaDeAnimas.apk` (carpeta ignorada por git) y el resumen en `Builds/Android/resultado.txt`:
  1. **Construir controles táctiles:** genera `Assets/Resources/ControlesTactiles.prefab` y la flecha `Assets/Sprites/UI/Tactil_Flecha.png`.
  2. **Configurar Android:**
     - paquete `com.sendadeanimas.juego`, IL2CPP y ARM64;
     - pantalla solo horizontal, sin dibujar bajo la cámara frontal;
     - ícono `Assets/Iconos/Icono_SendaDeAnimas.png`, recortado de la portada.
  3. Cambia la plataforma a Android si hace falta y compila un APK (no AAB) para instalarlo directo en el celular.
- **Controles táctiles:** `ControlesTactiles` (en `Assets/Scripts/UI`) se crea solo en celulares (`Application.isMobilePlatform`).
  - Cada botón es un `OnScreenButton` del Input System que «presiona» la misma tecla que el teclado (flechas, Espacio, E, Shift, C, F, Q, R, Esc), así que el resto del juego no cambia.
  - Distribución: cruceta a la izquierda; Saltar, Usar (E), Correr y Agacharse a la derecha; Farol, Copal y Hachi arriba a la derecha, y la pausa (II) en la esquina.
  - En el menú principal los botones se ocultan, porque ahí se toca directamente.
  - En los retos, las secuencias y la oferta del Charro solo quedan la cruceta, E y la pausa.
  - Las ayudas en pantalla usan `ControlesTactiles.T(teclado, tactil)` y `HUD.NombreTecla` para nombrar el botón táctil («toca COPAL») en lugar de la tecla.
  - La pantalla no se apaga durante la partida.
- **Probar en el Editor:** `ControlesTactiles.Forzar = true` muestra los botones en PC. La prueba `PruebaTactil.Iniciar(carpeta)` los toca uno por uno en el Nivel 1 (17 comprobaciones).

## Pruebas automáticas (solo en el Editor)

Se lanzan en Play Mode desde la escena correspondiente. Como Play empieza siempre en el menú principal (menú
**Senda de Ánimas → Play empieza en el menú principal**, activado por defecto), antes de una prueba hay que desactivar esa
opción o poner `InicioEnMenu.JugarEscenaAbierta = true`, y al terminar volver a dejarla en `false`.

- `PruebaNivel1.Iniciar(carpeta)`: recorre las mecánicas del Nivel 1 (35 comprobaciones) y guarda capturas.
- `PruebaLlorona.Iniciar()`: revisa la visión de La Llorona (de frente, a su altura y la luz del farol), la muerte en tierra y en el agua, el escondite bajo el agua y el copal inicial.
- `PruebaPrologo.Iniciar(carpeta)`: juega el prólogo completo pulsando E en los diálogos y comprueba que al final se carga el Nivel 1.
- `PruebaNivel2.Iniciar(carpeta)`: recorre el Nivel 2 (ver arriba) y guarda capturas.
- `PruebaNivel3.Iniciar(carpeta)` e `IniciarFinalMalo()`: recorren el Nivel 3 y sus dos finales (ver arriba).
- `PruebaTactil.Iniciar(carpeta)`: en el Nivel 1, muestra los controles táctiles, revisa que no se encimen ni se salgan de la pantalla y los toca para mover, correr, agacharse, saltar, usar el farol y pausar.
- `TecladoPrueba.Obtener()`: teclado virtual compartido por las pruebas. Funciona aunque el Editor no tenga el foco: si Unity desactivó el dispositivo al perder el foco, lo vuelve a crear.
- Las pruebas esperan condiciones del juego (por ejemplo, «Hachi ya sigue a Juan» o «se cargó el Nivel 1») y no tiempos fijos, porque el guion corre en tiempo de juego y el Editor en segundo plano puede ir lento.
