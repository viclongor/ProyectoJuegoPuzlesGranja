using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
#if UNITY_2021_2_OR_NEWER
using UnityEditor.Build;
#endif

// Activa el modo online (símbolo PUZLE_ONLINE) en cuanto detecta que están instalados
// los paquetes "Multiplayer Services" y "Netcode for GameObjects", y lo desactiva si se quitan.
// Así el juego compila siempre, tengas o no esos paquetes.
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

    static bool ExisteTipo(string nombreCompleto)
    {
        return AppDomain.CurrentDomain.GetAssemblies().Any(a =>
        {
            try { return a.GetType(nombreCompleto, false) != null; }
            catch { return false; }
        });
    }

    [MenuItem("Puzle de Cultivos/Comprobar modo online")]
    static void Comprobar()
    {
        bool hayPaquetes = ExisteTipo("Unity.Netcode.NetworkManager") &&
                           ExisteTipo("Unity.Services.Multiplayer.MultiplayerService");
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
