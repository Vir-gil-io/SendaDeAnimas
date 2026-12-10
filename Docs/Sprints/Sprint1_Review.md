# Sprint 1 — Prototipo jugable · Sprint Review y retrospectiva (T08)

| | |
|---|---|
| **Fechas planeadas** | 21 sep – 4 oct 2026 (GDD 3.2) |
| **Fechas reales del trabajo** | 14 oct (repositorio) y 25 nov – 3 dic 2026 (código y assets) |
| **Objetivo** | Prototipo jugable |
| **Entregable planeado** | Nivel de prueba con movimiento, farol, escondites y Hachi |
| **Responsable** | Gilberto (Vir-gil-io), Scrum Master |

## 1. Incremento revisado

| Tarea | Estado al cierre | Evidencia |
|---|---|---|
| T01 · Proyecto Unity 2D (URP) y repositorio con Git LFS | Terminada | #1 |
| T02 · Tablero Scrum y product backlog | Terminada | #2, GitHub Projects «Senda de Ánimas — Tablero Scrum» |
| A01 · Sprites de Juan y Hachi con animaciones | Terminada | #3, PR #40 |
| T03 · Movimiento: caminar, correr, agacharse y saltar | Terminada | #4, PR #41 |
| T04 · Nivel de prueba en greybox | **Pendiente → se movió al cierre del Sprint 4** | #5 |
| T05 · Farol: luz 2D, combustible y latas | Terminada | #6, PR #41 |
| T06 · Interacción y escondites | Terminada | #7, PR #41 |
| T07 · Hachi: seguimiento y orden de esperar | Terminada | #8, PR #41 |

**Qué faltó y a dónde se movió.** El nivel de prueba en greybox (T04) no se construyó en este sprint: las mecánicas se
probaron directamente en el Prólogo y el Nivel 1 con pruebas automáticas en Play Mode (`PruebaNivel1`, `PruebaPrologo`).
Se movió al cierre del Sprint 4, donde se construyó la escena `NivelPrueba_Greybox` con su prueba automática.

## 2. Prueba del incremento en WebGL

El prototipo (movimiento, farol, escondites y Hachi) se probó en la demo de WebGL del Prólogo y el Nivel 1, compilada al
cierre del proyecto. En una laptop de gama media (i7-8650U con gráficos Intel UHD 620), Firefox dio 49.2 FPS de
promedio jugando el Prólogo y 39.4 en el segundo más lento: **cumple la meta de 30 FPS**. Detalle y método en
[`Docs/Pruebas/RendimientoWebGL.md`](../Pruebas/RendimientoWebGL.md).

## 3. Retrospectiva

> Borrador elaborado a partir del historial del repositorio y del tablero. Gilberto debe revisarlo y ajustarlo con su
> propia experiencia antes de presentarlo.

| Qué funcionó | Qué mejorar | Acción para el siguiente sprint |
|---|---|---|
| Generar el pixel art y el audio por código (`Tools/AssetGen`) evitó depender de assets con licencia y mantuvo un estilo uniforme. | El trabajo empezó casi dos meses después de la fecha planeada por la carga de las demás materias. | Replanificar con fechas reales y priorizar las mecánicas núcleo del Nivel 1. |
| Las mecánicas base (movimiento, farol, escondites y Hachi) quedaron funcionando juntas en el primer incremento. | El nivel de prueba en greybox se omitió y las mecánicas se probaron en los niveles reales. | Mantener pruebas automáticas por nivel y construir el greybox antes del cierre del proyecto. |
| El tablero de GitHub Projects con una issue por tarea facilitó ver el avance. | Las tareas se cerraron en bloque al final y no al terminar cada una. | Mover cada tarea a Terminado en cuanto cumpla la definición de terminado. |

## 4. Entrada de devlog (borrador para itch.io)

> **Devlog 1 · El prototipo de Senda de Ánimas**
>
> Juan ya camina, corre, se agacha y salta por el Entremedio con su farol de petróleo, que ilumina pero se gasta y atrae a
> las leyendas. Puede esconderse en el carrizal y Hachi, el espíritu de su perro, lo sigue y espera cuando se lo pide.
> Todo el arte y el sonido del juego se generan por código. Siguiente paso: el Prólogo y el Nivel 1 con La Llorona.
