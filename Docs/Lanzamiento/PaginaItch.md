# Página de itch.io · Senda de Ánimas (T23 y T28)

Texto y configuración listos para copiar en **itch.io → Dashboard → Edit game**. Sigue el GDD 6.1 y 6.2.

## 1. Configuración

| Campo | Valor |
|---|---|
| Title | Senda de Ánimas |
| Project URL | https://vir-gil-io.itch.io/senda-de-animas |
| Short description or tagline | Un survival horror 2D sobre las leyendas de México, un perro fiel y el camino de regreso a casa. |
| Classification | Games |
| Kind of project | HTML (para que la versión web se juegue en la página) |
| Release status | Released (versión 1.0) · Demo: In development |
| Pricing | No payments → cambiar a **Donate** con «paga lo que quieras», precio sugerido $0 (GDD 6.1) |
| Genre | Survival |
| Tags | horror, survival-horror, 2d, pixel-art, mexico, folklore, atmospheric, singleplayer |
| Embed options | 960 × 540 px · Mobile friendly: no · Fullscreen button: sí · Automatically start on page load: no |
| Content warning (Age restrictions) | Marcar contenido para mayores: terror, muerte y consumo de alcohol |

## 2. Archivos para subir

| Archivo | Ubicación local | Opción en itch.io |
|---|---|---|
| `SendaDeAnimas_WebGL.zip` | `Downloads\Builds\WebGL` | **This file will be played in the browser** |
| `SendaDeAnimas_Windows.zip` | `Downloads\Builds\Windows` | Windows |
| `SendaDeAnimas.apk` | `SendaDeAnimas\Builds\Android` | Android |
| `SendaDeAnimas_Demo_WebGL.zip` | `Downloads\Builds\WebGL_Demo` | Solo para la página de la demo (opcional) |

## 3. Descripción (pegar en «Description»)

---

**Despertó, y no había nadie.**

Juan, un campesino que bebe de más, despierta en el **Entremedio**, un limbo entre la vida y la muerte inspirado en el
Mictlán. Guiado por el espíritu de **Hachi**, su perro fallecido, debe recuperar los recuerdos de su esposa Lupe y su
hija Rosita y escapar de las leyendas más temidas de México antes de perder para siempre el camino de regreso a casa.

No tienes armas. Sobrevives escondiéndote, administrando la luz de tu farol, escuchando a tu alrededor y confiando en
Hachi.

### Los tres pilares

- **El miedo se escucha.** El lamento de La Llorona indica de dónde viene, los grillos se callan antes del peligro y
  tus propios pasos pueden delatarte.
- **Nunca estás solo.** Hachi ve lo que Juan no puede ver: gruñe hacia las Sombras, ladra para revelarlas y te guía
  hacia los recuerdos.
- **El peor enemigo está dentro.** Las botellas ofrecen alivio inmediato a cambio de consecuencias. Cada trago cuenta,
  y al final el Charro Negro te ofrecerá la última copa.

### Contenido

- Un prólogo y tres niveles: El Río de las Lágrimas, El Monte de los Nahuales y El Pueblo de la Fiesta Eterna.
- Cinco leyendas: La Llorona, La Lechuza, el Nahual, el Charro Negro y las Sombras.
- Ofrendas con retos de relacionar y secuencias de causa y efecto.
- Dos finales según tu Voluntad y tus decisiones.
- Duración: de 30 a 45 minutos.

### Controles

| Acción | Teclado | Control | Android |
|---|---|---|---|
| Moverse | A / D o ← / → | Stick izquierdo | ◄ / ► |
| Mirar / elegir | W / S | Stick izquierdo | ▲ / ▼ |
| Correr | Shift (mantener) | RT / R2 | Correr |
| Agacharse | C | B / Círculo | Agach. |
| Saltar | Espacio | A / Cruz | Saltar |
| Interactuar / esconderse | E (mantener: contener la respiración) | X / Cuadrado | E |
| Farol | F | Y / Triángulo | Farol |
| Copal | Q | LB / L1 | Copal |
| Hachi: «¡ven!» / «¡quieto!» | R | RB / R1 | Hachi |
| Pausa | Esc | Start | II |

Se recomienda jugar con audífonos y en un lugar con poca luz.

### ⚠ Advertencia de contenido

Senda de Ánimas contiene escenas de terror, muerte y consumo de alcohol como tema central. Se recomienda para mayores
de 16 años. Es una historia sobre las adicciones y sobre volver con la familia.

Si tú o alguien cercano necesita ayuda, llama a la **Línea de la Vida: 800 911 2000** (gratuita, confidencial y
disponible las 24 horas).

### Créditos

- Diseño, programación, arte y audio: **Gilberto Fabián Correa González** (Vir-gil-io).
- Todo el pixel art, la fuente Senda Pixel, la música y los efectos de sonido se generaron desde cero por código; el
  juego no usa assets de terceros.
- Hecho con Unity 6 como proyecto de la materia Creación de Videojuegos, Universidad Tecnológica del Norte de
  Guanajuato (UTNG), grupo GIDS6101.
- Código fuente: https://github.com/Vir-gil-io/SendaDeAnimas

---

## 4. Imágenes y video

| Elemento | Archivo |
|---|---|
| Cover image (630 × 500) | `Docs/Lanzamiento/Medios/portada_630x500.png` |
| Screenshots (5, una por capítulo) | `Docs/Lanzamiento/Medios/captura_*.png` |
| GIF de Hachi revelando Sombras | `Docs/Lanzamiento/Medios/hachi_sombras.gif` |
| Trailer (45 s) | `Docs/Lanzamiento/Medios/Trailer_SendaDeAnimas.mp4`: subirlo a YouTube y pegar el enlace en «Gameplay video or trailer» |

## 5. Página de la demo (T23)

Si se publica la demo por separado (por ejemplo, `senda-de-animas-demo`), usar la misma descripción con este primer
párrafo y subir solo `SendaDeAnimas_Demo_WebGL.zip` como jugable en el navegador:

> **Demo: Prólogo y Nivel 1.** Juega el comienzo de Senda de Ánimas: la casa vacía, el reencuentro con
> Hachi y El Río de las Lágrimas, donde La Llorona escucha cada paso en el agua.

## 6. Devlogs

Los borradores de cada entrada están al final de cada revisión de sprint en `Docs/Sprints/`. Se publican en
**itch.io → Dashboard → Devlog → Create new post**.
