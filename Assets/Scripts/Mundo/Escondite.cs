using UnityEngine;

namespace SendaDeAnimas
{
    /// <summary>
    /// Milpa, carrizal, maguey, barril o cama (GDD 2.4). Algunos escondites exigen contener la respiración
    /// cuando una leyenda está cerca: se mantiene la tecla de interactuar mientras baja la barra.
    /// </summary>
    public class Escondite : Interactuable
    {
        public enum Tipo { Vegetacion, Barril, Cama }
        public Tipo tipo = Tipo.Vegetacion;
        public bool requiereRespiracion;
        [Tooltip("Escondite bajo el agua: siempre hay que contener la respiración.")]
        public bool sumergido;
        public float desplazamientoX;

        public Vector3 PuntoEscondite => transform.position + new Vector3(desplazamientoX, 0, 0);

        void Reset() { accion = "Esconderse"; }

        public override bool Disponible(JuanControlador juan) => base.Disponible(juan) && !juan.Escondido;

        public override void Interactuar(JuanControlador juan)
        {
            var b = AudioJuego.B;
            AudioJuego.I.Sfx(tipo == Tipo.Barril ? b.esconderBarril : b.esconderVegetacion, transform.position, 0.8f);
            juan.Esconder(this);
            var anim = GetComponent<Animator>();
            if (anim != null) anim.speed = 2.5f;   // la vegetación se sacude
            Invoke(nameof(Calmar), 0.6f);
        }

        void Calmar() { var anim = GetComponent<Animator>(); if (anim != null) anim.speed = 1f; }

        public void AlSalir()
        {
            if (tipo == Tipo.Vegetacion) AudioJuego.I.Sfx(AudioJuego.B.salirVegetacion, transform.position, 0.7f);
        }
    }
}
