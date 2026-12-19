using UnityEngine;

// Genera todos los gráficos del juego por código (no hace falta ningún asset).
public static class SpriteFactory
{
    const int E = 2; // resolución de las casillas: 32 unidades de diseño -> 64 píxeles

    // Casillas
    public static Sprite TierraSeca, TierraHumeda;
    public static Sprite[] Roca, Agua;
    // Cultivo por etapas
    public static Sprite Brote, Joven, Maduro, Seco;
    // Efectos
    public static Sprite Cubo, Gota, Circulo, Marco, Chispa, Hoja, Blanco, Nube;
    // Decoración
    public static Sprite Hierba, Cesped, MarcoTablero, SombraTablero;
    public static Sprite[] Flores;
    // Interfaz
    public static Texture2D TexRedondo, TexRedondoPulsado, TexPildora;
    public static Texture2D IcoCubo, IcoCultivo, IcoDeshacer, IcoReiniciar, IcoNiveles, IcoCandado, IcoCheck, IcoChispa, IcoFlecha;
    public static Texture2D IcoTierraMojada, IcoAyuda, IcoMano, TexAnillo, IcoCorazon, IcoCorazonVacio, IcoCasa;
    public static Texture2D[] CuboGirado;   // 0º, 55º y 115º
    // Mundo de otoño
    public static Sprite Muro, CespedOtono, HierbaSeca, Calabaza;
    public static Sprite[] RocaOtono, HojasSuelo;
    // Mundo de verano
    public static Sprite TierraArida, TierraAridaParcial, TierraAridaHumeda, CespedVerano, HierbaVerano, Girasol;
    public static Sprite[] MarcaArida, AdornosVerano;
    // Mundo de invierno
    public static Sprite Hielo, Copo, CespedInvierno, HierbaInvierno, CultivoInvierno;
    public static Sprite[] RocaInvierno, AdornosInvierno;
    // Mundo extra: jardín crepuscular, con cristales en lugar de nieve
    public static Sprite CespedExtra, HierbaExtra, CultivoExtra, HieloExtra, BrilloExtra, CristalExtra, FlorExtra;
    public static Sprite[] RocaExtra, AdornosExtra;
    public static Texture2D IcoSalir, IcoAjustes;

    static bool hecho;

    public static void Init()
    {
        if (hecho) return;
        hecho = true;

        TierraSeca = CrearTierra(new Color(0.60f, 0.42f, 0.27f), 11, false);
        TierraHumeda = CrearTierra(new Color(0.40f, 0.27f, 0.18f), 12, true);
        Roca = new[] { CrearRoca(0, false), CrearRoca(1, false) };
        Agua = new Sprite[4];
        for (int f = 0; f < 4; f++) Agua[f] = CrearAgua(f);

        Brote = CrearBrote();
        Joven = CrearJoven();
        Maduro = CrearMaduro();
        Seco = CrearSeco();

        Cubo = CrearCubo();
        Gota = CrearGota();
        Circulo = CrearCirculoSuave();
        Marco = CrearMarcoOnda();
        Chispa = CrearChispa();
        Hoja = CrearHoja();
        Blanco = CrearBlanco();
        Nube = CrearNube();

        Hierba = CrearHierba(C(0.22f, 0.46f, 0.18f), C(0.42f, 0.7f, 0.3f));
        Flores = new[]
        {
            CrearFlor(new Color(1f, 1f, 1f)),
            CrearFlor(new Color(1f, 0.6f, 0.75f)),
            CrearFlor(new Color(0.75f, 0.62f, 1f)),
        };
        Cesped = CrearCesped(C(0.29f, 0.5f, 0.22f), C(0.42f, 0.65f, 0.3f), false);
        MarcoTablero = CrearMarcoTablero();
        SombraTablero = CrearSombraTablero();

        TexRedondo = CrearRedondo(Color.white);
        TexRedondoPulsado = CrearRedondo(new Color(0.78f, 0.78f, 0.78f));
        TexPildora = CrearPildora();

        IcoCubo = Cubo.texture;
        IcoCultivo = Maduro.texture;
        IcoChispa = Chispa.texture;
        IcoDeshacer = CrearIcoDeshacer();
        IcoReiniciar = CrearIcoReiniciar();
        IcoNiveles = CrearIcoNiveles();
        IcoCandado = CrearIcoCandado();
        IcoSalir = CrearIcoSalir();
        IcoAjustes = CrearIcoAjustes();
        IcoCheck = CrearIcoCheck();
        IcoFlecha = CrearIcoFlecha();
        IcoTierraMojada = CrearIcoTierraMojada();
        IcoAyuda = CrearIcoAyuda();
        IcoMano = CrearIcoMano();
        TexAnillo = CrearAnillo();
        IcoCorazon = CrearCorazon(C(0.92f, 0.22f, 0.25f), true);
        IcoCorazonVacio = CrearCorazon(C(0.35f, 0.3f, 0.3f, 0.7f), false);
        IcoCasa = CrearIcoCasa();
        CuboGirado = new[] { CrearCuboGirado(0f), CrearCuboGirado(55f), CrearCuboGirado(115f) };

        Muro = CrearMuro();
        Calabaza = CrearCalabaza();
        RocaOtono = new[] { CrearRoca(0, true), CrearRoca(1, true) };
        CespedOtono = CrearCesped(C(0.5f, 0.33f, 0.16f), C(0.68f, 0.47f, 0.22f), true);
        HierbaSeca = CrearHierba(C(0.55f, 0.4f, 0.18f), C(0.8f, 0.63f, 0.3f));
        HojasSuelo = new[]
        {
            CrearHojaSuelo(C(0.93f, 0.52f, 0.15f)),
            CrearHojaSuelo(C(0.82f, 0.26f, 0.14f)),
            CrearHojaSuelo(C(0.96f, 0.77f, 0.25f)),
        };

        TierraArida = CrearTierraArida(0);
        TierraAridaParcial = CrearTierraArida(1);
        TierraAridaHumeda = CrearTierraArida(2);
        MarcaArida = new[] { CrearMarcaArida(0), CrearMarcaArida(1), CrearMarcaArida(2) };
        CespedVerano = CrearCesped(C(0.62f, 0.45f, 0.22f), C(0.82f, 0.64f, 0.32f), false);
        HierbaVerano = CrearHierba(C(0.56f, 0.46f, 0.15f), C(0.83f, 0.7f, 0.3f));
        Girasol = CrearGirasol();
        AdornosVerano = new[] { CrearFlor(C(1f, 0.78f, 0.22f)), CrearFlor(C(1f, 0.9f, 0.47f)), CrearHojaSuelo(C(0.85f, 0.57f, 0.2f)) };

        Copo = CrearCopo();
        Hielo = CrearHielo();
        CespedInvierno = CrearCespedInvierno();
        HierbaInvierno = CrearHierba(C(0.43f, 0.66f, 0.78f), C(0.86f, 0.96f, 1f));
        CultivoInvierno = CrearCultivoInvierno();
        RocaInvierno = new[] { CrearRoca(0, false, true), CrearRoca(1, false, true) };
        AdornosInvierno = new[] { Copo, CrearCristal(), CrearFlor(C(0.7f, 0.88f, 1f)) };

        CespedExtra = CrearCespedExtra();
        HierbaExtra = CrearHierba(C(0.2f, 0.46f, 0.47f), C(0.42f, 0.79f, 0.66f));
        CultivoExtra = CrearCultivoExtra();
        HieloExtra = CrearHieloExtra();
        BrilloExtra = CrearBrilloExtra();
        CristalExtra = CrearCristalExtra();
        FlorExtra = CrearFlor(C(0.78f, 0.51f, 0.96f));
        RocaExtra = new[] { CrearRoca(0, false, false, true), CrearRoca(1, false, false, true) };
        AdornosExtra = new[] { FlorExtra, CristalExtra, BrilloExtra };
    }

    static readonly Vector2 Centro = new Vector2(0.5f, 0.5f);

    static Color C(float r, float g, float b, float a = 1f) { return new Color(r, g, b, a); }
    static float R(System.Random rnd) { return (float)rnd.NextDouble(); }

    // Bisel: luz arriba e izquierda, sombra abajo y derecha.
    static float Bisel(float x, float y)
    {
        float f = 1f;
        if (y > 31f) f *= 1.16f; else if (y > 30f) f *= 1.07f;
        if (y < 1f) f *= 0.68f; else if (y < 2f) f *= 0.84f;
        if (x < 1f) f *= 1.07f;
        if (x > 31f) f *= 0.8f;
        return f;
    }

