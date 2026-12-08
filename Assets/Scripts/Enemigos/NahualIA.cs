using System.Collections.Generic;
using UnityEngine;

namespace SendaDeAnimas
{
    /// <summary>
    /// El Nahual (GDD 4.5): Acecho (forma de perro negro idéntico a Hachi, pero sin el paliacate rojo; imita su ladrido)
    /// → Revelación (Juan se acerca al falso Hachi) → Persecución → Huida (al entrar en la luz de un altar).
    /// Huele a Juan: esconderse no sirve contra él. Lo detienen la luz de un altar, el copal y el ladrido de Hachi.
    /// </summary>
    public class NahualIA : MonoBehaviour, IAturdible, IReiniciable
    {
        public enum Estado { Acecho, Revelacion, Persecucion, Golpeando, Aturdido, Huida, Inactivo }

        [Header("Formas (hijos)")]
        public GameObject formaPerro;
        public GameObject formaBrujo;

        [Header("Comportamiento")]
        [Tooltip("Si está desactivado, espera fuera de escena hasta una persecución guionizada.")]
        public bool activoAlInicio = true;
        public float distanciaRevelacion = 1.6f;
        public float duracionRevelacion = 1.3f;
        public float velPersecucion = 4.7f, velHuida = 6.5f;
        public float perderRastro = 18f;
        public float intervaloLadrido = 5f;
        public LayerMask capaSuelo;

        public Estado EstadoActual => _estado;
        public bool Revelado => _estado != Estado.Acecho && _estado != Estado.Inactivo;
        public bool Persigue => _estado == Estado.Persecucion || _estado == Estado.Golpeando || _estado == Estado.Revelacion;
        public Vector3 Posicion => transform.position;
        public static readonly List<NahualIA> Todas = new List<NahualIA>();
        /// <summary>Se dispara cuando el Nahual se revela (true: va a perseguir; false: huye de inmediato).</summary>
        public event System.Action<NahualIA, bool> AlRevelarse;
        public event System.Action<NahualIA> AlHuir;

        Estado _estado;
        Animator _animPerro, _animBrujo;
        SpriteRenderer _srPerro, _srBrujo;
        Vector3 _inicio;
        float _timer, _timerLadrido, _yBase, _duracionAturdido = 5f, _alfa = 1f;
        bool _perseguirTrasRevelar, _huyoDefinitivo, _guionizado;
        string _animBrujoActual;

        void Awake()
        {
            _inicio = transform.position;
            _yBase = _inicio.y;
            if (formaPerro) { _animPerro = formaPerro.GetComponent<Animator>(); _srPerro = formaPerro.GetComponent<SpriteRenderer>(); }
            if (formaBrujo) { _animBrujo = formaBrujo.GetComponent<Animator>(); _srBrujo = formaBrujo.GetComponent<SpriteRenderer>(); }
        }

        void OnEnable() { Todas.Add(this); Registro.Aturdibles.Add(this); Registro.Reiniciables.Add(this); }
        void OnDisable() { Todas.Remove(this); Registro.Aturdibles.Remove(this); Registro.Reiniciables.Remove(this); }

        void Start() { Reiniciar(); }

        public static bool AlgunaCerca(Vector2 p, float r)
        {
            foreach (var n in Todas) if (n.Revelado && Vector2.Distance(n.transform.position, p) < r) return true;
            return false;
        }

        public static int NivelAmenaza()
        {
            foreach (var n in Todas) if (n.Persigue) return 2;
            return 0;
        }

        public void Reiniciar()
        {
            // si ya huyó de la luz de un altar, no vuelve; si Juan cayó durante la persecución, el engaño empieza otra vez
            transform.position = _inicio;
            _yBase = _inicio.y;
            _alfa = 1f;
            _guionizado = false;
            _animBrujoActual = null;
            if (_huyoDefinitivo || !activoAlInicio) Cambiar(Estado.Inactivo);
            else Cambiar(Estado.Acecho);
            _timerLadrido = Random.Range(1f, intervaloLadrido);
        }

