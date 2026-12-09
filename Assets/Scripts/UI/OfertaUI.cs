using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SendaDeAnimas
{
    /// <summary>
    /// La última copa del Charro Negro (GDD 2.6). Rechazarla siempre es posible, pero hay que mantener la tecla:
    /// con poca Voluntad tarda más y la mano de Juan tiembla. Aceptarla basta con una pulsación.
    /// </summary>
    public class OfertaUI : MonoBehaviour
    {
        public GameObject panel;
        public TMP_Text titulo, texto, opcionRechazar, opcionAceptar, ayuda;
        public Image barraRechazo;

        public static bool Activo { get; private set; }
        public static OfertaUI I { get; private set; }

        /// <summary>0: Rechazar; 1: Aceptar.</summary>
        public int Opcion { get; private set; }
        public float Progreso01 { get; private set; }
        public float SegundosRechazo { get; private set; }
        /// <summary>Resultado de la última oferta: 1 rechazó, 2 aceptó, 0 sin decidir.</summary>
        public int Resultado { get; private set; }

        static readonly Color Oro = new Color(1f, 0.76f, 0.29f), Normal = new Color(0.86f, 0.84f, 0.8f);

        int _simulada;           // 1: mantener «rechazar»; 2: aceptar
        float _ejeV;
        Vector2 _posRechazar;

        void Awake()
        {
            I = this;
            if (panel) panel.SetActive(false);
            if (opcionRechazar) _posRechazar = opcionRechazar.rectTransform.anchoredPosition;
        }

        void OnDestroy() { if (I == this) { I = null; Activo = false; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Limpiar() { Activo = false; }

        /// <summary>Tiempo que hay que mantener la tecla para rechazar, según la Voluntad (0-100).</summary>
        public static float TiempoRechazo(int voluntad) => Mathf.Lerp(4f, 1f, Mathf.Clamp01(voluntad / 100f));

        /// <summary>Para las pruebas: 1 mantiene «rechazar» hasta decidir; 2 acepta.</summary>
        public void Simular(int decision) => _simulada = decision;

        public IEnumerator Preguntar(string frase)
        {
            Activo = true;
            Resultado = 0;
            Opcion = 0;
            Progreso01 = 0;
            int voluntad = DatosPartida.Actual.voluntad;
            SegundosRechazo = TiempoRechazo(voluntad);
            titulo.text = "El Charro Negro";
            texto.text = frase;
            string tecla = HUD.NombreTecla(Controles.Interactuar);
            ayuda.text = $"[{ControlesTactiles.T("W/S", "Arriba/Abajo")}] elegir    [{tecla}] mantener para rechazar · pulsar para aceptar    Voluntad: {voluntad}";
            panel.SetActive(true);
            yield return null;
            while (Resultado == 0)
            {
                if (Juego.Pausado) { yield return null; continue; }
                float v = Controles.Vertical;
                if ((v < -0.5f && _ejeV >= -0.5f) || (v > 0.5f && _ejeV <= 0.5f)) { Opcion = 1 - Opcion; AudioJuego.I.Ui(AudioJuego.B.uiMover); }
                _ejeV = v;
                if (_simulada == 2) Opcion = 1;
                if (_simulada == 1) Opcion = 0;
                bool mantiene = Controles.Interactuar.IsPressed() || Controles.Saltar.IsPressed() || _simulada == 1;
                bool pulso = Controles.Interactuar.WasPressedThisFrame() || Controles.Saltar.WasPressedThisFrame() || _simulada == 2;

                if (Opcion == 1)
                {
                    Progreso01 = Mathf.MoveTowards(Progreso01, 0, Time.unscaledDeltaTime);
                    if (pulso) Resultado = 2;
                }
                else
                {
                    // la mano tiembla: con menos Voluntad cuesta más sostener el «no»
                    if (mantiene) Progreso01 += Time.unscaledDeltaTime / SegundosRechazo;
                    else Progreso01 = Mathf.MoveTowards(Progreso01, 0, Time.unscaledDeltaTime * 0.5f);
                    if (Progreso01 >= 1f) { Progreso01 = 1f; Resultado = 1; }
                }
                Pintar(mantiene && Opcion == 0, voluntad);
                yield return null;
            }
            _simulada = 0;
            AudioJuego.I.Ui(AudioJuego.B.uiSeleccionar);
            yield return new WaitForSecondsRealtime(0.4f);
            panel.SetActive(false);
            if (opcionRechazar) opcionRechazar.rectTransform.anchoredPosition = _posRechazar;
            Activo = false;
        }

        void Pintar(bool temblando, int voluntad)
        {
            opcionRechazar.text = (Opcion == 0 ? "> " : "  ") + "Rechazar la copa";
            opcionAceptar.text = (Opcion == 1 ? "> " : "  ") + "Aceptar la copa";
            opcionRechazar.color = Opcion == 0 ? Oro : Normal;
            opcionAceptar.color = Opcion == 1 ? Oro : Normal;
            if (barraRechazo) barraRechazo.fillAmount = Progreso01;
            float amp = temblando ? Mathf.Lerp(3f, 0.6f, voluntad / 100f) : 0f;
            opcionRechazar.rectTransform.anchoredPosition = _posRechazar + new Vector2(Random.Range(-amp, amp), Random.Range(-amp, amp) * 0.5f);
        }
    }
}