    // =====================================================================
    // Casillas
    // =====================================================================
    static Sprite CrearTierra(Color baseC, int semilla, bool humeda)
    {
        var L = new Lienzo(32, 32, E);
        L.Rellenar((x, y) =>
        {
            float n = Lienzo.Ruido(x * 0.3f, y * 0.3f, semilla) * 0.6f + Lienzo.Ruido(x * 1.1f, y * 1.1f, semilla + 9) * 0.4f;
            float f = 0.86f + n * 0.26f;
            float fy = Mathf.Repeat(y, 8f);           // surcos del arado
            if (fy < 1.5f) f *= 0.78f;
            else if (fy < 3f) f *= 0.9f;
            else if (fy < 4.5f) f *= 1.08f;
            return Lienzo.Escalar(baseC, f * Bisel(x, y));
        });

        var rnd = new System.Random(semilla);
        for (int i = 0; i < 6; i++)
        {
            float px = 3f + R(rnd) * 26f, py = 3f + R(rnd) * 26f;
            L.Forma((x, y) => Lienzo.Circulo(x, y, px + 0.4f, py - 0.5f, 1.1f), C(0, 0, 0, 0.25f));
            L.Forma((x, y) => Lienzo.Circulo(x, y, px, py, 1f), Lienzo.Escalar(baseC, 1.4f));
        }
        if (humeda)
        {
            for (int i = 0; i < 6; i++)
            {
                float px = 3f + R(rnd) * 26f, py = 3f + R(rnd) * 26f;
                L.Forma((x, y) => Lienzo.Elipse(x, y, px, py, 1.2f, 0.6f), C(0.75f, 0.88f, 1f, 0.45f));
            }
        }
        return L.CrearSprite(Centro, 32);
    }

    static Sprite CrearRoca(int v, bool otono, bool invierno = false, bool extra = false)
    {
        var L = new Lienzo(32, 32, E);
        Color suelo = extra ? C(0.29f, 0.22f, 0.37f) : (invierno ? C(0.55f, 0.7f, 0.8f) : C(0.45f, 0.42f, 0.37f));
        L.Rellenar((x, y) => Lienzo.Escalar(suelo, (0.85f + Lienzo.Ruido(x * 0.4f, y * 0.4f, 50 + v) * 0.25f) * Bisel(x, y)));
        if (v == 0)
        {
            Piedra(L, 16f, 15.5f, 11.5f, 9.5f, 60, otono, invierno, extra);
            Piedra(L, 26.5f, 6f, 3.6f, 3f, 61, otono, invierno, extra);
        }
        else
        {
            Piedra(L, 12f, 18f, 9f, 8f, 62, otono, invierno, extra);
            Piedra(L, 22.5f, 10.5f, 7.5f, 6.5f, 63, otono, invierno, extra);
            Piedra(L, 7f, 6f, 3f, 2.5f, 64, otono, invierno, extra);
        }
        return L.CrearSprite(Centro, 32);
    }

    static void Piedra(Lienzo L, float cx, float cy, float rx, float ry, int semilla, bool otono, bool invierno, bool extra)
    {
        L.Forma((x, y) => Lienzo.Elipse(x, y, cx + 1.3f, cy - 2.2f, rx, ry * 0.8f), C(0, 0, 0, 0.35f));
        Color roca = extra ? C(0.58f, 0.44f, 0.73f) : C(0.62f, 0.62f, 0.66f);
        Vector3 luz = new Vector3(-0.5f, 0.65f, 0.6f).normalized;
        L.FormaSombreada((x, y) => Lienzo.Elipse(x, y, cx, cy, rx, ry), (x, y) =>
        {
            float nx = (x - cx) / rx, ny = (y - cy) / ry;
            float d2 = nx * nx + ny * ny;
            float nz = Mathf.Sqrt(Mathf.Max(0f, 1f - d2));
            float dif = Mathf.Clamp01(nx * luz.x + ny * luz.y + nz * luz.z);
            float n = Lienzo.Ruido(x * 0.5f, y * 0.5f, semilla);
            float f = 0.45f + dif * 0.75f + (n - 0.5f) * 0.2f;
            if (d2 > 0.82f) f *= 0.82f;
            return Lienzo.Escalar(roca, f);
        });
        if (invierno)
        {
            L.Forma((x, y) => Mathf.Max(Lienzo.Elipse(x, y, cx - rx * 0.12f, cy + ry * 0.42f, rx * 0.75f, ry * 0.38f, -10f),
                Lienzo.Elipse(x, y, cx, cy, rx, ry)), C(0.87f, 0.96f, 1f));
            L.Forma((x, y) => Lienzo.Segmento(x, y, cx - rx * 0.6f, cy + ry * 0.55f, cx + rx * 0.35f, cy + ry * 0.62f, 0.4f), Color.white);
        }
        if (rx > 5f)
        {
            // grieta pequeña abajo a la derecha
            L.Forma((x, y) => Lienzo.Segmento(x, y, cx + rx * 0.25f, cy - ry * 0.15f, cx + rx * 0.5f, cy - ry * 0.55f, 0.4f),
                C(0.25f, 0.25f, 0.28f, 0.6f));
            if (invierno) return;
            if (extra)
            {
                var veta = new[] { new Vector2(cx - rx * 0.45f, cy + ry * 0.45f), new Vector2(cx - rx * 0.15f, cy + ry * 0.75f), new Vector2(cx + rx * 0.2f, cy + ry * 0.15f), new Vector2(cx - rx * 0.05f, cy - ry * 0.1f) };
                L.Forma((x, y) => Lienzo.Poligono(x, y, veta), C(0.81f, 0.61f, 0.96f, 0.8f));
                L.Forma((x, y) => Lienzo.Segmento(x, y, cx - rx * 0.15f, cy + ry * 0.68f, cx - rx * 0.05f, cy - ry * 0.02f, 0.45f), C(1f, 0.83f, 0.52f, 0.9f));
            }
            // musgo o pequeños destellos en el borde superior izquierdo
            var rnd = new System.Random(semilla);
            for (int i = 0; i < 4; i++)
            {
                float ang = (100f + R(rnd) * 70f) * Mathf.Deg2Rad;
                float mx = cx + Mathf.Cos(ang) * rx * 0.85f;
                float my = cy + Mathf.Sin(ang) * ry * 0.85f;
                float mr = 0.8f + R(rnd) * 0.9f;
                L.Forma((x, y) => Mathf.Max(Lienzo.Circulo(x, y, mx, my, mr), Lienzo.Elipse(x, y, cx, cy, rx, ry)),
                    extra ? C(0.39f, 0.8f, 0.67f, 0.9f) : (otono ? C(0.85f, 0.5f, 0.18f, 0.9f) : C(0.36f, 0.56f, 0.26f, 0.9f)));
            }
        }
    }

    static Sprite CrearAgua(int f)
    {
        var L = new Lienzo(32, 32, E);
        float fase = f * Mathf.PI * 0.5f;
        Color barro = C(0.3f, 0.21f, 0.14f);
        Color somera = C(0.38f, 0.7f, 0.95f), honda = C(0.12f, 0.38f, 0.76f), espuma = C(0.85f, 0.95f, 1f);
        L.Forma((x, y) => Lienzo.Caja(x, y, 16, 16, 15.6f, 15.6f, 8f), barro);
        L.FormaSombreada((x, y) => Lienzo.Caja(x, y, 16, 16, 14f, 14f, 6.5f), (x, y) =>
        {
            float d = -Lienzo.Caja(x, y, 16, 16, 14f, 14f, 6.5f);
            Color c = Color.Lerp(somera, honda, Mathf.Clamp01(d / 7f));
            float w = Mathf.Sin(x * 0.42f + y * 0.18f + fase) * Mathf.Sin(y * 0.55f - fase * 0.5f + x * 0.05f);
            if (w > 0.55f) c = Color.Lerp(c, espuma, Mathf.Clamp01((w - 0.55f) * 2.2f));
            if (d < 1.3f) c = Color.Lerp(c, espuma, 0.35f);
            return c;
        });
        float sx = 9f + f * 3.5f, sy = 21f - f * 1.5f;
        L.Forma((x, y) => Lienzo.Circulo(x, y, sx, sy, 0.9f), C(1, 1, 1, 0.9f));
        L.Forma((x, y) => Lienzo.Circulo(x, y, 31f - sx, 34f - sy, 0.7f), C(1, 1, 1, 0.7f));
        return L.CrearSprite(Centro, 32);
    }

    // =====================================================================
    // Cultivos (32x44, el pivote está en la base de la planta)
    // =====================================================================
    static readonly Vector2 PivoteCultivo = new Vector2(0.5f, 3f / 44f);

    static Lienzo BaseCultivo()
    {
        var L = new Lienzo(32, 44, E);
        L.Forma((x, y) => Lienzo.Elipse(x, y, 16f, 3.2f, 8.5f, 2.8f), C(0.29f, 0.19f, 0.12f));
        L.Forma((x, y) => Lienzo.Elipse(x, y, 15f, 3.9f, 5f, 1.2f), C(0.42f, 0.3f, 0.2f));
        return L;
    }

