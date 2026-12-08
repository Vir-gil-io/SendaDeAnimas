using System.Collections.Generic;
using UnityEngine;

namespace SendaDeAnimas
{
    /// <summary>
    /// La Llorona (GDD 4.5): Patrulla → Alerta (oye un ruido dentro de 8 u y va a su origen) → Persecución
    /// (percibe a Juan no escondido) → Búsqueda (6 s) → Patrulla. Con copal: Aturdida 5 s.
    /// Solo persigue a Juan si lo ve de frente, a su misma altura y sin terreno de por medio, o si percibe la luz
    /// de su farol. Si Juan está en una plataforma o roca más alta, no lo ve (aunque su recorrido flota sobre ellas).
    /// </summary>
    public class LloronaIA : MonoBehaviour, IAturdible, IReiniciable
    {
        public enum Estado { Patrulla, Alerta, Persecucion, Busqueda, Aturdida, Golpeando, Inactiva }

        [Header("Recorrido")]
        public float limiteIzq = -5f;
        public float limiteDer = 5f;
        [Tooltip("Si está desactivada, la Llorona espera fuera de escena hasta una persecución guionizada.")]
        public bool activaAlInicio = true;

        [Header("Velocidades (u/s)")]
        public float velPatrulla = 1.1f, velAlerta = 2.4f, velPersecucion = 5.0f, velBusqueda = 1.6f;

        [Header("Sentidos")]
        public float oidoMax = 8f;
        [Tooltip("Distancia a la que ve a Juan de frente (sin luz).")]
        public float vision = 4.2f;
        [Tooltip("Distancia a la que percibe la luz del farol, mire hacia donde mire.")]
        public float percepcionFarol = 6f;
        [Tooltip("Diferencia de altura máxima para verlo de frente.")]
        public float alturaVision = 1.1f;
        [Tooltip("Segundos sin verlo antes de pasar a búsqueda.")]
        public float memoriaVista = 2.5f;
        public float perderRastro = 12f;
        public float duracionBusqueda = 6f;
        public LayerMask capaSuelo;

        public Estado EstadoActual => _estado;
        public Vector3 Posicion => transform.position;
        public static readonly List<LloronaIA> Todas = new List<LloronaIA>();

        Estado _estado;
        Animator _anim;
        SpriteRenderer _sr;
        AudioSource _voz;
        Vector3 _inicio;
        float _limIzq0, _limDer0;
        float _objetivoX, _timer, _timerLamento, _yBase, _ultimoVisto;
        int _sentido = 1;
        string _animActual;
        bool _guionizada;           // persecución guionizada: oye los pasos de Juan aunque no lo vea
        float _revisadoX, _revisadoHasta = -99f;     // último lugar que buscó sin encontrar nada

        void Awake()
        {
            _anim = GetComponent<Animator>();
            _sr = GetComponent<SpriteRenderer>();
            _inicio = transform.position;
            _yBase = transform.position.y;
            _limIzq0 = limiteIzq; _limDer0 = limiteDer;
        }

        void OnEnable() { Todas.Add(this); Registro.Aturdibles.Add(this); Registro.Reiniciables.Add(this); Ruido.AlEmitir += Oir; }
        void OnDisable() { Todas.Remove(this); Registro.Aturdibles.Remove(this); Registro.Reiniciables.Remove(this); Ruido.AlEmitir -= Oir; }

        void Start()
        {
            _voz = gameObject.AddComponent<AudioSource>();
            AudioJuego.Configurar(_voz, Grupo.Voces, true, 18f);
            _voz.clip = AudioJuego.B?.lloronaLlantoLoop; _voz.loop = true; _voz.volume = 0.8f;
            Reiniciar();
        }

        public static bool AlgunaCerca(Vector2 p, float r)
        {
            foreach (var l in Todas)
                if (l._estado != Estado.Inactiva && Vector2.Distance(l.transform.position, p) < r) return true;
            return false;
        }

