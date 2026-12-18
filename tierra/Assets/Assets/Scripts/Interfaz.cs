using UnityEngine;

// Interfaz del juego (IMGUI / OnGUI): barras, botones grandes para el dedo, mensajes,
// panel de victoria y selector de niveles. También recoge los toques y clics sobre el tablero.
// OnGUI funciona igual con el Input System antiguo, con el nuevo y con pantallas táctiles.
public partial class Interfaz : MonoBehaviour
{
    public GameManager gm;

    float u;              // unidad de tamaño en píxeles (se adapta a la pantalla)
    Rect sa;              // zona segura en coordenadas GUI (origen arriba-izquierda)
    float altoSup, altoInf;

    GUIStyle sRedondo, sBoton, sPildora, sTexto;

    string mensaje; float tMensaje = -10f; bool mensajeError;
    float pulsoCubos; bool pulsoError;
    float progresoMostrado;
    bool victoria; float tVictoria;
    bool selector; float tSelector;
    bool selectorDesdeMenu;
    int mundoSelector;
    bool bloquearBarras;

    const float DuracionMensaje = 2.2f;

    static readonly Color Crema = new Color(0.98f, 0.94f, 0.84f);
    static readonly Color Amarillo = new Color(1f, 0.8f, 0.3f);
    static readonly Color MarronTexto = new Color(0.27f, 0.18f, 0.1f);

    public bool Modal
    {
        get
        {
            return victoria || selector || tutorial || transicion || pantalla != Pantalla.Ninguna ||
                   (sup != null && sup.Estado == EstadoOnline.Fin);
        }
    }
    bool EnSupervivencia { get { return gm != null && gm.Modo == ModoJuego.Supervivencia; } }

    // ------------------------------------------------------------------
    // API para el GameManager
    // ------------------------------------------------------------------
    public void Mostrar(string m, bool error = false) { mensaje = m; tMensaje = Time.time; mensajeError = error; }
    public void PulsoCubos(bool error) { pulsoCubos = 1f; pulsoError = error; }
    public void MostrarVictoria() { victoria = true; tVictoria = Time.time; }
    public void OcultarVictoria() { victoria = false; }

    void AbrirSelector()
    {
        mundoSelector = gm.MundoActual;
        selector = true;
        selectorDesdeMenu = false;
        tSelector = Time.time;
    }

    void CerrarSelector()
    {
        selector = false;
        if (selectorDesdeMenu) AbrirMenu();
        selectorDesdeMenu = false;
    }

    public void AlCargarPuzle()
    {
        victoria = false;
        selector = false;
        selectorDesdeMenu = false;
        progresoMostrado = 0f;
    }

    public void AlCargarNivel(bool reinicio)
    {
        victoria = false;
        selector = false;
        selectorDesdeMenu = false;
        progresoMostrado = 0f;
        Mostrar(Textos.T("msg.level", gm.NivelActual + 1, Textos.Nivel(gm.NivelActual)));
        if (!reinicio && pantalla == Pantalla.Ninguna)
        {
            if (gm.NivelActual == Levels.PrimerNivel(gm.MundoActual)) AbrirTutorial(gm.MundoActual);
        }
    }

    // ------------------------------------------------------------------
    // Disposición
    // ------------------------------------------------------------------
    void CalcularLayout()
    {
        Rect s = Screen.safeArea;
        sa = new Rect(s.x, Screen.height - s.yMax, s.width, s.height);
        u = Mathf.Min(s.width, s.height) / 9.6f;
        if (!Application.isMobilePlatform) u = Mathf.Min(u, 78f);
        u = Mathf.Max(u, 36f);
        altoSup = EnSupervivencia ? u * 2.45f + AltoExtraFichas() : u * 1.62f;
        altoInf = u * 1.55f;
    }

    bool HayPista() { return gm != null && Pista() != null; }

    // Zona libre para el tablero en píxeles de pantalla (origen abajo-izquierda).
    public Rect ZonaTablero()
    {
        CalcularLayout();
        Rect s = Screen.safeArea;
        float inf = altoInf + (HayPista() ? u * 0.95f : 0f);
        return new Rect(s.x, s.y + inf, s.width, Mathf.Max(10f, s.height - altoSup - inf));
    }

    void Update()
    {
        if (gm == null || !gm.Listo) return;
        pulsoCubos = Mathf.MoveTowards(pulsoCubos, 0f, Time.deltaTime * 3f);
        float objetivo = gm.TotalFertil > 0 ? (float)gm.Mojadas / gm.TotalFertil : 0f;
        progresoMostrado = Mathf.Lerp(progresoMostrado, objetivo, 1f - Mathf.Exp(-6f * Time.deltaTime));
    }

