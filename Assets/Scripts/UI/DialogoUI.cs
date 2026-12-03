using System.Collections;
using TMPro;
using UnityEngine;

namespace SendaDeAnimas
{
    /// <summary>
    /// Diálogos (cuadro inferior con nombre), narración a pantalla completa y tarjetas de título.
    /// Todo usa tiempo real, así que funciona aunque el juego esté en pausa. E / ESPACIO avanzan.
    /// </summary>
    public class DialogoUI : MonoBehaviour
    {
        public static DialogoUI I { get; private set; }

        [Header("Diálogo")]
        public GameObject panelDialogo;
        public TMP_Text nombre, texto, continuar;

        [Header("Narración")]
        public CanvasGroup panelNarracion;
        public TMP_Text textoNarracion, continuarNarracion;

        [Header("Título")]
        public CanvasGroup panelTitulo;
        public TMP_Text titulo, subtitulo;

        public float letrasPorSegundo = 38f;
        public bool Ocupado { get; private set; }

        public static readonly Color ColorJuan = new Color(1f, 0.76f, 0.29f);
        public static readonly Color ColorNarrador = new Color(0.72f, 0.78f, 0.9f);

        void Awake()
        {
            I = this;
            if (panelDialogo) panelDialogo.SetActive(false);
            if (panelNarracion) { panelNarracion.alpha = 0; panelNarracion.gameObject.SetActive(false); }
            if (panelTitulo) { panelTitulo.alpha = 0; panelTitulo.gameObject.SetActive(false); }
        }

        void OnDestroy() { if (I == this) I = null; }

        static bool Avanzar() => Controles.Interactuar.WasPressedThisFrame() || Controles.Saltar.WasPressedThisFrame() || EntradaSimulada.ConsumirAvance();

        IEnumerator Escribir(TMP_Text t, string s, bool voz)
        {
            t.text = s;
            t.maxVisibleCharacters = 0;
            float n = 0;
            int ultimo = 0;
            yield return null;                               // que la pulsación que abrió el diálogo no lo salte
            while (t.maxVisibleCharacters < s.Length)
            {
                if (Avanzar()) { t.maxVisibleCharacters = s.Length; break; }
                n += Time.unscaledDeltaTime * letrasPorSegundo;
                t.maxVisibleCharacters = Mathf.Min(s.Length, Mathf.FloorToInt(n));
                if (voz && t.maxVisibleCharacters / 4 != ultimo / 4 && s[Mathf.Max(0, t.maxVisibleCharacters - 1)] != ' ')
                    AudioJuego.I.Sfx(AudioJuego.B.uiMover, null, 0.18f, 0.12f, Grupo.UI);
                ultimo = t.maxVisibleCharacters;
                yield return null;
            }
            yield return null;
        }

        IEnumerator EsperarAvance(TMP_Text indicador)
        {
            if (indicador) indicador.text = $"[{HUD.NombreTecla(Controles.Interactuar)}] >";
            float parpadeo = 0;
            while (!Avanzar())
            {
                parpadeo += Time.unscaledDeltaTime;
                if (indicador) indicador.alpha = 0.5f + 0.5f * Mathf.Sin(parpadeo * 5f);
                yield return null;
            }
            if (indicador) indicador.text = "";
            AudioJuego.I.Ui(AudioJuego.B.uiSeleccionar);
        }

        /// <summary>Una línea de diálogo con el nombre de quien habla.</summary>
        public IEnumerator Decir(string quien, string linea, Color? color = null)
        {
            Ocupado = true;
            Juego.I?.Hud?.Aviso(null);
            panelDialogo.SetActive(true);
            nombre.text = quien;
            nombre.color = color ?? ColorJuan;
            texto.fontStyle = string.IsNullOrEmpty(quien) ? FontStyles.Italic : FontStyles.Normal;
            continuar.text = "";
            yield return Escribir(texto, linea, !string.IsNullOrEmpty(quien));
            yield return EsperarAvance(continuar);
            panelDialogo.SetActive(false);
            Ocupado = false;
        }

        /// <summary>Narración sobre negro. Las líneas se muestran una tras otra.</summary>
        public IEnumerator Narrar(params string[] lineas)
        {
            Ocupado = true;
            Juego.I?.Hud?.Aviso(null);
            panelNarracion.gameObject.SetActive(true);
            if (panelNarracion.alpha < 1f)
                for (float e = 0; e < 1f; e += Time.unscaledDeltaTime) { panelNarracion.alpha = e; yield return null; }
            panelNarracion.alpha = 1;
            foreach (var l in lineas)
            {
                textoNarracion.alpha = 1;
                yield return Escribir(textoNarracion, l, false);
                yield return EsperarAvance(continuarNarracion);
                for (float e = 0; e < 0.4f; e += Time.unscaledDeltaTime) { textoNarracion.alpha = 1 - e / 0.4f; yield return null; }
                textoNarracion.text = "";
            }
            Ocupado = false;
        }

        public IEnumerator CerrarNarracion(float segundos = 1.2f)
        {
            if (!panelNarracion.gameObject.activeSelf) yield break;
            for (float e = 0; e < segundos; e += Time.unscaledDeltaTime) { panelNarracion.alpha = 1 - e / segundos; yield return null; }
            panelNarracion.alpha = 0;
            panelNarracion.gameObject.SetActive(false);
        }

        /// <summary>Tarjeta de título: "Prólogo" / "La casa vacía".</summary>
        public IEnumerator Titulo(string t, string sub, float segundos = 3.5f)
        {
            panelTitulo.gameObject.SetActive(true);
            titulo.text = t; subtitulo.text = sub;
            for (float e = 0; e < 1.2f; e += Time.unscaledDeltaTime) { panelTitulo.alpha = e / 1.2f; yield return null; }
            panelTitulo.alpha = 1;
            yield return new WaitForSecondsRealtime(segundos);
            for (float e = 0; e < 1.2f; e += Time.unscaledDeltaTime) { panelTitulo.alpha = 1 - e / 1.2f; yield return null; }
            panelTitulo.gameObject.SetActive(false);
        }
    }
}
