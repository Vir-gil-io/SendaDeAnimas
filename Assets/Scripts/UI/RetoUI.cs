using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SendaDeAnimas
{
    /// <summary>
    /// Reto de relacionar columnas de las ofrendas (Nivel 2). A la izquierda, los conceptos; a la derecha, las respuestas
    /// revueltas. Juan elige libremente un concepto (W/S y E), luego su respuesta (W/S y E), en cualquier orden, antes de
    /// que se consuma la veladora. A/D cambian de columna. Un error o el tiempo agotado abren una minipausa educativa
    /// con la explicación correcta.
    /// </summary>
    public class RetoUI : MonoBehaviour
    {
        public const int MaxFilas = 5;

        public GameObject panel;
        public TMP_Text titulo, instrucciones, ayuda, progreso;
        public Image tiempoRelleno;
        public Image[] marcosConcepto = new Image[MaxFilas], marcosRespuesta = new Image[MaxFilas];
        public TMP_Text[] textosConcepto = new TMP_Text[MaxFilas], textosRespuesta = new TMP_Text[MaxFilas];

        [Header("Minipausa educativa")]
        public GameObject panelMinipausa;
        public TMP_Text minipausaTitulo, minipausaTexto, minipausaContinuar;

        public static bool Activo { get; private set; }
        public static bool EnMinipausa { get; private set; }
        public static RetoUI I { get; private set; }

        public OfrendaReto Ofrenda { get; private set; }
        /// <summary>Concepto (índice en los pares de la ofrenda) que está seleccionado en la columna izquierda.</summary>
        public int ConceptoActual { get; private set; } = -1;
        /// <summary>Fila de la columna de respuestas que está seleccionada.</summary>
        public int Cursor { get; private set; }
        /// <summary>0: se elige el concepto (izquierda); 1: se elige su respuesta (derecha).</summary>
        public int Columna { get; private set; }
        public float Tiempo01 { get; private set; }
        public int Aciertos { get; private set; }
        public int Fallos { get; private set; }
        public int Resueltos { get { int k = 0; if (_resuelto != null) foreach (var r in _resuelto) if (r) k++; return k; } }
        /// <summary>Fila donde está la respuesta correcta del concepto seleccionado.</summary>
        public int FilaCorrecta => _orden == null ? -1 : System.Array.IndexOf(_orden, ConceptoActual);
        /// <summary>Par cuya respuesta aparece en la fila <paramref name="fila"/> de la derecha.</summary>
        public int ParEnFila(int fila) => _orden != null && fila >= 0 && fila < _orden.Length ? _orden[fila] : -1;

        static readonly Color Oro = new Color(1f, 0.76f, 0.29f), Verde = new Color(0.6f, 0.83f, 0.48f), Rojo = new Color(0.88f, 0.4f, 0.33f);
        static readonly Color Normal = new Color(0.86f, 0.84f, 0.8f), Apagado = new Color(0.55f, 0.53f, 0.5f);

        int[] _orden;                  // fila de la derecha -> par cuya respuesta muestra
        bool[] _resuelto;              // por par
        int _filaSimulada = -1;
        bool _confirmarSimulado;
        float _ejeV, _ejeH;

        void Awake()
        {
            I = this;
            if (panel) panel.SetActive(false);
            if (panelMinipausa) panelMinipausa.SetActive(false);
        }

        void OnDestroy()
        {
            if (I != this) return;
            I = null; Activo = false; EnMinipausa = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Limpiar() { Activo = false; EnMinipausa = false; }

        public void Iniciar(OfrendaReto ofrenda, JuanControlador juan)
        {
            if (Activo || ofrenda == null || ofrenda.pares == null || ofrenda.pares.Length == 0) return;
            StartCoroutine(Correr(ofrenda, juan));
        }

        /// <summary>Para las pruebas automáticas: relaciona el concepto seleccionado con la fila indicada (en el siguiente cuadro).</summary>
        public void SimularEleccion(int fila) { _filaSimulada = fila; _confirmarSimulado = true; }

        /// <summary>Para las pruebas automáticas: selecciona un concepto de la columna izquierda.</summary>
        public void SimularConcepto(int concepto)
        {
            if (_resuelto != null && concepto >= 0 && concepto < _resuelto.Length && !_resuelto[concepto]) ConceptoActual = concepto;
        }

        IEnumerator Correr(OfrendaReto o, JuanControlador j)
        {
            Activo = true;
            Ofrenda = o;
            _confirmarSimulado = false;                // ninguna elección simulada de un reto anterior cuenta aquí
            j?.Bloquear(true);
            int n = Mathf.Min(o.pares.Length, MaxFilas);
            _resuelto = new bool[n];
            _orden = Revolver(n);
            Aciertos = 0; Fallos = 0;
            titulo.text = o.titulo;
            instrucciones.text = o.instrucciones;
            ayuda.text = $"[{ControlesTactiles.T("W/S", "Arriba/Abajo")}] elegir    [{HUD.NombreTecla(Controles.Interactuar)}] tomar / relacionar    [{ControlesTactiles.T("A/D", "Izq./Der.")}] cambiar de columna";
            for (int f = 0; f < MaxFilas; f++)
            {
                marcosConcepto[f].gameObject.SetActive(f < n);
                marcosRespuesta[f].gameObject.SetActive(f < n);
            }
            ConceptoActual = ConceptoLibre(0, 1);
            Cursor = RespuestaLibre(0, 1);
            Columna = 0;
            panel.SetActive(true);
            AudioJuego.I.Ui(AudioJuego.B.uiSeleccionar);
            yield return null;                         // la misma pulsación de E que abrió el reto no cuenta

            float restante = o.segundosPorPar;
            while (Resueltos < n)
            {
                if (Juego.Pausado) { yield return null; continue; }
                restante -= Time.deltaTime;
                Tiempo01 = Mathf.Clamp01(restante / o.segundosPorPar);
                bool relacionar = LeerEntrada(n);
                Pintar(n);
                if (relacionar)
                {
                    int elegido = _orden[Cursor];
                    if (elegido == ConceptoActual)
                    {
                        _resuelto[ConceptoActual] = true;
                        Aciertos++; DatosPartida.Actual.nivel.retosAciertos++;
                        AudioJuego.I.Ui(AudioJuego.B.uiSeleccionar);
                        restante = o.segundosPorPar;            // la veladora se aviva con cada pareja correcta
                        if (Resueltos < n)
                        {
                            ConceptoActual = ConceptoLibre(ConceptoActual, 1);
                            Cursor = RespuestaLibre(0, 1);
                        }
                        Columna = 0;
                    }
                    else
                    {
                        yield return Fallo(o, j, elegido);
                        restante = o.segundosPorPar;
                    }
                }
                else if (restante <= 0f)
                {
                    yield return Fallo(o, j, -1);
                    restante = o.segundosPorPar;
                }
                yield return null;
            }
            Pintar(n);
            yield return new WaitForSeconds(0.6f);
            panel.SetActive(false);
            Activo = false;
            j?.Bloquear(false);
            o.Completar(j);
            Ofrenda = null;
        }

        int[] Revolver(int n)
        {
            var orden = new int[n];
            for (int i = 0; i < n; i++) orden[i] = i;
            // que ninguna respuesta quede frente a su concepto (si se puede): obliga a leer
            for (int intento = 0; intento < 20; intento++)
            {
                for (int i = n - 1; i > 0; i--) { int k = Random.Range(0, i + 1); (orden[i], orden[k]) = (orden[k], orden[i]); }
                bool frente = false;
                for (int i = 0; i < n; i++) if (orden[i] == i) frente = true;
                if (!frente || n < 2) break;
            }
            return orden;
        }

        /// <summary>Siguiente concepto sin resolver desde <paramref name="desde"/> en la dirección <paramref name="paso"/>.</summary>
        int ConceptoLibre(int desde, int paso)
        {
            int n = _resuelto.Length;
            for (int k = 0; k < n; k++)
            {
                int i = ((desde + k * paso) % n + n) % n;
                if (!_resuelto[i]) return i;
            }
            return 0;
        }

        /// <summary>Siguiente fila de respuestas sin resolver.</summary>
        int RespuestaLibre(int desde, int paso)
        {
            int n = _orden.Length;
            for (int k = 0; k < n; k++)
            {
                int f = ((desde + k * paso) % n + n) % n;
                if (!_resuelto[_orden[f]]) return f;
            }
            return 0;
        }

        /// <summary>Lee W/S, A/D y E. Devuelve verdadero cuando se relaciona el concepto elegido con una respuesta.</summary>
        bool LeerEntrada(int n)
        {
            if (_confirmarSimulado)
            {
                _confirmarSimulado = false;
                if (_filaSimulada >= 0 && _filaSimulada < n) Cursor = _filaSimulada;
                return true;
            }
            float v = Controles.Vertical, h = Controles.Horizontal;
            int mover = 0, lado = 0;
            if (v < -0.5f && _ejeV >= -0.5f) mover = 1;           // abajo (S)
            else if (v > 0.5f && _ejeV <= 0.5f) mover = -1;       // arriba (W)
            if (h > 0.5f && _ejeH <= 0.5f) lado = 1;              // derecha (D)
            else if (h < -0.5f && _ejeH >= -0.5f) lado = -1;      // izquierda (A)
            _ejeV = v; _ejeH = h;
            if (mover != 0)
            {
                if (Columna == 0) ConceptoActual = ConceptoLibre(ConceptoActual + mover, mover);
                else Cursor = RespuestaLibre(Cursor + mover, mover);
                AudioJuego.I.Ui(AudioJuego.B.uiMover);
            }
            if (lado != 0 && Columna != (lado > 0 ? 1 : 0))
            {
                Columna = lado > 0 ? 1 : 0;
                AudioJuego.I.Ui(AudioJuego.B.uiMover);
            }
            if (Controles.Interactuar.WasPressedThisFrame() || Controles.Saltar.WasPressedThisFrame())
            {
                if (Columna == 0)
                {
                    // tomar el concepto: ahora se busca su respuesta a la derecha
                    Columna = 1;
                    AudioJuego.I.Ui(AudioJuego.B.uiSeleccionar);
                    return false;
                }
                return true;
            }
            return false;
        }

        void Pintar(int n)
        {
            var o = Ofrenda;
            for (int i = 0; i < n; i++)
            {
                bool hecho = _resuelto[i], sel = i == ConceptoActual && !hecho;
                textosConcepto[i].text = sel && Columna == 1 ? $"> {i + 1}. {o.pares[i].concepto}" : $"{i + 1}. {o.pares[i].concepto}";
                textosConcepto[i].color = hecho ? Verde : sel ? Oro : Normal;
                marcosConcepto[i].color = hecho ? new Color(Verde.r, Verde.g, Verde.b, 0.6f)
                                        : sel ? (Columna == 0 ? Oro : new Color(Oro.r, Oro.g, Oro.b, 0.7f)) : new Color(1, 1, 1, 0.35f);
            }
            for (int f = 0; f < n; f++)
            {
                int par = _orden[f];
                bool hecho = _resuelto[par], sel = f == Cursor && !hecho && Columna == 1;
                textosRespuesta[f].text = hecho ? $"({par + 1}) {o.pares[par].respuesta}" : o.pares[par].respuesta;
                textosRespuesta[f].color = hecho ? Verde : sel ? Oro : Columna == 1 ? Normal : Apagado;
                marcosRespuesta[f].color = hecho ? new Color(Verde.r, Verde.g, Verde.b, 0.6f) : sel ? Oro : new Color(1, 1, 1, 0.35f);
            }
            if (tiempoRelleno)
            {
                tiempoRelleno.fillAmount = Resueltos < n ? Tiempo01 : 1f;
                tiempoRelleno.color = Tiempo01 < 0.3f ? Rojo : Color.Lerp(new Color(0.95f, 0.55f, 0.25f), Oro, Tiempo01);
            }
            progreso.text = $"{Resueltos}/{n}";
        }

        /// <summary>Minipausa educativa: el juego se detiene y se explica cuál era la respuesta y por qué.</summary>
        IEnumerator Fallo(OfrendaReto o, JuanControlador j, int elegido)
        {
            Fallos++;
            DatosPartida.Actual.nivel.retosFallos++;
            AudioJuego.I.Ui(AudioJuego.B.uiAtras);
            if (j != null && j.farol != null && o.castigoCombustible > 0) j.farol.Combustible -= o.castigoCombustible;
            var par = o.pares[ConceptoActual];
            var sb = new System.Text.StringBuilder();
            if (elegido >= 0)
                sb.Append($"Relacionaste <color=#FFC24A>{par.concepto}</color> con «{o.pares[elegido].respuesta}», pero esa respuesta va con {o.pares[elegido].concepto}.\n\n");
            else
                sb.Append($"La veladora se consumió antes de relacionar <color=#FFC24A>{par.concepto}</color>.\n\n");
            sb.Append($"<color=#FFC24A>{par.concepto}</color>: {par.explicacion}\n\n");
            sb.Append($"<color=#E0736A>La llama del farol parpadea: -{o.castigoCombustible:0} s de petróleo.</color>");
            minipausaTitulo.text = elegido >= 0 ? "Esa no es su pareja" : "Se acabó el tiempo";
            minipausaTexto.text = sb.ToString();
            minipausaContinuar.text = "";
            EnMinipausa = true;
            float escalaPrevia = Time.timeScale;
            Time.timeScale = 0f;
            panelMinipausa.SetActive(true);
            // un momento para leer antes de poder seguir
            for (float t = 0; t < 1.2f; t += Time.unscaledDeltaTime) yield return null;
            minipausaContinuar.text = $"[{HUD.NombreTecla(Controles.Interactuar)}] Intentarlo de nuevo";
            while (!Controles.Interactuar.WasPressedThisFrame() && !Controles.Saltar.WasPressedThisFrame() && !EntradaSimulada.ConsumirAvance())
                yield return null;
            AudioJuego.I.Ui(AudioJuego.B.uiSeleccionar);
            panelMinipausa.SetActive(false);
            Time.timeScale = escalaPrevia <= 0f ? 1f : escalaPrevia;
            EnMinipausa = false;
            // se reintenta el mismo concepto: queda tomado y el cursor vuelve a la primera respuesta libre
            Columna = 1;
            Cursor = RespuestaLibre(0, 1);
            yield return null;                          // la pulsación que cerró la minipausa no elige respuesta
        }
    }
}
