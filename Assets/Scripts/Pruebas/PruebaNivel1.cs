#if UNITY_EDITOR
// Prueba automática del Nivel 1 en Play Mode (solo Editor; no entra en las builds). Recorre las mecánicas principales,
// registra resultados y guarda capturas. Uso: entrar a Play Mode en el Nivel 1 y ejecutar
// SendaDeAnimas.Pruebas.PruebaNivel1.Iniciar("<carpeta de salida>").
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace SendaDeAnimas.Pruebas
{
    public class PruebaNivel1 : MonoBehaviour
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
            new GameObject("PruebaNivel1").AddComponent<PruebaNivel1>();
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

        static Keyboard Teclado() => TecladoPrueba.Obtener();

        IEnumerator Pulsar(Key k)
        {
            var kb = Teclado();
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

        static T Cerca<T>(float x) where T : Component =>
            FindObjectsByType<T>().OrderBy(c => Mathf.Abs(c.transform.position.x - x)).FirstOrDefault();

        IEnumerator Start()
        {
            var j = JuanControlador.I;
            Ok(j != null && HachiIA.I != null && Juego.I != null, "Juan, Hachi y el director existen");
            yield return new WaitForSeconds(1.5f);
            Ok(Mathf.Abs(j.transform.position.y) < 0.2f, $"Juan está sobre el suelo (y={j.transform.position.y:0.00})");
            yield return Captura("01_inicio");

            // ---- 1. Movimiento real por teclado
            var kb = Teclado();
            float x0 = j.transform.position.x;
            InputSystem.QueueStateEvent(kb, new KeyboardState(Key.D)); InputSystem.Update();
            for (float t = 0; t < 1f; t += Time.deltaTime) { InputSystem.QueueStateEvent(kb, new KeyboardState(Key.D)); InputSystem.Update(); yield return null; }
            InputSystem.QueueStateEvent(kb, new KeyboardState()); InputSystem.Update();
            Ok(j.transform.position.x - x0 > 1.5f, $"D mueve a Juan ({x0:0.0} → {j.transform.position.x:0.0})");

            // ---- 1a. Estamina: correr la gasta, la barra aparece y se recupera poco a poco tras un respiro
            // (Juan corre hacia la Llorona del primer vado: se desactivan para que no lo alcancen a media prueba)
            var lloronas = LloronaIA.Todas.ToList();
            foreach (var l in lloronas) l.enabled = false;               // que no interfieran
            for (float t = 0; t < 1.5f; t += Time.deltaTime) { InputSystem.QueueStateEvent(kb, new KeyboardState(Key.D, Key.LeftShift)); InputSystem.Update(); yield return null; }
            InputSystem.QueueStateEvent(kb, new KeyboardState()); InputSystem.Update();
            float e0 = j.Estamina01;
            yield return new WaitForSeconds(0.3f);
            float e1 = j.Estamina01;
            Ok(e0 < 0.75f && Juego.I.Hud.barraEstamina != null && Juego.I.Hud.barraEstamina.alpha > 0.5f && Mathf.Abs(Juego.I.Hud.estaminaRelleno.fillAmount - e1) < 0.02f,
               $"correr gasta estamina y la barra la muestra ({e0:0.00}, barra {Juego.I.Hud.estaminaRelleno?.fillAmount:0.00})");
            yield return Captura("01a_estamina");
            yield return new WaitForSeconds(1.5f);
            float e2 = j.Estamina01;
            Ok(Mathf.Abs(e1 - e0) < 0.01f && e2 > e1 + 0.1f && e2 < 1f, $"tras un respiro, la estamina se recupera poco a poco ({e0:0.00} → {e1:0.00} → {e2:0.00})");

            // ---- 1b. Hachi busca suelo firme: no se mete al agua detrás de Juan y lo sigue a las plataformas
            var h = HachiIA.I;
            Mover(new Vector3(36.6f, 0f, 0));                             // orilla derecha del primer vado, de espaldas al agua
            h.transform.position = new Vector3(38.2f, 0.2f, 0);
            yield return new WaitForSeconds(3f);
            Ok(j.Direccion == 1 && h.transform.position.x > 36.2f && h.transform.position.y > -0.3f,
               $"en la orilla, Hachi no se mete al agua detrás de Juan (Hachi x={h.transform.position.x:0.0} y={h.transform.position.y:0.0})");
            Mover(new Vector3(47.5f, 1.1f, 0));                           // tablón de madera (fila 1)
            h.transform.position = new Vector3(45.5f, 0.2f, 0);
            yield return new WaitForSeconds(2.5f);
            Ok(h.transform.position.y > 0.7f && Mathf.Abs(h.transform.position.x - 47f) < 1.4f,
               $"Hachi salta a la plataforma con Juan (Hachi x={h.transform.position.x:0.0} y={h.transform.position.y:0.0})");
            yield return Captura("01b_hachi_plataforma");
            var hachiArriba = h.transform.position;
            j.transform.position = new Vector3(45.5f, 0.1f, 0);         // Juan baja; Hachi debe bajar sin teletransportarse
            yield return new WaitForSeconds(2.5f);
            Ok(h.transform.position.y < 0.4f, $"Hachi baja de la plataforma tras Juan ({hachiArriba.y:0.0} → {h.transform.position.y:0.0})");
            foreach (var l in lloronas) l.enabled = true;

            // ---- 2. Ruido en el agua atrae a La Llorona
            var llo = LloronaIA.Todas.First(l => l.limiteDer < 50);
            Mover(new Vector3(26.5f, -0.9f, 0));
            j.farol.Encender(false);
            llo.transform.position = new Vector3(34f, -1f, 0);
            yield return new WaitForSeconds(0.3f);
            j.EmitirRuido(8f);
            Ok(llo.EstadoActual == LloronaIA.Estado.Alerta, $"el chapoteo (radio 8) la pone en Alerta ({llo.EstadoActual})");
            yield return new WaitForSeconds(1.2f);
            yield return Captura("02_llorona_alerta");
            float limite = Time.time + 8f;
            while (!j.Herido && Time.time < limite) yield return null;
            Ok(j.Herido, $"al alcanzarlo, Juan queda herido (estado Llorona: {llo.EstadoActual})");
            yield return new WaitForSeconds(0.6f);
            yield return Captura("03_herido");
            Ok(Juego.I.volumenHerido.weight > 0.3f, $"postproceso de herido activo (peso {Juego.I.volumenHerido.weight:0.00})");

            // ---- 3. Esconderse y contener la respiración
            Mover(new Vector3(37.5f, 0f, 0));
            yield return new WaitForSeconds(2f);
            var esc = Cerca<Escondite>(37.5f);
            esc.Interactuar(j);
            yield return new WaitForSeconds(0.5f);
            Ok(j.Escondido, $"Juan se esconde en «{esc.name}»");
            llo.transform.position = new Vector3(35f, 0f, 0);
            yield return new WaitForSeconds(0.4f);
            Ok(j.NecesitaContener, "con La Llorona cerca, el carrizal pide contener la respiración");
            Ok(!j.Herido || !j.Muerto, "escondido, La Llorona no lo atrapa");
            yield return Captura("04_escondido_respiracion");
            // sin contener la respiración, la oye y viene a buscar, pero termina de buscar y se va (no se queda encima)
            limite = Time.time + 16f;
            while (Time.time < limite && !(llo.EstadoActual == LloronaIA.Estado.Patrulla && Mathf.Abs(llo.Posicion.x - j.transform.position.x) > 2.5f))
                yield return null;
            Ok(j.Escondido && llo.EstadoActual == LloronaIA.Estado.Patrulla && Mathf.Abs(llo.Posicion.x - j.transform.position.x) > 2.5f,
               $"la Llorona deja de buscar en el escondite y se aleja ({llo.EstadoActual}, a {Mathf.Abs(llo.Posicion.x - j.transform.position.x):0.0} u)");
            j.SalirEscondite();
            yield return new WaitForSeconds(2.2f);

            // ---- 4. Segundo golpe: muerte por La Llorona y reaparición en el altar
            j.RecibirGolpe(CausaMuerte.Llorona, llo.transform.position);
            Ok(j.Muerto, "el segundo golpe mata a Juan (Juan estaba herido)");
            yield return new WaitForSeconds(1.1f);
            yield return Captura("05_muerte_llorona");
            limite = Time.time + 12f;
            while (j.Muerto && Time.time < limite) yield return null;
            yield return new WaitForSeconds(1.2f);
            Ok(!j.Muerto && !j.Herido, "reaparece sano");
            Ok(Mathf.Abs(j.transform.position.x - 8.3f) < 1.5f, $"en el altar inicial (x={j.transform.position.x:0.0})");
            yield return Captura("06_reaparicion");

            // ---- 5. Sombras: agarre y ladrido de Hachi
            var sombra = Cerca<SombraIA>(55.5f);
            Mover(new Vector3(52.5f, 0f, 0));
            limite = Time.time + 8f;
            while (!j.Atrapado && Time.time < limite) yield return null;
            Ok(j.Atrapado || sombra.EstadoActual == SombraIA.Estado.Revelada || sombra.EstadoActual == SombraIA.Estado.Disipada,
               $"la Sombra se acerca y lo sujeta, o Hachi la disipa antes (Sombra: {sombra.EstadoActual})");
            yield return new WaitForSeconds(0.6f);
            yield return Captura("07_sombras");
            limite = Time.time + 6f;
            while (sombra.EstadoActual != SombraIA.Estado.Disipada && Time.time < limite) yield return null;
            Ok(sombra.EstadoActual == SombraIA.Estado.Disipada, $"el ladrido de Hachi disipa a la Sombra (recarga {HachiIA.I.RecargaRestante01:0.00})");
            yield return new WaitForSeconds(2f);
            var hud = Juego.I.Hud;
            float esperado = 1f - HachiIA.I.RecargaRestante01;
            Ok(hud.paliacateRelleno != null && !HachiIA.I.LadridoListo && esperado < 0.9f && Mathf.Abs(hud.paliacateRelleno.fillAmount - esperado) < 0.05f,
               $"el paliacate se llena al ritmo de la recarga del ladrido ({hud.paliacateRelleno?.fillAmount:0.00} de 1, recarga {esperado:0.00})");
            Ok(!j.Muerto, "Juan sigue vivo después de las Sombras");

            // ---- 6. Tentación
            var bot = FindObjectsByType<Recogible>().Where(r => r.tipo == Recogible.Tipo.Botella).OrderBy(r => r.transform.position.x).First();
            Mover(bot.transform.position + new Vector3(0, 0.05f, 0));
            int vol0 = DatosPartida.Actual.voluntad;
            yield return new WaitForSeconds(0.3f);
            bot.Interactuar(j);
            yield return new WaitForSeconds(2f);
            Ok(j.Ebrio && DatosPartida.Actual.voluntad == vol0 - 15, $"beber: ebrio y Voluntad {vol0} → {DatosPartida.Actual.voluntad}");
            yield return Captura("08_ebrio");

            // ---- 7. Altar: guardar
            var altar2 = FindObjectsByType<Altar>().First(a => a.id == "altar_2");
            Mover(altar2.transform.position + new Vector3(-0.6f, 0, 0));
            yield return new WaitForSeconds(0.4f);
            altar2.Interactuar(j);
            Ok(DatosPartida.Actual.ultimoAltar == "altar_2" && DatosPartida.HayGuardado, "rezar en el altar 2 guarda la partida");

            // ---- 8. Recuerdo
            var rec = FindObjectsByType<Recogible>().First(r => r.tipo == Recogible.Tipo.Recuerdo);
            Mover(rec.transform.position + new Vector3(-0.4f, -0.2f, 0));
            yield return new WaitForSeconds(0.4f);
            int vRec = DatosPartida.Actual.voluntad;
            rec.Interactuar(j);
            yield return new WaitForSecondsRealtime(3.5f);
            Ok(Time.timeScale == 0f && Juego.I.Hud.panelRecuerdo.gameObject.activeSelf, "el recuerdo pausa el juego y muestra la escena en sepia");
            yield return Captura("09_recuerdo");
            yield return Pulsar(Key.E);
            yield return new WaitForSecondsRealtime(1.5f);
            Ok(Time.timeScale == 1f && !Juego.I.Hud.panelRecuerdo.gameObject.activeSelf, "E cierra el recuerdo y el juego continúa");
            Ok(DatosPartida.Actual.voluntad == vRec + 10 && DatosPartida.Actual.recuerdosObtenidos.Contains(rec.idRecuerdo), $"Voluntad +10 ({vRec} → {DatosPartida.Actual.voluntad})");

            // ---- 9. Pausa
            yield return Pulsar(Key.Escape);
            yield return new WaitForSecondsRealtime(0.5f);
            Ok(Juego.Pausado && Juego.I.Hud.panelPausa.activeSelf, "Esc abre la pausa");
            yield return Captura("10_pausa");
            Juego.I.Pausar(false);
            yield return new WaitForSecondsRealtime(0.5f);

            // ---- 10. Persecución final
            var x = LloronaIA.Todas.First(l => !l.activaAlInicio);
            Mover(new Vector3(134.5f, 0, 0));
            yield return new WaitForSeconds(0.6f);
            Mover(new Vector3(137.2f, 0, 0));
            yield return new WaitForSeconds(1.2f);
            Ok(x.EstadoActual == LloronaIA.Estado.Persecucion, $"cruzar la zona dispara la persecución ({x.EstadoActual})");
            yield return Captura("11_persecucion");
            var zona = FindObjectsByType<ZonaSegura>().OrderBy(z => z.transform.position.x).Last();
            float bordeZona = zona.transform.position.x + zona.radio;
            limite = Time.time + 5f;
            while (x.Posicion.x < bordeZona + 0.5f && Time.time < limite) yield return null;
            Ok(x.Posicion.x > bordeZona, $"la Llorona cruza el último altar tras Juan (x={x.Posicion.x:0.0}, borde de la zona segura {bordeZona:0.0})");

            // ---- 11. Meta
            Mover(new Vector3(152.6f, 0, 0));
            yield return new WaitForSecondsRealtime(5f);
            Ok(Juego.I.Hud.panelFin.activeSelf, "la puerta del molino completa el nivel");
            yield return Captura("12_fin");

            // ---- 12. Resumen dinámico y silencio al final
            var resumen = Juego.I.Hud.finResumen.text;
            var dp = DatosPartida.Actual;
            var est = dp.nivel;
            Log("resumen: " + resumen.Replace("\n", " | "));
            Ok(resumen.Contains("Recuerdos de este nivel: 1/2"), "el resumen cuenta solo los recuerdos de este nivel (1/2)");
            Ok(resumen.Contains("bebiste 1 de "), "el resumen cuenta las botellas bebidas");
            Ok(est.voluntadInicial + est.voluntadRecuerdos + est.voluntadTragos == dp.voluntad
               && resumen.Contains("+10 por recuerdos") && resumen.Contains("-15 por tragos") && resumen.Contains($"= <color=#FFC24A>{dp.voluntad}</color>"),
               $"la Voluntad se desglosa y cuadra ({est.voluntadInicial} {est.voluntadRecuerdos:+0;-0} {est.voluntadTragos:+0;-0} = {dp.voluntad})");
            AudioJuego.B.mixer.GetFloat("VolVoces", out float voces);
            AudioJuego.B.mixer.GetFloat("VolAmbiente", out float ambiente);
            Ok(voces <= -79f && ambiente <= -79f && LloronaIA.Todas.Count == 0,
               $"al terminar solo queda la música (voces {voces:0} dB, ambiente {ambiente:0} dB, lloronas activas {LloronaIA.Todas.Count})");
            Log("errores de consola: ver consola del Editor");
            Terminada = true;
        }
    }
}
#endif
