using System.Collections.Generic;
using UnityEngine;

namespace SendaDeAnimas
{
    /// <summary>
    /// Las Sombras, los Olvidados (GDD 4.5): Deriva (invisibles, lentas) → Acercamiento → Arrastre
    /// (Juan pulsa repetidamente para soltarse) → Disipación (ladrido de Hachi). Solo Hachi las percibe.
    /// </summary>
    public class SombraIA : MonoBehaviour, IReiniciable
    {
        public enum Estado { Deriva, Acercamiento, Arrastre, Revelada, Disipada, Retirada }

        public float radioDeriva = 3f;
        public float velDeriva = 0.6f, velAcercamiento = 1.5f;
        public float deteccion = 4.5f;
        public float alfaOculta = 0.07f;
        public float reaparecerTras = 20f;

        public static readonly List<SombraIA> Todas = new List<SombraIA>();
        public Estado EstadoActual => _estado;
        public bool Activa => _estado != Estado.Disipada;

        Estado _estado;
        Animator _anim;
        SpriteRenderer _sr;
        AudioSource _susurros;
        Vector3 _hogar;
        float _timer, _alfa, _objetivoX, _bob;
        string _animActual;

        void Awake()
        {
            _anim = GetComponent<Animator>();
            _sr = GetComponent<SpriteRenderer>();
            _hogar = transform.position;
            _bob = Random.value * 6f;
        }

        void OnEnable() { Todas.Add(this); Registro.Reiniciables.Add(this); }
        void OnDisable() { Todas.Remove(this); Registro.Reiniciables.Remove(this); }

        void Start()
        {
            _susurros = gameObject.AddComponent<AudioSource>();
            AudioJuego.Configurar(_susurros, Grupo.Voces, true, 9f);
            _susurros.clip = AudioJuego.B?.sombrasSusurrosLoop; _susurros.loop = true; _susurros.volume = 0.7f;
            _susurros.time = Random.Range(0f, 3f);
            _susurros.Play();
            Reiniciar();
        }

        public void Reiniciar()
        {
            transform.position = _hogar;
            _animActual = null;
            Cambiar(Estado.Deriva);
            _alfa = alfaOculta;
        }

        void Cambiar(Estado e)
        {
            _estado = e; _timer = 0;
            switch (e)
            {
                case Estado.Deriva: Anim("drift"); _objetivoX = _hogar.x + Random.Range(-radioDeriva, radioDeriva); break;
                case Estado.Acercamiento: Anim("approach"); break;
                case Estado.Arrastre: Anim("grab"); break;
                case Estado.Revelada: Anim("reveal"); break;
                case Estado.Disipada: Anim("dissipate"); break;
                case Estado.Retirada: Anim("drift"); break;
            }
        }

        void Anim(string t)
        {
            if (_animActual == t || _anim == null) return;
            _animActual = t; _anim.SetTrigger(t);
        }

        void Update()
        {
            if (Juego.Pausado) return;
            var j = JuanControlador.I;
            _timer += Time.deltaTime;
            float objetivoAlfa = alfaOculta;
            float vel = 0;
            switch (_estado)
            {
                case Estado.Deriva:
                    vel = velDeriva;
                    if (Mathf.Abs(transform.position.x - _objetivoX) < 0.1f) _objetivoX = _hogar.x + Random.Range(-radioDeriva, radioDeriva);
                    if (Detecta(j)) Cambiar(Estado.Acercamiento);
                    break;
                case Estado.Acercamiento:
                    vel = velAcercamiento;
                    if (j != null) _objetivoX = j.transform.position.x;
                    if (!Detecta(j, 1.5f)) Cambiar(Estado.Retirada);
                    else if (Mathf.Abs(j.transform.position.x - transform.position.x) < 0.5f && !j.Invulnerable && !j.Atrapado)
                    {
                        Cambiar(Estado.Arrastre);
                        j.IniciarForcejeo(this);
                    }
                    break;
                case Estado.Arrastre:
                    objetivoAlfa = 0.85f;
                    if (j != null && !j.Atrapado && !j.Muerto) Cambiar(Estado.Retirada);
                    break;
                case Estado.Revelada:
                    objetivoAlfa = 0.95f;
                    if (_timer > 1.2f) { Cambiar(Estado.Disipada); AudioJuego.I.Sfx(AudioJuego.B.sombraDisipar, transform.position); }
                    break;
                case Estado.Disipada:
                    objetivoAlfa = _timer < 0.5f ? 0.9f : 0f;
                    if (_susurros.isPlaying) _susurros.Stop();
                    if (_timer > reaparecerTras) { transform.position = _hogar; _susurros.Play(); Cambiar(Estado.Deriva); }
                    break;
                case Estado.Retirada:
                    vel = velAcercamiento;
                    _objetivoX = _hogar.x;
                    if (_timer > 3f || Mathf.Abs(transform.position.x - _hogar.x) < 0.2f) Cambiar(Estado.Deriva);
                    break;
            }
            if (vel > 0)
            {
                float nx = Mathf.MoveTowards(transform.position.x, ZonaSegura.Expulsar(_objetivoX, transform.position.y, transform.position.x), vel * Time.deltaTime);
                if (Mathf.Abs(nx - transform.position.x) > 0.001f) _sr.flipX = nx < transform.position.x;
                transform.position = new Vector3(nx, _hogar.y + Mathf.Sin(Time.time * 1.7f + _bob) * 0.08f, 0);
            }
            _alfa = Mathf.MoveTowards(_alfa, objetivoAlfa, Time.deltaTime * 3f);
            var c = _sr.color; c.a = _alfa; _sr.color = c;
        }

        bool Detecta(JuanControlador j, float extra = 0f)
        {
            if (j == null || j.Muerto || j.Escondido || j.EnZonaSegura) return false;
            return Vector2.Distance(j.transform.position, transform.position) < deteccion + extra
                   && Mathf.Abs(j.transform.position.x - _hogar.x) < radioDeriva + deteccion + 2f;
        }

        public void Soltar(bool juanGano)
        {
            if (_estado != Estado.Arrastre) return;
            Cambiar(Estado.Retirada);
            if (juanGano) transform.position += new Vector3(JuanControlador.I != null && JuanControlador.I.transform.position.x > transform.position.x ? -1.2f : 1.2f, 0, 0);
        }

        /// <summary>El ladrido de Hachi revela a la Sombra 2 s y la disipa (GDD 4.4).</summary>
        public void Revelar()
        {
            if (_estado == Estado.Disipada || _estado == Estado.Revelada) return;
            var j = JuanControlador.I;
            if (_estado == Estado.Arrastre && j != null && j.Atrapado) j.LiberarDeSombra();
            Cambiar(Estado.Revelada);
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.4f, 0.2f, 0.6f, 0.6f);
            Gizmos.DrawWireCube(_hogar == Vector3.zero ? transform.position : _hogar, new Vector3(radioDeriva * 2, 1.5f, 0));
        }
    }
}
