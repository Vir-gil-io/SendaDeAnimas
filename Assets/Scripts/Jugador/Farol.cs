using UnityEngine;
using UnityEngine.Rendering.Universal;
using SendaDeAnimas.Utilidades;

namespace SendaDeAnimas
{
    /// <summary>
    /// Farol de petróleo (GDD 2.4): 120 s de combustible, cada lata recupera 45 s.
    /// La luz deja ver, pero La Llorona percibe a Juan cuando el farol está encendido cerca de ella.
    /// </summary>
    public class Farol : MonoBehaviour
    {
        public Light2D luz;
        public SpriteVariantSwap variante;
        public float combustibleMax = 120f;
        public float consumoPorSegundo = 1f;
        public float intensidadBase = 1.7f;

        public bool Encendido { get; private set; } = true;
        public bool Visible => Encendido && !_oculto;
        public float Combustible
        {
            get => DatosPartida.Actual.combustible;
            set => DatosPartida.Actual.combustible = Mathf.Clamp(value, 0f, combustibleMax);
        }
        public float Proporcion => Combustible / combustibleMax;

        bool _oculto;
        AudioSource _llama;
        float _semilla;

        void Start()
        {
            _semilla = Random.value * 10f;
            _llama = gameObject.AddComponent<AudioSource>();
            AudioJuego.Configurar(_llama, Grupo.Efectos, true, 8f);
            _llama.clip = AudioJuego.B != null ? AudioJuego.B.farolLlamaLoop : null;
            _llama.loop = true;
            _llama.volume = 0.35f;
            if (Combustible <= 0f) Encendido = false;
            Aplicar();
        }

        void Update()
        {
            if (Juego.Pausado) return;
            if (Visible)
            {
                Combustible -= consumoPorSegundo * Time.deltaTime;
                if (Combustible <= 0f)
                {
                    Encendido = false;
                    AudioJuego.I.Sfx(AudioJuego.B.farolSinCombustible, transform.position);
                    Aplicar();
                }
            }
            if (luz != null && luz.enabled)
            {
                float temblor = Mathf.PerlinNoise(_semilla, Time.time * 6f);
                float poco = Proporcion < 0.15f ? 0.6f + 0.4f * Mathf.PerlinNoise(_semilla + 3, Time.time * 14f) : 1f;
                luz.intensity = intensidadBase * (0.88f + 0.18f * temblor) * poco;
            }
        }

        public void Alternar()
        {
            if (!Encendido && Combustible <= 0f)
            {
                AudioJuego.I.Sfx(AudioJuego.B.farolSinCombustible, transform.position);
                return;
            }
            Encendido = !Encendido;
            AudioJuego.I.Sfx(Encendido ? AudioJuego.B.farolEncender : AudioJuego.B.farolApagar, transform.position, 0.8f);
            Aplicar();
        }

        public void Encender(bool si)
        {
            if (si && Combustible <= 0f) return;
            Encendido = si;
            Aplicar();
        }

        /// <summary>Mientras Juan está escondido o muerto la luz queda oculta (sin cambiar si está encendido).</summary>
        public void Ocultar(bool oculto) { _oculto = oculto; Aplicar(); }

        public void Recargar(float segundos)
        {
            Combustible += segundos;
            if (!Encendido) { Encendido = true; Aplicar(); }
        }

        void Aplicar()
        {
            if (luz != null) luz.enabled = Visible;
            if (variante != null) variante.usarVariante = !Encendido;
            if (_llama != null)
            {
                if (Visible && !_llama.isPlaying && _llama.clip != null) _llama.Play();
                else if (!Visible && _llama.isPlaying) _llama.Stop();
            }
        }
    }
}
