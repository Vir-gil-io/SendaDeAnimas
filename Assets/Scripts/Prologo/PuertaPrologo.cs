namespace SendaDeAnimas
{
    /// <summary>La puerta de la casa: Juan sale al rancho vacío.</summary>
    public class PuertaPrologo : Interactuable
    {
        void Reset() { accion = "Salir de la casa"; }

        public override bool Disponible(JuanControlador juan) => base.Disponible(juan) && (DialogoUI.I == null || !DialogoUI.I.Ocupado);

        public override void Interactuar(JuanControlador juan)
        {
            if (PrologoDirector.I != null) PrologoDirector.I.SalirDeCasa();
        }
    }
}
