using System.Collections.Generic;
using UnityEngine;

// Genera puzles aleatorios para el modo Supervivencia y calcula cuántos cubos hacen falta
// como mínimo (con las mismas reglas que el juego, incluidas las piedras muro).
// Solo lo usa el anfitrión de la sala: los demás reciben el puzle ya hecho.
public static class GeneradorPuzles
{
    public class Puzle
    {
        public string[] filas;
        public int cubos;
        public float tiempo;
        public int mundo;   // 0 primavera, 1 otoño (con muros)
    }

    const int R = GameManager.RadioAgua;
    const int LimiteNodos = 250000;   // el solver se corta aquí (determinista, no depende del móvil)

    public static Puzle Generar(int ronda, int semilla)
    {
        var rnd = new System.Random(semilla);
        int w = Mathf.Min(5 + ronda / 2, 11);
        int h = Mathf.Min(4 + ronda / 3, 9);
        bool otono = ronda >= 4 && ronda % 2 == 0;
        float densidadRocas = Mathf.Min(0.16f + ronda * 0.01f, 0.28f);
        float densidadMuros = otono ? 0.07f : 0f;

        Puzle mejor = null;
        for (int intento = 0; intento < 40; intento++)
        {
            string[] filas = Mapa(w, h, densidadRocas, densidadMuros, rnd);
            int tierra = 0;
            foreach (var f in filas) foreach (char c in f) if (c == '.') tierra++;
            if (tierra < w * h * 0.45f) continue;
            int cubos = CubosMinimos(filas);
            if (cubos < 2) continue;
            mejor = new Puzle { filas = filas, cubos = cubos, mundo = otono ? 1 : 0 };
            float factor = Mathf.Max(0.6f, 1f - ronda * 0.03f);
            mejor.tiempo = Mathf.Round((12f + tierra * 0.45f + cubos * 2.5f) * factor);
            break;
        }
        if (mejor == null)
        {
            // caso de emergencia (casi imposible): un campo sin obstáculos
            var filas = new string[h];
            for (int y = 0; y < h; y++) filas[y] = new string('.', w);
            mejor = new Puzle { filas = filas, cubos = CubosMinimos(filas), mundo = 0, tiempo = 30f };
        }
        return mejor;
    }

    static string[] Mapa(int w, int h, float pRoca, float pMuro, System.Random rnd)
    {
        var g = new char[h, w];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                g[y, x] = rnd.NextDouble() < pRoca ? '#' : '.';
        int muros = Mathf.RoundToInt(w * h * pMuro), puestos = 0, vueltas = 0;
        while (puestos < muros && vueltas++ < 200)
        {
            int x = rnd.Next(w), y = rnd.Next(h), largo = rnd.Next(1, 4);
            bool horizontal = rnd.NextDouble() < 0.5;
            for (int i = 0; i < largo; i++)
            {
                int xx = horizontal ? x + i : x, yy = horizontal ? y : y + i;
                if (xx < w && yy < h) { g[yy, xx] = 'M'; puestos++; }
            }
        }
        var filas = new string[h];
        for (int y = 0; y < h; y++)
        {
            var fila = new char[w];
            for (int x = 0; x < w; x++) fila[x] = g[y, x];
            filas[y] = new string(fila);
        }
        return filas;
    }

    // ------------------------------------------------------------------
    // Solver: mínimo de cubos para mojar toda la tierra (ramificación y poda)
    // ------------------------------------------------------------------
    struct Bits
    {
        public ulong a, b;   // hasta 128 casillas
        public bool Vacio { get { return a == 0UL && b == 0UL; } }
        public bool Tiene(int i) { return i < 64 ? ((a >> i) & 1UL) != 0 : ((b >> (i - 64)) & 1UL) != 0; }
        public void Poner(int i) { if (i < 64) a |= 1UL << i; else b |= 1UL << (i - 64); }
        public Bits Menos(Bits o) { return new Bits { a = a & ~o.a, b = b & ~o.b }; }
        public int Cuenta() { return Pop(a) + Pop(b); }
        public int Comunes(Bits o) { return Pop(a & o.a) + Pop(b & o.b); }
        static int Pop(ulong v)
        {
            v = v - ((v >> 1) & 0x5555555555555555UL);
            v = (v & 0x3333333333333333UL) + ((v >> 2) & 0x3333333333333333UL);
            return (int)((((v + (v >> 4)) & 0x0F0F0F0F0F0F0F0FUL) * 0x0101010101010101UL) >> 56);
        }
    }

