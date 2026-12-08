using System.Collections.Generic;
using UnityEngine;

namespace SendaDeAnimas
{
    /// <summary>
    /// La Lechuza (GDD 4.5): Vuelo en círculos → Alerta (farol encendido dentro de 10 u) → Picada (ataque en línea
    /// recta) → Retirada (vuelve a lo alto). Si el farol está apagado, no puede detectar al jugador.
    /// La alerta dura un instante (chillido): si Juan apaga el farol a tiempo, la Lechuza lo pierde y sigue volando.
    /// </summary>
    public class LechuzaIA : MonoBehaviour, IAturdible, IReiniciable
    {
        public enum Estado { Vuelo, Alerta, Picada, Retirada, Aturdida }

        [Header("Vuelo en círculos (alrededor del punto donde aparece)")]
        public float radioX = 4.5f;
        public float radioY = 0.9f;
        [Tooltip("Radianes por segundo.")]
        public float velAngular = 0.75f;

        [Header("Ataque")]
        [Tooltip("Distancia a la que ve la luz del farol (GDD: 10 unidades).")]
        public float deteccion = 10f;
        public float tiempoAlerta = 0.9f;
        public float velPicada = 9.5f;
        public float velRetirada = 4.5f;
        [Tooltip("Segundos tras volver a lo alto antes de poder atacar otra vez.")]
        public float descanso = 2.5f;
        public LayerMask capaSuelo;

        public Estado EstadoActual => _estado;
        public Vector3 Posicion => transform.position;
        public static readonly List<LechuzaIA> Todas = new List<LechuzaIA>();

        Estado _estado;
        Animator _anim;
        SpriteRenderer _sr;
        AudioSource _aleteo;
        Vector3 _centro, _destino, _dir;
        float _angulo, _timer, _listaDesde, _recorrido, _duracionAturdida = 5f;
        bool _golpeo;
        string _animActual;

        void Awake()
        {
            _anim = GetComponent<Animator>();
            _sr = GetComponent<SpriteRenderer>();
            _centro = transform.position;
        }

        void OnEnable() { Todas.Add(this); Registro.Aturdibles.Add(this); Registro.Reiniciables.Add(this); }
        void OnDisable() { Todas.Remove(this); Registro.Aturdibles.Remove(this); Registro.Reiniciables.Remove(this); }

        void Start()
        {
            _aleteo = gameObject.AddComponent<AudioSource>();
            AudioJuego.Configurar(_aleteo, Grupo.Efectos, true, 14f);
            _aleteo.clip = AudioJuego.B?.lechuzaAleteoLoop; _aleteo.loop = true; _aleteo.volume = 0.75f;
            _aleteo.time = Random.Range(0f, 1.5f);
            if (_aleteo.clip != null) _aleteo.Play();
            _angulo = Random.Range(0f, Mathf.PI * 2f);
            Reiniciar();
        }

        public static bool AlgunaCerca(Vector2 p, float r)
        {
            foreach (var l in Todas) if (Vector2.Distance(l.transform.position, p) < r) return true;
            return false;
        }

        public static int NivelAmenaza()
        {
            foreach (var l in Todas) if (l._estado == Estado.Alerta || l._estado == Estado.Picada) return 1;
            return 0;
        }

        public void Reiniciar()
        {
            transform.position = PuntoVuelo(_angulo);
            _animActual = null;
            Cambiar(Estado.Vuelo);
            _listaDesde = Time.time + descanso;
        }

        Vector3 PuntoVuelo(float a) => _centro + new Vector3(Mathf.Cos(a) * radioX, Mathf.Sin(a) * radioY, 0);

        void Cambiar(Estado e)
        {
            _estado = e;
            _timer = 0;
            switch (e)
            {
                case Estado.Vuelo: Anim("fly"); break;
                case Estado.Alerta:
                    Anim("alert");
                    AudioJuego.I.Sfx(AudioJuego.B.lechuzaChillido, transform.position, 0.9f, 0.05f, Grupo.Voces);
                    break;
                case Estado.Picada:
                    Anim("dive");
                    AudioJuego.I.Sfx(AudioJuego.B.lechuzaPicada, transform.position, 1f);
                    break;
                case Estado.Retirada: Anim("retreat"); break;
                case Estado.Aturdida: Anim("retreat"); AudioJuego.I.Sfx(AudioJuego.B.lechuzaChillido, transform.position, 0.6f, 0.2f, Grupo.Voces); break;
            }
        }

        void Anim(string t)
        {
            if (_animActual == t || _anim == null) return;
            _animActual = t;
            _anim.SetTrigger(t);
        }