    // ------------------------------------------------------------------
    // Utilidades de dibujo
    // ------------------------------------------------------------------
    void Estilos()
    {
        if (sRedondo != null) return;
        sRedondo = new GUIStyle();
        sRedondo.normal.background = SpriteFactory.TexRedondo;
        sRedondo.border = new RectOffset(20, 20, 20, 20);

        sPildora = new GUIStyle();
        sPildora.normal.background = SpriteFactory.TexPildora;
        sPildora.border = new RectOffset(11, 11, 11, 11);

        sBoton = new GUIStyle();
        sBoton.normal.background = SpriteFactory.TexRedondo;
        sBoton.hover.background = SpriteFactory.TexRedondo;
        sBoton.active.background = SpriteFactory.TexRedondoPulsado;
        sBoton.border = new RectOffset(20, 20, 20, 20);

        sTexto = new GUIStyle(GUI.skin.label);
        sTexto.wordWrap = true;
        sTexto.clipping = TextClipping.Overflow;
        sTexto.padding = new RectOffset(0, 0, 0, 0);
        sTexto.margin = new RectOffset(0, 0, 0, 0);
    }

    static Rect Escalar(Rect r, float s)
    {
        return new Rect(r.center.x - r.width * s / 2f, r.center.y - r.height * s / 2f, r.width * s, r.height * s);
    }

    void Caja(Rect r, Color c, GUIStyle estilo = null)
    {
        Color old = GUI.color;
        GUI.color = c;
        GUI.Box(r, GUIContent.none, estilo ?? sRedondo);
        GUI.color = old;
    }

    void CajaConSombra(Rect r, Color c)
    {
        Caja(new Rect(r.x, r.y + u * 0.07f, r.width, r.height), new Color(0f, 0f, 0f, 0.28f * c.a));
        Caja(r, c);
    }

    void Texto(Rect r, string t, float tam, Color c, TextAnchor alineacion = TextAnchor.MiddleCenter, bool negrita = true, bool sombra = true)
    {
        sTexto.fontSize = Mathf.Max(8, Mathf.RoundToInt(tam));
        sTexto.alignment = alineacion;
        sTexto.fontStyle = negrita ? FontStyle.Bold : FontStyle.Normal;
        if (sombra)
        {
            sTexto.normal.textColor = new Color(0f, 0f, 0f, 0.45f * c.a);
            GUI.Label(new Rect(r.x + tam * 0.06f, r.y + tam * 0.08f, r.width, r.height), t, sTexto);
        }
        sTexto.normal.textColor = c;
        GUI.Label(r, t, sTexto);
    }