        void Cambiar(Estado e)
        {
            _estado = e;
            _timer = 0;
            bool perro = e == Estado.Acecho;
            bool brujo = e != Estado.Acecho && e != Estado.Inactivo;
            if (formaPerro) formaPerro.SetActive(perro);
            if (formaBrujo) formaBrujo.SetActive(brujo);
            if (_srBrujo) _srBrujo.color = new Color(1, 1, 1, _alfa);
            switch (e)
            {
                case Estado.Acecho:
                    if (_animPerro) { _animPerro.SetBool("Sentado", true); _animPerro.SetFloat("Velocidad", 0); }
                    break;
                case Estado.Revelacion:
                    AnimBrujo("idle");
                    AudioJuego.I.Sfx(AudioJuego.B.nahualRevelacion, transform.position, 1f, 0.02f, Grupo.Voces);
                    AudioJuego.I.Sfx(AudioJuego.B.stingerSusto, null, 0.8f);
                    break;
                case Estado.Persecucion: AnimBrujo("chase"); break;
                case Estado.Golpeando: AnimBrujo("idle"); break;
                case Estado.Aturdido:
                    AnimBrujo("idle");
                    AudioJuego.I.Sfx(AudioJuego.B.nahualGrunido, transform.position, 0.8f, 0.1f, Grupo.Voces);
                    break;
                case Estado.Huida:
                    AnimBrujo("chase");
                    AudioJuego.I.Sfx(AudioJuego.B.nahualGrunido, transform.position, 1f, 0.05f, Grupo.Voces);
                    break;
            }
        }

        void AnimBrujo(string t)
        {
            if (_animBrujo == null || _animBrujoActual == t || !formaBrujo.activeInHierarchy) return;
            _animBrujoActual = t;
            _animBrujo.SetTrigger(t);
        }

        /// <summary>El falso Hachi muestra su verdadera forma. Si <paramref name="perseguir"/> es falso, huye enseguida.</summary>
        public void Revelar(bool perseguir)
        {
            if (_estado != Estado.Acecho) return;
            _perseguirTrasRevelar = perseguir;
            _animBrujoActual = null;
            Cambiar(Estado.Revelacion);
            AlRevelarse?.Invoke(this, perseguir);
        }

        /// <summary>Persecución guionizada: aparece en un punto ya transformado y persigue a Juan.</summary>
        public void ForzarPersecucion(Vector3 aparicion)
        {
            transform.position = new Vector3(aparicion.x, aparicion.y, 0);
            _yBase = aparicion.y;
            _alfa = 1f;
            _guionizado = true;
            _animBrujoActual = null;
            Cambiar(Estado.Persecucion);
            AudioJuego.I.Sfx(AudioJuego.B.nahualRevelacion, transform.position, 1f, 0.02f, Grupo.Voces);
        }

