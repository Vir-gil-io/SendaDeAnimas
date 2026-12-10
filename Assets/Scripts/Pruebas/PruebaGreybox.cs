#if UNITY_EDITOR
// Prueba automática del nivel de prueba en greybox (GDD 4.2) en Play Mode (solo Editor; no entra en las builds).
// Recorre cada pieza del nivel: caminata, lata, charco, enemigo que patrulla, escondite, recuerdo, Sombra y altar.
// Uso: entrar a Play Mode en NivelPrueba_Greybox y ejecutar SendaDeAnimas.Pruebas.PruebaGreybox.Iniciar("<carpeta>").
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace SendaDeAnimas.Pruebas
{
    public class PruebaGreybox : MonoBehaviour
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
            new GameObject("PruebaGreybox").AddComponent<PruebaGreybox>();
            return "prueba del nivel greybox iniciada";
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

        IEnumerator Pulsar(Key k)
        {
            var kb = TecladoPrueba.Obtener();
            InputSystem.QueueStateEvent(kb, new KeyboardState(k));
            for (int i = 0; i < 3; i++) yield return null;
            InputSystem.QueueStateEvent(kb, new KeyboardState());
            for (int i = 0; i < 3; i++) yield return null;
        }

        static void Mover(Vector3 p)
        {
            var j = JuanControlador.I;
            j.transform.position = p;
            j.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
            if (HachiIA.I != null) HachiIA.I.transform.position = p + new Vector3(-1.6f, 0.2f, 0);
            var cam = Object.FindAnyObjectByType<CamaraSeguimiento>();
            if (cam != null) cam.Centrar();
        }

        IEnumerator Start()
        {
            const string clave = "SendaDeAnimas.Partida";
            string guardadoAntes = PlayerPrefs.GetString(clave, "<sin partida>");
            var j = JuanControlador.I;
            var kb = TecladoPrueba.Obtener();
            Ok(j != null && HachiIA.I != null && Juego.I != null && Juego.I.nivelDePrueba, "Juan, Hachi y el director del nivel de prueba existen");
            Ok(DatosPartida.SinGuardar, "el nivel de prueba no guarda la partida del jugador");
            yield return new WaitForSeconds(1.5f);
            Ok(Mathf.Abs(j.transform.position.y) < 0.2f, $"Juan está sobre los bloques grises (y={j.transform.position.y:0.00})");
            yield return Captura("01_greybox_inicio");

            // ---- 1. Zona de caminata
            float x0 = j.transform.position.x;
            for (float t = 0; t < 1f; t += Time.deltaTime) { InputSystem.QueueStateEvent(kb, new KeyboardState(Key.D)); InputSystem.Update(); yield return null; }
            InputSystem.QueueStateEvent(kb, new KeyboardState()); InputSystem.Update();
            Ok(j.transform.position.x - x0 > 1.5f, $"D mueve a Juan por la zona de caminata ({x0:0.0} → {j.transform.position.x:0.0})");

            // ---- 2. Lata de combustible
            var lata = FindObjectsByType<Recogible>().First(r => r.tipo == Recogible.Tipo.Lata);
            j.farol.Combustible = 30f;
            Mover(lata.transform.position + new Vector3(-0.4f, 0.05f, 0));
            yield return new WaitForSeconds(0.3f);
            lata.Interactuar(j);
            yield return new WaitForSeconds(0.3f);
            Ok(Mathf.Abs(j.farol.Combustible - 75f) < 1f, $"la lata recarga 45 s de farol (30 → {j.farol.Combustible:0})");

            // ---- 3. Charco que genera ruido
            var lloronas = LloronaIA.Todas.ToList();
            foreach (var l in lloronas) l.enabled = false;              // que no interfieran mientras se mide el ruido
            Mover(new Vector3(16.5f, 0.05f, 0));
            yield return new WaitForSeconds(0.5f);
            float maxRuido = 0f;
            for (float t = 0; t < 2.2f; t += Time.deltaTime)
            {
                InputSystem.QueueStateEvent(kb, new KeyboardState(Key.D)); InputSystem.Update();
                if (Time.time - Ruido.UltimoTiempo < 0.1f) maxRuido = Mathf.Max(maxRuido, Ruido.UltimoRadio);
                yield return null;
            }
            InputSystem.QueueStateEvent(kb, new KeyboardState()); InputSystem.Update();
            Ok(maxRuido >= 7.9f, $"caminar en el charco hace ruido de radio 8 (máximo medido {maxRuido:0.0})");
            yield return Captura("02_greybox_charco");
            foreach (var l in lloronas) l.enabled = true;

            // ---- 4. Enemigo básico que patrulla
            var llo = lloronas.First();
            Mover(new Vector3(9f, 0.05f, 0));                             // lejos, para que no lo detecte
            j.farol.Encender(false);
            float xMin = float.MaxValue, xMax = float.MinValue;
            for (float t = 0; t < 9f; t += Time.deltaTime)
            {
                xMin = Mathf.Min(xMin, llo.Posicion.x); xMax = Mathf.Max(xMax, llo.Posicion.x);
                yield return null;
            }
            Ok(AudioJuego.I.CalmaGrillos > 0.9f, $"lejos de las leyendas, los grillos cantan (calma {AudioJuego.I.CalmaGrillos:0.00})");
            Ok(llo.EstadoActual == LloronaIA.Estado.Patrulla && xMax - xMin > 3f && xMin >= llo.limiteIzq - 0.6f && xMax <= llo.limiteDer + 0.6f,
               $"el enemigo patrulla entre sus límites ({xMin:0.0}–{xMax:0.0}, límites {llo.limiteIzq:0.0}–{llo.limiteDer:0.0})");

            // ---- 5. Escondite
            var esc = FindObjectsByType<Escondite>().First();
            Mover(esc.transform.position + new Vector3(0, 0.05f, 0));
            yield return new WaitForSeconds(0.4f);
            esc.Interactuar(j);
            yield return new WaitForSeconds(0.5f);
            Ok(j.Escondido, $"Juan se esconde en «{esc.name}»");
            for (float t = 0; t < 3f && AudioJuego.I.CalmaGrillos > 0.05f; t += Time.deltaTime) yield return null;
            Ok(AudioJuego.I.CalmaGrillos < 0.05f, $"con La Llorona cerca, los grillos se callan (calma {AudioJuego.I.CalmaGrillos:0.00})");
            yield return Captura("03_greybox_escondite");
            j.SalirEscondite();
            yield return new WaitForSeconds(1f);
            foreach (var l in lloronas) l.enabled = false;

            // ---- 6. Recuerdo
            var rec = FindObjectsByType<Recogible>().First(r => r.tipo == Recogible.Tipo.Recuerdo);
            Mover(rec.transform.position + new Vector3(-0.4f, -0.2f, 0));
            yield return new WaitForSeconds(0.4f);
            int vol = DatosPartida.Actual.voluntad;
            rec.Interactuar(j);
            yield return new WaitForSecondsRealtime(3.5f);
            Ok(Juego.I.Hud.panelRecuerdo.gameObject.activeSelf, "el recuerdo muestra su escena");
            yield return Pulsar(Key.E);
            yield return new WaitForSecondsRealtime(1.5f);
            Ok(DatosPartida.Actual.voluntad == vol + 10 && !Juego.I.Hud.panelRecuerdo.gameObject.activeSelf, $"recuperar el recuerdo da +10 de Voluntad ({vol} → {DatosPartida.Actual.voluntad})");

            // ---- 7. Sombra y ladrido de Hachi
            var sombra = FindObjectsByType<SombraIA>().First();
            Mover(sombra.transform.position + new Vector3(-3f, 0.05f, 0));
            float limite = Time.time + 10f;
            while (sombra.EstadoActual != SombraIA.Estado.Disipada && Time.time < limite) yield return null;
            Ok(sombra.EstadoActual == SombraIA.Estado.Disipada, $"Hachi revela y disipa la Sombra ({sombra.EstadoActual})");
            yield return Captura("04_greybox_sombra");

            // ---- 8. Altar: cura y fija el punto de reaparición, sin tocar la partida guardada
            var altar = FindObjectsByType<Altar>().First();
            j.RecibirGolpe(CausaMuerte.Llorona, j.transform.position + Vector3.right);
            yield return new WaitForSeconds(0.5f);
            bool herido = j.Herido;
            Mover(altar.transform.position + new Vector3(-0.6f, 0.05f, 0));
            yield return new WaitForSeconds(0.4f);
            altar.Interactuar(j);
            yield return new WaitForSeconds(0.5f);
            Ok(herido && !j.Herido && DatosPartida.Actual.ultimoAltar == altar.id, "rezar en el altar cura a Juan y marca el punto de reaparición");
            Ok(PlayerPrefs.GetString(clave, "<sin partida>") == guardadoAntes, "la partida guardada del jugador no cambió");
            yield return Captura("05_greybox_altar");

            Log("errores de consola: ver consola del Editor");
            Terminada = true;
        }
    }
}
#endif
