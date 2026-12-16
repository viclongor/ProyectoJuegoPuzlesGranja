using UnityEngine;

// Ventana emergente "Cómo jugar" con un vídeo animado que se reproduce en bucle.
// El vídeo se dibuja en tiempo real con los mismos gráficos del juego: no necesita ningún
// archivo de vídeo y se ve igual en móvil y en ordenador.
// Hay un guion por mundo: riego, tierra árida, piedras muro, cubos congelados y el desafío combinado.
public partial class Interfaz
{
    bool tutorial;
    float tAbrirTutorial;   // para la animación de la ventana
    float tTutorial;        // inicio del vídeo (se reinicia con "Ver de nuevo")
    Guion guion;

    struct Subtitulo
    {
        public float ini, fin;
        public string texto;
        public Subtitulo(float i, float f, string t) { ini = i; fin = f; texto = t; }
    }

    class Guion
    {
        public string titulo;
        public bool otono, verano, invierno, extra;
        public string[] mapa;                 // de arriba abajo: '.' tierra, 'A' árida, '#' roca, 'M' muro
        public Vector2Int[] cubos;            // dónde se echa cada cubo...
        public float[] tCubos;                // ...y cuándo
        public Vector2Int toqueMal;           // casilla que se toca por error (tiembla en rojo)
        public float tToqueMal = -1f;
        public float tSombra0 = -1f, tSombra1 = -1f;   // resaltar la tierra tapada por los muros
        public float tCultivos, tCartel, duracion;
        public Subtitulo[] subtitulos;
        public float[] manoT;                 // recorrido de la mano (tiempo, casilla)
        public Vector2[] manoP;

        public int W { get { return mapa[0].Length; } }
        public int H { get { return mapa.Length; } }
        public char En(int x, int y) { return mapa[H - 1 - y][x]; }
        public Vector2 Fuera { get { return new Vector2(W + 1.5f, -1.8f); } }

        public bool Alcanza(Vector2Int w, int tx, int ty)
        {
            return ReglasRiego.Alcanza(w.x, w.y, tx, ty, (mx, my) => mx >= 0 && my >= 0 && mx < W && my < H && En(mx, my) == 'M');
        }

        public bool EsFertil(int x, int y) { return x >= 0 && y >= 0 && x < W && y < H && ReglasRiego.EsFertil(ReglasRiego.DesdeCaracter(En(x, y))); }

        float TiempoLlegada(int i, int x, int y)
        {
            if (!EsFertil(cubos[i].x, cubos[i].y) || !Alcanza(cubos[i], x, y)) return 999f;
            int d = Mathf.Max(Mathf.Abs(x - cubos[i].x), Mathf.Abs(y - cubos[i].y));
            return tCubos[i] + 0.4f + d * 0.12f;
        }

        bool Distinto(int i)
        {
            for (int j = 0; j < cubos.Length; j++)
                if (j != i && cubos[j] == cubos[i] && (tCubos[j] < tCubos[i] || (tCubos[j] == tCubos[i] && j < i))) return false;
            return true;
        }

        // Momento en que se moja la casilla (999 si nunca). La tierra árida necesita dos posiciones distintas.
        public float TiempoMojado(int x, int y)
        {
            if (!EsFertil(x, y)) return 999f;
            int necesita = ReglasRiego.Requiere(ReglasRiego.DesdeCaracter(En(x, y)));
            float primero = 999f, segundo = 999f;
            for (int i = 0; i < cubos.Length; i++)
            {
                if (!Distinto(i)) continue;
                float t = TiempoLlegada(i, x, y);
                if (t < primero) { segundo = primero; primero = t; }
                else if (t < segundo) segundo = t;
            }
            return necesita == 2 ? segundo : primero;
        }

        public int Fuentes(int x, int y, float tv)
        {
            int n = 0;
            for (int i = 0; i < cubos.Length; i++)
                if (Distinto(i) && tv >= TiempoLlegada(i, x, y)) n++;
            return n;
        }

        public bool EsCubo(int x, int y)
        {
            foreach (var c in cubos) if (c.x == x && c.y == y) return true;
            return false;
        }
    }

    // ------------------------------------------------------------------
    // Guiones
    // ------------------------------------------------------------------
    static Guion guionPrimavera, guionOtono, guionVerano, guionInvierno, guionExtra;

