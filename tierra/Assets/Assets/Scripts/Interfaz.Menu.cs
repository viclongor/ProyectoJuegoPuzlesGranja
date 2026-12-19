using UnityEngine;

// Menú principal, pantallas del modo Supervivencia LAN (crear sala, unirse, sala de espera,
// final) y el marcador de la partida (tiempo, puntos y jugadores).
public partial class Interfaz
{
    public Supervivencia sup;

    enum Pantalla { Ninguna, Principal, Online, Ajustes }
    Pantalla pantalla = Pantalla.Ninguna;
    float tPantalla;
    string nombreJugador, codigoSala = "";
    bool modoLan;   // pantalla de multijugador: false = online (Internet), true = LAN (misma red)
    GUIStyle sCampo;

    // Campos de texto del modo online (nombres para el foco de teclado)
    const string CampoNombre = "CampoNombre", CampoCodigo = "CampoCodigo";
    bool enfocarNombre, unirsePorTeclado;

    // Animaciones del menú
    readonly System.Collections.Generic.Dictionary<string, float> hoverMenu = new System.Collections.Generic.Dictionary<string, float>();
    readonly System.Collections.Generic.Dictionary<ulong, float> aparicionJugador = new System.Collections.Generic.Dictionary<ulong, float>();
    float altoSalaMostrado;

    static readonly Color RojoVida = new Color(0.85f, 0.2f, 0.2f);
    static readonly Color VerdeOk = new Color(0.25f, 0.6f, 0.2f);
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

    public void AbrirOnline()
    {
        pantalla = Pantalla.Online;
        tPantalla = Time.time;
        AudioJuego.Musica(PistaMusica.Online);
        if (nombreJugador == null)
        {
            nombreJugador = PlayerPrefs.GetString("PuzleCultivos_Nombre", "");
            modoLan = PlayerPrefs.GetInt("PuzleCultivos_ModoLan", 0) == 1;
        }
        enfocarNombre = !Application.isMobilePlatform;
        unirsePorTeclado = false;
        aparicionJugador.Clear();
        altoSalaMostrado = 0f;
    }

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
        if (gm.Modo != ModoJuego.Normal || gm.NivelActual != continuar) gm.CargarNivel(continuar, true);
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
        if (sup != null) sup.Salir();
        if (gm != null) gm.CancelarPulsacion();
        Ajustes.Guardar();
        PlayerPrefs.Save();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void SalirDeSupervivencia()
    {
        sup.Salir();
        AbrirMenu();
        gm.VolverModoNormal();
    }

    // ------------------------------------------------------------------
    // Dibujo de las pantallas (se llama al final de OnGUI)
    // ------------------------------------------------------------------
    void DibujarPantallas()
    {
        if (pantalla == Pantalla.Ajustes) { PanelAjustes(); return; }
        if (sup != null && sup.Estado == EstadoOnline.Fin && pantalla == Pantalla.Ninguna) { PantallaFinal(); return; }
        if (pantalla == Pantalla.Principal) PantallaPrincipal();
        else if (pantalla == Pantalla.Online)
        {
            if (sup.Estado == EstadoOnline.Sala) PantallaSala();
            else PantallaOnline();
        }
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

    // Campo de texto con cursor visible, marco que indica el foco y texto de ejemplo cuando está vacío.
    void Campo(Rect r, ref string valor, int maximo, bool mayusculas, string control, string ejemplo)
    {
        if (sCampo == null)
        {
            sCampo = new GUIStyle(GUI.skin.textField);
            sCampo.normal.background = SpriteFactory.TexRedondo;
            sCampo.focused.background = SpriteFactory.TexRedondo;
            sCampo.hover.background = SpriteFactory.TexRedondo;
            sCampo.border = new RectOffset(20, 20, 20, 20);
            sCampo.alignment = TextAnchor.MiddleCenter;
            sCampo.normal.textColor = MarronTexto;
            sCampo.focused.textColor = MarronTexto;
            sCampo.hover.textColor = MarronTexto;
            sCampo.padding = new RectOffset(12, 12, 4, 4);
        }
        // El cursor de IMGUI es blanco por defecto y no se veía sobre el fondo crema.
        GUI.skin.settings.cursorColor = MarronTexto;
        GUI.skin.settings.cursorFlashSpeed = 1.2f;
        GUI.skin.settings.selectionColor = new Color(1f, 0.78f, 0.25f, 0.55f);
        sCampo.fontSize = Mathf.RoundToInt(u * 0.42f);

        bool foco = GUI.GetNameOfFocusedControl() == control;
        bool encima = !Application.isMobilePlatform && r.Contains(Event.current.mousePosition);
        float pulso = 0.5f + 0.5f * Mathf.Sin(Time.time * 4f);
        if (foco)
        {
            // halo dorado que late y borde verde: se ve claramente dónde se escribe
            float halo = u * (0.1f + 0.04f * pulso);
            Caja(new Rect(r.x - halo, r.y - halo, r.width + 2f * halo, r.height + 2f * halo), new Color(1f, 0.8f, 0.3f, 0.3f + 0.25f * pulso));
            Caja(new Rect(r.x - 4, r.y - 4, r.width + 8, r.height + 8), new Color(0.25f, 0.55f, 0.2f));
        }
        else
            Caja(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), encima ? new Color(0.72f, 0.55f, 0.35f) : new Color(0.55f, 0.42f, 0.3f));

        Color fondoAnterior = GUI.backgroundColor;
        GUI.backgroundColor = foco ? Color.white : (encima ? new Color(0.98f, 0.96f, 0.92f) : new Color(0.92f, 0.89f, 0.82f));
        GUI.SetNextControlName(control);
        string nuevo = GUI.TextField(r, valor ?? "", maximo, sCampo);
        GUI.backgroundColor = fondoAnterior;
        if (mayusculas) nuevo = nuevo.ToUpperInvariant();
        valor = nuevo;

        if (string.IsNullOrEmpty(valor) && !foco && ejemplo != null)
            Texto(r, ejemplo, u * 0.3f, new Color(MarronTexto.r, MarronTexto.g, MarronTexto.b, 0.4f), TextAnchor.MiddleCenter, false, false);
    }

