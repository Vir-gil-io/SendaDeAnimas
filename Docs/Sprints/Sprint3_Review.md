# Sprint 3 — Contenido completo · Sprint Review y retrospectiva (T22)

| | |
|---|---|
| **Fechas planeadas** | 19 oct – 1 nov 2026 (GDD 3.2) |
| **Fechas reales del trabajo** | 30 nov – 10 dic 2026 |
| **Objetivo** | Contenido completo |
| **Entregable planeado** | Niveles 2 y 3, audio, finales y build de demo |
| **Responsable** | Gilberto (Vir-gil-io), Scrum Master |

## 1. Incremento revisado

| Tarea | Estado al cierre | Evidencia |
|---|---|---|
| T16 · IA de La Lechuza y del Nahual | Terminada | #20, PR #52 |
| A03 · Sprites de La Lechuza, el Nahual y el Charro Negro | Terminada | #21, PR #40 |
| T17 · Nivel 2: El Monte de los Nahuales | Terminada | #22, PR #52 |
| T18 · Nivel 3 y Charro Negro | Terminada | #23, PR #53 |
| T19 · Audio: ambiente, voces de leyendas y música | Terminada | #24, PR #40 y PR #41 |
| T20 · Escenas de recuerdo y dos finales | Terminada | #25, PR #53 |
| A06 · Pausa, opciones, galería y créditos | Terminada | #26, PR #41 |
| A07 · Advertencia de contenido y Línea de la Vida | Terminada | #27, PR #41 |
| T21 · Build de demo (Prólogo y Nivel 1) para WebGL | Terminada al cierre del Sprint 4 | #28 |

**Alcance agregado.** Además de lo planeado, el Nivel 2 incluye retos de relacionar y el Nivel 3 secuencias lógicas de
causa y efecto, y se agregó una versión para Android con controles táctiles (PR #54).

**Qué faltó y a dónde se movió.** La build de demo (T21) se compiló al cierre del Sprint 4, ya con el contenido
completo. No llegó al Día de Muertos (2 nov) porque el trabajo real del sprint empezó a finales de noviembre.

## 2. Prueba del incremento y de la demo en WebGL

- **Build completa de WebGL** (9 dic 2026): 31 MB, 0 errores; carga en el navegador hasta la advertencia de contenido sin
  errores en consola. Los cuatro capítulos se probaron también en las builds de Windows y Android.
- **Demo de WebGL** (Prólogo y Nivel 1, 10 dic 2026): Firefox 161, 49.2 FPS de promedio jugando el Prólogo y 39.4 de
  mínimo; Edge 158, 60 FPS en la carga y la pantalla de advertencia. **Cumple la meta de 30 FPS.** Detalle en
  [`Docs/Pruebas/RendimientoWebGL.md`](../Pruebas/RendimientoWebGL.md).

## 3. Retrospectiva

> Borrador elaborado a partir del historial del repositorio y del tablero. Gilberto debe revisarlo y ajustarlo con su
> propia experiencia antes de presentarlo.

| Qué funcionó | Qué mejorar | Acción para el siguiente sprint |
|---|---|---|
| Reutilizar los sistemas del Nivel 1 (ruido, escondites, altares, HUD) permitió construir los niveles 2 y 3 en pocos días. | La fecha de la demo (2 nov) se perdió por el retraso acumulado desde el Sprint 1. | Fijar fechas de lanzamiento realistas y publicar en cuanto haya una build estable. |
| Las ofrendas con retos de relacionar y de secuencias agregaron un objetivo de aprendizaje claro. | Un error visual en los finales (pantalla negra, #56) llegó a las builds porque la prueba solo revisaba que el panel estuviera activo. | Que las pruebas revisen lo que el jugador ve, no solo el estado interno. |
| El audio sintetizado cubre pasos por superficie, voces de las leyendas y música adaptativa sin licencias externas. | La versión para Android se agregó fuera del plan original. | Registrar en el tablero el trabajo nuevo antes de empezarlo. |

## 4. Entrada de devlog (borrador para itch.io)

> **Devlog 3 · El contenido completo**
>
> Senda de Ánimas ya tiene sus tres niveles. En El Monte de los Nahuales, La Lechuza persigue la luz del farol y el
> Nahual se hace pasar por Hachi. En El Pueblo de la Fiesta Eterna, el Charro Negro le ofrece a Juan la última copa:
> rechazarla o aceptarla decide uno de los dos finales. También llega la versión para Android.
