# Sprint 2 — Mecánicas núcleo · Sprint Review y retrospectiva (T15)

| | |
|---|---|
| **Fechas planeadas** | 5 – 18 oct 2026 (GDD 3.2) |
| **Fechas reales del trabajo** | 30 nov – 8 dic 2026 |
| **Objetivo** | Mecánicas núcleo |
| **Entregable planeado** | Prólogo y Nivel 1 completos con La Llorona |
| **Responsable** | Gilberto (Vir-gil-io), Scrum Master |

## 1. Incremento revisado

| Tarea | Estado al cierre | Evidencia |
|---|---|---|
| T09 · Sombras invisibles y ladrido de Hachi | Terminada | #10, PR #41 |
| T10 · Sistema de ruido e IA de La Llorona | Terminada | #11, PR #41 |
| T11 · Recuerdos, Voluntad y botellas de tentación | Terminada | #12, PR #41 |
| A04 · Copal para aturdir a las leyendas | Terminada | #13, PR #41 |
| T12 · Altares (guardado), salud y reaparición | Terminada | #14, PR #41 |
| A02 · Sprites de La Llorona y las Sombras | Terminada | #15, PR #40 |
| A05 · Fondos de parallax y postprocesado | Terminada | #16, PR #40 |
| T13 · Prólogo y Nivel 1 con tilesets definitivos | Terminada | #17, PR #41 y PR #42 |
| T14 · HUD mínimo y menú principal | Terminada | #18, PR #41 |

**Correcciones tras la revisión del Product Owner.** Al jugar el Nivel 1 se registraron 8 errores (#43 a #50: uno de
severidad alta, cuatro media y tres baja). Todos se corrigieron en el PR #51, entre ellos La Llorona que se quedaba
vigilando el escondite (#46, alta) y el resumen final que mostraba «Recuerdos recuperados: 3/2» (#43).

**Qué faltó.** Nada del alcance del sprint quedó pendiente.

## 2. Prueba del incremento en WebGL

El Prólogo y el Nivel 1 se probaron en la build de WebGL completa (9 dic 2026) y en la demo (10 dic 2026). En la
demo, Firefox dio 49.2 FPS de promedio jugando el Prólogo (mínimo 39.4) en una laptop de gama media: **cumple la meta de
30 FPS**. Detalle en [`Docs/Pruebas/RendimientoWebGL.md`](../Pruebas/RendimientoWebGL.md).

## 3. Retrospectiva

> Borrador elaborado a partir del historial del repositorio y del tablero. Gilberto debe revisarlo y ajustarlo con su
> propia experiencia antes de presentarlo.

| Qué funcionó | Qué mejorar | Acción para el siguiente sprint |
|---|---|---|
| Las pruebas automáticas en Play Mode del Prólogo y el Nivel 1 recorren cada mecánica y detectaron regresiones al corregir errores. | Varios errores de interfaz (estamina invisible, recarga del ladrido, resumen estático) solo se notaron al jugar el nivel completo. | Jugar el nivel de principio a fin antes de cerrar cada sprint, además de correr las pruebas. |
| Registrar cada error como issue `bug` con su severidad dejó claro qué corregir primero. | El ajuste fino de La Llorona (búsqueda en el escondite) tomó varias iteraciones. | Definir desde el diseño cuánto tiempo busca una leyenda y cuándo se rinde. |

## 4. Entrada de devlog (borrador para itch.io)

> **Devlog 2 · El Río de las Lágrimas**
>
> El Prólogo y el Nivel 1 ya se pueden jugar completos. Juan despierta en su casa vacía, se reencuentra con Hachi y
> baja al río, donde La Llorona escucha cada paso en el agua. Hay escondites, altares para guardar, recuerdos de su
> familia, botellas que tientan a Juan y Sombras que solo Hachi puede ver.
