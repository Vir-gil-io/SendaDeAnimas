using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace SendaDeAnimas
{
    public enum Grupo { Musica, Efectos, Ambiente, Voces, UI }

    /// <summary>
    /// Reproductor central: efectos con fuentes reutilizables, música con fundido cruzado,
    /// ambientes en bucle y volúmenes del mixer. Persiste entre escenas.
    /// </summary>
    public class AudioJuego : MonoBehaviour
    {
        static AudioJuego _instancia;
        public static AudioJuego I
        {
            get
            {
                if (_instancia == null)
                {
                    var go = new GameObject("AudioJuego");
                    DontDestroyOnLoad(go);
                    _instancia = go.AddComponent<AudioJuego>();
                    _instancia.Iniciar();
                }
                return _instancia;
            }
        }

        public static BancoSonidos B => BancoSonidos.Instancia;
        public static bool HayInstancia => _instancia != null;

        readonly List<AudioSource> _pool = new List<AudioSource>();
        AudioSource _musA, _musB, _musActiva;
        readonly List<AudioSource> _ambientes = new List<AudioSource>();
        AudioClip _musicaPedida;
        Coroutine _fundido;

        public static readonly string[] ParametrosVolumen = { "VolMaster", "VolMusica", "VolEfectos", "VolAmbiente", "VolVoces", "VolUI" };

        void Iniciar()
        {
            for (int i = 0; i < 20; i++) _pool.Add(NuevaFuente("Efecto" + i));
            _musA = NuevaFuente("MusicaA"); _musB = NuevaFuente("MusicaB");
            foreach (var m in new[] { _musA, _musB }) { m.loop = true; m.outputAudioMixerGroup = GrupoMixer(Grupo.Musica); m.volume = 0; }
            AplicarVolumenesGuardados();
        }

        AudioSource NuevaFuente(string nombre)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(transform);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            return s;
        }

        public static AudioMixerGroup GrupoMixer(Grupo g)
        {
            var b = B;
            if (b == null) return null;
            switch (g)
            {
                case Grupo.Musica: return b.grupoMusica;
                case Grupo.Ambiente: return b.grupoAmbiente;
                case Grupo.Voces: return b.grupoVoces;
                case Grupo.UI: return b.grupoUI;
                default: return b.grupoEfectos;
            }
        }

        /// <summary>Configura una fuente posicional (para bucles de enemigos, farol, etc.).</summary>
        public static void Configurar(AudioSource s, Grupo g, bool posicional, float distMax = 16f)
        {
            s.outputAudioMixerGroup = GrupoMixer(g);
            s.playOnAwake = false;
            s.spatialBlend = posicional ? 0.85f : 0f;
            s.rolloffMode = AudioRolloffMode.Linear;
            s.minDistance = 2f;
            s.maxDistance = distMax;
            s.dopplerLevel = 0;
        }

        public void Sfx(AudioClip clip, Vector3? pos = null, float volumen = 1f, float variacionTono = 0.05f, Grupo g = Grupo.Efectos)
        {
            if (clip == null) return;
            AudioSource s = null;
            foreach (var p in _pool) if (!p.isPlaying) { s = p; break; }
            if (s == null) s = _pool[0];
            s.clip = clip;
            s.outputAudioMixerGroup = GrupoMixer(g);
            s.volume = volumen;
            s.pitch = 1f + Random.Range(-variacionTono, variacionTono);
            s.spatialBlend = pos.HasValue ? 0.8f : 0f;
            s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = 2f; s.maxDistance = 18f; s.dopplerLevel = 0;
            s.transform.position = pos ?? Vector3.zero;
            s.ignoreListenerPause = g == Grupo.UI;
            s.Play();
        }

        public void Sfx(AudioClip[] clips, Vector3? pos = null, float volumen = 1f, float variacionTono = 0.08f, Grupo g = Grupo.Efectos)
        {
            if (clips == null || clips.Length == 0) return;
            Sfx(clips[Random.Range(0, clips.Length)], pos, volumen, variacionTono, g);
        }

        public void Ui(AudioClip clip) => Sfx(clip, null, 0.8f, 0f, Grupo.UI);

        public void Musica(AudioClip clip, float fundido = 1.5f, float volumen = 0.8f)
        {
            if (clip == _musicaPedida) return;
            _musicaPedida = clip;
            if (_fundido != null) StopCoroutine(_fundido);
            _fundido = StartCoroutine(Cruzar(clip, fundido, volumen));
        }

        IEnumerator Cruzar(AudioClip clip, float t, float vol)
        {
            var sale = _musActiva;
            var entra = _musActiva == _musA ? _musB : _musA;
            if (clip != null)
            {
                entra.clip = clip; entra.volume = 0; entra.Play();
            }
            _musActiva = clip != null ? entra : null;
            float e = 0, vSale = sale != null ? sale.volume : 0;
            while (e < t)
            {
                e += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(e / t);
                if (sale != null) sale.volume = vSale * (1 - k);
                if (clip != null) entra.volume = vol * k;
                yield return null;
            }
            if (sale != null) { sale.Stop(); sale.volume = 0; }
        }

        public void Ambiente(params AudioClip[] clips)
        {
            foreach (var a in _ambientes) Destroy(a.gameObject);
            _ambientes.Clear();
            foreach (var c in clips)
            {
                if (c == null) continue;
                var s = NuevaFuente("Ambiente_" + c.name);
                s.clip = c; s.loop = true; s.volume = 0.55f; s.outputAudioMixerGroup = GrupoMixer(Grupo.Ambiente);
                s.Play();
                _ambientes.Add(s);
            }
        }

        /// <summary>1 = los grillos cantan; 0 = callados porque hay una leyenda o una Sombra cerca (GDD 1.5).</summary>
        public float CalmaGrillos { get; private set; } = 1f;

        /// <summary>
        /// Los grillos se callan antes del peligro: con una amenaza cerca bajan en poco más de un segundo y, cuando se
        /// aleja, vuelven poco a poco. Solo afecta al ambiente de grillos de la escena.
        /// </summary>
        public void ActualizarGrillos(bool peligroCerca)
        {
            CalmaGrillos = Mathf.MoveTowards(CalmaGrillos, peligroCerca ? 0f : 1f, Time.unscaledDeltaTime * (peligroCerca ? 0.8f : 0.25f));
            if (B == null || B.ambGrillos == null) return;
            foreach (var a in _ambientes)
                if (a != null && a.clip == B.ambGrillos) a.volume = 0.55f * CalmaGrillos;
        }

        public void DetenerTodo()
        {
            Musica(null, 0.8f);
            Ambiente();
            foreach (var p in _pool) p.Stop();
        }

        // ------------------------------------------------ volúmenes (lineal 0..1 <-> dB)
        public static float ADecibeles(float lineal) => lineal > 0.0001f ? 20f * Mathf.Log10(lineal) : -80f;

        public void Volumen(string parametro, float lineal)
        {
            PlayerPrefs.SetFloat("Senda." + parametro, lineal);
            if (B != null && B.mixer != null) B.mixer.SetFloat(parametro, ADecibeles(lineal));
        }

        public static float VolumenGuardado(string parametro) => PlayerPrefs.GetFloat("Senda." + parametro, 0.8f);

        static readonly string[] GruposEscena = { "VolEfectos", "VolAmbiente", "VolVoces" };
        Coroutine _acallar;

        /// <summary>
        /// Desvanece los efectos, las voces (La Llorona, las Sombras, Juan) y el ambiente para que solo se oiga la música
        /// y la interfaz; con <c>false</c> los devuelve al volumen que el jugador eligió. No cambia lo guardado en Opciones.
        /// </summary>
        public void AcallarEscena(bool acallar, float fundido = 1.5f)
        {
            if (_acallar != null) { StopCoroutine(_acallar); _acallar = null; }
            if (B == null || B.mixer == null) return;
            if (acallar) _acallar = StartCoroutine(FundirGruposEscena(fundido));
            else foreach (var p in GruposEscena) B.mixer.SetFloat(p, ADecibeles(VolumenGuardado(p)));
        }

        IEnumerator FundirGruposEscena(float t)
        {
            for (float e = 0; e < t; e += Time.unscaledDeltaTime)
            {
                foreach (var p in GruposEscena) B.mixer.SetFloat(p, ADecibeles(VolumenGuardado(p) * (1f - e / t)));
                yield return null;
            }
            foreach (var p in GruposEscena) B.mixer.SetFloat(p, -80f);
            foreach (var s in _pool) s.Stop();
            Ambiente();
            _acallar = null;
        }

        void AplicarVolumenesGuardados()
        {
            if (B == null || B.mixer == null) return;
            foreach (var p in ParametrosVolumen) B.mixer.SetFloat(p, ADecibeles(VolumenGuardado(p)));
        }
    }
}
