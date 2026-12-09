using System.Collections;
using UnityEngine;

namespace SendaDeAnimas
{
    /// <summary>
    /// Guion del Prólogo, «La casa vacía» (GDD 2.1 y 4.3): Juan despierta solo, recorre su casa, sale al rancho
    /// vacío, se reencuentra con Hachi, descubre a las Sombras y comprende que está en el Entremedio.
    /// </summary>
    public class PrologoDirector : MonoBehaviour
    {
        public static PrologoDirector I { get; private set; }

        [Header("Referencias")]
        public GameObject hachi;
        public Transform puntoExterior;
        public SombraIA sombraTutorial;
        public CamaraSeguimiento camara;

        [Header("Límites de cámara")]
        public float interiorMinX = 0f, interiorMaxX = 18f;
        public float exteriorMinX = 22f, exteriorMaxX = 124f;

        bool _afuera, _hachiVisto, _sombraVista;
        Coroutine _actual;

        static Color CJ => DialogoUI.ColorJuan;
        static Color CN => DialogoUI.ColorNarrador;
        static BancoSonidos B => AudioJuego.B;
        static DialogoUI D => DialogoUI.I;
        static JuanControlador J => JuanControlador.I;

        void Awake() { I = this; }
        void OnDestroy() { if (I == this) I = null; }

        void Start()
        {
            if (hachi != null) hachi.SetActive(false);
            if (camara != null) { camara.minX = interiorMinX; camara.maxX = interiorMaxX; camara.Centrar(); }
            bool continuar = !string.IsNullOrEmpty(DatosPartida.Actual.ultimoAltar);
            StartCoroutine(continuar ? ContinuarDesdeAltar() : Inicio());
        }

        // ------------------------------------------------------------------ apertura
        IEnumerator Inicio()
        {
            J.Bloquear(true);
            Juego.I.Hud.fundido.alpha = 1f;
            AudioJuego.I.Musica(B.musicaCancionCuna, 2f, 0.45f);
            yield return new WaitForSeconds(0.8f);
            yield return D.Titulo("Prólogo", "La casa vacía", 3f);
            yield return D.Narrar(
                "Esa noche Juan volvió tarde, como tantas otras. No recordaba cómo había llegado a la cama.",
                "Despertó con la boca seca, la cabeza pesada y un silencio que no era el de su casa.");
            AudioJuego.I.Musica(null, 2f);
            AudioJuego.I.Ambiente(B.ambCasaVacia);
            yield return D.CerrarNarracion(0.8f);
            Juego.I.Hud.Fundido(1f, 0f, 2f);
            J.GetComponent<Animator>().SetTrigger("Revivir");
            yield return new WaitForSeconds(2.2f);
            yield return D.Decir("Juan", "¿Lupe?... ¿Rosita? ¿Ya se levantaron?", CJ);
            AudioJuego.I.Sfx(B.relojTic, J.transform.position, 0.7f);
            yield return D.Decir("Juan", "Nadie contesta. Ni el radio, ni los gallos... nada.", CJ);
            J.Bloquear(false);
            Juego.I.Hud.Pista(ControlesTactiles.T("A / D para moverte. E para examinar lo que llame tu atención.", "Usa las flechas para moverte y el botón E para examinar lo que llame tu atención."), 7f);
        }

        IEnumerator ContinuarDesdeAltar()
        {
            _afuera = true; _hachiVisto = true;
            if (camara != null) { camara.minX = exteriorMinX; camara.maxX = exteriorMaxX; }
            if (hachi != null) { hachi.SetActive(true); hachi.transform.position = J.transform.position + new Vector3(-1.6f, 0.2f, 0); }
            AudioJuego.I.Musica(B.musicaEntremedio, 2f, 0.55f);
            AudioJuego.I.Ambiente(B.ambViento, B.ambGrillos);
            camara?.Centrar();
            Juego.I.Hud.Fundido(1f, 0f, 1.5f);
            yield break;
        }

