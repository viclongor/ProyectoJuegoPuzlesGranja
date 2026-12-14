using System;
using UnityEngine;

// Pequeño "lienzo" para dibujar sprites por código con bordes suavizados.
// Se trabaja en "unidades de diseño" (por ejemplo 32x32) y se multiplica por 'escala'
// para obtener la resolución real de la textura.
public class Lienzo
{
    public readonly int W, H;       // tamaño real en píxeles
    public readonly int Escala;
    readonly Color[] px;

    public Lienzo(int anchoDiseno, int altoDiseno, int escala = 1)
    {
        Escala = Mathf.Max(1, escala);
        W = anchoDiseno * Escala;
        H = altoDiseno * Escala;
        px = new Color[W * H];
        for (int i = 0; i < px.Length; i++) px[i] = new Color(0f, 0f, 0f, 0f);
    }

    float DX(int x) { return (x + 0.5f) / Escala; }
    float DY(int y) { return (y + 0.5f) / Escala; }

    void Mezclar(int i, Color c, float cobertura)
    {
        float sa = c.a * Mathf.Clamp01(cobertura);
        if (sa <= 0f) return;
        Color d = px[i];
        float oa = sa + d.a * (1f - sa);
        if (oa <= 0f) return;
        px[i] = new Color(
            (c.r * sa + d.r * d.a * (1f - sa)) / oa,
            (c.g * sa + d.g * d.a * (1f - sa)) / oa,
            (c.b * sa + d.b * d.a * (1f - sa)) / oa,
            oa);
    }

    // Rellena todo el lienzo píxel a píxel (sobrescribe).
    public void Rellenar(Func<float, float, Color> color)
    {
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
                px[y * W + x] = color(DX(x), DY(y));
    }

