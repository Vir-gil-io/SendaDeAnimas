using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SendaDeAnimas
{
    /// <summary>
    /// Menú principal: advertencia de contenido (GDD 6.5), nueva partida, continuar, opciones de volumen,
    /// galería de recuerdos y créditos con el mensaje de la Línea de la Vida.
    /// </summary>
    public class MenuPrincipal : MonoBehaviour
    {
        public GameObject panelAdvertencia, panelPrincipal, panelOpciones, panelGaleria, panelCreditos, panelVerRecuerdo, panelControles;
        public Button botonNueva, botonContinuar, botonOpciones, botonControles, botonGaleria, botonCreditos, botonSalir;
        public Button botonVolverOpciones, botonVolverGaleria, botonVolverCreditos, botonVolverControles, botonCerrarRecuerdo;
        public Slider[] volumenes;
        public Button[] ranurasGaleria;
        public Image verRecuerdoImagen;
        public TMP_Text verRecuerdoTitulo, verRecuerdoTexto, textoAdvertenciaContinuar;
        public Sprite galeriaBloqueado;
        public CanvasGroup fundido;

        static bool _advertenciaVista;
        bool _cargando;

        void Start()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            AudioJuego.I.Musica(AudioJuego.B.musicaMenu, 2f, 0.7f);
            AudioJuego.I.Ambiente(AudioJuego.B.ambViento);
            botonNueva.onClick.AddListener(NuevaPartida);
            botonContinuar.onClick.AddListener(Continuar);
            botonOpciones.onClick.AddListener(() => Mostrar(panelOpciones, volumenes.Length > 0 ? volumenes[0].gameObject : botonVolverOpciones.gameObject));
            botonGaleria.onClick.AddListener(() => { LlenarGaleria(); Mostrar(panelGaleria, ranurasGaleria[0].gameObject); });
            botonCreditos.onClick.AddListener(() => Mostrar(panelCreditos, botonVolverCreditos.gameObject));
            botonControles.onClick.AddListener(() => Mostrar(panelControles, botonVolverControles.gameObject));
            botonSalir.onClick.AddListener(Salir);
            foreach (var b in new[] { botonVolverOpciones, botonVolverGaleria, botonVolverCreditos, botonVolverControles })
                b.onClick.AddListener(() => { AudioJuego.I.Ui(AudioJuego.B.uiAtras); Mostrar(panelPrincipal, botonNueva.gameObject); });
            botonCerrarRecuerdo.onClick.AddListener(() => { AudioJuego.I.Ui(AudioJuego.B.uiAtras); panelVerRecuerdo.SetActive(false); EventSystem.current.SetSelectedGameObject(ranurasGaleria[0].gameObject); });
            OpcionesVolumen.Conectar(volumenes);
            botonContinuar.interactable = DatosPartida.HayGuardado;
            panelVerRecuerdo.SetActive(false);
            StartCoroutine(Fundir(1, 0, 1.2f));
            if (_advertenciaVista) Mostrar(panelPrincipal, DatosPartida.HayGuardado ? botonContinuar.gameObject : botonNueva.gameObject, false);
            else StartCoroutine(Advertencia());
        }

        IEnumerator Advertencia()
        {
            Mostrar(panelAdvertencia, null, false);
            textoAdvertenciaContinuar.text = "";
            yield return new WaitForSeconds(2f);
            textoAdvertenciaContinuar.text = ControlesTactiles.Activos ? "Toca la pantalla para continuar" : $"[{HUD.NombreTecla(Controles.Interactuar)}] o [{HUD.NombreTecla(Controles.Saltar)}] para continuar";
            while (!Controles.Interactuar.WasPressedThisFrame() && !Controles.Saltar.WasPressedThisFrame()
                   && !(UnityEngine.InputSystem.Mouse.current != null && UnityEngine.InputSystem.Mouse.current.leftButton.wasPressedThisFrame)
                   && !(UnityEngine.InputSystem.Touchscreen.current != null && UnityEngine.InputSystem.Touchscreen.current.primaryTouch.press.wasPressedThisFrame))
                yield return null;
            _advertenciaVista = true;
            AudioJuego.I.Ui(AudioJuego.B.uiSeleccionar);
            Mostrar(panelPrincipal, DatosPartida.HayGuardado ? botonContinuar.gameObject : botonNueva.gameObject, false);
        }

        void Mostrar(GameObject panel, GameObject seleccion, bool sonido = true)
        {
            if (sonido) AudioJuego.I.Ui(AudioJuego.B.uiSeleccionar);
            foreach (var p in new[] { panelAdvertencia, panelPrincipal, panelOpciones, panelGaleria, panelCreditos, panelControles })
                if (p != null) p.SetActive(p == panel);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(seleccion);
        }

        void LlenarGaleria()
        {
            var cat = CatalogoRecuerdos.Instancia;
            for (int i = 0; i < ranurasGaleria.Length; i++)
            {
                var r = cat != null && i < cat.recuerdos.Length ? cat.recuerdos[i] : null;
                bool abierto = r != null && DatosPartida.EnGaleria(r.id);
                var img = ranurasGaleria[i].transform.GetChild(0).GetComponent<Image>();
                img.sprite = abierto ? r.ilustracion : galeriaBloqueado;
                img.preserveAspect = true;
                ranurasGaleria[i].onClick.RemoveAllListeners();
                if (abierto) ranurasGaleria[i].onClick.AddListener(() => VerRecuerdo(r));
                else ranurasGaleria[i].onClick.AddListener(() => AudioJuego.I.Ui(AudioJuego.B.uiAtras));
            }
        }

        void VerRecuerdo(CatalogoRecuerdos.Recuerdo r)
        {
            AudioJuego.I.Ui(AudioJuego.B.uiRecuerdo);
            panelVerRecuerdo.SetActive(true);
            verRecuerdoImagen.sprite = r.ilustracion;
            verRecuerdoTitulo.text = r.titulo;
            verRecuerdoTexto.text = r.texto;
            EventSystem.current.SetSelectedGameObject(botonCerrarRecuerdo.gameObject);
        }

        void NuevaPartida()
        {
            if (_cargando) return;
            DatosPartida.Borrar();
            DatosPartida.Nueva();
            StartCoroutine(Cargar(Escenas.Prologo));
        }

        void Continuar()
        {
            if (_cargando) return;
            DatosPartida.Cargar();
            var d = DatosPartida.Actual;
            if (d.contenidoTerminado) { DatosPartida.Nueva(); d = DatosPartida.Actual; d.escena = Escenas.Nivel1; }
            else if (d.nivel1Completado && d.escena == Escenas.Nivel1 && Application.CanStreamedLevelBeLoaded(Escenas.Nivel2))
                d.escena = Escenas.Nivel2;   // partidas guardadas antes del Nivel 2
            // una partida de la versión completa abierta en la demo: si su nivel no está en esta build, se vuelve al Nivel 1
            if (!string.IsNullOrEmpty(d.escena) && !Application.CanStreamedLevelBeLoaded(d.escena)) d.escena = Escenas.Nivel1;
            StartCoroutine(Cargar(string.IsNullOrEmpty(d.escena) ? Escenas.Prologo : d.escena));
        }

        IEnumerator Cargar(string escena)
        {
            _cargando = true;
            AudioJuego.I.Ui(AudioJuego.B.uiSeleccionar);
            AudioJuego.I.DetenerTodo();
            yield return Fundir(0, 1, 1f);
            SceneManager.LoadScene(escena);
        }

        IEnumerator Fundir(float a, float b, float s)
        {
            if (fundido == null) yield break;
            fundido.blocksRaycasts = true;
            for (float e = 0; e < s; e += Time.unscaledDeltaTime) { fundido.alpha = Mathf.Lerp(a, b, e / s); yield return null; }
            fundido.alpha = b;
            fundido.blocksRaycasts = b > 0.5f;
        }

        void Salir()
        {
            AudioJuego.I.Ui(AudioJuego.B.uiAtras);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