        public static int NivelAmenaza()
        {
            int n = 0;
            foreach (var l in Todas)
            {
                if (l._estado == Estado.Persecucion) return 2;
                if (l._estado == Estado.Alerta || l._estado == Estado.Busqueda) n = 1;
            }
            return n;
        }

        public void Reiniciar()
        {
            transform.position = _inicio;
            _yBase = _inicio.y;
            limiteIzq = _limIzq0; limiteDer = _limDer0;
            _animActual = null;
            _guionizada = false;
            _revisadoHasta = -99f;
            if (activaAlInicio) Cambiar(Estado.Patrulla); else Cambiar(Estado.Inactiva);
            _objetivoX = limiteDer;
        }

        void Cambiar(Estado e)
        {
            _estado = e;
            _timer = 0;
            if (e != Estado.Persecucion) _guionizada = false;
            bool visible = e != Estado.Inactiva;
            _sr.enabled = visible;
            foreach (var l in GetComponentsInChildren<UnityEngine.Rendering.Universal.Light2D>(true)) l.enabled = visible;
            if (_voz != null) { if (visible && !_voz.isPlaying) _voz.Play(); else if (!visible) _voz.Stop(); }
            switch (e)
            {
                case Estado.Patrulla: Anim("patrol"); break;
                case Estado.Alerta: Anim("alert"); AudioJuego.I.Sfx(AudioJuego.B.lloronaGrito, transform.position, 0.9f, 0.05f, Grupo.Voces); break;
                case Estado.Persecucion: Anim("chase"); _ultimoVisto = Time.time; break;
                case Estado.Busqueda: Anim("search"); break;
                case Estado.Aturdida: Anim("stunned"); AudioJuego.I.Sfx(AudioJuego.B.lloronaAturdida, transform.position, 1f, 0.05f, Grupo.Voces); break;
                case Estado.Golpeando: Anim("wail"); break;
            }
        }

        void Anim(string t)
        {
            if (_animActual == t || _anim == null) return;
            _animActual = t;
            _anim.SetTrigger(t);
        }

        void Oir(Vector2 origen, float radio)
        {
            if (_estado == Estado.Aturdida || _estado == Estado.Inactiva || _estado == Estado.Golpeando || _estado == Estado.Persecucion) return;
            float d = Vector2.Distance(origen, transform.position);
            // si ya está buscando justo ahí, el mismo ruido no alarga la búsqueda (p. ej., la respiración de Juan escondido):
            // termina de buscar y se va, en vez de quedarse encima del escondite para siempre
            if (_estado == Estado.Busqueda && Mathf.Abs(origen.x - _objetivoX) < 1.2f) return;
            // un ruido leve donde acaba de buscar sin encontrar nada tampoco la hace volver enseguida
            if (radio < 3f && Time.time < _revisadoHasta && Mathf.Abs(origen.x - _revisadoX) < 1.5f) return;
            if (d <= Mathf.Min(radio, oidoMax))
            {
                _objetivoX = origen.x;
                if (_estado != Estado.Alerta) Cambiar(Estado.Alerta);
                _timer = 0;
            }
        }

        bool PercibeJuan(JuanControlador j)
        {
            if (j == null || j.Muerto || j.EnZonaSegura) return false;
            Vector2 ojos = (Vector2)transform.position + new Vector2(0, 1.1f);
            Vector2 cuerpo = (Vector2)j.transform.position + new Vector2(0, 0.8f);
            float d = Vector2.Distance(ojos, cuerpo);
            if (j.Escondido)
                return d < 1.5f && Time.time - j.UltimoJadeo < 1.2f;      // la delata el jadeo
            bool libre = Physics2D.Linecast(ojos, cuerpo, capaSuelo).collider == null;   // rocas y plataformas tapan
            if (!libre) return false;
            float dx = cuerpo.x - ojos.x;
            bool deFrente = Mathf.Abs(dx) < 0.4f || Mathf.Sign(dx) == _sentido;
            bool mismaAltura = Mathf.Abs(j.transform.position.y - transform.position.y) < alturaVision;
            // sobre una plataforma o una roca más alta queda fuera de su vista (la orilla sí la ve desde el agua)
            bool elevado = j.transform.position.y - transform.position.y > 0.5f && SobreElevacion(j.transform.position);
            if (deFrente && mismaAltura && !elevado && Mathf.Abs(dx) < vision) return true;
            return j.farol != null && j.farol.Visible && d < percepcionFarol;      // la luz se ve desde cualquier lado
        }