        // ------------------------------------------------------------------ examinar objetos de la casa
        public void Examinar(Inspeccionable o)
        {
            if (D.Ocupado) return;
            StartCoroutine(Hablar(o));
        }

        IEnumerator Hablar(Inspeccionable o)
        {
            J.Bloquear(true);
            foreach (var l in o.lineas) yield return D.Decir(o.quien, l, string.IsNullOrEmpty(o.quien) ? CN : CJ);
            J.Bloquear(false);
            if (!string.IsNullOrEmpty(o.evento)) Evento(o.evento);
        }

        // ------------------------------------------------------------------ salir al rancho
        public void SalirDeCasa()
        {
            if (_afuera || D.Ocupado) return;
            _afuera = true;
            StartCoroutine(Salir());
        }

        IEnumerator Salir()
        {
            J.Bloquear(true);
            AudioJuego.I.Sfx(B.puerta, J.transform.position);
            Juego.I.Hud.Fundido(0f, 1f, 1f);
            yield return new WaitForSeconds(1.2f);
            J.transform.position = puntoExterior.position;
            Juego.I.FijarPuntoReaparicion(puntoExterior.position);
            if (camara != null) { camara.minX = exteriorMinX; camara.maxX = exteriorMaxX; camara.Centrar(); }
            AudioJuego.I.Ambiente(B.ambViento, B.ambGrillos);
            AudioJuego.I.Musica(B.musicaEntremedio, 3f, 0.5f);
            Juego.I.Hud.Fundido(1f, 0f, 1.5f);
            yield return new WaitForSeconds(1.2f);
            yield return D.Decir("Juan", "El rancho está vacío. Ni un perro, ni un gallo... ni los vecinos.", CJ);
            yield return D.Decir("", "El cielo seguía detenido en un atardecer que no terminaba de oscurecer.", CN);
            J.Bloquear(false);
            Juego.I.Hud.Pista(ControlesTactiles.T("F", "El botón FAROL") + " enciende o apaga el farol. Su luz te guía, pero el petróleo se acaba.", 7f);
        }

        // ------------------------------------------------------------------ eventos de las zonas
        public void Evento(string id)
        {
            switch (id)
            {
                case "ladrido": StartCoroutine(Ladrido()); break;
                case "hachi": if (!_hachiVisto) { _hachiVisto = true; StartCoroutine(Reencuentro()); } break;
                case "sombra": if (!_sombraVista) { _sombraVista = true; StartCoroutine(Sombra()); } break;
                case "altar": StartCoroutine(AltarEnElCamino()); break;
                case "final": StartCoroutine(Final()); break;
            }
        }

        IEnumerator Ladrido()
        {
            AudioJuego.I.Sfx(B.ladridos, J.transform.position + new Vector3(10f, 1f, 0), 0.8f);
            yield return new WaitForSeconds(0.9f);
            AudioJuego.I.Sfx(B.ladridos, J.transform.position + new Vector3(10f, 1f, 0), 0.8f);
            J.Bloquear(true);
            yield return D.Decir("Juan", "Ese ladrido... lo reconocería donde fuera. No... no puede ser.", CJ);
            J.Bloquear(false);
        }

