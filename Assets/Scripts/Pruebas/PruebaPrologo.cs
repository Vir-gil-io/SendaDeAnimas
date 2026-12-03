#if UNITY_EDITOR
// Prueba automática del Prólogo en Play Mode (solo Editor): recorre el guion completo pulsando E en los diálogos.
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

namespace SendaDeAnimas.Pruebas
{
    public class PruebaPrologo : MonoBehaviour
    {
        public static readonly List<string> Registro = new List<string>();
        public static bool Terminada;
        static string _carpeta;

        public static string Iniciar(string carpeta)
        {
            _carpeta = carpeta; Directory.CreateDirectory(carpeta);
            Registro.Clear(); Terminada = false;
            var go = new GameObject("PruebaPrologo");
            DontDestroyOnLoad(go);
            go.AddComponent<PruebaPrologo>();
            return "prueba del prólogo iniciada";
        }

        public static string Resultado() => (Terminada ? "TERMINADA\n" : "EN CURSO\n") + string.Join("\n", Registro);
        static void Log(string s) => Registro.Add($"[{Time.realtimeSinceStartup:0.0}] {s}");
        static void Ok(bool c, string q) => Log((c ? "OK    " : "FALLA ") + q);

        IEnumerator Captura(string n)
        {
            yield return new WaitForEndOfFrame();
            var t = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(_carpeta, n + ".png"), t.EncodeToPNG());
            Destroy(t);
        }

        static Keyboard Teclado() => TecladoPrueba.Obtener();

        IEnumerator Pulsar(Key k)
        {
            if (k == Key.E) EntradaSimulada.Avances++;
            var kb = Teclado();
            InputSystem.QueueStateEvent(kb, new KeyboardState(k));
            for (int i = 0; i < 3; i++) yield return null;
            InputSystem.QueueStateEvent(kb, new KeyboardState());
            for (int i = 0; i < 3; i++) yield return null;
        }

        static bool HayTexto()
        {
            var d = DialogoUI.I;
            return d != null && (d.Ocupado || d.panelDialogo.activeSelf || (d.panelNarracion.gameObject.activeSelf && d.panelNarracion.alpha > 0.9f));
        }

        /// <summary>Pulsa E hasta que no haya diálogos ni narración, como lo haría el jugador.</summary>
        IEnumerator Avanzar(float maxSeg = 40f, string captura = null)
        {
            float fin = Time.realtimeSinceStartup + maxSeg;
            bool capturado = captura == null;
            while (Time.realtimeSinceStartup < fin)
            {
                yield return new WaitForSecondsRealtime(0.5f);
                if (!HayTexto()) { yield return new WaitForSecondsRealtime(0.8f); if (!HayTexto()) yield break; }
                if (!capturado) { yield return new WaitForSecondsRealtime(1.2f); yield return Captura(captura); capturado = true; }
                yield return Pulsar(Key.E);
            }
        }

        /// <summary>
        /// Pulsa E mientras haya texto, hasta que se cumpla la condición. El guion espera en tiempo de juego y la
        /// prueba en tiempo real: esperar por condición evita falsos fallos cuando el Editor va lento.
        /// </summary>
        IEnumerator AvanzarHasta(System.Func<bool> listo, float maxSeg = 60f, string captura = null)
        {
            float fin = Time.realtimeSinceStartup + maxSeg;
            bool capturado = captura == null;
            while (!listo() && Time.realtimeSinceStartup < fin)
            {
                if (HayTexto())
                {
                    if (!capturado) { yield return new WaitForSecondsRealtime(1.2f); yield return Captura(captura); capturado = true; }
                    yield return Pulsar(Key.E);
                }
                yield return new WaitForSecondsRealtime(0.4f);
            }
            EntradaSimulada.Avances = 0;      // que una pulsación sobrante no salte la siguiente línea
        }

        IEnumerator EsperarTexto(float maxSeg = 15f)
        {
            float fin = Time.realtimeSinceStartup + maxSeg;
            while (!HayTexto() && Time.realtimeSinceStartup < fin) yield return null;
        }

        static void Mover(float x)
        {
            var j = JuanControlador.I;
            j.transform.position = new Vector3(x, 0.05f, 0);
            j.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
            Object.FindAnyObjectByType<CamaraSeguimiento>()?.Centrar();
        }

