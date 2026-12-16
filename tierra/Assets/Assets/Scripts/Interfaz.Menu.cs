using UnityEngine;

// Menú principal, pantallas del modo Supervivencia LAN (crear sala, unirse, sala de espera,
// final) y el marcador de la partida (tiempo, vidas y jugadores).
public partial class Interfaz
{
    public Supervivencia sup;

    enum Pantalla { Ninguna, Principal, Online }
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
    }

    public void AbrirOnline()
    {
        pantalla = Pantalla.Online;
        tPantalla = Time.time;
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
    }

    void AlternarDesbloqueo()
    {
        bool activo = gm.AlternarDesbloqueo();
        Mostrar(activo ? "Todos los " + Levels.Todos.Length + " niveles desbloqueados" : "Desbloqueo desactivado: se conserva tu progreso");
    }

    public void CerrarJuego()
    {
        if (sup != null) sup.Salir();
        if (gm != null) gm.CancelarPulsacion();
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
        gm.VolverModoNormal();
        AbrirMenu();
    }

    // ------------------------------------------------------------------
    // Dibujo de las pantallas (se llama al final de OnGUI)
    // ------------------------------------------------------------------
    void DibujarPantallas()
    {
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
        float h = u * (horizontal ? 8.1f : 10.8f);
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
        float contenido = altoKicker + u * 0.2f + hJugar + hLan + 2f * hCompacto + hSalir + gap * 4f;
        float x = acciones.x + u * 0.28f, ancho = acciones.width - u * 0.56f;
        float y = acciones.y + Mathf.Max(u * 0.15f, (acciones.height - contenido) / 2f);
        Texto(new Rect(x, y, ancho, altoKicker), "ELIGE CÓMO JUGAR", u * 0.25f, MenuVerde, TextAnchor.MiddleLeft, true, false);
        y += altoKicker + u * 0.2f;

        int n = gm.NivelParaContinuar();
        string continuar = "Continuar · Mundo " + (Levels.Todos[n].mundo + 1) + " · Nivel " + Levels.NumeroEnMundo(n);
        if (BotonMenu(new Rect(x, y, ancho, hJugar), Amarillo, SpriteFactory.IcoFlecha, "Jugar", continuar, MarronTexto, u * 0.39f)) Jugar();
        y += hJugar + gap;
        if (BotonMenu(new Rect(x, y, ancho, hLan), MenuSuave, SpriteFactory.IcoCorazon, "Supervivencia online", "LAN · hasta " + Supervivencia.MaxJugadores + " jugadores · sin Internet", MarronTexto, u * 0.34f)) AbrirOnline();
        y += hLan + gap;
        if (BotonMenu(new Rect(x, y, ancho, hCompacto), new Color(0.89f, 0.92f, 0.78f), SpriteFactory.IcoNiveles, "Niveles", "Elige un mundo y un nivel", MarronTexto, u * 0.31f)) AbrirNivelesDesdeMenu();
        y += hCompacto + gap;
        bool activo = gm.DesbloqueoActivo;
        string ayuda = activo ? "Pulsa otra vez para bloquear" : "Prueba cualquier nivel";
        if (!Application.isMobilePlatform) ayuda = activo ? "º · pulsa otra vez para bloquear" : "º · prueba cualquier nivel";
        if (BotonMenu(new Rect(x, y, ancho, hCompacto), activo ? new Color(0.86f, 0.76f, 0.93f) : new Color(0.92f, 0.88f, 0.72f),
                activo ? SpriteFactory.IcoCandadoAbierto : SpriteFactory.IcoCandado, activo ? "Bloquear niveles" : "Desbloquear niveles", ayuda, MarronTexto, u * 0.31f)) AlternarDesbloqueo();
        y += hCompacto + gap;
        if (BotonMenu(new Rect(x, y, ancho, hSalir), new Color(0.93f, 0.74f, 0.65f), SpriteFactory.IcoSalir, "Cerrar juego", null, new Color(0.4f, 0.18f, 0.13f), u * 0.3f)) CerrarJuego();

        GUI.matrix = prev;
    }

    void DibujarHeroMenu(Rect r, bool horizontal)
    {
        float margen = u * 0.3f;
        if (horizontal)
        {
            Texto(new Rect(r.x + margen, r.y + u * 0.35f, r.width - 2f * margen, u * 0.3f), "LA GRANJA TE ESPERA", u * 0.22f, MenuDorado, TextAnchor.MiddleCenter, true, false);
            Texto(new Rect(r.x + margen, r.y + u * 0.8f, r.width - 2f * margen, u * 1.45f), "Puzle de\nCultivos", u * 0.66f, MenuClaro);
            Texto(new Rect(r.x + margen, r.y + u * 2.3f, r.width - 2f * margen, u * 0.65f), "Moja toda la tierra\ncon los cubos justos", u * 0.29f, MenuSuave, TextAnchor.MiddleCenter, false, false);
            DibujarCultivosMenu(r.center.x, r.y + u * 4.55f, u * 1.3f, u * 1.35f);
            Texto(new Rect(r.x + margen, r.yMax - u * 0.85f, r.width - 2f * margen, u * 0.4f), "5 MUNDOS · 90 NIVELES", u * 0.26f, MenuDorado, TextAnchor.MiddleCenter, true, false);
        }
        else
        {
            Texto(new Rect(r.x + margen, r.y + u * 0.17f, r.width - 2f * margen, u * 0.65f), "Puzle de Cultivos", u * 0.57f, MenuClaro);
            Texto(new Rect(r.x + margen, r.y + u * 0.8f, r.width - 2f * margen, u * 0.36f), "Moja toda la tierra con los cubos justos", u * 0.25f, MenuSuave, TextAnchor.MiddleCenter, false, false);
            DibujarCultivosMenu(r.center.x, r.y + u * 1.93f, u * 0.72f, u * 0.95f);
        }
        Icono(new Rect(r.x + u * 0.18f, r.y + u * 0.18f, u * 0.22f, u * 0.22f), SpriteFactory.IcoChispa, MenuDorado);
        Icono(new Rect(r.xMax - u * 0.4f, r.yMax - u * 0.4f, u * 0.22f, u * 0.22f), SpriteFactory.IcoChispa, MenuDorado);
    }

    void DibujarCultivosMenu(float centro, float baseY, float tam, float distancia)
    {
        for (int i = 0; i < 3; i++)
        {
            float salto = Mathf.Abs(Mathf.Sin(Time.time * 2.8f + i * 0.9f)) * u * 0.12f;
            float lado = i == 1 ? tam * 1.14f : tam;
            float cx = centro + (i - 1) * distancia;
            Texture ico = i == 1 ? SpriteFactory.IcoCubo : (i == 0 ? SpriteFactory.Maduro.texture : (Tema.Extra ? SpriteFactory.CultivoExtra.texture : SpriteFactory.Girasol.texture));
            Icono(new Rect(cx - lado / 2f, baseY - lado - salto, lado, lado), ico, Color.white);
        }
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

    // ------------------------------------------------------------------
    // Crear o unirse a una sala
    // ------------------------------------------------------------------
    void PantallaOnline()
    {
        Velo(0.5f);
        float w = Mathf.Min(sa.width - u * 0.6f, u * 8.4f);
        float h = u * 10.2f;
        Matrix4x4 prev;
        Rect r = AbrirPanel(w, h, "Supervivencia LAN", out prev);
        float x = r.x + u * 0.5f, ancho = r.width - u * 1f;
        float y = r.y + u * 1.35f;

        if (!sup.Disponible)
        {
            Texto(new Rect(x, y, ancho, u * 5.6f),
                "El modo online no está incluido en esta compilación. Descarga una versión actualizada del juego.\n\n" +
                "Si estás compilando el proyecto desde Unity, consulta README.md.",
                u * 0.32f, MarronTexto, TextAnchor.MiddleCenter, false, false);
            if (Boton(new Rect(r.center.x - u * 1.8f, r.yMax - u * 1.5f, u * 3.6f, u * 1.15f), Crema, SpriteFactory.IcoCasa, "Volver", MarronTexto))
                AbrirMenu();
            GUI.matrix = prev;
            return;
        }

        if (sup.Estado == EstadoOnline.Conectando)
        {
            int puntos = 1 + (int)(Time.time * 3f) % 3;
            Texto(new Rect(x, y + u * 2.5f, ancho, u * 1f), "Conectando" + new string('.', puntos), u * 0.5f, MarronTexto,
                TextAnchor.MiddleCenter, true, false);
            float giro = Time.time * 4f;
            for (int i = 0; i < 8; i++)
            {
                float a = giro + i * Mathf.PI / 4f;
                float t = u * (0.12f + 0.06f * i / 8f);
                Vector2 c = new Vector2(r.center.x + Mathf.Cos(a) * u * 0.6f, y + u * 4.6f + Mathf.Sin(a) * u * 0.6f);
                Icono(new Rect(c.x - t, c.y - t, 2f * t, 2f * t), SpriteFactory.Circulo.texture, new Color(0.33f, 0.6f, 0.25f, i / 8f));
            }
            if (Boton(new Rect(r.center.x - u * 1.8f, r.yMax - u * 1.45f, u * 3.6f, u * 1.15f), Crema, SpriteFactory.IcoCasa, "Cancelar", MarronTexto))
                sup.Salir();
            GUI.matrix = prev;
            return;
        }

        Texto(new Rect(x, y, ancho, u * 0.5f), "Tu nombre", u * 0.3f, MarronTexto, TextAnchor.MiddleLeft, true, false);
        y += u * 0.55f;
        Campo(new Rect(x, y, ancho, u * 0.9f), ref nombreJugador, 12, false);
        y += u * 1.2f;

        bool hayNombre = !string.IsNullOrEmpty(nombreJugador) && nombreJugador.Trim().Length > 0;
        if (Boton(new Rect(x, y, ancho, u * 1.2f), Amarillo, SpriteFactory.IcoCorazon, "Crear sala nueva", MarronTexto, hayNombre))
        {
            PlayerPrefs.SetString("PuzleCultivos_Nombre", nombreJugador);
            GUIUtility.keyboardControl = 0;
            sup.CrearSala(nombreJugador);
        }
        y += u * 1.5f;

        Texto(new Rect(x, y, ancho, u * 0.5f), "— código o IP del anfitrión —", u * 0.28f, MarronTexto, TextAnchor.MiddleCenter, false, false);
        y += u * 0.6f;
        float wCampo = ancho - u * 2.9f;
        Campo(new Rect(x, y + u * 0.15f, wCampo, u * 0.9f), ref codigoSala, 15, true);
        bool hayCodigo = !string.IsNullOrEmpty(codigoSala) && codigoSala.Trim().Length > 0;
        if (Boton(new Rect(x + wCampo + u * 0.2f, y, u * 2.7f, u * 1.2f), Crema, SpriteFactory.IcoFlecha, "Unirse", MarronTexto,
                hayNombre && hayCodigo))
        {
            PlayerPrefs.SetString("PuzleCultivos_Nombre", nombreJugador);
            GUIUtility.keyboardControl = 0;
            sup.Unirse(codigoSala, nombreJugador);
        }
        y += u * 1.45f;

        if (string.IsNullOrEmpty(sup.Error))
        {
            string ayuda = hayNombre ? "Misma red Wi-Fi o cable. No hace falta Internet." : "Escribe tu nombre para empezar";
            Texto(new Rect(x, y, ancho, u * 0.6f), ayuda, u * 0.27f, MarronTexto, TextAnchor.MiddleCenter, false, false);
        }
        else
            Texto(new Rect(x, y, ancho, u * 1.6f), sup.Error, u * 0.26f, RojoVida, TextAnchor.UpperCenter, true, false);

        if (Boton(new Rect(r.center.x - u * 1.8f, r.yMax - u * 1.45f, u * 3.6f, u * 1.15f), Crema, SpriteFactory.IcoCasa, "Volver", MarronTexto))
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
        Rect r = AbrirPanel(w, h, "Sala de supervivencia LAN", out prev);
        float x = r.x + u * 0.5f, ancho = r.width - u * 1f;
        float y = r.y + u * 1.3f;

        Texto(new Rect(x, y, ancho, u * 0.4f), "Código de la sala", u * 0.28f, MarronTexto, TextAnchor.MiddleCenter, false, false);
        y += u * 0.4f;
        string codigo = string.IsNullOrEmpty(sup.Codigo) ? "..." : sup.Codigo;
        Rect rc = new Rect(x + u * 0.4f, y, ancho - u * 0.8f, u * 1f);
        Caja(rc, new Color(0.2f, 0.14f, 0.08f));
        Texto(rc, string.Join(" ", System.Array.ConvertAll(codigo.ToCharArray(), c => c.ToString())), u * 0.6f, new Color(1f, 0.88f, 0.4f));
        y += u * 1.08f;
        string ip = string.IsNullOrEmpty(sup.Direccion) ? "..." : sup.Direccion;
        string info = "IP: " + ip + " · UDP " + RedLan.Puerto;
        if (RedLan.EsLoopback(sup.Direccion)) info += " · solo este equipo";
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
                if (i == 0) { GUIUtility.systemCopyBuffer = sup.Codigo; Mostrar("Código copiado"); }
                else if (i == 1) { GUIUtility.systemCopyBuffer = sup.Direccion; Mostrar("IP copiada"); }
                else sup.SiguienteDireccion();
            }
            Texto(boton, i == 0 ? "Copiar código" : (i == 1 ? "Copiar IP" : "Otra IP"), u * 0.26f,
                MarronTexto, TextAnchor.MiddleCenter, true, false);
        }
        y += u * 0.95f;

        Texto(new Rect(x, y, ancho, u * 0.5f), "Jugadores (" + sup.Jugadores.Count + "/" + Supervivencia.MaxJugadores + ")",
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
                string extra = (j.id == 0 ? "  · anfitrión" : "") + (yo ? "  (tú)" : "");
                Texto(new Rect(fila.x + u * 0.8f, fila.y, fila.width - u * 0.9f, fila.height), j.nombre + extra, u * 0.32f,
                    MarronTexto, TextAnchor.MiddleLeft, true, false);
            }
            else
            {
                Caja(fila, new Color(0f, 0f, 0f, 0.07f));
                Texto(fila, "esperando jugador...", u * 0.26f, new Color(MarronTexto.r, MarronTexto.g, MarronTexto.b, 0.5f),
                    TextAnchor.MiddleCenter, false, false);
            }
            y += u * 0.85f;
        }

        y += u * 0.15f;
        if (sup.EsAnfitrion)
        {
            string txt = sup.Jugadores.Count <= 1 ? "Empezar (solo)" : "¡Empezar!";
            if (Boton(new Rect(x, y, ancho, u * 1.2f), Amarillo, SpriteFactory.IcoFlecha, txt, MarronTexto, sup.PuedeEmpezar))
                sup.Empezar();
        }
        else
        {
            int puntos = 1 + (int)(Time.time * 2f) % 3;
            Texto(new Rect(x, y, ancho, u * 1.2f), "Esperando a que el anfitrión empiece" + new string('.', puntos), u * 0.3f,
                MarronTexto, TextAnchor.MiddleCenter, false, false);
        }

        if (Boton(new Rect(r.center.x - u * 1.8f, r.yMax - u * 1.4f, u * 3.6f, u * 1.1f), Crema, SpriteFactory.IcoCasa, "Salir", MarronTexto))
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
            Texto(new Rect(fila.x + u * 0.15f, fila.y, u * 0.8f, fila.height), (i + 1) + "º", u * 0.36f, MarronTexto,
                TextAnchor.MiddleLeft, true, false);
            Texto(new Rect(fila.x + u * 0.9f, fila.y, fila.width - u * 3f, fila.height), j.nombre + (j.id == sup.MiId ? " (tú)" : ""),
                u * 0.32f, MarronTexto, TextAnchor.MiddleLeft, true, false);
            string detalle = j.vidas > 0 ? "sobrevive" : (j.desconectado ? "se fue" : "ronda " + j.rondaEliminado);
            Texto(new Rect(fila.xMax - u * 2.1f, fila.y, u * 2f, fila.height), detalle, u * 0.26f, MarronTexto, TextAnchor.MiddleRight, false, false);
            y += u * 0.85f;
        }

        float by = r.yMax - u * 1.45f;
        float bw = (ancho - u * 0.3f) / 2f;
        if (sup.EsAnfitrion)
        {
            if (Boton(new Rect(x, by, bw, u * 1.15f), Amarillo, SpriteFactory.IcoReiniciar, "Otra partida", MarronTexto, sup.PuedeEmpezar))
                sup.Empezar();
        }
        else
            Texto(new Rect(x, by, bw, u * 1.15f), "El anfitrión puede empezar otra", u * 0.25f, MarronTexto, TextAnchor.MiddleCenter, false, false);
        if (Boton(new Rect(x + bw + u * 0.3f, by, bw, u * 1.15f), Crema, SpriteFactory.IcoCasa, "Salir", MarronTexto))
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
        Texto(cab, "Fin de la partida", u * 0.48f, Color.white);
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
        Texto(new Rect(px, panel.y + u * 0.08f, u * 3f, u * 0.5f), "Ronda " + Mathf.Max(1, sup.Ronda), u * 0.4f,
            Tema.TituloNivel, TextAnchor.MiddleLeft);
        int faltan = gm.TotalFertil - gm.Mojadas;
        Texto(new Rect(px, panel.y + u * 0.55f, u * 3f, u * 0.4f), faltan > 0 ? "faltan " + faltan : "¡todo mojado!", u * 0.27f,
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
            Texto(new Rect(sa.center.x - u * 4f, sa.center.y - u * 2.4f, u * 8f, u * 1f), "Ronda " + sup.Ronda, u * 0.6f, Color.white);
            Texto(Escalar(new Rect(sa.center.x - u * 2f, sa.center.y - u * 1.2f, u * 4f, u * 2.4f), s), num.ToString(), u * 1.8f,
                new Color(1f, 0.9f, 0.4f, Mathf.Clamp01(frac * 2f + 0.3f)));
            Texto(new Rect(sa.center.x - u * 4f, sa.center.y + u * 1.3f, u * 8f, u * 0.8f),
                "Tienes " + Mathf.RoundToInt(sup.TiempoTotal) + " segundos", u * 0.36f, Color.white);
            return;
        }

        if (sup.Fase == FaseRonda.Jugando && sup.TiempoTotal - sup.TiempoRestante < 0.7f)
        {
            float k = (sup.TiempoTotal - sup.TiempoRestante) / 0.7f;
            Texto(Escalar(new Rect(sa.center.x - u * 3f, sa.center.y - u * 1.2f, u * 6f, u * 2.4f), 1f + k),
                "¡YA!", u * 1.4f, new Color(1f, 0.95f, 0.5f, 1f - k));
        }

        string aviso = null;
        Color color = new Color(0.1f, 0.15f, 0.1f, 0.9f);
        if (sup.Fase == FaseRonda.Esperando)
        {
            if (!sup.YoVivo) aviso = "Estás eliminado: mirando la partida";
            else if (sup.YoResolvi) { aviso = "¡Resuelto en " + sup.MisSegundos.ToString("0.0") + " s! Esperando a los demás..."; color = new Color(0.2f, 0.45f, 0.15f, 0.92f); }
            else { aviso = "¡Se acabó el tiempo! Pierdes una vida"; color = new Color(0.6f, 0.16f, 0.12f, 0.92f); }
        }
        else if (sup.Fase == FaseRonda.Resultados)
        {
            aviso = "Ronda " + sup.Ronda + " terminada. " + sup.TextoResultados;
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