    // Tab cambia de campo; Intro en el nombre pasa al código y en el código se une a la sala.
    bool TecladoCampos(Event e)
    {
        if (pantalla != Pantalla.Online || sup == null || sup.Estado != EstadoOnline.Inactivo) return false;
        string foco = GUI.GetNameOfFocusedControl();
        if (e.keyCode == KeyCode.Tab || e.character == '\t')
        {
            if (e.keyCode == KeyCode.Tab) GUI.FocusControl(foco == CampoNombre ? CampoCodigo : CampoNombre);
            e.Use();
            return true;
        }
        if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter || e.character == '\n')
        {
            if (e.keyCode != KeyCode.None)
            {
                if (foco == CampoNombre) GUI.FocusControl(CampoCodigo);
                else if (foco == CampoCodigo) unirsePorTeclado = true;
            }
            e.Use();
            return true;
        }
        return false;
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

    // Puntos suspensivos animados: ".", "..", "..." y vuelta a empezar, uno cada segundo.
    // El texto se mide con los tres puntos para que no se desplace al cambiar.
    void TextoConPuntos(Rect r, string texto, float tam, Color c, bool negrita)
    {
        int puntos = 1 + Mathf.FloorToInt(Mathf.Max(0f, Time.time - tPantalla)) % 3;
        sTexto.fontSize = Mathf.Max(8, Mathf.RoundToInt(tam));
        sTexto.fontStyle = negrita ? FontStyle.Bold : FontStyle.Normal;
        float ancho = sTexto.CalcSize(new GUIContent(texto + "...")).x;
        Rect rt = new Rect(r.center.x - ancho / 2f, r.y, ancho + tam, r.height);
        Texto(rt, texto + new string('.', puntos), tam, c, TextAnchor.MiddleLeft, negrita, false);
    }

    // Recorta un texto con "…" para que quepa en una línea del ancho indicado.
    string Recortar(string texto, float ancho, float tam, bool negrita)
    {
        if (string.IsNullOrEmpty(texto) || ancho <= 0f) return texto;
        sTexto.fontSize = Mathf.Max(8, Mathf.RoundToInt(tam));
        sTexto.fontStyle = negrita ? FontStyle.Bold : FontStyle.Normal;
        if (sTexto.CalcSize(new GUIContent(texto)).x <= ancho) return texto;
        for (int n = texto.Length - 1; n > 0; n--)
        {
            string corto = texto.Substring(0, n).TrimEnd() + "…";
            if (sTexto.CalcSize(new GUIContent(corto)).x <= ancho) return corto;
        }
        return "…";
    }

