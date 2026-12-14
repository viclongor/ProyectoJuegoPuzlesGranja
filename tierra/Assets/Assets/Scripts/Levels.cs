// Definición de mundos y niveles.
//   '.' = tierra fértil (hay que mojarla)
//   '#' = roca (no se moja)
//   'M' = piedra muro (no se moja y corta el agua: la tierra que queda detrás de ella
//         en línea recta desde el cubo no se moja)
// Las filas van de arriba hacia abajo.
// 'cubos' es el MÍNIMO de cubos con el que el nivel tiene solución (radio de riego = 2).
// Todos están comprobados con un solver; el comentario indica cuántas soluciones óptimas hay.

public class MundoData
{
    public string nombre;
    public string descripcion;
    public bool otono;
}

public class LevelData
{
    public string nombre;
    public int cubos;
    public string[] filas;
    public int mundo;
}

public static class Levels
{
    public static readonly MundoData[] Mundos =
    {
        new MundoData { nombre = "Primavera", descripcion = "Moja la tierra y haz crecer el trigo", otono = false },
        new MundoData { nombre = "Otoño", descripcion = "Nuevas piedras muro: cortan el paso del agua", otono = true },
    };

    public static int PrimerNivel(int mundo)
    {
        for (int i = 0; i < Todos.Length; i++) if (Todos[i].mundo == mundo) return i;
        return 0;
    }

    public static int NivelesEnMundo(int mundo)
    {
        int n = 0;
        foreach (var l in Todos) if (l.mundo == mundo) n++;
        return n;
    }

    // Número del nivel dentro de su mundo (empieza en 1).
    public static int NumeroEnMundo(int i) { return i - PrimerNivel(Todos[i].mundo) + 1; }

    public static bool EsUltimoDeMundo(int i) { return i >= Todos.Length - 1 || Todos[i + 1].mundo != Todos[i].mundo; }

