using UnityEngine;
using UnityEngine.UI;

namespace SendaDeAnimas
{
    /// <summary>Escala el Canvas en múltiplos enteros de 480×270 para que el pixel art de la interfaz no se deforme.</summary>
    [RequireComponent(typeof(CanvasScaler))]
    [ExecuteAlways]
    public class EscaladoPixel : MonoBehaviour
    {
        public int altoReferencia = 270;
        CanvasScaler _cs;
        int _alto = -1;

        void OnEnable() { _cs = GetComponent<CanvasScaler>(); _cs.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize; Ajustar(); }

        void Update() { if (Screen.height != _alto) Ajustar(); }

        void Ajustar()
        {
            _alto = Screen.height;
            _cs.scaleFactor = Mathf.Max(1, Mathf.FloorToInt(Screen.height / (float)altoReferencia));
        }
    }
}
