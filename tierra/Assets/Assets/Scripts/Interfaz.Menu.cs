using UnityEngine;

// Menú principal, pantallas del modo Supervivencia LAN (crear sala, unirse, sala de espera,
// final) y el marcador de la partida (tiempo, vidas y jugadores).
public partial class Interfaz
{
    public Supervivencia sup;

    enum Pantalla { Ninguna, Principal, Online, Ajustes }
    Pantalla pantalla = Pantalla.Ninguna;
    float tPantalla;
    string nombreJugador, codigoSala = "";
    GUIStyle sCampo;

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
        if (nombreJugador == null) nombreJugador = PlayerPrefs.GetString("PuzleCultivos_Nombre", "");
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

    void Campo(Rect r, ref string valor, int maximo, bool mayusculas)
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
        sCampo.fontSize = Mathf.RoundToInt(u * 0.42f);
        Caja(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), new Color(0.55f, 0.42f, 0.3f));
        string nuevo = GUI.TextField(r, valor ?? "", maximo, sCampo);
        if (mayusculas) nuevo = nuevo.ToUpperInvariant();
        valor = nuevo;
    }

    // ------------------------------------------------------------------
    // Menú principal
    // ------------------------------------------------------------------
    void PantallaPrincipal()
    {
        Velo(0.6f);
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
        if (BotonMenu(new Rect(x, y, ancho, hJugar), Amarillo, SpriteFactory.IcoFlecha, Textos.T("menu.play"), continuar, MarronTexto, u * 0.39f)) Jugar();
        y += hJugar + gap;
        if (BotonMenu(new Rect(x, y, ancho, hLan), MenuSuave, SpriteFactory.IcoCorazon, Textos.T("menu.online"), Textos.T("menu.onlineHint", Supervivencia.MaxJugadores), MarronTexto, u * 0.34f)) AbrirOnline();
        y += hLan + gap;
        if (BotonMenu(new Rect(x, y, ancho, hCompacto), new Color(0.89f, 0.92f, 0.78f), SpriteFactory.IcoNiveles, Textos.T("menu.levels"), Textos.T("menu.levelsHint"), MarronTexto, u * 0.31f)) AbrirNivelesDesdeMenu();
        y += hCompacto + gap;
        if (BotonMenu(new Rect(x, y, ancho, hCompacto), new Color(0.89f, 0.92f, 0.78f), SpriteFactory.IcoAjustes, Textos.T("menu.settings"), Textos.T("menu.settingsHint"), MarronTexto, u * 0.31f)) AbrirAjustes();
        y += hCompacto + gap;
        if (BotonMenu(new Rect(x, y, ancho, hSalir), new Color(0.93f, 0.74f, 0.65f), SpriteFactory.IcoSalir, Textos.T("menu.exit"), null, new Color(0.4f, 0.18f, 0.13f), u * 0.3f)) CerrarJuego();

        GUI.matrix = prev;
    }

    Texture2D logoHorta;
    bool logoHortaCargado;

    void DibujarHeroMenu(Rect r, bool horizontal)
    {
        if (!logoHortaCargado)
        {
            logoHorta = Resources.Load<Texture2D>("LogoHorta");
            logoHortaCargado = true;
        }
        float margen = u * 0.3f;
        if (horizontal)
        {
            Texto(new Rect(r.x + margen, r.y + u * 0.38f, r.width - 2f * margen, u * 0.3f), Textos.T("menu.kicker"), u * 0.22f, MenuDorado, TextAnchor.MiddleCenter, true, false);
            DibujarNombreLogo(new Rect(r.x + margen, r.y + u * 0.8f, r.width - 2f * margen, u * 0.85f), u * 0.76f, TextAnchor.MiddleCenter);
            Texto(new Rect(r.x + margen, r.y + u * 1.72f, r.width - 2f * margen, u * 0.7f), Textos.T("menu.tagline"), u * 0.27f, MenuSuave, TextAnchor.MiddleCenter, false, false);
            float tam = Mathf.Min(r.width - 2f * margen, u * 3.4f);
            DibujarEmblema(new Rect(r.center.x - tam / 2f, r.y + u * 2.8f, tam, tam));
            Texto(new Rect(r.x + margen, r.yMax - u * 0.85f, r.width - 2f * margen, u * 0.4f), Textos.T("menu.stats"), u * 0.26f, MenuDorado, TextAnchor.MiddleCenter, true, false);
        }
        else
        {
            float tam = Mathf.Min(u * 1.7f, r.height - u * 0.4f);
            DibujarEmblema(new Rect(r.x + u * 0.25f, r.center.y - tam / 2f, tam, tam));
            float x = r.x + u * 0.35f + tam, ancho = Mathf.Max(1f, r.xMax - margen - x);
            DibujarNombreLogo(new Rect(x, r.y + u * 0.38f, ancho, u * 0.72f), u * 0.64f, TextAnchor.MiddleLeft);
            Texto(new Rect(x, r.y + u * 1.1f, ancho, u * 0.7f), Textos.T("menu.tagline"), u * 0.25f, MenuSuave, TextAnchor.MiddleLeft, false, false);
        }
    }

    void DibujarEmblema(Rect r)
    {
        if (logoHorta != null) Icono(r, logoHorta, Color.white);
        else Icono(r, SpriteFactory.Maduro.texture, Color.white);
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

    bool BotonMenu(Rect r, Color fondo, Texture icono, string titulo, string detalle, Color texto, float tam)
    {
        bool pulsado = Boton(r, fondo, null, null, texto);
        float lado = Mathf.Min(r.height * 0.62f, u * 0.7f);
        float x = r.x + u * 0.2f;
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
        float w = Mathf.Min(sa.width - u * 0.6f, u * 8.4f);
        float h = u * 10.2f;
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

        Texto(new Rect(x, y, ancho, u * 0.5f), Textos.T("online.name"), u * 0.3f, MarronTexto, TextAnchor.MiddleLeft, true, false);
        y += u * 0.55f;
        Campo(new Rect(x, y, ancho, u * 0.9f), ref nombreJugador, 12, false);
        y += u * 1.2f;

        bool hayNombre = !string.IsNullOrEmpty(nombreJugador) && nombreJugador.Trim().Length > 0;
        if (Boton(new Rect(x, y, ancho, u * 1.2f), Amarillo, SpriteFactory.IcoCorazon, Textos.T("online.create"), MarronTexto, hayNombre))
        {
            PlayerPrefs.SetString("PuzleCultivos_Nombre", nombreJugador);
            GUIUtility.keyboardControl = 0;
            sup.CrearSala(nombreJugador);
        }
        y += u * 1.5f;

        Texto(new Rect(x, y, ancho, u * 0.5f), Textos.T("online.codePrompt"), u * 0.28f, MarronTexto, TextAnchor.MiddleCenter, false, false);
        y += u * 0.6f;
        float wCampo = ancho - u * 2.9f;
        Campo(new Rect(x, y + u * 0.15f, wCampo, u * 0.9f), ref codigoSala, 15, true);
        bool hayCodigo = !string.IsNullOrEmpty(codigoSala) && codigoSala.Trim().Length > 0;
        if (Boton(new Rect(x + wCampo + u * 0.2f, y, u * 2.7f, u * 1.2f), Crema, SpriteFactory.IcoFlecha, Textos.T("online.join"), MarronTexto,
                hayNombre && hayCodigo))
        {
            PlayerPrefs.SetString("PuzleCultivos_Nombre", nombreJugador);
            GUIUtility.keyboardControl = 0;
            sup.Unirse(codigoSala, nombreJugador);
        }
        y += u * 1.45f;

        if (string.IsNullOrEmpty(sup.Error))
        {
            string ayuda = Textos.T(hayNombre ? "online.help" : "online.nameHelp");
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
        float w = Mathf.Min(sa.width - u * 0.6f, u * 8.4f);
        float h = u * 11f;
        Matrix4x4 prev;
        Rect r = AbrirPanel(w, h, Textos.T("online.roomTitle"), out prev);
        BotonAjustesPanel(r);
        float x = r.x + u * 0.5f, ancho = r.width - u * 1f;
        float y = r.y + u * 1.3f;

        Texto(new Rect(x, y, ancho, u * 0.4f), Textos.T("online.code"), u * 0.28f, MarronTexto, TextAnchor.MiddleCenter, false, false);
        y += u * 0.4f;
        string codigo = string.IsNullOrEmpty(sup.Codigo) ? "..." : sup.Codigo;
        Rect rc = new Rect(x + u * 0.4f, y, ancho - u * 0.8f, u * 1f);
        Caja(rc, new Color(0.2f, 0.14f, 0.08f));
        Texto(rc, string.Join(" ", System.Array.ConvertAll(codigo.ToCharArray(), c => c.ToString())), u * 0.6f, new Color(1f, 0.88f, 0.4f));
        y += u * 1.08f;
        string ip = string.IsNullOrEmpty(sup.Direccion) ? "..." : sup.Direccion;
        string info = "IP: " + ip + " · UDP " + RedLan.Puerto;
        if (RedLan.EsLoopback(sup.Direccion)) info += Textos.T("online.loopback");
        Texto(new Rect(x, y, ancho, u * 0.35f), info, u * 0.25f, MarronTexto, TextAnchor.MiddleCenter, false, false);
        y += u * 0.42f;

        bool otra = sup.EsAnfitrion && sup.TieneVariasDirecciones;
        int botones = otra ? 3 : 2;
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

        Texto(new Rect(x, y, ancho, u * 0.5f), Textos.T("online.players", sup.Jugadores.Count, Supervivencia.MaxJugadores),
            u * 0.32f, MarronTexto, TextAnchor.MiddleLeft, true, false);
        y += u * 0.55f;
        for (int i = 0; i < Supervivencia.MaxJugadores; i++)
        {
            Rect fila = new Rect(x, y, ancho, u * 0.75f);
            if (i < sup.Jugadores.Count)
            {
                var j = sup.Jugadores[i];
                bool yo = j.id == sup.MiId;
                Caja(fila, yo ? new Color(1f, 0.85f, 0.45f) : new Color(0.9f, 0.85f, 0.72f));
                Icono(new Rect(fila.x + u * 0.12f, fila.y + u * 0.1f, u * 0.55f, u * 0.55f), SpriteFactory.IcoCorazon, Color.white);
                string extra = (j.id == 0 ? Textos.T("online.host") : "") + (yo ? Textos.T("online.you") : "");
                Texto(new Rect(fila.x + u * 0.8f, fila.y, fila.width - u * 0.9f, fila.height), j.nombre + extra, u * 0.32f,
                    MarronTexto, TextAnchor.MiddleLeft, true, false);
            }
            else
            {
                Caja(fila, new Color(0f, 0f, 0f, 0.07f));
                Texto(fila, Textos.T("online.waitPlayer"), u * 0.26f, new Color(MarronTexto.r, MarronTexto.g, MarronTexto.b, 0.5f),
                    TextAnchor.MiddleCenter, false, false);
            }
            y += u * 0.85f;
        }

        y += u * 0.15f;
        if (sup.EsAnfitrion)
        {
            string txt = Textos.T(sup.Jugadores.Count <= 1 ? "online.startSolo" : "online.start");
            if (Boton(new Rect(x, y, ancho, u * 1.2f), Amarillo, SpriteFactory.IcoFlecha, txt, MarronTexto, sup.PuedeEmpezar))
                sup.Empezar();
        }
        else
        {
            int puntos = 1 + (int)(Time.time * 2f) % 3;
            Texto(new Rect(x, y, ancho, u * 1.2f), Textos.T("online.waitHost") + new string('.', puntos), u * 0.3f,
                MarronTexto, TextAnchor.MiddleCenter, false, false);
        }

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
        float h = u * 9.4f;
        Matrix4x4 prev;
        Rect r = AbrirPanelFinal(w, h, out prev);
        float x = r.x + u * 0.5f, ancho = r.width - u * 1f;
        float y = r.y + u * 1.3f;

        Texto(new Rect(x, y, ancho, u * 1f), sup.TextoFinal, u * 0.55f, new Color(0.75f, 0.45f, 0.1f));
        y += u * 1.15f;

        // clasificación: más vidas primero, luego quien aguantó más rondas
        var orden = new System.Collections.Generic.List<JugadorInfo>(sup.Jugadores);
        orden.Sort((a, b) =>
        {
            int c = b.vidas.CompareTo(a.vidas);
            if (c != 0) return c;
            int ra = a.rondaEliminado == 0 ? int.MaxValue : a.rondaEliminado;
            int rb = b.rondaEliminado == 0 ? int.MaxValue : b.rondaEliminado;
            return rb.CompareTo(ra);
        });
        for (int i = 0; i < orden.Count; i++)
        {
            var j = orden[i];
            Rect fila = new Rect(x, y, ancho, u * 0.75f);
            Caja(fila, i == 0 ? new Color(1f, 0.85f, 0.45f) : new Color(0.9f, 0.85f, 0.72f));
            Texto(new Rect(fila.x + u * 0.15f, fila.y, u * 0.8f, fila.height), Textos.Posicion(i + 1), u * 0.36f, MarronTexto,
                TextAnchor.MiddleLeft, true, false);
            Texto(new Rect(fila.x + u * 0.9f, fila.y, fila.width - u * 3f, fila.height), j.nombre + (j.id == sup.MiId ? Textos.T("online.you") : ""),
                u * 0.32f, MarronTexto, TextAnchor.MiddleLeft, true, false);
            string detalle = j.vidas > 0 ? Textos.T("online.survives") : (j.desconectado ? Textos.T("online.left") : Textos.T("online.roundShort", j.rondaEliminado));
            Texto(new Rect(fila.xMax - u * 2.1f, fila.y, u * 2f, fila.height), detalle, u * 0.26f, MarronTexto, TextAnchor.MiddleRight, false, false);
            y += u * 0.85f;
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
        Texto(new Rect(px, panel.y + u * 0.08f, u * 3f, u * 0.5f), Textos.T("common.round", Mathf.Max(1, sup.Ronda)), u * 0.4f,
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

        // vidas y cubos
        var yo = sup.Yo;
        int vidas = yo != null ? yo.vidas : 0;
        float tc = u * 0.42f;
        float xv = panel.xMax - u * 0.25f - 3f * tc - 2f * u * 0.05f;
        for (int i = 0; i < Supervivencia.VidasIniciales; i++)
            Icono(new Rect(xv + i * (tc + u * 0.05f), panel.y + u * 0.3f, tc, tc),
                i < vidas ? SpriteFactory.IcoCorazon : SpriteFactory.IcoCorazonVacio, Color.white);
        float cw = u * 1.6f;
        Rect rCubos = new Rect(xv - cw - u * 0.15f, panel.y + u * 0.1f, cw, u * 0.8f);
        Contador(rCubos, SpriteFactory.IcoCubo, "×" + gm.CubosRestantes, pulsoCubos, pulsoError);

        // jugadores
        int n = Mathf.Max(1, sup.Jugadores.Count);
        float gap = u * 0.1f;
        float chip = Mathf.Min(u * 2.4f, (panel.width - u * 0.4f - (n - 1) * gap) / n);
        float x0 = panel.center.x - (n * chip + (n - 1) * gap) / 2f;
        for (int i = 0; i < sup.Jugadores.Count; i++)
        {
            var j = sup.Jugadores[i];
            Rect rc = new Rect(x0 + i * (chip + gap), panel.y + u * 1.02f, chip, u * 0.72f);
            DibujarFicha(rc, j);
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

    void DibujarFicha(Rect rc, JugadorInfo j)
    {
        bool yo = j.id == sup.MiId;
        float a = j.Vivo ? 1f : 0.45f;
        Color fondo = yo ? new Color(1f, 0.85f, 0.45f, 0.95f * a) : new Color(0.95f, 0.9f, 0.8f, 0.9f * a);
        Caja(rc, fondo);
        Color txt = new Color(MarronTexto.r, MarronTexto.g, MarronTexto.b, a);
        Texto(new Rect(rc.x + u * 0.1f, rc.y + u * 0.02f, rc.width - u * 0.55f, rc.height * 0.5f), j.nombre, u * 0.24f, txt,
            TextAnchor.MiddleLeft, true, false);
        float tc = rc.height * 0.36f;
        for (int i = 0; i < Supervivencia.VidasIniciales; i++)
            Icono(new Rect(rc.x + u * 0.1f + i * (tc + 2f), rc.y + rc.height * 0.55f, tc, tc),
                i < j.vidas ? SpriteFactory.IcoCorazon : SpriteFactory.IcoCorazonVacio, new Color(1f, 1f, 1f, a));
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
            Texto(new Rect(sa.center.x - u * 4f, sa.center.y - u * 2.4f, u * 8f, u * 1f), Textos.T("common.round", sup.Ronda), u * 0.6f, Color.white);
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
            if (!sup.YoVivo) aviso = Textos.T("online.eliminated");
            else if (sup.YoResolvi) { aviso = Textos.T("online.resolved", Textos.Numero(sup.MisSegundos)); color = new Color(0.2f, 0.45f, 0.15f, 0.92f); }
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
