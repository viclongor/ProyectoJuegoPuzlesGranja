using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace PuzleCultivos.Build
{
    public static class AndroidBuild
    {
        public static void Build()
        {
            try
            {
                string simbolos = PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Android);
                if (!simbolos.Split(';').Any(s => s.Trim() == "PUZLE_ONLINE"))
                    throw new InvalidOperationException("PUZLE_ONLINE no está activo para Android; no se publicará un APK sin modo LAN.");

                string[] scenes = EditorBuildSettings.scenes
                    .Where(scene => scene.enabled)
                    .Select(scene => scene.path)
                    .ToArray();
                if (scenes.Length == 0)
                    throw new InvalidOperationException("No hay escenas activas en EditorBuildSettings.");

                string output = GetArgument("-customBuildPath");
                if (string.IsNullOrEmpty(output))
                    output = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "build", "Android", "lhorta.apk"));
                if (string.IsNullOrEmpty(Path.GetExtension(output))) output += ".apk";
                if (!string.Equals(Path.GetExtension(output), ".apk", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("La salida de Android debe ser un archivo .apk.");
                Directory.CreateDirectory(Path.GetDirectoryName(output));

                EditorUserBuildSettings.buildAppBundle = false;
                EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
                if ((PlayerSettings.Android.targetArchitectures & AndroidArchitecture.ARM64) == 0)
                    throw new InvalidOperationException("El APK debe incluir ARM64 para dispositivos Android actuales.");

                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = output,
                    target = BuildTarget.Android,
                    options = BuildOptions.None
                });

                if (report.summary.result != BuildResult.Succeeded)
                    throw new InvalidOperationException("La compilación de Android terminó con: " + report.summary.result);
                if (!File.Exists(output))
                    throw new FileNotFoundException("Unity no generó el APK esperado.", output);

                Debug.Log("APK Android generado: " + output);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
        }

        static string GetArgument(string name)
        {
            string[] arguments = Environment.GetCommandLineArgs();
            for (int i = 0; i < arguments.Length - 1; i++)
                if (arguments[i] == name) return arguments[i + 1];
            return null;
        }
    }
}
