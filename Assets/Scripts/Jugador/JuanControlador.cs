using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SendaDeAnimas
{
    /// <summary>
    /// Juan: movimiento, estamina, ruido, escondites, salud sin barra de vida, tentación y copal
    /// (GDD 2.4, 2.5 y 4.4). Juan nunca ataca: solo evita, se esconde o huye.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(CapsuleCollider2D), typeof(Animator))]
    public class JuanControlador : MonoBehaviour
    {
        public static JuanControlador I { get; private set; }

        [Header("Movimiento")]
        public float velCaminar = 2.6f;
        public float velCorrer = 5.5f;
        public float velAgachado = 1.2f;
        public float multiplicadorHerido = 0.65f;
        public float fuerzaSalto = 9.4f;
        public float aceleracion = 45f;
        public LayerMask capaSuelo;

        [Header("Estamina (4 s de carrera, 6 s de recarga)")]
        public float estaminaMax = 4f;
        public float recargaCompleta = 6f;
        [Tooltip("Segundos de respiro tras dejar de correr antes de que la estamina empiece a recuperarse.")]
        public float retrasoRecarga = 0.6f;

        [Header("Respiración en los escondites")]
        [Tooltip("Segundos que Juan aguanta la respiración (más que una pasada de patrulla de La Llorona).")]
        public float aguanteRespiracion = 10f;

        [Header("Radios de ruido (unidades)")]
        public float ruidoCaminar = 2f, ruidoCorrer = 6f, ruidoAgua = 8f, ruidoAguaAgachado = 4f, ruidoAterrizar = 3f, ruidoJadeo = 5f;

        [Header("Copal")]
        public float radioCopal = 3.5f;
        public float aturdimientoCopal = 5f;
        public GameObject fxCopal;

        [Header("Referencias")]
        public Farol farol;

        enum Estado { Normal, Escondido, Ocupado, Atrapado, Muerto, Bloqueado }
        Estado _estado = Estado.Normal;

        public bool Escondido => _estado == Estado.Escondido;
        public bool Muerto => _estado == Estado.Muerto;
        public bool Atrapado => _estado == Estado.Atrapado;
        public bool Bloqueado => _estado == Estado.Bloqueado;
        public bool EnSuelo => _enSuelo;
        public bool Herido { get; private set; }
        public bool Ebrio => Time.time < _ebrioHasta;
        public bool Invulnerable => Time.time < _invulnerableHasta || _estado == Estado.Muerto || _estado == Estado.Bloqueado;
        public bool EnZonaSegura => ZonaSegura.Dentro(transform.position);
        public float Estamina { get; private set; }
        /// <summary>Durante la persecución del Charro Negro (secuencia guiada) correr no agota la estamina.</summary>
        public bool Adrenalina { get; set; }
        public float Estamina01 => estaminaMax > 0 ? Estamina / estaminaMax : 1f;
        public bool Agotado => _agotado;
        public bool Corriendo => _corriendo;
        public int Direccion { get; private set; } = 1;
        public Escondite EsconditeActual { get; private set; }
        public float Respiracion01 { get; private set; } = 1f;
        public bool ContieneRespiracion { get; private set; }
        public bool NecesitaContener { get; private set; }
        public float Forcejeo01 => _forcejeoNecesario > 0 ? (float)_forcejeoPulsos / _forcejeoNecesario : 0f;
        public float UltimoJadeo { get; private set; } = -99f;

        Rigidbody2D _rb;
        CapsuleCollider2D _col;
        Animator _anim;
        SpriteRenderer _sr;
        Vector2 _tamNormal, _offNormal;
        bool _enSuelo, _agachado, _corriendo, _agotado;
        float _coyote, _bufferSalto, _timerPaso, _ocupadoHasta, _invulnerableHasta, _ebrioHasta, _vyPrevia, _ultimaCarrera = -99f;
        int _enAgua;
        Collider2D _sueloActual;
        readonly List<Interactuable> _cercanos = new List<Interactuable>();
        AudioSource _respiracion, _latidos;
        SombraIA _sombraQueAtrapa;
        int _forcejeoPulsos, _forcejeoNecesario;
        float _forcejeoHasta, _ruidoRespiracion, _entradaEscondite;

        void Awake()
        {
            I = this;
            _rb = GetComponent<Rigidbody2D>();
            _col = GetComponent<CapsuleCollider2D>();
            _anim = GetComponent<Animator>();
            _sr = GetComponent<SpriteRenderer>();
            _tamNormal = _col.size; _offNormal = _col.offset;
            Estamina = estaminaMax;
            _rb.gravityScale = 3f;
            _rb.freezeRotation = true;
            if (farol == null) farol = GetComponent<Farol>();
        }

        void Start()
        {
            _respiracion = gameObject.AddComponent<AudioSource>();
            AudioJuego.Configurar(_respiracion, Grupo.Efectos, false);
            _respiracion.clip = AudioJuego.B?.respiracionLoop; _respiracion.loop = true; _respiracion.volume = 0f;
            _respiracion.Play();
            _latidos = gameObject.AddComponent<AudioSource>();
            AudioJuego.Configurar(_latidos, Grupo.Efectos, false);
            _latidos.loop = true; _latidos.volume = 0.7f;
        }

        void OnDestroy() { if (I == this) I = null; }

        // ------------------------------------------------------------------ ciclo
        void Update()
        {
            if (Juego.Pausado) return;
            ComprobarSuelo();
            switch (_estado)
            {
                case Estado.Normal: ActualizarNormal(); break;
                case Estado.Escondido: ActualizarEscondido(); break;
                case Estado.Atrapado: ActualizarForcejeo(); break;
                case Estado.Ocupado: if (Time.time >= _ocupadoHasta) _estado = Estado.Normal; break;
            }
            ActualizarSonidosCuerpo();
            ActualizarAnimator();
            _vyPrevia = _rb.linearVelocity.y;
        }

        void FixedUpdate()
        {
            if (_estado != Estado.Normal)
            {
                if (_rb.bodyType == RigidbodyType2D.Dynamic)
                    _rb.linearVelocity = new Vector2(Mathf.MoveTowards(_rb.linearVelocity.x, 0, aceleracion * Time.fixedDeltaTime), _rb.linearVelocity.y);
                return;
            }
            float h = Controles.Horizontal;
            if (Mathf.Abs(h) < 0.2f) h = 0;
            float vmax = _agachado ? velAgachado : (_corriendo ? velCorrer : velCaminar);
            if (Herido) vmax *= multiplicadorHerido;
            float objetivo = Mathf.Sign(h) * (Mathf.Abs(h) > 0 ? vmax : 0);
            float vx = Mathf.MoveTowards(_rb.linearVelocity.x, objetivo, aceleracion * Time.fixedDeltaTime);
            _rb.linearVelocity = new Vector2(vx, _rb.linearVelocity.y);
        }

        void ComprobarSuelo()
        {
            bool antes = _enSuelo;
            Vector2 p = (Vector2)transform.position + new Vector2(0, 0.03f);
            _sueloActual = Physics2D.OverlapBox(p, new Vector2(0.34f, 0.1f), 0f, capaSuelo);
            _enSuelo = _sueloActual != null && _rb.linearVelocity.y <= 0.05f;
            if (_enSuelo) _coyote = 0.1f; else _coyote -= Time.deltaTime;
            if (_enSuelo && !antes && _vyPrevia < -4f && _estado == Estado.Normal)
            {
                AudioJuego.I.Sfx(AudioJuego.B.aterrizaje, transform.position, 0.7f);
                EmitirRuido(_enAgua > 0 ? ruidoAgua : ruidoAterrizar);
            }
        }

        void ActualizarNormal()
        {
            float h = Controles.Horizontal;
            if (h > 0.2f) Direccion = 1; else if (h < -0.2f) Direccion = -1;
            _sr.flipX = Direccion < 0;

            // agacharse (sin ruido)
            bool quiereAgachar = Controles.Agachar.IsPressed() && _enSuelo;
            if (quiereAgachar != _agachado)
            {
                _agachado = quiereAgachar;
                _col.size = _agachado ? new Vector2(_tamNormal.x, 0.85f) : _tamNormal;
                _col.offset = _agachado ? new Vector2(_offNormal.x, 0.44f) : _offNormal;
                if (_agachado) AudioJuego.I.Sfx(AudioJuego.B.agacharse, transform.position, 0.5f);
            }

            // correr consume estamina
            bool moviendo = Mathf.Abs(h) > 0.2f;
            if (_agotado && Estamina >= 1f) _agotado = false;
            _corriendo = moviendo && !_agachado && Controles.Correr.IsPressed() && !_agotado && Estamina > 0f;
            if (_corriendo)
            {
                if (!Adrenalina) Estamina -= Time.deltaTime;
                _ultimaCarrera = Time.time;
                if (Estamina <= 0f) { Estamina = 0f; _agotado = true; }
            }
            else if (Time.time - _ultimaCarrera > retrasoRecarga)      // se recupera poco a poco tras un respiro
                Estamina = Mathf.Min(estaminaMax, Estamina + estaminaMax / recargaCompleta * Time.deltaTime);

            // salto corto con tolerancia
            if (Controles.Saltar.WasPressedThisFrame()) _bufferSalto = 0.12f; else _bufferSalto -= Time.deltaTime;
            if (_bufferSalto > 0 && _coyote > 0 && !_agachado)
            {
                _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, fuerzaSalto);
                _anim.SetTrigger("Saltar");
                AudioJuego.I.Sfx(AudioJuego.B.salto, transform.position, 0.6f);
                _bufferSalto = 0; _coyote = 0;
            }

            // pasos y ruido
            if (_enSuelo && Mathf.Abs(_rb.linearVelocity.x) > 0.3f)
            {
                float intervalo = _agachado ? 0.6f : (_corriendo ? 0.28f : 0.42f);
                if (Herido) intervalo *= 1.25f;
                _timerPaso += Time.deltaTime;
                if (_timerPaso >= intervalo) { _timerPaso = 0; Paso(); }
            }
            else _timerPaso = 0.3f;

            // acciones
            if (Controles.Farol.WasPressedThisFrame() && farol != null) farol.Alternar();
            if (Controles.Copal.WasPressedThisFrame()) UsarCopal();
            if (Controles.Hachi.WasPressedThisFrame() && HachiIA.I != null) HachiIA.I.AlternarOrden();
            var obj = Objetivo();
            Juego.I?.Hud?.Aviso(obj != null ? obj.accion : null);
            if (obj != null && Controles.Interactuar.WasPressedThisFrame()) obj.Interactuar(this);
        }

        void Paso()
        {
            var b = AudioJuego.B;
            bool agua = _enAgua > 0;
            bool madera = !agua && _sueloActual != null && _sueloActual.name.Contains("Plataforma");
            var clips = agua ? b.pasosAgua : (madera ? b.pasosMadera : b.pasosTierra);
            AudioJuego.I.Sfx(clips, transform.position, _agachado ? 0.25f : (_corriendo ? 0.8f : 0.5f));
            float r = agua ? (_agachado ? ruidoAguaAgachado : ruidoAgua) : (_agachado ? 0f : (_corriendo ? ruidoCorrer : ruidoCaminar));
            EmitirRuido(r);
        }

        public void EmitirRuido(float radio)
        {
            if (radio <= 0) return;
            Ruido.Emitir(transform.position, Ebrio ? radio * 2f : radio);
        }

        void ActualizarAnimator()
        {
            _anim.SetFloat("Velocidad", _estado == Estado.Normal ? Mathf.Abs(_rb.linearVelocity.x) : 0f);
            _anim.SetFloat("VelocidadVertical", _rb.linearVelocity.y);
            _anim.SetBool("EnSuelo", _enSuelo || _estado != Estado.Normal);
            _anim.SetBool("Corriendo", _corriendo && _estado == Estado.Normal);
            _anim.SetBool("Agachado", _agachado && _estado == Estado.Normal);
            _anim.SetBool("Herido", Herido);
            int mirada = 0;
            if (_estado == Estado.Normal && _enSuelo && Mathf.Abs(_rb.linearVelocity.x) < 0.1f)
            {
                float v = Controles.Vertical;
                mirada = v > 0.5f ? 1 : (v < -0.5f ? -1 : 0);
            }
            _anim.SetInteger("Mirada", mirada);
        }

        void ActualizarSonidosCuerpo()
        {
            float objetivo = (Estamina < 1.5f && _estado == Estado.Normal) || Herido ? 0.55f : 0f;
            if (_respiracion != null) _respiracion.volume = Mathf.MoveTowards(_respiracion.volume, objetivo, Time.deltaTime);
            bool peligro = _estado == Estado.Escondido && (LloronaIA.AlgunaCerca(transform.position, 7f) || LechuzaIA.AlgunaCerca(transform.position, 7f) || NahualIA.AlgunaCerca(transform.position, 7f) || CharroJinete.AlgunoCerca(transform.position, 9f));
            var clip = NecesitaContener ? AudioJuego.B?.latidosRapidosLoop : AudioJuego.B?.latidosLoop;
            if (_latidos != null)
            {
                if (peligro)
                {
                    if (_latidos.clip != clip) { _latidos.clip = clip; _latidos.Play(); }
                    else if (!_latidos.isPlaying) _latidos.Play();
                }
                else if (_latidos.isPlaying) _latidos.Stop();
            }
        }

        // ------------------------------------------------------------------ interacción
        void OnTriggerEnter2D(Collider2D o)
        {
            var i = o.GetComponentInParent<Interactuable>();
            if (i != null && !_cercanos.Contains(i)) _cercanos.Add(i);
        }

        void OnTriggerExit2D(Collider2D o)
        {
            var i = o.GetComponentInParent<Interactuable>();
            if (i != null) _cercanos.Remove(i);
        }

        Interactuable Objetivo()
        {
            Interactuable mejor = null;
            float d = float.MaxValue;
            for (int k = _cercanos.Count - 1; k >= 0; k--)
            {
                var i = _cercanos[k];
                if (i == null) { _cercanos.RemoveAt(k); continue; }
                if (!i.Disponible(this)) continue;
                float dd = Mathf.Abs(i.transform.position.x - transform.position.x) - i.Prioridad;
                if (dd < d) { d = dd; mejor = i; }
            }
            return mejor;
        }

        public void EntrarAgua(int delta) { _enAgua = Mathf.Max(0, _enAgua + delta); }

        public void Ocupar(float segundos, string trigger = null)
        {
            _estado = Estado.Ocupado;
            _ocupadoHasta = Time.time + segundos;
            _corriendo = false;
            if (!string.IsNullOrEmpty(trigger)) _anim.SetTrigger(trigger);
        }

        public void Bloquear(bool si)
        {
            if (si) { _estado = Estado.Bloqueado; _corriendo = false; Juego.I?.Hud?.Aviso(null); }
            else if (_estado == Estado.Bloqueado) _estado = Estado.Normal;
        }

        // ------------------------------------------------------------------ escondites (GDD 2.4)
        public void Esconder(Escondite e)
        {
            if (_estado != Estado.Normal) return;
            EsconditeActual = e;
            _estado = Estado.Escondido;
            _agachado = false; _corriendo = false;
            _col.size = _tamNormal; _col.offset = _offNormal;
            _rb.linearVelocity = Vector2.zero;
            _rb.bodyType = RigidbodyType2D.Kinematic;
            transform.position = new Vector3(e.PuntoEscondite.x, transform.position.y, 0);
            _anim.SetTrigger("Esconderse");
            farol?.Ocultar(true);
            Respiracion01 = 1f;
            _entradaEscondite = Time.time;
            if (e.sumergido)
            {
                _sr.color = new Color(0.55f, 0.68f, 0.85f);
                AudioJuego.I.Sfx(AudioJuego.B.pasosAgua, transform.position, 0.8f);
                Juego.I?.Hud?.Pista(ControlesTactiles.T("Bajo el agua: mantén E (X) para no respirar.", "Bajo el agua: mantén el botón E para no respirar.") + " Si lo sueltas, Juan sale jadeando.", 5f);
            }
            Juego.I?.Hud?.Aviso(null);
        }

        void ActualizarEscondido()
        {
            bool salir = Controles.Saltar.WasPressedThisFrame() || Mathf.Abs(Controles.Horizontal) > 0.6f && Time.time > _ocupadoHasta;
            Juego.I?.Hud?.Aviso("Salir", Controles.Saltar);
            bool sumergido = EsconditeActual != null && EsconditeActual.sumergido;
            NecesitaContener = sumergido || (EsconditeActual != null && EsconditeActual.requiereRespiracion && LloronaIA.AlgunaCerca(transform.position, 5f));
            ContieneRespiracion = NecesitaContener && Controles.Interactuar.IsPressed();
            if (sumergido)
            {
                // bajo el agua hay que mantener la respiración; al soltar o al acabarse el aire, Juan sale jadeando
                bool gracia = Time.time < _entradaEscondite + 0.6f;
                if (ContieneRespiracion || gracia) Respiracion01 -= Time.deltaTime / 8f;
                if ((!ContieneRespiracion && !gracia) || Respiracion01 <= 0f) { Jadear(); SalirEscondite(); return; }
            }
            else if (NecesitaContener)
            {
                if (ContieneRespiracion)
                {
                    Respiracion01 -= Time.deltaTime / aguanteRespiracion;
                    if (Respiracion01 <= 0f) Jadear();
                }
                else
                {
                    Respiracion01 = Mathf.Min(1f, Respiracion01 + Time.deltaTime / 5f);
                    _ruidoRespiracion -= Time.deltaTime;
                    if (_ruidoRespiracion <= 0f) { _ruidoRespiracion = 1f; Ruido.Emitir(transform.position, 2.5f); }
                }
            }
            else Respiracion01 = Mathf.Min(1f, Respiracion01 + Time.deltaTime / 3f);
            if (salir) SalirEscondite();
        }

        void Jadear()
        {
            AudioJuego.I.Sfx(AudioJuego.B.jadeo, transform.position);
            UltimoJadeo = Time.time;
            Ruido.Emitir(transform.position, ruidoJadeo);
            Respiracion01 = 0.35f;
        }

        public void SalirEscondite()
        {
            if (_estado != Estado.Escondido) return;
            if (EsconditeActual != null) EsconditeActual.AlSalir();
            EsconditeActual = null;
            NecesitaContener = false; ContieneRespiracion = false;
            _rb.bodyType = RigidbodyType2D.Dynamic;
            farol?.Ocultar(false);
            _sr.color = Color.white;
            _anim.SetTrigger("Salir");
            Ocupar(0.45f);
            _invulnerableHasta = Time.time + 0.3f;
        }

        // ------------------------------------------------------------------ salud: sano -> herido -> arrastrado (GDD 2.4)
        public bool RecibirGolpe(CausaMuerte causa, Vector2 desde)
        {
            if (Invulnerable) return false;
            if (_estado == Estado.Escondido) SalirEscondite();
            if (!Herido)
            {
                Herido = true;
                _invulnerableHasta = Time.time + 1.6f;
                AudioJuego.I.Sfx(AudioJuego.B.golpeHerido, transform.position);
                float dir = Mathf.Sign(transform.position.x - desde.x);
                if (dir == 0) dir = -Direccion;
                if (_rb.bodyType == RigidbodyType2D.Dynamic) _rb.linearVelocity = new Vector2(dir * 4.5f, 4f);
                _estado = Estado.Ocupado; _ocupadoHasta = Time.time + 0.35f;
                Juego.I?.AlHerir();
                return true;
            }
            Morir(causa);
            return true;
        }

        public void Curar()
        {
            Herido = false;
            Juego.I?.AlCurar();
        }

        public void Morir(CausaMuerte causa)
        {
            if (_estado == Estado.Muerto) return;
            if (_estado == Estado.Escondido) SalirEscondite();
            _estado = Estado.Muerto;
            _corriendo = false; _agachado = false;
            _col.size = _tamNormal; _col.offset = _offNormal;
            _rb.linearVelocity = Vector2.zero;
            _rb.bodyType = RigidbodyType2D.Kinematic;
            farol?.Ocultar(true);
            bool enAgua = _enAgua > 0;
            if (causa == CausaMuerte.Llorona)
            {
                _anim.SetTrigger(enAgua ? "AtrapadoLlorona" : "AtrapadoTierra");
                AudioJuego.I.Sfx(enAgua ? AudioJuego.B.muerteLlorona : AudioJuego.B.muerteLloronaTierra, transform.position);
            }
            else if (causa == CausaMuerte.Sombras)
            {
                _anim.SetTrigger("Arrastrado");
                AudioJuego.I.Sfx(AudioJuego.B.muerteSombras, transform.position);
            }
            else
            {
                // la Lechuza en picada o el Nahual: cae en tierra
                _anim.SetTrigger("AtrapadoTierra");
                AudioJuego.I.Sfx(AudioJuego.B.golpeHerido, transform.position);
                AudioJuego.I.Sfx(AudioJuego.B.muerteLloronaTierra, transform.position, 0.6f);
            }
            Juego.I?.AlMorir(causa);
        }

        public void Reaparecer(Vector3 posicion)
        {
            transform.position = posicion;
            _rb.bodyType = RigidbodyType2D.Dynamic;
            _rb.linearVelocity = Vector2.zero;
            Herido = false;
            _estado = Estado.Ocupado; _ocupadoHasta = Time.time + 0.9f;
            _invulnerableHasta = Time.time + 2.5f;
            _ebrioHasta = 0f;
            Estamina = estaminaMax;
            _anim.SetTrigger("Revivir");
            if (farol != null)
            {
                if (farol.Combustible < 30f) farol.Combustible = 30f;
                farol.Ocultar(false);
                farol.Encender(true);
            }
            AudioJuego.I.Sfx(AudioJuego.B.reaparecer, transform.position);
        }

        // ------------------------------------------------------------------ Sombras: forcejeo (GDD 4.5)
        public void IniciarForcejeo(SombraIA sombra)
        {
            if (Invulnerable || _estado == Estado.Atrapado || _estado == Estado.Escondido) return;
            _sombraQueAtrapa = sombra;
            _estado = Estado.Atrapado;
            _forcejeoPulsos = 0;
            _forcejeoNecesario = 8;
            _forcejeoHasta = Time.time + 3.5f;
            _corriendo = false;
            AudioJuego.I.Sfx(AudioJuego.B.sombraAgarrar, transform.position);
            _anim.SetBool("Herido", true);
        }

        void ActualizarForcejeo()
        {
            Juego.I?.Hud?.Aviso("¡Suéltate!", Controles.Saltar);
            if (Controles.Saltar.WasPressedThisFrame() || Controles.Interactuar.WasPressedThisFrame())
            {
                _forcejeoPulsos++;
                AudioJuego.I.Sfx(AudioJuego.B.forcejeo, transform.position, 0.7f);
                transform.position += new Vector3(Direccion * 0.03f, 0, 0);
            }
            if (_forcejeoPulsos >= _forcejeoNecesario)
            {
                _estado = Estado.Normal;
                _invulnerableHasta = Time.time + 1.5f;
                _sombraQueAtrapa?.Soltar(true);
                _sombraQueAtrapa = null;
            }
            else if (Time.time > _forcejeoHasta)
            {
                var s = _sombraQueAtrapa;
                _sombraQueAtrapa = null;
                _estado = Estado.Normal;
                s?.Soltar(false);
                if (Herido) Morir(CausaMuerte.Sombras);
                else RecibirGolpe(CausaMuerte.Sombras, s != null ? (Vector2)s.transform.position : (Vector2)transform.position);
            }
        }

        /// <summary>Hachi disipa a la Sombra que sujetaba a Juan.</summary>
        public void LiberarDeSombra()
        {
            if (_estado != Estado.Atrapado) return;
            _estado = Estado.Normal;
            _sombraQueAtrapa = null;
            _invulnerableHasta = Time.time + 1.5f;
        }

        // ------------------------------------------------------------------ tentación y copal (GDD 2.4)
        public void Beber()
        {
            Ocupar(1.15f, "Beber");
            StartCoroutine(EfectoBotella());
        }

        IEnumerator EfectoBotella()
        {
            AudioJuego.I.Sfx(AudioJuego.B.destapar, transform.position, 0.8f);
            yield return new WaitForSeconds(0.45f);
            AudioJuego.I.Sfx(AudioJuego.B.beber, transform.position, 0.9f);
            yield return new WaitForSeconds(0.6f);
            var d = DatosPartida.Actual;
            d.nivel.voluntadTragos += d.SumarVoluntad(-15);
            d.tragosAceptados++;
            d.nivel.tragos++;
            Estamina = estaminaMax;
            _ebrioHasta = Time.time + 25f;
            Juego.I?.AlBeber(25f);
            if (HachiIA.I != null) HachiIA.I.Alejarse(25f);
        }

        void UsarCopal()
        {
            var d = DatosPartida.Actual;
            if (d.copal <= 0) { AudioJuego.I.Ui(AudioJuego.B.uiAtras); return; }
            d.copal--;
            d.nivel.copalUsado++;
            AudioJuego.I.Sfx(AudioJuego.B.copalUsar, transform.position);
            if (fxCopal != null) Instantiate(fxCopal, transform.position + Vector3.up * 0.6f, Quaternion.identity);
            foreach (var a in Registro.Aturdibles.ToArray())
                if (Vector2.Distance(a.Posicion, transform.position) <= radioCopal) a.Aturdir(aturdimientoCopal);
        }

        public void Recoger() { Ocupar(0.55f, "Recoger"); }

        void OnDrawGizmosSelected()
        {
            if (Time.time - Ruido.UltimoTiempo < 0.5f)
            {
                Gizmos.color = new Color(1, 0.4f, 0.2f, 0.8f);
                Gizmos.DrawWireSphere(Ruido.UltimaPosicion, Ruido.UltimoRadio);
            }
        }
    }
}
