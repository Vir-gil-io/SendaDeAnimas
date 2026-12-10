using UnityEngine;

namespace SendaDeAnimas
{
    /// <summary>
    /// Altar de muertos con veladora (GDD 2.2 y 2.4): guarda la partida, cura el estado herido,
    /// es zona segura y marca el último punto de reaparición.
    /// </summary>
    public class Altar : Interactuable
    {
        [Tooltip("Identificador único dentro del nivel (se guarda en DatosPartida.ultimoAltar).")]
        public string id = "altar";
        public bool esInicio;
        public Vector2 desplazamientoReaparicion = new Vector2(-1.2f, 0f);

        public Vector3 PuntoReaparicion => transform.position + (Vector3)desplazamientoReaparicion;

        void Reset() { accion = "Rezar y descansar"; }

        public override void Interactuar(JuanControlador juan)
        {
            AudioJuego.I.Sfx(AudioJuego.B.altarGuardar, transform.position);
            juan.Curar();
            Juego.I?.RegistrarAltar(this, true);
            juan.Ocupar(0.6f, "Recoger");
            Juego.I?.Hud?.Mensaje(DatosPartida.SinGuardar ? "Nivel de prueba: la partida no se guarda." : "Partida guardada. Las oraciones de tu familia te protegen.");
        }
    }
}
