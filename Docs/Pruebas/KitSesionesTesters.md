# Kit para las sesiones con testers externos (T24)

Procedimiento del GDD 5.1 a 5.3 listo para aplicar. **Las tablas se llenan solo con lo que pase en las sesiones reales**
(la rúbrica evalúa evidencia real de pruebas).

## 1. Antes de la sesión

- [ ] Al menos **tres compañeros que no forman parte del proyecto**.
- [ ] Laptop con la versión de Windows o la web abierta en el menú principal, con audífonos.
- [ ] Una partida nueva para cada tester (**Nueva partida**).
- [ ] Una copia impresa o digital de la hoja de observación (sección 3) por tester.
- [ ] El enlace al formulario de Google Forms (sección 4).

## 2. Durante la sesión (protocolo del GDD 5.2)

1. Explicar solo esto: «Es un juego de terror; juega como quieras. Piensa en voz alta: di lo que ves, lo que crees que
   debes hacer y lo que sientes».
2. **No dar instrucciones** ni ayudar, aunque el tester se atore. Si pregunta, responder: «¿Tú qué crees?».
3. Anotar cada error **en cuanto ocurre**, con lo que hacía el jugador.
4. Registrar por observación las muertes por zona, el tiempo por nivel, los recuerdos encontrados y los tragos aceptados.
5. Anotar también lo positivo: dónde se asustó, se rió o comentó algo que le gustó.
6. Al terminar, pedirle que conteste el formulario.

## 3. Hoja de observación (una por tester)

**Tester:** ______________________ **Fecha:** ____________ **Versión:** Windows / Web / Android

| Nivel | Hora de inicio | Hora de fin | Muertes (dónde y por qué) | Recuerdos encontrados | Tragos aceptados |
|---|---|---|---|---|---|
| Prólogo | | | | | |
| Nivel 1 | | | | | |
| Nivel 2 | | | | | |
| Nivel 3 | | | | | |

**Final obtenido:** Amanecer / Fiesta eterna / no terminó

**Errores observados**

| Hora | Nivel | Qué hacía el jugador | Error observado | Severidad (C / A / M / B) |
|---|---|---|---|---|
| | | | | |
| | | | | |

Severidad (GDD 5.3): **Crítica**, bloquea el avance o cierra el juego · **Alta**, afecta una mecánica principal ·
**Media**, molesta, pero hay forma de continuar · **Baja**, detalle visual o de texto.

**Comentarios en voz alta y momentos destacados**

_____________________________________________________________________________________________

## 4. Formulario de Google Forms (GDD 5.3)

Crear en https://forms.google.com un formulario llamado **«Senda de Ánimas · Retroalimentación»** con estas preguntas:

| # | Pregunta | Tipo |
|---|---|---|
| 1 | Nombre o alias | Respuesta corta |
| 2 | ¿Qué tanto miedo sentiste? | Escala lineal 1 (nada) – 5 (mucho) |
| 3 | ¿Qué tan claro era lo que debías hacer? | Escala lineal 1 (nada claro) – 5 (muy claro) |
| 4 | ¿Qué tan difícil te pareció? | Escala lineal 1 (muy fácil) – 5 (muy difícil) |
| 5 | ¿Qué tanto te importó la historia de Juan y Hachi? | Escala lineal 1 (nada) – 5 (mucho) |
| 6 | ¿Recomendarías el juego? | Escala lineal 1 (no) – 5 (sí, sin duda) |
| 7 | ¿Cuál fue el momento que más te gustó? | Párrafo |
| 8 | ¿Cuál fue el momento más aterrador? | Párrafo |
| 9 | ¿En qué momento te frustraste? | Párrafo |
| 10 | ¿Qué cambiarías? | Párrafo |

En **Respuestas → Vincular con Hojas de cálculo** se obtiene la tabla con todas las respuestas.

## 5. Después de las sesiones

1. Registrar cada error como issue `bug` con su etiqueta de severidad y mencionar «Encontrado en la sesión con
   <tester>. Relacionado con #31».
2. Llenar la tabla **5.4** (errores) y **5.5** (retroalimentación) del GDD con las hojas y el formulario.
3. Con esos datos, aplicar los criterios de la tabla **5.6** para el balance (T26, #33). Si un criterio no se cumple, el
   valor se queda igual y se anota «sin cambio: el criterio no se cumplió».
4. Corregir los errores críticos y altos (T25, #32) y volver a compilar.