        /// <summary>Coloca a Juan dentro de la zona del evento del guion (las zonas miden 1 celda de ancho).</summary>
        static void IrAEvento(string id)
        {
            var z = FindObjectsByType<DisparadorZona>().First(d => d.tipo == DisparadorZona.Tipo.Evento && d.evento == id);
            Mover(z.transform.position.x + z.GetComponent<BoxCollider2D>().offset.x);
        }

        static T Cerca<T>(float x) where T : Component =>
            FindObjectsByType<T>().OrderBy(c => Mathf.Abs(c.transform.position.x - x)).FirstOrDefault();

        IEnumerator Start()
        {
            Ok(SceneManager.GetActiveScene().name == Escenas.Prologo, "escena del prólogo");
            yield return new WaitForSecondsRealtime(2f);
            yield return Captura("p01_titulo");
            static bool Libre() => JuanControlador.I != null && !JuanControlador.I.Bloqueado && !HayTexto();
            yield return AvanzarHasta(Libre, 90f, "p02_narracion");
            var j = JuanControlador.I;
            Ok(j != null && !HayTexto(), "terminó la apertura (título, narración y primeras líneas)");
            yield return Captura("p03_casa");

            // examinar la mesa
            var mesa = FindObjectsByType<Inspeccionable>().First(i => i.name.Contains("Mesa"));
            Mover(mesa.transform.position.x - 0.5f);
            yield return new WaitForSeconds(0.5f);
            mesa.Interactuar(j);
            yield return new WaitForSecondsRealtime(1f);
            Ok(HayTexto(), "examinar la mesa abre un diálogo");
            yield return Captura("p04_dialogo_mesa");
            yield return Avanzar();

            // salir de la casa
            var puerta = FindAnyObjectByType<PuertaPrologo>();
            Mover(puerta.transform.position.x - 0.4f);
            yield return new WaitForSeconds(0.4f);
            puerta.Interactuar(j);
            yield return AvanzarHasta(() => j.transform.position.x > 25f && Libre(), 40f);
            Ok(j.transform.position.x > 25f, $"Juan sale al rancho (x={j.transform.position.x:0.0})");
            yield return Captura("p05_rancho");

            // ladrido y reencuentro con Hachi
            IrAEvento("ladrido");
            yield return EsperarTexto();
            yield return Avanzar();
            IrAEvento("hachi");
            yield return EsperarTexto();
            yield return AvanzarHasta(() => HachiIA.I != null && HachiIA.I.enabled && !HayTexto(), 60f, "p06_reencuentro");
            var hachi = HachiIA.I;
            Ok(hachi != null && hachi.isActiveAndEnabled, "Hachi aparece y se une a Juan");

            // la primera Sombra
            IrAEvento("sombra");
            yield return EsperarTexto();
            yield return Avanzar();
            Mover(68.5f);
            var sombra = FindAnyObjectByType<SombraIA>();
            float lim = Time.time + 20f;
            while (sombra.EstadoActual != SombraIA.Estado.Disipada && Time.time < lim) yield return null;
            Ok(sombra.EstadoActual == SombraIA.Estado.Disipada, "Hachi disipa la Sombra");
            yield return EsperarTexto();
            yield return Captura("p07_sombra");
            yield return Avanzar();

            // altar y recuerdo
            IrAEvento("altar");
            yield return EsperarTexto();
            yield return Avanzar();
            var rec = FindObjectsByType<Recogible>().First(r => r.tipo == Recogible.Tipo.Recuerdo);
            Mover(rec.transform.position.x - 0.3f);
            yield return new WaitForSeconds(0.4f);
            rec.Interactuar(j);
            yield return new WaitForSecondsRealtime(3.5f);
            yield return Captura("p08_recuerdo_boda");
            yield return Pulsar(Key.E);
            yield return new WaitForSecondsRealtime(1.5f);
            Ok(DatosPartida.Actual.recuerdosObtenidos.Contains("foto_boda"), "recuperó la foto de boda");

            // final: el río y el paso al Nivel 1
            IrAEvento("final");
            yield return EsperarTexto();
            yield return AvanzarHasta(() => SceneManager.GetActiveScene().name == Escenas.Nivel1, 90f, "p09_narracion_final");
            yield return new WaitForSecondsRealtime(2f);
            Ok(SceneManager.GetActiveScene().name == Escenas.Nivel1, "al final del prólogo se carga el Nivel 1");
            Ok(DatosPartida.Actual.escena == Escenas.Nivel1 && DatosPartida.HayGuardado, "la partida queda guardada en el Nivel 1");
            yield return Captura("p10_nivel1");
            Terminada = true;
        }
    }
}
#endif