    static void HojaEn(Lienzo L, float cx, float cy, float rx, float ry, float ang, Color c)
    {
        L.Forma((x, y) => Lienzo.Elipse(x, y, cx, cy, rx, ry, ang), c);
        L.Forma((x, y) => Lienzo.Elipse(x, y, cx, cy, rx * 0.8f, ry * 0.28f, ang), Lienzo.Escalar(c, 1.25f));
    }

    static Sprite CrearBrote()
    {
        var L = BaseCultivo();
        Color hoja = C(0.47f, 0.82f, 0.3f);
        L.Forma((x, y) => Lienzo.Segmento(x, y, 16, 3.5f, 16, 11, 1.1f), C(0.33f, 0.6f, 0.22f));
        HojaEn(L, 12.4f, 11.6f, 4.2f, 2.1f, -25f, hoja);
        HojaEn(L, 19.6f, 12.3f, 4.2f, 2.1f, 25f, hoja);
        return L.CrearSprite(PivoteCultivo, 32);
    }

    static Sprite CrearJoven()
    {
        var L = BaseCultivo();
        Color hoja = C(0.44f, 0.78f, 0.28f);
        L.Forma((x, y) => Lienzo.Segmento(x, y, 16, 3.5f, 16, 21, 1.2f), C(0.33f, 0.6f, 0.22f));
        HojaEn(L, 10.5f, 9f, 5.8f, 2.2f, -28f, hoja);
        HojaEn(L, 21.5f, 12f, 5.8f, 2.2f, 28f, hoja);
        HojaEn(L, 11f, 16.5f, 5f, 2f, -35f, hoja);
        HojaEn(L, 21f, 19.5f, 4.5f, 1.9f, 35f, hoja);
        L.Forma((x, y) => Lienzo.Circulo(x, y, 16, 22, 2f), C(0.62f, 0.9f, 0.4f));
        return L.CrearSprite(PivoteCultivo, 32);
    }

    static Sprite CrearMaduro()
    {
        var L = BaseCultivo();
        Color tallo = C(0.6f, 0.66f, 0.28f), hoja = C(0.5f, 0.68f, 0.25f);
        HojaEn(L, 11f, 10f, 6f, 1.8f, -35f, hoja);
        HojaEn(L, 21f, 12f, 6f, 1.8f, 35f, hoja);
        L.Forma((x, y) => Lienzo.Segmento(x, y, 15.5f, 3.5f, 9.5f, 24f, 0.8f), tallo);
        L.Forma((x, y) => Lienzo.Segmento(x, y, 16.5f, 3.5f, 22.5f, 25f, 0.8f), tallo);
        L.Forma((x, y) => Lienzo.Segmento(x, y, 16f, 3.5f, 16f, 28f, 0.9f), tallo);
        HojaEn(L, 12.5f, 17f, 4.5f, 1.5f, -40f, hoja);
        Espiga(L, 9.5f, 24f, 18f);
        Espiga(L, 22.5f, 25f, -18f);
        Espiga(L, 16f, 28f, 0f);
        return L.CrearSprite(PivoteCultivo, 32);
    }

    static void Espiga(Lienzo L, float bx, float by, float ang)
    {
        float rad = ang * Mathf.Deg2Rad;
        float dx = -Mathf.Sin(rad), dy = Mathf.Cos(rad);   // dirección de la espiga
        float cx = bx + dx * 5.5f, cy = by + dy * 5.5f;
        Color oro = C(0.97f, 0.8f, 0.32f), oroOsc = C(0.78f, 0.56f, 0.18f);

        float tx = cx + dx * 5.5f, ty = cy + dy * 5.5f;  // barbas
        for (int k = -1; k <= 1; k++)
        {
            float ex = cx + dx * 10f + dy * k * 2.2f, ey = cy + dy * 10f - dx * k * 2.2f;
            L.Forma((x, y) => Lienzo.Segmento(x, y, tx, ty, ex, ey, 0.3f), oroOsc);
        }
        L.FormaSombreada((x, y) => Lienzo.Elipse(x, y, cx, cy, 2.7f, 6.2f, ang), (x, y) =>
        {
            float a = (x - cx) * dx + (y - cy) * dy;       // a lo largo
            float b = (x - cx) * dy - (y - cy) * dx;       // a lo ancho
            if (Mathf.Repeat(a + 0.6f, 2.4f) < 0.55f) return oroOsc;
            return b < -0.7f ? Lienzo.Escalar(oro, 1.08f) : (b > 1.2f ? Lienzo.Escalar(oro, 0.9f) : oro);
        });
    }

    static Sprite CrearSeco()
    {
        var L = BaseCultivo();
        Color marron = C(0.55f, 0.42f, 0.25f);
        L.Forma((x, y) => Lienzo.Segmento(x, y, 16, 3.5f, 16.5f, 16, 1.1f), C(0.48f, 0.36f, 0.21f));
        HojaEn(L, 11.5f, 11.5f, 5f, 1.8f, 30f, marron);
        HojaEn(L, 20.5f, 12.5f, 5f, 1.8f, -30f, marron);
        L.Forma((x, y) => Lienzo.Elipse(x, y, 19f, 16.5f, 3f, 1.8f, -20f), C(0.62f, 0.47f, 0.27f));
        return L.CrearSprite(PivoteCultivo, 32);
    }

    // =====================================================================
    // Efectos
    // =====================================================================
    static Sprite CrearCubo()
    {
        var L = new Lienzo(32, 32, E);
        DibujarCubo(L, 0f, 0f);
        return L.CrearSprite(Centro, 32);
    }

    // Cubo girado 'ang' grados (sentido antihorario) para la animación del tutorial.
    // Lienzo de 40x40 (4 de margen) para que al girar no se corte.
    public const float LadoCuboGirado = 40f;
    static Texture2D CrearCuboGirado(float ang)
    {
        var L = new Lienzo(40, 40, E);
        DibujarCubo(L, ang, 4f);
        return L.Textura();
    }

    static void DibujarCubo(Lienzo L, float ang, float margen)
    {
        float a = -ang * Mathf.Deg2Rad, ca = Mathf.Cos(a), sa = Mathf.Sin(a);
        // El dibujo (cuerpo de y=3 a 22 y asa hasta y≈35) se reduce y se centra en el lienzo de 32
        // para que el asa no se corte por arriba.
        const float k = 0.88f, centroY = 19f;
        System.Func<float, float, Vector2> G = (x, y) =>
        {
            float dx = 16f + (x - margen - 16f) / k, dy = centroY + (y - margen - 16f) / k;
            float px = dx - 16f, py = dy - 14f;
            return new Vector2(16f + px * ca - py * sa, 14f + px * sa + py * ca);
        };
        Color metal = C(0.66f, 0.72f, 0.8f);
        L.Forma((x, y) => { var p = G(x, y); return Lienzo.Arco(p.x, p.y, 16, 22, 11.5f, 1.6f, 15f, 165f); }, C(0.3f, 0.33f, 0.38f));
        var cuerpo = new[] { new Vector2(9, 3), new Vector2(23, 3), new Vector2(27, 22), new Vector2(5, 22) };
        L.FormaSombreada((x, y) => { var p = G(x, y); return Lienzo.Poligono(p.x, p.y, cuerpo); }, (x, y) =>
        {
            var p = G(x, y);
            float f = 1.15f - ((p.x - 5f) / 22f) * 0.5f;
            if (Mathf.Abs(p.y - 8f) < 1f || Mathf.Abs(p.y - 17f) < 1f) f -= 0.25f;
            return Lienzo.Escalar(metal, f);
        });
        L.Forma((x, y) => { var p = G(x, y); return Lienzo.Elipse(p.x, p.y, 16, 22, 11f, 3.2f); }, C(0.38f, 0.42f, 0.5f));
        L.Forma((x, y) => { var p = G(x, y); return Lienzo.Elipse(p.x, p.y, 16, 22.4f, 9.4f, 2.2f); }, C(0.35f, 0.68f, 0.97f));
        L.Forma((x, y) => { var p = G(x, y); return Lienzo.Elipse(p.x, p.y, 13, 22.8f, 3f, 0.7f); }, C(1, 1, 1, 0.7f));
    }

    static Sprite CrearGota()
    {
        var L = new Lienzo(16, 16, E);
        var tri = new[] { new Vector2(3.9f, 7f), new Vector2(12.1f, 7f), new Vector2(8f, 15.5f) };
        L.Forma((x, y) => Mathf.Min(Lienzo.Circulo(x, y, 8, 6, 4.6f), Lienzo.Poligono(x, y, tri)), C(0.88f, 0.88f, 0.88f));
        L.Forma((x, y) => Lienzo.Circulo(x, y, 6.4f, 6.4f, 1.3f), Color.white);
        return L.CrearSprite(Centro, 16);
    }

