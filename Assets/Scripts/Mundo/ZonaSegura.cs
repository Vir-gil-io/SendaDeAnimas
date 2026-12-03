using System;
using System.Collections.Generic;
using UnityEngine;

namespace SendaDeAnimas
{
    /// <summary>Zona segura alrededor de un altar: las leyendas no entran y no persiguen dentro.</summary>
    public class ZonaSegura : MonoBehaviour
    {
        public float radio = 2.6f;
        public static readonly List<ZonaSegura> Todas = new List<ZonaSegura>();

        void OnEnable() => Todas.Add(this);
        void OnDisable() => Todas.Remove(this);

        public static bool Dentro(Vector2 p)
        {
            foreach (var z in Todas)
                if (Mathf.Abs(p.x - z.transform.position.x) < z.radio && Mathf.Abs(p.y - z.transform.position.y) < 3f) return true;
            return false;
        }

        /// <summary>Empuja una x hacia fuera de cualquier zona segura.</summary>
        public static float Expulsar(float x, float y, float desdeX)
        {
            foreach (var z in Todas)
            {
                float zx = z.transform.position.x;
                if (Mathf.Abs(x - zx) < z.radio && Mathf.Abs(y - z.transform.position.y) < 3f)
                    return desdeX < zx ? zx - z.radio : zx + z.radio;
            }
            return x;
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.7f, 0.2f, 0.35f);
            Gizmos.DrawWireCube(transform.position + Vector3.up, new Vector3(radio * 2, 2, 0));
        }
    }
}
