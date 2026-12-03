using UnityEngine;

namespace SendaDeAnimas
{
    /// <summary>
    /// Hachi (GDD 2.3 y 4.4): sigue a Juan, obedece "ven / quieto", gruñe hacia las Sombras, las revela y
    /// disipa con su ladrido (recarga 12 s) y olfatea los recuerdos cercanos. Se aleja cuando Juan bebe.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class HachiIA : MonoBehaviour, IReiniciable
    {
        public static HachiIA I { get; private set; }

        public float distanciaSeguir = 1.6f;
        public float velCaminar = 2.8f, velCorrer = 6.2f;
        public float fuerzaSalto = 9f;
        public float distanciaTeletransporte = 10f;
        public float recargaLadrido = 12f;
        public float radioGrunido = 6f, radioLadrido = 4.2f;
        public LayerMask capaSuelo;

        public bool Quieto { get; private set; }
        public float RecargaRestante01 => Mathf.Clamp01((_listoLadrido - Time.time) / recargaLadrido);
        public bool LadridoListo => Time.time >= _listoLadrido;

        Rigidbody2D _rb;
        Animator _anim;
        SpriteRenderer _sr;
        float _listoLadrido, _alejadoHasta, _atascado, _timerGrunido, _timerPaso, _timerOlfateo;
        Recogible _recuerdoCerca;
        Vector3 _inicio;

        void Awake()
        {
            I = this;
            _rb = GetComponent<Rigidbody2D>();
            _anim = GetComponent<Animator>();
            _sr = GetComponent<SpriteRenderer>();
            _rb.gravityScale = 3f;
            _rb.freezeRotation = true;
            _inicio = transform.position;
        }

        void OnEnable() => Registro.Reiniciables.Add(this);
        void OnDisable() => Registro.Reiniciables.Remove(this);
        void OnDestroy() { if (I == this) I = null; }

        public void Reiniciar()
        {
            var j = JuanControlador.I;
            transform.position = j != null ? j.transform.position + new Vector3(-distanciaSeguir, 0.2f, 0) : _inicio;
            _rb.linearVelocity = Vector2.zero;
            Quieto = false;
            _anim.SetBool("Sentado", false);
        }

        public void AlternarOrden()
        {
            Quieto = !Quieto;
            _anim.SetBool("Sentado", Quieto);
            AudioJuego.I.Sfx(AudioJuego.B.ladridos, transform.position, 0.6f);
            Juego.I?.Hud?.Mensaje(Quieto ? "Hachi: ¡quieto!" : "Hachi: ¡ven!");
        }

        public void Alejarse(float segundos)
        {
            _alejadoHasta = Time.time + segundos;
            AudioJuego.I.Sfx(AudioJuego.B.gemido, transform.position, 0.8f);
        }

        void Update()
        {
            if (Juego.Pausado) return;
            var j = JuanControlador.I;
            if (j == null) return;

            // --- las Sombras: gruñir y ladrar
            SombraIA cercana = null;
            float dmin = float.MaxValue;
            foreach (var s in SombraIA.Todas)
            {
                if (!s.Activa) continue;
                float d = Vector2.Distance(s.transform.position, transform.position);
                if (d < dmin) { dmin = d; cercana = s; }
            }
            bool grune = cercana != null && dmin < radioGrunido && !j.Muerto;
            _anim.SetBool("Gruniendo", grune && Mathf.Abs(_rb.linearVelocity.x) < 0.5f);
            if (grune)
            {
                _sr.flipX = cercana.transform.position.x < transform.position.x;
                _timerGrunido -= Time.deltaTime;
                if (_timerGrunido <= 0) { _timerGrunido = 2.5f; AudioJuego.I.Sfx(AudioJuego.B.grunido, transform.position, 0.7f, 0.05f, Grupo.Voces); }
                float dJuan = Vector2.Distance(cercana.transform.position, j.transform.position);
                if (LadridoListo && (dmin < radioLadrido || dJuan < radioLadrido))
                    Ladrar();
            }

            // --- recuerdos cercanos: olfatear y guiar
            _recuerdoCerca = null;
            foreach (var r in FindObjectsByType<Recogible>())
                if (r.tipo == Recogible.Tipo.Recuerdo && r.isActiveAndEnabled && Vector2.Distance(r.transform.position, j.transform.position) < 6f)
                { _recuerdoCerca = r; break; }
            bool olfatea = _recuerdoCerca != null && !Quieto && !grune && Mathf.Abs(_recuerdoCerca.transform.position.x - transform.position.x) < 0.8f;
            _anim.SetBool("Olfateando", olfatea);
            if (olfatea)
            {
                _timerOlfateo -= Time.deltaTime;
                if (_timerOlfateo <= 0) { _timerOlfateo = 2f; AudioJuego.I.Sfx(AudioJuego.B.olfatear, transform.position, 0.6f); }
            }

            // --- animación de locomoción
            float vx = Mathf.Abs(_rb.linearVelocity.x);
            _anim.SetFloat("Velocidad", vx);
            _anim.SetBool("Corriendo", vx > 3.6f);
            if (vx > 0.3f && EnSuelo())
            {
                _timerPaso -= Time.deltaTime;
                if (_timerPaso <= 0) { _timerPaso = vx > 3.6f ? 0.2f : 0.32f; AudioJuego.I.Sfx(AudioJuego.B.pasosPerro, transform.position, 0.3f); }
            }
        }

        void FixedUpdate()
        {
            var j = JuanControlador.I;
            if (j == null || Quieto || Juego.Pausado) { Frenar(); return; }
            float distancia = Time.time < _alejadoHasta ? 5f : distanciaSeguir;
            float objetivo;
            if (_recuerdoCerca != null && Time.time >= _alejadoHasta) objetivo = _recuerdoCerca.transform.position.x;
            else objetivo = j.transform.position.x - j.Direccion * distancia;
            float dx = objetivo - transform.position.x;
            float lejos = Vector2.Distance(transform.position, j.transform.position);
            if (lejos > distanciaTeletransporte && !j.Muerto) { Teletransportar(j); return; }
            if (Mathf.Abs(dx) < 0.35f) { Frenar(); return; }
            float vel = Mathf.Abs(dx) > 3.5f ? velCorrer : velCaminar;
            _rb.linearVelocity = new Vector2(Mathf.Sign(dx) * vel, _rb.linearVelocity.y);
            _sr.flipX = dx < 0;
            // saltar si hay un escalón enfrente
            var muro = Physics2D.Raycast((Vector2)transform.position + new Vector2(0, 0.25f), new Vector2(Mathf.Sign(dx), 0), 0.6f, capaSuelo);
            if (muro.collider != null && EnSuelo()) _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, fuerzaSalto);
            if (Mathf.Abs(_rb.linearVelocity.x) < 0.2f) _atascado += Time.fixedDeltaTime; else _atascado = 0;
            if (_atascado > 2f) Teletransportar(j);
        }

