using System.Collections;
using UnityEngine;

namespace SendaDeAnimas
{
    /// <summary>
    /// Hachi (GDD 2.3 y 4.4): sigue a Juan, obedece "ven / quieto", gruñe hacia las Sombras, las revela y
    /// disipa con su ladrido (recarga 12 s) y olfatea los recuerdos cercanos. Se aleja cuando Juan bebe.
    /// Se queda detrás de Juan, pero solo sobre suelo firme a la altura de Juan: si ahí hay agua, un borde o se acaba la
    /// plataforma, acorta la distancia (o se pone delante). Si Juan sube a una plataforma o roca, salta tras él; si baja,
    /// se deja caer de la plataforma.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class HachiIA : MonoBehaviour, IReiniciable
    {
        public static HachiIA I { get; private set; }

        public float distanciaSeguir = 1.1f;
        [Tooltip("Lo más cerca que se pone de Juan cuando detrás de él no hay suelo firme a su altura.")]
        public float distanciaMinima = 0.45f;
        public float velCaminar = 2.8f, velCorrer = 6.2f;
        [Tooltip("Velocidad vertical mínima de un salto.")]
        public float fuerzaSalto = 9f;
        [Tooltip("Velocidad vertical máxima de un salto calculado (unas 3.8 u de altura con gravedad ×3).")]
        public float saltoMax = 15f;
        [Tooltip("Segundos en otro nivel que Juan sin poder alcanzarlo antes de reaparecer a su lado.")]
        public float esperaDesnivel = 3f;
        public float distanciaTeletransporte = 10f;
        public float recargaLadrido = 12f;
        public float radioGrunido = 6f, radioLadrido = 4.2f;
        public LayerMask capaSuelo;

        public bool Quieto { get; private set; }
        /// <summary>Nivel 2: Hachi se perdió en la neblina y espera sentado en un punto hasta que Juan lo encuentre.</summary>
        public bool Separado { get; private set; }
        [Tooltip("Segundos que el ladrido aturde al Nahual.")]
        public float aturdirNahual = 2.5f;
        [Tooltip("Hachi ladra al Nahual que persigue cuando este queda a esta distancia de Juan.")]
        public float distanciaRescateNahual = 2.2f;
        public float RecargaRestante01 => Mathf.Clamp01((_listoLadrido - Time.time) / recargaLadrido);
        public bool LadridoListo => Time.time >= _listoLadrido;

        Rigidbody2D _rb;
        Collider2D _col;
        Animator _anim;
        SpriteRenderer _sr;
        float _listoLadrido, _alejadoHasta, _atascado, _timerGrunido, _timerPaso, _timerOlfateo;
        float _puntoSeguir, _desnivel, _atravesandoHasta;
        bool _hayPunto;
        Recogible _recuerdoCerca;
        Vector3 _inicio, _puntoSeparacion;

        void Awake()
        {
            I = this;
            _rb = GetComponent<Rigidbody2D>();
            _col = GetComponent<Collider2D>();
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
            if (Separado) { ColocarSeparado(); return; }
            var j = JuanControlador.I;
            _hayPunto = false;
            transform.position = j != null ? new Vector3(PuntoSeguir(j, distanciaSeguir, false), j.transform.position.y + 0.2f, 0) : _inicio;
            _rb.linearVelocity = Vector2.zero;
            _desnivel = 0; _atascado = 0;
            Quieto = false;
            _anim.SetBool("Sentado", false);
        }

        /// <summary>Hachi se adelanta entre la neblina y queda esperando sentado en <paramref name="punto"/>.</summary>
        public void Separar(Vector3 punto)
        {
            Separado = true;
            _puntoSeparacion = punto;
            Quieto = false;
            ColocarSeparado();
            AudioJuego.I.Sfx(AudioJuego.B.gemido, JuanControlador.I != null ? JuanControlador.I.transform.position : transform.position, 0.7f);
        }

        void ColocarSeparado()
        {
            transform.position = _puntoSeparacion;
            _rb.linearVelocity = Vector2.zero;
            _anim.SetBool("Sentado", true);
            _anim.SetFloat("Velocidad", 0);
        }

        /// <summary>Juan lo encontró: vuelve a seguirlo. Si <paramref name="junto"/>, reaparece a su lado.</summary>
        public void Reunir(bool junto = false)
        {
            if (!Separado) return;
            Separado = false;
            _anim.SetBool("Sentado", false);
            if (junto && JuanControlador.I != null) Teletransportar(JuanControlador.I);
            _anim.SetTrigger("Ladrar");
            AudioJuego.I.Sfx(AudioJuego.B.ladridos, transform.position, 0.8f);
        }

        public void AlternarOrden()
        {
            if (Separado) return;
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
            if (Separado)
            {
                // el verdadero Hachi también llama a Juan desde la neblina (su ladrido es limpio, el del Nahual no)
                _sr.flipX = j.transform.position.x < transform.position.x;
                _timerGrunido -= Time.deltaTime;
                if (_timerGrunido <= 0 && Vector2.Distance(j.transform.position, transform.position) < 14f)
                {
                    _timerGrunido = Random.Range(4f, 6.5f);
                    _anim.SetTrigger("Ladrar");
                    AudioJuego.I.Sfx(AudioJuego.B.ladridos, transform.position, 0.8f, 0.03f, Grupo.Voces);
                }
                return;
            }

            // --- el Nahual persiguiendo a Juan: Hachi le ladra solo cuando ya está por alcanzarlo (lo aturde un momento).
            //     Si ladrara en cuanto aparece, el Nahual se quedaría quieto lejos y la persecución no se vería.
            foreach (var n in NahualIA.Todas)
            {
                if (!n.Persigue || n.EstadoActual == NahualIA.Estado.Revelacion || !LadridoListo || j.Muerto) continue;
                if (Vector2.Distance(n.transform.position, j.transform.position) < distanciaRescateNahual)
                { _sr.flipX = n.transform.position.x < transform.position.x; Ladrar(); }
            }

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
            if (j == null || Quieto || Separado || Juego.Pausado) { Frenar(); return; }
            Vector2 pos = transform.position, pj = j.transform.position;
            if (Vector2.Distance(pos, pj) > distanciaTeletransporte && !j.Muerto) { Teletransportar(j); return; }

            bool alejado = Time.time < _alejadoHasta;
            bool recuerdo = _recuerdoCerca != null && !alejado;
            float objetivo = recuerdo ? _recuerdoCerca.transform.position.x : PuntoSeguir(j, alejado ? 5f : distanciaSeguir, true);

            // desnivel: Juan está arriba (plataforma, roca) o abajo y Hachi tiene que alcanzarlo
            float dy = pj.y - pos.y;
            bool desnivel = !recuerdo && !alejado && !j.Muerto && j.EnSuelo && Mathf.Abs(dy) > 0.6f;
            _desnivel = desnivel ? _desnivel + Time.fixedDeltaTime : 0;
            if (_desnivel > esperaDesnivel) { Teletransportar(j); return; }

            float dx = objetivo - pos.x;
            bool enMarcha = Mathf.Abs(dx) >= 0.35f;
            if (enMarcha)
            {
                float vel = Mathf.Abs(dx) > 3.5f ? velCorrer : velCaminar;
                _rb.linearVelocity = new Vector2(Mathf.Sign(dx) * vel, _rb.linearVelocity.y);
                _sr.flipX = dx < 0;
            }
            else Frenar();

            if (EnSuelo() && _rb.linearVelocity.y <= 0.1f)
            {
                bool cercaDeJuan = Mathf.Abs(pj.x - pos.x) < 2.2f;
                if (desnivel && dy > 0 && cercaDeJuan) Saltar(dy);                       // subir tras Juan
                else if (desnivel && dy < 0 && cercaDeJuan) BajarDePlataforma();         // bajar con Juan
                else if (enMarcha)
                {
                    // un escalón o roca enfrente: saltar lo justo para librarlo
                    float dir = Mathf.Sign(dx);
                    if (Physics2D.Raycast(pos + new Vector2(0, 0.25f), new Vector2(dir, 0), 0.6f, capaSuelo).collider != null)
                        Saltar(AlturaMuro(dir));
                }
            }
            if (enMarcha && Mathf.Abs(_rb.linearVelocity.x) < 0.2f) _atascado += Time.fixedDeltaTime; else _atascado = 0;
            if (_atascado > 2f) Teletransportar(j);
        }

        void Frenar() => _rb.linearVelocity = new Vector2(Mathf.MoveTowards(_rb.linearVelocity.x, 0, 30f * Time.fixedDeltaTime), _rb.linearVelocity.y);

        bool EnSuelo() => Physics2D.OverlapBox((Vector2)transform.position + new Vector2(0, 0.03f), new Vector2(0.5f, 0.08f), 0f, capaSuelo) != null;

        /// <summary>
        /// X donde Hachi se queda: detrás de Juan a <paramref name="distancia"/>, acortándola si ahí no hay suelo firme a la
        /// altura de Juan (agua, un borde, el final de una plataforma); si detrás no cabe, delante; si tampoco, junto a él.
        /// Mientras Juan va en el aire se conserva el último punto.
        /// </summary>
        float PuntoSeguir(JuanControlador j, float distancia, bool usarAnterior)
        {
            if (usarAnterior && _hayPunto && !j.EnSuelo) return _puntoSeguir;
            float jx = j.transform.position.x, jy = j.transform.position.y;
            int atras = -j.Direccion;
            float x = jx;
            bool hallado = false;
            for (float d = distancia; d >= distanciaMinima - 0.01f && !hallado; d -= 0.2f)
                if (SueloFirme(jx + atras * d, jy)) { x = jx + atras * d; hallado = true; }
            for (float d = distanciaMinima; d <= distancia + 0.01f && !hallado; d += 0.2f)
                if (SueloFirme(jx - atras * d, jy)) { x = jx - atras * d; hallado = true; }
            _puntoSeguir = x; _hayPunto = true;
            return x;
        }

        bool SueloFirme(float x, float y) => Apoyo(x - 0.2f, y) && Apoyo(x + 0.2f, y);

        bool Apoyo(float x, float y)
        {
            var hit = Physics2D.Raycast(new Vector2(x, y + 0.5f), Vector2.down, 1f, capaSuelo);
            return hit.collider != null && hit.distance > 0.01f && Mathf.Abs(hit.point.y - y) < 0.3f;
        }

        void Saltar(float altura)
        {
            float g = Mathf.Abs(Physics2D.gravity.y) * _rb.gravityScale;
            float v = Mathf.Sqrt(2f * g * (Mathf.Max(altura, 0.4f) + 0.6f));
            _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, Mathf.Clamp(v, fuerzaSalto, saltoMax));
        }

