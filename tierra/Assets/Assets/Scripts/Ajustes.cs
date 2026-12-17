using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Preferencias independientes del progreso. Las claves antiguas de la campaña no se modifican.
public static class Ajustes
{
    public const string ClaveIdioma = "Lhorta_Idioma";
    public const string ClaveGeneral = "Lhorta_VolumenGeneral";
    public const string ClaveMusica = "Lhorta_VolumenMusica";
    public const string ClaveEfectos = "Lhorta_VolumenEfectos";
    public const string ClaveAncho = "Lhorta_ResolucionAncho";
    public const string ClaveAlto = "Lhorta_ResolucionAlto";
    public const string ClavePantalla = "Lhorta_PantallaCompleta";
    public const string ClaveEscala = "Lhorta_EscalaResolucion";

    // Unity usa el nombre del producto para la carpeta de preferencias en Linux.
    // Importa una sola vez las claves de la campaña anterior, sin sobrescribir un guardado nuevo.
    public static void MigrarGuardadoAnterior()
    {
#if UNITY_STANDALONE_LINUX && !UNITY_EDITOR
        if (PlayerPrefs.HasKey("PuzleCultivos_OrdenMundos")) return;
        try
        {
            string config = System.Environment.GetEnvironmentVariable("XDG_CONFIG_HOME");
            if (string.IsNullOrEmpty(config))
            {
                string home = System.Environment.GetEnvironmentVariable("HOME");
                if (string.IsNullOrEmpty(home)) home = System.Environment.GetFolderPath(System.Environment.SpecialFolder.Personal);
                if (string.IsNullOrEmpty(home)) return;
                config = Path.Combine(home, ".config");
            }
            string carpeta = Path.Combine(config, "unity3d", "DefaultCompany", "tierra");
            string archivo = Path.Combine(carpeta, "prefs");
            if (!File.Exists(archivo)) archivo = Path.Combine(carpeta, "PlayerPrefs");
            if (!File.Exists(archivo)) return;
            string xml = File.ReadAllText(archivo);
            var entradas = Regex.Matches(xml, @"<pref\b([^>]*)>(.*?)</pref\s*>", RegexOptions.IgnoreCase | RegexOptions.Singleline);
            bool cambiado = false;
            foreach (Match entrada in entradas)
            {
                var nombre = Regex.Match(entrada.Groups[1].Value, @"\bname\s*=\s*[""']([^""']+)[""']", RegexOptions.IgnoreCase);
                var tipo = Regex.Match(entrada.Groups[1].Value, @"\btype\s*=\s*[""']([^""']+)[""']", RegexOptions.IgnoreCase);
                if (!nombre.Success || !tipo.Success) continue;
                string clave = Decodificar(nombre.Groups[1].Value);
                if (!clave.StartsWith("PuzleCultivos_", System.StringComparison.Ordinal) || PlayerPrefs.HasKey(clave)) continue;
                var atributo = Regex.Match(entrada.Groups[1].Value, @"\bvalue\s*=\s*[""']([^""']*)[""']", RegexOptions.IgnoreCase);
                string valor = Decodificar(atributo.Success ? atributo.Groups[1].Value : entrada.Groups[2].Value.Trim());
                int entero; float numero;
                if (tipo.Groups[1].Value == "int" && int.TryParse(valor, NumberStyles.Integer, CultureInfo.InvariantCulture, out entero))
                { PlayerPrefs.SetInt(clave, entero); cambiado = true; }
                else if (tipo.Groups[1].Value == "float" && float.TryParse(valor, NumberStyles.Float, CultureInfo.InvariantCulture, out numero))
                { PlayerPrefs.SetFloat(clave, numero); cambiado = true; }
                else if (tipo.Groups[1].Value == "string") { PlayerPrefs.SetString(clave, valor); cambiado = true; }
            }
            if (cambiado) PlayerPrefs.Save();
        }
        catch (System.Exception) { /* Un guardado antiguo inaccesible no impide abrir el juego. */ }
#endif
    }

#if UNITY_STANDALONE_LINUX && !UNITY_EDITOR
    static string Decodificar(string valor)
    {
        valor = Regex.Replace(valor, @"&#(x[0-9a-f]+|[0-9]+);", m =>
        {
            string n = m.Groups[1].Value; int numero;
            bool valido = n.StartsWith("x", System.StringComparison.OrdinalIgnoreCase)
                ? int.TryParse(n.Substring(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out numero)
                : int.TryParse(n, NumberStyles.Integer, CultureInfo.InvariantCulture, out numero);
            return valido && numero >= 0 && numero <= 0x10ffff && (numero < 0xd800 || numero > 0xdfff) ? char.ConvertFromUtf32(numero) : m.Value;
        }, RegexOptions.IgnoreCase);
        return valor.Replace("&lt;", "<").Replace("&gt;", ">").Replace("&quot;", "\"").Replace("&apos;", "'").Replace("&amp;", "&");
    }
#endif

    public const float GeneralInicial = 0.8f, MusicaInicial = 0.65f, EfectosInicial = 0.85f;
    static readonly float[] escalas = { 0.5f, 0.75f, 1f };
    static readonly List<Resolution> resoluciones = new List<Resolution>();
    static int indiceResolucion;
    static bool cargado;

    public static Idioma Idioma { get; private set; }
    public static float VolumenGeneral { get; private set; } = GeneralInicial;
    public static float VolumenMusica { get; private set; } = MusicaInicial;
    public static float VolumenEfectos { get; private set; } = EfectosInicial;
    public static bool PantallaCompleta { get; private set; } = true;
    public static float Escala { get; private set; } = 1f;
    public static int IndiceResolucion { get { if (!cargado) Cargar(); return indiceResolucion; } }
    public static int CantidadResoluciones { get { if (!cargado) Cargar(); return resoluciones.Count; } }
    public static Resolution ResolucionActual { get { if (!cargado) Cargar(); return resoluciones[indiceResolucion]; } }

    public static void Cargar()
    {
        Idioma = IdiomaValido(PlayerPrefs.GetInt(ClaveIdioma, (int)Idioma.Espanol));
        VolumenGeneral = Mathf.Clamp01(PlayerPrefs.GetFloat(ClaveGeneral, GeneralInicial));
        VolumenMusica = Mathf.Clamp01(PlayerPrefs.GetFloat(ClaveMusica, MusicaInicial));
        VolumenEfectos = Mathf.Clamp01(PlayerPrefs.GetFloat(ClaveEfectos, EfectosInicial));
        PantallaCompleta = PlayerPrefs.GetInt(ClavePantalla, Screen.fullScreen ? 1 : 0) == 1;
        Escala = Mathf.Clamp(PlayerPrefs.GetFloat(ClaveEscala, 1f), 0.5f, 1f);
        PrepararResoluciones();
        int ancho = PlayerPrefs.GetInt(ClaveAncho, 0), alto = PlayerPrefs.GetInt(ClaveAlto, 0);
        if (ancho > 0 && alto > 0) indiceResolucion = BuscarResolucion(ancho, alto);
        cargado = true;
        AplicarResolucion(false);
        AplicarEscala();
    }

    static Idioma IdiomaValido(int valor)
    {
        return valor == (int)Idioma.Valenciano ? Idioma.Valenciano : (valor == (int)Idioma.Ingles ? Idioma.Ingles : Idioma.Espanol);
    }

    static void PrepararResoluciones()
    {
        resoluciones.Clear();
        foreach (var r in Screen.resolutions) AgregarResolucion(r);
        AgregarResolucion(Screen.currentResolution);
        if (Screen.width > 0 && Screen.height > 0)
        {
            var actual = Screen.currentResolution;
            actual.width = Screen.width; actual.height = Screen.height;
            AgregarResolucion(actual);
        }
        if (resoluciones.Count == 0)
            AgregarResolucion(new Resolution { width = 1280, height = 720 });
        resoluciones.Sort((a, b) => a.width != b.width ? a.width.CompareTo(b.width) : a.height.CompareTo(b.height));
        indiceResolucion = BuscarResolucion(Screen.width, Screen.height);
    }

    static void AgregarResolucion(Resolution r)
    {
        if (r.width < 320 || r.height < 240) return;
        for (int i = 0; i < resoluciones.Count; i++)
        {
            if (resoluciones[i].width != r.width || resoluciones[i].height != r.height) continue;
            if (r.refreshRateRatio.value > resoluciones[i].refreshRateRatio.value) resoluciones[i] = r;
            return;
        }
        resoluciones.Add(r);
    }

    static int BuscarResolucion(int ancho, int alto)
    {
        for (int i = 0; i < resoluciones.Count; i++) if (resoluciones[i].width == ancho && resoluciones[i].height == alto) return i;
        int mejor = 0, distancia = int.MaxValue;
        for (int i = 0; i < resoluciones.Count; i++)
        {
            int d = Mathf.Abs(resoluciones[i].width - ancho) + Mathf.Abs(resoluciones[i].height - alto);
            if (d < distancia) { distancia = d; mejor = i; }
        }
        return mejor;
    }

    public static void CambiarIdioma(Idioma idioma)
    {
        Idioma = IdiomaValido((int)idioma);
        Guardar(false);
    }

    public static void CambiarVolumenGeneral(float valor) { VolumenGeneral = Mathf.Clamp01(valor); Guardar(false); }
    public static void CambiarVolumenMusica(float valor) { VolumenMusica = Mathf.Clamp01(valor); Guardar(false); }
    public static void CambiarVolumenEfectos(float valor) { VolumenEfectos = Mathf.Clamp01(valor); Guardar(false); }

    public static void CambiarResolucion(int direccion)
    {
        if (!cargado) Cargar();
        int siguiente = Mathf.Clamp(indiceResolucion + direccion, 0, resoluciones.Count - 1);
        if (siguiente == indiceResolucion) return;
        indiceResolucion = siguiente;
        AplicarResolucion(true);
        Guardar(false);
    }

    public static void CambiarPantallaCompleta(bool completa)
    {
        PantallaCompleta = completa;
        AplicarResolucion(true);
        Guardar(false);
    }

    public static void CambiarEscala(float valor)
    {
        Escala = Mathf.Clamp(valor, 0.5f, 1f);
        AplicarEscala();
        Guardar(false);
    }

    public static void SiguienteEscala(int direccion)
    {
        int mejor = 0;
        for (int i = 1; i < escalas.Length; i++) if (Mathf.Abs(escalas[i] - Escala) < Mathf.Abs(escalas[mejor] - Escala)) mejor = i;
        CambiarEscala(escalas[Mathf.Clamp(mejor + direccion, 0, escalas.Length - 1)]);
    }

    public static int IndiceEscala
    {
        get
        {
            int mejor = 0;
            for (int i = 1; i < escalas.Length; i++) if (Mathf.Abs(escalas[i] - Escala) < Mathf.Abs(escalas[mejor] - Escala)) mejor = i;
            return mejor;
        }
    }

    public static void Restablecer()
    {
        if (!cargado) Cargar();
        Idioma = Idioma.Espanol;
        VolumenGeneral = GeneralInicial; VolumenMusica = MusicaInicial; VolumenEfectos = EfectosInicial;
        PantallaCompleta = true; Escala = 1f;
        indiceResolucion = BuscarResolucion(Screen.currentResolution.width, Screen.currentResolution.height);
        AplicarResolucion(true);
        AplicarEscala();
        Guardar();
    }

    static void AplicarResolucion(bool forzar)
    {
        if (Application.isMobilePlatform || Application.isBatchMode || Application.isEditor || resoluciones.Count == 0) return;
        var r = resoluciones[indiceResolucion];
        if (!forzar && !PlayerPrefs.HasKey(ClaveAncho) && !PlayerPrefs.HasKey(ClaveAlto) && !PlayerPrefs.HasKey(ClavePantalla)) return;
        if (Screen.width == r.width && Screen.height == r.height && Screen.fullScreen == PantallaCompleta) return;
        var modo = PantallaCompleta ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
        if (r.refreshRateRatio.value > 0) Screen.SetResolution(r.width, r.height, modo, r.refreshRateRatio);
        else Screen.SetResolution(r.width, r.height, modo);
    }

    static void AplicarEscala()
    {
        var pipeline = QualitySettings.renderPipeline as UniversalRenderPipelineAsset;
        if (pipeline == null) pipeline = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (pipeline != null) pipeline.renderScale = Escala;
    }

    public static void Guardar(bool guardarDisco = true)
    {
        PlayerPrefs.SetInt(ClaveIdioma, (int)Idioma);
        PlayerPrefs.SetFloat(ClaveGeneral, VolumenGeneral);
        PlayerPrefs.SetFloat(ClaveMusica, VolumenMusica);
        PlayerPrefs.SetFloat(ClaveEfectos, VolumenEfectos);
        PlayerPrefs.SetInt(ClavePantalla, PantallaCompleta ? 1 : 0);
        PlayerPrefs.SetFloat(ClaveEscala, Escala);
        if (cargado && resoluciones.Count > 0)
        {
            var r = resoluciones[indiceResolucion];
            PlayerPrefs.SetInt(ClaveAncho, r.width); PlayerPrefs.SetInt(ClaveAlto, r.height);
        }
        if (guardarDisco) PlayerPrefs.Save();
    }
}
