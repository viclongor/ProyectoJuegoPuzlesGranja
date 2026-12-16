using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace PuzleCultivos.Build
{
    public static class WindowsBuild
    {
        public static void Build()
        {
            try
            {
#if !PUZLE_ONLINE
                throw new InvalidOperationException("PUZLE_ONLINE no está activo para Standalone; no se publicará una compilación sin modo LAN.");
#endif
                string[] scenes = EditorBuildSettings.scenes
                    .Where(scene => scene.enabled)
                    .Select(scene => scene.path)
                    .ToArray();
                if (scenes.Length == 0)
                    throw new InvalidOperationException("No hay escenas activas en EditorBuildSettings.");

                string output = GetArgument("-customBuildPath");
                if (string.IsNullOrEmpty(output))
                    output = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "build", "StandaloneWindows64", "lhorta.exe"));
                if (Directory.Exists(output) || string.Equals(Path.GetFileName(output.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)), "StandaloneWindows64", StringComparison.OrdinalIgnoreCase))
                    output = Path.Combine(output, "lhorta.exe");
                if (string.IsNullOrEmpty(Path.GetExtension(output))) output += ".exe";
                if (!string.Equals(Path.GetExtension(output), ".exe", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("La salida de Windows debe ser un ejecutable .exe.");
                Directory.CreateDirectory(Path.GetDirectoryName(output));

                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = output,
                    target = BuildTarget.StandaloneWindows64,
                    targetGroup = BuildTargetGroup.Standalone,
                    options = BuildOptions.None
                });
                if (report.summary.result != BuildResult.Succeeded)
                    throw new InvalidOperationException("La compilación de Windows terminó con: " + report.summary.result);
                if (!File.Exists(output))
                    throw new FileNotFoundException("Unity no generó el ejecutable esperado.", output);

                Debug.Log("Ejecutable Windows x86_64 generado: " + output);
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
