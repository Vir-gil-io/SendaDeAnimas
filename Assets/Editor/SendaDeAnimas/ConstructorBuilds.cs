// Compilaciones de Windows, Web y la demo de Web (Prólogo y Nivel 1) con los Build Profiles del proyecto.
// Menú: Senda de Ánimas > Compilar … · Sin ventana (Unity cerrado):
//   Unity.exe -batchmode -projectPath . -buildTarget WebGL -executeMethod SendaDeAnimas.EditorTools.ConstructorBuilds.CompilarDemoWeb
// (Win64 + CompilarWindows, WebGL + CompilarWeb). Cada una deja su resultado en Builds/<carpeta>/resultado.txt y,
// sin ventana, sale con código 1 si falla. La versión de Android está en ConstructorAndroid.

using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Profile;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SendaDeAnimas.EditorTools
{
    public static class ConstructorBuilds
    {
        const string PerfilWindows = "Assets/Settings/Build Profiles/Windows.asset";
        const string PerfilWeb = "Assets/Settings/Build Profiles/Web.asset";

        /// <summary>Escenas de la demo pública: el menú, el Prólogo y el Nivel 1.</summary>
        public static readonly string[] EscenasDemo =
        {
            $"Assets/Scenes/{Escenas.Menu}.unity", $"Assets/Scenes/{Escenas.Prologo}.unity", $"Assets/Scenes/{Escenas.Nivel1}.unity",
        };

        [MenuItem("Senda de Ánimas/Compilar Windows", priority = 123)]
        public static void CompilarWindows() => Compilar(PerfilWindows, "Builds/Windows", "SendaDeAnimas.exe", null);

        [MenuItem("Senda de Ánimas/Compilar Web (WebGL)", priority = 124)]
        public static void CompilarWeb() => Compilar(PerfilWeb, "Builds/WebGL", "", null);

        [MenuItem("Senda de Ánimas/Compilar demo Web (Prólogo y Nivel 1)", priority = 125)]
        public static void CompilarDemoWeb() => Compilar(PerfilWeb, "Builds/WebGL_Demo", "", EscenasDemo);

        /// <summary>Activa el Build Profile y compila. Con <paramref name="escenas"/> se compila solo esa lista.</summary>
        static void Compilar(string rutaPerfil, string carpeta, string archivo, string[] escenas)
        {
            string resultado = Path.Combine(carpeta, "resultado.txt");
            bool ok = false;
            try
            {
                if (Directory.Exists(carpeta)) Directory.Delete(carpeta, true);
                Directory.CreateDirectory(carpeta);
                File.WriteAllText(resultado, "COMPILANDO " + DateTime.Now.ToString("HH:mm:ss"));
                var perfil = AssetDatabase.LoadAssetAtPath<BuildProfile>(rutaPerfil) ?? throw new Exception("no existe el perfil " + rutaPerfil);
                BuildProfile.SetActiveBuildProfile(perfil);
                string salida = string.IsNullOrEmpty(archivo) ? carpeta : Path.Combine(carpeta, archivo);
                BuildReport reporte;
                if (escenas == null)
                    reporte = BuildPipeline.BuildPlayer(new BuildPlayerWithProfileOptions { buildProfile = perfil, locationPathName = salida, options = BuildOptions.None });
                else
                    reporte = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                    {
                        scenes = escenas, locationPathName = salida, options = BuildOptions.None,
                        target = EditorUserBuildSettings.activeBuildTarget,
                        targetGroup = BuildPipeline.GetBuildTargetGroup(EditorUserBuildSettings.activeBuildTarget),
                    });
                var r = reporte.summary;
                ok = r.result == BuildResult.Succeeded;
                string errores = string.Join(" | ", reporte.steps.SelectMany(s => s.messages)
                    .Where(m => m.type == LogType.Error || m.type == LogType.Exception)
                    .Select(m => m.content.Split('\n')[0]).Distinct().Take(8));
                int nEscenas = escenas?.Length ?? EditorBuildSettings.scenes.Count(s => s.enabled);
                File.WriteAllText(resultado, $"{(ok ? "OK" : "FALLÓ")} | {r.platform} | {r.result} | {r.totalSize / 1048576f:0.0} MB | {r.totalTime:mm\\:ss} | escenas {nEscenas} | errores {r.totalErrors}: {errores}");
            }
            catch (Exception e) { File.WriteAllText(resultado, "FALLÓ | EXCEPCION " + e); }
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }
    }
}
