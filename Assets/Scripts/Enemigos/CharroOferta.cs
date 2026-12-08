using System.Collections;
using UnityEngine;

namespace SendaDeAnimas
{
    /// <summary>
    /// El Charro Negro en la cantina (GDD 4.5, «Oferta»): cuando Juan llega a la barra le ofrece la última copa.
    /// Si la acepta, el juego termina en el final «Fiesta eterna». Si la rechaza, el Charro se ríe, desaparece y
    /// vuelve a caballo para perseguirlo hasta el Puente del Alba.
    /// </summary>
    public class CharroOferta : MonoBehaviour
    {
        public GameObject arte;
        [Tooltip("Evento de DisparadorZona que inicia la oferta.")]
        public string evento = "oferta";
        [TextArea] public string frase = "Ándale, Juan... una última copa. Aquí la fiesta nunca se acaba y nadie te va a reclamar nada.";
        [TextArea] public string respuestaRechazo = "¡Nadie le dice que no al Charro Negro! Corre, Juan... a ver si llegas al Puente del Alba.";

        public bool EnCurso { get => _enCurso; private set { _enCurso = value; AlgunaEnCurso = value; } }
        /// <summary>Hay una oferta en curso (la música no cambia mientras tanto).</summary>
        public static bool AlgunaEnCurso { get; private set; }
        bool _enCurso;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Limpiar() { AlgunaEnCurso = false; }

        Animator _anim;
        SpriteRenderer _sr;

        void Awake()
        {
            if (arte) { _anim = arte.GetComponent<Animator>(); _sr = arte.GetComponent<SpriteRenderer>(); }
        }

        void OnEnable() => DisparadorZona.AlEvento += AlEvento;
        void OnDisable() { DisparadorZona.AlEvento -= AlEvento; if (_enCurso) AlgunaEnCurso = false; }

        void Start()
        {
            // si ya la rechazó (al reaparecer o al continuar la partida), el Charro ya no espera en la barra
            if (DatosPartida.Actual.charroRechazado && arte) arte.SetActive(false);
        }

        void AlEvento(string e)
        {
            if (e != evento || EnCurso || DatosPartida.Actual.charroRechazado) return;
            StartCoroutine(Ofrecer());
        }

        IEnumerator Ofrecer()
        {
            EnCurso = true;
            var j = JuanControlador.I;
            j?.Bloquear(true);
            if (_sr && j) _sr.flipX = j.transform.position.x < transform.position.x;
            AudioJuego.I.Sfx(AudioJuego.B.charroEspuelas, transform.position, 0.9f);
            AudioJuego.I.Musica(AudioJuego.B.musicaCantinaDistorsionada, 1.5f, 0.7f);
            if (_anim) _anim.SetTrigger("offer");
            yield return new WaitForSeconds(0.8f);
            var ui = OfertaUI.I;
            if (ui == null) { EnCurso = false; j?.Bloquear(false); yield break; }
            yield return ui.Preguntar(frase);

            if (ui.Resultado == 2)
            {
                // acepta la copa: la música no se detiene
                DatosPartida.Actual.tragosAceptados++;
                Juego.I?.FinalMalo();
                yield break;
            }

            DatosPartida.Actual.charroRechazado = true;
            DatosPartida.Guardar();
            if (_anim) _anim.SetTrigger("laugh");
            AudioJuego.I.Sfx(AudioJuego.B.charroRisa, transform.position, 1f, 0f, Grupo.Voces);
            Juego.I?.Hud?.Pista(respuestaRechazo, 5f);
            yield return new WaitForSeconds(1.6f);
            // se desvanece entre el humo de la cantina
            if (_sr)
                for (float t = 0; t < 1f; t += Time.deltaTime) { _sr.color = new Color(1, 1, 1, 1 - t); yield return null; }
            if (arte) arte.SetActive(false);
            Juego.I?.ReanudarMusica();
            j?.Bloquear(false);
            EnCurso = false;
        }
    }
}
