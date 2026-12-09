using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SendaDeAnimas
{
    /// <summary>
    /// Reto de ordenar secuencias (Nivel 3). A la izquierda, los pasos revueltos; a la derecha, la secuencia que Juan
    /// arma paso a paso: con W/S elige el paso que sigue y con E lo coloca. No hay temporizador y el mundo se detiene
    /// mientras piensa. Si el paso no puede ir ahí, una retroalimentación explica qué causa o qué requisito le falta;
    /// al terminar se muestra la cadena completa y lo que enseña.
    /// </summary>
    public class SecuenciaUI : MonoBehaviour
    {
        public const int MaxPasos = 6;

        public GameObject panel;
        public TMP_Text titulo, instrucciones, ayuda, progreso, nexo;
        public Image[] marcosPaso = new Image[MaxPasos], marcosOrden = new Image[MaxPasos];
        public TMP_Text[] textosPaso = new TMP_Text[MaxPasos], textosOrden = new TMP_Text[MaxPasos];

        [Header("Retroalimentación (sin prisa)")]
        public GameObject panelRetro;
        public TMP_Text retroTitulo, retroTexto, retroContinuar;

        public static bool Activo { get; private set; }
        public static bool EnRetro { get; private set; }
        public static SecuenciaUI I { get; private set; }

        public OfrendaSecuencia Ofrenda { get; private set; }
        /// <summary>Fila seleccionada en la lista de pasos revueltos.</summary>
        public int Cursor { get; private set; }
        /// <summary>Pasos ya colocados en orden.</summary>
        public int Colocados { get; private set; }
        public int Aciertos { get; private set; }
        public int Fallos { get; private set; }
        /// <summary>Fila de la izquierda donde está el paso que sigue en la secuencia.</summary>
        public int FilaCorrecta => _orden == null ? -1 : System.Array.IndexOf(_orden, Colocados);
        /// <summary>Paso (índice en el orden correcto) que se muestra en la fila <paramref name="fila"/>.</summary>
        public int PasoEnFila(int fila) => _orden != null && fila >= 0 && fila < _orden.Length ? _orden[fila] : -1;

        static readonly Color Oro = new Color(1f, 0.76f, 0.29f), Verde = new Color(0.6f, 0.83f, 0.48f);
        static readonly Color Normal = new Color(0.86f, 0.84f, 0.8f), Apagado = new Color(0.5f, 0.48f, 0.46f);

        int[] _orden;              // fila de la izquierda -> índice del paso en el orden correcto
        int[] _fallosPorPaso;      // intentos fallidos al buscar cada posición (para dar pistas más claras)
        int _filaSimulada = -1;
        bool _colocarSimulado;
        float _ejeV;

        void Awake()
        {
            I = this;
            if (panel) panel.SetActive(false);
            if (panelRetro) panelRetro.SetActive(false);
        }

        void OnDestroy()
        {
            if (I != this) return;
            I = null; Activo = false; EnRetro = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Limpiar() { Activo = false; EnRetro = false; }

        public void Iniciar(OfrendaSecuencia ofrenda, JuanControlador juan)
        {
            if (Activo || ofrenda == null || ofrenda.pares == null || ofrenda.pares.Length == 0) return;
            StartCoroutine(Correr(ofrenda, juan));
        }

        /// <summary>Para las pruebas automáticas: coloca el paso de la fila indicada (en el siguiente cuadro).</summary>
        public void SimularEleccion(int fila) { _filaSimulada = fila; _colocarSimulado = true; }

        IEnumerator Correr(OfrendaSecuencia o, JuanControlador j)
        {
            Activo = true;
            Ofrenda = o;
            _colocarSimulado = false;
            j?.Bloquear(true);
            int n = Mathf.Min(o.pares.Length, MaxPasos);
            _orden = Revolver(n);
            _fallosPorPaso = new int[n];
            Colocados = 0; Aciertos = 0; Fallos = 0;
            titulo.text = o.titulo;
            instrucciones.text = o.instrucciones;
            ayuda.text = $"[{ControlesTactiles.T("W/S", "Arriba/Abajo")}] elegir el paso que sigue    [{HUD.NombreTecla(Controles.Interactuar)}] colocarlo    Sin prisa: no hay tiempo límite";
            nexo.text = "";
            for (int f = 0; f < MaxPasos; f++)
            {
                marcosPaso[f].gameObject.SetActive(f < n);
                marcosOrden[f].gameObject.SetActive(f < n);
            }
            Cursor = SiguienteLibre(0, 1);
            panel.SetActive(true);
            // el mundo se detiene mientras Juan piensa: aquí no importa la velocidad
            float escalaPrevia = Time.timeScale;
            Time.timeScale = 0f;
            AudioJuego.I.Ui(AudioJuego.B.uiSeleccionar);
            yield return null;                         // la misma pulsación de E que abrió el reto no cuenta

            while (Colocados < n)
            {
                if (Juego.Pausado) { yield return null; continue; }
                bool colocar = LeerEntrada();
                Pintar(n);
                if (colocar && Cursor >= 0)
                {
                    int paso = _orden[Cursor];
                    if (paso == Colocados)
                    {
                        Aciertos++; DatosPartida.Actual.nivel.retosAciertos++;
                        AudioJuego.I.Ui(AudioJuego.B.uiSeleccionar);
                        var p = o.pares[paso];
                        nexo.text = Colocados == 0
                            ? $"<color=#9BD37A>Empieza con «{p.concepto}».</color> {p.explicacion}"
                            : $"<color=#9BD37A>«{o.pares[Colocados - 1].concepto}» → «{p.concepto}».</color> {p.explicacion}";
                        Colocados++;
                        Cursor = SiguienteLibre(0, 1);
                    }
                    else yield return Retroalimentacion(o, paso);
                }
                yield return null;
            }
            Pintar(n);
            yield return Conclusion(o, n);
            panel.SetActive(false);
            Time.timeScale = escalaPrevia <= 0f ? 1f : escalaPrevia;
            Activo = false;
            j?.Bloquear(false);
            o.Completar(j);
            Ofrenda = null;
        }

        int[] Revolver(int n)
        {
            var orden = new int[n];
            for (int i = 0; i < n; i++) orden[i] = i;
            for (int intento = 0; intento < 20; intento++)
            {
                for (int i = n - 1; i > 0; i--) { int k = Random.Range(0, i + 1); (orden[i], orden[k]) = (orden[k], orden[i]); }
                bool enSuLugar = false;
                for (int i = 0; i < n; i++) if (orden[i] == i) enSuLugar = true;
                if (!enSuLugar || n < 2) break;
            }
            return orden;
        }

        /// <summary>Siguiente fila de pasos que todavía no se colocan.</summary>
        int SiguienteLibre(int desde, int paso)
        {
            int n = _orden.Length;
            for (int k = 0; k < n; k++)
            {
                int f = ((desde + k * paso) % n + n) % n;
                if (_orden[f] >= Colocados) return f;
            }
            return -1;
        }

        bool LeerEntrada()
        {
            if (_colocarSimulado)
            {
                _colocarSimulado = false;
                if (_filaSimulada >= 0 && _filaSimulada < _orden.Length && _orden[_filaSimulada] >= Colocados) Cursor = _filaSimulada;
                return true;
            }
            float v = Controles.Vertical;
            int mover = 0;
            if (v < -0.5f && _ejeV >= -0.5f) mover = 1;
            else if (v > 0.5f && _ejeV <= 0.5f) mover = -1;
            _ejeV = v;
            if (mover != 0 && Cursor >= 0)
            {
                Cursor = SiguienteLibre(Cursor + mover, mover);
                AudioJuego.I.Ui(AudioJuego.B.uiMover);
            }
            return Controles.Interactuar.WasPressedThisFrame() || Controles.Saltar.WasPressedThisFrame();
        }

        void Pintar(int n)
        {
            var o = Ofrenda;
            for (int f = 0; f < n; f++)
            {
                int paso = _orden[f];
                bool puesto = paso < Colocados, sel = f == Cursor && !puesto;
                textosPaso[f].text = puesto ? $"<s>{o.pares[paso].concepto}</s>" : o.pares[paso].concepto;
                textosPaso[f].color = puesto ? Apagado : sel ? Oro : Normal;
                marcosPaso[f].color = puesto ? new Color(1, 1, 1, 0.15f) : sel ? Oro : new Color(1, 1, 1, 0.35f);
            }
            for (int k = 0; k < n; k++)
            {
                bool hecho = k < Colocados;
                textosOrden[k].text = hecho ? $"{k + 1}. {o.pares[k].concepto}" : k == Colocados ? $"{k + 1}. ¿Qué sigue?" : $"{k + 1}.";
                textosOrden[k].color = hecho ? Verde : k == Colocados ? Oro : Apagado;
                marcosOrden[k].color = hecho ? new Color(Verde.r, Verde.g, Verde.b, 0.6f) : k == Colocados ? new Color(Oro.r, Oro.g, Oro.b, 0.7f) : new Color(1, 1, 1, 0.25f);
            }
            progreso.text = $"{Colocados}/{n}";
        }

        /// <summary>El paso elegido no puede ir aquí: se explica por qué (su causa o requisito), sin castigo ni prisa.</summary>
        IEnumerator Retroalimentacion(OfrendaSecuencia o, int elegido)
        {
            Fallos++;
            DatosPartida.Actual.nivel.retosFallos++;
            _fallosPorPaso[Colocados]++;
            AudioJuego.I.Ui(AudioJuego.B.uiAtras);
            var sb = new System.Text.StringBuilder();
            sb.Append($"«{o.pares[elegido].concepto}» no puede ser el paso {Colocados + 1}: {o.pares[elegido].explicacion}\n\n");
            if (Colocados == 0)
                sb.Append("Busca el paso que no necesita que pase nada antes: el que inicia todo.");
            else
                sb.Append($"La secuencia va en «{o.pares[Colocados - 1].concepto}». ¿Qué paso es la consecuencia directa de eso?");
            // al segundo intento fallido en la misma posición, una pista más clara
            if (_fallosPorPaso[Colocados] >= 2)
                sb.Append($"\n\n<color=#FFC24A>Pista:</color> el paso que sigue cumple esto: {o.pares[Colocados].explicacion}");
            yield return MostrarPanel("Todavía no", sb.ToString(), "Pensarlo de nuevo");
        }

        IEnumerator Conclusion(OfrendaSecuencia o, int n)
        {
            var sb = new System.Text.StringBuilder();
            for (int k = 0; k < n; k++) sb.Append(k == 0 ? "" : "  →  ").Append(o.pares[k].concepto);
            if (!string.IsNullOrEmpty(o.conclusion)) sb.Append("\n\n").Append(o.conclusion);
            AudioJuego.I.Ui(AudioJuego.B.uiRecuerdo);
            yield return MostrarPanel("¡Secuencia completa!", sb.ToString(), "Encender la ofrenda");
        }

        IEnumerator MostrarPanel(string t, string texto, string accion)
        {
            retroTitulo.text = t;
            retroTexto.text = texto;
            retroContinuar.text = "";
            EnRetro = true;
            panelRetro.SetActive(true);
            for (float e = 0; e < 0.8f; e += Time.unscaledDeltaTime) yield return null;     // un momento para leer
            retroContinuar.text = $"[{HUD.NombreTecla(Controles.Interactuar)}] {accion}";
            while (!Controles.Interactuar.WasPressedThisFrame() && !Controles.Saltar.WasPressedThisFrame() && !EntradaSimulada.ConsumirAvance())
                yield return null;
            AudioJuego.I.Ui(AudioJuego.B.uiSeleccionar);
            panelRetro.SetActive(false);
            EnRetro = false;
            yield return null;                          // la pulsación que cerró el panel no coloca un paso
        }
    }
}
