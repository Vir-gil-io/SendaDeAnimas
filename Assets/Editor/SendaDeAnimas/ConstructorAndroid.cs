// Versión para Android: controles táctiles en pantalla, ajustes del Player y compilación del APK.
using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.UI;

namespace SendaDeAnimas.EditorTools
{
    public static class ConstructorAndroid
    {
        const string RutaPrefab = "Assets/Resources/ControlesTactiles.prefab";
        const string RutaFlecha = "Assets/Sprites/UI/Tactil_Flecha.png";
        const string RutaIcono = "Assets/Iconos/Icono_SendaDeAnimas.png";
        public const string RutaApk = "Builds/Android/SendaDeAnimas.apk";
        public const string RutaResultado = "Builds/Android/resultado.txt";
        public const string Paquete = "com.sendadeanimas.juego";

        // ------------------------------------------------------------------ controles táctiles
        [MenuItem("Senda de Ánimas/Construir controles táctiles", priority = 120)]
        public static string CrearControlesTactiles()
        {
            var flecha = CrearFlecha();
            var raiz = new GameObject("ControlesTactiles", typeof(RectTransform));
            try
            {
                var cv = raiz.AddComponent<Canvas>();
                cv.renderMode = RenderMode.ScreenSpaceOverlay;
                cv.sortingOrder = 60;                                    // sobre el HUD (10) y los retos
                var cs = raiz.AddComponent<CanvasScaler>();
                cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                cs.referenceResolution = new Vector2(640, 360);          // 720 px de alto → escala ×2 exacta
                cs.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                cs.matchWidthOrHeight = 1f;
                cs.referencePixelsPerUnit = 32;
                raiz.AddComponent<GraphicRaycaster>();
                var ct = raiz.AddComponent<ControlesTactiles>();
                var botones = UIFab.Estirar("Botones", raiz.transform);
                ct.botones = botones.gameObject;

                Vector2 abIzq = new Vector2(0, 0), abDer = new Vector2(1, 0), arDer = new Vector2(1, 1);
                // izquierda: cruceta (moverse; ▲▼ eligen en los retos y miran arriba/abajo). Queda a la derecha del HUD.
                Boton("Izquierda", botones, abIzq, new Vector2(80, 110), 58, "<Keyboard>/leftArrow", null, flecha, 180);
                Boton("Derecha", botones, abIzq, new Vector2(184, 110), 58, "<Keyboard>/rightArrow", null, flecha, 0);
                Boton("Arriba", botones, abIzq, new Vector2(132, 166), 46, "<Keyboard>/upArrow", null, flecha, 90);
                Boton("Abajo", botones, abIzq, new Vector2(132, 54), 46, "<Keyboard>/downArrow", null, flecha, -90);
                // derecha: acciones principales
                Boton("Saltar", botones, abDer, new Vector2(-64, 72), 66, "<Keyboard>/space", "Saltar", null, 0);
                Boton("Interactuar", botones, abDer, new Vector2(-150, 58), 58, "<Keyboard>/e", "E", null, 0, "Usar");
                Boton("Correr", botones, abDer, new Vector2(-64, 160), 54, "<Keyboard>/leftShift", "Correr", null, 0);
                Boton("Agachar", botones, abDer, new Vector2(-228, 46), 46, "<Keyboard>/c", "Agach.", null, 0);
                // arriba a la derecha: farol, copal, Hachi y pausa
                Boton("Farol", botones, arDer, new Vector2(-186, -80), 40, "<Keyboard>/f", null, UIFab.S("HUD_Farol_Relleno"), 0, "Farol");
                Boton("Copal", botones, arDer, new Vector2(-138, -80), 40, "<Keyboard>/q", null, UIFab.S("HUD_Copal"), 0, "Copal");
                Boton("Hachi", botones, arDer, new Vector2(-90, -80), 40, "<Keyboard>/r", null, UIFab.S("HUD_Paliacate"), 0, "Hachi");
                Boton("Pausa", botones, arDer, new Vector2(-34, -28), 40, "<Keyboard>/escape", "II", null, 0);

                Directory.CreateDirectory(Path.GetDirectoryName(RutaPrefab));
                PrefabUtility.SaveAsPrefabAsset(raiz, RutaPrefab);
            }
            finally { UnityEngine.Object.DestroyImmediate(raiz); }
            return "Controles táctiles: " + RutaPrefab;
        }

