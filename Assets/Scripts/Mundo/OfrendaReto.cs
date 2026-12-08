using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace SendaDeAnimas
{
    /// <summary>
    /// Ofrenda apagada del Nivel 2. Para encenderla, Juan relaciona cada concepto con su respuesta antes de que se consuma
    /// la veladora (RetoUI). Un error o el tiempo agotado abren una minipausa con la explicación correcta.
    /// Encendida, funciona como un altar normal (guarda, cura, zona segura) y disipa la neblina espesa que cierra el paso.
    /// </summary>
    public class OfrendaReto : Altar
    {
        [Serializable]
        public class Par
        {
            public string concepto;
            public string respuesta;
            [TextArea] public string explicacion;
        }

        [Header("Reto de relacionar")]
        public string titulo = "Ofrenda apagada";
        [TextArea] public string instrucciones = "Relaciona cada elemento de la ofrenda con su significado.";
        public Par[] pares = new Par[0];
        [Tooltip("Segundos de veladora para cada pareja (presión moderada).")]
        public float segundosPorPar = 12f;
        [Tooltip("Petróleo del farol que se pierde con cada fallo.")]
        public float castigoCombustible = 8f;

        [Header("Escena")]
        [Tooltip("Neblina espesa que cierra el camino hasta encender la ofrenda.")]
        public GameObject barrera;
        public SpriteRenderer arte;
        public Light2D luz;
        public GameObject chispas;
        public ZonaSegura zona;

        public bool Completa { get; private set; }
        public string accionPendiente = "Encender la ofrenda";
        protected virtual string MensajeCompleta => "La ofrenda está completa: su luz disipa la neblina. Partida guardada.";

        float _intensidadLuz = 1f;

        void Start()
        {
            if (luz != null) _intensidadLuz = luz.intensity;
            if (DatosPartida.Actual.retosSuperados.Contains(id)) Encender(false);
            else Apagar();
        }

        void Apagar()
        {
            Completa = false;
            accion = accionPendiente;
            if (arte) arte.color = new Color(0.45f, 0.45f, 0.55f);
            if (luz) luz.enabled = false;
            if (chispas) chispas.SetActive(false);
            if (zona) zona.enabled = false;
            if (barrera) barrera.SetActive(true);
        }

        void Encender(bool animado)
        {
            Completa = true;
            accion = "Rezar y descansar";
            if (arte) arte.color = Color.white;
            if (chispas) chispas.SetActive(true);
            if (zona) zona.enabled = true;
            if (luz) { luz.enabled = true; luz.intensity = _intensidadLuz; }
            if (barrera == null) return;
            if (animado) StartCoroutine(DisiparBarrera());
            else barrera.SetActive(false);
        }

        IEnumerator DisiparBarrera()
        {
            // el muro deja de cerrar el paso enseguida y la neblina se desvanece poco a poco
            foreach (var c in barrera.GetComponentsInChildren<Collider2D>()) c.enabled = false;
            var srs = barrera.GetComponentsInChildren<SpriteRenderer>();
            var ps = barrera.GetComponentsInChildren<ParticleSystem>();
            foreach (var p in ps) p.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            var alfas = Array.ConvertAll(srs, r => r.color.a);
            for (float t = 0; t < 2.5f; t += Time.deltaTime)
            {
                for (int i = 0; i < srs.Length; i++) { var c = srs[i].color; c.a = alfas[i] * (1 - t / 2.5f); srs[i].color = c; }
                yield return null;
            }
            barrera.SetActive(false);
        }

        public override void Interactuar(JuanControlador juan)
        {
            if (Completa) { base.Interactuar(juan); return; }
            if (zona) zona.enabled = true;            // mientras se arma la ofrenda, las ánimas protegen a Juan
            if (luz) { luz.enabled = true; luz.intensity = _intensidadLuz * 0.35f; }
            if (!AbrirReto(juan)) { Debug.LogWarning("El HUD no tiene la interfaz del reto: la ofrenda se enciende sin reto."); Completar(juan); }
        }

        /// <summary>Abre la interfaz del reto. Devuelve falso si el HUD no la tiene.</summary>
        protected virtual bool AbrirReto(JuanControlador juan)
        {
            var ui = Juego.I != null && Juego.I.Hud != null ? Juego.I.Hud.GetComponent<RetoUI>() : null;
            if (ui == null) return false;
            ui.Iniciar(this, juan);
            return true;
        }

        public override bool Disponible(JuanControlador juan) => base.Disponible(juan) && !RetoUI.Activo && !SecuenciaUI.Activo;

        /// <summary>RetoUI avisa que se relacionaron todas las parejas.</summary>
        public void Completar(JuanControlador juan)
        {
            var d = DatosPartida.Actual;
            if (!d.retosSuperados.Contains(id)) { d.retosSuperados.Add(id); d.nivel.retosCompletados++; }
            Encender(true);
            AudioJuego.I.Sfx(AudioJuego.B.farolEncender, transform.position, 0.9f);
            base.Interactuar(juan);                      // rezar: guarda la partida y cura
            Juego.I?.Hud?.Mensaje(MensajeCompleta);
        }
    }
}
