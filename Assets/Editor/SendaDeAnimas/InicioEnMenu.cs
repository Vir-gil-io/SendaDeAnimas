// Al pulsar Play en el Editor, el juego empieza en el menú principal (como en la build), sin importar qué escena
// esté abierta; "Nueva partida" carga el prólogo. Se puede desactivar para probar una escena suelta.
using UnityEditor;
using UnityEditor.SceneManagement;

namespace SendaDeAnimas.EditorTools
{
    [InitializeOnLoad]
    public static class InicioEnMenu
    {
        const string Clave = "SendaDeAnimas.JugarEscenaAbierta";
        const string Opcion = "Senda de Ánimas/Play empieza en el menú principal";
        const string RutaMenu = "Assets/Scenes/" + Escenas.Menu + ".unity";

        static InicioEnMenu() => EditorApplication.delayCall += Aplicar;

        /// <summary>Si es verdadero, Play arranca la escena abierta (lo usan las pruebas automáticas).</summary>
        public static bool JugarEscenaAbierta
        {
            get => EditorPrefs.GetBool(Clave, false);
            set { EditorPrefs.SetBool(Clave, value); Aplicar(); }
        }

        static void Aplicar()
        {
            EditorSceneManager.playModeStartScene = JugarEscenaAbierta ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(RutaMenu);
            Menu.SetChecked(Opcion, !JugarEscenaAbierta);
        }

        [MenuItem(Opcion, priority = 200)]
        static void Alternar() => JugarEscenaAbierta = !JugarEscenaAbierta;

        [MenuItem(Opcion, true)]
        static bool AlternarValidar() { Menu.SetChecked(Opcion, !JugarEscenaAbierta); return true; }
    }
}