    static Guion GuionPrimavera()
    {
        if (guionPrimavera != null) return guionPrimavera;
        var p1 = new Vector2Int(1, 1); var p2 = new Vector2Int(4, 1); var roca = new Vector2Int(3, 0);
        var g = new Guion
        {
            titulo = "Cómo jugar",
            otono = false,
            mapa = new[] { "..#...", "......", "...#.." },
            cubos = new[] { p1, p2 },
            tCubos = new[] { 3.0f, 7.1f },
            toqueMal = roca,
            tToqueMal = 5.5f,
            tCultivos = 8.3f,
            tCartel = 10.1f,
            duracion = 13.5f,
            subtitulos = new[]
            {
                new Subtitulo(0f, 2f, "Objetivo: moja toda la tierra marrón"),
                new Subtitulo(2f, 3.3f, "Toca la tierra para echar un cubo de agua"),
                new Subtitulo(3.3f, 5f, "Cada cubo moja 2 casillas a su alrededor"),
                new Subtitulo(5f, 6.3f, "Las rocas no se pueden mojar"),
                new Subtitulo(6.3f, 8.3f, "Tienes pocos cubos: ¡piensa bien dónde ponerlos!"),
                new Subtitulo(8.3f, 10.1f, "Con toda la tierra mojada, los cultivos crecen solos"),
                new Subtitulo(10.1f, 13.5f, "¡Y así se gana el nivel!"),
            },
            manoT = new[] { 0f, 2.0f, 2.8f, 4.5f, 5.25f, 6.2f, 6.9f, 7.8f, 8.6f, 13.5f },
        };
        Vector2 f = g.Fuera;
        g.manoP = new[] { f, f, (Vector2)p1, (Vector2)p1, (Vector2)roca, (Vector2)roca, (Vector2)p2, (Vector2)p2, f, f };
        guionPrimavera = g;
        return g;
    }

    static Guion GuionOtono()
    {
        if (guionOtono != null) return guionOtono;
        var abajo = new Vector2Int(2, 0); var arriba = new Vector2Int(2, 2);
        var g = new Guion
        {
            titulo = "Mundo 3: la piedra muro",
            otono = true,
            mapa = new[] { ".....", "..M..", "....." },
            cubos = new[] { abajo, arriba },
            tCubos = new[] { 3.0f, 7.2f },
            tSombra0 = 3.9f,
            tSombra1 = 7.4f,
            tCultivos = 8.4f,
            tCartel = 10.2f,
            duracion = 13.5f,
            subtitulos = new[]
            {
                new Subtitulo(0f, 2f, "En otoño aparecen las piedras muro"),
                new Subtitulo(2f, 3.6f, "Echa un cubo justo debajo del muro..."),
                new Subtitulo(3.6f, 6.3f, "...el muro corta el agua: la tierra de detrás no se moja"),
                new Subtitulo(6.3f, 8.4f, "Moja esa tierra desde el otro lado"),
                new Subtitulo(8.4f, 10.2f, "¡Todo mojado! Las calabazas crecen solas"),
                new Subtitulo(10.2f, 13.5f, "Usa los muros a tu favor... ¡o rodéalos!"),
            },
            manoT = new[] { 0f, 2.0f, 2.8f, 6.3f, 7.0f, 7.9f, 8.7f, 13.5f },
        };
        Vector2 f = g.Fuera;
        g.manoP = new[] { f, f, (Vector2)abajo, (Vector2)abajo, (Vector2)arriba, (Vector2)arriba, f, f };
        guionOtono = g;
        return g;
    }

    static Guion GuionVerano()
    {
        if (guionVerano != null) return guionVerano;
        var p1 = new Vector2Int(1, 1); var p2 = new Vector2Int(3, 1);
        var g = new Guion
        {
            titulo = "Mundo 2: la tierra árida",
            verano = true,
            mapa = new[] { "#...#", "..A..", "#...#" },
            cubos = new[] { p1, p2 },
            tCubos = new[] { 3f, 7.1f },
            tCultivos = 8.3f,
            tCartel = 10.1f,
            duracion = 13.5f,
            subtitulos = new[]
            {
                new Subtitulo(0f, 2f, "En verano, la tierra agrietada está árida"),
                new Subtitulo(2f, 3.6f, "Echa un cubo: el agua llega hasta la casilla árida"),
                new Subtitulo(3.6f, 6.3f, "Un solo cubo no basta: mira el indicador con un círculo lleno"),
                new Subtitulo(6.3f, 8.3f, "Haz que un segundo cubo distinto llegue a la misma casilla"),
                new Subtitulo(8.3f, 10.1f, "¡Los dos círculos llenos! La tierra árida ya está mojada"),
                new Subtitulo(10.1f, 13.5f, "Los girasoles crecen cuando toda la tierra está mojada"),
            },
            manoT = new[] { 0f, 2f, 2.8f, 6.3f, 6.9f, 7.8f, 8.6f, 13.5f },
        };
        Vector2 f = g.Fuera;
        g.manoP = new[] { f, f, (Vector2)p1, (Vector2)p1, (Vector2)p2, (Vector2)p2, f, f };
        guionVerano = g;
        return g;
    }

