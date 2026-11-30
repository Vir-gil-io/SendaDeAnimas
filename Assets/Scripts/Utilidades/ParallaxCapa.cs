using UnityEngine;

namespace SendaDeAnimas.Utilidades
{
    /// <summary>
    /// Capa de fondo con parallax horizontal infinito. El SpriteRenderer debe usar Draw Mode = Tiled
    /// (los fondos ya se importan con Mesh Type = Full Rect y Wrap Mode = Repeat).
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class ParallaxCapa : MonoBehaviour
    {
        [Range(0f, 1.5f)]
        [Tooltip("0 = fija a la cámara (cielo), 1 = se mueve con el mundo. Mayor que 1 = primer plano.")]
        public float factor = 0.3f;

        [Tooltip("Cámara a seguir. Si se deja vacío se usa Camera.main.")]
        public Transform camara;

        [Tooltip("Seguir también el movimiento vertical de la cámara.")]
        public bool seguirVertical = true;

        float _anchoSprite;
        Vector3 _inicioCapa;
        Vector3 _inicioCamara;

        void Start()
        {
            if (camara == null && Camera.main != null) camara = Camera.main.transform;
            var sr = GetComponent<SpriteRenderer>();
            _anchoSprite = sr.sprite != null ? sr.sprite.bounds.size.x : 15f;
            if (sr.drawMode == SpriteDrawMode.Simple)
            {
                sr.drawMode = SpriteDrawMode.Tiled;
                sr.size = new Vector2(_anchoSprite * 3f, sr.sprite != null ? sr.sprite.bounds.size.y : 8.4375f);
            }
            _inicioCapa = transform.position;
            if (camara != null) _inicioCamara = camara.position;
        }

        void LateUpdate()
        {
            if (camara == null) return;
            Vector3 d = camara.position - _inicioCamara;
            float x = _inicioCapa.x + d.x * (1f - factor);
            // reposiciona la capa para que nunca se le vea el borde
            float relativo = camara.position.x - x;
            if (_anchoSprite > 0f)
                x += Mathf.Round(relativo / _anchoSprite) * _anchoSprite;
            float y = seguirVertical ? _inicioCapa.y + d.y * (1f - factor) : _inicioCapa.y;
            transform.position = new Vector3(x, y, _inicioCapa.z);
        }
    }
}
