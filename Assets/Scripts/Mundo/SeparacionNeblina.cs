using UnityEngine;

namespace SendaDeAnimas
{
    /// <summary>
    /// Momento clave del Nivel 2 (GDD 4.3): en la neblina Hachi se adelanta y se pierde. Más adelante esperan dos perros
    /// negros idénticos; el verdadero lleva el paliacate rojo. Llegar al verdadero lo reúne con Juan y el impostor huye;
    /// acercarse al falso revela al Nahual e inicia una persecución hasta la luz de un altar.
    /// </summary>
    public class SeparacionNeblina : MonoBehaviour
    {
        public string evento = "neblina";
        [Tooltip("Donde espera el verdadero Hachi.")]
        public Transform puntoHachi;
        [Tooltip("El falso Hachi.")]
        public NahualIA nahual;
        [Tooltip("Neblina espesa que aparece mientras Hachi está perdido.")]
        public GameObject neblinaDensa;
        public float distanciaReunion = 1.3f;

        [TextArea] public string textoSeparacion = "Hachi se adelanta entre la neblina... ¡Hachi! ¿Dónde estás?";
        [TextArea] public string textoCorrecto = "¡Es Hachi, con el paliacate rojo de Rosita! Su ladrido delata al impostor, que huye.";
        [TextArea] public string textoEngano = "¡No es Hachi! No lleva el paliacate... ¡Es el Nahual! Corre a la luz del altar.";
        [TextArea] public string textoReunion = "Hachi sale de la neblina y vuelve a tu lado.";

        public bool Iniciada { get; private set; }
        public bool Resuelta { get; private set; }
        /// <summary>Juan llegó primero al verdadero Hachi (sin destapar al Nahual).</summary>
        public bool EligioCorrecto { get; private set; }

        void OnEnable()
        {
            DisparadorZona.AlEvento += AlEvento;
            if (nahual != null) { nahual.AlRevelarse += AlRevelarse; nahual.AlHuir += AlHuir; }
        }

        void OnDisable()
        {
            DisparadorZona.AlEvento -= AlEvento;
            if (nahual != null) { nahual.AlRevelarse -= AlRevelarse; nahual.AlHuir -= AlHuir; }
        }

        void Start() { if (neblinaDensa) neblinaDensa.SetActive(false); }

        void AlEvento(string id)
        {
            if (id != evento || Iniciada || HachiIA.I == null || puntoHachi == null) return;
            Iniciada = true;
            HachiIA.I.Separar(puntoHachi.position);
            if (neblinaDensa) neblinaDensa.SetActive(true);
            Juego.I?.Hud?.Pista(textoSeparacion, 6f);
        }

        void Update()
        {
            if (!Iniciada || Resuelta || Juego.Pausado) return;
            var j = JuanControlador.I;
            var h = HachiIA.I;
            if (j == null || h == null || j.Muerto || !h.Separado) return;
            Vector2 d = j.transform.position - h.transform.position;
            if (Mathf.Abs(d.x) > distanciaReunion || Mathf.Abs(d.y) > 1f) return;
            // encontró al verdadero
            bool sinEngano = nahual == null || nahual.EstadoActual == NahualIA.Estado.Acecho;
            EligioCorrecto = sinEngano;
            Resolver();
            h.Reunir();
            if (sinEngano)
            {
                nahual?.Revelar(false);
                Juego.I?.Hud?.Pista(textoCorrecto, 6f);
            }
        }

        void AlRevelarse(NahualIA n, bool persigue)
        {
            if (persigue && !Resuelta) Juego.I?.Hud?.Pista(textoEngano, 5f);
        }

        void AlHuir(NahualIA n)
        {
            if (HachiIA.I != null && HachiIA.I.Separado)
            {
                HachiIA.I.Reunir(true);
                Juego.I?.Hud?.Pista(textoReunion, 5f);
            }
            Resolver();
        }

        void Resolver()
        {
            Resuelta = true;
            if (neblinaDensa) neblinaDensa.SetActive(false);
        }
    }
}