    static Guion GuionInvierno()
    {
        if (guionInvierno != null) return guionInvierno;
        var p1 = new Vector2Int(1, 1); var p2 = new Vector2Int(4, 1);
        var g = new Guion
        {
            titulo = "Mundo 4: el agua se congela",
            invierno = true,
            mapa = new[] { "..#...", "......", "...#.." },
            cubos = new[] { p1, p2 },
            tCubos = new[] { 3f, 7.1f },
            toqueMal = p1,
            tToqueMal = 5.5f,
            tCultivos = 8.3f,
            tCartel = 10.1f,
            duracion = 13.5f,
            subtitulos = new[]
            {
                new Subtitulo(0f, 2f, "En invierno, cada cubo se congela al colocarlo"),
                new Subtitulo(2f, 3.6f, "Echa un cubo: el hielo sigue regando a su alrededor"),
                new Subtitulo(3.6f, 5f, "El copo de nieve marca el cubo congelado"),
                new Subtitulo(5f, 6.3f, "No puedes recogerlo ni deshacer para moverlo"),
                new Subtitulo(6.3f, 8.3f, "Planifica los otros cubos; si te equivocas, reinicia el nivel"),
                new Subtitulo(8.3f, 10.1f, "¡Toda la tierra mojada! Los cultivos de invierno crecen"),
                new Subtitulo(10.1f, 13.5f, "El hielo se queda, pero el agua sigue llegando"),
            },
            manoT = new[] { 0f, 2f, 2.8f, 4.5f, 5.25f, 6.2f, 6.9f, 7.8f, 8.6f, 13.5f },
        };
        Vector2 f = g.Fuera;
        g.manoP = new[] { f, f, (Vector2)p1, (Vector2)p1, (Vector2)p1, (Vector2)p1, (Vector2)p2, (Vector2)p2, f, f };
        guionInvierno = g;
        return g;
    }

    static Guion GuionExtra()
    {
        if (guionExtra != null) return guionExtra;
        var p1 = new Vector2Int(1, 0); var p2 = new Vector2Int(4, 1);
        var g = new Guion
        {
            titulo = "Mundo 5: todas las mecánicas",
            invierno = true,
            extra = true,
            mapa = new[] { ".......", "..M....", "..A...#" },
            cubos = new[] { p1, p2 },
            tCubos = new[] { 3f, 7.1f },
            toqueMal = p1,
            tToqueMal = 5.5f,
            tSombra0 = 3.9f,
            tSombra1 = 7.4f,
            tCultivos = 8.3f,
            tCartel = 10.1f,
            duracion = 13.5f,
            subtitulos = new[]
            {
                new Subtitulo(0f, 2f, "En Extra se combinan riego, tierra árida, muros y hielo"),
                new Subtitulo(2f, 3.6f, "Echa el primer cubo: moja la tierra normal y se congela"),
                new Subtitulo(3.6f, 5f, "La tierra árida necesita otro cubo; el muro corta el paso del agua"),
                new Subtitulo(5f, 6.3f, "El hielo no se recoge ni se deshace: si te equivocas, reinicia"),
                new Subtitulo(6.3f, 8.3f, "Coloca otro cubo desde el otro lado del muro y riega la árida"),
                new Subtitulo(8.3f, 10.1f, "¡Toda la tierra mojada! La cosecha crece incluso con hielo"),
                new Subtitulo(10.1f, 13.5f, "Planifica los cubos antes de colocarlos: ¡supera el desafío extra!"),
            },
            manoT = new[] { 0f, 2f, 2.8f, 4.5f, 5.25f, 6.2f, 6.9f, 7.8f, 8.6f, 13.5f },
        };
        Vector2 f = g.Fuera;
        g.manoP = new[] { f, f, (Vector2)p1, (Vector2)p1, (Vector2)p1, (Vector2)p1, (Vector2)p2, (Vector2)p2, f, f };
        guionExtra = g;
        return g;
    }

    // Medidas del vídeo en el fotograma actual
    float vTs, vBx, vBy;

    public void AbrirTutorial(int mundo)
    {
        guion = mundo == Levels.Extra ? GuionExtra() : (mundo == Levels.Invierno ? GuionInvierno() : (mundo == Levels.Otono ? GuionOtono() : (mundo == Levels.Verano ? GuionVerano() : GuionPrimavera())));
        tutorial = true;
        selector = false;
        tAbrirTutorial = Time.time;
        tTutorial = Time.time;
    }

