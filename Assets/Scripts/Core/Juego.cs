using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace SendaDeAnimas
{
    /// <summary>
    /// Director del nivel: música adaptativa, postproceso, muerte y reaparición en el último altar,
    /// recuerdos, pausa y fin del nivel.
    /// </summary>
    public class Juego : MonoBehaviour
    {
        public static Juego I { get; private set; }
        public static bool Pausado { get; private set; }

        [Header("Escena")]
        public string nombreNivel = "El Río de las Lágrimas";
        public Altar altarInicial;
        public HUD Hud;
        public CamaraSeguimiento camara;

        [Header("Postproceso")]
        public Volume volumenHerido, volumenEbrio, volumenRecuerdo;

        [Header("Fin del nivel")]
        [Tooltip("Solo de respaldo: al empezar se cuentan los recuerdos que hay en la escena.")]
        public int totalRecuerdos = 2;
        public int numeroNivel = 1;
        [TextArea] public string textoFinal = "Juan llega al viejo molino. Más allá, el monte espera...";
        [Tooltip("Escena que carga «Continuar» al terminar (vacío: este es el último nivel disponible).")]
        public string siguienteEscena = "";

        [Header("Comportamiento de la escena")]
        [Tooltip("Música del Entremedio y ambiente de río al empezar (el prólogo lo maneja su guion).")]
        public bool audioPorDefecto = true;
        [Tooltip("Cambiar a tensión o persecución según La Llorona.")]
        public bool musicaAdaptativa = true;
        public bool mostrarNombreAlInicio = true;
        [Tooltip("Ambiente al empezar (vacío: río, grillos y viento).")]
        public AudioClip[] ambienteEscena = new AudioClip[0];
        [Tooltip("Petróleo mínimo del farol al entrar al nivel (s).")]
        public float combustibleMinimo = 0f;
        [Tooltip("Música de calma del nivel (vacío: la del Entremedio).")]
        public AudioClip musicaCalma;
        [Tooltip("Mostrar en el resumen final el tiempo jugado (solo como dato informativo).")]
        public bool mostrarTiempo;
        [Tooltip("Nombre de los aciertos en el resumen («Parejas», «Pasos»...).")]
        public string nombreAciertos = "Parejas";

        [Header("Finales (último nivel)")]
        [Tooltip("Llegar a la meta lleva al final bueno; aceptar la copa del Charro, al malo.")]
        public bool conFinales;
        [Tooltip("Nivel de prueba (greybox): empieza con una partida nueva y no guarda nada.")]
        public bool nivelDePrueba;
        public Sprite ilustracionFinalBueno, ilustracionFinalMalo;
        public string tituloFinalBueno = "Amanecer", tituloFinalMalo = "Fiesta eterna";
        [TextArea] public string textoFinalBueno, textoFinalMalo;

        Altar _ultimoAltar;
        Vector3 _puntoReaparicion;
        float _pesoHerido, _pesoEbrio, _pesoRecuerdo, _ebrioHasta;
        bool _secuencia;
        int _amenazaPrevia = -1;
        Recogible[] _objetosNivel = new Recogible[0];

        void Awake()
        {
            I = this;
            DatosPartida.SinGuardar = nivelDePrueba;
            if (nivelDePrueba) DatosPartida.Nueva();
            Pausado = false;
            Time.timeScale = 1f;
            Physics2D.IgnoreLayerCollision(LayerMask.NameToLayer("Jugador"), LayerMask.NameToLayer("Hachi"), true);
        }

        void OnDestroy()
        {
            if (I != this) return;
            I = null; Pausado = false; Time.timeScale = 1f;
            DatosPartida.SinGuardar = false;
            if (AudioJuego.HayInstancia) AudioJuego.I.AcallarEscena(false);
        }

        void Start()
        {
            var d = DatosPartida.Actual;
            d.escena = SceneManager.GetActiveScene().name;
            d.IniciarNivel(d.escena);
            if (d.combustible < combustibleMinimo) d.combustible = combustibleMinimo;
            AudioJuego.I.AcallarEscena(false);
            // lo que hay en el nivel (incluidos los recuerdos ya obtenidos, que se desactivan al empezar)
            _objetosNivel = FindObjectsByType<Recogible>(FindObjectsInactive.Include);
            int recuerdosEscena = _objetosNivel.Count(r => r.tipo == Recogible.Tipo.Recuerdo);
            if (recuerdosEscena > 0) totalRecuerdos = recuerdosEscena;
            _ultimoAltar = altarInicial;
            if (JuanControlador.I != null) _puntoReaparicion = JuanControlador.I.transform.position;
            if (!string.IsNullOrEmpty(d.ultimoAltar))
            {
                foreach (var a in FindObjectsByType<Altar>())
                    if (a.id == d.ultimoAltar) _ultimoAltar = a;
                if (_ultimoAltar != null && JuanControlador.I != null) JuanControlador.I.transform.position = _ultimoAltar.PuntoReaparicion;
                HachiIA.I?.Reiniciar();
            }
            var b = AudioJuego.B;
            if (audioPorDefecto)
            {
                AudioJuego.I.Musica(musicaCalma != null ? musicaCalma : b.musicaEntremedio, 2.5f, 0.7f);
                if (ambienteEscena != null && ambienteEscena.Length > 0) AudioJuego.I.Ambiente(ambienteEscena);
                else AudioJuego.I.Ambiente(b.ambRio, b.ambGrillos, b.ambViento);
                Hud?.Fundido(1f, 0f, 1.5f);
            }
            if (mostrarNombreAlInicio) Hud?.Pista(nombreNivel, 4f, true);
            camara?.Centrar();
        }

        void Update()
        {
            if (Controles.Pausa.WasPressedThisFrame() && !_secuencia && !RetoUI.EnMinipausa && !SecuenciaUI.Activo && !OfertaUI.Activo) AlternarPausa();

            // tiempo del nivel: solo un dato informativo para el resumen final (no presiona al jugador)
            if (!Pausado && !_secuencia)
            {
                var dn = DatosPartida.Actual.nivel;
                if (dn != null)
                {
                    dn.segundos += Time.unscaledDeltaTime;
                    if (SecuenciaUI.Activo) dn.segundosSecuencias += Time.unscaledDeltaTime;
                }
            }

            // música adaptativa según la amenaza de las leyendas
            int amenaza = Mathf.Max(Mathf.Max(LloronaIA.NivelAmenaza(), CharroJinete.NivelAmenaza()), Mathf.Max(LechuzaIA.NivelAmenaza(), NahualIA.NivelAmenaza()));
            if (OfertaUI.Activo || CharroOferta.AlgunaEnCurso) amenaza = _amenazaPrevia;
            if (musicaAdaptativa && amenaza != _amenazaPrevia && !_secuencia)
            {
                _amenazaPrevia = amenaza;
                var b = AudioJuego.B;
                AudioJuego.I.Musica(amenaza == 2 ? b.musicaPersecucion : amenaza == 1 ? b.musicaTension : (musicaCalma != null ? musicaCalma : b.musicaEntremedio),
                                    amenaza == 2 ? 0.6f : 2f, amenaza == 2 ? 0.85f : 0.7f);
            }

            var j = JuanControlador.I;
            if (AudioJuego.HayInstancia && j != null) AudioJuego.I.ActualizarGrillos(LeyendaCerca(j.transform.position));
            float herido = j != null && j.Herido && !j.Muerto ? 1f : 0f;
            float ebrio = Time.time < _ebrioHasta ? 1f : 0f;
            _pesoHerido = Mathf.MoveTowards(_pesoHerido, herido, Time.unscaledDeltaTime * 1.5f);
            _pesoEbrio = Mathf.MoveTowards(_pesoEbrio, ebrio, Time.unscaledDeltaTime * 0.8f);
            if (volumenHerido) volumenHerido.weight = _pesoHerido;
            if (volumenEbrio) volumenEbrio.weight = _pesoEbrio * (0.75f + 0.25f * Mathf.Sin(Time.time * 1.3f));
            if (volumenRecuerdo) volumenRecuerdo.weight = _pesoRecuerdo;
        }

        /// <summary>Distancia a la que una leyenda o una Sombra activa calla a los grillos (poco más de media pantalla).</summary>
        public const float RadioGrillos = 16f;

        /// <summary>¿Hay una leyenda o una Sombra activa cerca de Juan? Los grillos se callan antes de que se vea.</summary>
        public static bool LeyendaCerca(Vector3 p)
        {
            float r2 = RadioGrillos * RadioGrillos;
            foreach (var l in LloronaIA.Todas) if (l != null && (l.Posicion - p).sqrMagnitude < r2) return true;
            foreach (var l in LechuzaIA.Todas) if (l != null && (l.Posicion - p).sqrMagnitude < r2) return true;
            foreach (var n in NahualIA.Todas) if (n != null && n.isActiveAndEnabled && (n.Posicion - p).sqrMagnitude < r2) return true;
            foreach (var c in CharroJinete.Todas) if (c != null && c.Persigue && (c.transform.position - p).sqrMagnitude < r2) return true;
            foreach (var s in SombraIA.Todas) if (s != null && s.Activa && (s.transform.position - p).sqrMagnitude < r2) return true;
            return false;
        }

        /// <summary>Vuelve a elegir la música según la amenaza actual (tras una escena guionizada).</summary>
        public void ReanudarMusica() { _amenazaPrevia = -1; }

        // ------------------------------------------------------------------ eventos de Juan
        public void AlHerir() { Hud?.Mensaje("Estás herido: busca un altar para descansar."); }
        public void AlCurar() { }
        public void AlBeber(float segundos)
        {
            _ebrioHasta = Time.time + segundos;
            Hud?.Mensaje("El trago te calma... pero Hachi se aleja y haces más ruido. Voluntad -15.");
        }

        /// <summary>Punto de reaparición mientras no se haya rezado en ningún altar.</summary>
        public void FijarPuntoReaparicion(Vector3 p) { if (_ultimoAltar == null) _puntoReaparicion = p; }

        public void CargarEscena(string escena)
        {
            Time.timeScale = 1f; Pausado = false; AudioListener.pause = false;
            StartCoroutine(Cargar(escena));
        }

        public void RegistrarAltar(Altar a, bool guardar)
        {
            _ultimoAltar = a;
            DatosPartida.Actual.ultimoAltar = a.id;
            if (guardar) DatosPartida.Guardar();
        }

        public void AlMorir(CausaMuerte causa)
        {
            if (_secuencia) return;
            StartCoroutine(SecuenciaMuerte(causa));
        }

        IEnumerator SecuenciaMuerte(CausaMuerte causa)
        {
            _secuencia = true;
            DatosPartida.Actual.nivel.caidas++;
            var b = AudioJuego.B;
            AudioJuego.I.Musica(null, 1f);
            yield return new WaitForSeconds(1.6f);
            AudioJuego.I.Sfx(b.stingerMuerte, null, 0.9f);
            Hud?.Fundido(0f, 1f, 1.2f);
            yield return new WaitForSeconds(1.4f);
            Hud?.Pista(TextoMuerte(causa), 2.5f, true);
            yield return new WaitForSeconds(2.2f);
            foreach (var r in Registro.Reiniciables.ToArray()) r.Reiniciar();
            foreach (var z in FindObjectsByType<DisparadorZona>()) z.Rearmar();
            var punto = _ultimoAltar != null ? _ultimoAltar.PuntoReaparicion : _puntoReaparicion;
            JuanControlador.I?.Reaparecer(punto);
            HachiIA.I?.Reiniciar();
            camara?.Centrar();
            _amenazaPrevia = -1;
            _ebrioHasta = 0;
            Hud?.Fundido(1f, 0f, 1.5f);
            _secuencia = false;
        }

        static string TextoMuerte(CausaMuerte causa)
        {
            switch (causa)
            {
                case CausaMuerte.Llorona: return "La Llorona te arrastró al río...";
                case CausaMuerte.Lechuza: return "La Lechuza cayó sobre ti desde la oscuridad...";
                case CausaMuerte.Nahual: return "El Nahual te alcanzó entre la neblina...";
                case CausaMuerte.Charro: return "El Charro Negro te alcanzó: su fiesta no deja ir a nadie...";
                default: return "Las Sombras te arrastraron a la oscuridad...";
            }
        }

        // ------------------------------------------------------------------ recuerdos (escena breve en sepia)
        public void MostrarRecuerdo(Recogible r)
        {
            StartCoroutine(SecuenciaRecuerdo(r));
        }

        IEnumerator SecuenciaRecuerdo(Recogible r)
        {
            _secuencia = true;
            var j = JuanControlador.I;
            j?.Bloquear(true);
            yield return new WaitForSeconds(0.5f);
            AudioJuego.I.Musica(AudioJuego.B.musicaCancionCuna, 1.2f, 0.8f);
            AudioJuego.I.Sfx(AudioJuego.B.uiRecuerdo, null, 0.8f, 0f, Grupo.UI);
            _pesoRecuerdo = 1f;
            Time.timeScale = 0f;
            Pausado = true;
            yield return Hud.MostrarRecuerdo(r.ilustracion, r.titulo, r.texto);
            Time.timeScale = 1f;
            Pausado = false;
            _pesoRecuerdo = 0f;
            DatosPartida.Guardar();
            Hud.Mensaje($"Recuerdo recuperado ({RecuerdosDelNivel()}/{totalRecuerdos}). Voluntad +10.");
            _amenazaPrevia = -1;
            j?.Bloquear(false);
            _secuencia = false;
        }

        // ------------------------------------------------------------------ pausa
        public void AlternarPausa()
        {
            if (Hud == null) return;
            Pausar(!Pausado);
        }

        public void Pausar(bool si)
        {
            Pausado = si;
            Time.timeScale = si ? 0f : 1f;
            AudioListener.pause = si;
            AudioJuego.I.Ui(AudioJuego.B.uiPausa);
            Hud.MostrarPausa(si);
        }

        public void IrAlMenu()
        {
            Time.timeScale = 1f; Pausado = false; AudioListener.pause = false;
            StartCoroutine(Cargar(Escenas.Menu));
        }

        /// <summary>Hay un siguiente nivel y está en la build (en la demo, el Nivel 2 no está).</summary>
        public bool HaySiguiente => !string.IsNullOrEmpty(siguienteEscena) && Application.CanStreamedLevelBeLoaded(siguienteEscena);

        /// <summary>La build es la demo (Prólogo y Nivel 1): el siguiente nivel existe en el juego, pero no en esta build.</summary>
        public bool EsFinDeDemo => !string.IsNullOrEmpty(siguienteEscena) && !HaySiguiente;

        public const string TextoFinDemo = "Fin de la demo. La historia de Juan y Hachi continúa en la versión completa de Senda de Ánimas.";

        /// <summary>Botón «Continuar» del final: carga el siguiente nivel con la partida tal como quedó.</summary>
        public void SiguienteNivel()
        {
            if (!HaySiguiente) { IrAlMenu(); return; }
            Time.timeScale = 1f; Pausado = false; AudioListener.pause = false;
            StartCoroutine(Cargar(siguienteEscena));
        }

        public void ReiniciarNivel()
        {
            Time.timeScale = 1f; Pausado = false; AudioListener.pause = false;
            DatosPartida.Nueva();
            StartCoroutine(Cargar(SceneManager.GetActiveScene().name));
        }

        IEnumerator Cargar(string escena)
        {
            _secuencia = true;
            Hud?.Fundido(0f, 1f, 0.8f);
            AudioJuego.I.DetenerTodo();
            yield return new WaitForSecondsRealtime(0.9f);
            SceneManager.LoadScene(escena);
        }

        // ------------------------------------------------------------------ fin del nivel
        public void CompletarNivel()
        {
            if (_secuencia) return;
            StartCoroutine(SecuenciaFin(conFinales ? 1 : 0));
        }

        /// <summary>Juan aceptó la última copa: final «Fiesta eterna».</summary>
        public void FinalMalo()
        {
            if (_secuencia) return;
            StartCoroutine(SecuenciaFin(2));
        }

        /// <summary>Final con el que terminó la partida: 0 ninguno, 1 bueno (Amanecer), 2 malo (Fiesta eterna).</summary>
        public int FinalAlcanzado { get; private set; }

        IEnumerator SecuenciaFin(int final = 0)
        {
            FinalAlcanzado = final;
            _secuencia = true;
            JuanControlador.I?.Bloquear(true);
            var d = DatosPartida.Actual;
            foreach (var c in CharroJinete.Todas.ToArray()) c.Detener();
            var resumen = Resumen();
            if (final == 1) resumen.titulo = $"Final: {tituloFinalBueno}\n{nombreNivel}";
            if (final == 2) resumen.titulo = $"Final: {tituloFinalMalo}\n{nombreNivel}";
            if (numeroNivel == 1) d.nivel1Completado = true;
            d.ultimoAltar = "";
            // «Continuar» en el menú lleva al siguiente nivel; si no hay más, la partida queda terminada
            if (HaySiguiente) d.escena = siguienteEscena;
            else d.contenidoTerminado = true;
            if (EsFinDeDemo)
            {
                resumen.titulo = $"Fin de la demo\n{nombreNivel}";
                resumen.epilogo = (string.IsNullOrEmpty(resumen.epilogo) ? "" : resumen.epilogo + "\n\n") + TextoFinDemo;
            }
            DatosPartida.Guardar();
            // al llegar a la meta se apagan La Llorona, las Sombras, los pasos y el ambiente: solo queda la música
            AudioJuego.I.AcallarEscena(true, 1.5f);
            AudioJuego.I.Musica(null, 1.5f);
            AudioJuego.I.Sfx(AudioJuego.B.stingerNivelCompletado, null, 0.9f, 0f, Grupo.Musica);
            Hud?.Fundido(0f, 1f, 2f);
            yield return new WaitForSeconds(2.2f);
            foreach (var l in LloronaIA.Todas.ToArray()) l.gameObject.SetActive(false);
            foreach (var l in LechuzaIA.Todas.ToArray()) l.gameObject.SetActive(false);
            foreach (var n in NahualIA.Todas.ToArray()) n.gameObject.SetActive(false);
            foreach (var c in CharroJinete.Todas.ToArray()) c.gameObject.SetActive(false);
            foreach (var s in SombraIA.Todas.ToArray()) s.gameObject.SetActive(false);
            if (final != 0)
            {
                // la escena del final: una ilustración con su texto (y su música) antes del resumen
                bool bueno = final == 1;
                AudioJuego.I.Musica(bueno ? AudioJuego.B.musicaFinAmanecer : AudioJuego.B.musicaFinFiestaEterna, 2f, 0.75f);
                yield return Hud.MostrarRecuerdo(bueno ? ilustracionFinalBueno : ilustracionFinalMalo,
                                                 bueno ? tituloFinalBueno : tituloFinalMalo, bueno ? textoFinalBueno : textoFinalMalo);
                Hud?.MostrarFinNivel(resumen);
                yield break;
            }
            AudioJuego.I.Musica(AudioJuego.B.musicaCancionCuna, 2f, 0.6f);
            Hud?.MostrarFinNivel(resumen);
        }

        int RecuerdosDelNivel()
        {
            var obtenidos = DatosPartida.Actual.recuerdosObtenidos;
            return _objetosNivel.Count(r => r != null && r.tipo == Recogible.Tipo.Recuerdo && obtenidos.Contains(r.idRecuerdo));
        }

        int EnNivel(Recogible.Tipo t) => _objetosNivel.Count(r => r != null && r.tipo == t);

        /// <summary>Lo que Juan hizo en este nivel, tomado del registro de la partida.</summary>
        public ResumenNivel Resumen()
        {
            var d = DatosPartida.Actual;
            var n = d.nivel ?? new EstadisticasNivel { voluntadInicial = d.voluntad };
            return new ResumenNivel
            {
                numero = numeroNivel, nombre = nombreNivel,
                recuerdos = RecuerdosDelNivel(), recuerdosTotal = totalRecuerdos, recuerdosSenda = d.recuerdosObtenidos.Count,
                latas = Mathf.Min(n.latas, EnNivel(Recogible.Tipo.Lata)), latasTotal = EnNivel(Recogible.Tipo.Lata),
                copal = Mathf.Min(n.copalRecogido, EnNivel(Recogible.Tipo.Copal)), copalTotal = EnNivel(Recogible.Tipo.Copal), copalUsado = n.copalUsado,
                tragos = Mathf.Min(n.tragos, EnNivel(Recogible.Tipo.Botella)), botellasTotal = EnNivel(Recogible.Tipo.Botella),
                caidas = n.caidas,
                voluntadInicial = n.voluntadInicial, voluntadRecuerdos = n.voluntadRecuerdos, voluntadTragos = n.voluntadTragos,
                voluntadFinal = d.voluntad,
                retos = n.retosCompletados, retosTotal = FindObjectsByType<OfrendaReto>(FindObjectsInactive.Include).Length,
                retosAciertos = n.retosAciertos, retosFallos = n.retosFallos,
                epilogo = textoFinal,
                nombreAciertos = nombreAciertos,
                mostrarTiempo = mostrarTiempo, segundos = n.segundos, segundosSecuencias = n.segundosSecuencias,
            };
        }
    }
}
