#if UNITY_EDITOR
// Teclado virtual para las pruebas en Play Mode (solo Editor).
using UnityEngine.InputSystem;

namespace SendaDeAnimas.Pruebas
{
    public static class TecladoPrueba
    {
        const string Nombre = "TecladoPrueba";

        /// <summary>
        /// Devuelve el teclado virtual listo para recibir teclas aunque el Editor no tenga el foco.
        /// Con la configuración por defecto, Unity desactiva los dispositivos al perder el foco y no los vuelve a
        /// activar al cambiar la configuración, así que un teclado desactivado se elimina y se crea de nuevo.
        /// </summary>
        public static Keyboard Obtener()
        {
            var st = InputSystem.settings;
            st.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            st.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            var kb = InputSystem.GetDevice(Nombre) as Keyboard;
            if (kb != null && kb.enabled) return kb;
            if (kb != null) InputSystem.RemoveDevice(kb);
            return InputSystem.AddDevice<Keyboard>(Nombre);
        }
    }
}
#endif