    static Sprite CrearCirculoSuave()
    {
        var L = new Lienzo(32, 32, 1);
        L.Rellenar((x, y) =>
        {
            float d = Mathf.Sqrt((x - 16) * (x - 16) + (y - 16) * (y - 16)) / 15.5f;
            float a = Mathf.Clamp01(1f - d);
            return C(1, 1, 1, a * a);
        });
        return L.CrearSprite(Centro, 32);
    }

    static Sprite CrearMarcoOnda()
    {
        var L = new Lienzo(64, 64, 1);
        L.Forma((x, y) => Mathf.Abs(Lienzo.Caja(x, y, 32, 32, 30, 30, 7)) - 1.8f, Color.white);
        return L.CrearSprite(Centro, 64);
    }

    static Sprite CrearChispa()
    {
        var L = new Lienzo(16, 16, E);
        L.Forma((x, y) => Mathf.Min(Lienzo.Elipse(x, y, 8, 8, 7.5f, 1.4f), Lienzo.Elipse(x, y, 8, 8, 1.4f, 7.5f)), Color.white);
        L.Forma((x, y) => Lienzo.Circulo(x, y, 8, 8, 2.2f), Color.white);
        return L.CrearSprite(Centro, 16);
    }

    static Sprite CrearHoja()
    {
        var L = new Lienzo(12, 12, E);
        L.Forma((x, y) => Lienzo.Elipse(x, y, 6, 6, 5.2f, 2.3f, 30f), Color.white);
        return L.CrearSprite(Centro, 12);
    }

    static Sprite CrearBlanco()
    {
        var L = new Lienzo(4, 4, 1);
        L.Rellenar((x, y) => Color.white);
        return L.CrearSprite(Centro, 4);
    }

    static Sprite CrearNube()
    {
        var L = new Lienzo(64, 40, 1);
        L.Rellenar((x, y) =>
        {
            float d = Mathf.Min(Mathf.Min(Lienzo.Circulo(x, y, 20, 18, 11), Lienzo.Circulo(x, y, 36, 22, 13)),
                                Mathf.Min(Lienzo.Circulo(x, y, 48, 17, 9), Lienzo.Circulo(x, y, 30, 13, 10)));
            return C(0, 0, 0, Mathf.Clamp01(-d / 6f));
        });
        return L.CrearSprite(Centro, 16);
    }

    // =====================================================================
    // Decoración
    // =====================================================================
    static Sprite CrearHierba(Color osc, Color cla)
    {
        var L = new Lienzo(16, 16, E);
        L.Forma((x, y) => Lienzo.Segmento(x, y, 8, 0.8f, 3, 10, 0.9f), osc);
        L.Forma((x, y) => Lienzo.Segmento(x, y, 8, 0.8f, 13, 9.5f, 0.9f), osc);
        L.Forma((x, y) => Lienzo.Segmento(x, y, 8, 0.8f, 5.5f, 13, 0.9f), cla);
        L.Forma((x, y) => Lienzo.Segmento(x, y, 8, 0.8f, 10.5f, 12.5f, 0.9f), cla);
        L.Forma((x, y) => Lienzo.Segmento(x, y, 8, 0.8f, 8, 15, 0.9f), cla);
        return L.CrearSprite(new Vector2(0.5f, 0.05f), 16);
    }

    static Sprite CrearFlor(Color petalo)
    {
        var L = new Lienzo(12, 12, E);
        for (int k = 0; k < 5; k++)
        {
            float a = (90f + k * 72f) * Mathf.Deg2Rad;
            float px = 6f + Mathf.Cos(a) * 3f, py = 6f + Mathf.Sin(a) * 3f;
            L.Forma((x, y) => Lienzo.Circulo(x, y, px, py, 2.3f), petalo);
        }
        L.Forma((x, y) => Lienzo.Circulo(x, y, 6, 6, 1.8f), C(1f, 0.8f, 0.25f));
        return L.CrearSprite(Centro, 12);
    }

    static Sprite CrearCesped(Color osc, Color cla, bool otono)
    {
        var L = new Lienzo(128, 128, 1);
        L.Rellenar((x, y) =>
        {
            float n = Lienzo.Ruido(x / 16f, y / 16f, 90, 8) * 0.6f + Lienzo.Ruido(x / 8f, y / 8f, 91, 16) * 0.4f;
            return Color.Lerp(osc, cla, n);
        });
        var rnd = new System.Random(5);
        for (int i = 0; i < 140; i++)
        {
            float px = 3f + R(rnd) * 122f, py = 3f + R(rnd) * 120f;
            float lx = (R(rnd) - 0.5f) * 2f, ly = 2.5f + R(rnd) * 2f;
            Color c = R(rnd) < 0.5f ? Lienzo.Escalar(osc, 0.85f) : Lienzo.Escalar(cla, 1.12f);
            L.Forma((x, y) => Lienzo.Segmento(x, y, px, py, px + lx, py + ly, 0.55f), c);
        }
        if (otono)
        {
            // hojitas caídas sobre la hierba
            Color[] hojas = { C(0.9f, 0.5f, 0.15f), C(0.8f, 0.27f, 0.13f), C(0.95f, 0.75f, 0.25f) };
            for (int i = 0; i < 40; i++)
            {
                float px = 4f + R(rnd) * 120f, py = 4f + R(rnd) * 120f, ang = R(rnd) * 180f;
                Color c = hojas[i % hojas.Length];
                L.Forma((x, y) => Lienzo.Elipse(x, y, px, py, 2.2f, 1.1f, ang), c);
            }
        }
        return L.CrearSprite(Centro, 32, default(Vector4), true);
    }

    static Sprite CrearMarcoTablero()
    {
        var L = new Lienzo(64, 64, 1);
        L.Forma((x, y) => Lienzo.Caja(x, y, 32, 32, 32, 32, 16), C(0.33f, 0.22f, 0.13f));
        Color madera = C(0.55f, 0.37f, 0.21f);
        L.FormaSombreada((x, y) => Lienzo.Caja(x, y, 32, 32, 29.5f, 29.5f, 13.5f),
            (x, y) => Lienzo.Escalar(madera, 0.88f + Lienzo.Ruido(x * 0.12f, y * 1.3f, 33) * 0.24f));
        return L.CrearSprite(Centro, 64, new Vector4(22, 22, 22, 22));
    }

    static Sprite CrearSombraTablero()
    {
        var L = new Lienzo(64, 64, 1);
        L.Rellenar((x, y) => C(0, 0, 0, Mathf.Clamp01(-Lienzo.Caja(x, y, 32, 32, 30, 30, 18) / 10f) * 0.55f));
        return L.CrearSprite(Centro, 64, new Vector4(24, 24, 24, 24));
    }

    // =====================================================================
    // Interfaz
    // =====================================================================
    static Texture2D CrearRedondo(Color c)
    {
        var L = new Lienzo(64, 64, 1);
        L.Forma((x, y) => Lienzo.Caja(x, y, 32, 32, 31.5f, 31.5f, 18f), c);
        return L.Textura();
    }

    static Texture2D CrearPildora()
    {
        var L = new Lienzo(24, 24, 1);
        L.Forma((x, y) => Lienzo.Caja(x, y, 12, 12, 11.5f, 11.5f, 11.5f), Color.white);
        return L.Textura();
    }

    static Texture2D CrearIcoDeshacer()
    {
        var L = new Lienzo(64, 64, 1);
        var punta = new[] { new Vector2(10, 31), new Vector2(28, 31), new Vector2(19, 19) };
        L.Forma((x, y) => Mathf.Min(Lienzo.Arco(x, y, 34, 30, 15, 6.5f, -40f, 180f), Lienzo.Poligono(x, y, punta)), Color.white);
        return L.Textura();
    }

    static Texture2D CrearIcoReiniciar()
    {
        var L = new Lienzo(64, 64, 1);
        float a = 30f * Mathf.Deg2Rad;
        Vector2 fin = new Vector2(32 + 17 * Mathf.Cos(a), 32 + 17 * Mathf.Sin(a));
        Vector2 tang = new Vector2(-Mathf.Sin(a), Mathf.Cos(a));
        Vector2 nor = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        var punta = new[] { fin + nor * 8.5f, fin - nor * 8.5f, fin + tang * 10f };
        L.Forma((x, y) => Mathf.Min(Lienzo.Arco(x, y, 32, 32, 17, 6.5f, 70f, 390f), Lienzo.Poligono(x, y, punta)), Color.white);
        return L.Textura();
    }

