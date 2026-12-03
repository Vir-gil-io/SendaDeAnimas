using System;
using System.Collections.Generic;
using UnityEngine;

namespace SendaDeAnimas
{
    /// <summary>Base de todo lo que se usa con la tecla de interactuar (E / X).</summary>
    public abstract class Interactuable : MonoBehaviour
    {
        [Tooltip("Texto del aviso junto a la tecla.")]
        public string accion = "Interactuar";
        public virtual bool Disponible(JuanControlador juan) => isActiveAndEnabled;
        public abstract void Interactuar(JuanControlador juan);
        public virtual float Prioridad => 0f;
    }
}
