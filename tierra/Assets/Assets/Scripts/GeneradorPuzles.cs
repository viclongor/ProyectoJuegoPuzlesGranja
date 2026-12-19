using System.Collections.Generic;
using UnityEngine;

// Genera puzles aleatorios para el modo Supervivencia y calcula cuántos cubos hacen falta
// como mínimo (con las mismas reglas que el juego: tierra árida y muros).
// Introduce primavera, verano, otoño, invierno y, en el último puzle online, las mecánicas de Extra.
// Solo lo usa el anfitrión; los demás reciben el puzle ya hecho.
public static class GeneradorPuzles
{
    public class Puzle
    {
        public string[] filas;
        public int cubos;
        public float tiempo;
        public int mundo;   // Levels.Primavera, Verano, Otono, Invierno o Extra
    }

    const int LimiteNodos = 250000;   // el solver se corta aquí (determinista, no depende del móvil)

    public static Puzle Generar(int ronda, int semilla)
    {
        var rnd = new System.Random(semilla);
        int w = Mathf.Min(5 + ronda / 2, 11);
        int h = Mathf.Min(4 + ronda / 3, 9);
        bool verano = ronda >= 4 && ronda % 4 == 0;
        bool otono = ronda >= 7 && ronda % 4 == 3;
        bool invierno = ronda >= 10 && ronda % 4 == 2;
        int mundo = invierno ? Levels.Invierno : (otono ? Levels.Otono : (verano ? Levels.Verano : Levels.Primavera));
        float densidadRocas = Mathf.Min(0.16f + ronda * 0.01f, 0.28f);
        float densidadMuros = otono ? 0.07f : 0f;
        float densidadArida = verano ? 0.25f : 0f;

        Puzle mejor = null;
        for (int intento = 0; intento < 40; intento++)
        {
            string[] filas = Mapa(w, h, densidadRocas, densidadMuros, densidadArida, rnd);
            int tierra = 0; bool arida = false;
            foreach (var f in filas) foreach (char c in f)
            {
                if (ReglasRiego.EsFertil(ReglasRiego.DesdeCaracter(c))) tierra++;
                if (c == 'A') arida = true;
            }
            if (tierra < w * h * 0.45f || (verano && !arida)) continue;
            int cubos = CubosMinimos(filas);
            if (cubos < 2) continue;
            mejor = new Puzle { filas = filas, cubos = cubos, mundo = mundo };
            float factor = Mathf.Max(0.6f, 1f - ronda * 0.03f);
            mejor.tiempo = Mathf.Round((12f + tierra * 0.45f + cubos * 2.5f) * factor + (verano || invierno ? 3f : 0f));
            break;
        }
        if (mejor == null)
        {
            // caso de emergencia (casi imposible): un campo sin obstáculos
            var filas = new string[h];
            for (int y = 0; y < h; y++) filas[y] = new string('.', w);
            if (verano || otono)
            {
                var centro = filas[h / 2].ToCharArray();
                centro[w / 2] = verano ? 'A' : 'M';
                filas[h / 2] = new string(centro);
            }
            mejor = new Puzle { filas = filas, cubos = CubosMinimos(filas), mundo = mundo, tiempo = verano || invierno ? 33f : 30f };
        }
        return mejor;
    }

    // Multijugador: diez puzles aleatorios en cuatro tramos. La dificultad la marca el número de
    // cubos (y el tamaño del tablero), no el mundo: en los tramos medio y difícil el mundo es al azar.
    //  - Rondas 1-3: fáciles, 30 s (primavera, 3-4 cubos).
    //  - Rondas 4-6: intermedios, 60 s (mundo al azar, 6-7 cubos).
    //  - Rondas 7-9: difíciles, 90 s (mundo al azar, 9-11 cubos).
    //  - Ronda 10: como los niveles Extra, con todas las mecánicas (tierra árida, rocas,
    //    piedras muro y cubos congelados), 11-13 cubos, 120 s.
    public const int RondasOnline = 10;

    public static int Tramo(int ronda)
    {
        ronda = Mathf.Clamp(ronda, 1, RondasOnline);
        return ronda >= RondasOnline ? 3 : (ronda - 1) / 3;
    }

    public static float TiempoOnline(int ronda)
    {
        switch (Tramo(ronda))
        {
            case 0: return 30f;
            case 1: return 60f;
            case 2: return 90f;
            default: return 120f;
        }
    }

