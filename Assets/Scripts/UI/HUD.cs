using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SendaDeAnimas
{
    /// <summary>
    /// HUD mínimo del GDD 2.9 (farol, copal, paliacate de Hachi, respiración) más avisos de interacción,
    /// pistas, recuerdos, pausa con opciones y pantalla de fin de nivel.
    /// </summary>
    public class HUD : MonoBehaviour
    {
        [Header("HUD")]
        public Image farolRelleno;
        public Image[] copal;
        public Sprite copalLleno, copalVacio;
        public Image paliacate;
        public Sprite paliacateListo, paliacateRecarga;
        [Tooltip("Paliacate encendido sobre el apagado: se llena de abajo hacia arriba mientras recarga el ladrido.")]
        public Image paliacateRelleno;
        public GameObject barraRespiracion;
        public Image respiracionRelleno;
        [Tooltip("Barra de estamina: aparece al correr o al recuperarse y se desvanece cuando está llena.")]
        public CanvasGroup barraEstamina;
        public Image estaminaRelleno;

        [Header("Avisos")]
        public GameObject aviso;
        public TMP_Text avisoTecla, avisoTexto;
        public TMP_Text pista, mensaje;
        public CanvasGroup fundido;

        [Header("Recuerdo")]
        public CanvasGroup panelRecuerdo;
        public Image recuerdoImagen;
        public TMP_Text recuerdoTitulo, recuerdoTexto, recuerdoContinuar;

        [Header("Pausa")]
        public GameObject panelPausa, panelOpciones, panelControles;
        public Button botonReanudar, botonOpciones, botonControles, botonMenu, botonVolver, botonVolverControles;
        public Slider[] volumenes;   // en el orden de AudioJuego.ParametrosVolumen

        [Header("Fin de nivel")]
        public GameObject panelFin;
        public TMP_Text finTitulo, finResumen;
        public Button botonFinMenu, botonFinRepetir;
        [Tooltip("Continuar al siguiente nivel (solo si Juego.siguienteEscena no está vacío).")]
        public Button botonFinSiguiente;

        Coroutine _pista, _mensaje, _fundido;
        string _avisoActual;
        bool _ladridoListo = true;
        float _pulsoPaliacate, _estaminaVisibleHasta;

        void Start()
        {
            if (panelRecuerdo) { panelRecuerdo.alpha = 0; panelRecuerdo.gameObject.SetActive(false); }
            if (panelPausa) panelPausa.SetActive(false);
            if (panelOpciones) panelOpciones.SetActive(false);
            if (panelControles) panelControles.SetActive(false);
            if (panelFin) panelFin.SetActive(false);
            if (aviso) aviso.SetActive(false);
            if (barraEstamina) barraEstamina.alpha = 0f;
            if (pista) pista.text = "";
            if (mensaje) mensaje.text = "";
            botonReanudar?.onClick.AddListener(() => Juego.I.Pausar(false));
            botonOpciones?.onClick.AddListener(() => { AudioJuego.I.Ui(AudioJuego.B.uiSeleccionar); MostrarOpciones(true); });
            botonVolver?.onClick.AddListener(() => { AudioJuego.I.Ui(AudioJuego.B.uiAtras); MostrarOpciones(false); });
            botonControles?.onClick.AddListener(() => { AudioJuego.I.Ui(AudioJuego.B.uiSeleccionar); MostrarControles(true); });
            botonVolverControles?.onClick.AddListener(() => { AudioJuego.I.Ui(AudioJuego.B.uiAtras); MostrarControles(false); });
            botonMenu?.onClick.AddListener(() => { AudioJuego.I.Ui(AudioJuego.B.uiSeleccionar); Juego.I.IrAlMenu(); });
            botonFinMenu?.onClick.AddListener(() => { AudioJuego.I.Ui(AudioJuego.B.uiSeleccionar); Juego.I.IrAlMenu(); });
            botonFinRepetir?.onClick.AddListener(() => { AudioJuego.I.Ui(AudioJuego.B.uiSeleccionar); Juego.I.ReiniciarNivel(); });
            botonFinSiguiente?.onClick.AddListener(() => { AudioJuego.I.Ui(AudioJuego.B.uiSeleccionar); Juego.I.SiguienteNivel(); });
            OpcionesVolumen.Conectar(volumenes);
        }

        void Update()
        {
            var j = JuanControlador.I;
            var d = DatosPartida.Actual;
            if (farolRelleno && j != null && j.farol != null)
            {
                farolRelleno.fillAmount = j.farol.Proporcion;
                farolRelleno.color = j.farol.Encendido ? Color.white : new Color(0.45f, 0.45f, 0.5f);
            }
            if (copal != null)
                for (int i = 0; i < copal.Length; i++) copal[i].sprite = i < d.copal ? copalLleno : copalVacio;
            if (paliacate && HachiIA.I != null)
            {
                bool listo = HachiIA.I.LadridoListo;
                if (paliacateRelleno)
                {
                    // el paliacate apagado de fondo y el rojo llenándose encima, al ritmo exacto de la recarga
                    paliacate.sprite = paliacateRecarga;
                    paliacate.color = Color.white;
                    paliacateRelleno.fillAmount = 1f - HachiIA.I.RecargaRestante01;
                    if (listo && !_ladridoListo) _pulsoPaliacate = 1f;          // pequeño latido al quedar listo
                    _pulsoPaliacate = Mathf.MoveTowards(_pulsoPaliacate, 0f, Time.unscaledDeltaTime * 3f);
                    float s = 1f + 0.25f * Mathf.Sin(_pulsoPaliacate * Mathf.PI);
                    paliacate.rectTransform.localScale = paliacateRelleno.rectTransform.localScale = new Vector3(s, s, 1f);
                }
                else
                {
                    paliacate.sprite = listo ? paliacateListo : paliacateRecarga;
                    paliacate.color = listo ? Color.white : new Color(1, 1, 1, 0.5f + 0.5f * (1 - HachiIA.I.RecargaRestante01));
                }
                _ladridoListo = listo;
            }
            if (barraEstamina && j != null)
            {
                float e = j.Estamina01;
                if (estaminaRelleno)
                {
                    estaminaRelleno.fillAmount = e;
                    // ámbar normal, rojo cuando Juan quedó agotado y aún no puede volver a correr
                    estaminaRelleno.color = j.Agotado ? new Color(0.88f, 0.36f, 0.3f) : Color.Lerp(new Color(0.95f, 0.55f, 0.25f), new Color(1f, 0.85f, 0.45f), e);
                }
                if (e < 0.999f || j.Corriendo) _estaminaVisibleHasta = Time.time + 1.2f;
                float alfa = Time.time < _estaminaVisibleHasta ? 1f : 0f;
                barraEstamina.alpha = Mathf.MoveTowards(barraEstamina.alpha, alfa, Time.unscaledDeltaTime * 3f);
            }
            if (barraRespiracion && j != null)
            {
                bool ver = j.NecesitaContener;
                if (barraRespiracion.activeSelf != ver) barraRespiracion.SetActive(ver);
                if (ver && respiracionRelleno) respiracionRelleno.fillAmount = j.Respiracion01;
            }
        }

        // ------------------------------------------------------------------ avisos
        public void Aviso(string texto, InputAction accion = null)
        {
            if (aviso == null) return;
            if (string.IsNullOrEmpty(texto)) { if (aviso.activeSelf) aviso.SetActive(false); _avisoActual = null; return; }
            accion = accion ?? Controles.Interactuar;
            string tecla = NombreTecla(accion);
            string clave = texto + tecla;
            if (_avisoActual == clave && aviso.activeSelf) return;
            _avisoActual = clave;
            aviso.SetActive(true);
            if (avisoTecla)
            {
                avisoTecla.text = tecla;
                float ancho = 10 + tecla.Length * 6;
                var caja = (RectTransform)avisoTecla.transform.parent;
                caja.sizeDelta = new Vector2(ancho, caja.sizeDelta.y);
                ((RectTransform)avisoTecla.transform).sizeDelta = caja.sizeDelta;
                if (avisoTexto)
                {
                    var rt = avisoTexto.rectTransform;
                    rt.anchoredPosition = new Vector2(caja.anchoredPosition.x + ancho / 2 + 6 + rt.sizeDelta.x / 2, rt.anchoredPosition.y);
                }
            }
            if (avisoTexto) avisoTexto.text = texto;
        }

        public static string NombreTecla(InputAction a)
        {
            bool mando = Gamepad.current != null && Gamepad.current.wasUpdatedThisFrame;
            if (!mando && ControlesTactiles.Activos && ControlesTactiles.Etiqueta(a.name) is string tactil) return tactil;
            foreach (var b in a.bindings)
            {
                if (b.isComposite || b.isPartOfComposite) continue;
                bool esMando = b.effectivePath.StartsWith("<Gamepad>");
                if (esMando != mando) continue;
                string n = InputControlPath.ToHumanReadableString(b.effectivePath, InputControlPath.HumanReadableStringOptions.OmitDevice);
                switch (n)
                {
                    case "Space": return "ESPACIO";
                    case "Escape": return "ESC";
                    case "Left Shift": case "Right Shift": return "SHIFT";
                    case "Left Control": return "CTRL";
                    case "Button West": return "X";
                    case "Button South": return "A";
                    case "Button East": return "B";
                    case "Button North": return "Y";
                    case "Start": return "START";
                    case "Right Trigger": return "RT";
                    case "Left Shoulder": return "LB";
                    case "Right Shoulder": return "RB";
                }
                return n.ToUpperInvariant();
            }
            return a.name;
        }

        public void Pista(string texto, float segundos, bool grande = false)
        {
            if (pista == null) return;
            if (_pista != null) StopCoroutine(_pista);
            _pista = StartCoroutine(MostrarTexto(pista, texto, segundos));
        }

        public void Mensaje(string texto)
        {
            if (mensaje == null) return;
            if (_mensaje != null) StopCoroutine(_mensaje);
            _mensaje = StartCoroutine(MostrarTexto(mensaje, texto, 3.5f));
        }

        IEnumerator MostrarTexto(TMP_Text t, string texto, float segundos)
        {
            t.text = texto;
            t.alpha = 0;
            for (float e = 0; e < 0.3f; e += Time.unscaledDeltaTime) { t.alpha = e / 0.3f; yield return null; }
            t.alpha = 1;
            yield return new WaitForSecondsRealtime(segundos);
            for (float e = 0; e < 0.6f; e += Time.unscaledDeltaTime) { t.alpha = 1 - e / 0.6f; yield return null; }
            t.text = "";
        }

        public void Fundido(float desde, float hasta, float segundos)
        {
            if (fundido == null) return;
            if (_fundido != null) StopCoroutine(_fundido);
            _fundido = StartCoroutine(Fundir(desde, hasta, segundos));
        }

        IEnumerator Fundir(float a, float b, float s)
        {
            fundido.blocksRaycasts = b > 0.5f;
            for (float e = 0; e < s; e += Time.unscaledDeltaTime) { fundido.alpha = Mathf.Lerp(a, b, e / s); yield return null; }
            fundido.alpha = b;
        }

        // ------------------------------------------------------------------ recuerdo
        public IEnumerator MostrarRecuerdo(Sprite ilustracion, string titulo, string texto)
        {
            if (panelRecuerdo == null) yield break;
            Aviso(null);
            // En los finales la pantalla ya está en negro: el panel se dibuja justo encima del fundido para que se vea
            // la ilustración (debajo de los diálogos) y al cerrarse vuelve a su lugar.
            var tr = panelRecuerdo.transform;
            int lugar = tr.GetSiblingIndex();
            bool encima = fundido != null && fundido.alpha > 0.5f && fundido.transform.parent == tr.parent
                          && fundido.transform.GetSiblingIndex() > lugar;
            if (encima) tr.SetSiblingIndex(fundido.transform.GetSiblingIndex());
            panelRecuerdo.gameObject.SetActive(true);
            recuerdoImagen.sprite = ilustracion;
            recuerdoTitulo.text = titulo;
            recuerdoTexto.text = texto;
            recuerdoContinuar.text = "";
            for (float e = 0; e < 1.2f; e += Time.unscaledDeltaTime) { panelRecuerdo.alpha = e / 1.2f; yield return null; }
            panelRecuerdo.alpha = 1;
            yield return new WaitForSecondsRealtime(1.5f);
            recuerdoContinuar.text = $"[{NombreTecla(Controles.Interactuar)}] Continuar";
            while (!Controles.Interactuar.WasPressedThisFrame() && !Controles.Saltar.WasPressedThisFrame() && !EntradaSimulada.ConsumirAvance()) yield return null;
            AudioJuego.I.Ui(AudioJuego.B.uiSeleccionar);
            for (float e = 0; e < 0.8f; e += Time.unscaledDeltaTime) { panelRecuerdo.alpha = 1 - e / 0.8f; yield return null; }
            panelRecuerdo.gameObject.SetActive(false);
            if (encima) tr.SetSiblingIndex(lugar);
        }

        // ------------------------------------------------------------------ pausa y fin
        public void MostrarPausa(bool si)
        {
            if (panelPausa == null) return;
            panelPausa.SetActive(si);
            if (panelOpciones) panelOpciones.SetActive(false);
            if (panelControles) panelControles.SetActive(false);
            if (si && botonReanudar) EventSystem.current?.SetSelectedGameObject(botonReanudar.gameObject);
        }

        void MostrarOpciones(bool si)
        {
            panelOpciones.SetActive(si);
            panelPausa.SetActive(!si);
            var sel = si ? (volumenes != null && volumenes.Length > 0 ? volumenes[0].gameObject : null) : botonOpciones.gameObject;
            EventSystem.current?.SetSelectedGameObject(sel);
        }

        void MostrarControles(bool si)
        {
            panelControles.SetActive(si);
            panelPausa.SetActive(!si);
            EventSystem.current?.SetSelectedGameObject(si ? botonVolverControles.gameObject : botonControles.gameObject);
        }

        public void MostrarFinNivel(ResumenNivel r)
        {
            Aviso(null);
            if (panelFin == null) return;
            panelFin.SetActive(true);
            finTitulo.text = !string.IsNullOrEmpty(r.titulo) ? r.titulo : $"Nivel {r.numero} completado\n{r.nombre}";
            finResumen.text = r.Texto();
            Fundido(1f, 0f, 1f);
            // con siguiente nivel: Continuar, Menú principal y Jugar de nuevo; sin él, solo los dos últimos
            bool hay = botonFinSiguiente != null && Juego.I != null && !string.IsNullOrEmpty(Juego.I.siguienteEscena);
            var botones = new System.Collections.Generic.List<Button>();
            if (botonFinSiguiente) { botonFinSiguiente.gameObject.SetActive(hay); if (hay) botones.Add(botonFinSiguiente); }
            botones.Add(botonFinMenu);
            if (botonFinRepetir) botones.Add(botonFinRepetir);
            for (int i = 0; i < botones.Count; i++)
            {
                var rt = (RectTransform)botones[i].transform;
                rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, -72 - 22 * i);
                var n = new Navigation { mode = Navigation.Mode.Explicit };
                n.selectOnUp = botones[(i - 1 + botones.Count) % botones.Count];
                n.selectOnDown = botones[(i + 1) % botones.Count];
                botones[i].navigation = n;
            }
            EventSystem.current?.SetSelectedGameObject(botones[0].gameObject);
        }
    }

    /// <summary>Resumen del nivel terminado, armado con lo que de verdad pasó en la partida.</summary>
    public class ResumenNivel
    {
        public int numero;
        public string nombre, epilogo;
        public int recuerdos, recuerdosTotal, recuerdosSenda;
        public int latas, latasTotal, copal, copalTotal, copalUsado, tragos, botellasTotal, caidas;
        public int voluntadInicial, voluntadRecuerdos, voluntadTragos, voluntadFinal;
        public int retos, retosTotal, retosAciertos, retosFallos;
        public string titulo, nombreAciertos = "Parejas";
        public bool mostrarTiempo;
        public float segundos, segundosSecuencias;

        /// <summary>Minutos y segundos (m:ss).</summary>
        public static string Reloj(float s) { int t = Mathf.Max(0, Mathf.RoundToInt(s)); return $"{t / 60}:{t % 60:00}"; }

        const string Oro = "#FFC24A", Verde = "#9BD37A", Rojo = "#E0736A";
        const string Sep = "   ·   ";

        static string ConSigno(int v) => v.ToString("+0;-0");

        public string Texto()
        {
            var sb = new System.Text.StringBuilder();
            sb.Append($"Recuerdos de este nivel: {recuerdos}/{recuerdosTotal}");
            if (recuerdosSenda != recuerdos) sb.Append($"{Sep}En toda la senda: {recuerdosSenda}");
            sb.Append('\n');

            var objetos = new System.Collections.Generic.List<string>();
            if (latasTotal > 0) objetos.Add($"Latas de petróleo: {latas}/{latasTotal}");
            if (copalTotal > 0) objetos.Add($"Copal: {copal}/{copalTotal}" + (copalUsado > 0 ? $" (usaste {copalUsado})" : copal > 0 ? " (sin usar)" : ""));
            if (objetos.Count > 0) sb.Append(string.Join(Sep, objetos)).Append('\n');

            var otros = new System.Collections.Generic.List<string>();
            if (botellasTotal > 0)
                otros.Add(tragos == 0 ? $"Botellas: no bebiste ninguna (0/{botellasTotal})" : $"Botellas: bebiste {tragos} de {botellasTotal}");
            otros.Add(caidas == 0 ? "Sin caídas" : caidas == 1 ? "Caíste 1 vez" : $"Caíste {caidas} veces");
            sb.Append(string.Join(Sep, otros)).Append('\n');
            if (retosTotal > 0)
                sb.Append($"Ofrendas encendidas: {retos}/{retosTotal}{Sep}{nombreAciertos}: {retosAciertos} aciertos, {retosFallos} " + (retosFallos == 1 ? "fallo" : "fallos")).Append('\n');
            if (mostrarTiempo)
                sb.Append($"<color=#B8B2A6>Tiempo en el nivel: {Reloj(segundos)}" + (segundosSecuencias > 0 ? $" (ordenando secuencias: {Reloj(segundosSecuencias)})" : "") +
                          " · solo como dato, no afecta nada</color>").Append('\n');
            sb.Append('\n');

            // la Voluntad término a término: siempre suma exactamente el valor final
            sb.Append($"Voluntad: {voluntadInicial} al empezar");
            if (voluntadRecuerdos != 0) sb.Append($", <color={Verde}>{ConSigno(voluntadRecuerdos)} por recuerdos</color>");
            if (voluntadTragos != 0) sb.Append($", <color={Rojo}>{ConSigno(voluntadTragos)} por tragos</color>");
            int resto = voluntadFinal - voluntadInicial - voluntadRecuerdos - voluntadTragos;
            if (resto != 0) sb.Append($", {ConSigno(resto)} por otras causas");
            sb.Append($" = <color={Oro}>{voluntadFinal}</color>");

            if (!string.IsNullOrEmpty(epilogo)) sb.Append("\n\n").Append(epilogo);
            return sb.ToString();
        }
    }
}
