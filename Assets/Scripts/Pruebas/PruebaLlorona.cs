#if UNITY_EDITOR
// Prueba de los ajustes del Nivel 1 (solo Editor): visión de La Llorona, muerte en tierra o en agua,
// escondite bajo el agua y el copal del inicio.
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace SendaDeAnimas.Pruebas
{
    public class PruebaLlorona : MonoBehaviour
    {
        public static readonly List<string> Registro = new List<string>();
        public static bool Terminada;

        public static string Iniciar()
        {
            Registro.Clear(); Terminada = false;
            new GameObject("PruebaLlorona").AddComponent<PruebaLlorona>();
            return "prueba de La Llorona iniciada";
        }

        public static string Resultado() => (Terminada ? "TERMINADA\n" : "EN CURSO\n") + string.Join("\n", Registro);
        static void Ok(bool c, string q) => Registro.Add((c ? "OK    " : "FALLA ") + q);

        static Keyboard Teclado() => TecladoPrueba.Obtener();

        static void Poner(Transform t, float x, float y)
        {
            t.position = new Vector3(x, y, 0);
            var rb = t.GetComponent<Rigidbody2D>();
            if (rb != null) rb.linearVelocity = Vector2.zero;
        }

        IEnumerator Start()
        {
            const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Instance;
            var j = JuanControlador.I;
            var llo = LloronaIA.Todas.Where(l => l.activaAlInicio).OrderBy(l => l.transform.position.x).First();
            Ok(Mathf.Abs(llo.limiteIzq - 13.5f) < 0.1f && Mathf.Abs(llo.limiteDer - 45.5f) < 0.1f, $"la primera Llorona patrulla de {llo.limiteIzq} a {llo.limiteDer} (incluye rocas y muelle)");
            var copal = FindObjectsByType<Recogible>().Where(r => r.tipo == Recogible.Tipo.Copal).OrderBy(r => r.transform.position.x).First();
            Ok(copal.transform.position.x < 12f, $"hay copal junto al altar inicial (x={copal.transform.position.x:0.0})");
            Ok(FindObjectsByType<Escondite>().Any(e => e.sumergido), "hay un carrizal bajo el agua en el primer vado");

            // ---- visión: se congela la IA y se prueba la percepción en posiciones controladas
            llo.enabled = false;
            var percibe = typeof(LloronaIA).GetMethod("PercibeJuan", F);
            var sentido = typeof(LloronaIA).GetField("_sentido", F);
            bool P() => (bool)percibe.Invoke(llo, new object[] { j });
            j.farol.Encender(false);
            yield return new WaitForSeconds(1.5f);

            Poner(llo.transform, 45.5f, 0f); sentido.SetValue(llo, 1);
            Poner(j.transform, 47.3f, 1.02f);                    // Juan sobre el muelle de madera
            yield return new WaitForFixedUpdate(); yield return null;
            Ok(!P(), $"no lo ve si Juan está en una plataforma más alta (Juan y={j.transform.position.y:0.00})");

            Poner(j.transform, 33.5f, -0.95f); Poner(llo.transform, 31f, -1f); sentido.SetValue(llo, 1);
            yield return new WaitForFixedUpdate(); yield return null;
            Ok(P(), "lo ve de frente, a su altura y sin farol");

            sentido.SetValue(llo, -1);
            Ok(!P(), "no lo ve si Juan está a su espalda con el farol apagado");

            j.farol.Encender(true);
            yield return null;
            Ok(P(), "percibe la luz del farol aunque Juan esté a su espalda");

            Poner(j.transform, 41.5f, 1.02f); Poner(llo.transform, 38.5f, 0f); sentido.SetValue(llo, 1); j.farol.Encender(false);
            yield return new WaitForFixedUpdate(); yield return null;
            Ok(!P(), "no lo ve si Juan está sobre una roca más alta");
            llo.enabled = true;

            // ---- muerte en tierra firme
            Poner(j.transform, 16f, 0.02f);
            yield return new WaitForSeconds(1f);
            j.Morir(CausaMuerte.Llorona);
            yield return new WaitForSeconds(0.35f);
            var anim = j.GetComponent<Animator>();
            Ok(anim.GetCurrentAnimatorStateInfo(0).IsName("caught_land"), "en tierra se usa la animación de desvanecerse (caught_land)");
            float lim = Time.time + 14f;
            while (j.Muerto && Time.time < lim) yield return null;
            yield return new WaitForSeconds(1.5f);

            // ---- muerte en el agua
            Poner(j.transform, 26.5f, -0.95f);
            yield return new WaitForSeconds(1f);
            j.Morir(CausaMuerte.Llorona);
            yield return new WaitForSeconds(0.35f);
            Ok(anim.GetCurrentAnimatorStateInfo(0).IsName("caught"), "en el agua se usa la animación de hundirse (caught)");
            lim = Time.time + 14f;
            while (j.Muerto && Time.time < lim) yield return null;
            yield return new WaitForSeconds(1.5f);

            // ---- escondite bajo el agua
            var sumergido = FindObjectsByType<Escondite>().First(e => e.sumergido);
            Poner(j.transform, sumergido.transform.position.x, -0.95f);
            yield return new WaitForSeconds(0.6f);
            var kb = Teclado();
            sumergido.Interactuar(j);
            for (float t = 0; t < 2f; t += Time.deltaTime) { InputSystem.QueueStateEvent(kb, new KeyboardState(Key.E)); yield return null; }
            Ok(j.Escondido && j.Respiracion01 < 1f, $"manteniendo E sigue sumergido (aire {j.Respiracion01:0.00})");
            InputSystem.QueueStateEvent(kb, new KeyboardState());
            yield return new WaitForSeconds(0.6f);
            Ok(!j.Escondido && Time.time - j.UltimoJadeo < 1.5f, "al soltar E sale del agua jadeando");
            Terminada = true;
        }
    }
}
#endif