        void Update()
        {
            if (Juego.Pausado) return;
            var j = JuanControlador.I;
            _timer += Time.deltaTime;
            float objetivo = transform.position.x, vel = 0;
            switch (_estado)
            {
                case Estado.Inactivo: return;
                case Estado.Acecho:
                    if (j == null) break;
                    if (_srPerro) _srPerro.flipX = j.transform.position.x < transform.position.x;
                    // imita el ladrido de Hachi para atraer a Juan
                    _timerLadrido -= Time.deltaTime;
                    if (_timerLadrido <= 0 && Vector2.Distance(j.transform.position, transform.position) < 14f)
                    {
                        _timerLadrido = intervaloLadrido * Random.Range(0.8f, 1.3f);
                        _animPerro?.SetTrigger("Ladrar");
                        AudioJuego.I.Sfx(AudioJuego.B.nahualLadridoFalso, transform.position, 0.9f, 0.04f, Grupo.Voces);
                    }
                    if (!j.Muerto && Mathf.Abs(j.transform.position.x - transform.position.x) < distanciaRevelacion
                        && Mathf.Abs(j.transform.position.y - transform.position.y) < 1f)
                        Revelar(true);
                    break;
                case Estado.Revelacion:
                    if (j != null && _srBrujo) _srBrujo.flipX = j.transform.position.x < transform.position.x;
                    if (_timer >= duracionRevelacion) Cambiar(_perseguirTrasRevelar ? Estado.Persecucion : Estado.Huida);
                    break;
                case Estado.Persecucion:
                    if (j == null || j.Muerto) { Cambiar(Estado.Golpeando); break; }
                    // la luz de los altares lo hace huir (si Juan está en ella o si el Nahual entra en ella)
                    if (j.EnZonaSegura || ZonaSegura.Dentro(transform.position)) { Huir(); break; }
                    if (!_guionizado && Vector2.Distance(j.transform.position, transform.position) > perderRastro) { Huir(); break; }
                    objetivo = j.transform.position.x; vel = velPersecucion;
                    Tocar(j);
                    break;
                case Estado.Golpeando:
                    if (_timer > 1.1f && j != null && !j.Muerto) Cambiar(Estado.Persecucion);
                    break;
                case Estado.Aturdido:
                    if (_timer > _duracionAturdido) Cambiar(Estado.Persecucion);
                    break;
                case Estado.Huida:
                {
                    float lejos = j != null ? Mathf.Sign(transform.position.x - j.transform.position.x) : 1f;
                    if (lejos == 0) lejos = 1f;
                    objetivo = transform.position.x + lejos * 5f; vel = velHuida;
                    _alfa = Mathf.MoveTowards(_alfa, 0f, Time.deltaTime / 2f);
                    if (_srBrujo) _srBrujo.color = new Color(1, 1, 1, _alfa);
                    if (_alfa <= 0f) { _huyoDefinitivo = true; Cambiar(Estado.Inactivo); }
                    break;
                }
            }
            Mover(objetivo, vel);
        }

        void Huir()
        {
            Cambiar(Estado.Huida);
            AlHuir?.Invoke(this);
            Juego.I?.Hud?.Mensaje("La luz del altar hace huir al Nahual.");
        }

        void Mover(float objetivoX, float vel)
        {
            if (vel <= 0) return;
            float x = transform.position.x;
            float nx = Mathf.MoveTowards(x, objetivoX, vel * Time.deltaTime);
            if (Mathf.Abs(nx - x) > 0.001f && _srBrujo) _srBrujo.flipX = nx < x;
            // corre pegado al terreno (sube rocas, no plataformas de madera)
            var hit = Physics2D.Raycast(new Vector2(nx, transform.position.y + 3f), Vector2.down, 8f, capaSuelo);
            if (hit.collider != null) _yBase = Mathf.Lerp(_yBase, hit.point.y, Time.deltaTime * 8f);
            transform.position = new Vector3(nx, _yBase, 0);
        }

        void Tocar(JuanControlador j)
        {
            if (j.Muerto || j.Invulnerable) return;
            float dx = Mathf.Abs(j.transform.position.x - transform.position.x);
            float dy = j.transform.position.y - transform.position.y;
            if (dx > 0.6f || dy > 0.9f || dy < -1.2f) return;
            // lo huele aunque esté escondido
            if (j.Herido) j.Morir(CausaMuerte.Nahual);
            else j.RecibirGolpe(CausaMuerte.Nahual, transform.position);
            Cambiar(Estado.Golpeando);
        }

        public void Aturdir(float segundos)
        {
            if (!Revelado || _estado == Estado.Huida) return;
            _duracionAturdido = segundos;
            Cambiar(Estado.Aturdido);
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.3f, 0.3f, 0.6f);
            Gizmos.DrawWireCube(transform.position + Vector3.up * 0.5f, new Vector3(distanciaRevelacion * 2, 1, 0));
        }
    }
}