    // ¿El agua en (wx,wy) llega a (tx,ty)? Misma regla que GameManager.Alcanza.
    static bool Alcanza(string[] filas, int wx, int wy, int tx, int ty)
    {
        int dx = tx - wx, dy = ty - wy;
        int d = Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy));
        if (d > R) return false;
        if (d <= 1) return true;
        for (int a = Min(dx); a <= Max(dx); a++)
            for (int b = Min(dy); b <= Max(dy); b++)
            {
                int mx = wx + a, my = wy + b;
                if (my >= 0 && my < filas.Length && mx >= 0 && mx < filas[my].Length && filas[my][mx] == 'M') return false;
            }
        return true;
    }
    static int Min(int d) { return d == 2 ? 1 : (d == -2 ? -1 : (d == -1 ? -1 : 0)); }
    static int Max(int d) { return d == 2 ? 1 : (d == -2 ? -1 : (d == 1 ? 1 : 0)); }

    public static int CubosMinimos(string[] filas)
    {
        var tierra = new List<Vector2Int>();
        for (int y = 0; y < filas.Length; y++)
            for (int x = 0; x < filas[y].Length; x++)
                if (filas[y][x] == '.') tierra.Add(new Vector2Int(x, y));
        int n = tierra.Count;
        if (n == 0) return 0;
        if (n > 128) n = 128;

        var cubre = new Bits[n];
        int maxCubre = 1;
        for (int i = 0; i < n; i++)
        {
            for (int j = 0; j < n; j++)
                if (Alcanza(filas, tierra[i].x, tierra[i].y, tierra[j].x, tierra[j].y)) cubre[i].Poner(j);
            maxCubre = Mathf.Max(maxCubre, cubre[i].Cuenta());
        }
        var quienCubre = new List<int>[n];
        for (int t = 0; t < n; t++)
        {
            quienCubre[t] = new List<int>();
            for (int c = 0; c < n; c++) if (cubre[c].Tiene(t)) quienCubre[t].Add(c);
        }

        Bits todo = new Bits();
        for (int i = 0; i < n; i++) todo.Poner(i);

        // solución voraz como cota inicial
        int mejor = 0;
        Bits resto = todo;
        while (!resto.Vacio)
        {
            int elegido = 0, maxGan = -1;
            for (int c = 0; c < n; c++)
            {
                int g = cubre[c].Comunes(resto);
                if (g > maxGan) { maxGan = g; elegido = c; }
            }
            resto = resto.Menos(cubre[elegido]);
            mejor++;
        }

        int nodos = 0;
        Buscar(todo, 0, ref mejor, ref nodos, n, cubre, quienCubre, maxCubre);
        return mejor;
    }

    static void Buscar(Bits sinMojar, int usados, ref int mejor, ref int nodos, int n, Bits[] cubre, List<int>[] quienCubre, int maxCubre)
    {
        if (nodos++ > LimiteNodos) return;
        if (sinMojar.Vacio) { if (usados < mejor) mejor = usados; return; }
        int cota = (sinMojar.Cuenta() + maxCubre - 1) / maxCubre;
        if (usados + cota >= mejor) return;

        // la casilla seca con menos opciones
        int elegida = -1, menos = int.MaxValue;
        for (int t = 0; t < n; t++)
        {
            if (!sinMojar.Tiene(t)) continue;
            int k = quienCubre[t].Count;
            if (k < menos) { menos = k; elegida = t; if (k <= 1) break; }
        }

        // probar primero los cubos que más mojan
        var opciones = quienCubre[elegida];
        var orden = new List<int>(opciones);
        orden.Sort((p, q) => cubre[q].Comunes(sinMojar).CompareTo(cubre[p].Comunes(sinMojar)));
        foreach (int c in orden)
        {
            Buscar(sinMojar.Menos(cubre[c]), usados + 1, ref mejor, ref nodos, n, cubre, quienCubre, maxCubre);
            if (nodos > LimiteNodos) return;
        }
    }
}