        static bool SobreElevacion(Vector2 pie)
        {
            Vector2 p = pie + Vector2.down * 0.1f;
            var col = Physics2D.OverlapPoint(p, LayerMask.GetMask("Suelo", "Plataforma"));
            if (col == null) return false;
            if (col.gameObject.layer == LayerMask.NameToLayer("Plataforma")) return true;
            var tm = col.GetComponent<UnityEngine.Tilemaps.Tilemap>();
            if (tm == null) return false;
            var t = tm.GetTile(tm.WorldToCell(p));
            return t != null && t.name.Contains("Roca");
        }

        void Update()
        {
            if (Juego.Pausado) return;
            var j = JuanControlador.I;
            _timer += Time.deltaTime;
            float vel = 0;
            switch (_estado)
            {
                case Estado.Inactiva: return;
                case Estado.Patrulla:
                    vel = velPatrulla;
                    if (Mathf.Abs(transform.position.x - _objetivoX) < 0.2f) _objetivoX = _objetivoX > (limiteIzq + limiteDer) / 2 ? limiteIzq : limiteDer;
                    _timerLamento -= Time.deltaTime;
                    if (_timerLamento <= 0) { _timerLamento = Random.Range(6f, 11f); AudioJuego.I.Sfx(AudioJuego.B.lamentos, transform.position, 0.9f, 0.05f, Grupo.Voces); }
                    if (PercibeJuan(j)) Cambiar(Estado.Persecucion);
                    break;
                case Estado.Alerta:
                    vel = _timer < 0.7f ? 0 : velAlerta;
                    if (PercibeJuan(j)) Cambiar(Estado.Persecucion);
                    else if (Mathf.Abs(transform.position.x - _objetivoX) < 0.3f) Cambiar(Estado.Busqueda);
                    break;
                case Estado.Persecucion:
                    vel = velPersecucion;
                    if (PercibeJuan(j) || (_guionizada && j != null && !j.Muerto && !j.Escondido && !j.EnZonaSegura))
                    { _ultimoVisto = Time.time; _objetivoX = j.transform.position.x; }
                    if (j == null || j.Muerto || j.Escondido || j.EnZonaSegura || Time.time - _ultimoVisto > memoriaVista
                        || Vector2.Distance(j.transform.position, transform.position) > perderRastro)
                        Cambiar(Estado.Busqueda);           // va al último lugar donde lo vio
                    break;
                case Estado.Busqueda:
                    vel = Mathf.Abs(transform.position.x - _objetivoX) > 0.3f ? velBusqueda : 0;
                    if (vel == 0 && _timer > 1.5f && Mathf.Repeat(_timer, 2f) < Time.deltaTime) { _sentido = -_sentido; _sr.flipX = _sentido < 0; }
                    if (PercibeJuan(j)) Cambiar(Estado.Persecucion);
                    else if (_timer > duracionBusqueda)
                    {
                        _revisadoX = _objetivoX; _revisadoHasta = Time.time + 12f;
                        _objetivoX = Mathf.Clamp(transform.position.x, limiteIzq, limiteDer);
                        Cambiar(Estado.Patrulla);
                    }
                    break;
                case Estado.Aturdida:
                    if (_timer > _duracionAturdida) Cambiar(Estado.Busqueda);
                    break;
                case Estado.Golpeando:
                    if (_timer > 1.6f) Cambiar(Estado.Busqueda);
                    break;
            }
            Mover(vel);
            Tocar(j);
        }

