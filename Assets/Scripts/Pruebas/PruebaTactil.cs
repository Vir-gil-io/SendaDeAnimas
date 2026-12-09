#if UNITY_EDITOR
// Prueba automática de los controles táctiles (solo Editor; no entra en las builds). Fuerza los botones en pantalla,
// los «toca» con eventos de puntero, como lo haría un dedo, y comprueba que Juan responde. Uso: entrar a Play Mode
// en el Nivel 1 y ejecutar SendaDeAnimas.Pruebas.PruebaTactil.Iniciar("<carpeta de salida>").
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SendaDeAnimas.Pruebas
{
    public class PruebaTactil : MonoBehaviour
    {
        public static readonly List<string> Registro = new List<string>();
        public static bool Terminada;
        static string _carpeta;

        public static string Iniciar(string carpeta)
        {
            _carpeta = carpeta;
            Directory.CreateDirectory(carpeta);
            Registro.Clear();
            Terminada = false;
            new GameObject("PruebaTactil").AddComponent<PruebaTactil>();
            return "prueba iniciada";
        }

        public static string Resultado() => (Terminada ? "TERMINADA\n" : "EN CURSO\n") + string.Join("\n", Registro);

        static void Log(string s) { Registro.Add($"[{Time.realtimeSinceStartup:0.0}] {s}"); }

        static void Ok(bool cond, string que) => Log((cond ? "OK    " : "FALLA ") + que);

        IEnumerator Captura(string nombre)
        {
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(_carpeta, nombre + ".png"), tex.EncodeToPNG());
            Destroy(tex);
        }

        static GameObject Boton(string nombre) => ControlesTactiles.I.botones.transform.Find(nombre)?.gameObject;

        static void Tocar(string nombre, bool abajo)
        {
            var ev = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            if (abajo) ExecuteEvents.Execute(Boton(nombre), ev, ExecuteEvents.pointerDownHandler);
            else ExecuteEvents.Execute(Boton(nombre), ev, ExecuteEvents.pointerUpHandler);
        }

        static IEnumerator Cuadros(int n) { for (int i = 0; i < n; i++) yield return null; }

        /// <summary>Mantiene el botón y evalúa la condición mientras está presionado.</summary>
        IEnumerator Mantener(string nombre, float segundos)
        {
            Tocar(nombre, true);
            yield return Cuadros(2);
            yield return new WaitForSecondsRealtime(segundos);
        }

        IEnumerator Start()
        {
            // Los botones «presionan» un teclado virtual; por defecto el Editor ignora los teclados si la vista Game no tiene
            // el foco. TecladoPrueba ajusta el Input System para que reciban teclas igual que en el celular.
            TecladoPrueba.Obtener();
            ControlesTactiles.Forzar = true;
            var ct = ControlesTactiles.Crear();
            foreach (var l in LloronaIA.Todas.ToArray()) l.enabled = false;
            var j = JuanControlador.I;
            Ok(ct != null && ct.botones.activeSelf, "los controles táctiles aparecen en el nivel");
            string[] nombres = { "Izquierda", "Derecha", "Arriba", "Abajo", "Saltar", "Interactuar", "Correr", "Agachar", "Farol", "Copal", "Hachi", "Pausa" };
            var faltan = nombres.Where(n => Boton(n) == null).ToArray();
            Ok(faltan.Length == 0, "existen los 12 botones" + (faltan.Length > 0 ? " (faltan: " + string.Join(", ", faltan) + ")" : ""));
            yield return new WaitForSeconds(1.5f);

            // los botones no se tapan entre sí ni se salen de la pantalla
            var rects = nombres.Select(n => (n, r: Rect(Boton(n).GetComponent<RectTransform>()))).ToArray();
            var choques = (from a in rects from b in rects where string.CompareOrdinal(a.n, b.n) < 0 && a.r.Overlaps(b.r) select a.n + "/" + b.n).ToArray();
            Ok(choques.Length == 0, "ningún botón se encima con otro" + (choques.Length > 0 ? ": " + string.Join(", ", choques) : ""));
            var fuera = rects.Where(t => t.r.xMin < 0 || t.r.yMin < 0 || t.r.xMax > Screen.width || t.r.yMax > Screen.height).Select(t => t.n).ToArray();
            Ok(fuera.Length == 0, $"todos caben en la pantalla de {Screen.width}×{Screen.height}" + (fuera.Length > 0 ? ": " + string.Join(", ", fuera) : ""));
            Log($"botón más pequeño: {rects.Min(t => t.r.width):0} px (dpi {Screen.dpi:0})");
            yield return Captura("tactil_nivel1");
            Ok(HUD.NombreTecla(Controles.Copal) == "COPAL" && HUD.NombreTecla(Controles.Interactuar) == "E" && HUD.NombreTecla(Controles.Saltar) == "SALTAR",
               $"las ayudas nombran los botones en pantalla ({HUD.NombreTecla(Controles.Copal)}, {HUD.NombreTecla(Controles.Interactuar)}, {HUD.NombreTecla(Controles.Saltar)})");
            Juego.I.Hud.Pista("Copal: cuando una leyenda esté cerca, " + ControlesTactiles.T("pulsa Q (LB)", "toca COPAL") + " para aturdirla 5 segundos. Puedes cargar dos.", 8f);
            yield return new WaitForSeconds(0.6f);
            yield return Captura("tactil_pista");

            // moverse
            float x0 = j.transform.position.x;
            yield return Mantener("Derecha", 1f);
            Ok(Controles.Mover.ReadValue<float>() > 0.5f, $"► mueve el eje a la derecha ({Controles.Mover.ReadValue<float>():0.0})");
            Tocar("Derecha", false);
            float x1 = j.transform.position.x;
            Ok(x1 - x0 > 0.5f, $"► Juan camina a la derecha ({x1 - x0:0.00} m)");
            yield return Cuadros(5);
            yield return Mantener("Izquierda", 1f);
            Tocar("Izquierda", false);
            Ok(j.transform.position.x < x1 - 0.5f, $"◄ Juan camina a la izquierda ({j.transform.position.x - x1:0.00} m)");
            yield return Cuadros(5);
            yield return Mantener("Arriba", 0.2f);
            Ok(Controles.Mirar.ReadValue<float>() > 0.5f, "▲ mira arriba / elige arriba");
            Tocar("Arriba", false);
            yield return Mantener("Abajo", 0.2f);
            Ok(Controles.Mirar.ReadValue<float>() < -0.5f, "▼ mira abajo / elige abajo");
            Tocar("Abajo", false);
            yield return Cuadros(5);

            // correr y agacharse
            Tocar("Correr", true);
            yield return Mantener("Derecha", 0.6f);
            Ok(j.Corriendo, "Correr + ► hace correr a Juan");
            Tocar("Derecha", false); Tocar("Correr", false);
            yield return new WaitForSeconds(0.5f);
            yield return Mantener("Agachar", 0.4f);
            Ok(Controles.Agachar.IsPressed(), "Agach. mantiene agachado");
            Tocar("Agachar", false);
            yield return new WaitForSeconds(0.5f);

            // saltar
            yield return new WaitUntil(() => j.EnSuelo);
            float y0 = j.transform.position.y, yMax = y0;
            Tocar("Saltar", true);
            for (float t = 0; t < 0.5f; t += Time.deltaTime) { yMax = Mathf.Max(yMax, j.transform.position.y); yield return null; }
            Tocar("Saltar", false);
            Ok(yMax - y0 > 0.3f, $"Saltar hace saltar a Juan ({yMax - y0:0.00} m)");
            yield return new WaitForSeconds(1f);

            // farol
            bool f0 = j.farol.Encendido;
            yield return Mantener("Farol", 0.1f);
            Tocar("Farol", false);
            yield return Cuadros(3);
            Ok(j.farol.Encendido != f0 || j.farol.Combustible <= 0f, $"Farol enciende/apaga el farol ({f0} → {j.farol.Encendido})");
            yield return Mantener("Farol", 0.1f);
            Tocar("Farol", false);
            yield return Cuadros(3);

            // pausa
            yield return Mantener("Pausa", 0.1f);
            Tocar("Pausa", false);
            yield return new WaitForSecondsRealtime(0.5f);
            Ok(Juego.Pausado && Time.timeScale == 0f, "II abre la pausa");
            Ok(ct.botones.activeSelf, "los botones siguen visibles en la pausa (II la cierra)");
            yield return Captura("tactil_pausa");
            yield return Mantener("Pausa", 0.1f);
            Tocar("Pausa", false);
            yield return new WaitForSecondsRealtime(0.5f);
            Ok(!Juego.Pausado && Time.timeScale > 0f, "II cierra la pausa");

            ControlesTactiles.Forzar = false;
            Log("fin");
            Terminada = true;
            Destroy(gameObject);
        }

        static Rect Rect(RectTransform rt)
        {
            var c = new Vector3[4];
            rt.GetWorldCorners(c);   // Screen Space Overlay: coordenadas de pantalla
            return new Rect(c[0].x, c[0].y, c[2].x - c[0].x, c[2].y - c[0].y);
        }
    }
}
#endif
