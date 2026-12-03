using UnityEngine;

namespace SendaDeAnimas
{
    /// <summary>Cámara que sigue a Juan con anticipación en la dirección en que mira y límites del nivel.</summary>
    public class CamaraSeguimiento : MonoBehaviour
    {
        public Transform objetivo;
        public float anticipacion = 1.8f;
        public float suavizado = 0.25f;
        public float alturaSobreJuan = 1.9f;
        public float minX = 0f, maxX = 100f, minY = 1.5f, maxY = 6f;

        Vector3 _vel;
        float _ancho;

        void Start()
        {
            var cam = GetComponent<Camera>();
            _ancho = cam != null ? cam.orthographicSize * cam.aspect : 7.5f;
            Centrar();
        }

        public void Centrar()
        {
            if (objetivo == null) return;
            transform.position = Destino();
            _vel = Vector3.zero;
        }

        Vector3 Destino()
        {
            var j = objetivo.GetComponent<JuanControlador>();
            float ade = j != null ? j.Direccion * anticipacion : 0;
            float x = Mathf.Clamp(objetivo.position.x + ade, minX + _ancho, maxX - _ancho);
            float y = Mathf.Clamp(objetivo.position.y + alturaSobreJuan, minY, maxY);
            if (j != null && j.Ebrio)
            {
                x += Mathf.Sin(Time.time * 0.9f) * 0.35f;     // el mundo se tambalea
                y += Mathf.Sin(Time.time * 1.3f) * 0.18f;
            }
            return new Vector3(x, y, transform.position.z);
        }

        void LateUpdate()
        {
            if (objetivo == null) return;
            transform.position = Vector3.SmoothDamp(transform.position, Destino(), ref _vel, suavizado, 50f, Time.unscaledDeltaTime);
        }
    }
}