        void Mover(float vel)
        {
            if (vel <= 0) return;
            float x = transform.position.x, y = transform.position.y;
            // Las zonas seguras solo la detienen mientras Juan está resguardado en una; si no, las cruza de paso
            // (p. ej., en la persecución final aparece detrás del último altar y debe seguir a Juan hasta el molino).
            var j = JuanControlador.I;
            bool resguardado = j != null && j.EnZonaSegura;
            float destino = resguardado ? ZonaSegura.Expulsar(_objetivoX, y, x) : _objetivoX;
            if (_estado == Estado.Patrulla) destino = Mathf.Clamp(destino, limiteIzq, limiteDer);
            float nx = Mathf.MoveTowards(x, destino, vel * Time.deltaTime);
            if (resguardado && !ZonaSegura.Dentro(new Vector2(x, y))) nx = ZonaSegura.Expulsar(nx, y, x);
            if (Mathf.Abs(nx - x) > 0.001f) { _sentido = nx > x ? 1 : -1; _sr.flipX = _sentido < 0; }
            // flota siguiendo el terreno
            var hit = Physics2D.Raycast(new Vector2(nx, transform.position.y + 3f), Vector2.down, 8f, capaSuelo);
            if (hit.collider != null) _yBase = Mathf.Lerp(_yBase, hit.point.y, Time.deltaTime * 4f);
            transform.position = new Vector3(nx, _yBase, 0);
        }

        void Tocar(JuanControlador j)
        {
            if (j == null || j.Muerto || j.Invulnerable || _estado == Estado.Aturdida || _estado == Estado.Golpeando) return;
            if (j.EnZonaSegura) return;
            float dx = Mathf.Abs(j.transform.position.x - transform.position.x);
            float dy = Mathf.Abs(j.transform.position.y - transform.position.y);
            bool delatado = j.Escondido && Time.time - j.UltimoJadeo < 1.2f;
            if (dx < 0.55f && dy < 1.2f && (!j.Escondido || delatado))
            {
                bool eraHerido = j.Herido;
                if (j.Escondido) j.SalirEscondite();
                if (eraHerido)
                {
                    Anim("grab");
                    _animActual = "grab";
                    AudioJuego.I.Sfx(AudioJuego.B.lloronaAtrapa, transform.position, 1f, 0.03f, Grupo.Voces);
                    j.Morir(CausaMuerte.Llorona);
                    _estado = Estado.Golpeando; _timer = -2f;
                }
                else if (j.RecibirGolpe(CausaMuerte.Llorona, transform.position))
                {
                    Cambiar(Estado.Golpeando);
                    _objetivoX = j.transform.position.x;
                }
            }
        }

        float _duracionAturdida = 5f;

        public void Aturdir(float segundos)
        {
            if (_estado == Estado.Inactiva) return;
            _duracionAturdida = segundos;
            Cambiar(Estado.Aturdida);
        }

        /// <summary>Persecución guionizada: aparece en un punto y persigue a Juan.</summary>
        public void ForzarPersecucion(Vector3 aparicion)
        {
            transform.position = new Vector3(aparicion.x, aparicion.y, 0);
            _yBase = aparicion.y;
            var j = JuanControlador.I;
            _objetivoX = j != null ? j.transform.position.x : aparicion.x + 10f;
            limiteIzq = Mathf.Min(limiteIzq, aparicion.x); limiteDer = Mathf.Max(limiteDer, aparicion.x + 30f);
            Cambiar(Estado.Persecucion);
            _guionizada = true;
            AudioJuego.I.Sfx(AudioJuego.B.lloronaGrito, transform.position, 1f, 0.02f, Grupo.Voces);
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.7f, 0.8f, 1f, 0.6f);
            Gizmos.DrawLine(new Vector3(limiteIzq, transform.position.y + 0.5f), new Vector3(limiteDer, transform.position.y + 0.5f));
            Gizmos.DrawWireSphere(transform.position, oidoMax);
        }
    }
}