    public static Puzle GenerarOnline(int ronda, int semilla)
    {
        var rnd = new System.Random(semilla);
        int tramo = Tramo(ronda);
        // Tamaños calibrados con el solver: cada cubo moja hasta 5×5 casillas, así que el tablero
        // crece con los cubos buscados. La tierra árida necesita dos cubos y las piedras muro
        // cortan el agua, así que esos mundos llegan a la misma dificultad con tableros menores.
        int mundo, w, h, minCubos, maxCubos;
        float rocas = 0.2f, muros = 0f, aridas = 0f;
        if (tramo == 0)
        {
            mundo = Levels.Primavera; w = 8 + rnd.Next(2); h = 6; rocas = 0.18f; minCubos = 3; maxCubos = 4;
        }
        else if (tramo == 3)
        {
            mundo = Levels.Extra; w = 13; h = 9; minCubos = 11; maxCubos = 13;
            muros = 0.07f; aridas = 0.2f;
        }
        else
        {
            bool medio = tramo == 1;
            mundo = rnd.Next(Levels.Extra + 1);   // primavera, verano, otoño, invierno o extra
            minCubos = medio ? 6 : 9; maxCubos = medio ? 7 : 11;
            if (mundo == Levels.Verano) { w = medio ? 10 : 12; h = medio ? 6 : 8; aridas = 0.25f; }
            else if (mundo == Levels.Otono) { w = medio ? 12 : 16; h = medio ? 8 : 11; muros = 0.1f; }
            else if (mundo == Levels.Extra) { w = medio ? 10 : 11; h = medio ? 6 : 9; muros = 0.07f; aridas = 0.2f; }
            else { w = medio ? 13 : 17; h = medio ? 8 : 11; }   // primavera e invierno: solo rocas
        }

        Puzle mejor = null;
        int distanciaMejor = int.MaxValue;
        for (int intento = 0; intento < 20; intento++)
        {
            string[] filas = Mapa(w, h, rocas, muros, aridas, rnd);
            int tierra = 0, muro = 0;
            bool arida = false;
            foreach (var f in filas) foreach (char c in f)
            {
                if (ReglasRiego.EsFertil(ReglasRiego.DesdeCaracter(c))) tierra++;
                if (c == 'A') arida = true;
                if (c == 'M') muro++;
            }
            if (tierra < w * h * 0.45f || (aridas > 0f && !arida) || (muros > 0f && muro == 0)) continue;
            int cubos = CubosMinimos(filas);
            if (cubos < 2) continue;
            int distancia = cubos < minCubos ? minCubos - cubos : (cubos > maxCubos ? cubos - maxCubos : 0);
            if (distancia < distanciaMejor)
            {
                distanciaMejor = distancia;
                mejor = new Puzle { filas = filas, cubos = cubos, mundo = mundo, tiempo = TiempoOnline(ronda) };
                if (distancia == 0) break;
            }
        }
        if (mejor == null)
        {
            // caso de emergencia (casi imposible): un campo sin obstáculos
            var filas = new string[h];
            for (int y = 0; y < h; y++) filas[y] = new string('.', w);
            mejor = new Puzle { filas = filas, cubos = CubosMinimos(filas), mundo = Levels.Primavera, tiempo = TiempoOnline(ronda) };   // sin árida ni muros
        }
        return mejor;
    }