    // ------------------------------------------------------------------
    // Ventana
    // ------------------------------------------------------------------
    void PanelTutorial()
    {
        if (guion == null) guion = GuionPrimavera();
        float tAb = Time.time - tAbrirTutorial;
        Velo(0.55f * Mathf.Clamp01(tAb * 4f));

        float w = u * 9f;
        float hCab = u * 1.1f, vw = w - u * 0.6f, vh = vw * 0.62f;
        float hBarra = Mathf.Max(u * 0.24f, 24f);
        float h = hCab + u * 0.25f + vh + u * 0.15f + hBarra + u * 0.15f + u * 1.05f + u * 0.15f + u * 1.15f + u * 0.3f;
        Rect r = new Rect(sa.center.x - w / 2f, sa.center.y - h / 2f, w, h);
        float ajuste = Mathf.Min(1f, (sa.width - u * 0.3f) / w, (sa.height - u * 0.3f) / h);
        float s = Mathf.Max(0.01f, Ease.OutBack(tAb * 3f) * ajuste);
        Matrix4x4 prev = GUI.matrix;
        GUIUtility.ScaleAroundPivot(new Vector2(s, s), r.center);

        Color colCab = Tema.ColorCabecera(guion.extra ? Levels.Extra : (guion.invierno ? Levels.Invierno : (guion.verano ? Levels.Verano : (guion.otono ? Levels.Otono : Levels.Primavera))));
        CajaConSombra(r, Crema);
        Rect cab = new Rect(r.x, r.y, r.width, hCab);
        Caja(cab, colCab);
        Texto(cab, guion.titulo, u * 0.48f, Color.white);

        float tv = Mathf.Repeat(Time.time - tTutorial, guion.duracion);

        // pantalla del vídeo
        float yy = r.y + hCab + u * 0.25f;
        Rect pantalla = new Rect(r.x + u * 0.3f, yy, vw, vh);
        Caja(new Rect(pantalla.x - u * 0.1f, pantalla.y - u * 0.1f, pantalla.width + u * 0.2f, pantalla.height + u * 0.2f),
            new Color(0.16f, 0.11f, 0.07f));
        GUI.BeginGroup(pantalla);
        DibujarVideo(guion, vw, vh, tv);
        GUI.EndGroup();
        yy += vh + u * 0.15f;

        // barra de progreso del vídeo
        Rect barra = new Rect(pantalla.x, yy, vw, hBarra);
        Caja(barra, new Color(0f, 0f, 0f, 0.18f), sPildora);
        Caja(new Rect(barra.x, barra.y, Mathf.Max(hBarra, vw * tv / guion.duracion), hBarra), colCab, sPildora);
        yy += hBarra + u * 0.15f;

        // subtítulo
        DibujarSubtitulo(guion, new Rect(r.x + u * 0.3f, yy, vw, u * 1.05f), tv);
        yy += u * 1.05f + u * 0.15f;

        // botones
        float gap = u * 0.3f, bw = (r.width - gap * 3f) / 2f, bh = u * 1.15f;
        if (Boton(new Rect(r.x + gap, yy, bw, bh), Crema, SpriteFactory.IcoReiniciar, "Ver de nuevo", MarronTexto))
            tTutorial = Time.time;
        if (Boton(new Rect(r.x + gap * 2f + bw, yy, bw, bh), Amarillo, SpriteFactory.IcoFlecha, "¡A jugar!", MarronTexto))
            tutorial = false;

        GUI.matrix = prev;
    }

    void DibujarSubtitulo(Guion g, Rect r, float tv)
    {
        var subs = g.subtitulos;
        for (int i = 0; i < subs.Length; i++)
        {
            var st = subs[i];
            if (tv < st.ini || tv >= st.fin) continue;
            float a = Mathf.Clamp01((tv - st.ini) / 0.25f) * Mathf.Clamp01((st.fin - tv) / 0.25f);
            if (i == subs.Length - 1) a = Mathf.Clamp01((tv - st.ini) / 0.25f);
            float desliz = (1f - Ease.OutCubic((tv - st.ini) / 0.3f)) * u * 0.25f;
            Texto(new Rect(r.x, r.y + desliz, r.width, r.height), st.texto, u * 0.36f,
                new Color(MarronTexto.r, MarronTexto.g, MarronTexto.b, a), TextAnchor.MiddleCenter, true, false);
        }
    }

    // ------------------------------------------------------------------
    // Vídeo (todo se calcula a partir del tiempo tv, así que se puede repetir)
    // ------------------------------------------------------------------
    Rect CeldaVideo(Guion g, int x, int y) { return new Rect(vBx + x * vTs, vBy + (g.H - 1 - y) * vTs, vTs, vTs); }

