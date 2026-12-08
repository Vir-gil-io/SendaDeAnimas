#if UNITY_EDITOR
// Prueba automática del Nivel 2 en Play Mode (solo Editor; no entra en las builds). Recorre la Lechuza, los retos de
// relacionar con su minipausa educativa, los dos perros de la neblina, la persecución final y el resumen.
// Uso: entrar a Play Mode en el Nivel 2 y ejecutar SendaDeAnimas.Pruebas.PruebaNivel2.Iniciar("<carpeta de salida>").
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering.Universal;

namespace SendaDeAnimas.Pruebas
{
    public class PruebaNivel2 : MonoBehaviour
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
            new GameObject("PruebaNivel2").AddComponent<PruebaNivel2>();
            return "prueba del Nivel 2 iniciada";
        }

        public static string Resultado() => (Terminada ? "TERMINADA\n" : "EN CURSO\n") + string.Join("\n", Registro);

        /// <summary>Prueba corta: si Juan cae de la tabla al hoyo del cerro, puede salir saltando hacia los dos lados.</summary>
        public static string IniciarHoyo()
        {
            Registro.Clear();
            Terminada = false;
            new GameObject("PruebaHoyo").AddComponent<PruebaNivel2>()._soloHoyo = true;
            return "prueba del hoyo iniciada";
        }

        bool _soloHoyo;

        IEnumerator SalirDelHoyo(Key lado, Func<bool> fuera)
        {
            Mover(new Vector3(67.5f, 0.05f, 0));
            yield return new WaitForSeconds(0.5f);
            var kb = Teclado();
            for (float t = 0; t < 8f && !fuera(); t += 0.25f)
            {
                InputSystem.QueueStateEvent(kb, new KeyboardState(lado, Key.Space));
                yield return new WaitForSeconds(0.12f);
                InputSystem.QueueStateEvent(kb, new KeyboardState(lado));
                yield return new WaitForSeconds(0.13f);
            }
            InputSystem.QueueStateEvent(kb, new KeyboardState());
            yield return null;
        }

        IEnumerator PruebaHoyo()
        {
            var j = JuanControlador.I;
            Time.maximumDeltaTime = 0.1f;
            j.Curar();
            j.farol.Encender(false);
            foreach (var s in FindObjectsByType<SombraIA>()) if (Mathf.Abs(s.transform.position.x - 67f) < 8f) s.gameObject.SetActive(false);   // solo se prueba el terreno
            yield return SalirDelHoyo(Key.D, () => j.transform.position.x > 74.5f);
            Ok(j.transform.position.x > 74.5f, $"desde el fondo del hoyo, Juan sale saltando hacia adelante (x={j.transform.position.x:0.0})");
            yield return SalirDelHoyo(Key.A, () => j.transform.position.x < 60.5f);
            Ok(j.transform.position.x < 60.5f, $"y también hacia atrás (x={j.transform.position.x:0.0})");
            Terminada = true;
            Destroy(gameObject);
        }

        static void Log(string s) { Registro.Add($"[{Time.realtimeSinceStartup:0.0}] {s}"); }

        static void Ok(bool cond, string que) => Log((cond ? "OK    " : "FALLA ") + que);

        IEnumerator Captura(string nombre)
        {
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

        /// <summary>Mantiene una tecla hasta que se cumpla la condición o pase el tiempo máximo.</summary>
        IEnumerator Mantener(Key k, float max, Func<bool> hasta)
        {
            var kb = Teclado();
            InputSystem.QueueStateEvent(kb, new KeyboardState(k));
            for (float t = 0; t < max && !hasta(); t += Paso) yield return null;
            InputSystem.QueueStateEvent(kb, new KeyboardState());
            yield return null;
        }

        /// <summary>Tiempo que cuenta cada cuadro en las esperas: acotado para que un tirón del editor no se coma la espera.</summary>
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
            if (HachiIA.I != null && !HachiIA.I.Separado) HachiIA.I.transform.position = p + new Vector3(-1.6f, 0.2f, 0);
            var cam = FindAnyObjectByType<CamaraSeguimiento>();
            if (cam != null) cam.Centrar();
        }

        static void Privado(object o, string campo, object valor) =>
            o.GetType().GetField(campo, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(o, valor);

        static T Cerca<T>(float x) where T : Component =>
            FindObjectsByType<T>().OrderBy(c => Mathf.Abs(c.transform.position.x - x)).FirstOrDefault();

        /// <summary>Relaciona todas las parejas que falten con la respuesta correcta.</summary>
        IEnumerator CompletarReto(RetoUI ui)
        {
            int fallos0 = ui.Fallos, minipausasInesperadas = 0;
            for (int guarda = 0; RetoUI.Activo && guarda < 200; guarda++)
            {
                if (RetoUI.EnMinipausa)
                {
                    // una minipausa inesperada (p. ej. se consumió la veladora): se anota y se continúa
                    Log($"      (minipausa «{ui.minipausaTitulo.text}» con {ui.Resueltos} parejas resueltas; se continúa)");
                    minipausasInesperadas++;
                    yield return new WaitForSecondsRealtime(1.4f);
                    EntradaSimulada.Avances++;
                    yield return Esperar(() => !RetoUI.EnMinipausa, 2f);
                    continue;
                }
                if (ui.Ofrenda != null && ui.Resueltos < ui.Ofrenda.pares.Length && ui.ConceptoActual < ui.Ofrenda.pares.Length) ui.SimularEleccion(ui.FilaCorrecta);
                yield return new WaitForSecondsRealtime(0.12f);
            }
            yield return Esperar(() => !RetoUI.Activo, 3f);
            Ok(minipausasInesperadas == 0, $"relacionando siempre bien no aparece ninguna minipausa ({minipausasInesperadas})");
            if (RetoUI.Activo || ui.Fallos != fallos0)
                Log($"      (reto: activo={RetoUI.Activo}, resueltas={ui.Resueltos}, fallos nuevos={ui.Fallos - fallos0}, pausado={Juego.Pausado}, timeScale={Time.timeScale})");
        }

        IEnumerator AbrirReto(OfrendaReto o)
        {
            Mover(o.transform.position + new Vector3(-0.3f, 0.05f, 0));
            yield return new WaitForSeconds(0.4f);
            yield return Pulsar(Key.E);
            yield return Esperar(() => RetoUI.Activo, 2f);
            if (!RetoUI.Activo)
                Log($"      (el reto no se abrió: x={JuanControlador.I.transform.position.x:0.0}, bloqueado={JuanControlador.I.Bloqueado}, muerto={JuanControlador.I.Muerto}, completa={o.Completa})");
        }

        void OnDestroy() { Time.maximumDeltaTime = _maxDeltaPrevio; }
        float _maxDeltaPrevio = 0.3333f;

        IEnumerator Start()
        {
            if (_soloHoyo) { _maxDeltaPrevio = Time.maximumDeltaTime; yield return PruebaHoyo(); yield break; }
            // el reloj del juego avanza a lo más 0,1 s por cuadro, igual que las esperas de la prueba
            _maxDeltaPrevio = Time.maximumDeltaTime;
            Time.maximumDeltaTime = 0.1f;
            var j = JuanControlador.I;
            var ofrendas = FindObjectsByType<OfrendaReto>().OrderBy(o => o.transform.position.x).ToArray();
            var lechuzas = FindObjectsByType<LechuzaIA>().OrderBy(l => l.transform.position.x).ToArray();
            var nahuales = FindObjectsByType<NahualIA>(FindObjectsInactive.Include);
            var falso = nahuales.FirstOrDefault(n => n.activoAlInicio);
            var final = nahuales.FirstOrDefault(n => !n.activoAlInicio);
            var sep = FindAnyObjectByType<SeparacionNeblina>();
            var ui = RetoUI.I;
            var d = DatosPartida.Actual;
            Ok(j != null && HachiIA.I != null && Juego.I != null && ui != null, "Juan, Hachi, el director y la interfaz del reto existen");
            Ok(ofrendas.Length == 3 && lechuzas.Length == 4 && falso != null && final != null && sep != null,
               $"el nivel tiene 3 ofrendas con reto ({ofrendas.Length}), 4 Lechuzas ({lechuzas.Length}), el falso Hachi y el Nahual final");
            Ok(Juego.I.numeroNivel == 2 && Juego.I.nombreNivel == "El Monte de los Nahuales", "es el Nivel 2: El Monte de los Nahuales");
            yield return new WaitForSeconds(1.5f);
            Ok(Mathf.Abs(j.transform.position.y) < 0.2f, $"Juan está sobre el suelo (y={j.transform.position.y:0.00})");
            var luz = FindObjectsByType<Light2D>().FirstOrDefault(l => l.lightType == Light2D.LightType.Global);
            Ok(luz != null && luz.intensity < 0.52f, $"el monte es más oscuro que el río (luz global {luz?.intensity:0.00} < 0,52)");
            yield return Captura("01_inicio");

            // ---- 1. La Lechuza: la luz la atrae
            var lec = lechuzas[0];
            float cx = 34.5f;
            j.farol.Combustible = 100f;           // el editor puede tardar en arrancar la prueba: el farol empieza con petróleo
            j.farol.Encender(true);
            Mover(new Vector3(cx, 0.05f, 0));
            yield return Esperar(() => lec.EstadoActual == LechuzaIA.Estado.Alerta, 8f);
            Ok(lec.EstadoActual == LechuzaIA.Estado.Alerta, $"con el farol encendido cerca, la Lechuza chilla (estado {lec.EstadoActual})");
            yield return Pulsar(Key.F);
            yield return Esperar(() => lec.EstadoActual == LechuzaIA.Estado.Vuelo, 2f);
            Ok(!j.farol.Encendido && lec.EstadoActual == LechuzaIA.Estado.Vuelo, "si Juan apaga el farol a tiempo, la Lechuza lo pierde y no se lanza");
            bool alerto = false;
            for (float t = 0; t < 4f; t += Time.deltaTime) { if (lec.EstadoActual != LechuzaIA.Estado.Vuelo) alerto = true; yield return null; }
            Ok(!alerto, "con el farol apagado no lo detecta (4 s bajo su vuelo)");

            var mag = Cerca<Escondite>(36.5f);
            Mover(mag.transform.position + new Vector3(0, 0.05f, 0));
            j.farol.Encender(true);
            yield return new WaitForSeconds(0.3f);
            yield return Pulsar(Key.E);
            alerto = false;
            for (float t = 0; t < 3.5f; t += Time.deltaTime) { if (lec.EstadoActual == LechuzaIA.Estado.Alerta) alerto = true; yield return null; }
            Ok(j.Escondido && !alerto, $"escondido en un maguey, no lo ve aunque el farol esté encendido (escondido: {j.Escondido})");
            yield return Pulsar(Key.Space);
            yield return new WaitForSeconds(0.6f);

            Mover(new Vector3(cx, 0.05f, 0));
            j.farol.Encender(true);
            yield return Esperar(() => lec.EstadoActual == LechuzaIA.Estado.Picada, 10f);
            Ok(lec.EstadoActual == LechuzaIA.Estado.Picada, "tras el chillido, si sigue la luz, la Lechuza se lanza en picada");
            yield return Captura("02_picada");
            yield return Esperar(() => j.Herido, 3f);
            Ok(j.Herido, "la picada hiere a Juan");
            yield return Esperar(() => lec.EstadoActual == LechuzaIA.Estado.Retirada || lec.EstadoActual == LechuzaIA.Estado.Vuelo, 3f);
            Ok(lec.EstadoActual == LechuzaIA.Estado.Retirada || lec.EstadoActual == LechuzaIA.Estado.Vuelo, "después de la picada vuelve a lo alto");
            j.Curar();
            j.farol.Encender(false);

            // ---- 2. La primera ofrenda: relacionar bajo presión, minipausa educativa al fallar
            var o1 = ofrendas[0];
            Ok(!o1.Completa && o1.barrera != null && o1.barrera.activeSelf, "la primera ofrenda está apagada y la neblina espesa cierra el paso");
            float xMuro = o1.barrera.transform.position.x;
            Mover(new Vector3(xMuro - 1.6f, 0.05f, 0));
            yield return Mantener(Key.D, 1.5f, () => false);
            Ok(j.transform.position.x < xMuro - 0.3f, $"la neblina espesa no deja pasar (x={j.transform.position.x:0.0}, muro {xMuro:0.0})");
            yield return AbrirReto(o1);
            Ok(RetoUI.Activo && ui.panel.activeSelf && j.Bloqueado, "E en la ofrenda abre el reto de relacionar y Juan se detiene");
            Ok(o1.pares.Length == 4 && Mathf.Approximately(o1.segundosPorPar, 12f), $"primer reto: {o1.pares.Length} parejas, {o1.segundosPorPar:0} s cada una");
            int c0 = ui.ConceptoActual;
            yield return Pulsar(Key.S);
            Ok(ui.ConceptoActual != c0 && ui.Columna == 0, "S mueve la selección en la columna de conceptos");
            yield return Pulsar(Key.E);
            Ok(ui.Columna == 1, "E toma el concepto y pasa a la columna de respuestas");
            int f0 = ui.Cursor;
            yield return Pulsar(Key.S);
            Ok(ui.Cursor != f0, "S mueve la selección en la columna de respuestas");
            yield return Captura("03_reto");

            float comb = j.farol.Combustible;
            int concepto = ui.ConceptoActual;
            int filaMala = (ui.FilaCorrecta + 1) % o1.pares.Length;
            int parMalo = ui.ParEnFila(filaMala);
            ui.SimularEleccion(filaMala);
            yield return Esperar(() => RetoUI.EnMinipausa, 2f);
            Ok(RetoUI.EnMinipausa && Time.timeScale == 0f && ui.panelMinipausa.activeSelf, "una respuesta incorrecta abre la minipausa y detiene el juego");
            var par = o1.pares[concepto];
            Ok(ui.minipausaTexto.text.Contains(par.explicacion), $"la minipausa explica la respuesta correcta de «{par.concepto}»");
            Ok(ui.minipausaTexto.text.Contains(o1.pares[parMalo].concepto), $"y dice que la respuesta elegida va con «{o1.pares[parMalo].concepto}»");
            Ok(comb - j.farol.Combustible >= o1.castigoCombustible - 0.1f, $"el fallo cuesta petróleo ({comb:0.0} → {j.farol.Combustible:0.0})");
            yield return Captura("04_minipausa");
            yield return new WaitForSecondsRealtime(1.4f);
            EntradaSimulada.Avances++;
            yield return Esperar(() => !RetoUI.EnMinipausa, 3f);
            Ok(!RetoUI.EnMinipausa && Time.timeScale == 1f && ui.ConceptoActual == concepto, "al continuar se reintenta el mismo concepto y el juego sigue");

            yield return Esperar(() => RetoUI.EnMinipausa, o1.segundosPorPar + 3f);
            Ok(RetoUI.EnMinipausa && ui.minipausaTitulo.text.Contains("tiempo"), $"si se consume la veladora también hay minipausa («{ui.minipausaTitulo.text}»)");
            yield return new WaitForSecondsRealtime(1.4f);
            EntradaSimulada.Avances++;
            yield return Esperar(() => !RetoUI.EnMinipausa, 3f);

            // relacionar en otro orden: primero el último concepto (antes esto se marcaba como error)
            int ultimo = o1.pares.Length - 1;
            yield return Pulsar(Key.A);
            for (int g = 0; g < 8 && ui.ConceptoActual != ultimo; g++) yield return Pulsar(Key.S);
            yield return Pulsar(Key.E);
            for (int g = 0; g < 8 && ui.Cursor != ui.FilaCorrecta; g++) yield return Pulsar(Key.S);
            int fallosAntes = ui.Fallos;
            yield return Pulsar(Key.E);
            yield return Esperar(() => ui.Aciertos == 1, 2f);
            Ok(ui.Aciertos == 1 && ui.Fallos == fallosAntes && !RetoUI.EnMinipausa,
               "con A, W/S y E se relaciona correctamente un concepto elegido libremente (el último), sin contar como error");
            yield return CompletarReto(ui);
            Ok(o1.Completa && !RetoUI.Activo, "relacionar todas las parejas enciende la ofrenda");
            Ok(d.ultimoAltar == o1.id && d.retosSuperados.Contains(o1.id), "la ofrenda encendida guarda la partida");
            Ok(d.nivel.retosAciertos == 4 && d.nivel.retosFallos == 2, $"se registran los aciertos y fallos ({d.nivel.retosAciertos} y {d.nivel.retosFallos})");
            yield return new WaitForSeconds(0.6f);
            Mover(new Vector3(xMuro - 1.6f, 0.05f, 0));
            yield return Mantener(Key.D, 2f, () => j.transform.position.x > xMuro + 1f);
            Ok(j.transform.position.x > xMuro + 0.5f, "con la ofrenda encendida, la neblina se disipa y se puede pasar");
            yield return Captura("05_ofrenda_encendida");

            // ---- 3. Caer por la Lechuza y reaparecer en la ofrenda
            j.Curar();
            j.farol.Combustible = 100f;
            j.farol.Encender(true);
            Mover(new Vector3(80.5f, 0.05f, 0));
            yield return Esperar(() => j.Muerto, 25f);
            Ok(j.Muerto, "dos picadas de la Lechuza derriban a Juan");
            yield return Esperar(() => Juego.I.Hud.pista.text.Contains("Lechuza"), 6f);
            Ok(Juego.I.Hud.pista.text.Contains("Lechuza"), "el aviso dice que fue la Lechuza");
            yield return Esperar(() => !j.Muerto && Time.timeScale > 0f && j.transform.position.x < 60f, 10f);
            yield return new WaitForSeconds(1.5f);
            Ok(!j.Muerto && Mathf.Abs(j.transform.position.x - o1.PuntoReaparicion.x) < 1.5f,
               $"reaparece en la ofrenda encendida (x={j.transform.position.x:0.0})");

            // ---- 4. Segunda ofrenda: más parejas y menos tiempo
            var o2 = ofrendas[1];
            Ok(o2.pares.Length == 5 && o2.segundosPorPar < o1.segundosPorPar, $"segundo reto más difícil: {o2.pares.Length} parejas, {o2.segundosPorPar:0} s");
            yield return AbrirReto(o2);
            yield return CompletarReto(ui);
            Ok(o2.Completa, "la segunda ofrenda se enciende");

            // ---- 5. La neblina: Hachi se pierde y aparecen dos perros
            j.farol.Encender(true);
            Mover(new Vector3(102.5f, 0.05f, 0));
            yield return Mantener(Key.D, 4f, () => HachiIA.I.Separado);
            Ok(HachiIA.I.Separado && Vector2.Distance(HachiIA.I.transform.position, sep.puntoHachi.position) < 0.8f, "en la neblina Hachi se adelanta y se pierde");
            Ok(falso.EstadoActual == NahualIA.Estado.Acecho && falso.formaPerro.activeSelf && !falso.formaBrujo.activeSelf,
               "abajo espera un perro negro idéntico (el Nahual en acecho)");
            Ok(falso.GetComponentInChildren<Light2D>() == null && HachiIA.I.GetComponentInChildren<Light2D>() != null,
               "el falso no tiene el brillo de espíritu del verdadero Hachi");
            Mover(new Vector3(110.5f, 2.05f, 0));
            yield return new WaitForSeconds(1.2f);
            yield return Captura("06_dos_perros");

            // el engaño: acercarse al perro sin paliacate
            Mover(new Vector3(115.5f, 0.05f, 0));
            yield return Mantener(Key.D, 3f, () => falso.Revelado);
            Ok(falso.Revelado && falso.formaBrujo.activeSelf, "acercarse al falso Hachi revela al Nahual");
            yield return Esperar(() => falso.EstadoActual == NahualIA.Estado.Persecucion, 3f);
            Ok(falso.EstadoActual == NahualIA.Estado.Persecucion, "y empieza a perseguir a Juan");
            yield return Captura("07_nahual");
            var altar2 = Cerca<Altar>(134.5f);
            Mover(altar2.transform.position + new Vector3(-1.5f, 0.05f, 0));
            yield return Esperar(() => falso.EstadoActual == NahualIA.Estado.Huida || falso.EstadoActual == NahualIA.Estado.Inactivo, 5f);
            Ok(falso.EstadoActual == NahualIA.Estado.Huida || falso.EstadoActual == NahualIA.Estado.Inactivo, "en la luz del altar, el Nahual huye");
            yield return Esperar(() => !HachiIA.I.Separado, 2f);
            Ok(!HachiIA.I.Separado && !sep.EligioCorrecto, "cuando el Nahual huye, Hachi vuelve con Juan");

            // la elección correcta (se repite la escena): subir al perro con el paliacate
            yield return Esperar(() => falso.EstadoActual == NahualIA.Estado.Inactivo, 4f);
            Privado(falso, "_huyoDefinitivo", false);
            falso.Reiniciar();
            Privado(sep, "<Resuelta>k__BackingField", false);
            HachiIA.I.Separar(sep.puntoHachi.position);
            yield return new WaitForSeconds(0.5f);
            Mover(new Vector3(117.5f, 3.05f, 0));
            yield return Mantener(Key.D, 3f, () => !HachiIA.I.Separado);
            Ok(!HachiIA.I.Separado && sep.EligioCorrecto, "llegar al perro con el paliacate reúne a Hachi con Juan");
            yield return Esperar(() => falso.EstadoActual == NahualIA.Estado.Huida || falso.EstadoActual == NahualIA.Estado.Inactivo, 4f);
            Ok(falso.EstadoActual == NahualIA.Estado.Huida || falso.EstadoActual == NahualIA.Estado.Inactivo, "y el impostor se revela y huye sin perseguir");
            var pal = FindObjectsByType<Recogible>().FirstOrDefault(r => r.idRecuerdo == "paliacate");
            Ok(pal != null && Vector2.Distance(pal.transform.position, sep.puntoHachi.position) < 2f, "el recuerdo del paliacate está junto al verdadero Hachi");
            if (pal != null)
            {
                Mover(pal.transform.position + new Vector3(-0.2f, -0.15f, 0));
                yield return new WaitForSeconds(0.4f);
                yield return Pulsar(Key.E);
                yield return Esperar(() => Juego.Pausado, 3f);
                Ok(Juego.Pausado, "E abre el recuerdo del paliacate");
                yield return new WaitForSecondsRealtime(1f);
                EntradaSimulada.Avances++;
                yield return Esperar(() => !Juego.Pausado, 5f);
            }

            // ---- 6. Tercera ofrenda: las leyendas
            var o3 = ofrendas[2];
            Ok(o3.pares.Length == 5 && o3.segundosPorPar < o2.segundosPorPar && o3.pares.Any(p => p.concepto.Contains("Nahual")),
               $"tercer reto: peligros y cómo enfrentarlos ({o3.pares.Length} parejas, {o3.segundosPorPar:0} s)");
            yield return AbrirReto(o3);
            yield return CompletarReto(ui);
            Ok(o3.Completa, "la tercera ofrenda se enciende");

            // ---- 7. Persecución final y meta
            j.Curar();
            j.farol.Encender(false);
            Mover(new Vector3(182.5f, 0.05f, 0));
            yield return Mantener(Key.D, 3f, () => final.Persigue);
            float dxFinal = j.transform.position.x - final.transform.position.x;
            Ok(final.Persigue && dxFinal > 3f && dxFinal < 7.4f, $"en la bajada, el Nahual vuelve y persigue a Juan desde atrás, dentro de la cámara ({dxFinal:0.0} u)");
            yield return new WaitForSeconds(0.3f);
            Ok(final.formaBrujo.activeSelf && final.formaBrujo.GetComponentInChildren<Light2D>() != null, "el Nahual revelado se ve (forma de brujo con resplandor rojo)");
            Ok(final.EstadoActual == NahualIA.Estado.Persecucion, $"Hachi no lo detiene en cuanto aparece: la persecución sigue (estado {final.EstadoActual})");
            // Juan se queda quieto: el Nahual lo alcanza y Hachi le ladra justo antes
            yield return Esperar(() => final.EstadoActual == NahualIA.Estado.Aturdido || j.Herido, 6f);
            float dAturdido = Mathf.Abs(j.transform.position.x - final.transform.position.x);
            Ok(final.EstadoActual == NahualIA.Estado.Aturdido && !j.Herido && dAturdido < 3f,
               $"cuando está por alcanzar a Juan, el ladrido de Hachi lo aturde (a {dAturdido:0.0} u)");
            yield return Captura("08_persecucion");
            Mover(new Vector3(201f, 0.05f, 0));
            yield return Mantener(Key.D, 3f, () => Juego.I.Hud.panelFin.activeSelf);
            yield return Esperar(() => Juego.I.Hud.panelFin.activeSelf, 8f);
            Ok(Juego.I.Hud.panelFin.activeSelf, "las luces del pueblo completan el nivel");
            string resumen = Juego.I.Hud.finResumen.text;
            Log("resumen: " + resumen.Replace("\n", " | "));
            Ok(resumen.Contains("Ofrendas encendidas: 3/3"), "el resumen cuenta las ofrendas encendidas");
            Ok(resumen.Contains($"{d.nivel.retosAciertos} aciertos") && resumen.Contains($"{d.nivel.retosFallos} fallos"), "y los aciertos y fallos de las parejas");
            Ok(resumen.Contains("Recuerdos de este nivel: 1/2"), "y los recuerdos de este nivel (1/2: el paliacate)");
            Ok(Juego.I.Hud.botonFinSiguiente != null && Juego.I.Hud.botonFinSiguiente.gameObject.activeSelf && Juego.I.siguienteEscena == Escenas.Nivel3, "se ofrece «Continuar» al Nivel 3");
            Ok(LechuzaIA.Todas.Count == 0 && NahualIA.Todas.Count == 0, "al terminar se retiran las Lechuzas y el Nahual");
            yield return Captura("09_fin");
            Terminada = true;
            Log("errores de consola: ver consola del Editor");
        }
    }
}
#endif