    static string[] Mapa(int w, int h, float pRoca, float pMuro, float pArida, System.Random rnd)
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
                if (xx < w && yy < h && g[yy, xx] != 'M') { g[yy, xx] = 'M'; puestos++; }
            }
        }
        if (pArida > 0f)
        {
            bool hayArida = false;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    if (g[y, x] == '.' && rnd.NextDouble() < pArida) { g[y, x] = 'A'; hayArida = true; }
            if (!hayArida)
                for (int y = 0; y < h && !hayArida; y++)
                    for (int x = 0; x < w; x++)
                        if (g[y, x] == '.') { g[y, x] = 'A'; hayArida = true; break; }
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
        public ulong a, b, c, d;   // hasta 256 casillas
        public bool Vacio { get { return a == 0UL && b == 0UL && c == 0UL && d == 0UL; } }
        public bool Tiene(int i)
        {
            if (i < 64) return ((a >> i) & 1UL) != 0;
            if (i < 128) return ((b >> (i - 64)) & 1UL) != 0;
            if (i < 192) return ((c >> (i - 128)) & 1UL) != 0;
            return ((d >> (i - 192)) & 1UL) != 0;
        }
        public void Poner(int i)
        {
            if (i < 64) a |= 1UL << i;
            else if (i < 128) b |= 1UL << (i - 64);
            else if (i < 192) c |= 1UL << (i - 128);
            else d |= 1UL << (i - 192);
        }
        public Bits Menos(Bits o) { return new Bits { a = a & ~o.a, b = b & ~o.b, c = c & ~o.c, d = d & ~o.d }; }
        public Bits Interseccion(Bits o) { return new Bits { a = a & o.a, b = b & o.b, c = c & o.c, d = d & o.d }; }
        public Bits Union(Bits o) { return new Bits { a = a | o.a, b = b | o.b, c = c | o.c, d = d | o.d }; }
        public int Cuenta() { return Pop(a) + Pop(b) + Pop(c) + Pop(d); }
        public int Comunes(Bits o) { return Pop(a & o.a) + Pop(b & o.b) + Pop(c & o.c) + Pop(d & o.d); }
        static int Pop(ulong v)
        {
            v = v - ((v >> 1) & 0x5555555555555555UL);
            v = (v & 0x3333333333333333UL) + ((v >> 2) & 0x3333333333333333UL);
            return (int)((((v + (v >> 4)) & 0x0F0F0F0F0F0F0F0FUL) * 0x0101010101010101UL) >> 56);
        }
    }

    static int Ancho(string[] filas)
    {
        int ancho = 0;
        foreach (var fila in filas) ancho = Mathf.Max(ancho, fila.Length);
        return ancho;
    }

    static TipoCasilla TipoEn(string[] filas, int x, int y)
    {
        if (y < 0 || y >= filas.Length || x < 0 || x >= filas[y].Length) return TipoCasilla.Roca;
        return ReglasRiego.DesdeCaracter(filas[y][x]);
    }

    // ¿El agua en (wx,wy) llega a (tx,ty)? Misma regla que GameManager.Alcanza.
    static bool Alcanza(string[] filas, int wx, int wy, int tx, int ty)
    {
        return ReglasRiego.Alcanza(wx, wy, tx, ty, (mx, my) => TipoEn(filas, mx, my) == TipoCasilla.Muro);
    }

    public static bool EsSolucion(string[] filas, IEnumerable<Vector2Int> cubos)
    {
        var puestos = new HashSet<Vector2Int>();
        foreach (var c in cubos)
        {
            if (!ReglasRiego.EsFertil(TipoEn(filas, c.x, c.y)) || !puestos.Add(c)) return false;
        }
        int ancho = Ancho(filas);
        for (int y = 0; y < filas.Length; y++)
            for (int x = 0; x < filas[y].Length; x++)
            {
                var tipo = TipoEn(filas, x, y);
                if (ReglasRiego.EsFertil(tipo) && !ReglasRiego.Humeda(tipo, ReglasRiego.Fuentes(x, y, ancho, filas.Length,
                    (tx, ty) => TipoEn(filas, tx, ty), (tx, ty) => puestos.Contains(new Vector2Int(tx, ty))))) return false;
            }
        return true;
    }

    public static int CubosMinimos(string[] filas)
    {
        var tierra = new List<Vector2Int>();
        var aridas = new Bits();
        for (int y = 0; y < filas.Length; y++)
            for (int x = 0; x < filas[y].Length; x++)
            {
                var tipo = TipoEn(filas, x, y);
                if (!ReglasRiego.EsFertil(tipo) || tierra.Count >= 256) continue;
                if (tipo == TipoCasilla.Arida) aridas.Poner(tierra.Count);
                tierra.Add(new Vector2Int(x, y));
            }
        int n = tierra.Count;
        if (n == 0) return 0;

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

        if (!aridas.Vacio) return CubosMinimosAridos(n, cubre, quienCubre, aridas, todo);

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

    static Bits SiguienteResto(Bits resto, Bits unaVez, Bits aridas, Bits cobertura, out Bits siguienteUnaVez)
    {
        Bits segunda = cobertura.Interseccion(unaVez);
        Bits primera = cobertura.Interseccion(aridas).Interseccion(resto).Menos(unaVez);
        siguienteUnaVez = unaVez.Menos(segunda).Union(primera);
        return resto.Menos(cobertura.Menos(aridas)).Menos(segunda);
    }

    static int Prioridad(int c, int variante, int n) { return variante == 0 ? c : (c + variante * 13) % n; }

    static int CubosMinimosAridos(int n, Bits[] cubre, List<int>[] quienCubre, Bits aridas, Bits todo)
    {
        var candidatos = new Bits[n];
        for (int t = 0; t < n; t++)
        {
            foreach (int c in quienCubre[t]) candidatos[t].Poner(c);
            if (quienCubre[t].Count < (aridas.Tiene(t) ? 2 : 1)) return -1;
        }
        var disponible = new Bits();
        for (int c = 0; c < n; c++) disponible.Poner(c);

        // Varias cotas voraces con distintos desempates; se quitan los cubos redundantes.
        int mejor = int.MaxValue;
        for (int variante = 0; variante < 8; variante++)
        {
            Bits resto = todo, unaVez = new Bits(), usados = new Bits();
            int cuenta = 0;
            while (!resto.Vacio)
            {
                int elegido = -1, max = -1;
                for (int c = 0; c < n; c++)
                {
                    if (usados.Tiene(c)) continue;
                    int g = cubre[c].Comunes(resto) * 3 + cubre[c].Comunes(resto.Interseccion(aridas).Menos(unaVez)) * (variante % 3);
                    int indice = Prioridad(c, variante, n);
                    if (g > max || (g == max && elegido >= 0 && indice < Prioridad(elegido, variante, n)))
                    { max = g; elegido = c; }
                }
                if (elegido < 0 || max <= 0) return -1;
                usados.Poner(elegido); cuenta++;
                Bits siguiente;
                resto = SiguienteResto(resto, unaVez, aridas, cubre[elegido], out siguiente);
                unaVez = siguiente;
            }
            for (int c = n - 1; c >= 0; c--)
            {
                if (!usados.Tiene(c)) continue;
                bool necesario = false;
                for (int t = 0; t < n; t++)
                    if (cubre[c].Tiene(t) && candidatos[t].Comunes(usados) <= (aridas.Tiene(t) ? 2 : 1)) { necesario = true; break; }
                if (!necesario)
                {
                    usados = usados.Menos(ConBit(c)); cuenta--;
                }
            }
            mejor = Mathf.Min(mejor, cuenta);
        }

        int nodos = 0;
        BuscarAridos(todo, new Bits(), disponible, 0, ref mejor, ref nodos, n, cubre, candidatos, aridas);
        return mejor;
    }

    static Bits ConBit(int i) { var b = new Bits(); b.Poner(i); return b; }

    static void BuscarAridos(Bits resto, Bits unaVez, Bits disponible, int usados, ref int mejor, ref int nodos,
        int n, Bits[] cubre, Bits[] candidatos, Bits aridas)
    {
        if (nodos++ > LimiteNodos) return;
        if (resto.Vacio) { if (usados < mejor) mejor = usados; return; }
        if (usados >= mejor) return;

        int deficit = resto.Cuenta() + resto.Interseccion(aridas).Menos(unaVez).Cuenta();
        int max = 0;
        for (int c = 0; c < n; c++) if (disponible.Tiene(c)) max = Mathf.Max(max, cubre[c].Comunes(resto));
        if (max == 0 || usados + (deficit + max - 1) / max >= mejor) return;

        int elegida = -1, menos = int.MaxValue, necesidad = 1;
        for (int t = 0; t < n; t++)
        {
            if (!resto.Tiene(t)) continue;
            int falta = aridas.Tiene(t) && !unaVez.Tiene(t) ? 2 : 1;
            int k = candidatos[t].Comunes(disponible);
            if (k < falta) return;
            if (k - falta < menos || (k - falta == menos && falta > necesidad))
            { menos = k - falta; elegida = t; necesidad = falta; }
        }
        if (usados + necesidad >= mejor) return;

        // Empaquetado de casillas con conjuntos de candidatos disjuntos: cota inferior válida.
        Bits ocupados = new Bits();
        int empaquetados = 0;
        for (int vuelta = 0; vuelta < 2; vuelta++)
            for (int t = 0; t < n; t++)
            {
                if (!resto.Tiene(t)) continue;
                int falta = aridas.Tiene(t) && !unaVez.Tiene(t) ? 2 : 1;
                if (vuelta == 0 && falta != 2) continue;
                if (vuelta == 1 && falta != 1) continue;
                Bits opciones = candidatos[t].Interseccion(disponible);
                if (!opciones.Interseccion(ocupados).Vacio) continue;
                ocupados = ocupados.Union(opciones); empaquetados += falta;
            }
        if (usados + empaquetados >= mejor) return;

        var orden = new List<int>();
        for (int c = 0; c < n; c++) if (candidatos[elegida].Tiene(c) && disponible.Tiene(c)) orden.Add(c);
        orden.Sort((p, q) =>
        {
            int gp = cubre[p].Comunes(resto) * 3 + cubre[p].Comunes(resto.Interseccion(aridas).Menos(unaVez));
            int gq = cubre[q].Comunes(resto) * 3 + cubre[q].Comunes(resto.Interseccion(aridas).Menos(unaVez));
            int cmp = gq.CompareTo(gp);
            return cmp != 0 ? cmp : p.CompareTo(q);
        });
        Bits restantes = disponible;
        foreach (int c in orden)
        {
            restantes = restantes.Menos(ConBit(c));
            Bits nuevaUnaVez;
            Bits nuevoResto = SiguienteResto(resto, unaVez, aridas, cubre[c], out nuevaUnaVez);
            BuscarAridos(nuevoResto, nuevaUnaVez, restantes, usados + 1, ref mejor, ref nodos, n, cubre, candidatos, aridas);
            if (nodos > LimiteNodos) return;
        }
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