    // Pinta una forma dada por su distancia con signo (negativa dentro, en unidades de diseño).
    public void Forma(Func<float, float, float> sdf, Color c)
    {
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float d = sdf(DX(x), DY(y)) * Escala;
                if (d < 0.5f) Mezclar(y * W + x, c, 0.5f - d);
            }
    }

    // Igual que Forma pero con un color distinto para cada punto.
    public void FormaSombreada(Func<float, float, float> sdf, Func<float, float, Color> color)
    {
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float d = sdf(DX(x), DY(y)) * Escala;
                if (d < 0.5f) Mezclar(y * W + x, color(DX(x), DY(y)), 0.5f - d);
            }
    }

    public Texture2D Textura(bool repetir = false)
    {
        var t = new Texture2D(W, H, TextureFormat.RGBA32, false);
        t.filterMode = FilterMode.Bilinear;
        t.wrapMode = repetir ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        t.SetPixels(px);
        t.Apply();
        return t;
    }

    // ppuDiseno: unidades de diseño por unidad de mundo. bordeDiseno: para sprites "sliced".
    public Sprite CrearSprite(Vector2 pivote, float ppuDiseno, Vector4 bordeDiseno = default(Vector4), bool repetir = false)
    {
        var t = Textura(repetir);
        bool rectCompleto = repetir || bordeDiseno != Vector4.zero;
        return Sprite.Create(t, new Rect(0, 0, W, H), pivote, ppuDiseno * Escala, 0,
            rectCompleto ? SpriteMeshType.FullRect : SpriteMeshType.Tight, bordeDiseno * Escala);
    }

    // ------------------------------------------------------------------
    // Formas (distancias con signo)
    // ------------------------------------------------------------------
    public static float Circulo(float x, float y, float cx, float cy, float r)
    {
        float dx = x - cx, dy = y - cy;
        return Mathf.Sqrt(dx * dx + dy * dy) - r;
    }

    public static float Elipse(float x, float y, float cx, float cy, float rx, float ry, float anguloGrados = 0f)
    {
        float dx = x - cx, dy = y - cy;
        if (anguloGrados != 0f)
        {
            float a = -anguloGrados * Mathf.Deg2Rad;
            float c = Mathf.Cos(a), s = Mathf.Sin(a);
            float nx = dx * c - dy * s;
            float ny = dx * s + dy * c;
            dx = nx; dy = ny;
        }
        float k = Mathf.Sqrt((dx / rx) * (dx / rx) + (dy / ry) * (dy / ry));
        return (k - 1f) * Mathf.Min(rx, ry);
    }

    // Caja con esquinas redondeadas: centro, semiancho, semialto y radio.
    public static float Caja(float x, float y, float cx, float cy, float hw, float hh, float r)
    {
        float qx = Mathf.Abs(x - cx) - (hw - r);
        float qy = Mathf.Abs(y - cy) - (hh - r);
        float ox = Mathf.Max(qx, 0f), oy = Mathf.Max(qy, 0f);
        return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
    }

    // Segmento con grosor (cápsula).
    public static float Segmento(float x, float y, float ax, float ay, float bx, float by, float r)
    {
        float pax = x - ax, pay = y - ay, bax = bx - ax, bay = by - ay;
        float h = Mathf.Clamp01((pax * bax + pay * bay) / Mathf.Max(1e-5f, bax * bax + bay * bay));
        float dx = pax - bax * h, dy = pay - bay * h;
        return Mathf.Sqrt(dx * dx + dy * dy) - r;
    }

    // Arco de circunferencia de a0 a a1 grados (sentido antihorario), con extremos redondeados.
    public static float Arco(float x, float y, float cx, float cy, float r, float grosor, float a0, float a1)
    {
        float ang = Mathf.Atan2(y - cy, x - cx) * Mathf.Rad2Deg;
        float t = Mathf.Repeat(ang - a0, 360f);
        if (t <= a1 - a0)
            return Mathf.Abs(Circulo(x, y, cx, cy, 0f) - r) - grosor * 0.5f;
        float e0x = cx + Mathf.Cos(a0 * Mathf.Deg2Rad) * r, e0y = cy + Mathf.Sin(a0 * Mathf.Deg2Rad) * r;
        float e1x = cx + Mathf.Cos(a1 * Mathf.Deg2Rad) * r, e1y = cy + Mathf.Sin(a1 * Mathf.Deg2Rad) * r;
        return Mathf.Min(Circulo(x, y, e0x, e0y, grosor * 0.5f), Circulo(x, y, e1x, e1y, grosor * 0.5f));
    }

    // Polígono convexo (vértices en cualquier sentido).
    public static float Poligono(float x, float y, Vector2[] v)
    {
        float area = 0f;
        for (int i = 0; i < v.Length; i++)
        {
            Vector2 a = v[i], b = v[(i + 1) % v.Length];
            area += a.x * b.y - b.x * a.y;
        }
        float signo = area >= 0f ? 1f : -1f;
        float d = -1e9f;
        for (int i = 0; i < v.Length; i++)
        {
            Vector2 a = v[i], b = v[(i + 1) % v.Length];
            Vector2 e = b - a;
            Vector2 n = new Vector2(e.y, -e.x).normalized * signo; // normal hacia fuera
            float dist = (x - a.x) * n.x + (y - a.y) * n.y;
            if (dist > d) d = dist;
        }
        return d;
    }

    // ------------------------------------------------------------------
    // Ruido
    // ------------------------------------------------------------------
    public static float Hash(int x, int y, int semilla)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + semilla * 1442695041);
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return (h & 0xFFFFFF) / 16777216f;
        }
    }

    static int Mod(int a, int m) { int r = a % m; return r < 0 ? r + m : r; }

    // Ruido suave. Con periodo > 0 se repite (para texturas que encajan entre sí).
    public static float Ruido(float x, float y, int semilla, int periodo = 0)
    {
        int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
        float fx = x - x0, fy = y - y0;
        fx = fx * fx * (3f - 2f * fx);
        fy = fy * fy * (3f - 2f * fy);
        int x1 = x0 + 1, y1 = y0 + 1;
        if (periodo > 0)
        {
            x0 = Mod(x0, periodo); x1 = Mod(x1, periodo);
            y0 = Mod(y0, periodo); y1 = Mod(y1, periodo);
        }
        float a = Hash(x0, y0, semilla), b = Hash(x1, y0, semilla);
        float c = Hash(x0, y1, semilla), d = Hash(x1, y1, semilla);
        return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
    }

    public static Color Escalar(Color c, float f)
    {
        return new Color(Mathf.Clamp01(c.r * f), Mathf.Clamp01(c.g * f), Mathf.Clamp01(c.b * f), c.a);
    }

    public static Color ConAlfa(Color c, float a)
    {
        c.a = a;
        return c;
    }
}
