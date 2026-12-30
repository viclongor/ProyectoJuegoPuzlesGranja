using System.Collections.Generic;
using UnityEngine;

// Calcula cuántos cubos hacen falta como mínimo para mojar un puzle y comprueba soluciones, con las
// mismas reglas que el juego (tierra árida y muros). Lo usan las pruebas de la campaña.
public static class GeneradorPuzles
{
    const int LimiteNodos = 250000;   // el solver se corta aquí (determinista, no depende del móvil)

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
