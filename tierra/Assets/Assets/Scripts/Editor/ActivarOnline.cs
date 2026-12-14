using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
#if UNITY_2021_2_OR_NEWER
using UnityEditor.Build;
#endif

// Activa el modo online (símbolo PUZLE_ONLINE) cuando el manifiesto declara los paquetes
// "Multiplayer Services" y "Netcode for GameObjects". No depende de que sus ensamblados se
// hayan cargado ya, algo que puede fallar en la primera importación o compilación por lotes.
[InitializeOnLoad]
static class ActivarOnline
{
    const string Simbolo = "PUZLE_ONLINE";

    static readonly BuildTargetGroup[] Grupos =
    {
        BuildTargetGroup.Standalone, BuildTargetGroup.Android, BuildTargetGroup.iOS, BuildTargetGroup.WebGL,
    };

    static ActivarOnline()
    {
        EditorApplication.delayCall += Comprobar;
    }

    static bool? PaquetesDeclarados()
    {
        try
        {
            string manifest = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Packages", "manifest.json"));
            if (!File.Exists(manifest)) return null;
            string contenido = File.ReadAllText(manifest);
            return contenido.IndexOf("\"com.unity.netcode.gameobjects\"", StringComparison.Ordinal) >= 0 &&
                   contenido.IndexOf("\"com.unity.services.multiplayer\"", StringComparison.Ordinal) >= 0;
        }
        catch (Exception e)
        {
            Debug.LogWarning("No se pudo comprobar el manifiesto de Unity: " + e.Message);
            return null;
        }
    }

    [MenuItem("Puzle de Cultivos/Comprobar modo online")]
    static void Comprobar()
    {
        bool? paquetes = PaquetesDeclarados();
        if (!paquetes.HasValue) return;
        bool hayPaquetes = paquetes.Value;
        bool cambiado = false;
        foreach (var grupo in Grupos)
        {
            string simbolos = Leer(grupo);
            var lista = simbolos.Split(';').Select(s => s.Trim()).Where(s => s.Length > 0).ToList();
            bool tiene = lista.Contains(Simbolo);
            if (hayPaquetes && !tiene) lista.Add(Simbolo);
            else if (!hayPaquetes && tiene) lista.Remove(Simbolo);
            else continue;
            Escribir(grupo, string.Join(";", lista.ToArray()));
            cambiado = true;
        }
        if (cambiado)
            Debug.Log(hayPaquetes
                ? "Puzle de Cultivos: paquetes de red encontrados, modo Supervivencia online ACTIVADO."
                : "Puzle de Cultivos: faltan los paquetes de red, modo Supervivencia online desactivado.");
    }

    static string Leer(BuildTargetGroup g)
    {
#if UNITY_2021_2_OR_NEWER
        return PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.FromBuildTargetGroup(g));
#else
        return PlayerSettings.GetScriptingDefineSymbolsForGroup(g);
#endif
    }

    static void Escribir(BuildTargetGroup g, string s)
    {
#if UNITY_2021_2_OR_NEWER
        PlayerSettings.SetScriptingDefineSymbols(NamedBuildTarget.FromBuildTargetGroup(g), s);
#else
        PlayerSettings.SetScriptingDefineSymbolsForGroup(g, s);
#endif
    }
}
