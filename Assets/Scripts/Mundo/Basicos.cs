using System;
using System.Collections.Generic;
using UnityEngine;

namespace SendaDeAnimas
{
    /// <summary>Bus de ruido (GDD 2.4 y 4.4): cada acción de Juan emite un radio de ruido que oyen las leyendas.</summary>
    public static class Ruido
    {
        public static event Action<Vector2, float> AlEmitir;
        public static Vector2 UltimaPosicion { get; private set; }
        public static float UltimoRadio { get; private set; }
        public static float UltimoTiempo { get; private set; } = -99f;

        public static void Emitir(Vector2 posicion, float radio)
        {
            if (radio <= 0f) return;
            UltimaPosicion = posicion; UltimoRadio = radio; UltimoTiempo = Time.time;
            AlEmitir?.Invoke(posicion, radio);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Limpiar() { AlEmitir = null; }
    }

    /// <summary>Las leyendas que el copal puede aturdir.</summary>
    public interface IAturdible
    {
        Vector3 Posicion { get; }
        void Aturdir(float segundos);
    }

    /// <summary>Lo que vuelve a su estado inicial cuando Juan reaparece en un altar.</summary>
    public interface IReiniciable { void Reiniciar(); }

    public enum CausaMuerte { Llorona, Sombras, Lechuza, Nahual, Charro }

    /// <summary>Registros globales simples para que los sistemas se encuentren sin búsquedas costosas.</summary>
    public static class Registro
    {
        public static readonly List<IAturdible> Aturdibles = new List<IAturdible>();
        public static readonly List<IReiniciable> Reiniciables = new List<IReiniciable>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Limpiar() { Aturdibles.Clear(); Reiniciables.Clear(); }
    }
}
