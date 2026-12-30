using UnityEngine;

// Menú principal: navegación, paneles y animaciones.
public partial class Interfaz
{
    enum Pantalla { Ninguna, Principal, Ajustes }
    Pantalla pantalla = Pantalla.Ninguna;
    float tPantalla;

    // Animaciones del menú
    readonly System.Collections.Generic.Dictionary<string, float> hoverMenu = new System.Collections.Generic.Dictionary<string, float>();

    static readonly Color MenuOscuro = new Color(0.09f, 0.23f, 0.21f);
    static readonly Color MenuVerde = new Color(0.2f, 0.42f, 0.31f);
    static readonly Color MenuClaro = new Color(0.97f, 0.95f, 0.84f);
    static readonly Color MenuSuave = new Color(0.8f, 0.9f, 0.73f);
    static readonly Color MenuDorado = new Color(1f, 0.85f, 0.42f);

    // ------------------------------------------------------------------
    // Navegación
    // ------------------------------------------------------------------
    public void AbrirMenu()
    {
        pantalla = Pantalla.Principal;
        tPantalla = Time.time;
        victoria = false;
        selector = false;
        selectorDesdeMenu = false;
        tutorial = false;
        AudioJuego.Musica(PistaMusica.Menu);
    }

    public bool EnMenuPrincipal { get { return pantalla == Pantalla.Principal; } }

    public void CerrarMenus()
    {
        pantalla = Pantalla.Ninguna;
        victoria = false;
        selector = false;
        selectorDesdeMenu = false;
        tutorial = false;
    }

    void Jugar()
    {
        CerrarMenus();
        int continuar = gm.NivelParaContinuar();
        if (!gm.EnCampana || gm.NivelActual != continuar) gm.CargarNivel(continuar, true);
        AudioJuego.Musica(AudioJuego.ParaMundo(gm.MundoActual));
        // la primera vez en cada mundo se enseña el vídeo
        if (!gm.HayAguaColocada)
        {
            if (gm.NivelActual == Levels.PrimerNivel(gm.MundoActual)) AbrirTutorial(gm.MundoActual);
        }
    }

    void AbrirNivelesDesdeMenu()
    {
        CerrarMenus();
        AbrirSelector();
        selectorDesdeMenu = true;
        AudioJuego.Musica(PistaMusica.Menu);
    }

    void AlternarDesbloqueo()
    {
        bool activo = gm.AlternarDesbloqueo();
        Mostrar(activo ? Textos.T("msg.unlockAll", Levels.Todos.Length) : Textos.T("msg.unlockOff"));
    }

