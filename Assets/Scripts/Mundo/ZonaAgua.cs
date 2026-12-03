using System;
using System.Collections.Generic;
using UnityEngine;

namespace SendaDeAnimas
{
    /// <summary>Agua poco profunda: los pasos chapotean y hacen mucho ruido (radio 8).</summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class ZonaAgua : MonoBehaviour
    {
        void Reset() { GetComponent<BoxCollider2D>().isTrigger = true; }

        void OnTriggerEnter2D(Collider2D o) { var j = o.GetComponent<JuanControlador>(); if (j != null) j.EntrarAgua(+1); }
        void OnTriggerExit2D(Collider2D o) { var j = o.GetComponent<JuanControlador>(); if (j != null) j.EntrarAgua(-1); }
    }
}
