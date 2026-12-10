# Rendimiento de la demo WebGL (T21)

Demo de WebGL con el Prólogo y el Nivel 1, compilada el 10 de diciembre de 2026 (menú **Senda de Ánimas → Compilar demo
Web**, 3 escenas, 30.9 MB, 0 errores). Se sirvió en local y se midieron los FPS reales de cada segundo con
`requestAnimationFrame`, que en WebGL marca el ritmo al que Unity dibuja cada cuadro.

**Equipo:** HP EliteBook 830 G5 de 2018 (Intel Core i7-8650U, gráficos integrados Intel UHD 620, 16 GB de RAM, pantalla
de 1920 × 1080 a 60 Hz). Es una laptop de gama media con gráficos integrados.

| Navegador | Qué se midió | Muestras (s) | FPS promedio | FPS mínimo | 5 % más bajo |
|---|---|---|---|---|---|
| Firefox 161 | Menú principal | 12 | 60.1 | 60.0 | 60.0 |
| Firefox 161 | Prólogo jugando (narración, casa y caminata) | 191 | 49.2 | 39.4 | 44.3 |
| Edge 158 (Chromium) | Carga y pantalla de advertencia de contenido | 241 | 60.1 | 59.9 | 60.0 |

**Resultado:** cumple la meta de al menos 30 FPS. En el Prólogo, el segundo más lento dio 39.4 FPS.

**Qué falta:** en Edge la página cargó y corrió a 60 FPS, pero no se llegó a jugar porque un aviso de inicio de sesión
de Edge tomó el foco del teclado. Conviene jugar unos minutos el Nivel 1 en Edge o Chrome antes de publicar la demo.