        static void Boton(string nombre, Transform padre, Vector2 ancla, Vector2 pos, float tam, string tecla,
                          string etiqueta, Sprite icono, float giro, string pie = null)
        {
            var rt = UIFab.Rect(nombre, padre, ancla, new Vector2(0.5f, 0.5f), pos, new Vector2(tam, tam));
            var fondo = rt.gameObject.AddComponent<Image>();
            fondo.sprite = UIFab.S("Boton_Normal");
            fondo.type = Image.Type.Sliced;
            fondo.color = new Color(1f, 1f, 1f, 0.55f);                  // semitransparente: deja ver el juego
            fondo.raycastTarget = true;
            var osb = rt.gameObject.AddComponent<OnScreenButton>();
            var so = new SerializedObject(osb);                           // sin pasar por el setter (crearía el teclado virtual en el Editor)
            so.FindProperty("m_ControlPath").stringValue = tecla;
            so.ApplyModifiedPropertiesWithoutUndo();
            float yContenido = pie != null ? 5 : 0;
            if (icono != null)
            {
                var img = UIFab.Imagen("Icono", rt, icono, new Vector2(0.5f, 0.5f), new Vector2(0, yContenido), Vector2.one * Mathf.Round(tam * (pie != null ? 0.45f : 0.55f)));
                img.preserveAspect = true;
                img.rectTransform.localEulerAngles = new Vector3(0, 0, giro);
                img.color = new Color(1f, 1f, 1f, 0.9f);
            }
            if (etiqueta != null)
            {
                var t = UIFab.Texto("Etiqueta", rt, etiqueta, new Vector2(0.5f, 0.5f), new Vector2(0, yContenido), new Vector2(tam, 16), etiqueta.Length <= 2 ? 22 : 11);
                t.textWrappingMode = TextWrappingModes.NoWrap;
            }
            if (pie != null)
                UIFab.Texto("Pie", rt, pie, new Vector2(0.5f, 0f), new Vector2(0, 9), new Vector2(tam, 12), 11).textWrappingMode = TextWrappingModes.NoWrap;
        }

