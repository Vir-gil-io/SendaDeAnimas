using UnityEngine;

namespace SendaDeAnimas
{
    /// <summary>
    /// Pulsaciones de "avanzar" generadas por las pruebas automáticas, para no depender del foco de la ventana
    /// del Editor. En el juego normal siempre vale cero y no cambia nada.
    /// </summary>
    public static class EntradaSimulada
    {
        public static int Avances;

        public static bool ConsumirAvance()
        {
            if (Avances <= 0) return false;
            Avances--;
            return true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reiniciar() { Avances = 0; }
    }
}
