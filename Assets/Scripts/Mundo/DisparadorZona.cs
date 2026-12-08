using UnityEngine;

namespace SendaDeAnimas
{
    /// <summary>
    /// Zona que reacciona cuando Juan entra: pista de tutorial, persecución guionizada o meta del nivel.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class DisparadorZona : MonoBehaviour
    {
        public enum Tipo { Pista, Persecucion, MetaNivel, Evento }
        public Tipo tipo = Tipo.Pista;
        [TextArea] public string texto;
        public float duracion = 6f;
        [Tooltip("Persecución: la Llorona que aparece detrás de Juan.")]
        public LloronaIA llorona;
        [Tooltip("Persecución: el Nahual que aparece detrás de Juan (en lugar de La Llorona).")]
        public NahualIA nahual;
        [Tooltip("Persecución: el Charro Negro a caballo.")]
        public CharroJinete charro;
        public Vector2 aparicionRelativa = new Vector2(-9f, 0f);
        [Tooltip("Evento: identificador que reciben PrologoDirector y los guiones suscritos a AlEvento.")]
        public string evento;

        /// <summary>Eventos de zona para los guiones de cada nivel (p. ej., la neblina del Nivel 2).</summary>
        public static event System.Action<string> AlEvento;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Limpiar() { AlEvento = null; }

        bool _usado;

        void Reset() { GetComponent<BoxCollider2D>().isTrigger = true; }

        void OnTriggerEnter2D(Collider2D o)
        {
            if (_usado) return;
            var juan = o.GetComponent<JuanControlador>();
            if (juan == null || juan.Muerto) return;
            switch (tipo)
            {
                case Tipo.Pista:
                    _usado = true;
                    Juego.I?.Hud?.Pista(texto, duracion);
                    break;
                case Tipo.Persecucion:
                    if (llorona == null && nahual == null && charro == null) return;
                    if (charro != null && !charro.PuedePerseguir) return;
                    _usado = true;
                    if (llorona != null) llorona.ForzarPersecucion(juan.transform.position + (Vector3)aparicionRelativa);
                    if (nahual != null) nahual.ForzarPersecucion(juan.transform.position + (Vector3)aparicionRelativa);
                    if (charro != null) charro.ForzarPersecucion(juan.transform.position + (Vector3)aparicionRelativa);
                    AudioJuego.I.Sfx(AudioJuego.B.stingerSusto, null, 0.8f);
                    if (!string.IsNullOrEmpty(texto)) Juego.I?.Hud?.Pista(texto, duracion);
                    break;
                case Tipo.MetaNivel:
                    _usado = true;
                    Juego.I?.CompletarNivel();
                    break;
                case Tipo.Evento:
                    _usado = true;
                    if (PrologoDirector.I != null) PrologoDirector.I.Evento(evento);
                    AlEvento?.Invoke(evento);
                    break;
            }
        }

        /// <summary>Tras reaparecer, la persecución puede repetirse.</summary>
        public void Rearmar() { if (tipo == Tipo.Persecucion) _usado = false; }

        void OnDrawGizmos()
        {
            var c = GetComponent<BoxCollider2D>();
            Gizmos.color = tipo == Tipo.MetaNivel ? Color.green : (tipo == Tipo.Persecucion ? Color.red : (tipo == Tipo.Evento ? Color.magenta : Color.cyan));
            Gizmos.DrawWireCube(transform.position + (Vector3)c.offset, c.size);
        }
    }
}
