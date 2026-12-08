using UnityEngine;

namespace SendaDeAnimas
{
    /// <summary>
    /// Ofrenda apagada del Nivel 3: para encenderla, Juan ordena los pasos de un proceso o una cadena de causas y
    /// efectos (SecuenciaUI). No hay temporizador: lo que cuenta es el razonamiento. Cada paso trae su «porque»
    /// (qué lo hace posible), que sirve de retroalimentación al equivocarse y de explicación al acertar.
    /// En los pares heredados: <c>concepto</c> es el texto del paso y <c>explicacion</c> su porqué; están en el orden correcto.
    /// </summary>
    public class OfrendaSecuencia : OfrendaReto
    {
        [Tooltip("Lo que se aprende al ordenar la secuencia completa (se muestra al final).")]
        [TextArea] public string conclusion = "";

        protected override string MensajeCompleta => "La secuencia está completa: la ofrenda se enciende y la neblina se disipa. Partida guardada.";

        protected override bool AbrirReto(JuanControlador juan)
        {
            var ui = Juego.I != null && Juego.I.Hud != null ? Juego.I.Hud.GetComponent<SecuenciaUI>() : null;
            if (ui == null) return false;
            ui.Iniciar(this, juan);
            return true;
        }
    }
}
