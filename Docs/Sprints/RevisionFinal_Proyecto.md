# Review final y retrospectiva del proyecto (T29)

Revisión de la versión 1.0 de Senda de Ánimas contra el GDD (v2 de noviembre y v3 de diciembre de 2026).

## 1. Versión final contra el GDD

| Sección del GDD | Qué pide | En la versión 1.0 | Estado |
|---|---|---|---|
| 1.2 Plataforma | PC (Windows) y WebGL | Windows, WebGL y, además, Android con controles táctiles | Cumple y se amplió |
| 1.5 Pilares | El miedo se escucha · Nunca estás solo · El peor enemigo está dentro | Ruido con radios, lamento de La Llorona y grillos que se callan cuando una leyenda está cerca; Hachi revela Sombras; botellas y la copa del Charro | Cumple |
| 2.4 Mecánicas | Moverse, esconderse, farol, ruido, Hachi, recuerdos, tentación, copal, altares, salud | Todas implementadas y cubiertas por las pruebas automáticas de cada nivel | Cumple |
| 2.4 Mecánicas | — | Ofrendas con retos de relacionar (Nivel 2) y secuencias de causa y efecto (Nivel 3) | Agregado; documentado en el GDD v3 |
| 2.5 Controles | Teclado y control | Teclado, control Xbox/PlayStation y botones táctiles en Android | Cumple y se amplió |
| 2.6 Finales | Amanecer y Fiesta eterna según la copa; rechazar cuesta más con poca Voluntad | Ambos finales con ilustración; mantener E de 1 a 4 s según la Voluntad | Cumple |
| 2.8 Sonido | Pasos por superficie, lamento en estéreo, grillos, cantina distorsionada, canción de cuna | Todo sintetizado por código, con Audio Mixer de 6 volúmenes | Cumple |
| 3.4 Definición de terminado | Probar en WebGL, commit descriptivo, GDD al día | Cada nivel tiene prueba automática; el GDD v3 recoge los cambios | Cumple |
| 4.2 Nivel de prueba | Greybox con caminata, escondite, charco, lata, recuerdo, Sombra, enemigo que patrulla y altar | Escena `NivelPrueba_Greybox` con su prueba automática | Cumple (al cierre del proyecto) |
| 4.3 Niveles | Prólogo, tres niveles y epílogo en el Puente del Alba | Completos; el epílogo es la persecución final del Nivel 3 | Cumple |
| 4.6 Variables globales | `estadoSalud` se guarda | No se guarda: rezar o reaparecer deja a Juan sano | Cambió; documentado en el GDD v3 |
| 4.7 Assets | Propios, generados por código | 100 % generados por código, sin licencias de terceros | Cumple |
| 5.2 – 5.6 Pruebas | Sesiones con al menos tres testers externos y balance con sus datos | Revisiones internas del Product Owner (9 errores corregidos); sesiones externas pendientes | **Pendiente** |
| 6.1 Lanzamiento | Demo el 2 nov y versión 1.0 el 20 nov en itch.io | Builds listas el 9 y 10 de diciembre; publicación en itch.io a cargo de Gilberto | **Con retraso** |
| 6.3 Tráiler | 45 s según el guion | `Docs/Lanzamiento/Medios/Trailer_SendaDeAnimas.mp4`, con clips del juego y su audio; el cierre dice «Gratis en itch.io» porque la fecha del 20 de noviembre ya pasó | Cumple; falta subirlo a YouTube |
| 6.4 Promoción | Reels semanales, comunidades, presentación y devlogs | Material preparado en `Docs/Lanzamiento`; publicación a cargo de Gilberto | **Pendiente** |
| 6.5 Responsabilidad social | Advertencia de contenido y Línea de la Vida | Al inicio y en los créditos | Cumple |

## 2. Métricas del proyecto

| Métrica | Valor |
|---|---|
| Tareas del backlog | 39 (29 técnicas y 10 adicionales) |
| Errores registrados y corregidos | 9 (#43 – #50 y #56): 2 de severidad alta, 4 media y 3 baja |
| Pull requests integrados | PR #40 a PR #55 |
| Pruebas automáticas en Play Mode | Prólogo, Niveles 1 a 3, final malo, controles táctiles y nivel greybox |
| Builds | Windows, WebGL, Android y demo WebGL |

## 3. Retrospectiva del proyecto

> Borrador elaborado a partir del historial del repositorio y del tablero. Gilberto debe revisarlo y ajustarlo con su
> propia experiencia antes de presentarlo.

**Qué funcionó**

- Generar todo el arte y el audio por código permitió un desarrollo individual sin depender de licencias y con un estilo
  uniforme.
- Las pruebas automáticas por nivel detectaron regresiones en cada corrección y permitieron cambiar sistemas compartidos
  (HUD, guardado, Juego) con confianza.
- Reutilizar los sistemas del Nivel 1 aceleró la construcción de los niveles 2 y 3.
- Registrar cada error como issue con severidad dio un orden claro para corregir.

**Qué mejorar**

- El calendario: el trabajo real empezó a finales de noviembre, casi dos meses después de lo planeado, y las fechas de
  la demo y de la versión 1.0 no se cumplieron.
- Las tareas se cerraban en bloque en lugar de al terminar cada una, así que el tablero no reflejaba el avance diario.
- Las pruebas con testers externos debieron hacerse antes de cerrar el contenido, para ajustar el balance con datos.
- Una prueba que solo revisaba el estado interno dejó pasar un error visual en los finales (#56).

**Qué haría distinto en el siguiente proyecto**

- Planear sprints con la capacidad real y revisar el tablero al final de cada sesión de trabajo.
- Publicar una build en cuanto exista algo jugable y probarla con otras personas desde el primer sprint.
- Escribir las pruebas desde lo que ve el jugador.

## 4. Entrada final de devlog (borrador para itch.io)

> **Devlog final · Senda de Ánimas 1.0**
>
> Senda de Ánimas está completo: un prólogo, tres niveles, cinco leyendas, ofrendas con retos y dos finales, en Windows,
> navegador y Android. Gracias a quienes lo jugaron y dejaron comentarios. Si este juego te hizo pensar en alguien que
> necesita ayuda con el alcohol, la Línea de la Vida atiende gratis las 24 horas: 800 911 2000.
