using System;

public enum TipoCasilla { Tierra, Roca, Muro, Arida }

// Reglas compartidas entre el tablero, el tutorial y el generador de supervivencia.
public static class ReglasRiego
{
    public const int Radio = 2;

    public static TipoCasilla DesdeCaracter(char c)
    {
        switch (c)
        {
            case '#': return TipoCasilla.Roca;
            case 'M': return TipoCasilla.Muro;
            case 'A': return TipoCasilla.Arida;
            default: return TipoCasilla.Tierra;
        }
    }

    public static bool EsFertil(TipoCasilla tipo) { return tipo == TipoCasilla.Tierra || tipo == TipoCasilla.Arida; }
    public static int Requiere(TipoCasilla tipo) { return tipo == TipoCasilla.Arida ? 2 : (tipo == TipoCasilla.Tierra ? 1 : 0); }
    public static bool Humeda(TipoCasilla tipo, int fuentes) { return EsFertil(tipo) && fuentes >= Requiere(tipo); }

    // El agua llega hasta Radio casillas (diagonales incluidas), salvo si una piedra muro
    // está en la línea intermedia. El callback debe devolver false fuera del tablero.
    public static bool Alcanza(int wx, int wy, int tx, int ty, Func<int, int, bool> esMuro)
    {
        int dx = tx - wx, dy = ty - wy;
        int d = Math.Max(Math.Abs(dx), Math.Abs(dy));
        if (d > Radio) return false;
        if (d <= 1) return true;
        int ax0, ax1, ay0, ay1;
        Intermedias(dx, out ax0, out ax1);
        Intermedias(dy, out ay0, out ay1);
        for (int a = ax0; a <= ax1; a++)
            for (int b = ay0; b <= ay1; b++)
                if (esMuro(wx + a, wy + b)) return false;
        return true;
    }

    static void Intermedias(int d, out int min, out int max)
    {
        if (d == 2) { min = max = 1; }
        else if (d == -2) { min = max = -1; }
        else if (d == 1) { min = 0; max = 1; }
        else if (d == -1) { min = -1; max = 0; }
        else { min = max = 0; }
    }

    // Se visita cada coordenada una sola vez: un cubo en la propia casilla cuenta una vez,
    // y nunca se puede contar dos veces el mismo cubo. Los cubos solo se colocan en tierra fértil.
    public static int Fuentes(int x, int y, int ancho, int alto, Func<int, int, TipoCasilla> tipo, Func<int, int, bool> hayCubo)
    {
        if (x < 0 || y < 0 || x >= ancho || y >= alto || !EsFertil(tipo(x, y))) return 0;
        int n = 0;
        for (int dx = -Radio; dx <= Radio; dx++)
            for (int dy = -Radio; dy <= Radio; dy++)
            {
                int nx = x + dx, ny = y + dy;
                if (nx < 0 || ny < 0 || nx >= ancho || ny >= alto || !EsFertil(tipo(nx, ny)) || !hayCubo(nx, ny)) continue;
                if (Alcanza(nx, ny, x, y, (mx, my) => mx >= 0 && my >= 0 && mx < ancho && my < alto && tipo(mx, my) == TipoCasilla.Muro)) n++;
            }
        return n;
    }
}