    void Icono(Rect r, Texture tex, Color c)
    {
        if (tex == null) return;
        Color old = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, tex, ScaleMode.ScaleToFit);
        GUI.color = old;
    }

    bool Boton(Rect r, Color fondo, Texture icono, string etiqueta, Color colorIcono, bool habilitado = true)
    {
        bool activo = habilitado && !bloquearBarras;
        float a = habilitado ? 1f : 0.45f;
        Color old = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.28f * a);
        GUI.Box(new Rect(r.x, r.y + u * 0.06f, r.width, r.height), GUIContent.none, sRedondo);
        // al pasar el ratón por encima, el botón se aclara un poco (solo con ratón)
        if (activo && !Application.isMobilePlatform && r.Contains(Event.current.mousePosition))
            fondo = Color.Lerp(fondo, Color.white, 0.12f);
        GUI.color = new Color(fondo.r, fondo.g, fondo.b, fondo.a * a);
        bool prev = GUI.enabled;
        GUI.enabled = activo;
        bool pulsado = GUI.Button(r, GUIContent.none, sBoton);
        GUI.enabled = prev;
        GUI.color = old;
        if (pulsado && activo) AudioJuego.Reproducir(Sonido.Boton);

        float pad = Mathf.Min(r.width, r.height) * 0.14f;
        if (icono != null)
        {
            Rect ri = etiqueta == null
                ? new Rect(r.x + pad, r.y + pad, r.width - 2f * pad, r.height - 2f * pad)
                : new Rect(r.x + pad, r.y + pad * 0.7f, r.width - 2f * pad, r.height * 0.56f);
            Icono(ri, icono, new Color(colorIcono.r, colorIcono.g, colorIcono.b, a));
        }
        if (etiqueta != null)
            Texto(new Rect(r.x, r.y + r.height * 0.62f, r.width, r.height * 0.34f), etiqueta, u * 0.26f,
                new Color(MarronTexto.r, MarronTexto.g, MarronTexto.b, a), TextAnchor.MiddleCenter, true, false);
        return pulsado && activo;
    }

    // ------------------------------------------------------------------
    // OnGUI
    // ------------------------------------------------------------------
    void OnGUI()
    {
        if (gm == null || !gm.Listo) return;
        GUI.matrix = Matrix4x4.identity;
        Estilos();
        CalcularLayout();

        Event e = Event.current;
        Vector2 raton = e.mousePosition;
        Vector2 pantalla = new Vector2(raton.x, Screen.height - raton.y);

        Teclado(e);

        bloquearBarras = Modal;
        BarraSuperior();
        BarraInferior();
        bloquearBarras = false;
        PistaYMensaje();
        if (EnSupervivencia) AvisosSupervivencia();

        if (victoria) PanelVictoria();
        if (selector) PanelNiveles();
        if (tutorial) PanelTutorial();
        if (transicion) DibujarTransicion();
        DibujarPantallas();
        GUI.matrix = Matrix4x4.identity;

        // --- tablero ---
        if (Modal)
        {
            if (e.type == EventType.MouseDown || e.type == EventType.MouseUp) e.Use();
            gm.CancelarPulsacion();
            return;
        }
        switch (e.type)
        {
            case EventType.MouseDown:
                if (ZonaTablero().Contains(pantalla)) { gm.PulsarInicio(pantalla, e.button); e.Use(); }
                break;
            case EventType.MouseDrag:
                gm.PulsarMover(pantalla);
                break;
            case EventType.MouseUp:
                gm.PulsarFin(pantalla);
                break;
            case EventType.MouseMove:
            case EventType.Repaint:
                if (!Application.isMobilePlatform) gm.SetHover(pantalla);
                break;
        }
    }

    void Teclado(Event e)
    {
        if (e.type != EventType.KeyDown) return;
        if (pantalla == Pantalla.Ajustes && e.keyCode == KeyCode.Escape) { CerrarAjustes(); e.Use(); return; }
        if (e.keyCode == KeyCode.Escape && (pantalla == Pantalla.Principal || pantalla == Pantalla.Online ||
            (pantalla == Pantalla.Ninguna && !selector && !tutorial && !victoria && !transicion)))
        { AbrirAjustes(); e.Use(); return; }
        // La tecla a la izquierda del 1 funciona también desde el menú y el selector.
        // El carácter cubre distribuciones que no informan de KeyCode.BackQuote.
        if (e.keyCode == KeyCode.BackQuote || e.character == 'º' || e.character == 'ª')
        {
            AlternarDesbloqueo();
            e.Use();
            return;
        }
        if (TecladoCampos(e)) return;
        // mientras se escribe un nombre o un código, las demás teclas no son atajos
        if (pantalla != Pantalla.Ninguna || GUIUtility.keyboardControl != 0) return;
        bool usado = true;
        switch (e.keyCode)
        {
            case KeyCode.H: AbrirTutorial(gm.MundoActual); break;
            case KeyCode.Z: if (!Modal) gm.Deshacer(); break;
            case KeyCode.R: gm.Reiniciar(); break;
            case KeyCode.L: if (!EnSupervivencia) { if (selector) CerrarSelector(); else AbrirSelector(); } break;
            case KeyCode.Escape: if (selector) CerrarSelector(); tutorial = false; break;
            case KeyCode.Return: case KeyCode.KeypadEnter: case KeyCode.N:
                if (victoria) gm.SiguienteNivel(); else usado = false;
                break;
            default: usado = false; break;
        }
        if (usado) e.Use();
    }

    // ------------------------------------------------------------------
    // Barras
    // ------------------------------------------------------------------
    void BarraSuperior()
    {
        if (EnSupervivencia) { BarraSuperiorSupervivencia(); return; }
        float m = u * 0.14f;
        Rect panel = new Rect(sa.x + m, sa.y + m, sa.width - 2f * m, altoSup - m * 1.4f);
        CajaConSombra(panel, Tema.Panel);

        var datos = Levels.Todos[gm.NivelActual];
        float px = panel.x + u * 0.3f;
        float anchoTexto = panel.width - u * 4.3f;
        Texto(new Rect(px, panel.y + u * 0.1f, anchoTexto, u * 0.5f), Textos.Nivel(gm.NivelActual), u * 0.4f,
            Tema.TituloNivel, TextAnchor.MiddleLeft);
        int faltan = gm.TotalFertil - gm.Mojadas;
        string sub = Textos.T("hud.worldLevel", datos.mundo + 1, Levels.NumeroEnMundo(gm.NivelActual), Levels.NivelesEnMundo(datos.mundo),
                     faltan > 0 ? Textos.T("common.remaining", faltan) : Textos.T("common.wet"));
        Texto(new Rect(px, panel.y + u * 0.58f, anchoTexto, u * 0.38f), sub, u * 0.27f,
            new Color(0.85f, 0.95f, 0.8f), TextAnchor.MiddleLeft, false);

        // contadores
        float cw = u * 1.8f;
        Rect rCult = new Rect(panel.xMax - u * 0.22f - cw, panel.y + u * 0.12f, cw, u * 0.82f);
        Rect rCubos = new Rect(rCult.x - cw - u * 0.12f, rCult.y, cw, rCult.height);
        Contador(rCubos, SpriteFactory.IcoCubo, "×" + gm.CubosRestantes, pulsoCubos, pulsoError);
        Contador(rCult, SpriteFactory.IcoTierraMojada, gm.Mojadas + "/" + gm.TotalFertil, 0f, false);

        // barra de progreso
        float hb = Mathf.Max(u * 0.24f, 24f);
        Rect barra = new Rect(px, panel.yMax - hb - u * 0.12f, panel.width - u * 0.6f, hb);
        Caja(barra, new Color(0f, 0f, 0f, 0.35f), sPildora);
        if (progresoMostrado > 0.002f)
        {
            float w = Mathf.Max(hb, barra.width * Mathf.Clamp01(progresoMostrado));
            Color c = Color.Lerp(new Color(0.45f, 0.8f, 0.3f), new Color(1f, 0.82f, 0.3f), progresoMostrado);
            Caja(new Rect(barra.x, barra.y, w, hb), c, sPildora);
            Caja(new Rect(barra.x + hb * 0.3f, barra.y + hb * 0.15f, Mathf.Max(0f, w - hb * 0.6f), hb * 0.3f),
                new Color(1f, 1f, 1f, 0.3f), sPildora);
        }
    }

    void Contador(Rect r, Texture ico, string txt, float pulso, bool error)
    {
        Caja(r, new Color(0f, 0f, 0f, 0.28f));
        float s = 1f + pulso * 0.3f;
        Rect ri = Escalar(new Rect(r.x + u * 0.1f, r.y + r.height * 0.08f, r.height * 0.84f, r.height * 0.84f), s);
        Icono(ri, ico, Color.white);
        Color c = error && pulso > 0f ? Color.Lerp(Color.white, new Color(1f, 0.35f, 0.3f), pulso) : Color.white;
        float x0 = r.x + u * 0.1f + r.height * 0.84f;
        Texto(new Rect(x0, r.y, r.xMax - x0 - u * 0.05f, r.height), txt, u * 0.4f * (1f + pulso * 0.15f), c);
    }

    void BarraInferior()
    {
        float m = u * 0.14f;
        Rect panel = new Rect(sa.x + m, sa.yMax - altoInf + m * 0.4f, sa.width - 2f * m, altoInf - m * 1.4f);
        CajaConSombra(panel, Tema.Panel);

        int botones = EnSupervivencia ? 5 : 6;
        float h = panel.height - u * 0.28f, gap = u * 0.1f;
        float wb = Mathf.Min(h * 1.4f, (panel.width - u * 0.2f - (botones - 1) * gap) / botones);
        float total = botones * wb + (botones - 1) * gap;
        float x = panel.center.x - total / 2f;
        float y = panel.center.y - h / 2f;

        if (Boton(new Rect(x, y, wb, h), Crema, SpriteFactory.IcoDeshacer, Textos.T("common.undo"), MarronTexto,
                gm.PuedeDeshacer && !gm.Ganado && !gm.Bloqueado))
            gm.Deshacer();
        x += wb + gap;
        if (Boton(new Rect(x, y, wb, h), Crema, SpriteFactory.IcoReiniciar, Textos.T(EnSupervivencia ? "common.retryShort" : "common.restart"), MarronTexto,
                !EnSupervivencia || (!gm.Ganado && !gm.Bloqueado)))
            gm.Reiniciar();
        x += wb + gap;
        if (!EnSupervivencia)
        {
            if (Boton(new Rect(x, y, wb, h), Crema, SpriteFactory.IcoNiveles, Textos.T("menu.levels"), MarronTexto)) AbrirSelector();
            x += wb + gap;
        }
        bool destacar = !EnSupervivencia && gm.NivelActual == 0 && !gm.HayAguaColocada;
        Rect rAyuda = new Rect(x, y, wb, h);
        if (destacar) rAyuda = Escalar(rAyuda, 1f + 0.04f * Mathf.Sin(Time.time * 5f));
        if (Boton(rAyuda, destacar ? Amarillo : Crema, SpriteFactory.IcoAyuda, Textos.T("common.tutorial"), MarronTexto)) AbrirTutorial(gm.MundoActual);
        x += wb + gap;
        if (Boton(new Rect(x, y, wb, h), Crema, SpriteFactory.IcoAjustes, Textos.T("common.settingsShort"), MarronTexto)) AbrirAjustes();
        x += wb + gap;
        if (Boton(new Rect(x, y, wb, h), Crema, SpriteFactory.IcoCasa, Textos.T(EnSupervivencia ? "common.exit" : "common.menu"), MarronTexto))
        {
            if (EnSupervivencia) SalirDeSupervivencia();
            else AbrirMenu();
        }
    }

    // ------------------------------------------------------------------
    // Pistas y mensajes
    // ------------------------------------------------------------------
    string Pista()
    {
        if (gm.Ganado || tutorial) return null;
        if (gm.CubosCongelados)
            return gm.CubosRestantes > 0 ? (gm.MundoActual == Levels.Extra
                    ? Textos.T("hint.extra")
                    : Textos.T("hint.winter"))
                : (EnSupervivencia ? Textos.T("hint.iceRetry")
                    : Textos.T("hint.iceRestart"));
        if (EnSupervivencia) return null;
        int faltan = gm.TotalFertil - gm.Mojadas;
        if (gm.NivelActual == 0)
        {
            if (!gm.HayAguaColocada) return Textos.T("hint.first");
            if (gm.CubosRestantes > 0) return Textos.T("hint.range", faltan);
            return Textos.T("hint.noCubes");
        }
        if (gm.NivelActual == 1)
            return Application.isMobilePlatform
                ? Textos.T("hint.removeMobile")
                : Textos.T("hint.removeDesktop");
        if (gm.NivelActual == Levels.PrimerNivel(Levels.Verano))
            return Textos.T("hint.summer");
        if (gm.NivelActual == Levels.PrimerNivel(Levels.Verano) + 1)
            return Textos.T("hint.summerSecond");
        if (gm.NivelActual == Levels.PrimerNivel(Levels.Otono))
            return Textos.T("hint.autumn");
        return null;
    }

    void PistaYMensaje()
    {
        string pista = Pista();
        if (pista != null && !Modal)
        {
            float w = Mathf.Min(sa.width - u * 0.6f, u * 9f);
            Rect r = new Rect(sa.center.x - w / 2f, sa.yMax - altoInf - u * 0.9f, w, u * 0.75f);
            float a = 0.8f + 0.2f * Mathf.Sin(Time.time * 3f);
            Caja(r, new Color(0f, 0f, 0f, 0.55f));
            Texto(new Rect(r.x + u * 0.2f, r.y, r.width - u * 0.4f, r.height), pista, u * 0.28f, new Color(1f, 1f, 0.85f, a));
        }

        if (string.IsNullOrEmpty(mensaje)) return;
        float t = Time.time - tMensaje;
        if (t < 0f || t > DuracionMensaje) return;
        float alfa = Mathf.Clamp01(t * 6f) * Mathf.Clamp01((DuracionMensaje - t) * 3f);
        float desliz = (1f - Ease.OutBack(t * 4f)) * u * 0.4f;
        float wm = Mathf.Min(sa.width - u * 0.6f, u * 8f);
        Rect rm = new Rect(sa.center.x - wm / 2f, sa.y + altoSup + u * 0.15f - desliz, wm, u * 0.75f);
        Caja(rm, mensajeError ? new Color(0.6f, 0.16f, 0.12f, 0.92f * alfa) : new Color(0.1f, 0.15f, 0.1f, 0.88f * alfa));
        Texto(new Rect(rm.x + u * 0.2f, rm.y, rm.width - u * 0.4f, rm.height), mensaje, u * 0.32f, new Color(1f, 1f, 1f, alfa));
    }

    // ------------------------------------------------------------------
    // Paneles
    // ------------------------------------------------------------------
    void Velo(float alfa)
    {
        Color old = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, alfa);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = old;
    }

    void PanelVictoria()
    {
        float t = Time.time - tVictoria;
        Velo(0.45f * Mathf.Clamp01(t * 3f));

        int n = gm.NivelActual;
        int mundo = Levels.Todos[n].mundo;
        bool finMundo = Levels.EsUltimoDeMundo(n);
        bool finJuego = n >= Levels.Todos.Length - 1;

        float w = Mathf.Min(sa.width - u * 0.6f, u * 8.4f), h = u * 5.4f;
        Rect r = new Rect(sa.center.x - w / 2f, sa.center.y - h / 2f, w, h);
        float s = Mathf.Max(0.01f, Ease.OutBack(t * 2.5f));
        Matrix4x4 prev = GUI.matrix;
        GUIUtility.ScaleAroundPivot(new Vector2(s, s), r.center);

        CajaConSombra(r, Crema);
        Rect cabecera = new Rect(r.x, r.y, r.width, u * 1.3f);
        Caja(cabecera, Tema.Cabecera);
        string titulo = finJuego ? Textos.T("win.game") : (finMundo ? Textos.T("win.world", mundo + 1) : Textos.T("win.title"));
        Texto(cabecera, titulo, u * 0.55f, Color.white);

        for (int i = 0; i < 3; i++)
        {
            float salto = Mathf.Abs(Mathf.Sin(Time.time * 4f + i * 0.8f)) * u * 0.18f;
            float tamI = i == 1 ? u * 1.25f : u * 0.95f;
            float cx = r.center.x + (i - 1) * u * 1.15f;
            Icono(new Rect(cx - tamI / 2f, r.y + u * 2.55f - tamI - salto, tamI, tamI), Tema.IconoCultivo, Color.white);
        }

        string linea1, linea2;
        if (finJuego) { linea1 = Textos.T("win.all"); linea2 = Textos.T("win.farmer"); }
        else if (finMundo)
        {
            linea1 = Textos.T("win.waiting", mundo + 2, Textos.Mundo(mundo + 1));
            linea2 = Textos.DescripcionMundo(mundo + 1);
        }
        else
        {
            linea1 = Textos.T("win.level", Levels.NumeroEnMundo(n));
            linea2 = gm.MundoActual == Levels.Extra ? Textos.T("win.extra")
                : (gm.MundoActual == Levels.Verano ? Textos.T("win.summer")
                : (gm.MundoActual == Levels.Invierno ? Textos.T("win.winter") : Textos.T("win.normal")));
        }
        Texto(new Rect(r.x + u * 0.3f, r.y + u * 2.6f, r.width - u * 0.6f, u * 0.6f), linea1,
            u * 0.36f, MarronTexto, TextAnchor.MiddleCenter, true, false);
        Texto(new Rect(r.x + u * 0.3f, r.y + u * 3.15f, r.width - u * 0.6f, u * 0.5f), linea2,
            u * 0.27f, MarronTexto, TextAnchor.MiddleCenter, false, false);

        float gap = u * 0.3f;
        float bw = (r.width - gap * 3f) / 2f, bh = u * 1.2f;
        if (Boton(new Rect(r.x + gap, r.yMax - bh - gap, bw, bh), Crema, SpriteFactory.IcoReiniciar, Textos.T("common.repeat"), MarronTexto))
            gm.Reiniciar();
        string etiqueta = finJuego ? Textos.T("common.backFirst") : (finMundo ? Textos.T("common.world", mundo + 2) : Textos.T("common.next"));
        if (Boton(new Rect(r.x + gap * 2f + bw, r.yMax - bh - gap, bw, bh), Amarillo, SpriteFactory.IcoFlecha, etiqueta, MarronTexto))
            gm.SiguienteNivel();

        GUI.matrix = prev;
    }

    static Rect ZonaCandadoMundo(Rect tab, float unidad, float escala)
    {
        float lado = Mathf.Min(Mathf.Max(unidad * 0.44f, 24f / Mathf.Max(0.01f, escala)),
            Mathf.Min(tab.height - unidad * 0.1f, tab.width - unidad * 0.62f));
        return new Rect(tab.x + unidad * 0.06f, tab.center.y - lado / 2f, lado, lado);
    }

    static Rect ZonaCandadoNivel(Rect celda, float escala)
    {
        float minimo = Mathf.Min(celda.width, celda.height);
        float lado = Mathf.Min(minimo * 0.72f, Mathf.Max(minimo * 0.62f, 24f / Mathf.Max(0.01f, escala)));
        return new Rect(celda.center.x - lado / 2f, celda.center.y - lado / 2f, lado, lado);
    }

    void DibujarCandado(Rect r)
    {
        float sombra = Mathf.Max(2f, r.height * 0.08f);
        Caja(new Rect(r.x, r.y + sombra, r.width, r.height), new Color(0f, 0f, 0f, 0.28f), sPildora);
        Caja(r, new Color(0.24f, 0.17f, 0.12f, 0.96f), sPildora);
        Icono(r, SpriteFactory.IcoCandado, new Color(1f, 0.93f, 0.72f));
    }

    void PanelNiveles()
    {
        float t = Time.time - tSelector;
        Velo(0.5f * Mathf.Clamp01(t * 4f));

        int numMundos = Levels.Mundos.Length;
        int cols = sa.width > sa.height && sa.width >= u * 12f ? 10 : 5;
        float celda = u * 1.25f, gap = u * 0.18f;
        float tabH = Mathf.Max(u * 0.8f, 36f), hCerrar = Mathf.Max(u * 0.72f, 44f);
        float w = cols * celda + (cols + 1) * gap;
        int filasMax = 0;
        for (int m = 0; m < numMundos; m++) filasMax = Mathf.Max(filasMax, (Levels.NivelesEnMundo(m) + cols - 1) / cols);
        float h = u * 3.35f + tabH + Mathf.Max(0f, hCerrar - u * 0.72f) + filasMax * (celda + gap);
        Rect r = new Rect(sa.center.x - w / 2f, sa.center.y - h / 2f, w, h);
        float ajuste = Mathf.Min(1f, (sa.width - u * 0.4f) / w, (sa.height - u * 0.4f) / h);
        float s = Mathf.Max(0.01f, Ease.OutBack(t * 3f) * ajuste);
        Matrix4x4 prev = GUI.matrix;
        GUIUtility.ScaleAroundPivot(new Vector2(s, s), r.center);

        CajaConSombra(r, Crema);
        Rect cabecera = new Rect(r.x, r.y, r.width, u * 1.1f);
        Caja(cabecera, Tema.Cabecera);
        Texto(cabecera, Textos.T("menu.levels"), u * 0.5f, Color.white);

        mundoSelector = Mathf.Clamp(mundoSelector, 0, numMundos - 1);
        float tabGap = u * 0.1f, tabY = r.y + u * 1.23f;
        float tabW = (w - 2f * gap - (numMundos - 1) * tabGap) / numMundos;
        for (int m = 0; m < numMundos; m++)
        {
            Rect tab = new Rect(r.x + gap + m * (tabW + tabGap), tabY, tabW, tabH);
            bool libre = gm.NivelDesbloqueado(Levels.PrimerNivel(m));
            bool compacto = tabW < u * 2f;
            Color color = m == mundoSelector ? Amarillo : (libre ? Tema.ColorCompletado(m) : new Color(0.78f, 0.75f, 0.68f));
            if (Boton(tab, color, null, null, MarronTexto)) mundoSelector = m;
            string etiqueta = compacto ? Textos.Abreviatura(m) : (m + 1) + ". " + Textos.Mundo(m);
            Rect texto = tab;
            if (!libre)
            {
                Rect candado = ZonaCandadoMundo(tab, u, ajuste);
                DibujarCandado(candado);
                float x = candado.xMax + u * 0.04f;
                texto = new Rect(x, tab.y, tab.xMax - x - u * 0.03f, tab.height);
            }
            Texto(texto, etiqueta, compacto ? Mathf.Max(u * 0.23f, 10f) : Mathf.Max(u * 0.28f, 12f), MarronTexto,
                libre ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft, true, false);
        }

        int primero = Levels.PrimerNivel(mundoSelector);
        bool mundoLibre = gm.NivelDesbloqueado(primero);
        float y = tabY + tabH + u * 0.13f;
        Texto(new Rect(r.x + gap, y, w - 2f * gap, u * 0.45f),
            Textos.T("common.world", mundoSelector + 1) + " · " + Textos.Mundo(mundoSelector) + (mundoLibre ? "" : Textos.T("selector.locked")),
            u * 0.34f, Tema.ColorMundo(mundoSelector), TextAnchor.MiddleLeft, true, false);
        y += u * 0.45f;
        Texto(new Rect(r.x + gap, y, w - 2f * gap, u * 0.48f), Textos.DescripcionMundo(mundoSelector),
            u * 0.24f, MarronTexto, TextAnchor.MiddleLeft, false, false);
        y += u * 0.55f;

        int cuantos = Levels.NivelesEnMundo(mundoSelector);
        for (int k = 0; k < cuantos; k++)
        {
            int i = primero + k;
            int c = k % cols, f = k / cols;
            Rect rc = new Rect(r.x + gap + c * (celda + gap), y + f * (celda + gap), celda, celda);
            bool libre = gm.NivelDesbloqueado(i);
            bool hecho = gm.NivelCompletado(i);
            bool actual = i == gm.NivelActual;
            Color fondo = actual ? Amarillo : (hecho ? Tema.ColorCompletado(mundoSelector) : Crema);
            if (Boton(rc, fondo, null, null, MarronTexto, libre))
            {
                gm.CargarNivel(i);
                selector = false;
                selectorDesdeMenu = false;
            }
            if (libre) Texto(rc, (k + 1).ToString(), u * 0.5f, MarronTexto, TextAnchor.MiddleCenter, true, false);
            else DibujarCandado(ZonaCandadoNivel(rc, ajuste));
            if (hecho)
                Icono(new Rect(rc.xMax - celda * 0.4f, rc.y + celda * 0.05f, celda * 0.34f, celda * 0.34f),
                    SpriteFactory.IcoCheck, new Color(0.2f, 0.5f, 0.15f));
        }

        Rect rCerrar = new Rect(r.center.x - u * 1.6f, r.yMax - u * 0.22f - hCerrar, u * 3.2f, hCerrar);
        if (Boton(rCerrar, Crema, null, null, MarronTexto)) CerrarSelector();
        Texto(rCerrar, Textos.T("common.close"), Mathf.Max(u * 0.32f, 13f), MarronTexto, TextAnchor.MiddleCenter, true, false);

        GUI.matrix = prev;
    }

    // ------------------------------------------------------------------
    // Transición entre mundos
    // ------------------------------------------------------------------
    bool transicion, transicionCubierta;
    float tTransicion;
    int mundoTransicion;
    System.Action alCubrir;

    const float TCubrir = 0.7f, TTitulo = 2.7f, TFin = 3.4f;

    public void TransicionMundo(int mundo, System.Action cargar)
    {
        transicion = true;
        transicionCubierta = false;
        AudioJuego.Musica(AudioJuego.ParaMundo(mundo));
        tTransicion = Time.time;
        mundoTransicion = mundo;
        alCubrir = cargar;
        victoria = false;
        selector = false;
    }

    void DibujarTransicion()
    {
        float t = Time.time - tTransicion;
        if (!transicionCubierta && t >= TCubrir)
        {
            transicionCubierta = true;
            if (alCubrir != null) alCubrir();      // se carga el nivel mientras la pantalla está tapada
        }
        if (t >= TFin) { transicion = false; return; }

        float a = t < TCubrir ? t / TCubrir : (t < TTitulo ? 1f : 1f - (t - TTitulo) / (TFin - TTitulo));
        var datos = Levels.Mundos[mundoTransicion];
        Color fondo = Tema.ColorTransicion(mundoTransicion);
        Color old = GUI.color;
        GUI.color = new Color(fondo.r, fondo.g, fondo.b, a);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);

        // hojas que caen por la pantalla
        for (int i = 0; i < 36; i++)
        {
            float hx = Lienzo.Hash(i, 5, 31), hv = Lienzo.Hash(i, 6, 31), hd = Lienzo.Hash(i, 7, 31);
            float tam = u * (0.35f + hv * 0.35f);
            float y = Mathf.Repeat(hd * Screen.height + t * Screen.height * (0.25f + hv * 0.2f), Screen.height + tam) - tam;
            float x = hx * Screen.width + Mathf.Sin(t * 2f + i) * u * 0.5f;
            Color c = datos.extra ? Tema.ColorBrilloExtra(i)
                : (datos.invierno ? (i % 2 == 0 ? new Color(0.8f, 0.94f, 1f) : Color.white)
                : (datos.verano ? (i % 2 == 0 ? new Color(1f, 0.82f, 0.3f) : new Color(1f, 0.63f, 0.22f))
                : (datos.otono ? Tema.ColorHojaCayendo(i) : new Color(0.45f, 0.75f, 0.3f))));
            GUI.color = new Color(c.r, c.g, c.b, a);
            Texture adorno = datos.extra ? SpriteFactory.BrilloExtra.texture : (datos.invierno ? SpriteFactory.Copo.texture : (datos.verano ? SpriteFactory.Chispa.texture : SpriteFactory.Hoja.texture));
            GUI.DrawTexture(new Rect(x, y, tam, tam * (0.4f + 0.6f * Mathf.Abs(Mathf.Sin(t * 3f + i)))), adorno);
        }
        GUI.color = old;

        if (t >= TCubrir * 0.8f)
        {
            float k = Ease.OutBack((t - TCubrir * 0.8f) / 0.5f);
            Rect rt = Escalar(new Rect(sa.center.x - u * 4.5f, sa.center.y - u * 1.6f, u * 9f, u * 1.2f), Mathf.Max(0.01f, k));
            Texto(rt, Textos.T("common.world", mundoTransicion + 1), u * 0.9f, new Color(1f, 0.95f, 0.8f, a));
            Texto(new Rect(sa.center.x - u * 4.5f, sa.center.y - u * 0.3f, u * 9f, u * 0.9f), Textos.Mundo(mundoTransicion),
                u * 0.65f, new Color(1f, 0.85f, 0.5f, a));
            Texto(new Rect(sa.center.x - u * 4.5f, sa.center.y + u * 0.6f, u * 9f, u * 0.8f), Textos.DescripcionMundo(mundoTransicion),
                u * 0.32f, new Color(1f, 1f, 1f, a * 0.9f), TextAnchor.MiddleCenter, false);
        }
    }
}
