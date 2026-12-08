using System.Collections.Generic;
using UnityEngine;

namespace SendaDeAnimas
{
    /// <summary>
    /// El Charro Negro a caballo (GDD 4.5): tras rechazar la última copa, persigue a Juan hasta el Puente del Alba.
    /// Es una secuencia guiada: va un poco más lento que Juan corriendo y, mientras dura, correr no agota la estamina.
    /// Si lo alcanza, Juan cae y la persecución se repite desde el último altar.
    /// </summary>
    public class CharroJinete : MonoBehaviour, IReiniciable
    {
        public enum Estado { Inactivo, Persecucion, Alcanzo }

        public GameObject arte;
        public float velPersecucion = 4.6f;
        public LayerMask capaSuelo;

        public static readonly List<CharroJinete> Todas = new List<CharroJinete>();
        public Estado EstadoActual => _estado;
        public bool Persigue => _estado == Estado.Persecucion;
        /// <summary>Solo persigue a quien rechazó su copa.</summary>
        public bool PuedePerseguir => DatosPartida.Actual.charroRechazado;

        Estado _estado;
        Animator _anim;
        SpriteRenderer _sr;
        AudioSource _cascos;
        float _yBase, _timer;

        void Awake()
        {
            if (arte) { _anim = arte.GetComponent<Animator>(); _sr = arte.GetComponent<SpriteRenderer>(); }
            _cascos = gameObject.AddComponent<AudioSource>();
            AudioJuego.Configurar(_cascos, Grupo.Efectos, true, 16f);
            _cascos.clip = AudioJuego.B != null ? AudioJuego.B.charroCascosLoop : null;
            _cascos.loop = true;
            _cascos.volume = 0.8f;
        }

        void OnEnable() { Todas.Add(this); Registro.Reiniciables.Add(this); }
        void OnDisable()
        {
            Todas.Remove(this); Registro.Reiniciables.Remove(this);
            if (JuanControlador.I != null) JuanControlador.I.Adrenalina = false;
        }

        void Start() { Reiniciar(); }

        public static int NivelAmenaza()
        {
            foreach (var c in Todas) if (c.Persigue) return 2;
            return 0;
        }

        public static bool AlgunoCerca(Vector2 p, float r)
        {
            foreach (var c in Todas) if (c.Persigue && Vector2.Distance(c.transform.position, p) < r) return true;
            return false;
        }

        public void Reiniciar()
        {
            _estado = Estado.Inactivo;
            if (arte) arte.SetActive(false);
            if (_cascos) _cascos.Stop();
            if (JuanControlador.I != null) JuanControlador.I.Adrenalina = false;
        }

        /// <summary>Aparece detrás de Juan y lo persigue.</summary>
        public void ForzarPersecucion(Vector3 aparicion)
        {
            if (!PuedePerseguir) return;
            transform.position = new Vector3(aparicion.x, aparicion.y, 0);
            _yBase = aparicion.y;
            _estado = Estado.Persecucion;
            _timer = 0;
            if (arte) arte.SetActive(true);
            if (_sr) _sr.flipX = false;
            if (_cascos && _cascos.clip) _cascos.Play();
            if (JuanControlador.I != null) JuanControlador.I.Adrenalina = true;
            AudioJuego.I.Sfx(AudioJuego.B.charroRisa, transform.position, 1f, 0f, Grupo.Voces);
        }

        /// <summary>Al llegar al puente: el Charro no puede cruzarlo.</summary>
        public void Detener()
        {
            if (_estado == Estado.Inactivo) return;
            _estado = Estado.Alcanzo;
            if (_cascos) _cascos.Stop();
            if (_anim) _anim.SetTrigger("rear");
            if (JuanControlador.I != null) JuanControlador.I.Adrenalina = false;
        }

        void Update()
        {
            if (Juego.Pausado || _estado != Estado.Persecucion) return;
            var j = JuanControlador.I;
            if (j == null) return;
            _timer += Time.deltaTime;
            float x = transform.position.x;
            float nx = Mathf.MoveTowards(x, j.transform.position.x, velPersecucion * Time.deltaTime);
            if (_sr && Mathf.Abs(nx - x) > 0.001f) _sr.flipX = nx < x;
            // galopa pegado al terreno (salta las cajas y las rocas sin detenerse)
            var hit = Physics2D.Raycast(new Vector2(nx, transform.position.y + 3f), Vector2.down, 8f, capaSuelo);
            if (hit.collider != null) _yBase = Mathf.Lerp(_yBase, hit.point.y, Time.deltaTime * 8f);
            transform.position = new Vector3(nx, _yBase, 0);
            if (_cascos) _cascos.pitch = 1f;

            if (j.Muerto) return;
            float dx = Mathf.Abs(j.transform.position.x - nx), dy = j.transform.position.y - _yBase;
            if (dx < 0.9f && dy < 1.6f && dy > -1.2f)
            {
                // lo alcanza: «la fiesta no deja ir a nadie»
                _estado = Estado.Alcanzo;
                if (_anim) _anim.SetTrigger("rear");
                if (_cascos) _cascos.Stop();
                j.Adrenalina = false;
                j.Morir(CausaMuerte.Charro);
            }
        }
    }
}