        void Frenar() => _rb.linearVelocity = new Vector2(Mathf.MoveTowards(_rb.linearVelocity.x, 0, 30f * Time.fixedDeltaTime), _rb.linearVelocity.y);

        bool EnSuelo() => Physics2D.OverlapBox((Vector2)transform.position + new Vector2(0, 0.03f), new Vector2(0.5f, 0.08f), 0f, capaSuelo) != null;

        void Teletransportar(JuanControlador j)
        {
            // espíritu: reaparece detrás de Juan entre la neblina
            transform.position = j.transform.position + new Vector3(-j.Direccion * distanciaSeguir, 0.3f, 0);
            _rb.linearVelocity = Vector2.zero;
            _atascado = 0;
        }

        void Ladrar()
        {
            _listoLadrido = Time.time + recargaLadrido;
            _anim.SetTrigger("Ladrar");
            AudioJuego.I.Sfx(AudioJuego.B.ladridoRevelar, transform.position, 1f, 0.03f, Grupo.Voces);
            foreach (var s in SombraIA.Todas.ToArray())
                if (s.Activa && (Vector2.Distance(s.transform.position, transform.position) < radioLadrido + 1f ||
                                 Vector2.Distance(s.transform.position, JuanControlador.I.transform.position) < radioLadrido))
                    s.Revelar();
        }
    }
}
