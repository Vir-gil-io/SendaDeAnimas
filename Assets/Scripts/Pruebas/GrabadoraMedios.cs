#if UNITY_EDITOR
// Graba en Play Mode (solo Editor; no entra en las builds) los clips del tráiler y del GIF de la página de itch.io.
// Cada toma prepara la escena como las pruebas automáticas, simula el teclado y guarda cuadros JPG a 24 fps con
// Time.captureFramerate, así el clip sale fluido aunque el Editor vaya lento.
// Uso: entrar a Play Mode en la escena de la toma y ejecutar
// SendaDeAnimas.Pruebas.GrabadoraMedios.Grabar("<carpeta de salida>", "<toma>").
// Tomas: Prólogo «casa» · Nivel 1 «sombras», «escondido», «llorona» · Nivel 2 «picada», «nahual» ·
// Nivel 3 «oferta», «persecucion».
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace SendaDeAnimas.Pruebas
{
    public class GrabadoraMedios : MonoBehaviour
    {
        public const int Fps = 24;
        const int Ancho = 1280, Alto = 720;

        public static readonly List<string> Registro = new List<string>();
        public static bool Terminada;
        static string _carpeta, _toma;

        string _dir;
        int _cuadro;
        bool _grabando;
        RenderTexture _rt;
        Texture2D _tex;

        public static string Grabar(string carpeta, string toma)
        {
            _carpeta = carpeta;
            _toma = toma;
            Registro.Clear();
            Terminada = false;
            new GameObject("GrabadoraMedios").AddComponent<GrabadoraMedios>();
            return "grabación iniciada: " + toma;
        }

        public static string Resultado() => (Terminada ? "TERMINADA\n" : "EN CURSO\n") + string.Join("\n", Registro);

        static void Log(string s) { Registro.Add($"[{Time.realtimeSinceStartup:0.0}] {s}"); }

        // ---------- grabación

        void Empezar(string nombre)
        {
            _dir = Path.Combine(_carpeta, nombre);
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
            Directory.CreateDirectory(_dir);
            _cuadro = 0;
            Time.captureFramerate = Fps;
            _grabando = true;
        }

        /// <summary>Anota en qué cuadro pasó algo (para sincronizar el sonido del tráiler).</summary>
        void Marca(string que) => Log($"MARCA {Path.GetFileName(_dir)} {_cuadro} {que}");

        void Terminar()
        {
            _grabando = false;
            Time.captureFramerate = 0;
            Log($"OK    {Path.GetFileName(_dir)}: {_cuadro} cuadros ({_cuadro / (float)Fps:0.0} s)");
        }

        IEnumerator Cuadros()
        {
            var fin = new WaitForEndOfFrame();
            while (true)
            {
                yield return fin;
                if (!_grabando) continue;
                var pantalla = ScreenCapture.CaptureScreenshotAsTexture();
                // RenderTexture lineal: la captura ya viene en sRGB y no debe volver a convertirse (saldría deslavada)
                if (_rt == null) _rt = new RenderTexture(Ancho, Alto, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
                if (_tex == null) _tex = new Texture2D(Ancho, Alto, TextureFormat.RGB24, false);
                Graphics.Blit(pantalla, _rt);
                var antes = RenderTexture.active;
                RenderTexture.active = _rt;
                _tex.ReadPixels(new Rect(0, 0, Ancho, Alto), 0, 0);
                _tex.Apply();
                RenderTexture.active = antes;
                File.WriteAllBytes(Path.Combine(_dir, $"{_cuadro++:0000}.jpg"), _tex.EncodeToJPG(92));
                Destroy(pantalla);
            }
        }

        /// <summary>Graba hasta que pasen los segundos (de juego) o se cumpla la condición, manteniendo las teclas.</summary>
        IEnumerator Toma(string nombre, float segundos, System.Func<bool> hasta = null, System.Func<float, Key[]> teclas = null)
        {
            Empezar(nombre);
            float t0 = Time.time;
            while (Time.time - t0 < segundos && (hasta == null || !hasta()))
            {
                Teclas(teclas?.Invoke(Time.time - t0));
                yield return null;
            }
            Teclas(null);
            Terminar();
        }

        static void Teclas(Key[] k)
        {
            var kb = TecladoPrueba.Obtener();
            InputSystem.QueueStateEvent(kb, k == null || k.Length == 0 ? new KeyboardState() : new KeyboardState(k));
        }

        static IEnumerator Esperar(System.Func<bool> cond, float max)
        {
            float fin = Time.realtimeSinceStartup + max;
            while (!cond() && Time.realtimeSinceStartup < fin) yield return null;
        }

        static void Mover(Vector3 p, bool conHachi = true)
        {
            var j = JuanControlador.I;
            j.transform.position = p;
            j.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
            if (conHachi && HachiIA.I != null && !HachiIA.I.Separado) HachiIA.I.transform.position = p + new Vector3(-1.6f, 0.2f, 0);
            FindAnyObjectByType<CamaraSeguimiento>()?.Centrar();
        }

        static T Cerca<T>(float x) where T : Component =>
            FindObjectsByType<T>().OrderBy(c => Mathf.Abs(c.transform.position.x - x)).FirstOrDefault();

        static bool HayTexto()
        {
            var d = DialogoUI.I;
            return d != null && (d.Ocupado || d.panelDialogo.activeSelf || (d.panelNarracion.gameObject.activeSelf && d.panelNarracion.alpha > 0.9f));
        }

        // ---------- tomas

        IEnumerator Start()
        {
            TecladoPrueba.Obtener();
            StartCoroutine(Cuadros());
            yield return Esperar(() => JuanControlador.I != null && Juego.I != null, 10f);
            yield return new WaitForSeconds(1f);
            var j = JuanControlador.I;
            if (j == null) { Log("FALLA no hay Juan en la escena"); Terminada = true; yield break; }

            switch (_toma)
            {
                case "casa":
                {
                    // pasa la apertura pulsando E, como el jugador
                    float fin = Time.realtimeSinceStartup + 90f;
                    while (Time.realtimeSinceStartup < fin && (j.Bloqueado || HayTexto()))
                    {
                        if (HayTexto()) { EntradaSimulada.Avances++; Teclas(new[] { Key.E }); for (int i = 0; i < 3; i++) yield return null; Teclas(null); }
                        yield return new WaitForSecondsRealtime(0.4f);
                    }
                    EntradaSimulada.Avances = 0;
                    j.farol.Encender(true);
                    yield return new WaitForSeconds(0.5f);
                    yield return Toma("casa", 7f, null, t => t > 0.6f && t < 5.2f ? new[] { Key.D } : null);
                    break;
                }
                case "sombras":
                {
                    foreach (var l in LloronaIA.Todas.ToList()) l.enabled = false;
                    j.farol.Encender(true);
                    Mover(new Vector3(49.5f, 0f, 0));
                    yield return new WaitForSeconds(1f);
                    var sombra = Cerca<SombraIA>(55.5f);
                    var antes = sombra.EstadoActual;
                    yield return Toma("sombras", 9f, null, t =>
                    {
                        if (sombra.EstadoActual != antes) { antes = sombra.EstadoActual; Marca("sombra_" + antes); }
                        return t < 1.6f ? new[] { Key.D } : null;
                    });
                    break;
                }
                case "escondido":
                {
                    var llo = LloronaIA.Todas.First(l => l.limiteDer < 50);
                    foreach (var l in LloronaIA.Todas.ToList()) if (l != llo) l.enabled = false;
                    j.farol.Encender(false);
                    Mover(new Vector3(37.5f, 0f, 0));
                    yield return new WaitForSeconds(1.5f);
                    Cerca<Escondite>(37.5f).Interactuar(j);
                    yield return new WaitForSeconds(0.5f);
                    llo.transform.position = new Vector3(33.5f, 0f, 0);
                    j.EmitirRuido(6f);
                    yield return Toma("escondido", 5f, null, t => t > 1.5f ? new[] { Key.E } : null);
                    break;
                }
                case "llorona":
                {
                    var llo = LloronaIA.Todas.First(l => l.limiteDer < 50);
                    foreach (var l in LloronaIA.Todas.ToList()) if (l != llo) l.enabled = false;
                    Mover(new Vector3(25.5f, -0.9f, 0));
                    j.farol.Encender(false);
                    llo.transform.position = new Vector3(34f, -1f, 0);
                    yield return new WaitForSeconds(0.5f);
                    j.EmitirRuido(8f);
                    bool herido = false;
                    yield return Toma("llorona", 4.5f, null, t =>
                    {
                        if (!herido && j.Herido) { herido = true; Marca("herido"); }
                        return t < 1.2f ? new[] { Key.D } : null;
                    });
                    break;
                }
                case "picada":
                {
                    var lec = FindObjectsByType<LechuzaIA>().OrderBy(l => l.transform.position.x).First();
                    j.farol.Combustible = 100f;
                    j.farol.Encender(true);
                    Mover(new Vector3(33f, 0.05f, 0));
                    yield return new WaitForSeconds(0.5f);
                    float tPicada = -1f;
                    yield return Toma("picada", 7f, () => tPicada > 0 && Time.time - tPicada > 2.4f,
                        t => { if (tPicada < 0 && lec.EstadoActual == LechuzaIA.Estado.Picada) { tPicada = Time.time; Marca("picada"); } return t < 1.5f ? new[] { Key.D } : null; });
                    break;
                }
                case "nahual":
                {
                    var falso = FindObjectsByType<NahualIA>(FindObjectsInactive.Include).OrderBy(n => n.transform.position.x).First();
                    j.farol.Combustible = 100f;
                    j.farol.Encender(true);
                    Mover(new Vector3(102.5f, 0.05f, 0));
                    float fin = Time.realtimeSinceStartup + 20f;
                    while (!HachiIA.I.Separado && Time.realtimeSinceStartup < fin) { Teclas(new[] { Key.D }); yield return null; }
                    Teclas(null);
                    Mover(new Vector3(110.5f, 2.05f, 0), false);
                    yield return new WaitForSeconds(0.8f);
                    float tRev = -1f;
                    yield return Toma("nahual", 7f, () => tRev > 0 && Time.time - tRev > 2.2f,
                        t => { if (tRev < 0 && falso.Revelado) { tRev = Time.time; Marca("revelado"); } return t > 1.5f && tRev < 0 ? new[] { Key.D } : null; });
                    break;
                }
                case "oferta":
                {
                    var zona = FindObjectsByType<DisparadorZona>().First(z => z.evento == "oferta");
                    Mover(zona.transform.position + new Vector3(-3f, 0.05f, 0));
                    yield return new WaitForSeconds(0.8f);
                    bool vista = false;
                    yield return Toma("oferta", 8f, null, t =>
                    {
                        if (!vista && OfertaUI.Activo) { vista = true; Marca("oferta"); }
                        return OfertaUI.Activo ? null : new[] { Key.D };
                    });
                    break;
                }
                case "persecucion":
                {
                    var zonaO = FindObjectsByType<DisparadorZona>().First(z => z.evento == "oferta");
                    Mover(zonaO.transform.position + new Vector3(-1.5f, 0.05f, 0));
                    Teclas(new[] { Key.D });
                    yield return Esperar(() => OfertaUI.Activo, 5f);
                    Teclas(null);
                    yield return new WaitForSeconds(0.5f);
                    OfertaUI.I.Simular(1);
                    yield return Esperar(() => !OfertaUI.Activo, 10f);
                    yield return new WaitForSeconds(1.5f);
                    var zonaP = FindObjectsByType<DisparadorZona>().First(z => z.tipo == DisparadorZona.Tipo.Persecucion);
                    Mover(zonaP.transform.position + new Vector3(-1.2f, 0.05f, 0));
                    yield return Toma("persecucion", 6f, () => j.Muerto,
                        t => t % 0.6f < 0.12f ? new[] { Key.D, Key.LeftShift, Key.Space } : new[] { Key.D, Key.LeftShift });
                    break;
                }
                default:
                    Log("FALLA toma desconocida: " + _toma);
                    break;
            }

            Teclas(null);
            Time.captureFramerate = 0;
            Terminada = true;
        }

        void OnDestroy()
        {
            Time.captureFramerate = 0;
            if (_rt != null) _rt.Release();
        }
    }
}
#endif
