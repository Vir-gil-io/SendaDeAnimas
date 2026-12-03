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

        public static void Guardar()
        {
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

        public void SumarVoluntad(int v) { voluntad = Mathf.Clamp(voluntad + v, 0, 100); }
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
    }
}
