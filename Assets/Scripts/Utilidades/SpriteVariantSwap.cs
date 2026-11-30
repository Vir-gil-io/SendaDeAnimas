using System.Collections.Generic;
using UnityEngine;

namespace SendaDeAnimas.Utilidades
{
    /// <summary>
    /// Cambia cada cuadro del Animator por su versión alternativa (misma rejilla y orden),
    /// por ejemplo Juan con el farol encendido o apagado, y mueve un ancla (la luz del farol)
    /// a la posición del farol en cada cuadro. No contiene lógica de juego.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    [DisallowMultipleComponent]
    public class SpriteVariantSwap : MonoBehaviour
    {
        [Tooltip("Cuadros originales, en el mismo orden que la hoja de sprites.")]
        public Sprite[] spritesBase;

        [Tooltip("Cuadros alternativos con el mismo índice (p. ej. farol apagado).")]
        public Sprite[] spritesVariante;

        [Tooltip("Si está activo, se muestra la variante.")]
        public bool usarVariante;

        [Tooltip("Objeto que sigue al farol (normalmente la Light2D).")]
        public Transform ancla;

        [Tooltip("Posición local del ancla para cada cuadro base (en unidades). Vector2.negativeInfinity = sin farol.")]
        public Vector2[] posicionesAncla;

        SpriteRenderer _sr;
        readonly Dictionary<Sprite, int> _indice = new Dictionary<Sprite, int>();

        void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            ReconstruirIndice();
        }

        public void ReconstruirIndice()
        {
            _indice.Clear();
            if (spritesBase == null) return;
            for (int i = 0; i < spritesBase.Length; i++)
                if (spritesBase[i] != null && !_indice.ContainsKey(spritesBase[i])) _indice.Add(spritesBase[i], i);
            if (spritesVariante != null)
                for (int i = 0; i < spritesVariante.Length; i++)
                    if (spritesVariante[i] != null && !_indice.ContainsKey(spritesVariante[i])) _indice.Add(spritesVariante[i], i);
        }

        void LateUpdate()
        {
            if (_sr == null || _sr.sprite == null) return;
            if (!_indice.TryGetValue(_sr.sprite, out int i)) return;

            Sprite objetivo = usarVariante && spritesVariante != null && i < spritesVariante.Length ? spritesVariante[i] : spritesBase[i];
            if (objetivo != null && _sr.sprite != objetivo) _sr.sprite = objetivo;

            if (ancla != null && posicionesAncla != null && i < posicionesAncla.Length)
            {
                Vector2 p = posicionesAncla[i];
                bool hayFarol = !float.IsInfinity(p.x);
                ancla.gameObject.SetActive(hayFarol);
                if (hayFarol)
                    ancla.localPosition = new Vector3(_sr.flipX ? -p.x : p.x, p.y, ancla.localPosition.z);
            }
        }
    }
}