        float AlturaMuro(float dir)
        {
            for (float h = 0.5f; h <= 4f; h += 0.25f)
                if (Physics2D.Raycast((Vector2)transform.position + new Vector2(0, h), new Vector2(dir, 0), 0.6f, capaSuelo).collider == null)
                    return h;
            return 4f;
        }

        void BajarDePlataforma()
        {
            if (_col == null || Time.time < _atravesandoHasta) return;
            var bajo = Physics2D.OverlapBox((Vector2)transform.position + new Vector2(0, -0.03f), new Vector2(0.5f, 0.1f), 0f, LayerMask.GetMask("Plataforma"));
            if (bajo != null) StartCoroutine(Atravesar(bajo));
        }

        IEnumerator Atravesar(Collider2D plataforma)
        {
            _atravesandoHasta = Time.time + 0.5f;
            Physics2D.IgnoreCollision(_col, plataforma, true);
            yield return new WaitForSeconds(0.45f);
            if (plataforma != null && _col != null) Physics2D.IgnoreCollision(_col, plataforma, false);
        }

        void Teletransportar(JuanControlador j)
        {
            // espíritu: reaparece detrás de Juan entre la neblina, sobre suelo firme
            transform.position = new Vector3(PuntoSeguir(j, distanciaSeguir, false), j.transform.position.y + 0.3f, 0);
            _rb.linearVelocity = Vector2.zero;
            _atascado = 0; _desnivel = 0;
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
            foreach (var n in NahualIA.Todas.ToArray())
                if (n.Persigue && n.EstadoActual != NahualIA.Estado.Revelacion && (Vector2.Distance(n.transform.position, transform.position) < radioLadrido + 1f ||
                                   Vector2.Distance(n.transform.position, JuanControlador.I.transform.position) < radioLadrido))
                {
                    n.Aturdir(aturdirNahual);
                    Juego.I?.Hud?.Mensaje("¡El ladrido de Hachi detiene al Nahual!");
                }
        }
    }
}
