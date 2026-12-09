using UnityEngine;
using UnityEngine.SceneManagement;

namespace SendaDeAnimas
{
    /// <summary>
    /// Controles en pantalla para celulares y tabletas (Android). El prefab <c>Resources/ControlesTactiles</c> tiene un
    /// botón por acción con un <c>OnScreenButton</c> del Input System que «presiona» la misma tecla que el teclado
    /// (A/D, flechas, Espacio, E, Shift, C, F, Q, R, Esc), así que el resto del juego no necesita cambios.
    /// Se crea solo en plataformas móviles y se oculta en el menú principal, donde los botones se tocan directamente.
    /// </summary>
    public class ControlesTactiles : MonoBehaviour
    {
        [Tooltip("Contenedor de los botones; se oculta en el menú principal.")]
        public GameObject botones;

        public static ControlesTactiles I { get; private set; }

        /// <summary>Permite mostrarlos en el Editor o en PC para probarlos.</summary>
        public static bool Forzar { get; set; }

        public static bool Activos => Application.isMobilePlatform || Forzar;

        /// <summary>Texto de ayuda según el dispositivo: el de teclado/control en PC y el de los botones en pantalla en el celular.</summary>
        public static string T(string teclado, string tactil) => Activos ? tactil : teclado;

        /// <summary>Etiqueta del botón en pantalla que corresponde a la acción (null si no hay botón).</summary>
        public static string Etiqueta(string accion)
        {
            switch (accion)
            {
                case "Interactuar": return "E";
                case "Saltar": return "SALTAR";
                case "Correr": return "CORRER";
                case "Agachar": return "AGACH.";
                case "Farol": return "FAROL";
                case "Copal": return "COPAL";
                case "Hachi": return "HACHI";
                case "Pausa": return "II";
                default: return null;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AlIniciar()
        {
            if (Application.isMobilePlatform) Screen.sleepTimeout = SleepTimeout.NeverSleep;   // que no se apague a media partida
            if (Activos) Crear();
        }

        /// <summary>Crea los controles si todavía no existen.</summary>
        public static ControlesTactiles Crear()
        {
            if (I != null) return I;
            var prefab = Resources.Load<GameObject>("ControlesTactiles");
            if (prefab == null) { Debug.LogWarning("Falta Resources/ControlesTactiles (menú Senda de Ánimas → Construir controles táctiles)."); return null; }
            var go = Instantiate(prefab);
            go.name = "ControlesTactiles";
            DontDestroyOnLoad(go);
            return go.GetComponent<ControlesTactiles>();
        }

        void Awake()
        {
            if (I != null && I != this) { Destroy(gameObject); return; }
            I = this;
            SceneManager.activeSceneChanged += AlCambiarEscena;
            Actualizar(SceneManager.GetActiveScene());
        }

        void OnDestroy()
        {
            SceneManager.activeSceneChanged -= AlCambiarEscena;
            if (I == this) I = null;
        }

        void AlCambiarEscena(Scene _, Scene nueva) => Actualizar(nueva);

        // En los retos, las secuencias y la oferta del Charro solo sirven las flechas, E y pausa:
        // los demás botones se ocultan para no tapar el panel.
        static readonly string[] SoloEnJuego = { "Saltar", "Correr", "Agachar", "Farol", "Copal", "Hachi" };
        GameObject[] _soloEnJuego;
        bool _modal;

        void Update()
        {
            if (botones == null || !botones.activeSelf) return;
            bool modal = RetoUI.Activo || SecuenciaUI.Activo || OfertaUI.Activo;
            if (_soloEnJuego != null && modal == _modal) return;
            _modal = modal;
            if (_soloEnJuego == null)
                _soloEnJuego = System.Array.ConvertAll(SoloEnJuego, n => botones.transform.Find(n)?.gameObject);
            foreach (var go in _soloEnJuego) if (go != null) go.SetActive(!modal);
        }

        void Actualizar(Scene escena)
        {
            if (botones != null) botones.SetActive(escena.name != Escenas.Menu);
        }
    }
}