    void Tex(Rect r, Texture t, Color c)
    {
        Color old = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, t);
        GUI.color = old;
    }

    void DibujarVideo(Guion g, float vw, float vh, float tv)
    {
        // fondo de césped
        Tex(new Rect(0, 0, vw, vh), Texture2D.whiteTexture, g.extra ? new Color(0.25f, 0.18f, 0.36f)
            : (g.invierno ? new Color(0.58f, 0.78f, 0.9f)
            : (g.verano ? new Color(0.73f, 0.54f, 0.25f) : (g.otono ? new Color(0.6f, 0.42f, 0.2f) : new Color(0.36f, 0.58f, 0.28f)))));

        float hud = vh * 0.17f;
        vTs = Mathf.Min(vw / (g.W + 0.9f), (vh - hud) / (g.H + 0.9f));
        vBx = (vw - g.W * vTs) / 2f;
        vBy = hud + (vh - hud - g.H * vTs) / 2f;

        // marco de madera
        Caja(new Rect(vBx - vTs * 0.2f, vBy - vTs * 0.2f, g.W * vTs + vTs * 0.4f, g.H * vTs + vTs * 0.4f), new Color(0.5f, 0.34f, 0.2f));

        Sprite[] rocas = g.extra ? SpriteFactory.RocaExtra : (g.invierno ? SpriteFactory.RocaInvierno : (g.otono || g.verano ? SpriteFactory.RocaOtono : SpriteFactory.Roca));

        // suelo
        for (int x = 0; x < g.W; x++)
            for (int y = 0; y < g.H; y++)
            {
                Rect c = CeldaVideo(g, x, y);
                char t = g.En(x, y);
                bool tocada = g.tToqueMal >= 0f && x == g.toqueMal.x && y == g.toqueMal.y;
                float k = tocada ? (tv - g.tToqueMal) / 0.45f : -1f;
                bool temblando = k >= 0f && k < 1f;
                if (temblando) c.x += Mathf.Sin(k * 40f) * 0.08f * vTs * (1f - k);

                if (t == '#') Tex(c, rocas[(x * 7 + y * 13) % 2].texture, Color.white);
                else if (t == 'M') Tex(c, SpriteFactory.Muro.texture, Color.white);
                else
                {
                    if (t == 'A')
                    {
                        int fuentes = g.Fuentes(x, y, tv);
                        Sprite suelo = fuentes == 0 ? SpriteFactory.TierraArida : (fuentes == 1 ? SpriteFactory.TierraAridaParcial : SpriteFactory.TierraAridaHumeda);
                        Tex(c, suelo.texture, Color.white);
                    }
                    else
                    {
                        bool mojada = tv >= g.TiempoMojado(x, y);
                        Tex(c, (mojada ? SpriteFactory.TierraHumeda : SpriteFactory.TierraSeca).texture, Color.white);
                    }
                }
                if (temblando) Tex(c, Texture2D.whiteTexture, new Color(1f, 0.25f, 0.2f, 0.45f * (1f - k)));
            }

        // destello al mojarse y tierra tapada por los muros
        bool sombra = tv >= g.tSombra0 && tv < g.tSombra1;
        float pulso = 0.5f + 0.5f * Mathf.Sin(tv * 7f);
        for (int x = 0; x < g.W; x++)
            for (int y = 0; y < g.H; y++)
            {
                if (!g.EsFertil(x, y)) continue;
                float tm = g.TiempoMojado(x, y);
                float km = (tv - tm) / 0.4f;
                if (km >= 0f && km < 1f)
                    Tex(Escalar(CeldaVideo(g, x, y), 0.6f + km * 0.7f), SpriteFactory.Circulo.texture, new Color(0.65f, 0.88f, 1f, 0.55f * (1f - km)));
                bool bloqueada = !g.extra || (Mathf.Max(Mathf.Abs(x - g.cubos[0].x), Mathf.Abs(y - g.cubos[0].y)) <= ReglasRiego.Radio && !g.Alcanza(g.cubos[0], x, y));
                if (sombra && tm > tv && !g.EsCubo(x, y) && bloqueada)
                {
                    Rect c = CeldaVideo(g, x, y);
                    Tex(c, Texture2D.whiteTexture, new Color(0.6f, 0.1f, 0.05f, 0.2f + 0.25f * pulso));
                    // aspa: "aquí no llega"
                    float m = c.width * 0.3f;
                    Texto(new Rect(c.x + m, c.y + m, c.width - 2f * m, c.height - 2f * m), "×", c.width * 0.5f,
                        new Color(1f, 0.9f, 0.85f, 0.6f + 0.4f * pulso));
                }
            }

        // charcos y ondas
        for (int i = 0; i < g.cubos.Length; i++)
        {
            DibujarAguaVideo(g, g.cubos[i], g.tCubos[i], tv);
            DibujarOnda(g, g.cubos[i], g.tCubos[i], tv);
        }

        // Los dos indicadores de la tierra árida se ven también encima de un charco.
        for (int x = 0; x < g.W; x++)
            for (int y = 0; y < g.H; y++)
                if (g.En(x, y) == 'A')
                {
                    Rect c = CeldaVideo(g, x, y);
                    int fuentes = Mathf.Clamp(g.Fuentes(x, y, tv), 0, 2);
                    Tex(new Rect(c.x + c.width * 0.02f, c.y + c.height * 0.02f, c.width * 0.43f, c.height * 0.32f),
                        SpriteFactory.MarcaArida[fuentes].texture, Color.white);
                }

        // cultivos (de arriba abajo para que se solapen bien)
        for (int y = g.H - 1; y >= 0; y--)
            for (int x = 0; x < g.W; x++)
            {
                if (!g.EsFertil(x, y) || g.EsCubo(x, y)) continue;
                DibujarCultivoVideo(g, x, y, tv);
            }

        // cubos que caen y vierten
        for (int i = 0; i < g.cubos.Length; i++) DibujarCuboVideo(g, g.cubos[i], g.tCubos[i], tv);

        DibujarHudVideo(g, vw, hud, tv);
        DibujarMano(g, tv);
        DibujarFinalVideo(g, vw, vh, tv);
    }

    void DibujarAguaVideo(Guion g, Vector2Int p, float tap, float tv)
    {
        float k = (tv - tap - 0.34f) / 0.3f;
        if (k < 0f) return;
        int f = Mathf.Clamp((int)((tv * 3.5f) % 4f), 0, 3);
        Sprite agua = g.extra ? SpriteFactory.HieloExtra : (g.invierno ? SpriteFactory.Hielo : SpriteFactory.Agua[f]);
        Tex(Escalar(CeldaVideo(g, p.x, p.y), Ease.OutBack(k)), agua.texture, Color.white);
    }

    void DibujarOnda(Guion g, Vector2Int p, float tap, float tv)
    {
        float k = (tv - tap - 0.34f) / 0.75f;
        if (k < 0f || k >= 1f) return;
        float lado = Mathf.Lerp(0.6f, 2f * GameManager.RadioAgua + 1f, Ease.OutCubic(k)) * 1.06f;
        Tex(Escalar(CeldaVideo(g, p.x, p.y), lado), SpriteFactory.Marco.texture, g.extra ? new Color(0.77f, 0.62f, 1f, 0.95f * (1f - k)) : new Color(0.6f, 0.9f, 1f, 0.95f * (1f - k)));
    }

    void DibujarCultivoVideo(Guion g, int x, int y, float tv)
    {
        float e = tv - (g.tCultivos + (x + (g.H - 1 - y)) * 0.13f);
        if (e < 0f) return;
        Texture tex;
        float k;
        if (e < 0.12f) { tex = SpriteFactory.Brote.texture; k = Ease.OutCubic(e / 0.12f); }
        else if (e < 0.24f) { tex = SpriteFactory.Joven.texture; k = Ease.OutCubic((e - 0.12f) / 0.12f); }
        else
        {
            tex = (g.extra ? SpriteFactory.CultivoExtra : (g.invierno ? SpriteFactory.CultivoInvierno : (g.verano ? SpriteFactory.Girasol : (g.otono ? SpriteFactory.Calabaza : SpriteFactory.Maduro)))).texture;
            k = Ease.OutBack((e - 0.24f) / 0.32f);
        }
        float sx = Mathf.LerpUnclamped(1.25f, 1f, k);
        float sy = Mathf.LerpUnclamped(0.55f, 1f, k);
        if (e >= 0.56f) sx *= 1f + 0.03f * Mathf.Sin(tv * 3f + x * 1.3f + y);   // se mecen

        Rect c = CeldaVideo(g, x, y);
        float baseY = c.center.y + 0.42f * vTs;
        float hc = vTs * 44f / 32f;
        float ancho = vTs * sx, alto = hc * sy;
        float abajo = baseY + alto * (3f / 44f);
        Tex(new Rect(c.center.x - ancho / 2f, abajo - alto, ancho, alto), tex, Color.white);
    }

    void DibujarCuboVideo(Guion g, Vector2Int p, float tap, float tv)
    {
        float e = tv - tap;
        if (e < 0f || e > 0.75f) return;
        Vector2 centro = CeldaVideo(g, p.x, p.y).center;
        Vector2 ini = centro + new Vector2(0.25f, -2.2f) * vTs;
        Vector2 fin = centro + new Vector2(0.3f, -0.65f) * vTs;
        Vector2 salida = fin + new Vector2(0.6f, -0.9f) * vTs;
        Vector2 pos;
        Texture tex;
        float alfa = 1f;
        if (e < 0.22f)
        {
            pos = Vector2.Lerp(ini, fin, Ease.InQuad(e / 0.22f));
            alfa = Mathf.Clamp01(e / 0.22f * 3f);
            tex = SpriteFactory.CuboGirado[0];
        }
        else if (e < 0.34f)
        {
            pos = fin;
            tex = SpriteFactory.CuboGirado[e < 0.28f ? 1 : 2];
        }
        else
        {
            float k = (e - 0.34f) / 0.41f;
            pos = Vector2.Lerp(fin, salida, Ease.OutCubic(k));
            alfa = 1f - k;
            tex = SpriteFactory.CuboGirado[2];
        }
        float t = vTs * 0.95f * SpriteFactory.LadoCuboGirado / 32f;
        Tex(new Rect(pos.x - t / 2f, pos.y - t / 2f, t, t), tex, new Color(1f, 1f, 1f, alfa));

        // gotitas al verter
        if (e > 0.34f && e < 0.7f)
        {
            float k = (e - 0.34f) / 0.36f;
            for (int i = 0; i < 6; i++)
            {
                float ang = (30f + i * 24f) * Mathf.Deg2Rad;
                Vector2 d = new Vector2(Mathf.Cos(ang) * 0.9f, -Mathf.Sin(ang) * 1.6f + 3.5f * k) * vTs * k;
                float gs = vTs * 0.18f * (1f - k * 0.5f);
                Tex(new Rect(centro.x + d.x - gs / 2f, centro.y + d.y - gs / 2f, gs, gs), SpriteFactory.Gota.texture,
                    g.extra ? new Color(0.64f, 0.9f, 0.8f, 1f - k) : new Color(0.55f, 0.82f, 1f, 1f - k));
            }
        }
    }

    void DibujarHudVideo(Guion g, float vw, float hud, float tv)
    {
        int cubos = g.cubos.Length;
        bool rebote = false;
        for (int i = 0; i < g.tCubos.Length; i++)
        {
            if (tv >= g.tCubos[i]) cubos--;
            if (tv >= g.tCubos[i] && tv < g.tCubos[i] + 0.3f) rebote = true;
        }
        int total = 0, mojadas = 0;
        for (int x = 0; x < g.W; x++)
            for (int y = 0; y < g.H; y++)
            {
                if (!g.EsFertil(x, y)) continue;
                total++;
                if (tv >= g.TiempoMojado(x, y)) mojadas++;
            }
        float m = hud * 0.15f, hh = hud - 2f * m, pw = hh * 2.6f;

        Rect r1 = new Rect(m, m, pw, hh);
        Caja(r1, new Color(0f, 0f, 0f, 0.35f));
        Icono(Escalar(new Rect(r1.x + hh * 0.1f, r1.y + hh * 0.08f, hh * 0.84f, hh * 0.84f), rebote ? 1.2f : 1f),
            SpriteFactory.IcoCubo, Color.white);
        Texto(new Rect(r1.x + hh, r1.y, pw - hh, hh), "×" + cubos, hh * 0.55f, Color.white);

        Rect r2 = new Rect(vw - m - pw * 1.15f, m, pw * 1.15f, hh);
        Caja(r2, new Color(0f, 0f, 0f, 0.35f));
        Icono(new Rect(r2.x + hh * 0.1f, r2.y + hh * 0.08f, hh * 0.84f, hh * 0.84f), SpriteFactory.IcoTierraMojada, Color.white);
        Color cm = mojadas == total ? new Color(1f, 0.9f, 0.4f) : Color.white;
        Texto(new Rect(r2.x + hh, r2.y, r2.width - hh, hh), mojadas + "/" + total, hh * 0.55f, cm);
    }

    void DibujarMano(Guion g, float tv)
    {
        Vector2 celda = g.manoP[0];
        for (int i = 0; i < g.manoT.Length - 1; i++)
        {
            if (tv >= g.manoT[i] && tv < g.manoT[i + 1])
            {
                float k = Mathf.SmoothStep(0f, 1f, (tv - g.manoT[i]) / (g.manoT[i + 1] - g.manoT[i]));
                celda = Vector2.Lerp(g.manoP[i], g.manoP[i + 1], k);
                break;
            }
        }
        Vector2 punta = new Vector2(vBx + (celda.x + 0.55f) * vTs, vBy + (g.H - 1 - celda.y + 0.6f) * vTs);

        // pulsaciones: cada cubo y el toque por error
        float presion = 0f;
        int n = g.tCubos.Length + (g.tToqueMal >= 0f ? 1 : 0);
        for (int i = 0; i < n; i++)
        {
            float tt = i < g.tCubos.Length ? g.tCubos[i] : g.tToqueMal;
            float k = (tv - tt) / 0.25f;
            if (k >= -0.6f && k < 1f) presion = Mathf.Max(presion, Mathf.Sin(Mathf.Clamp01((k + 0.6f) / 1.6f) * Mathf.PI));
            float kr = (tv - tt) / 0.45f;
            if (kr >= 0f && kr < 1f)
                Tex(Escalar(new Rect(punta.x - vTs / 2f, punta.y - vTs / 2f, vTs, vTs), 0.3f + kr * 0.9f),
                    SpriteFactory.TexAnillo, new Color(1f, 1f, 1f, 0.9f * (1f - kr)));
        }

        float tam = vTs * 1.05f * (1f - 0.15f * presion);
        // la punta del índice está en (24, 4) de 64 contando desde arriba
        Rect rm = new Rect(punta.x - tam * 24f / 64f, punta.y - tam * 4f / 64f + presion * vTs * 0.06f, tam, tam);
        Tex(new Rect(rm.x + tam * 0.06f, rm.y + tam * 0.08f, tam, tam), SpriteFactory.IcoMano, new Color(0f, 0f, 0f, 0.3f));
        Tex(rm, SpriteFactory.IcoMano, Color.white);
    }

    void DibujarFinalVideo(Guion g, float vw, float vh, float tv)
    {
        float e = tv - g.tCartel;
        if (e < 0f) return;

        Color[] paleta = g.extra
            ? new[] { new Color(0.8f, 0.7f, 1f), new Color(0.6f, 0.9f, 0.77f), new Color(1f, 0.82f, 0.4f), new Color(0.94f, 0.78f, 0.97f) }
            : (g.invierno ? new[] { new Color(0.5f, 0.85f, 1f), new Color(0.3f, 0.65f, 0.9f), new Color(0.8f, 0.95f, 1f), Color.white }
            : (g.verano ? new[] { new Color(1f, 0.82f, 0.22f), new Color(1f, 0.65f, 0.2f), new Color(0.4f, 0.78f, 1f), Color.white }
            : (g.otono ? new[] { new Color(0.93f, 0.52f, 0.15f), new Color(0.82f, 0.26f, 0.14f), new Color(0.96f, 0.77f, 0.25f), Color.white }
            : new[] { new Color(1f, 0.82f, 0.25f), new Color(0.45f, 0.85f, 0.35f), new Color(0.4f, 0.75f, 1f),
                      new Color(1f, 0.45f, 0.5f), Color.white, new Color(0.8f, 0.55f, 1f) })));
        for (int i = 0; i < 40; i++)
        {
            float hx = Lienzo.Hash(i, 1, 77), hv = Lienzo.Hash(i, 2, 77), hd = Lienzo.Hash(i, 3, 77);
            float y = -vh * 0.1f + (e - hd * 0.8f) * vh * (0.35f + hv * 0.3f);
            if (y < -vh * 0.1f || y > vh) continue;
            float x = hx * vw + Mathf.Sin(e * 3f + i) * vTs * 0.2f;
            float t = vTs * (0.09f + 0.05f * Mathf.Abs(Mathf.Sin(e * 6f + i)));
            Tex(new Rect(x, y, vTs * 0.12f, t), Texture2D.whiteTexture, paleta[i % paleta.Length]);
        }

        float s = Ease.OutBack(e / 0.4f);
        Rect cartel = Escalar(new Rect(vw / 2f - vw * 0.32f, vh * 0.42f, vw * 0.64f, vh * 0.22f), Mathf.Max(0.01f, s));
        Caja(new Rect(cartel.x, cartel.y + vTs * 0.06f, cartel.width, cartel.height), new Color(0f, 0f, 0f, 0.3f));
        Caja(cartel, new Color(1f, 0.8f, 0.3f));
        Texto(cartel, "¡Nivel superado!", cartel.height * 0.42f, Color.white);
        for (int i = 0; i < 3; i++)
        {
            float tw = Mathf.Abs(Mathf.Sin(e * 4f + i * 1.7f));
            float cs = vTs * 0.35f * tw;
            Vector2 pc = new Vector2(cartel.x + cartel.width * (0.12f + i * 0.38f), cartel.y + (i == 1 ? -0.05f : 0.05f) * vh);
            Icono(new Rect(pc.x - cs / 2f, pc.y - cs / 2f, cs, cs), SpriteFactory.IcoChispa, new Color(1f, 1f, 0.8f, tw));
        }
    }
}