    public void CerrarJuego()
    {
        if (gm != null) gm.CancelarPulsacion();
        Ajustes.Guardar();
        PlayerPrefs.Save();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ------------------------------------------------------------------
    // Dibujo de las pantallas (se llama al final de OnGUI)
    // ------------------------------------------------------------------
    void DibujarPantallas()
    {
        if (pantalla == Pantalla.Ajustes) { PanelAjustes(); return; }
        if (pantalla == Pantalla.Principal) PantallaPrincipal();
    }

    // Panel centrado con animación de entrada. Devuelve el rectángulo y deja puesto GUI.matrix.
    Rect AbrirPanel(float w, float h, string titulo, out Matrix4x4 anterior)
    {
        float t = Time.time - tPantalla;
        Rect r = new Rect(sa.center.x - w / 2f, sa.center.y - h / 2f, w, h);
        float ajuste = Mathf.Min(1f, (sa.width - u * 0.3f) / w, (sa.height - u * 0.3f) / h);
        float s = Mathf.Max(0.01f, Ease.OutBack(t * 3f) * ajuste);
        anterior = GUI.matrix;
        GUIUtility.ScaleAroundPivot(new Vector2(s, s), r.center);
        CajaConSombra(r, Crema);
        if (titulo != null)
        {
            Rect cab = new Rect(r.x, r.y, r.width, u * 1.1f);
            Caja(cab, Tema.Cabecera);
            Texto(cab, titulo, u * 0.48f, Color.white);
        }
        return r;
    }

    // ------------------------------------------------------------------
    // Animaciones comunes del menú
    // ------------------------------------------------------------------
    static float Azar(int n) { return Mathf.Repeat(Mathf.Sin(n * 12.9898f) * 43758.5453f, 1f); }

    // Hojas que caen y chispas que suben detrás de los paneles del menú.
    void DibujarAmbiente(float alfa)
    {
        float t = Time.time;
        float W = Screen.width, H = Screen.height;
        Matrix4x4 anterior = GUI.matrix;
        for (int i = 0; i < 24; i++)
        {
            float a = Azar(i * 3 + 1), b = Azar(i * 3 + 2), c = Azar(i * 3 + 3);
            bool hoja = i % 3 != 0;
            float fase = Mathf.Repeat(t * (0.03f + 0.04f * b) + a, 1f);
            float tam = u * (hoja ? 0.3f + 0.3f * c : 0.16f + 0.16f * c);
            float x = (a * 1.1f - 0.05f) * W + Mathf.Sin(t * (0.5f + b) + i) * u * 0.7f;
            float y = hoja ? fase * (H + 2f * tam) - tam : (1f - fase) * (H + 2f * tam) - tam;
            Color col = hoja ? Color.Lerp(new Color(0.55f, 0.82f, 0.35f), new Color(1f, 0.72f, 0.3f), c) : new Color(1f, 0.93f, 0.55f);
            col.a = alfa * Mathf.Sin(fase * Mathf.PI) * (hoja ? 0.5f : 0.45f + 0.35f * Mathf.Abs(Mathf.Sin(t * 3f + i)));
            GUI.matrix = anterior;
            if (hoja) GUIUtility.RotateAroundPivot(Mathf.Sin(t * (0.7f + c) + i) * 55f + i * 37f, new Vector2(x, y));
            Icono(new Rect(x - tam / 2f, y - tam / 2f, tam, tam), hoja ? SpriteFactory.Hoja.texture : SpriteFactory.IcoChispa, col);
        }
        GUI.matrix = anterior;
    }

    // Valor de 0 a 1 que sube suavemente mientras el ratón está encima (no se usa en pantallas táctiles).
    float AnimHover(string clave, Rect r)
    {
        bool dentro = !Application.isMobilePlatform && !bloquearBarras && r.Contains(Event.current.mousePosition);
        float v;
        hoverMenu.TryGetValue(clave, out v);
        if (Event.current.type == EventType.Repaint)
        {
            v = Mathf.MoveTowards(v, dentro ? 1f : 0f, Time.unscaledDeltaTime * 7f);
            hoverMenu[clave] = v;
        }
        return v * v * (3f - 2f * v);
    }

    // ------------------------------------------------------------------
    // Menú principal
    // ------------------------------------------------------------------
    void PantallaPrincipal()
    {
        Velo(0.6f);
        DibujarAmbiente(Mathf.Clamp01((Time.time - tPantalla) * 2f));
        bool horizontal = sa.width >= sa.height * 1.15f && sa.width >= u * 12.5f;
        float w = Mathf.Min(sa.width - u * 0.4f, u * (horizontal ? 13.2f : 8.4f));
        float h = u * (horizontal ? 7.6f : 9.4f);
        Rect r = new Rect(sa.center.x - w / 2f, sa.center.y - h / 2f, w, h);
        float ajuste = Mathf.Min(1f, (sa.width - u * 0.3f) / w, (sa.height - u * 0.3f) / h);
        float s = Mathf.Max(0.01f, Ease.OutBack((Time.time - tPantalla) * 3f) * ajuste);
        Matrix4x4 prev = GUI.matrix;
        GUIUtility.ScaleAroundPivot(new Vector2(s, s), r.center);

        CajaConSombra(r, MenuOscuro);
        float m = u * 0.25f;
        Rect hero = horizontal ? new Rect(r.x + m, r.y + m, u * 4.6f, h - 2f * m)
            : new Rect(r.x + m, r.y + m, w - 2f * m, u * 2.35f);
        Rect acciones = horizontal ? new Rect(hero.xMax + m, r.y + m, r.xMax - m - hero.xMax - m, h - 2f * m)
            : new Rect(r.x + m, hero.yMax + m, w - 2f * m, r.yMax - m - hero.yMax - m);
        Caja(hero, MenuVerde);
        Caja(acciones, MenuClaro);
        DibujarHeroMenu(hero, horizontal);

        float hJugar = Mathf.Max(u * 1.3f, 48f);
        float hCompacto = Mathf.Max(u * 1f, 44f), hSalir = Mathf.Max(u * 0.8f, 44f);
        float gap = u * 0.2f, altoKicker = u * 0.3f;
        float contenido = altoKicker + u * 0.2f + hJugar + hCompacto * 2f + hSalir + gap * 3f;
        float x = acciones.x + u * 0.28f, ancho = acciones.width - u * 0.56f;
        float y = acciones.y + Mathf.Max(u * 0.15f, (acciones.height - contenido) / 2f);
        Texto(new Rect(x, y, ancho, altoKicker), Textos.T("menu.choose"), u * 0.25f, MenuVerde, TextAnchor.MiddleLeft, true, false);
        y += altoKicker + u * 0.2f;

        int n = gm.NivelParaContinuar();
        string continuar = Textos.T("menu.continue", Levels.Todos[n].mundo + 1, Levels.NumeroEnMundo(n));
        if (BotonMenu(new Rect(x, y, ancho, hJugar), Amarillo, SpriteFactory.IcoFlecha, Textos.T("menu.play"), continuar, MarronTexto, u * 0.39f, 0, true)) Jugar();
        y += hJugar + gap;
        if (BotonMenu(new Rect(x, y, ancho, hCompacto), new Color(0.89f, 0.92f, 0.78f), SpriteFactory.IcoNiveles, Textos.T("menu.levels"), Textos.T("menu.levelsHint"), MarronTexto, u * 0.33f, 1)) AbrirNivelesDesdeMenu();
        y += hCompacto + gap;
        if (BotonMenu(new Rect(x, y, ancho, hCompacto), new Color(0.89f, 0.92f, 0.78f), SpriteFactory.IcoAjustes, Textos.T("menu.settings"), Textos.T("menu.settingsHint"), MarronTexto, u * 0.33f, 2)) AbrirAjustes();
        y += hCompacto + gap;
        if (BotonMenu(new Rect(x, y, ancho, hSalir), new Color(0.93f, 0.74f, 0.65f), SpriteFactory.IcoSalir, Textos.T("menu.exit"), null, new Color(0.4f, 0.18f, 0.13f), u * 0.3f, 3)) CerrarJuego();

        GUI.matrix = prev;
    }

    // El menú ya no muestra el emblema redondo: solo el nombre, el lema y los cultivos.
    void DibujarHeroMenu(Rect r, bool horizontal)
    {
        float margen = u * 0.3f;
        if (horizontal)
        {
            Color kicker = new Color(MenuDorado.r, MenuDorado.g, MenuDorado.b, 0.75f + 0.25f * Mathf.Sin(Time.time * 2.2f));
            Texto(new Rect(r.x + margen, r.y + u * 0.9f, r.width - 2f * margen, u * 0.3f), Textos.T("menu.kicker"), u * 0.22f, kicker, TextAnchor.MiddleCenter, true, false);
            DibujarNombreLogo(new Rect(r.x + margen, r.y + u * 1.4f, r.width - 2f * margen, u * 0.85f), u * 0.76f, TextAnchor.MiddleCenter);
            Texto(new Rect(r.x + margen, r.y + u * 2.4f, r.width - 2f * margen, u * 0.7f), Textos.T("menu.tagline"), u * 0.27f, MenuSuave, TextAnchor.MiddleCenter, false, false);
            DibujarCultivosMenu(r.center.x, r.y + u * 5.6f, u * 1.2f, u * 1.3f);
            Texto(new Rect(r.x + margen, r.yMax - u * 0.85f, r.width - 2f * margen, u * 0.4f), Textos.T("menu.stats"), u * 0.26f, MenuDorado, TextAnchor.MiddleCenter, true, false);
        }
        else
        {
            float x = r.x + margen, ancho = Mathf.Max(1f, r.width - 2f * margen);
            DibujarNombreLogo(new Rect(x, r.y + u * 0.3f, ancho, u * 0.72f), u * 0.64f, TextAnchor.MiddleCenter);
            Texto(new Rect(x, r.y + u * 0.95f, ancho, u * 0.55f), Textos.T("menu.tagline"), u * 0.25f, MenuSuave, TextAnchor.MiddleCenter, false, false);
            DibujarCultivosMenu(r.center.x, r.y + u * 2.13f, u * 0.48f, u * 0.62f);
        }
    }

    void DibujarCultivosMenu(float centro, float baseY, float tam, float distancia)
    {
        for (int i = 0; i < 3; i++)
        {
            float salto = Mathf.Abs(Mathf.Sin(Time.time * 2.8f + i * 0.9f)) * u * 0.08f;
            float lado = i == 1 ? tam * 1.14f : tam;
            float cx = centro + (i - 1) * distancia;
            Texture ico = i == 1 ? SpriteFactory.IcoCubo : (i == 0 ? SpriteFactory.Maduro.texture : SpriteFactory.Girasol.texture);
            Icono(new Rect(cx - lado / 2f, baseY - lado - salto, lado, lado), ico, Color.white);
        }
    }

    // Ajustar el nombre a una sola línea evita recortes en pantallas estrechas.
    void DibujarNombreLogo(Rect r, float tam, TextAnchor alineacion)
    {
        bool ajusteAnterior = sTexto.wordWrap;
        sTexto.wordWrap = false;
        sTexto.fontStyle = FontStyle.Bold;
        sTexto.fontSize = Mathf.Max(8, Mathf.RoundToInt(tam));
        float ancho = sTexto.CalcSize(new GUIContent(Textos.NombreJuego)).x;
        if (ancho > r.width) tam *= r.width / ancho;
        Texto(r, Textos.NombreJuego, tam, MenuClaro, alineacion, true, true);
        sTexto.wordWrap = ajusteAnterior;
    }

    // Botón grande del menú principal: entra deslizándose con rebote (uno detrás de otro según
    // su orden), se eleva y se ilumina al pasar el ratón y, si se destaca, tiene un halo que late.
    bool BotonMenu(Rect r, Color fondo, Texture icono, string titulo, string detalle, Color texto, float tam, int orden, bool destacar = false)
    {
        float entrada = Ease.OutBack((Time.time - tPantalla - 0.12f - orden * 0.07f) * 3.2f);
        if (entrada <= 0.001f) return false;
        float hover = AnimHover(titulo, r);
        r.x += (1f - entrada) * u * 0.9f;
        r.y -= hover * u * 0.05f;
        r = Escalar(r, 1f + 0.02f * hover);
        if (destacar && entrada >= 0.99f)
        {
            float latido = 0.5f + 0.5f * Mathf.Sin(Time.time * 3f);
            float halo = u * (0.06f + 0.06f * latido);
            Caja(new Rect(r.x - halo, r.y - halo, r.width + 2f * halo, r.height + 2f * halo), new Color(1f, 0.85f, 0.35f, 0.18f + 0.22f * latido));
        }
        bool pulsado = Boton(r, Color.Lerp(fondo, Color.white, 0.18f * hover), null, null, texto);
        float lado = Mathf.Min(r.height * 0.62f, u * 0.7f);
        float x = r.x + u * 0.2f + hover * u * 0.08f;
        Icono(new Rect(x, r.center.y - lado / 2f, lado, lado), icono, texto);
        x += lado + u * 0.18f;
        float ancho = r.xMax - u * 0.2f - x;
        if (detalle == null)
            Texto(new Rect(x, r.y, ancho, r.height), titulo, Mathf.Max(tam, 13f), texto, TextAnchor.MiddleLeft, true, false);
        else
        {
            Texto(new Rect(x, r.y + r.height * 0.1f, ancho, r.height * 0.43f), titulo, Mathf.Max(tam, 13f), texto, TextAnchor.MiddleLeft, true, false);
            Texto(new Rect(x, r.y + r.height * 0.55f, ancho, r.height * 0.35f), detalle, Mathf.Max(u * 0.22f, 10f), texto, TextAnchor.MiddleLeft, false, false);
        }
        return pulsado;
    }
}
