using System;
using System.Collections.Generic;
using UnityEngine;

namespace SendaDeAnimas
{
    /// <summary>Variables globales del GDD (sección 4.6), guardadas en PlayerPrefs al rezar en un altar.</summary>
    [Serializable]
    public class DatosPartida
    {
        public string escena = Escenas.Prologo;
        public string ultimoAltar = "";
        public int voluntad = 50;
        public List<string> recuerdosObtenidos = new List<string>();
        public int tragosAceptados;
        public int copal;
        public float combustible = 120f;
        public bool nivel1Completado;
        [Tooltip("Se terminó el último nivel disponible: «Continuar» vuelve a empezar desde el Nivel 1.")]
        public bool contenidoTerminado;
        [Tooltip("Ofrendas (retos de relacionar) ya completadas; se conservan al reaparecer y al continuar la partida.")]
        public List<string> retosSuperados = new List<string>();
        [Tooltip("Juan ya rechazó la última copa del Charro Negro (la oferta no se repite al reaparecer).")]
        public bool charroRechazado;
        [Tooltip("Lo que pasó en el nivel en curso, para el resumen final. Se guarda con la partida.")]
        public EstadisticasNivel nivel = new EstadisticasNivel();

        const string Clave = "SendaDeAnimas.Partida";
        const string ClaveGaleria = "SendaDeAnimas.Galeria";

        public static DatosPartida Actual { get; private set; } = new DatosPartida();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void AlIniciarJuego() { Actual = new DatosPartida(); }

        public static bool HayGuardado => PlayerPrefs.HasKey(Clave);

        public static void Nueva() { Actual = new DatosPartida(); }

        public static bool Cargar()
        {
            if (!HayGuardado) { Nueva(); return false; }
            Actual = JsonUtility.FromJson<DatosPartida>(PlayerPrefs.GetString(Clave)) ?? new DatosPartida();
            return true;
        }

        /// <summary>En el nivel de prueba (greybox) no se toca la partida guardada del jugador.</summary>
        public static bool SinGuardar;

        public static void Guardar()
        {
            if (SinGuardar) return;
            PlayerPrefs.SetString(Clave, JsonUtility.ToJson(Actual));
            foreach (var r in Actual.recuerdosObtenidos) DesbloquearEnGaleria(r);
            PlayerPrefs.Save();
        }

        public static void Borrar() { PlayerPrefs.DeleteKey(Clave); PlayerPrefs.Save(); }

        // La galería de recuerdos se conserva entre partidas.
        public static bool EnGaleria(string id) => PlayerPrefs.GetString(ClaveGaleria, "").Split('|').Contains(id);

        public static void DesbloquearEnGaleria(string id)
        {
            var actual = PlayerPrefs.GetString(ClaveGaleria, "");
            if (actual.Split('|').Contains(id)) return;
            PlayerPrefs.SetString(ClaveGaleria, string.IsNullOrEmpty(actual) ? id : actual + "|" + id);
        }

        /// <summary>Suma a la Voluntad (tope 0-100) y devuelve el cambio que de verdad se aplicó.</summary>
        public int SumarVoluntad(int v)
        {
            int antes = voluntad;
            voluntad = Mathf.Clamp(voluntad + v, 0, 100);
            return voluntad - antes;
        }

        /// <summary>Empieza a contar un nivel nuevo (si la partida no venía ya de esa escena).</summary>
        public void IniciarNivel(string escenaNivel)
        {
            if (nivel != null && nivel.escena == escenaNivel) return;
            nivel = new EstadisticasNivel { escena = escenaNivel, voluntadInicial = voluntad };
        }
    }

    /// <summary>Registro del nivel en curso: objetos tomados y cada cambio real de la Voluntad.</summary>
    [Serializable]
    public class EstadisticasNivel
    {
        public string escena = "";
        public int voluntadInicial;
        public int voluntadRecuerdos, voluntadTragos;      // cambios aplicados (ya con el tope de 0 a 100)
        public int tragos, latas, copalRecogido, copalUsado, caidas;
        public int retosAciertos, retosFallos, retosCompletados;
        [Tooltip("Solo informativo: tiempo jugado en el nivel y tiempo ordenando secuencias (s).")]
        public float segundos, segundosSecuencias;
    }

    static class ArregloExt
    {
        public static bool Contains(this string[] a, string v) => Array.IndexOf(a, v) >= 0;
    }

    public static class Escenas
    {
        public const string Menu = "MenuPrincipal";
        public const string Prologo = "Prologo_LaCasaVacia";
        public const string Nivel1 = "Nivel1_RioDeLasLagrimas";
        public const string Nivel2 = "Nivel2_MonteDeLosNahuales";
        public const string Nivel3 = "Nivel3_PuebloFiestaEterna";
    }
}