    static Texture2D CrearIcoNiveles()
    {
        var L = new Lienzo(64, 64, 1);
        L.Forma((x, y) => Mathf.Min(
            Mathf.Min(Lienzo.Caja(x, y, 20, 20, 9, 9, 3), Lienzo.Caja(x, y, 44, 20, 9, 9, 3)),
            Mathf.Min(Lienzo.Caja(x, y, 20, 44, 9, 9, 3), Lienzo.Caja(x, y, 44, 44, 9, 9, 3))), Color.white);
        return L.Textura();
    }

    static Texture2D CrearIcoCandado()
    {
        var L = new Lienzo(64, 64, 1);
        System.Func<float, float, float> cuerpo = (x, y) => Lienzo.Caja(x, y, 32, 22, 21, 15, 4);
        System.Func<float, float, float> agujero = (x, y) => Mathf.Min(Lienzo.Circulo(x, y, 32, 24, 3.2f), Lienzo.Caja(x, y, 32, 19, 1.8f, 4.2f, 1.2f));
        L.Forma((x, y) => Mathf.Max(cuerpo(x, y), -agujero(x, y)), Color.white);
        L.Forma((x, y) => Lienzo.Arco(x, y, 32, 37, 14, 7f, 0f, 180f), Color.white);
        return L.Textura();
    }