    public static readonly LevelData[] Todos =
    {
        // ===================== MUNDO 1 =====================
        // 7x6 · 2 solución(es) óptima(s)
        new LevelData { nombre = "Primer riego", cubos = 2, mundo = 0, filas = new[] {
            "##.#..#",
            ".##.###",
            ".##...#",
            ".#....#",
            "......#",
            "....###",
        }},
        // 7x6 · 3 solución(es) óptima(s)
        new LevelData { nombre = "Muro de piedra", cubos = 3, mundo = 0, filas = new[] {
            "#..###.",
            "#.....#",
            "#.#....",
            "..#..#.",
            "...#...",
            "#..#..#",
        }},
        // 7x6 · 4 solución(es) óptima(s)
        new LevelData { nombre = "Pasillos", cubos = 3, mundo = 0, filas = new[] {
            "#..#.#.",
            "#...#..",
            ".####..",
            "....#..",
            ".##.#..",
            "#.....#",
        }},
        // 9x7 · 8 solución(es) óptima(s)
        new LevelData { nombre = "Terrazas", cubos = 4, mundo = 0, filas = new[] {
            "#..##.#..",
            "########.",
            "..######.",
            ".#.....#.",
            "..#..#...",
            ".######..",
            "#..##....",
        }},
        // 10x8 · 2 solución(es) óptima(s)
        new LevelData { nombre = "El desfiladero", cubos = 4, mundo = 0, filas = new[] {
            "..#....#..",
            "##.#......",
            "..#.######",
            "...#.#..##",
            "..##..####",
            "...#...#..",
            "...#.....#",
            "#.#..#....",
        }},
        // 10x8 · 3 solución(es) óptima(s)
        new LevelData { nombre = "Campo partido", cubos = 4, mundo = 0, filas = new[] {
            "#...#..##.",
            "##.##....#",
            ".#.#####..",
            ".#.....#..",
            "..........",
            "..#.##.##.",
            ".#...#...#",
            "...#.#....",
        }},
        // 10x8 · 1 solución(es) óptima(s)
        new LevelData { nombre = "Una sola forma", cubos = 4, mundo = 0, filas = new[] {
            "..#.#....#",
            "..##..##..",
            ".#.....#..",
            ".#..#..#..",
            "########..",
            ".....#....",
            "####...#..",
            "#.###.....",
        }},
        // 11x8 · 8 solución(es) óptima(s)
        new LevelData { nombre = "Pedregal", cubos = 5, mundo = 0, filas = new[] {
            "#...##.####",
            "#.#..#..#.#",
            "#..#...##..",
            "...#.......",
            "..#.##..#..",
            ".......#...",
            "..#..##....",
            "..###.#.#.#",
        }},
        // 12x9 · 30 solución(es) óptima(s)
        new LevelData { nombre = "La trampa del centro", cubos = 5, mundo = 0, filas = new[] {
            ".###.##....#",
            ".#..###...#.",
            "....##..#...",
            "...##.#.....",
            "##.#.#..##..",
            ".###........",
            "...........#",
            ".....##.#.#.",
            "#.#.###...##",
        }},
        // 13x10 · 3 solución(es) óptima(s)
        new LevelData { nombre = "Bancales", cubos = 6, mundo = 0, filas = new[] {
            "..#...#......",
            "####....#.##.",
            "##.#.#.#..#.#",
            "..#......#.#.",
            ".........#...",
            "..##....##.##",
            ".#..#.....#.#",
            "...#.##.#....",
            ".#...##..#...",
            ".##.##......#",
        }},
        // 13x10 · 2 solución(es) óptima(s)
        new LevelData { nombre = "Grietas", cubos = 6, mundo = 0, filas = new[] {
            "##.#..#..###.",
            "...###..#.#..",
            "#...#...#.##.",
            "##...#.#...##",
            "...#..#...#..",
            ".#.#....#..#.",
            "#...#..#..##.",
            "..#..#..##...",
            "#.......##...",
            "...##...##.#.",
        }},
        // 14x10 · 2 solución(es) óptima(s)
        new LevelData { nombre = "Las murallas", cubos = 7, mundo = 0, filas = new[] {
            "..#..#........",
            "##########..##",
            ".#.##......##.",
            "#.#.#.###.#...",
            "#......#......",
            ".##..#...##...",
            "#.#.....##..#.",
            "#.....##......",
            "..#########.##",
            ".#.....#......",
        }},
        // 14x10 · 1 solución(es) óptima(s)
        new LevelData { nombre = "Precisión", cubos = 6, mundo = 0, filas = new[] {
            "##..#..##....#",
            ".#.#......#.#.",
            "..##...#.#..##",
            "#.......#..#..",
            "...#....#...##",
            "...#...##.....",
            "........#..###",
            ".....##....#.#",
            ".....##.##..#.",
            "#.#..#...#....",
        }},
        // 14x10 · 1 solución(es) óptima(s)
        new LevelData { nombre = "La llanura", cubos = 6, mundo = 0, filas = new[] {
            "####..#....#..",
            ".....#.#..#...",
            "###.......#.#.",
            "..#.....#....#",
            "..............",
            "##..#.#..##..#",
            ".##...##......",
            ".....##.....##",
            ".##......#..#.",
            ".#....#....#..",
        }},
        // 16x12 · 31 solución(es) óptima(s)
        new LevelData { nombre = "Gran meseta", cubos = 9, mundo = 0, filas = new[] {
            "#.......#.#.#.#.",
            "#..#....##....##",
            "..####....#...##",
            ".....#..#.##..#.",
            ".#..##...#...##.",
            "#..#.###.....#..",
            ".....##......#..",
            "#.#..#....##..#.",
            "##..####...#....",
            ".#...###..#.....",
            ".#####..#.#.###.",
            ".....#..##.#....",
        }},
        // 15x11 · 2 solución(es) óptima(s)
        new LevelData { nombre = "Grandes campos", cubos = 9, mundo = 0, filas = new[] {
            "##.#..#.#...#..",
            "#.....#......#.",
            "..#...#.....##.",
            "#...##.......#.",
            ".#......#...#..",
            "..##...#..#.##.",
            "##.#..#.#......",
            ".##.#..##.#....",
            "..#....##...#..",
            "..#.##.##.###..",
            "##.#.....#.#.#.",
        }},
        // 14x12 · 48 solución(es) óptima(s)
        new LevelData { nombre = "Laberinto de piedra", cubos = 9, mundo = 0, filas = new[] {
            ".#..#.....#.##",
            ".#.#.#.##.#...",
            "#####........#",
            "..#..#..#...##",
            "..#.#####.....",
            "..###.###..#.#",
            "#.....#..#..#.",
            "......###.#..#",
            "##.#.#.#.#.#.#",
            ".##....#..##..",
            "..#.#..###.#.#",
            "###.......#...",
        }},
        // 15x12 · 42 solución(es) óptima(s)
        new LevelData { nombre = "El gran pedregal", cubos = 9, mundo = 0, filas = new[] {
            ".#.#...##.####.",
            "#..#..#.##.....",
            "..##....#.....#",
            ".#.#.#.........",
            "###..####.#.#.#",
            "....##.#.##.#..",
            "...##......##..",
            ".#...........##",
            "####.###...#.#.",
            "......##.#..#..",
            "......##.#.#..#",
            "...###....#....",
        }},
        // 15x12 · 18 solución(es) óptima(s)
        new LevelData { nombre = "Campos lejanos", cubos = 9, mundo = 0, filas = new[] {
            "..#..#.....##.#",
            "......###...#.#",
            "...#.#..#......",
            "##..#...#......",
            "........#....##",
            "##...##.#......",
            "....#.#.....###",
            "..#.##.#...####",
            ".#.#.#.....#..#",
            "..##.......##.#",
            "..##.#...###...",
            "##......#..#.#.",
        }},
        // 15x13 · 4 solución(es) óptima(s)
        new LevelData { nombre = "La cosecha final", cubos = 9, mundo = 0, filas = new[] {
            "#...#...##.....",
            ".###.##....#..#",
            "#.#.#..#....#..",
            "#..#..##.#..#..",
            ".#....###.#....",
            "......#..#..#.#",
            ".##.#..#.##...#",
            "...#.....#...##",
            "###.##.#####...",
            "..#..#.#..#.###",
            "......#........",
            "......###....##",
            "....#.#..###.#.",
        }},
        // ===================== MUNDO 2 =====================
        // 6x5 · 1 solución(es) óptima(s)
        new LevelData { nombre = "Hojas caídas", cubos = 3, mundo = 1, filas = new[] {
            "#..#..",
            "...##.",
            ".....#",
            "M.MMMM",
            "...##.",
        }},
        // 7x6 · 1 solución(es) óptima(s)
        new LevelData { nombre = "El primer muro", cubos = 3, mundo = 1, filas = new[] {
            "..##.#M",
            "#.M..#.",
            ".......",
            ".M.....",
            "..#.#..",
            "##..#..",
        }},
        // 8x6 · 6 solución(es) óptima(s)
        new LevelData { nombre = "Tapias", cubos = 4, mundo = 1, filas = new[] {
            "###..#..",
            "#.......",
            ".#...#..",
            ".#.#.#.M",
            "..#.##M.",
            "....M.M.",
        }},
        // 9x7 · 1 solución(es) óptima(s)
        new LevelData { nombre = "Senderos de otoño", cubos = 5, mundo = 1, filas = new[] {
            "...##..M.",
            ".......M#",
            "......#M.",
            ".M.#.#..#",
            ".M...##..",
            ".M....#..",
            "#..#....M",
        }},
        // 10x8 · 1 solución(es) óptima(s)
        new LevelData { nombre = "El cercado", cubos = 5, mundo = 1, filas = new[] {
            "...##.....",
            "...#..#MMM",
            "..#.......",
            ".#.....#.#",
            "....#...#.",
            "#.#......#",
            ".....MMMM.",
            "....#.....",
        }},
        // 10x8 · 1 solución(es) óptima(s)
        new LevelData { nombre = "Muros cruzados", cubos = 5, mundo = 1, filas = new[] {
            ".....#....",
            ".MM##..#..",
            "..#...M.##",
            "......M...",
            "#.......#.",
            "#.....M...",
            ".####.#...",
            ".#........",
        }},
        // 11x8 · 18 solución(es) óptima(s)
        new LevelData { nombre = "Bosque de piedra", cubos = 6, mundo = 1, filas = new[] {
            ".......##.#",
            "#.#........",
            "..#....#...",
            "...#.......",
            "......#....",
            ".#.........",
            "....MMMM.##",
            ".......#MMM",
        }},
        // 12x9 · 36 solución(es) óptima(s)
        new LevelData { nombre = "La vendimia", cubos = 7, mundo = 1, filas = new[] {
            ".....#.#....",
            "..#...M..#..",
            "#.....#.....",
            "#......#....",
            ".##.#.#.##M.",
            ".....##...M.",
            ".........#M.",
            ".#..#..MMMM.",
            "..#....#....",
        }},
        // 13x10 · 3 solución(es) óptima(s)
        new LevelData { nombre = "Niebla de octubre", cubos = 7, mundo = 1, filas = new[] {
            ".#...........",
            ".......MM..#.",
            "...#...##.#..",
            "...#.....##..",
            ".M.#..M#...#.",
            ".M#...#.#....",
            ".M.........#.",
            "...#........#",
            "..#......#...",
            "....MM..#.#.#",
        }},
        // 14x10 · 7 solución(es) óptima(s)
        new LevelData { nombre = "La gran calabaza", cubos = 7, mundo = 1, filas = new[] {
            "..............",
            "..#..##.M.##..",
            "..##....M...MM",
            "#..##........#",
            "##....M.#.....",
            "..........##MM",
            "#......#M....#",
            "##..#.........",
            "......#......#",
            ".#.#..#..#..M.",
        }},
    };
}