        /// <summary>Solo la luz del farol la guía: apagado, escondido o en la luz de un altar, Juan es invisible para ella.</summary>
        public bool VeLuz(JuanControlador j)
        {
            if (j == null || j.Muerto || j.Escondido || j.EnZonaSegura || j.farol == null || !j.farol.Visible) return false;
            return Vector2.Distance(transform.position, Cuerpo(j)) < deteccion;
        }

        static Vector2 Cuerpo(JuanControlador j) => (Vector2)j.transform.position + new Vector2(0, 0.8f);

        void Update()
        {
            if (Juego.Pausado) return;
            var j = JuanControlador.I;
            _timer += Time.deltaTime;
            switch (_estado)
            {
                case Estado.Vuelo:
                {
                    _angulo += velAngular * Time.deltaTime;
                    var p = PuntoVuelo(_angulo);
                    Orientar(p.x - transform.position.x);
                    transform.position = Vector3.MoveTowards(transform.position, p, 6f * Time.deltaTime);
                    if (Time.time >= _listaDesde && VeLuz(j)) Cambiar(Estado.Alerta);
                    break;
                }
                case Estado.Alerta:
                    // se detiene en el aire y chilla: es el aviso para apagar el farol
                    if (j != null) Orientar(j.transform.position.x - transform.position.x);
                    if (!VeLuz(j)) { Cambiar(Estado.Vuelo); _listaDesde = Time.time + 1f; break; }
                    if (_timer >= tiempoAlerta)
                    {
                        _destino = Cuerpo(j);
                        _dir = ((Vector2)_destino - (Vector2)transform.position).normalized;
                        _recorrido = Vector2.Distance(transform.position, _destino) + 3f;
                        _golpeo = false;
                        Cambiar(Estado.Picada);
                    }
                    break;
                case Estado.Picada:
                {
                    // línea recta hacia donde estaba Juan: si se movió a tiempo, la picada falla
                    float paso = velPicada * Time.deltaTime;
                    var previa = transform.position;
                    var nueva = previa + _dir * paso;
                    _recorrido -= paso;
                    bool choca = Physics2D.Raycast(transform.position, _dir, paso + 0.3f, capaSuelo).collider != null;
                    Orientar(_dir.x);
                    if (!choca) transform.position = nueva;
                    if (!_golpeo) Tocar(j, previa);
                    if (choca || _recorrido <= 0) Cambiar(Estado.Retirada);
                    break;
                }
                case Estado.Retirada:
                {
                    var arriba = PuntoVuelo(_angulo);
                    Orientar(arriba.x - transform.position.x);
                    transform.position = Vector3.MoveTowards(transform.position, arriba, velRetirada * Time.deltaTime);
                    if (Vector2.Distance(transform.position, arriba) < 0.15f) { Cambiar(Estado.Vuelo); _listaDesde = Time.time + descanso; }
                    break;
                }
                case Estado.Aturdida:
                    transform.position += Vector3.up * Mathf.Sin(_timer * 9f) * 0.3f * Time.deltaTime;
                    if (_timer > _duracionAturdida) Cambiar(Estado.Retirada);
                    break;
            }
        }

        void Orientar(float dx) { if (Mathf.Abs(dx) > 0.01f) _sr.flipX = dx < 0; }

        /// <summary>Golpea si Juan quedó cerca del tramo recorrido en este cuadro (no se lo salta aunque el juego vaya lento).</summary>
        void Tocar(JuanControlador j, Vector2 desde)
        {
            if (j == null || j.Muerto || j.Invulnerable || j.Escondido || j.EnZonaSegura) return;
            Vector2 a = desde, b = transform.position, c = Cuerpo(j);
            float t = (b - a).sqrMagnitude > 1e-6f ? Mathf.Clamp01(Vector2.Dot(c - a, b - a) / (b - a).sqrMagnitude) : 0f;
            if (Vector2.Distance(a + (b - a) * t, c) > 0.75f) return;
            _golpeo = true;
            if (j.Herido) j.Morir(CausaMuerte.Lechuza);
            else j.RecibirGolpe(CausaMuerte.Lechuza, transform.position);
        }

        public void Aturdir(float segundos)
        {
            _duracionAturdida = segundos;
            Cambiar(Estado.Aturdida);
        }

        void OnDrawGizmosSelected()
        {
            var c = Application.isPlaying ? _centro : transform.position;
            Gizmos.color = new Color(0.9f, 0.8f, 0.5f, 0.6f);
            for (int i = 0; i < 24; i++)
            {
                float a = i / 24f * Mathf.PI * 2, b = (i + 1) / 24f * Mathf.PI * 2;
                Gizmos.DrawLine(c + new Vector3(Mathf.Cos(a) * radioX, Mathf.Sin(a) * radioY), c + new Vector3(Mathf.Cos(b) * radioX, Mathf.Sin(b) * radioY));
            }
            Gizmos.DrawWireSphere(transform.position, deteccion);
        }
    }
}