    static Texture2D CrearIcoAjustes()
    {
        var L = new Lienzo(64, 64, 1);
        L.Forma((x, y) =>
        {
            float d = Mathf.Abs(Lienzo.Circulo(x, y, 32, 32, 0) - 17f) - 6f;
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f, cx = Mathf.Cos(a), sy = Mathf.Sin(a);
                d = Mathf.Min(d, Lienzo.Segmento(x, y, 32 + cx * 20f, 32 + sy * 20f, 32 + cx * 26f, 32 + sy * 26f, 4.5f));
            }
            return Mathf.Max(d, -Lienzo.Circulo(x, y, 32, 32, 9f));
        }, Color.white);
        return L.Textura();
    }

    static Texture2D CrearIcoSalir()
    {
        var L = new Lienzo(64, 64, 1);
        L.Forma((x, y) => Mathf.Min(Lienzo.Segmento(x, y, 34, 32, 57, 32, 3.5f),
            Mathf.Min(Lienzo.Segmento(x, y, 46, 44, 57, 32, 3.5f), Lienzo.Segmento(x, y, 46, 20, 57, 32, 3.5f))), Color.white);
        L.Forma((x, y) => Lienzo.Arco(x, y, 29, 32, 21, 5f, 55f, 305f), Color.white);
        return L.Textura();
    }

    static Texture2D CrearIcoCheck()
    {
        var L = new Lienzo(64, 64, 1);
        L.Forma((x, y) => Mathf.Min(Lienzo.Segmento(x, y, 13, 33, 26, 19, 5f), Lienzo.Segmento(x, y, 26, 19, 51, 46, 5f)), Color.white);
        return L.Textura();
    }

    static Texture2D CrearIcoFlecha()
    {
        var L = new Lienzo(64, 64, 1);
        var punta = new[] { new Vector2(34, 50), new Vector2(34, 14), new Vector2(54, 32) };
        L.Forma((x, y) => Mathf.Min(Lienzo.Segmento(x, y, 12, 32, 38, 32, 5f), Lienzo.Poligono(x, y, punta)), Color.white);
        return L.Textura();
    }

    // Casilla de tierra mojada con una gota (contador de la barra superior).
    static Texture2D CrearIcoTierraMojada()
    {
        var L = new Lienzo(64, 64, 1);
        Color tierra = C(0.45f, 0.3f, 0.2f);
        L.Forma((x, y) => Lienzo.Caja(x, y, 30, 26, 25, 21, 7), C(0.25f, 0.16f, 0.1f));
        L.FormaSombreada((x, y) => Lienzo.Caja(x, y, 30, 27, 23, 19, 6), (x, y) =>
        {
            float f = Mathf.Repeat(y, 9f) < 2.5f ? 0.8f : 1f;
            if (y > 41f) f *= 1.15f;
            return Lienzo.Escalar(tierra, f);
        });
        var tri = new[] { new Vector2(35.5f, 42f), new Vector2(52.5f, 42f), new Vector2(44f, 61f) };
        L.Forma((x, y) => Mathf.Min(Lienzo.Circulo(x, y, 44, 39, 10f), Lienzo.Poligono(x, y, tri)) - 2.5f, C(0.1f, 0.2f, 0.35f));
        L.Forma((x, y) => Mathf.Min(Lienzo.Circulo(x, y, 44, 39, 10f), Lienzo.Poligono(x, y, tri)), C(0.35f, 0.68f, 0.97f));
        L.Forma((x, y) => Lienzo.Circulo(x, y, 40.5f, 37.5f, 2.8f), C(1, 1, 1, 0.9f));
        return L.Textura();
    }

    static Texture2D CrearIcoAyuda()
    {
        var L = new Lienzo(64, 64, 1);
        float ex = 32 + 11 * Mathf.Cos(-60f * Mathf.Deg2Rad), ey = 42 + 11 * Mathf.Sin(-60f * Mathf.Deg2Rad);
        L.Forma((x, y) => Mathf.Min(Mathf.Min(
                Lienzo.Arco(x, y, 32, 42, 11, 7f, -60f, 160f),
                Lienzo.Segmento(x, y, ex, ey, 32, 27, 3.5f)),
                Mathf.Min(Lienzo.Segmento(x, y, 32, 27, 32, 23, 3.5f), Lienzo.Circulo(x, y, 32, 11, 4.8f))),
            Color.white);
        return L.Textura();
    }

    // Mano que señala hacia arriba (la punta del índice está en x=24, y=60 de 64).
    static Texture2D CrearIcoMano()
    {
        var L = new Lienzo(64, 64, 1);
        System.Func<float, float, float> mano = (x, y) => Mathf.Min(
            Mathf.Min(Lienzo.Segmento(x, y, 24, 27, 24, 53.5f, 6.5f), Lienzo.Caja(x, y, 33, 17, 14, 12.5f, 7f)),
            Mathf.Min(Mathf.Min(Lienzo.Segmento(x, y, 33.5f, 26, 33.5f, 32, 5.5f), Lienzo.Segmento(x, y, 42, 24, 42, 29, 5f)),
                      Lienzo.Segmento(x, y, 19, 14, 12, 24, 4.5f)));
        L.Forma((x, y) => mano(x, y) - 2.6f, C(0.22f, 0.15f, 0.1f));
        L.Forma((x, y) => mano(x, y), Color.white);
        L.Forma((x, y) => Lienzo.Caja(x, y, 33, 9, 14, 4, 4) , C(0.85f, 0.85f, 0.88f));
        return L.Textura();
    }

    static Texture2D CrearAnillo()
    {
        var L = new Lienzo(64, 64, 1);
        L.Forma((x, y) => Mathf.Abs(Lienzo.Circulo(x, y, 32, 32, 27f)) - 3f, Color.white);
        return L.Textura();
    }

    // =====================================================================
    // Mundo de otoño
    // =====================================================================

    // Piedra muro: un murete de piedras que corta el paso del agua.
    static Sprite CrearMuro()
    {
        var L = new Lienzo(32, 32, E);
        Color suelo = C(0.42f, 0.35f, 0.28f);
        L.Rellenar((x, y) => Lienzo.Escalar(suelo, (0.85f + Lienzo.Ruido(x * 0.4f, y * 0.4f, 71) * 0.25f) * Bisel(x, y)));
        // sombra del muro
        L.Forma((x, y) => Lienzo.Caja(x, y, 17f, 12.5f, 14.5f, 11f, 3f), C(0f, 0f, 0f, 0.4f));
        // argamasa (fondo oscuro del muro)
        L.Forma((x, y) => Lienzo.Caja(x, y, 16f, 15f, 14f, 11.5f, 2.5f), C(0.17f, 0.15f, 0.15f));
        Color piedra = C(0.5f, 0.53f, 0.6f);
        // tres hileras de piedras rectangulares, alternadas como en un muro de verdad
        float[][] hileras =
        {
            new[] { 2.6f, 11f, 20.5f, 29.4f },                // abajo
            new[] { 2.6f, 7.5f, 16.5f, 25f, 29.4f },         // centro
            new[] { 2.6f, 11.5f, 20f, 29.4f },               // arriba
        };
        float[] y0 = { 4.2f, 11.8f, 19.4f };
        int semilla = 80;
        for (int f = 0; f < 3; f++)
        {
            var bordes = hileras[f];
            for (int i = 0; i < bordes.Length - 1; i++)
            {
                float xa = bordes[i] + 0.55f, xb = bordes[i + 1] - 0.55f;
                float ya = y0[f] + 0.5f, yb = y0[f] + 6.9f;
                float cx = (xa + xb) / 2f, cy = (ya + yb) / 2f, hw = (xb - xa) / 2f, hh = (yb - ya) / 2f;
                float tono = 0.85f + Lienzo.Hash(f, i, semilla) * 0.3f;
                L.FormaSombreada((x, y) => Lienzo.Caja(x, y, cx, cy, hw, hh, 1.6f), (x, y) =>
                {
                    float k = (y - (cy - hh)) / (2f * hh);             // 0 abajo, 1 arriba
                    float lx = (x - (cx - hw)) / (2f * hw);
                    float sombra = Mathf.Lerp(0.72f, 1.18f, k) * Mathf.Lerp(1.06f, 0.94f, lx);
                    float n = Lienzo.Ruido(x * 0.7f, y * 0.7f, semilla + f * 7 + i) * 0.16f - 0.08f;
                    return Lienzo.Escalar(piedra, tono * sombra + n);
                });
            }
        }
        // borde superior iluminado
        L.Forma((x, y) => Lienzo.Segmento(x, y, 4f, 26.2f, 28f, 26.2f, 0.45f), C(1f, 1f, 1f, 0.35f));
        return L.CrearSprite(Centro, 32);
    }

    // Calabaza (cultivo del mundo de otoño). 32x44 con el pivote en la base.
    static Sprite CrearCalabaza()
    {
        var L = BaseCultivo();
        Color hoja = C(0.3f, 0.55f, 0.22f);
        HojaEn(L, 8.5f, 16.5f, 5.5f, 3f, 30f, hoja);
        HojaEn(L, 23.5f, 17f, 5.5f, 3f, -30f, hoja);
        Color naranja = C(0.95f, 0.55f, 0.15f);
        System.Func<float, float, float> cuerpo = (x, y) => Mathf.Min(Lienzo.Elipse(x, y, 16f, 10f, 9.5f, 7.5f),
            Mathf.Min(Lienzo.Elipse(x, y, 9.5f, 9.5f, 6.5f, 7f), Lienzo.Elipse(x, y, 22.5f, 9.5f, 6.5f, 7f)));
        L.Forma((x, y) => cuerpo(x, y) - 0.8f, C(0.55f, 0.27f, 0.06f));
        L.FormaSombreada((x, y) => cuerpo(x, y), (x, y) =>
        {
            float lado = Mathf.Abs(x - 16f) / 13f;
            float f = 1.12f - lado * 0.35f + (y - 10f) * 0.02f;
            // gajos
            float g = Mathf.Min(Mathf.Abs(x - 12.2f), Mathf.Min(Mathf.Abs(x - 19.8f), Mathf.Abs(x - 16f)));
            if (g < 0.6f) f *= 0.82f;
            return Lienzo.Escalar(naranja, f);
        });
        L.Forma((x, y) => Lienzo.Elipse(x, y, 12.5f, 13f, 2.5f, 1.2f, 15f), C(1f, 0.85f, 0.6f, 0.55f));
        // tallo
        L.Forma((x, y) => Lienzo.Segmento(x, y, 16f, 16f, 17.5f, 20.5f, 1.4f), C(0.42f, 0.36f, 0.16f));
        L.Forma((x, y) => Lienzo.Arco(x, y, 20.5f, 19.5f, 2.4f, 0.8f, 100f, 330f), C(0.3f, 0.5f, 0.2f));
        return L.CrearSprite(PivoteCultivo, 32);
    }

    static Sprite CrearHojaSuelo(Color c)
    {
        var L = new Lienzo(16, 16, E);
        L.Forma((x, y) => Lienzo.Elipse(x, y, 8f, 8f, 6.5f, 3.4f, 35f), c);
        L.Forma((x, y) => Lienzo.Segmento(x, y, 3f, 4.6f, 13f, 11.4f, 0.35f), Lienzo.Escalar(c, 0.7f));
        L.Forma((x, y) => Lienzo.Segmento(x, y, 1.5f, 3.5f, 3.5f, 5f, 0.5f), C(0.45f, 0.3f, 0.15f));
        return L.CrearSprite(Centro, 16);
    }

    // =====================================================================
    // Mundo de verano
    // =====================================================================
    static Sprite CrearTierraArida(int estado)
    {
        var L = new Lienzo(32, 32, E);
        Color baseC = estado == 0 ? C(0.82f, 0.63f, 0.34f) : (estado == 1 ? C(0.69f, 0.49f, 0.29f) : C(0.43f, 0.32f, 0.22f));
        L.Rellenar((x, y) =>
        {
            float n = Lienzo.Ruido(x * 0.32f, y * 0.3f, 121 + estado) * 0.6f + Lienzo.Ruido(x * 1.1f, y * 1.1f, 140) * 0.4f;
            float f = 0.86f + n * 0.25f;
            return Lienzo.Escalar(baseC, f * Bisel(x, y));
        });
        var rnd = new System.Random(151 + estado);
        for (int i = 0; i < 12; i++)
        {
            float px = 2f + R(rnd) * 28f, py = 2f + R(rnd) * 28f, radio = 0.4f + R(rnd) * 0.4f;
            L.Forma((x, y) => Lienzo.Circulo(x, y, px, py, radio), Lienzo.Escalar(baseC, 1.22f));
        }
        Vector2[][] grietas =
        {
            new[] { new Vector2(1, 9), new Vector2(7, 11), new Vector2(12, 9), new Vector2(17, 13), new Vector2(23, 11), new Vector2(30, 13) },
            new[] { new Vector2(10, 1), new Vector2(12, 5), new Vector2(12, 9), new Vector2(15, 17), new Vector2(13, 23), new Vector2(17, 31) },
            new[] { new Vector2(3, 22), new Vector2(8, 20), new Vector2(13, 23), new Vector2(21, 23), new Vector2(26, 28), new Vector2(31, 27) },
            new[] { new Vector2(23, 11), new Vector2(25, 6), new Vector2(29, 4) },
            new[] { new Vector2(8, 20), new Vector2(6, 15), new Vector2(7, 11) },
        };
        Color grieta = estado == 2 ? C(0.19f, 0.16f, 0.13f, 0.65f) : C(0.31f, 0.18f, 0.1f, 0.85f);
        Color borde = estado == 2 ? C(0.56f, 0.44f, 0.29f, 0.45f) : C(1f, 0.8f, 0.48f, 0.65f);
        foreach (var camino in grietas)
            for (int i = 1; i < camino.Length; i++)
            {
                Vector2 a = camino[i - 1], b = camino[i];
                L.Forma((x, y) => Lienzo.Segmento(x, y, a.x + 0.35f, a.y - 0.45f, b.x + 0.35f, b.y - 0.45f, 0.7f), borde);
                L.Forma((x, y) => Lienzo.Segmento(x, y, a.x, a.y, b.x, b.y, estado == 2 ? 0.35f : 0.65f), grieta);
            }
        if (estado == 2)
            for (int i = 0; i < 7; i++)
            {
                float px = 4f + R(rnd) * 24f, py = 4f + R(rnd) * 24f;
                L.Forma((x, y) => Lienzo.Elipse(x, y, px, py, 1.2f, 0.55f), C(0.65f, 0.87f, 1f, 0.65f));
            }
        return L.CrearSprite(Centro, 32);
    }

    // Dos indicadores vacíos, uno lleno o ambos llenos: se distinguen sin depender del color.
    static Sprite CrearMarcaArida(int n)
    {
        var L = new Lienzo(32, 24, E);
        L.Forma((x, y) => Lienzo.Caja(x, y, 16f, 12f, 14.5f, 9f, 6f), C(0.21f, 0.14f, 0.08f, 0.82f));
        for (int i = 0; i < 2; i++)
        {
            float cx = i == 0 ? 9.5f : 22.5f;
            L.Forma((x, y) => Mathf.Abs(Lienzo.Circulo(x, y, cx, 12f, 4.1f)) - 1f, C(1f, 0.87f, 0.56f, 0.95f));
            if (i < n) L.Forma((x, y) => Lienzo.Circulo(x, y, cx, 12f, 2.8f), C(0.43f, 0.82f, 1f));
        }
        return L.CrearSprite(Centro, 32);
    }

    static Sprite CrearGirasol()
    {
        var L = BaseCultivo();
        L.Forma((x, y) => Lienzo.Segmento(x, y, 16f, 3f, 16f, 29f, 1.25f), C(0.27f, 0.53f, 0.2f));
        HojaEn(L, 10f, 13f, 6.2f, 2.7f, 35f, C(0.33f, 0.63f, 0.22f));
        HojaEn(L, 22f, 18f, 6.3f, 2.8f, -30f, C(0.27f, 0.58f, 0.2f));
        for (int i = 0; i < 10; i++)
        {
            float ang = i * 36f, a = ang * Mathf.Deg2Rad;
            float px = 16f + Mathf.Cos(a) * 6.8f, py = 29f + Mathf.Sin(a) * 6.8f;
            L.Forma((x, y) => Lienzo.Elipse(x, y, px, py, 4.1f, 2.25f, ang), i % 2 == 0 ? C(1f, 0.78f, 0.17f) : C(1f, 0.87f, 0.28f));
        }
        L.Forma((x, y) => Lienzo.Circulo(x, y, 16f, 29f, 4.8f), C(0.43f, 0.24f, 0.1f));
        L.Forma((x, y) => Lienzo.Circulo(x, y, 16f, 29f, 3.5f), C(0.65f, 0.39f, 0.13f));
        for (int i = 0; i < 5; i++)
        {
            float a = i * 72f * Mathf.Deg2Rad;
            float px = 16f + Mathf.Cos(a) * 2f, py = 29f + Mathf.Sin(a) * 2f;
            L.Forma((x, y) => Lienzo.Circulo(x, y, px, py, 0.55f), C(0.3f, 0.16f, 0.08f));
        }
        return L.CrearSprite(PivoteCultivo, 32);
    }

    // =====================================================================
    // Mundo de invierno
    // =====================================================================
    static void CopoEn(Lienzo L, float cx, float cy, float radio, float grosor, Color c)
    {
        for (int i = 0; i < 6; i++)
        {
            float a = i * 60f * Mathf.Deg2Rad, dx = Mathf.Cos(a), dy = Mathf.Sin(a);
            float ex = cx + dx * radio, ey = cy + dy * radio;
            L.Forma((x, y) => Lienzo.Segmento(x, y, cx, cy, ex, ey, grosor), c);
            for (int lado = -1; lado <= 1; lado += 2)
            {
                float b = a + lado * 52f * Mathf.Deg2Rad;
                float bx = cx + dx * radio * 0.53f, by = cy + dy * radio * 0.53f;
                L.Forma((x, y) => Lienzo.Segmento(x, y, bx, by, bx + Mathf.Cos(b) * radio * 0.37f, by + Mathf.Sin(b) * radio * 0.37f, grosor * 0.75f), c);
            }
        }
    }

    static Sprite CrearCopo()
    {
        var L = new Lienzo(32, 32, E);
        CopoEn(L, 16f, 16f, 11.2f, 1.15f, C(0.3f, 0.6f, 0.85f));
        CopoEn(L, 16f, 16f, 10.2f, 0.75f, C(0.93f, 0.99f, 1f));
        L.Forma((x, y) => Lienzo.Circulo(x, y, 16f, 16f, 2f), Color.white);
        return L.CrearSprite(Centro, 32);
    }

    static Sprite CrearHielo()
    {
        var L = new Lienzo(32, 32, E);
        var borde = new[] { new Vector2(8, 3), new Vector2(22, 2), new Vector2(29, 9), new Vector2(30, 22), new Vector2(23, 29), new Vector2(10, 30), new Vector2(2, 22), new Vector2(2, 11) };
        L.Forma((x, y) => Lienzo.Poligono(x, y, borde) - 0.8f, C(0.13f, 0.36f, 0.55f));
        L.FormaSombreada((x, y) => Lienzo.Poligono(x, y, borde), (x, y) =>
        {
            float n = Lienzo.Ruido(x * 0.35f, y * 0.35f, 251);
            return Color.Lerp(C(0.31f, 0.7f, 0.92f), C(0.65f, 0.89f, 0.98f), Mathf.Clamp01((y / 32f) * 0.7f + n * 0.3f));
        });
        L.Forma((x, y) => Lienzo.Segmento(x, y, 3f, 11f, 8f, 4f, 0.8f), C(0.92f, 0.99f, 1f));
        L.Forma((x, y) => Lienzo.Segmento(x, y, 8f, 4f, 19f, 3f, 0.6f), C(0.8f, 0.95f, 1f));
        L.Forma((x, y) => Lienzo.Segmento(x, y, 25f, 25f, 29f, 21f, 0.6f), C(0.8f, 0.95f, 1f));
        L.Forma((x, y) => Lienzo.Segmento(x, y, 5f, 18f, 10f, 15f, 0.4f), C(0.28f, 0.55f, 0.75f));
        L.Forma((x, y) => Lienzo.Segmento(x, y, 22f, 6f, 25f, 10f, 0.4f), C(0.28f, 0.55f, 0.75f));
        L.Forma((x, y) => Lienzo.Circulo(x, y, 16f, 16f, 8f), C(0.21f, 0.49f, 0.72f, 0.72f));
        CopoEn(L, 16f, 16f, 6.5f, 0.62f, C(0.93f, 0.99f, 1f));
        L.Forma((x, y) => Lienzo.Circulo(x, y, 16f, 16f, 1.2f), Color.white);
        return L.CrearSprite(Centro, 32);
    }

    static Sprite CrearCristal()
    {
        var L = new Lienzo(16, 16, E);
        var forma = new[] { new Vector2(8, 15), new Vector2(12, 7), new Vector2(8, 1), new Vector2(4, 7) };
        L.Forma((x, y) => Lienzo.Poligono(x, y, forma) - 0.6f, C(0.23f, 0.53f, 0.75f));
        L.Forma((x, y) => Lienzo.Poligono(x, y, forma), C(0.67f, 0.9f, 1f));
        L.Forma((x, y) => Lienzo.Segmento(x, y, 8f, 14f, 8f, 2f, 0.5f), Color.white);
        return L.CrearSprite(Centro, 16);
    }

    static Sprite CrearCespedInvierno()
    {
        var L = new Lienzo(128, 128, 1);
        L.Rellenar((x, y) => Color.Lerp(C(0.67f, 0.82f, 0.9f), C(0.86f, 0.94f, 0.98f), Lienzo.Ruido(x / 16f, y / 16f, 96, 8)));
        var rnd = new System.Random(97);
        for (int i = 0; i < 125; i++)
        {
            float px = R(rnd) * 128f, py = R(rnd) * 128f, r = 0.5f + R(rnd) * 1.6f;
            L.Forma((x, y) => Lienzo.Circulo(x, y, px, py, r), C(0.94f, 0.99f, 1f, 0.65f));
        }
        return L.CrearSprite(Centro, 32, default(Vector4), true);
    }

    static Sprite CrearCultivoInvierno()
    {
        var L = BaseCultivo();
        L.Forma((x, y) => Lienzo.Segmento(x, y, 16f, 3f, 16f, 17f, 1.3f), C(0.44f, 0.29f, 0.17f));
        float[] y = { 13f, 21f, 29f };
        float[] w = { 13f, 10f, 7f };
        for (int i = 0; i < y.Length; i++)
        {
            float cy = y[i], hw = w[i];
            var verde = new[] { new Vector2(16f - hw, cy - 4f), new Vector2(16f, cy + 8f), new Vector2(16f + hw, cy - 4f) };
            L.Forma((x, py) => Lienzo.Poligono(x, py, verde) - 0.6f, C(0.13f, 0.33f, 0.3f));
            L.Forma((x, py) => Lienzo.Poligono(x, py, verde), i % 2 == 0 ? C(0.24f, 0.58f, 0.45f) : C(0.3f, 0.65f, 0.52f));
            var nieve = new[] { new Vector2(16f - hw * 0.75f, cy - 0.5f), new Vector2(16f, cy + 8f), new Vector2(16f + hw * 0.75f, cy - 0.5f) };
            L.Forma((x, py) => Lienzo.Poligono(x, py, nieve), C(0.87f, 0.97f, 1f));
            L.Forma((x, py) => Lienzo.Circulo(x, py, 16f - hw * 0.35f, cy + 0.5f, 1.2f), C(0.87f, 0.97f, 1f));
            L.Forma((x, py) => Lienzo.Circulo(x, py, 16f + hw * 0.35f, cy + 0.5f, 1.2f), C(0.87f, 0.97f, 1f));
        }
        L.Forma((x, y) => Lienzo.Circulo(x, y, 16f, 37f, 1.5f), Color.white);
        return L.CrearSprite(PivoteCultivo, 32);
    }

    // =====================================================================
    // Mundo extra: jardín crepuscular
    // =====================================================================
    static Sprite CrearCespedExtra()
    {
        var L = new Lienzo(128, 128, 1);
        L.Rellenar((x, y) =>
        {
            float n = Lienzo.Ruido(x / 16f, y / 16f, 173, 8) * 0.65f + Lienzo.Ruido(x / 8f, y / 8f, 174, 16) * 0.35f;
            return Color.Lerp(C(0.23f, 0.17f, 0.33f), C(0.36f, 0.29f, 0.48f), n);
        });
        var rnd = new System.Random(175);
        for (int i = 0; i < 125; i++)
        {
            float px = 4f + R(rnd) * 120f, py = 4f + R(rnd) * 120f;
            float dx = (R(rnd) - 0.5f) * 2.5f, dy = 2f + R(rnd) * 3f;
            Color c = i % 3 == 0 ? C(0.42f, 0.64f, 0.58f, 0.65f) : (i % 3 == 1 ? C(0.57f, 0.4f, 0.72f, 0.65f) : C(0.29f, 0.24f, 0.42f));
            L.Forma((x, y) => Lienzo.Segmento(x, y, px, py, px + dx, py + dy, 0.55f), c);
            if (i % 5 == 0) L.Forma((x, y) => Lienzo.Circulo(x, y, px + dx, py + dy, 0.75f), C(0.97f, 0.78f, 0.43f, 0.65f));
        }
        return L.CrearSprite(Centro, 32, default(Vector4), true);
    }

    static Sprite CrearBrilloExtra()
    {
        var L = new Lienzo(16, 16, E);
        L.Forma((x, y) => Mathf.Min(Lienzo.Elipse(x, y, 8, 8, 7f, 1.4f), Lienzo.Elipse(x, y, 8, 8, 1.4f, 7f)), C(1f, 1f, 1f, 0.9f));
        L.Forma((x, y) => Lienzo.Circulo(x, y, 8, 8, 2.1f), Color.white);
        L.Forma((x, y) => Lienzo.Circulo(x, y, 8, 8, 0.8f), C(1f, 0.96f, 0.82f));
        return L.CrearSprite(Centro, 16);
    }

    static Sprite CrearCristalExtra()
    {
        var L = new Lienzo(16, 16, E);
        var forma = new[] { new Vector2(8, 15), new Vector2(12, 8), new Vector2(8, 1), new Vector2(4, 8) };
        var izquierda = new[] { new Vector2(8, 15), new Vector2(8, 8), new Vector2(4, 8) };
        var derecha = new[] { new Vector2(8, 8), new Vector2(12, 8), new Vector2(8, 1) };
        L.Forma((x, y) => Lienzo.Poligono(x, y, forma) - 0.65f, C(0.22f, 0.16f, 0.34f));
        L.Forma((x, y) => Lienzo.Poligono(x, y, forma), C(0.68f, 0.48f, 0.91f));
        L.Forma((x, y) => Lienzo.Poligono(x, y, izquierda), C(0.88f, 0.72f, 1f));
        L.Forma((x, y) => Lienzo.Poligono(x, y, derecha), C(0.46f, 0.82f, 0.73f));
        L.Forma((x, y) => Lienzo.Segmento(x, y, 8, 14, 8, 2, 0.4f), C(1f, 0.86f, 0.56f));
        return L.CrearSprite(Centro, 16);
    }

    static Sprite CrearCultivoExtra()
    {
        var L = BaseCultivo();
        L.Forma((x, y) => Lienzo.Segmento(x, y, 16, 3.5f, 16, 29, 1.25f), C(0.28f, 0.7f, 0.55f));
        HojaEn(L, 10f, 12f, 6.2f, 2.8f, 32f, C(0.32f, 0.66f, 0.55f));
        HojaEn(L, 22f, 17f, 6.3f, 2.8f, -30f, C(0.25f, 0.56f, 0.5f));
        for (int i = 0; i < 7; i++)
        {
            float a = i * 360f / 7f, rad = a * Mathf.Deg2Rad;
            float px = 16f + Mathf.Cos(rad) * 6.3f, py = 29f + Mathf.Sin(rad) * 6.3f;
            L.Forma((x, y) => Lienzo.Elipse(x, y, px, py, 4.1f, 2.45f, a), i % 2 == 0 ? C(0.76f, 0.48f, 0.94f) : C(0.91f, 0.66f, 1f));
        }
        L.Forma((x, y) => Lienzo.Circulo(x, y, 16, 29, 4.6f), C(0.45f, 0.26f, 0.61f));
        L.Forma((x, y) => Lienzo.Circulo(x, y, 16, 29, 3.1f), C(1f, 0.8f, 0.34f));
        L.Forma((x, y) => Lienzo.Circulo(x, y, 15.2f, 30, 0.75f), C(1f, 0.97f, 0.7f));
        L.Forma((x, y) => Mathf.Min(Lienzo.Elipse(x, y, 25, 36, 3.2f, 0.65f), Lienzo.Elipse(x, y, 25, 36, 0.65f, 3.2f)), C(1f, 0.86f, 0.52f));
        return L.CrearSprite(PivoteCultivo, 32);
    }

    static Sprite CrearHieloExtra()
    {
        var L = new Lienzo(32, 32, E);
        var borde = new[] { new Vector2(8, 3), new Vector2(23, 3), new Vector2(29, 10), new Vector2(28, 23), new Vector2(21, 29), new Vector2(9, 28), new Vector2(3, 21), new Vector2(3, 10) };
        var izquierda = new[] { new Vector2(8, 3), new Vector2(3, 10), new Vector2(3, 21), new Vector2(9, 28), new Vector2(12, 20), new Vector2(12, 10) };
        var derecha = new[] { new Vector2(23, 3), new Vector2(29, 10), new Vector2(28, 23), new Vector2(21, 29), new Vector2(20, 19), new Vector2(21, 10) };
        L.Forma((x, y) => Lienzo.Poligono(x, y, borde) - 0.8f, C(0.19f, 0.13f, 0.32f));
        L.FormaSombreada((x, y) => Lienzo.Poligono(x, y, borde), (x, y) => Color.Lerp(C(0.46f, 0.34f, 0.72f), C(0.42f, 0.76f, 0.74f), y / 32f));
        L.Forma((x, y) => Lienzo.Poligono(x, y, izquierda), C(0.77f, 0.61f, 0.95f, 0.75f));
        L.Forma((x, y) => Lienzo.Poligono(x, y, derecha), C(0.62f, 0.94f, 0.82f, 0.65f));
        L.Forma((x, y) => Lienzo.Segmento(x, y, 4, 21, 9, 27, 0.6f), C(1f, 0.87f, 0.57f));
        L.Forma((x, y) => Lienzo.Segmento(x, y, 24, 6, 28, 11, 0.55f), C(1f, 0.87f, 0.57f));
        L.Forma((x, y) => Lienzo.Caja(x, y, 16, 13.5f, 5.1f, 4.1f, 1.3f), C(0.24f, 0.17f, 0.4f));
        L.Forma((x, y) => Lienzo.Arco(x, y, 16, 17, 3.6f, 1.7f, 0f, 180f), C(0.24f, 0.17f, 0.4f));
        L.Forma((x, y) => Lienzo.Caja(x, y, 16, 13.5f, 3.4f, 2.5f, 0.7f), C(1f, 0.83f, 0.5f));
        L.Forma((x, y) => Lienzo.Circulo(x, y, 16, 13.8f, 0.6f), C(0.37f, 0.24f, 0.52f));
        return L.CrearSprite(Centro, 32);
    }

    // =====================================================================
    // Supervivencia
    // =====================================================================
    static float FormaCorazon(float x, float y)
    {
        var punta = new[] { new Vector2(10.5f, 36f), new Vector2(53.5f, 36f), new Vector2(32f, 9f) };
        return Mathf.Min(Mathf.Min(Lienzo.Circulo(x, y, 21.5f, 40f, 11.5f), Lienzo.Circulo(x, y, 42.5f, 40f, 11.5f)),
                         Lienzo.Poligono(x, y, punta));
    }

    static Texture2D CrearCorazon(Color c, bool brillo)
    {
        var L = new Lienzo(64, 64, 1);
        L.Forma((x, y) => FormaCorazon(x, y) - 2.5f, C(0.25f, 0.05f, 0.07f, c.a));
        L.Forma(FormaCorazon, c);
        if (brillo) L.Forma((x, y) => Lienzo.Elipse(x, y, 20f, 43f, 4.5f, 3f, 30f), C(1f, 1f, 1f, 0.6f));
        return L.Textura();
    }

    static Texture2D CrearIcoCasa()
    {
        var L = new Lienzo(64, 64, 1);
        var tejado = new[] { new Vector2(8f, 32f), new Vector2(56f, 32f), new Vector2(32f, 54f) };
        L.Forma((x, y) => Mathf.Min(Lienzo.Poligono(x, y, tejado),
            Mathf.Max(Lienzo.Caja(x, y, 32f, 21f, 16f, 13f, 2f), -Lienzo.Caja(x, y, 32f, 16f, 5f, 8.5f, 1.5f))), Color.white);
        return L.Textura();
    }
}