        /// <summary>Flecha de pixel art (16×16, apunta a la derecha) para la cruceta.</summary>
        static Sprite CrearFlecha()
        {
            if (!File.Exists(RutaFlecha))
            {
                var tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
                var claro = new Color32(232, 219, 191, 255);
                var vacio = new Color32(0, 0, 0, 0);
                for (int y = 0; y < 16; y++)
                    for (int x = 0; x < 16; x++)
                    {
                        // triángulo con la punta en x = 13; centro en y = 7.5
                        float alto = (13 - x) * 0.62f;
                        bool dentro = x >= 3 && x <= 13 && Mathf.Abs(y - 7.5f) <= alto;
                        tex.SetPixel(x, y, dentro ? claro : vacio);
                    }
                File.WriteAllBytes(RutaFlecha, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(RutaFlecha);
            }
            var imp = (TextureImporter)AssetImporter.GetAtPath(RutaFlecha);
            if (imp.textureType != TextureImporterType.Sprite || imp.filterMode != FilterMode.Point)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spritePixelsPerUnit = 32;
                imp.filterMode = FilterMode.Point;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.mipmapEnabled = false;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(RutaFlecha);
        }

        // ------------------------------------------------------------------ ajustes de Android
        /// <summary>Ícono de la app: Juan y Hachi recortados de la portada, ampliados sin suavizar.</summary>
        static Texture2D CrearIcono()
        {
            if (!File.Exists(RutaIcono))
            {
                var portada = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Scenes/Portada.png");
                var ruta = AssetDatabase.GetAssetPath(portada);
                var origen = new Texture2D(2, 2);
                origen.LoadImage(File.ReadAllBytes(ruta));
                const int lado = 130, escala = 4, x0 = 110, y0 = 45;   // Juan, Hachi y el arco del panteón (origen abajo a la izquierda)
                var icono = new Texture2D(lado * escala, lado * escala, TextureFormat.RGBA32, false);
                for (int y = 0; y < icono.height; y++)
                    for (int x = 0; x < icono.width; x++)
                        icono.SetPixel(x, y, origen.GetPixel(x0 + x / escala, y0 + y / escala));
                Directory.CreateDirectory(Path.GetDirectoryName(RutaIcono));
                File.WriteAllBytes(RutaIcono, icono.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(origen); UnityEngine.Object.DestroyImmediate(icono);
                AssetDatabase.ImportAsset(RutaIcono);
                var imp = (TextureImporter)AssetImporter.GetAtPath(RutaIcono);
                imp.filterMode = FilterMode.Point;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.mipmapEnabled = false;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(RutaIcono);
        }

        [MenuItem("Senda de Ánimas/Configurar Android", priority = 121)]
        public static string ConfigurarAndroid()
        {
            var android = NamedBuildTarget.Android;
            PlayerSettings.SetApplicationIdentifier(android, Paquete);
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);   // obligatorio para ARM64
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.bundleVersionCode = Mathf.Max(PlayerSettings.Android.bundleVersionCode, 1);
            // solo horizontal (en los dos sentidos)
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.Android.renderOutsideSafeArea = false;                       // la cámara del celular no tapa la UI
            var icono = CrearIcono();
            if (icono != null)
            {
                var leg = PlayerSettings.GetIconSizes(NamedBuildTarget.Unknown, IconKind.Any);
                PlayerSettings.SetIcons(NamedBuildTarget.Unknown, leg.Select(_ => icono).ToArray(), IconKind.Any);
            }
            EditorUserBuildSettings.buildAppBundle = false;                               // APK para instalar directo
            EditorUserBuildSettings.development = false;
            AssetDatabase.SaveAssets();
            return $"Android: {Paquete}, IL2CPP, ARM64, horizontal";
        }

        // ------------------------------------------------------------------ compilación
        /// <summary>
        /// Configura, cambia a Android si hace falta y compila el APK. Deja el resultado en <see cref="RutaResultado"/>.
        /// Si el módulo de Android se instaló con el Editor abierto, hay que reiniciar Unity: su extensión se carga al arrancar.
        /// Sin ventana: <c>Unity.exe -batchmode -quit -projectPath . -buildTarget Android
        /// -executeMethod SendaDeAnimas.EditorTools.ConstructorAndroid.CompilarApk</c> (sale con código 1 si falla).
        /// </summary>
        [MenuItem("Senda de Ánimas/Compilar APK (Android)", priority = 122)]
        public static void CompilarApk()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(RutaApk));
            if (File.Exists(RutaApk)) File.Delete(RutaApk);
            bool ok = false;
            File.WriteAllText(RutaResultado, "COMPILANDO " + DateTime.Now.ToString("HH:mm:ss"));
            try
            {
                CrearControlesTactiles();
                ConfigurarAndroid();
                if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                    EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
                var escenas = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
                var reporte = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = escenas, locationPathName = RutaApk, target = BuildTarget.Android, targetGroup = BuildTargetGroup.Android,
                    options = BuildOptions.None,
                });
                var r = reporte.summary;
                long bytes = File.Exists(RutaApk) ? new FileInfo(RutaApk).Length : 0;
                ok = r.result == BuildResult.Succeeded && bytes > 0;          // el resumen puede decir «Succeeded» sin APK
                string errores = string.Join(" | ", reporte.steps.SelectMany(s => s.messages).Where(m => m.type == LogType.Error || m.type == LogType.Exception)
                                                         .Select(m => m.content.Split('\n')[0]).Distinct().Take(8));
                File.WriteAllText(RutaResultado, $"{(ok ? "OK" : "FALLÓ")} | {r.result} | {bytes / 1048576f:0.0} MB | {r.totalTime:mm\\:ss} | escenas {escenas.Length} | errores {r.totalErrors}: {errores}");
            }
            catch (Exception e)
            {
                File.WriteAllText(RutaResultado, "FALLÓ | EXCEPCION " + e);
            }
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }
    }
}
