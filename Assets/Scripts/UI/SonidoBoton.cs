using UnityEngine;
using UnityEngine.EventSystems;

namespace SendaDeAnimas
{
    /// <summary>Sonido al pasar por un botón (ratón, teclado o mando).</summary>
    public class SonidoBoton : MonoBehaviour, ISelectHandler, IPointerEnterHandler
    {
        public void OnSelect(BaseEventData e) => AudioJuego.I.Ui(AudioJuego.B.uiMover);

        public void OnPointerEnter(PointerEventData e)
        {
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(gameObject);
        }
    }
}
