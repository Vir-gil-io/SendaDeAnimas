using UnityEngine.UI;

namespace SendaDeAnimas
{
    /// <summary>Conecta deslizadores de volumen con los parámetros expuestos del Audio Mixer.</summary>
    public static class OpcionesVolumen
    {
        public static void Conectar(Slider[] sliders)
        {
            if (sliders == null) return;
            for (int i = 0; i < sliders.Length && i < AudioJuego.ParametrosVolumen.Length; i++)
            {
                if (sliders[i] == null) continue;
                string p = AudioJuego.ParametrosVolumen[i];
                sliders[i].minValue = 0; sliders[i].maxValue = 1;
                sliders[i].SetValueWithoutNotify(AudioJuego.VolumenGuardado(p));
                sliders[i].onValueChanged.AddListener(v => AudioJuego.I.Volumen(p, v));
            }
        }
    }
}