        IEnumerator Reencuentro()
        {
            J.Bloquear(true);
            var ia = hachi.GetComponent<HachiIA>();
            var rb = hachi.GetComponent<Rigidbody2D>();
            var anim = hachi.GetComponent<Animator>();
            var sr = hachi.GetComponent<SpriteRenderer>();
            hachi.transform.position = J.transform.position + new Vector3(9f, 0.3f, 0);
            hachi.SetActive(true);
            ia.enabled = false;
            sr.flipX = true;
            float destino = J.transform.position.x + 1.3f;
            while (hachi.transform.position.x > destino)
            {
                rb.linearVelocity = new Vector2(-5.5f, rb.linearVelocity.y);
                anim.SetFloat("Velocidad", 5.5f); anim.SetBool("Corriendo", true);
                yield return new WaitForFixedUpdate();
            }
            rb.linearVelocity = Vector2.zero;
            anim.SetFloat("Velocidad", 0); anim.SetBool("Corriendo", false);
            anim.SetBool("Sentado", true);
            AudioJuego.I.Sfx(B.stingerRecuerdo, null, 0.7f);
            AudioJuego.I.Musica(B.musicaCancionCuna, 2f, 0.55f);
            yield return new WaitForSeconds(1f);
            yield return D.Decir("Juan", "¿Hachi? ¡Hachi! ¿Eres tú, muchacho?", CJ);
            yield return D.Decir("", "Hachi movió la cola como cuando era cachorro. Llevaba el paliacate rojo que le amarró Rosita.", CN);
            yield return D.Decir("Juan", "Pero tú... te enterramos junto al mezquite, hace tres años.", CJ);
            anim.SetTrigger("Ladrar");
            AudioJuego.I.Sfx(B.ladridos, hachi.transform.position, 0.8f);
            yield return D.Decir("Juan", "Si tú estás aquí... ¿qué lugar es este?", CJ);
            anim.SetBool("Sentado", false);
            ia.enabled = true;
            AudioJuego.I.Musica(B.musicaEntremedio, 3f, 0.55f);
            J.Bloquear(false);
            Juego.I.Hud.Pista("Hachi te acompaña. " + ControlesTactiles.T("R (RB)", "Botón HACHI") + ": ven / quieto.", 7f);
        }

        IEnumerator Sombra()
        {
            J.Bloquear(true);
            yield return D.Decir("Juan", "¿Qué pasa, Hachi? ¿A qué le gruñes? Ahí no hay nada...", CJ);
            J.Bloquear(false);
            float limite = Time.time + 40f;
            while (sombraTutorial != null && sombraTutorial.EstadoActual != SombraIA.Estado.Disipada && Time.time < limite) yield return null;
            yield return new WaitForSeconds(1.2f);
            while (J.Atrapado || J.Muerto) yield return null;
            J.Bloquear(true);
            yield return D.Decir("Juan", "¡¿Qué fue eso?! Por un instante vi... una sombra con ojos.", CJ);
            yield return D.Decir("", "Juan no podía verlas, pero Hachi sí. Las Sombras eran almas perdidas en sus vicios, y querían arrastrarlo con ellas.", CN);
            J.Bloquear(false);
            Juego.I.Hud.Pista("Hachi percibe a las Sombras y su ladrido las disipa. Si una te sujeta, " + ControlesTactiles.T("pulsa ESPACIO", "toca SALTAR") + " para soltarte.", 8f);
        }

        IEnumerator AltarEnElCamino()
        {
            J.Bloquear(true);
            yield return D.Decir("Juan", "Un altar... con veladoras recién encendidas. Como los que pone Lupe en noviembre.", CJ);
            yield return D.Decir("Juan", "Alguien está rezando. ¿Por quién?", CJ);
            J.Bloquear(false);
            Juego.I.Hud.Pista(ControlesTactiles.T("E", "El botón E") + " en el altar: guarda la partida y cura tus heridas.", 7f);
        }

        IEnumerator Final()
        {
            J.Bloquear(true);
            AudioJuego.I.Musica(B.musicaMenu, 2.5f, 0.6f);
            yield return D.Decir("Juan", "El río...", CJ);
            Juego.I.Hud.Fundido(0f, 1f, 2f);
            yield return new WaitForSeconds(1.5f);
            yield return D.Narrar(
                "Al final del camino, el río corría sin hacer ruido, quieto como un espejo.",
                "Juan entendió que aquello no era su rancho, sino un reflejo de él: el Entremedio, el lugar donde las almas esperan entre la vida y la muerte.",
                "Y supo una cosa más: si quería volver con Lupe y con Rosita, tendría que seguir el río.");
            var d = DatosPartida.Actual;
            d.escena = Escenas.Nivel1;
            d.ultimoAltar = "";
            DatosPartida.Guardar();
            Juego.I.CargarEscena(Escenas.Nivel1);
        }
    }
}
