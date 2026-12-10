#if UNITY_EDITOR
// Prueba del Nivel 3 (solo Editor): secuencias sin temporizador, retroalimentación de causa y efecto, la última copa
// del Charro Negro, la persecución a caballo y los dos finales.
// Uso: entrar a Play Mode en el Nivel 3 y ejecutar SendaDeAnimas.Pruebas.PruebaNivel3.Iniciar("<carpeta>")
// (final bueno) o IniciarFinalMalo() (aceptar la copa).
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace SendaDeAnimas.Pruebas
{
    public class PruebaNivel3 : MonoBehaviour
    {
        public static readonly List<string> Registro = new List<string>();
        public static bool Terminada;
        static string _carpeta;
        bool _finalMalo;
        float _maxDeltaPrevio = 0.3333f;

        public static string Iniciar(string carpeta)
        {
            _carpeta = carpeta;
            Directory.CreateDirectory(carpeta);
            Registro.Clear();
            Terminada = false;
            new GameObject("PruebaNivel3").AddComponent<PruebaNivel3>();
            return "prueba del Nivel 3 iniciada";
        }

        public static string IniciarFinalMalo()
        {
            Registro.Clear();
            Terminada = false;
            new GameObject("PruebaNivel3 (final malo)").AddComponent<PruebaNivel3>()._finalMalo = true;
            return "prueba del final malo iniciada";
        }

        public static string Resultado() => (Terminada ? "TERMINADA\n" : "EN CURSO\n") + string.Join("\n", Registro);

        static void Log(string s) { Registro.Add($"[{Time.realtimeSinceStartup:0.0}] {s}"); }
        static void Ok(bool cond, string que) => Log((cond ? "OK    " : "FALLA ") + que);

        IEnumerator Captura(string nombre)
        {
            if (string.IsNullOrEmpty(_carpeta)) yield break;
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(_carpeta, nombre + ".png"), tex.EncodeToPNG());
            Destroy(tex);
        }

        static Keyboard Teclado() => TecladoPrueba.Obtener();

        IEnumerator Pulsar(Key k)
        {
            var kb = Teclado();
            InputSystem.QueueStateEvent(kb, new KeyboardState(k));
            for (int i = 0; i < 3; i++) yield return null;
            InputSystem.QueueStateEvent(kb, new KeyboardState());
            for (int i = 0; i < 3; i++) yield return null;
        }

        static float Paso => Mathf.Min(Time.unscaledDeltaTime, 0.1f);

        static IEnumerator Esperar(Func<bool> cond, float max)
        {
            for (float t = 0; t < max && !cond(); t += Paso) yield return null;
        }

        static void Mover(Vector3 p)
        {
            var j = JuanControlador.I;
            j.transform.position = p;
            j.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
            if (HachiIA.I != null) HachiIA.I.transform.position = p + new Vector3(-1.6f, 0.2f, 0);
            FindAnyObjectByType<CamaraSeguimiento>()?.Centrar();
        }

        static T Cerca<T>(float x) where T : Component =>
            FindObjectsByType<T>().OrderBy(c => Mathf.Abs(c.transform.position.x - x)).FirstOrDefault();

        IEnumerator AbrirSecuencia(OfrendaSecuencia o)
        {
            yield return new WaitForSeconds(0.8f);      // tras rezar en la ofrenda anterior, Juan queda ocupado un momento
            Mover(o.transform.position + new Vector3(-0.3f, 0.05f, 0));
            yield return new WaitForSeconds(0.4f);
            yield return Pulsar(Key.E);
            yield return Esperar(() => SecuenciaUI.Activo, 2f);
        }

        /// <summary>Coloca bien todos los pasos que falten y cierra la conclusión.</summary>
        IEnumerator CompletarSecuencia(SecuenciaUI ui)
        {
            for (int guarda = 0; SecuenciaUI.Activo && guarda < 200; guarda++)
            {
                if (SecuenciaUI.EnRetro)
                {
                    yield return new WaitForSecondsRealtime(0.9f);
                    EntradaSimulada.Avances++;
                    yield return Esperar(() => !SecuenciaUI.EnRetro, 2f);
                    continue;
                }
                if (ui.Ofrenda != null && ui.Colocados < ui.Ofrenda.pares.Length) ui.SimularEleccion(ui.FilaCorrecta);
                yield return new WaitForSecondsRealtime(0.1f);
            }
            yield return Esperar(() => !SecuenciaUI.Activo, 3f);
        }

        IEnumerator Start()
        {
            _maxDeltaPrevio = Time.maximumDeltaTime;
            Time.maximumDeltaTime = 0.1f;
            if (_finalMalo) yield return FinalMalo();
            else yield return Completa();
            Time.maximumDeltaTime = _maxDeltaPrevio;
            Terminada = true;
        }

        IEnumerator Completa()
        {
            var j = JuanControlador.I;
            var ofrendas = FindObjectsByType<OfrendaSecuencia>().OrderBy(o => o.transform.position.x).ToArray();
            var charro = FindAnyObjectByType<CharroOferta>();
            var jinete = FindAnyObjectByType<CharroJinete>();
            var ui = SecuenciaUI.I;
            var d = DatosPartida.Actual;
            var b = AudioJuego.B;
            Ok(j != null && HachiIA.I != null && Juego.I != null && ui != null && OfertaUI.I != null, "Juan, Hachi, el director y las interfaces de secuencia y de la copa existen");
            Ok(Juego.I.numeroNivel == 3 && Juego.I.nombreNivel == "El Pueblo de la Fiesta Eterna" && Juego.I.conFinales, "es el Nivel 3 (el último, con dos finales)");
            Ok(ofrendas.Length == 3 && ofrendas.Select(o => o.pares.Length).SequenceEqual(new[] { 4, 5, 6 }), $"3 ofrendas con secuencias cada vez más largas ({string.Join("/", ofrendas.Select(o => o.pares.Length))} pasos)");
            Ok(charro != null && jinete != null && b.charroCascosLoop != null && b.charroRisa != null && b.musicaFinFiestaEterna != null,
               "el Charro Negro (en la barra y a caballo) y sus sonidos");
            yield return new WaitForSeconds(1.2f);
            Ok(Mathf.Abs(j.transform.position.y) < 0.2f, $"Juan está sobre el suelo (y={j.transform.position.y:0.00})");
            yield return Captura("01_inicio");

            // ---- 1. Primera ofrenda: sin temporizador, retroalimentación de causa y efecto
            var o1 = ofrendas[0];
            j.farol.Combustible = 100f;
            yield return AbrirSecuencia(o1);
            Ok(SecuenciaUI.Activo && ui.panel.activeSelf && j.Bloqueado, "E en la ofrenda abre el reto de ordenar y Juan se detiene");
            Ok(Time.timeScale == 0f, "mientras Juan piensa, el mundo se detiene (nada lo apresura)");
            float petroleoAlAbrir = j.farol.Combustible;
            yield return new WaitForSecondsRealtime(4f);
            Ok(SecuenciaUI.Activo && !SecuenciaUI.EnRetro && ui.Fallos == 0 && ui.Colocados == 0, "no hay temporizador: esperar 4 s no cuenta como error");
            int c0 = ui.Cursor;
            yield return Pulsar(Key.S);
            Ok(ui.Cursor != c0, "S mueve la selección entre los pasos revueltos");
            yield return Captura("02_secuencia");

            // un paso que todavía no puede ir: se explica qué lo hace posible
            int filaMala = Enumerable.Range(0, o1.pares.Length).First(f => ui.PasoEnFila(f) == o1.pares.Length - 1);
            ui.SimularEleccion(filaMala);
            yield return Esperar(() => SecuenciaUI.EnRetro, 2f);
            var ultimo = o1.pares[o1.pares.Length - 1];
            Ok(SecuenciaUI.EnRetro && ui.retroTexto.text.Contains(ultimo.explicacion), $"poner «{ultimo.concepto}» primero explica su causa: {ultimo.explicacion}");
            Ok(ui.Fallos == 1 && ui.Colocados == 0 && Mathf.Abs(j.farol.Combustible - petroleoAlAbrir) < 0.01f,
               $"equivocarse no cuesta petróleo ni tiempo: solo se vuelve a pensar ({petroleoAlAbrir:0.0} → {j.farol.Combustible:0.0})");
            yield return Captura("03_retro");
            yield return new WaitForSecondsRealtime(1f);
            EntradaSimulada.Avances++;
            yield return Esperar(() => !SecuenciaUI.EnRetro, 2f);
            ui.SimularEleccion(filaMala);
            yield return Esperar(() => SecuenciaUI.EnRetro, 2f);
            Ok(ui.retroTexto.text.Contains("Pista") && ui.retroTexto.text.Contains(o1.pares[0].explicacion), "al segundo intento fallido en el mismo lugar, una pista más clara");
            yield return new WaitForSecondsRealtime(1f);
            EntradaSimulada.Avances++;
            yield return Esperar(() => !SecuenciaUI.EnRetro, 2f);

            // con el teclado: W/S hasta el paso correcto y E
            for (int k = 0; k < 8 && ui.Cursor != ui.FilaCorrecta; k++) yield return Pulsar(Key.S);
            yield return Pulsar(Key.E);
            Ok(ui.Colocados == 1 && ui.nexo.text.Contains(o1.pares[0].concepto), "con W/S y E se coloca el primer paso y se explica por qué va ahí");
            yield return CompletarSecuencia(ui);
            Ok(o1.Completa && !SecuenciaUI.Activo && Time.timeScale == 1f, "ordenar todos los pasos enciende la ofrenda y el mundo sigue");
            Ok(d.retosSuperados.Contains(o1.id) && d.ultimoAltar == o1.id, "la ofrenda encendida guarda la partida");
            Ok(d.nivel.retosAciertos == 4 && d.nivel.retosFallos == 2, $"se registran los aciertos y los intentos fallidos ({d.nivel.retosAciertos} y {d.nivel.retosFallos})");

            // ---- 2. Las otras dos ofrendas
            foreach (var o in ofrendas.Skip(1))
            {
                yield return AbrirSecuencia(o);
                yield return CompletarSecuencia(ui);
            }
            Ok(ofrendas.All(o => o.Completa), "las tres ofrendas se encienden (5 y 6 pasos)");
            Ok(d.nivel.segundosSecuencias > 3f, $"el tiempo ordenando secuencias se registra solo como dato ({d.nivel.segundosSecuencias:0} s)");

            // ---- 3. La última copa: rechazarla cuesta más con poca Voluntad
            Ok(OfertaUI.TiempoRechazo(20) > OfertaUI.TiempoRechazo(80) + 1.5f, $"con poca Voluntad hay que sostener el «no» más tiempo ({OfertaUI.TiempoRechazo(20):0.0} s contra {OfertaUI.TiempoRechazo(80):0.0} s)");
            var zonaOferta = FindObjectsByType<DisparadorZona>().First(z => z.evento == "oferta");
            Mover(zonaOferta.transform.position + new Vector3(-1.5f, 0.05f, 0));
            yield return new WaitForSeconds(0.3f);
            var kb = Teclado();
            InputSystem.QueueStateEvent(kb, new KeyboardState(Key.D));
            yield return Esperar(() => OfertaUI.Activo, 3f);
            InputSystem.QueueStateEvent(kb, new KeyboardState());
            Ok(OfertaUI.Activo && j.Bloqueado, "al llegar a la barra, el Charro Negro ofrece la última copa");
            yield return Captura("04_oferta");
            yield return Pulsar(Key.E);                // una pulsación corta no basta para rechazar
            Ok(OfertaUI.Activo && OfertaUI.I.Resultado == 0, "rechazar no es una pulsación: hay que mantener la tecla");
            float t0 = Time.realtimeSinceStartup;
            OfertaUI.I.Simular(1);
            yield return Esperar(() => !OfertaUI.Activo, 8f);
            float tardo = Time.realtimeSinceStartup - t0;
            Ok(OfertaUI.I.Resultado == 1 && d.charroRechazado, $"manteniendo la tecla, Juan rechaza la copa ({tardo:0.0} s; con Voluntad {d.voluntad} hacen falta {OfertaUI.TiempoRechazo(d.voluntad):0.0} s)");
            yield return Esperar(() => !charro.EnCurso, 6f);
            Ok(!charro.arte.activeSelf && !j.Bloqueado, "el Charro se ríe y desaparece");

            // ---- 4. La persecución a caballo
            var zonaP = FindObjectsByType<DisparadorZona>().First(z => z.tipo == DisparadorZona.Tipo.Persecucion);
            var altar3 = Cerca<Altar>(zonaP.transform.position.x - 5f);
            altar3.Interactuar(j);                     // rezar antes de salir (punto de reaparición)
            Mover(zonaP.transform.position + new Vector3(-1.2f, 0.05f, 0));
            InputSystem.QueueStateEvent(kb, new KeyboardState(Key.D));
            yield return Esperar(() => jinete.Persigue, 3f);
            InputSystem.QueueStateEvent(kb, new KeyboardState());
            float dx = j.transform.position.x - jinete.transform.position.x;
            Ok(jinete.Persigue && dx > 3f && dx < 7.5f && j.Adrenalina, $"al salir de la cantina, el Charro aparece a caballo detrás de Juan, dentro de la cámara ({dx:0.0} u)");
            yield return new WaitForSeconds(0.5f);
            yield return Captura("05_persecucion");
            yield return Esperar(() => j.Muerto, 6f);
            Ok(j.Muerto, "si Juan se queda quieto, el Charro lo alcanza");
            yield return Esperar(() => Juego.I.Hud.pista.text.Contains("Charro"), 6f);
            Ok(Juego.I.Hud.pista.text.Contains("Charro"), "el aviso dice que fue el Charro Negro");
            yield return Esperar(() => !j.Muerto && Time.timeScale > 0f && !jinete.Persigue, 10f);
            yield return new WaitForSeconds(1f);
            Ok(!j.Muerto && Mathf.Abs(j.transform.position.x - altar3.PuntoReaparicion.x) < 1.5f && !jinete.Persigue, $"reaparece en el altar de afuera (x={j.transform.position.x:0.0})");

            // otra vez, ahora corriendo y saltando: la estamina no se agota y Juan llega al puente
            Mover(zonaP.transform.position + new Vector3(-1.2f, 0.05f, 0));
            bool alcanzado = false;
            float minEstamina = 1f;
            for (float t = 0; t < 20f && !Juego.I.Hud.panelRecuerdo.gameObject.activeSelf; t += 0.25f)
            {
                InputSystem.QueueStateEvent(kb, new KeyboardState(Key.D, Key.LeftShift, Key.Space));
                yield return new WaitForSeconds(0.1f);
                InputSystem.QueueStateEvent(kb, new KeyboardState(Key.D, Key.LeftShift));
                yield return new WaitForSeconds(0.15f);
                if (j.Muerto) { alcanzado = true; break; }
                if (jinete.Persigue) minEstamina = Mathf.Min(minEstamina, j.Estamina01);
            }
            InputSystem.QueueStateEvent(kb, new KeyboardState());
            Ok(!alcanzado, "corriendo y saltando las rocas, el Charro no lo alcanza");
            Ok(minEstamina > 0.9f, $"durante la persecución correr no agota la estamina (mínimo {minEstamina:P0})");

            // ---- 5. El final bueno
            yield return Esperar(() => Juego.I.Hud.panelRecuerdo.gameObject.activeSelf, 8f);
            Ok(Juego.I.Hud.panelRecuerdo.gameObject.activeSelf && Juego.I.Hud.recuerdoTitulo.text == "Amanecer", "al cruzar el Puente del Alba: final «Amanecer»");
            yield return new WaitForSecondsRealtime(3f);
            Ok(FinalVisible(), "la ilustración del final «Amanecer» se ve (no queda tapada por el fundido negro)");
            yield return Captura("06_final_amanecer");
            EntradaSimulada.Avances++;
            yield return Esperar(() => Juego.I.Hud.panelFin.activeSelf, 6f);
            var resumen = Juego.I.Hud.finResumen.text;
            Log("resumen: " + resumen.Replace("\n", " | "));
            Ok(Juego.I.Hud.panelFin.activeSelf && Juego.I.Hud.finTitulo.text.Contains("Amanecer"), "el resumen final lleva el nombre del final");
            Ok(resumen.Contains("Tiempo en el nivel") && resumen.Contains("ordenando secuencias") && resumen.Contains("solo como dato"),
               "el tiempo aparece solo como dato informativo en el fin del nivel");
            Ok(resumen.Contains("Ofrendas encendidas: 3/3") && resumen.Contains("Pasos:"), "y cuenta las ofrendas y los pasos");
            Ok(d.contenidoTerminado, "la partida queda terminada");
            yield return Captura("07_fin");
        }

        /// <summary>El panel del final está opaco y, si el fundido negro está puesto, se dibuja encima de él.</summary>
        static bool FinalVisible()
        {
            var h = Juego.I.Hud;
            var p = h.panelRecuerdo;
            if (!p.gameObject.activeInHierarchy || p.alpha < 0.95f) return false;
            if (h.fundido == null || h.fundido.alpha < 0.05f) return true;
            return p.transform.parent == h.fundido.transform.parent && p.transform.GetSiblingIndex() > h.fundido.transform.GetSiblingIndex();
        }

        IEnumerator FinalMalo()
        {
            var j = JuanControlador.I;
            var d = DatosPartida.Actual;
            d.charroRechazado = false;
            var zonaOferta = FindObjectsByType<DisparadorZona>().First(z => z.evento == "oferta");
            // las ofrendas no importan para esta prueba: se quitan las neblinas
            foreach (var o in FindObjectsByType<OfrendaSecuencia>()) if (o.barrera) o.barrera.SetActive(false);
            yield return new WaitForSeconds(1f);
            Mover(zonaOferta.transform.position + new Vector3(-1.5f, 0.05f, 0));
            var kb = Teclado();
            InputSystem.QueueStateEvent(kb, new KeyboardState(Key.D));
            yield return Esperar(() => OfertaUI.Activo, 3f);
            InputSystem.QueueStateEvent(kb, new KeyboardState());
            Ok(OfertaUI.Activo, "el Charro ofrece la última copa");
            yield return Pulsar(Key.S);
            Ok(OfertaUI.I.Opcion == 1, "S elige «Aceptar la copa»");
            yield return Pulsar(Key.E);
            yield return Esperar(() => Juego.I.Hud.panelRecuerdo.gameObject.activeSelf, 8f);
            Ok(Juego.I.Hud.panelRecuerdo.gameObject.activeSelf && Juego.I.Hud.recuerdoTitulo.text == "Fiesta eterna", "aceptarla lleva al final «Fiesta eterna»");
            yield return new WaitForSecondsRealtime(3f);
            Ok(FinalVisible(), "la ilustración del final «Fiesta eterna» se ve (no queda tapada por el fundido negro)");
            yield return Captura("08_final_fiesta");
            EntradaSimulada.Avances++;
            yield return Esperar(() => Juego.I.Hud.panelFin.activeSelf, 6f);
            Ok(Juego.I.Hud.panelFin.activeSelf && Juego.I.Hud.finTitulo.text.Contains("Fiesta eterna") && Juego.I.FinalAlcanzado == 2,
               "el resumen final dice «Fiesta eterna»");
        }
    }
}
#endif