    float AparicionJugador(ulong id)
    {
        float t0;
        if (!aparicionJugador.TryGetValue(id, out t0)) { t0 = Time.time; aparicionJugador[id] = t0; }
        return Ease.OutBack((Time.time - t0) * 4f);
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
        float h = u * (horizontal ? 8.4f : 10.8f);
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

        float hJugar = Mathf.Max(u * 1.08f, 48f), hLan = Mathf.Max(u * 1f, 48f);
        float hCompacto = Mathf.Max(u * 0.82f, 44f), hSalir = Mathf.Max(u * 0.68f, 44f);
        float gap = u * 0.15f, altoKicker = u * 0.3f;
        float contenido = altoKicker + u * 0.2f + hJugar + hLan + hCompacto * 2f + hSalir + gap * 4f;
        float x = acciones.x + u * 0.28f, ancho = acciones.width - u * 0.56f;
        float y = acciones.y + Mathf.Max(u * 0.15f, (acciones.height - contenido) / 2f);
        Texto(new Rect(x, y, ancho, altoKicker), Textos.T("menu.choose"), u * 0.25f, MenuVerde, TextAnchor.MiddleLeft, true, false);
        y += altoKicker + u * 0.2f;

        int n = gm.NivelParaContinuar();
        string continuar = Textos.T("menu.continue", Levels.Todos[n].mundo + 1, Levels.NumeroEnMundo(n));
        if (BotonMenu(new Rect(x, y, ancho, hJugar), Amarillo, SpriteFactory.IcoFlecha, Textos.T("menu.play"), continuar, MarronTexto, u * 0.39f, 0, true)) Jugar();
        y += hJugar + gap;
        if (BotonMenu(new Rect(x, y, ancho, hLan), MenuSuave, SpriteFactory.IcoCorazon, Textos.T("menu.online"), Textos.T("menu.onlineHint", Supervivencia.MaxJugadores), MarronTexto, u * 0.34f, 1)) AbrirOnline();
        y += hLan + gap;
        if (BotonMenu(new Rect(x, y, ancho, hCompacto), new Color(0.89f, 0.92f, 0.78f), SpriteFactory.IcoNiveles, Textos.T("menu.levels"), Textos.T("menu.levelsHint"), MarronTexto, u * 0.31f, 2)) AbrirNivelesDesdeMenu();
        y += hCompacto + gap;
        if (BotonMenu(new Rect(x, y, ancho, hCompacto), new Color(0.89f, 0.92f, 0.78f), SpriteFactory.IcoAjustes, Textos.T("menu.settings"), Textos.T("menu.settingsHint"), MarronTexto, u * 0.31f, 3)) AbrirAjustes();
        y += hCompacto + gap;
        if (BotonMenu(new Rect(x, y, ancho, hSalir), new Color(0.93f, 0.74f, 0.65f), SpriteFactory.IcoSalir, Textos.T("menu.exit"), null, new Color(0.4f, 0.18f, 0.13f), u * 0.3f, 4)) CerrarJuego();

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

    void BotonAjustesPanel(Rect r)
    {
        float lado = Mathf.Max(28f, u * 0.6f), margen = u * 0.15f;
        if (Boton(new Rect(r.xMax - lado - margen, r.y + (u * 1.1f - lado) / 2f, lado, lado), Crema, SpriteFactory.IcoAjustes, null, MarronTexto)) AbrirAjustes();
    }

    // ------------------------------------------------------------------
    // Crear o unirse a una sala
    // ------------------------------------------------------------------
    void PantallaOnline()
    {
        Velo(0.5f);
        DibujarAmbiente(Mathf.Clamp01((Time.time - tPantalla) * 2f));
        if (aparicionJugador.Count > 0) aparicionJugador.Clear();
        float w = Mathf.Min(sa.width - u * 0.6f, u * 8.4f);
        float h = u * 11.3f;
        Matrix4x4 prev;
        Rect r = AbrirPanel(w, h, Textos.T("online.title"), out prev);
        BotonAjustesPanel(r);
        float x = r.x + u * 0.5f, ancho = r.width - u * 1f;
        float y = r.y + u * 1.35f;

        if (!sup.Disponible)
        {
            Texto(new Rect(x, y, ancho, u * 5.6f),
                Textos.T("online.unavailable"),
                u * 0.32f, MarronTexto, TextAnchor.MiddleCenter, false, false);
            if (Boton(new Rect(r.center.x - u * 1.8f, r.yMax - u * 1.5f, u * 3.6f, u * 1.15f), Crema, SpriteFactory.IcoCasa, Textos.T("common.back"), MarronTexto))
                AbrirMenu();
            GUI.matrix = prev;
            return;
        }

        if (sup.Estado == EstadoOnline.Conectando)
        {
            int puntos = 1 + (int)(Time.time * 3f) % 3;
            Texto(new Rect(x, y + u * 2.5f, ancho, u * 1f), Textos.T("online.connecting") + new string('.', puntos), u * 0.5f, MarronTexto,
                TextAnchor.MiddleCenter, true, false);
            float giro = Time.time * 4f;
            for (int i = 0; i < 8; i++)
            {
                float a = giro + i * Mathf.PI / 4f;
                float t = u * (0.12f + 0.06f * i / 8f);
                Vector2 c = new Vector2(r.center.x + Mathf.Cos(a) * u * 0.6f, y + u * 4.6f + Mathf.Sin(a) * u * 0.6f);
                Icono(new Rect(c.x - t, c.y - t, 2f * t, 2f * t), SpriteFactory.Circulo.texture, new Color(0.33f, 0.6f, 0.25f, i / 8f));
            }
            if (Boton(new Rect(r.center.x - u * 1.8f, r.yMax - u * 1.45f, u * 3.6f, u * 1.15f), Crema, SpriteFactory.IcoCasa, Textos.T("common.cancel"), MarronTexto))
                sup.Salir();
            GUI.matrix = prev;
            return;
        }

        // Dos opciones: Online (por Internet, con Unity Relay) o LAN (misma red, sin Internet).
        float wPestana = (ancho - u * 0.2f) / 2f;
        for (int i = 0; i < 2; i++)
        {
            bool lan = i == 1;
            bool activa = modoLan == lan;
            Rect pestana = new Rect(x + i * (wPestana + u * 0.2f), y, wPestana, u * 0.95f);
            if (Boton(pestana, activa ? Amarillo : Crema, null, null, MarronTexto) && !activa)
            {
                modoLan = lan;
                PlayerPrefs.SetInt("PuzleCultivos_ModoLan", lan ? 1 : 0);
                sup.Salir();   // borra el error del otro modo
            }
            Texto(new Rect(pestana.x, pestana.y + u * 0.05f, pestana.width, u * 0.5f), Textos.T(lan ? "online.modeLan" : "online.modeOnline"),
                u * 0.32f, MarronTexto, TextAnchor.MiddleCenter, true, false);
            Texto(new Rect(pestana.x, pestana.y + u * 0.5f, pestana.width, u * 0.35f), Textos.T(lan ? "online.modeLanHint" : "online.modeOnlineHint"),
                u * 0.2f, new Color(MarronTexto.r, MarronTexto.g, MarronTexto.b, activa ? 0.9f : 0.6f), TextAnchor.MiddleCenter, false, false);
        }
        y += u * 1.15f;

        string foco = GUI.GetNameOfFocusedControl();
        Texto(new Rect(x, y, ancho, u * 0.5f), Textos.T("online.name"), u * 0.3f, foco == CampoNombre ? MenuVerde : MarronTexto, TextAnchor.MiddleLeft, true, false);
        y += u * 0.55f;
        Campo(new Rect(x, y, ancho, u * 0.9f), ref nombreJugador, 12, false, CampoNombre, Textos.T("online.namePlaceholder"));
        if (enfocarNombre && Event.current.type == EventType.Repaint)
        {
            enfocarNombre = false;
            if (string.IsNullOrEmpty(nombreJugador)) GUI.FocusControl(CampoNombre);
        }
        y += u * 1.2f;

        bool hayNombre = !string.IsNullOrEmpty(nombreJugador) && nombreJugador.Trim().Length > 0;
        if (Boton(new Rect(x, y, ancho, u * 1.2f), Amarillo, SpriteFactory.IcoCorazon, Textos.T("online.create"), MarronTexto, hayNombre))
        {
            PlayerPrefs.SetString("PuzleCultivos_Nombre", nombreJugador);
            GUIUtility.keyboardControl = 0;
            sup.CrearSala(nombreJugador, modoLan);
        }
        y += u * 1.5f;

        Texto(new Rect(x, y, ancho, u * 0.5f), Textos.T(modoLan ? "online.codePromptLan" : "online.codePrompt"), u * 0.28f, foco == CampoCodigo ? MenuVerde : MarronTexto, TextAnchor.MiddleCenter, foco == CampoCodigo, false);
        y += u * 0.6f;
        float wCampo = ancho - u * 2.9f;
        Campo(new Rect(x, y + u * 0.15f, wCampo, u * 0.9f), ref codigoSala, 15, true, CampoCodigo, Textos.T(modoLan ? "online.codePlaceholderLan" : "online.codePlaceholder"));
        bool hayCodigo = !string.IsNullOrEmpty(codigoSala) && codigoSala.Trim().Length > 0;
        bool unirseTeclado = unirsePorTeclado;
        unirsePorTeclado = false;
        if (Boton(new Rect(x + wCampo + u * 0.2f, y, u * 2.7f, u * 1.2f), Crema, SpriteFactory.IcoFlecha, Textos.T("online.join"), MarronTexto,
                hayNombre && hayCodigo) || (unirseTeclado && hayNombre && hayCodigo))
        {
            PlayerPrefs.SetString("PuzleCultivos_Nombre", nombreJugador);
            GUIUtility.keyboardControl = 0;
            sup.Unirse(codigoSala, nombreJugador, modoLan);
        }
        y += u * 1.45f;

        if (string.IsNullOrEmpty(sup.Error))
        {
            string ayuda = Textos.T(hayNombre ? (modoLan ? "online.helpLan" : "online.help") : "online.nameHelp");
            Texto(new Rect(x, y, ancho, u * 0.6f), ayuda, u * 0.27f, MarronTexto, TextAnchor.MiddleCenter, false, false);
        }
        else
            Texto(new Rect(x, y, ancho, u * 1.6f), sup.Error, u * 0.26f, RojoVida, TextAnchor.UpperCenter, true, false);

        if (Boton(new Rect(r.center.x - u * 1.8f, r.yMax - u * 1.45f, u * 3.6f, u * 1.15f), Crema, SpriteFactory.IcoCasa, Textos.T("common.back"), MarronTexto))
        {
            GUIUtility.keyboardControl = 0;
            AbrirMenu();
        }
        GUI.matrix = prev;
    }

    // ------------------------------------------------------------------
    // Sala de espera
    // ------------------------------------------------------------------
    void PantallaSala()
    {
        Velo(0.5f);
        DibujarAmbiente(1f);
        float w = Mathf.Min(sa.width - u * 0.6f, u * 8.4f);
        float x0 = u * 0.5f, ancho = w - u * 1f;

        // Lista de jugadores en una o dos columnas; solo queda un hueco libre a la vista
        // ("Esperando jugador...") para que una sala de 20 no ocupe toda la pantalla.
        int n = sup.Jugadores.Count;
        bool llena = n >= Supervivencia.MaxJugadores;
        int huecos = n + (llena ? 0 : 1);
        int cols = ancho >= u * 6.5f ? 2 : 1;
        int filas = Mathf.Max(2, (huecos + cols - 1) / cols);
        float altoFila = u * 0.62f, pasoFila = u * 0.72f;
        float objetivo = u * 7.75f + filas * pasoFila;
        if (altoSalaMostrado <= 0f) altoSalaMostrado = objetivo;
        else if (Event.current.type == EventType.Repaint)
            altoSalaMostrado = Mathf.Lerp(altoSalaMostrado, objetivo, 1f - Mathf.Exp(-10f * Time.unscaledDeltaTime));
        float h = altoSalaMostrado;

        Matrix4x4 prev;
        Rect r = AbrirPanel(w, h, Textos.T(sup.EsLan ? "online.roomTitleLan" : "online.roomTitle"), out prev);
        BotonAjustesPanel(r);
        float x = r.x + x0;
        float y = r.y + u * 1.3f;

        Texto(new Rect(x, y, ancho, u * 0.4f), Textos.T("online.code"), u * 0.28f, MarronTexto, TextAnchor.MiddleCenter, false, false);
        y += u * 0.4f;
        string codigo = string.IsNullOrEmpty(sup.Codigo) ? "..." : sup.Codigo;
        Rect rc = new Rect(x + u * 0.4f, y, ancho - u * 0.8f, u * 1f);
        Caja(rc, new Color(0.2f, 0.14f, 0.08f));
        // brillo que recorre el código de vez en cuando
        float barrido = Mathf.Repeat(Time.time * 0.45f, 1.6f) - 0.3f;
        if (barrido > 0f && barrido < 1f)
            Caja(new Rect(rc.x + rc.width * barrido - u * 0.3f, rc.y + u * 0.08f, u * 0.6f, rc.height - u * 0.16f),
                new Color(1f, 0.9f, 0.5f, 0.12f * Mathf.Sin(barrido * Mathf.PI)));
        Texto(rc, string.Join(" ", System.Array.ConvertAll(codigo.ToCharArray(), c => c.ToString())), u * 0.6f, new Color(1f, 0.88f, 0.4f));
        y += u * 1.08f;
        string info;
        if (sup.EsLan)
        {
            string ip = string.IsNullOrEmpty(sup.Direccion) ? "..." : sup.Direccion;
            info = "IP: " + ip + " · UDP " + RedLan.Puerto;
            if (RedLan.EsLoopback(sup.Direccion)) info += Textos.T("online.loopback");
        }
        else info = Textos.T("online.shareCode");
        Texto(new Rect(x, y, ancho, u * 0.35f), info, u * 0.25f, MarronTexto, TextAnchor.MiddleCenter, false, false);
        y += u * 0.42f;

        bool otra = sup.EsLan && sup.EsAnfitrion && sup.TieneVariasDirecciones;
        int botones = sup.EsLan ? (otra ? 3 : 2) : 1;
        float bw = (ancho - (botones - 1) * u * 0.15f) / botones;
        for (int i = 0; i < botones; i++)
        {
            Rect boton = new Rect(x + i * (bw + u * 0.15f), y, bw, u * 0.75f);
            if (Boton(boton, Crema, null, null, MarronTexto))
            {
                if (i == 0) { GUIUtility.systemCopyBuffer = sup.Codigo; Mostrar(Textos.T("online.copiedCode")); }
                else if (i == 1) { GUIUtility.systemCopyBuffer = sup.Direccion; Mostrar(Textos.T("online.copiedIP")); }
                else sup.SiguienteDireccion();
            }
            Texto(boton, Textos.T(i == 0 ? "online.copyCode" : (i == 1 ? "online.copyIP" : "online.otherIP")), u * 0.26f,
                MarronTexto, TextAnchor.MiddleCenter, true, false);
        }
        y += u * 0.95f;

        Texto(new Rect(x, y, ancho, u * 0.5f), Textos.T("online.players", n, Supervivencia.MaxJugadores),
            u * 0.32f, MarronTexto, TextAnchor.MiddleLeft, true, false);
        // barra de ocupación de la sala
        Rect ocup = new Rect(x + ancho * 0.55f, y + u * 0.17f, ancho * 0.45f, u * 0.16f);
        Caja(ocup, new Color(0f, 0f, 0f, 0.12f), sPildora);
        float lleno = Mathf.Clamp01((float)n / Supervivencia.MaxJugadores);
        if (lleno > 0f) Caja(new Rect(ocup.x, ocup.y, Mathf.Max(ocup.height, ocup.width * lleno), ocup.height), new Color(0.4f, 0.7f, 0.3f), sPildora);
        y += u * 0.55f;

        float gapCol = u * 0.15f;
        float colW = (ancho - (cols - 1) * gapCol) / cols;
        float bordeLista = r.yMax - u * 2.85f;   // no pisar el botón de empezar mientras el panel crece
        for (int i = 0; i < huecos; i++)
        {
            Rect fila = new Rect(x + (i % cols) * (colW + gapCol), y + (i / cols) * pasoFila, colW, altoFila);
            if (fila.yMax > bordeLista + u * 0.05f) break;
            if (i < n)
            {
                var j = sup.Jugadores[i];
                bool yo = j.id == sup.MiId;
                float k = AparicionJugador(j.id);
                Rect rf = Escalar(fila, Mathf.Max(0.01f, k));
                Caja(rf, yo ? new Color(1f, 0.85f, 0.45f) : new Color(0.9f, 0.85f, 0.72f));
                float ico = rf.height * 0.72f;
                Icono(new Rect(rf.x + u * 0.1f, rf.center.y - ico / 2f, ico, ico), SpriteFactory.IcoCorazon, Color.white);
                string etiqueta = (j.id == 0 ? Textos.T("online.host") : "") + (yo ? Textos.T("online.you") : "");
                etiqueta = etiqueta.Replace("·", "").Replace("(", "").Replace(")", "").Trim();
                float tamEtiqueta = u * 0.2f * k, tamNombre = u * 0.3f * k;
                float anchoEtiqueta = 0f;
                if (etiqueta.Length > 0)
                {
                    sTexto.fontSize = Mathf.Max(8, Mathf.RoundToInt(tamEtiqueta));
                    sTexto.fontStyle = FontStyle.Normal;
                    anchoEtiqueta = sTexto.CalcSize(new GUIContent(etiqueta)).x + u * 0.1f;
                    Texto(new Rect(rf.xMax - anchoEtiqueta - u * 0.08f, rf.y, anchoEtiqueta, rf.height), etiqueta, tamEtiqueta,
                        new Color(MarronTexto.r, MarronTexto.g, MarronTexto.b, 0.75f), TextAnchor.MiddleRight, false, false);
                }
                float xn = rf.x + u * 0.2f + ico, wn = rf.xMax - xn - anchoEtiqueta - u * 0.12f;
                Texto(new Rect(xn, rf.y, wn, rf.height), Recortar(j.nombre, wn, tamNombre, true), tamNombre,
                    MarronTexto, TextAnchor.MiddleLeft, true, false);
            }
            else
            {
                float latido = 0.5f + 0.5f * Mathf.Sin(Time.time * 2f);
                Caja(fila, new Color(0f, 0f, 0f, 0.05f + 0.04f * latido));
                TextoConPuntos(fila, Textos.T("online.waitPlayer"), u * 0.26f,
                    new Color(MarronTexto.r, MarronTexto.g, MarronTexto.b, 0.55f), false);
            }
        }

        Rect rEmpezar = new Rect(x, r.yMax - u * 2.75f, ancho, u * 1.2f);
        if (sup.EsAnfitrion)
        {
            string txt = Textos.T(sup.Jugadores.Count <= 1 ? "online.startSolo" : "online.start");
            if (Boton(rEmpezar, Amarillo, SpriteFactory.IcoFlecha, txt, MarronTexto, sup.PuedeEmpezar))
                sup.Empezar();
        }
        else
            TextoConPuntos(rEmpezar, Textos.T("online.waitHost"), u * 0.3f, MarronTexto, false);

        if (Boton(new Rect(r.center.x - u * 1.8f, r.yMax - u * 1.4f, u * 3.6f, u * 1.1f), Crema, SpriteFactory.IcoCasa, Textos.T("common.exit"), MarronTexto))
        {
            sup.Salir();
            AbrirOnline();
        }
        GUI.matrix = prev;
    }

    // ------------------------------------------------------------------
    // Final de la partida
    // ------------------------------------------------------------------
    void PantallaFinal()
    {
        Velo(0.5f);
        float w = Mathf.Min(sa.width - u * 0.6f, u * 8.4f);
        // con muchos jugadores la clasificación pasa a dos columnas y filas más bajas
        int total = sup.Jugadores.Count;
        bool compacta = total > 5;
        int cols = compacta && w - u >= u * 6.5f ? 2 : 1;
        int filas = Mathf.Max(1, (total + cols - 1) / cols);
        float altoFila = compacta ? u * 0.58f : u * 0.75f, pasoFila = altoFila + (compacta ? u * 0.08f : u * 0.1f);
        float h = Mathf.Max(u * 9.4f - 4f * u * 0.85f + Mathf.Min(4, filas) * u * 0.85f, u * 4.45f + filas * pasoFila);
        Matrix4x4 prev;
        Rect r = AbrirPanelFinal(w, h, out prev);
        float x = r.x + u * 0.5f, ancho = r.width - u * 1f;
        float y = r.y + u * 1.3f;

        Texto(new Rect(x, y, ancho, u * 1f), sup.TextoFinal, u * 0.55f, new Color(0.75f, 0.45f, 0.1f));
        y += u * 1.15f;

        // clasificación por puntos; el mismo resultado comparte posición
        var orden = new System.Collections.Generic.List<JugadorInfo>(sup.Jugadores);
        orden.Sort((a, b) =>
        {
            int c = b.puntos.CompareTo(a.puntos);
            return c != 0 ? c : string.Compare(a.nombre, b.nombre, System.StringComparison.OrdinalIgnoreCase);
        });
        float gapCol = u * 0.15f;
        float colW = (ancho - (cols - 1) * gapCol) / cols;
        float escala = compacta ? 0.82f : 1f;
        for (int i = 0; i < orden.Count; i++)
        {
            var j = orden[i];
            // en una columna se ordena hacia abajo; en dos, primero la columna izquierda
            int col = cols == 1 ? 0 : i / filas, fil = cols == 1 ? i : i % filas;
            Rect fila = new Rect(x + col * (colW + gapCol), y + fil * pasoFila, colW, altoFila);
            Caja(fila, i == 0 ? new Color(1f, 0.85f, 0.45f) : new Color(0.9f, 0.85f, 0.72f));
            float anchoPos = u * 0.75f * escala, anchoDetalle = u * (compacta ? 1.45f : 2f);
            Texto(new Rect(fila.x + u * 0.15f, fila.y, anchoPos, fila.height), Textos.Posicion(orden.FindIndex(jugador => jugador.puntos == j.puntos) + 1), u * 0.36f * escala, MarronTexto,
                TextAnchor.MiddleLeft, true, false);
            float xn = fila.x + u * 0.15f + anchoPos, wn = fila.xMax - u * 0.15f - anchoDetalle - xn;
            Texto(new Rect(xn, fila.y, wn, fila.height), Recortar(j.nombre + (j.id == sup.MiId ? Textos.T("online.you") : ""), wn, u * 0.32f * escala, true),
                u * 0.32f * escala, MarronTexto, TextAnchor.MiddleLeft, true, false);
            string detalle = Textos.T("online.pointsShort", j.puntos);
            Texto(new Rect(fila.xMax - u * 0.1f - anchoDetalle, fila.y, anchoDetalle, fila.height), detalle, u * 0.26f * escala, MarronTexto, TextAnchor.MiddleRight, false, false);
        }

        float by = r.yMax - u * 1.45f;
        float bw = (ancho - u * 0.3f) / 2f;
        if (sup.EsAnfitrion)
        {
            if (Boton(new Rect(x, by, bw, u * 1.15f), Amarillo, SpriteFactory.IcoReiniciar, Textos.T("online.again"), MarronTexto, sup.PuedeEmpezar))
                sup.Empezar();
        }
        else
            Texto(new Rect(x, by, bw, u * 1.15f), Textos.T("online.hostAgain"), u * 0.25f, MarronTexto, TextAnchor.MiddleCenter, false, false);
        if (Boton(new Rect(x + bw + u * 0.3f, by, bw, u * 1.15f), Crema, SpriteFactory.IcoCasa, Textos.T("common.exit"), MarronTexto))
            SalirDeSupervivencia();

        GUI.matrix = prev;
    }

    Rect AbrirPanelFinal(float w, float h, out Matrix4x4 anterior)
    {
        Rect r = new Rect(sa.center.x - w / 2f, sa.center.y - h / 2f, w, h);
        float ajuste = Mathf.Min(1f, (sa.width - u * 0.3f) / w, (sa.height - u * 0.3f) / h);
        anterior = GUI.matrix;
        GUIUtility.ScaleAroundPivot(new Vector2(ajuste, ajuste), r.center);
        CajaConSombra(r, Crema);
        Rect cab = new Rect(r.x, r.y, r.width, u * 1.1f);
        Caja(cab, Tema.Cabecera);
        Texto(cab, Textos.T("online.gameOver"), u * 0.48f, Color.white);
        return r;
    }

    // ------------------------------------------------------------------
    // Marcador durante la partida
    // ------------------------------------------------------------------
    void BarraSuperiorSupervivencia()
    {
        float m = u * 0.14f;
        Rect panel = new Rect(sa.x + m, sa.y + m, sa.width - 2f * m, altoSup - m * 1.4f);
        CajaConSombra(panel, Tema.Panel);
        float px = panel.x + u * 0.3f;

        // ronda y lo que falta
        Texto(new Rect(px, panel.y + u * 0.08f, u * 3f, u * 0.5f), Textos.T("online.roundOf", Mathf.Max(1, sup.Ronda), Supervivencia.TotalRondas), u * 0.4f,
            Tema.TituloNivel, TextAnchor.MiddleLeft);
        int faltan = gm.TotalFertil - gm.Mojadas;
        Texto(new Rect(px, panel.y + u * 0.55f, u * 3f, u * 0.4f), faltan > 0 ? Textos.T("common.remaining", faltan) : Textos.T("common.wet"), u * 0.27f,
            new Color(0.9f, 0.95f, 0.85f), TextAnchor.MiddleLeft, false);

        // reloj
        float resta = sup.TiempoRestante;
        int seg = Mathf.CeilToInt(resta);
        Color cr = resta > 10f ? Color.white : (resta > 5f ? new Color(1f, 0.85f, 0.3f) : new Color(1f, 0.35f, 0.3f));
        float latido = resta <= 5f && sup.Fase == FaseRonda.Jugando ? 1f + 0.12f * Mathf.Abs(Mathf.Sin(Time.time * 6f)) : 1f;
        Rect rr = new Rect(panel.center.x - u * 1.2f, panel.y + u * 0.08f, u * 2.4f, u * 0.85f);
        Caja(rr, new Color(0f, 0f, 0f, 0.3f));
        Texto(rr, seg + " s", u * 0.55f * latido, cr);

        // puntos y cubos (el online no tiene vidas: puntúa la rapidez)
        var yo = sup.Yo;
        float wp = u * 1.9f;
        Rect rPuntos = new Rect(panel.xMax - u * 0.25f - wp, panel.y + u * 0.1f, wp, u * 0.8f);
        Caja(rPuntos, new Color(0f, 0f, 0f, 0.3f));
        Texto(rPuntos, Textos.T("online.pointsShort", yo != null ? yo.puntos : 0), u * 0.36f, new Color(1f, 0.88f, 0.4f));
        float cw = u * 1.6f;
        Rect rCubos = new Rect(rPuntos.x - cw - u * 0.15f, panel.y + u * 0.1f, cw, u * 0.8f);
        Contador(rCubos, SpriteFactory.IcoCubo, "×" + gm.CubosRestantes, pulsoCubos, pulsoError);

        // jugadores: una fila si caben; si no (hasta 20), varias filas centradas
        int n = sup.Jugadores.Count;
        int cols, filas;
        float chip, altoChip, gap = u * 0.1f;
        DisposicionFichas(panel.width - u * 0.4f, n, out cols, out filas, out chip, out altoChip);
        for (int i = 0; i < n; i++)
        {
            int fila = i / cols, enFila = Mathf.Min(cols, n - fila * cols);
            float x0 = panel.center.x - (enFila * chip + (enFila - 1) * gap) / 2f;
            Rect rc = new Rect(x0 + (i % cols) * (chip + gap), panel.y + u * 1.02f + fila * (altoChip + gap), chip, altoChip);
            DibujarFicha(rc, sup.Jugadores[i]);
        }

        // barra de progreso
        float hb = Mathf.Max(u * 0.24f, 24f);
        Rect barra = new Rect(px, panel.yMax - hb - u * 0.1f, panel.width - u * 0.6f, hb);
        Caja(barra, new Color(0f, 0f, 0f, 0.35f), sPildora);
        if (progresoMostrado > 0.002f)
        {
            float wb = Mathf.Max(hb, barra.width * Mathf.Clamp01(progresoMostrado));
            Caja(new Rect(barra.x, barra.y, wb, hb), Color.Lerp(new Color(0.45f, 0.8f, 0.3f), new Color(1f, 0.82f, 0.3f), progresoMostrado), sPildora);
        }
    }

    const float FichaMinima = 1.9f;   // ancho mínimo de cada ficha, en unidades u

    void DisposicionFichas(float anchoUtil, int n, out int cols, out int filas, out float chip, out float altoChip)
    {
        float gap = u * 0.1f;
        n = Mathf.Max(1, n);
        cols = Mathf.Max(1, Mathf.FloorToInt((anchoUtil + gap) / (u * FichaMinima + gap)));
        // En salas grandes no dejar que el marcador ocupe toda la zona del tablero.
        cols = Mathf.Min(n, Mathf.Max(cols, Mathf.CeilToInt(n / 4f)));
        if (n <= cols)
        {
            cols = n; filas = 1;
            altoChip = u * 0.72f;
        }
        else
        {
            filas = (n + cols - 1) / cols;
            altoChip = u * 0.62f;
        }
        chip = Mathf.Min(u * 2.4f, (anchoUtil - (cols - 1) * gap) / cols);
    }

    // Alto extra de la barra superior cuando las fichas de los jugadores ocupan varias filas.
    float AltoExtraFichas()
    {
        if (sup == null || sup.Jugadores.Count <= 1) return 0f;
        float m = u * 0.14f;
        int cols, filas;
        float chip, altoChip;
        DisposicionFichas(sa.width - 2f * m - u * 0.4f, sup.Jugadores.Count, out cols, out filas, out chip, out altoChip);
        if (filas <= 1) return 0f;
        return Mathf.Max(0f, filas * altoChip + (filas - 1) * u * 0.1f - u * 0.72f);
    }

    void DibujarFicha(Rect rc, JugadorInfo j)
    {
        bool yo = j.id == sup.MiId;
        bool mirando = sup.EstaEspectando && sup.Espectando == j.id;
        bool clicable = sup.PuedeEspectar(j) && !Modal;
        float hover = clicable ? AnimHover("ficha" + j.id, rc) : 0f;
        if (clicable)
        {
            rc.y -= hover * u * 0.04f;
            // los nombres que se pueden pulsar tienen un borde claro que late suavemente
            float latido = 0.5f + 0.5f * Mathf.Sin(Time.time * 3f + j.id);
            Color borde = mirando ? new Color(1f, 0.82f, 0.25f, 0.75f + 0.25f * latido) : new Color(1f, 1f, 1f, 0.25f + 0.2f * latido + 0.3f * hover);
            float g = mirando ? u * 0.07f : u * 0.04f;
            Caja(new Rect(rc.x - g, rc.y - g, rc.width + 2f * g, rc.height + 2f * g), borde);
        }
        float a = j.Vivo ? 1f : 0.45f;
        Color fondo = yo ? new Color(1f, 0.85f, 0.45f, 0.95f * a) : new Color(0.95f, 0.9f, 0.8f, 0.9f * a);
        if (mirando) fondo = new Color(1f, 0.95f, 0.75f, 1f);
        fondo = Color.Lerp(fondo, Color.white, 0.25f * hover);
        Caja(rc, fondo);
        Color txt = new Color(MarronTexto.r, MarronTexto.g, MarronTexto.b, a);
        float wNombre = rc.width - u * 0.55f, tamNombre = u * 0.24f;
        Texto(new Rect(rc.x + u * 0.1f, rc.y + u * 0.02f, wNombre, rc.height * 0.5f), Recortar(j.nombre, wNombre, tamNombre, true), tamNombre, txt,
            TextAnchor.MiddleLeft, true, false);
        Texto(new Rect(rc.x + u * 0.1f, rc.y + rc.height * 0.53f, rc.width * 0.7f, rc.height * 0.42f), Textos.T("online.pointsShort", j.puntos), u * 0.2f, txt, TextAnchor.MiddleLeft, true, false);
        // estado en esta ronda
        Rect re = new Rect(rc.xMax - rc.height * 0.62f, rc.y + rc.height * 0.19f, rc.height * 0.55f, rc.height * 0.55f);
        if (!j.Vivo) Texto(re, "×", u * 0.4f, new Color(0.4f, 0.3f, 0.25f, 0.8f));
        else if (j.estado == 1) Icono(re, SpriteFactory.IcoCheck, VerdeOk);
        else if (j.estado == 2) Texto(re, "×", u * 0.45f, RojoVida);
        else if (sup.Fase == FaseRonda.Jugando || sup.Fase == FaseRonda.Esperando)
        {
            int p = (int)(Time.time * 3f + j.id) % 3;
            Texto(re, new string('.', p + 1), u * 0.3f, txt);
        }
        if (clicable && GUI.Button(rc, GUIContent.none, GUIStyle.none))
        {
            AudioJuego.Reproducir(Sonido.Boton);
            sup.Espectar(j.id);
        }
    }

    // Cuenta atrás, "¡resuelto!", "¡se acabó el tiempo!" y resumen de la ronda.
    void AvisosSupervivencia()
    {
        if (sup == null || sup.Estado != EstadoOnline.Jugando) return;
        float y0 = sa.y + altoSup + u * 0.25f;

        if (sup.Fase == FaseRonda.CuentaAtras)
        {
            float c = sup.SegundosCuentaAtras;
            int num = Mathf.Max(1, Mathf.CeilToInt(c));
            float frac = c - Mathf.Floor(c);
            float s = 1f + frac * 0.6f;
            Velo(0.25f);
            Texto(new Rect(sa.center.x - u * 4f, sa.center.y - u * 2.4f, u * 8f, u * 1f), Textos.T("online.roundOf", sup.Ronda, Supervivencia.TotalRondas), u * 0.6f, Color.white);
            Texto(Escalar(new Rect(sa.center.x - u * 2f, sa.center.y - u * 1.2f, u * 4f, u * 2.4f), s), num.ToString(), u * 1.8f,
                new Color(1f, 0.9f, 0.4f, Mathf.Clamp01(frac * 2f + 0.3f)));
            Texto(new Rect(sa.center.x - u * 4f, sa.center.y + u * 1.3f, u * 8f, u * 0.8f),
                Textos.T("online.countdown", Mathf.RoundToInt(sup.TiempoTotal)), u * 0.36f, Color.white);
            return;
        }

        if (sup.Fase == FaseRonda.Jugando && sup.TiempoTotal - sup.TiempoRestante < 0.7f)
        {
            float k = (sup.TiempoTotal - sup.TiempoRestante) / 0.7f;
            Texto(Escalar(new Rect(sa.center.x - u * 3f, sa.center.y - u * 1.2f, u * 6f, u * 2.4f), 1f + k),
                Textos.T("online.go"), u * 1.4f, new Color(1f, 0.95f, 0.5f, 1f - k));
        }

        string aviso = null;
        Color color = new Color(0.1f, 0.15f, 0.1f, 0.9f);
        if (sup.Fase == FaseRonda.Esperando)
        {
            if (!sup.YoVivo)
            {
                var mirado = sup.Espectado;
                aviso = mirado != null ? Textos.T("online.spectating", mirado.nombre) : Textos.T("online.eliminated");
            }
            else if (sup.YoResolvi) { aviso = Textos.T("online.resolved", Textos.Numero(sup.MisSegundos), sup.MisPuntosRonda); color = new Color(0.2f, 0.45f, 0.15f, 0.92f); }
            else { aviso = Textos.T("online.timeout"); color = new Color(0.6f, 0.16f, 0.12f, 0.92f); }
        }
        else if (sup.Fase == FaseRonda.Resultados)
        {
            aviso = Textos.T("online.roundEnd", sup.Ronda, sup.TextoResultados);
            color = new Color(0.25f, 0.18f, 0.1f, 0.92f);
        }
        if (aviso != null)
        {
            float w = Mathf.Min(sa.width - u * 0.6f, u * 9f);
            Rect r = new Rect(sa.center.x - w / 2f, y0 + u * 0.9f, w, u * 1f);
            Caja(r, color);
            Texto(new Rect(r.x + u * 0.2f, r.y, r.width - u * 0.4f, r.height), aviso, u * 0.3f, Color.white);
        }
    }
}
