using UnityEngine;

namespace SendaDeAnimas
{
    /// <summary>Objeto que Juan examina con E: dice una o varias líneas y puede avisar un evento al guion.</summary>
    public class Inspeccionable : Interactuable
    {
        [TextArea(2, 4)] public string[] lineas;
        public string quien = "Juan";
        [Tooltip("Evento que recibe PrologoDirector al examinarlo (opcional).")]
        public string evento;
        public bool unaVez = false;

        bool _visto;

        void Reset() { accion = "Examinar"; }

        public override bool Disponible(JuanControlador juan) => base.Disponible(juan) && !(unaVez && _visto)
                                                                && (DialogoUI.I == null || !DialogoUI.I.Ocupado);

        public override void Interactuar(JuanControlador juan)
        {
            _visto = true;
            if (PrologoDirector.I != null) PrologoDirector.I.Examinar(this);
        }
    }
}
