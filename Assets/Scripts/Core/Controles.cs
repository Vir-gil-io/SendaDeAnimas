using UnityEngine;
using UnityEngine.InputSystem;

namespace SendaDeAnimas
{
    /// <summary>
    /// Controles del GDD (sección 2.5) para teclado y gamepad, creados por código con el Input System.
    /// </summary>
    public static class Controles
    {
        static InputAction _mover, _mirar, _correr, _agachar, _saltar, _interactuar, _farol, _copal, _hachi, _pausa;
        static InputActionMap _mapa;

        // El Input System desactiva las acciones al entrar en Play Mode o al cambiar de escena;
        // cada acceso se asegura de que el mapa siga activo.
        static InputAction A(InputAction a)
        {
            if (_mapa == null) Crear();
            if (!_mapa.enabled) _mapa.Enable();
            return a;
        }

        public static InputAction Mover => A(_mover);
        public static InputAction Mirar => A(_mirar);
        public static InputAction Correr => A(_correr);
        public static InputAction Agachar => A(_agachar);
        public static InputAction Saltar => A(_saltar);
        public static InputAction Interactuar => A(_interactuar);
        public static InputAction Farol => A(_farol);
        public static InputAction Copal => A(_copal);
        public static InputAction Hachi => A(_hachi);
        public static InputAction Pausa => A(_pausa);

        static Controles() { Crear(); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reiniciar()
        {
            if (_mapa != null) { _mapa.Disable(); _mapa.Dispose(); }
            Crear();
        }

        static void Crear()
        {
            _mapa = new InputActionMap("Senda");
            _mover = _mapa.AddAction("Mover", InputActionType.Value, expectedControlLayout: "Axis");
            _mover.AddCompositeBinding("1DAxis").With("Negative", "<Keyboard>/a").With("Positive", "<Keyboard>/d");
            _mover.AddCompositeBinding("1DAxis").With("Negative", "<Keyboard>/leftArrow").With("Positive", "<Keyboard>/rightArrow");
            _mover.AddBinding("<Gamepad>/leftStick/x");
            _mover.AddBinding("<Gamepad>/dpad/x");

            _mirar = _mapa.AddAction("Mirar", InputActionType.Value, expectedControlLayout: "Axis");
            _mirar.AddCompositeBinding("1DAxis").With("Negative", "<Keyboard>/s").With("Positive", "<Keyboard>/w");
            _mirar.AddCompositeBinding("1DAxis").With("Negative", "<Keyboard>/downArrow").With("Positive", "<Keyboard>/upArrow");
            _mirar.AddBinding("<Gamepad>/leftStick/y");

            _correr = Boton("Correr", "<Keyboard>/leftShift", "<Gamepad>/rightTrigger", "<Keyboard>/rightShift");
            _agachar = Boton("Agachar", "<Keyboard>/c", "<Gamepad>/buttonEast", "<Keyboard>/leftCtrl");
            _saltar = Boton("Saltar", "<Keyboard>/space", "<Gamepad>/buttonSouth");
            _interactuar = Boton("Interactuar", "<Keyboard>/e", "<Gamepad>/buttonWest");
            _farol = Boton("Farol", "<Keyboard>/f", "<Gamepad>/buttonNorth");
            _copal = Boton("Copal", "<Keyboard>/q", "<Gamepad>/leftShoulder");
            _hachi = Boton("Hachi", "<Keyboard>/r", "<Gamepad>/rightShoulder");
            _pausa = Boton("Pausa", "<Keyboard>/escape", "<Gamepad>/start");
            _mapa.Enable();
        }

        static InputAction Boton(string nombre, params string[] rutas)
        {
            var a = _mapa.AddAction(nombre, InputActionType.Button);
            foreach (var r in rutas) a.AddBinding(r);
            return a;
        }

        public static float Horizontal => Mover.ReadValue<float>();
        public static float Vertical => Mirar.ReadValue<float>();
    }
}
