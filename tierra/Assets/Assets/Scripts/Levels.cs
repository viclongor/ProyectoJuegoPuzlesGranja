// Definición de mundos y niveles.
//   '.' = tierra fértil (hay que mojarla)
//   'A' = tierra árida (necesita dos cubos distintos que la alcancen)
//   '#' = roca (no se moja)
//   'M' = piedra muro (no se moja y corta el agua: la tierra que queda detrás de ella
//         en línea recta desde el cubo no se moja)
// Las filas van de arriba hacia abajo.
// 'cubos' es el MÍNIMO de cubos con el que el nivel tiene solución (radio de riego = 2).
// Todos están comprobados con un solver; algunos comentarios indican cuántas soluciones óptimas hay.

public class MundoData
{
    public string nombre;
    public string descripcion;
    public bool otono;
    public bool verano;
    public bool invierno;
    public bool extra;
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
    public const int Primavera = 0, Verano = 1, Otono = 2, Invierno = 3, Extra = 4;

    public static readonly MundoData[] Mundos =
    {
        new MundoData { nombre = "Primavera", descripcion = "Moja la tierra y haz crecer el trigo" },
        new MundoData { nombre = "Verano", descripcion = "Tierra árida: necesita agua de dos cubos distintos", verano = true },
        new MundoData { nombre = "Otoño", descripcion = "Piedras muro: cortan el paso del agua", otono = true },
        new MundoData { nombre = "Invierno", descripcion = "El agua se congela: los cubos no se pueden recoger", invierno = true },
        new MundoData { nombre = "Extra", descripcion = "Tierra árida, muros y cubos congelados: todo a la vez", invierno = true, extra = true },
    };

    // Guardados anteriores al reordenado: Otoño en 20–29 y Verano en 30–39.
    public static int IndiceDesdeOrdenAnterior(int indice)
    {
        if (indice >= 20 && indice < 30) return indice + 20;
        if (indice >= 30 && indice < 40) return indice - 10;
        return indice;
    }

    // Guardados con 50 niveles: Otoño en 30–39 e Invierno en 40–49.
    public static int IndiceDesdeCampanaAnterior(int indice)
    {
        if (indice >= 30 && indice < 40) return indice + 10;
        if (indice >= 40 && indice < 50) return indice + 20;
        return indice;
    }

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
        new LevelData { nombre = "Primer riego", cubos = 2, mundo = Primavera, filas = new[] {
            "##.#..#",
            ".##.###",
            ".##...#",
            ".#....#",
            "......#",
            "....###",
        }},
        // 7x6 · 3 solución(es) óptima(s)
        new LevelData { nombre = "Muro de piedra", cubos = 3, mundo = Primavera, filas = new[] {
            "#..###.",
            "#.....#",
            "#.#....",
            "..#..#.",
            "...#...",
            "#..#..#",
        }},
        // 7x6 · 4 solución(es) óptima(s)
        new LevelData { nombre = "Pasillos", cubos = 3, mundo = Primavera, filas = new[] {
            "#..#.#.",
            "#...#..",
            ".####..",
            "....#..",
            ".##.#..",
            "#.....#",
        }},
        // 9x7 · 8 solución(es) óptima(s)
        new LevelData { nombre = "Terrazas", cubos = 4, mundo = Primavera, filas = new[] {
            "#..##.#..",
            "########.",
            "..######.",
            ".#.....#.",
            "..#..#...",
            ".######..",
            "#..##....",
        }},
        // 10x8 · 2 solución(es) óptima(s)
        new LevelData { nombre = "El desfiladero", cubos = 4, mundo = Primavera, filas = new[] {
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
        new LevelData { nombre = "Campo partido", cubos = 4, mundo = Primavera, filas = new[] {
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
        new LevelData { nombre = "Una sola forma", cubos = 4, mundo = Primavera, filas = new[] {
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
        new LevelData { nombre = "Pedregal", cubos = 5, mundo = Primavera, filas = new[] {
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
        new LevelData { nombre = "La trampa del centro", cubos = 5, mundo = Primavera, filas = new[] {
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
        new LevelData { nombre = "Bancales", cubos = 6, mundo = Primavera, filas = new[] {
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
        new LevelData { nombre = "Grietas", cubos = 6, mundo = Primavera, filas = new[] {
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
        new LevelData { nombre = "Las murallas", cubos = 7, mundo = Primavera, filas = new[] {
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
        new LevelData { nombre = "Precisión", cubos = 6, mundo = Primavera, filas = new[] {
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
        new LevelData { nombre = "La llanura", cubos = 6, mundo = Primavera, filas = new[] {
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
        new LevelData { nombre = "Gran meseta", cubos = 9, mundo = Primavera, filas = new[] {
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
        new LevelData { nombre = "Grandes campos", cubos = 9, mundo = Primavera, filas = new[] {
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
        new LevelData { nombre = "Laberinto de piedra", cubos = 9, mundo = Primavera, filas = new[] {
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
        new LevelData { nombre = "El gran pedregal", cubos = 9, mundo = Primavera, filas = new[] {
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
        new LevelData { nombre = "Campos lejanos", cubos = 9, mundo = Primavera, filas = new[] {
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
        new LevelData { nombre = "La cosecha final", cubos = 9, mundo = Primavera, filas = new[] {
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
        // ===================== MUNDO 2 · VERANO =====================
        // 5x3 · un cubo basta para la tierra normal, pero no para la árida
        new LevelData { nombre = "Un cubo no basta", cubos = 2, mundo = Verano, filas = new[] {
            "#...#",
            "..A..",
            "#...#",
        }},
        // 7x5 · cuatro tierras áridas en el cruce de los dos alcances
        new LevelData { nombre = "Doble riego", cubos = 2, mundo = Verano, filas = new[] {
            "##...##",
            "..A.A..",
            "...#...",
            "..A.A..",
            "##...##",
        }},
        // 9x5 · cruces de charcos
        new LevelData { nombre = "Cruce de charcos", cubos = 3, mundo = Verano, filas = new[] {
            "#...#...#",
            "..A...A..",
            "...#.#...",
            "..A...A..",
            "#...#...#",
        }},
        // 13x5 · repartir el agua a lo largo del campo
        new LevelData { nombre = "Bajo el sol", cubos = 4, mundo = Verano, filas = new[] {
            "#...#...#...#",
            "..A...A...A..",
            "...#.#...#...",
            "..A...A...A..",
            "#...#...#...#",
        }},
        // 7x5 · tierras áridas en los extremos
        new LevelData { nombre = "Suelo agrietado", cubos = 4, mundo = Verano, filas = new[] {
            "#..A..#",
            "..#.#..",
            "A.#.#.A",
            "..#.#..",
            "#..A..#",
        }},
        // 9x5 · rocas sin bloqueo y una tierra árida aislada en la esquina
        new LevelData { nombre = "La acequia", cubos = 4, mundo = Verano, filas = new[] {
            "A...#...#",
            "..A...A..",
            "...#.#...",
            "..A...A..",
            "#...#...#",
        }},
        // 9x7 · cinco tierras áridas repartidas
        new LevelData { nombre = "Oasis", cubos = 5, mundo = Verano, filas = new[] {
            "#...#...#",
            "..A...A..",
            "...#.#...",
            "##..A..##",
            "...#.#...",
            "..A...A..",
            "#...#...#",
        }},
        // 9x7 · rocas sin bloqueo y una tierra árida aislada en la esquina
        new LevelData { nombre = "Sombras del mediodía", cubos = 6, mundo = Verano, filas = new[] {
            "A...#...#",
            "..A...A..",
            "...#.#...",
            "##..A..##",
            "...#.#...",
            "..A...A..",
            "#...#...#",
        }},
        // 13x5 · tierras áridas en dos extremos del campo
        new LevelData { nombre = "Campos sedientos", cubos = 6, mundo = Verano, filas = new[] {
            "#..A..#..A..#",
            "..###...###..",
            "A.#.#.A.#.#.A",
            "..###...###..",
            "#..A..#..A..#",
        }},
        // 13x7 · último desafío de verano con rocas y tierra árida
        new LevelData { nombre = "Girasoles al sol", cubos = 8, mundo = Verano, filas = new[] {
            "#...#...#...#",
            "..A...A...A..",
            "...#.#...#...",
            "##..A..#..A##",
            "...#.#...#...",
            "..A...A...A..",
            "#...#...#...#",
        }},
        // 13x7 · mínimo comprobado con solver
        new LevelData { nombre = "Calor de julio", cubos = 8, mundo = Verano, filas = new[] {
            "..#..#...A..A",
            "....#...A#A..",
            "..A...##...#.",
            "....AA....AAA",
            "#.........AA.",
            ".#....#.....A",
            "#.#..#.#..#.A",
        }},
        // 13x8 · mínimo comprobado con solver
        new LevelData { nombre = "Humedad en el huerto", cubos = 8, mundo = Verano, filas = new[] {
            ".#.....#.....",
            "A....##A...#.",
            ".AA.#.##A.#..",
            ".A...A##A#...",
            "#...A.A...AAA",
            "...##..A.....",
            ".#..A.......#",
            "#.#.A#...#.#.",
        }},
        // 14x8 · mínimo comprobado con solver
        new LevelData { nombre = "Tierra abrasadora", cubos = 9, mundo = Verano, filas = new[] {
            ".......AA...##",
            ".#..AA...#A#..",
            ".....##A.A...#",
            "A.#...#A#..#..",
            ".A..A...#...#.",
            "..#..A.....A.#",
            "..A...........",
            "#..A#AA.......",
        }},
        // 14x9 · mínimo comprobado con solver
        new LevelData { nombre = "El gran secano", cubos = 9, mundo = Verano, filas = new[] {
            "........#.....",
            "..............",
            "........A.A...",
            "..A.AA..#..A..",
            ".A##AA#.#.###.",
            "#.#.....A#.##.",
            "...A.#..A...##",
            "...A#AA.#AA.A#",
            ".####...A.....",
        }},
        // 15x9 · mínimo comprobado con solver
        new LevelData { nombre = "Sol de mediodía", cubos = 10, mundo = Verano, filas = new[] {
            "#.......A....##",
            ".##..A#.A##....",
            ".#..AAA.....#..",
            ".A.#...A..#....",
            "#...#.....#..#.",
            ".#.....AA##..A.",
            "..#A....###....",
            "#.A.A.....A..#A",
            "#...#.A.A.A..#.",
        }},
        // 15x10 · mínimo comprobado con solver
        new LevelData { nombre = "La última gota", cubos = 10, mundo = Verano, filas = new[] {
            ".A..A#...A.#..#",
            "...A#..AA..#.#.",
            "#.A.A#...#.#...",
            "A.........A....",
            "..#......#.#A..",
            "#.....AA....A.#",
            "..#A.##.#....#.",
            ".#.AA....#..A.#",
            "..#..#A..A.#A.#",
            "....A.#...A....",
        }},
        // 15x10 · mínimo comprobado con solver
        new LevelData { nombre = "Olas de calor", cubos = 11, mundo = Verano, filas = new[] {
            "..#..A...A....#",
            "#.#........#...",
            "#...A..A.AA#A.#",
            "A.A...#..A#....",
            ".A.AAA.........",
            "A..#A#...#....A",
            ".........A.....",
            "#..........#.#.",
            ".AA.A.A.##..#..",
            "...A......##.#.",
        }},
        // 16x10 · mínimo comprobado con solver
        new LevelData { nombre = "Cosecha dorada", cubos = 11, mundo = Verano, filas = new[] {
            ".A.....A.......#",
            "#.......AA......",
            ".A.....#........",
            "##..#..A#..A....",
            "..#AA..A..A.....",
            ".A..A...A.AA##..",
            "..#...A..A......",
            "..A#.AA..#...A.#",
            ".......#...##A..",
            "#..#A#..A#...A#.",
        }},
        // 16x11 · mínimo comprobado con solver
        new LevelData { nombre = "El pozo lejano", cubos = 12, mundo = Verano, filas = new[] {
            "..#..##......A.#",
            ".A..A.#...A....#",
            ".#...A.......A..",
            ".A.#.A........A.",
            "..#.......A.A#..",
            "#.#.....#...#..#",
            ".#..A.#....#.#A#",
            ".#AAA.A#....A...",
            "...A.#AA.AA.....",
            ".A..#.#.A..#....",
            "..#..A.#..#.#...",
        }},
        // 16x11 · mínimo comprobado con solver
        new LevelData { nombre = "Siesta bajo el sol", cubos = 12, mundo = Verano, filas = new[] {
            "..............##",
            "AA..#..AA#..#.A.",
            "A...A.A......A##",
            ".....#.A#.AAA.A.",
            "#.#...A.A.....#.",
            "#.#.#...........",
            ".A..#..##.A.A...",
            "..##.A###...#.#.",
            ".A....#...#A...#",
            "..A.A.........A.",
            "..A#AA........##",
        }},
        // ===================== MUNDO 3 · OTOÑO =====================
        // 6x5 · 1 solución(es) óptima(s)
        new LevelData { nombre = "Hojas caídas", cubos = 3, mundo = Otono, filas = new[] {
            "#..#..",
            "...##.",
            ".....#",
            "M.MMMM",
            "...##.",
        }},
        // 7x6 · 1 solución(es) óptima(s)
        new LevelData { nombre = "El primer muro", cubos = 3, mundo = Otono, filas = new[] {
            "..##.#M",
            "#.M..#.",
            ".......",
            ".M.....",
            "..#.#..",
            "##..#..",
        }},
        // 8x6 · 6 solución(es) óptima(s)
        new LevelData { nombre = "Tapias", cubos = 4, mundo = Otono, filas = new[] {
            "###..#..",
            "#.......",
            ".#...#..",
            ".#.#.#.M",
            "..#.##M.",
            "....M.M.",
        }},
        // 9x7 · 1 solución(es) óptima(s)
        new LevelData { nombre = "Senderos de otoño", cubos = 5, mundo = Otono, filas = new[] {
            "...##..M.",
            ".......M#",
            "......#M.",
            ".M.#.#..#",
            ".M...##..",
            ".M....#..",
            "#..#....M",
        }},
        // 10x8 · 1 solución(es) óptima(s)
        new LevelData { nombre = "El cercado", cubos = 5, mundo = Otono, filas = new[] {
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
        new LevelData { nombre = "Muros cruzados", cubos = 5, mundo = Otono, filas = new[] {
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
        new LevelData { nombre = "Bosque de piedra", cubos = 6, mundo = Otono, filas = new[] {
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
        new LevelData { nombre = "La vendimia", cubos = 7, mundo = Otono, filas = new[] {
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
        new LevelData { nombre = "Niebla de octubre", cubos = 7, mundo = Otono, filas = new[] {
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
        new LevelData { nombre = "La gran calabaza", cubos = 7, mundo = Otono, filas = new[] {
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
        // 13x8 · mínimo comprobado con solver
        new LevelData { nombre = "Hojas al viento", cubos = 7, mundo = Otono, filas = new[] {
            "#..#....#....",
            "##.#....MMM..",
            "....##..#M...",
            ".......##M.#.",
            ".......#..#..",
            "##...#MMM#.#.",
            ".##.......###",
            "..........#..",
        }},
        // 13x9 · mínimo comprobado con solver
        new LevelData { nombre = "Camino de hojas", cubos = 8, mundo = Otono, filas = new[] {
            "#....#.#.....",
            "#...#...#....",
            ".#..#.#.#...#",
            ".#.......#...",
            ".............",
            "..........M..",
            "..MM......M..",
            "..#MMMM...M..",
            "#.....#..##..",
        }},
        // 14x8 · mínimo comprobado con solver
        new LevelData { nombre = "La tapia larga", cubos = 8, mundo = Otono, filas = new[] {
            "...#.......#..",
            ".....MM.#...#.",
            ".#M...MM#...#.",
            "#M.#.......##.",
            "#M..........#.",
            "#M#...M.##...#",
            ".......M....#.",
            "....#.........",
        }},
        // 14x9 · mínimo comprobado con solver
        new LevelData { nombre = "Campos de castañas", cubos = 9, mundo = Otono, filas = new[] {
            ".##...##.##.##",
            ".MMM..##MM###.",
            "#...#M...M....",
            "....##......#.",
            ".............#",
            "..#M..........",
            ".........##...",
            "..#......MM.M.",
            "#.....##...#..",
        }},
        // 15x9 · mínimo comprobado con solver
        new LevelData { nombre = "Rincones de otoño", cubos = 9, mundo = Otono, filas = new[] {
            "...#...##....#.",
            ".#........#....",
            ".....##...#M#..",
            "..#....M...###.",
            ".#.....M.#.....",
            ".#.#...M#.#.#M.",
            ".........MMM.M.",
            "....#M..M......",
            "#..#.###.......",
        }},
        // 15x10 · mínimo comprobado con solver
        new LevelData { nombre = "El viejo cercado", cubos = 10, mundo = Otono, filas = new[] {
            ".......##..#...",
            ".............M.",
            "..#.#....#..M.#",
            ".#.#......MM...",
            ".........MMM...",
            ".#...#.........",
            ".##M#MM#.MMM#..",
            "..M.###.....#.#",
            ".....##.##.###.",
            ".......#...#.##",
        }},
        // 15x10 · mínimo comprobado con solver
        new LevelData { nombre = "Sendero de setas", cubos = 10, mundo = Otono, filas = new[] {
            "#....#.........",
            "##......M#..#..",
            "....#.......#M.",
            ".M.#MMM#.....#.",
            "..#...#..M..#M.",
            "#..............",
            "#.#...#.#.#....",
            "#.MM##.MM...#..",
            "...............",
            ".....#...##.#..",
        }},
        // 16x10 · mínimo comprobado con solver
        new LevelData { nombre = "La cosecha tardía", cubos = 11, mundo = Otono, filas = new[] {
            ".......#........",
            "......##.#......",
            ".MMM#.#M.MM.....",
            ".#.....M#..#M...",
            ".......M#...M#..",
            ".#......#...M...",
            "..M.......M#....",
            "......#........#",
            "..............M.",
            ".#......###.....",
        }},
        // 16x11 · mínimo comprobado con solver
        new LevelData { nombre = "Puertas de piedra", cubos = 11, mundo = Otono, filas = new[] {
            "......##........",
            ".#..#......#.#.#",
            "....M..##...#...",
            "....M.......#M.#",
            "....M.......##..",
            "...M.........#..",
            ".#.M..##...#..#.",
            "..M.MM...M#.....",
            ".#M......MMM....",
            ".#.......##...##",
            "......#........#",
        }},
        // 16x11 · mínimo comprobado con solver
        new LevelData { nombre = "El último otoño", cubos = 12, mundo = Otono, filas = new[] {
            "............#.#.",
            "#........MMMM...",
            "..#......MM..##.",
            "...##..........#",
            "...##.###.......",
            "....#...........",
            ".#..#..#.M....#.",
            ".........#.MMMM.",
            "...MMM..........",
            "......#...#..MM.",
            "......##......#.",
        }},
        // ===================== MUNDO 4 · INVIERNO =====================
        // 7x3 · dos zonas: los cubos se quedan donde se ponen
        new LevelData { nombre = "Primera escarcha", cubos = 2, mundo = Invierno, filas = new[] {
            "#..#..#",
            "...#...",
            "#..#..#",
        }},
        // 7x5 · charcos separados por rocas que no cortan el agua
        new LevelData { nombre = "Charcos de hielo", cubos = 2, mundo = Invierno, filas = new[] {
            "...#...",
            "..#.#..",
            "...#...",
            "..#.#..",
            "...#...",
        }},
        // 9x5 · elegir el centro de cada alcance
        new LevelData { nombre = "Huellas en la nieve", cubos = 3, mundo = Invierno, filas = new[] {
            "...#.#.#.",
            "...#..#.#",
            ".##.#..##",
            "#.......#",
            ".#....###",
        }},
        // 10x5 · un campo largo con rocas dispersas
        new LevelData { nombre = "Río helado", cubos = 3, mundo = Invierno, filas = new[] {
            ".##...#...",
            ".##......#",
            "#.#...#...",
            "....#.....",
            ".....#.#..",
        }},
        // 9x7 · los cuatro cruces de hielo
        new LevelData { nombre = "Cristales", cubos = 4, mundo = Invierno, filas = new[] {
            "#...#...#",
            "..#...#..",
            "...#.#...",
            "##.....##",
            "...#.#...",
            "..#...#..",
            "#...#...#",
        }},
        // 11x6 · planificar antes de congelar los cubos
        new LevelData { nombre = "Camino de escarcha", cubos = 4, mundo = Invierno, filas = new[] {
            "#..##.#..#.",
            "..#...#....",
            ".....##....",
            "..........#",
            "........#.#",
            ".##.##...##",
        }},
        // 11x7 · el lago deja varios rincones que cubrir
        new LevelData { nombre = "Lago congelado", cubos = 5, mundo = Invierno, filas = new[] {
            ".##...#....",
            "##.......##",
            "..#........",
            "#..........",
            ".......#...",
            "..........#",
            ".##.##.##.#",
        }},
        // 13x7 · repartirse el agua sin poder corregir las posiciones
        new LevelData { nombre = "Ventisca", cubos = 6, mundo = Invierno, filas = new[] {
            "......#.#..#.",
            ".#.........#.",
            ".#.....#....#",
            "..#..........",
            ".##...#......",
            "............#",
            "..###.###..#.",
        }},
        // 14x8 · rocas dispersas y una cobertura de siete cubos
        new LevelData { nombre = "Nieve profunda", cubos = 7, mundo = Invierno, filas = new[] {
            ".#.##..#.#...#",
            ".............#",
            "#.#..........#",
            "..............",
            "......#.#..#.#",
            "####..#...#..#",
            ".###...#...###",
            "###..#.#.#..#.",
        }},
        // 15x8 · cierre de los diez niveles originales del invierno
        new LevelData { nombre = "El último copo", cubos = 8, mundo = Invierno, filas = new[] {
            ".##....##.#.#.#",
            "..#...#.#.....#",
            "####.....#.###.",
            "...............",
            "#..#....#.....#",
            ".##.#..#...#.#.",
            "#.##....##....#",
            "#..#.#..#.#..#.",
        }},
        // 15x9 · mínimo comprobado con solver
        new LevelData { nombre = "Bajo cero", cubos = 8, mundo = Invierno, filas = new[] {
            "#..##...#####..",
            "......#..#..#..",
            ".#.##.#.....##.",
            "...#.#.#.##.#.#",
            "...##...#......",
            "#.#...#...#.##.",
            ".......#..#...#",
            ".......#....#..",
            "#....###..#..#.",
        }},
        // 16x9 · mínimo comprobado con solver
        new LevelData { nombre = "Espejos de hielo", cubos = 8, mundo = Invierno, filas = new[] {
            "........###..##.",
            ".......#.#.....#",
            "##..##....#.#.#.",
            "#.........#...##",
            "#.#..#..##.##.#.",
            "...##......#....",
            "......##...#..#.",
            "...##.....##.#.#",
            "#......#.....#..",
        }},
        // 16x10 · mínimo comprobado con solver
        new LevelData { nombre = "Camino de carámbanos", cubos = 9, mundo = Invierno, filas = new[] {
            ".#.##.##..##....",
            "..#.#...##......",
            "######...#.#.#..",
            "....#.#...#..##.",
            ".##..#......#.#.",
            "....#..##..##...",
            "..#.....#.......",
            ".##.#..#.......#",
            "#.#......#...#.#",
            "....#.......#...",
        }},
        // 17x10 · mínimo comprobado con solver
        new LevelData { nombre = "Hielo azul", cubos = 9, mundo = Invierno, filas = new[] {
            "##..#...#.###.#..",
            "..##..#....##.##.",
            "#.......#.#.....#",
            ".#####.#.##.#....",
            "......#.#..#.#.#.",
            "...###..#....#...",
            "#...###.##...####",
            "...#.#......#.###",
            ".#......#.......#",
            "...#..#.#.......#",
        }},
        // 16x11 · mínimo comprobado con solver
        new LevelData { nombre = "La noche helada", cubos = 10, mundo = Invierno, filas = new[] {
            "...#...#...#...#",
            ".......#.....#..",
            "...##.#.....#..#",
            ".#..#.#....#....",
            "#.....#.##....#.",
            "#........#......",
            ".#.#....#.###.#.",
            ".##...#.....##.#",
            "#......#...#..#.",
            "...##.....#....#",
            ".####.##..#..#..",
        }},
        // 17x11 · mínimo comprobado con solver
        new LevelData { nombre = "Cristales del bosque", cubos = 10, mundo = Invierno, filas = new[] {
            "..##.##.#....#...",
            "...###.......#...",
            ".#........#.###..",
            "#..#.....#.......",
            ".....#...#....#..",
            "#......#..##..#.#",
            ".#...............",
            "........##.##....",
            "............##.##",
            ".#....#....#.#.##",
            "#......#..####.##",
        }},
        // 16x11 · mínimo comprobado con solver
        new LevelData { nombre = "Ventisca blanca", cubos = 11, mundo = Invierno, filas = new[] {
            ".#....#.........",
            "..........#.....",
            "..#..#.##...#...",
            ".#.#..#....#...#",
            "...###....##....",
            ".#.#.#..##......",
            "..#....#....#...",
            "..#...#....###.#",
            ".......#.......#",
            "##...###.#...#..",
            "#..#........#.#.",
        }},
        // 17x11 · mínimo comprobado con solver
        new LevelData { nombre = "El lago secreto", cubos = 11, mundo = Invierno, filas = new[] {
            "............#....",
            "..###.#...#...#..",
            "...#..#...###....",
            ".....###......#.#",
            "....#.....#.#...#",
            "##...#..#..#..#..",
            "#...#....#..#.###",
            ".##.#..###.......",
            ".................",
            ".##...###..#..#.#",
            "..#...........#..",
        }},
        // 16x11 · mínimo comprobado con solver
        new LevelData { nombre = "Cima nevada", cubos = 12, mundo = Invierno, filas = new[] {
            "......#....#.#..",
            "...#..#.#..#....",
            "#.#.#..#...##..#",
            "#.........#...##",
            "...#.#.#........",
            ".#..#..##..#.#..",
            ".......#..#.###.",
            "#..###..#..#..#.",
            "#......#.#.#....",
            "..##..##....##..",
            "......#.#.......",
        }},
        // 17x12 · mínimo comprobado con solver
        new LevelData { nombre = "El corazón del invierno", cubos = 12, mundo = Invierno, filas = new[] {
            "..##.#...##...#..",
            ".....###.#.....##",
            "...#.#..#........",
            ".....#..#.###...#",
            "###..#..##....#..",
            "##.#.#...........",
            "#.....#..#...#.#.",
            "#.....#.#..#..#..",
            "......#..#.......",
            "..#..#.#..##.....",
            "..#.#......#.....",
            "..........#.###..",
        }},
        // ===================== MUNDO 5 · EXTRA =====================
        // 15x10 · mínimo comprobado con solver
        new LevelData { nombre = "Todas las estaciones", cubos = 13, mundo = Extra, filas = new[] {
            "....#..#..#....",
            ".A.MMM####A.A.#",
            "..#..A........#",
            ".....A.MMM....A",
            "..##.#.A..MMM.A",
            ".A.#.A....A.#.A",
            "A...#..A.....#.",
            ".#..#..##.M.AA.",
            "#..A.MM.A......",
            "...A.AA..#.....",
        }},
        // 15x10 · mínimo comprobado con solver
        new LevelData { nombre = "Grietas y escarcha", cubos = 13, mundo = Extra, filas = new[] {
            "...##A....#..#.",
            ".#...A.#..A.#A.",
            ".M.#A..#.MA.AA.",
            ".M.M#..##M#..##",
            ".MAM.M.....A...",
            "#.M#.......M...",
            "...A.#.#..#A..A",
            "..AMMA...MM...#",
            ".#.A..#......#A",
            "#.A#.....A.A#..",
        }},
        // 15x11 · mínimo comprobado con solver
        new LevelData { nombre = "Muros de hielo", cubos = 14, mundo = Extra, filas = new[] {
            "#...#..#.......",
            "#........#.#A.A",
            "#...#.M.#.MMA..",
            "#.#..MMM.AMA...",
            "A........#..A.#",
            ".#A.##AA##..#..",
            "#.#A##A.....AM.",
            ".#AM##AM.......",
            "......MM#..#...",
            ".A.AAA.M.......",
            ".A.A..A..#..##.",
        }},
        // 16x10 · mínimo comprobado con solver
        new LevelData { nombre = "El cruce helado", cubos = 14, mundo = Extra, filas = new[] {
            ".A.A........AA..",
            "..MA...M.A...##.",
            "A..M.AA...A.#.A#",
            ".#.M.....#....#A",
            "...#..#.....#M..",
            ".A.#.#...AMM#M..",
            "#..MA.....MM.A.#",
            "A##MM##...AM.#..",
            "..#.A..#.#......",
            "..A.....A.#..A..",
        }},
        // 16x11 · mínimo comprobado con solver
        new LevelData { nombre = "La gran sequía", cubos = 15, mundo = Extra, filas = new[] {
            ".##.#A..........",
            ".AMMM.A.A..#..AA",
            "A...#A.#AA.A...A",
            "..#M..#.###....#",
            "...M...M.M....A.",
            ".....A##.M....A#",
            "..MMM..A........",
            "AMA......A##AA##",
            "..M..#...#...AA#",
            "..M.........A#..",
            "....#.A.....#...",
        }},
        // 16x11 · mínimo comprobado con solver
        new LevelData { nombre = "Laberinto de escarcha", cubos = 15, mundo = Extra, filas = new[] {
            "A...A..........A",
            ".A....A.....#AM.",
            "..M....#.A..##M.",
            "...#......AA.A.#",
            ".........A.M..A.",
            "##...MM..A.MMMM.",
            "....#M...#.MA.#.",
            ".A#M....#...#..#",
            "...M....#..A..#.",
            "..AM.A.M...AA#..",
            ".AAA...A##.A....",
        }},
        // 17x11 · mínimo comprobado con solver
        new LevelData { nombre = "Entre hielo y piedra", cubos = 16, mundo = Extra, filas = new[] {
            "......#.....A#...",
            "AA.A.#.MM..A.AM..",
            "...A....##.A.....",
            "#...A.A#.....A.A.",
            "....A..A..M.A....",
            "..AA...A..M##MMM.",
            "....#..A#...M##.A",
            "..#.M#.#..#.MA.A.",
            ".#...#A..A#.MMM.#",
            ".......#M.#A..#..",
            "..##.....A..##...",
        }},
        // 17x12 · mínimo comprobado con solver
        new LevelData { nombre = "Tormenta de cuatro vientos", cubos = 16, mundo = Extra, filas = new[] {
            "..A#A..#.......AA",
            ".#.##..A.A..AA...",
            "#.M.A.#.AM...AA.#",
            "#.#AM.A..MA....A.",
            ".......AA.....MM.",
            "AA..#...#.....M##",
            "#.........M...MM#",
            "....M#..M........",
            ".A.#M.A#..A.A..#.",
            "..#.MM....##.....",
            "..MMM..A##....A..",
            "#..#A.....A#.##.#",
        }},
        // 17x12 · mínimo comprobado con solver
        new LevelData { nombre = "El último umbral", cubos = 17, mundo = Extra, filas = new[] {
            "....#.....##A..##",
            ".#A....MM.A......",
            "#A#..AM..##A..A..",
            "AA##...A#..#A.A##",
            ".M..A..#.#.....A.",
            ".M.#.#.M..#.MM...",
            ".M#...A...A##....",
            "#M.MMM....#.....#",
            "..#...M...#A...A.",
            ".A#.#.A..MM...#..",
            "A.##..##A...#.AA#",
            "#..A.....#...#.A.",
        }},
        // 17x12 · mínimo comprobado con solver
        new LevelData { nombre = "La cosecha imposible", cubos = 18, mundo = Extra, filas = new[] {
            "....###...AA..A#.",
            ".M.#......M..#..#",
            ".M....A#..MM.#.M.",
            ".M.A###..AMM..#..",
            "A..#..A.....A#...",
            ".M.#..A..#A#..A..",
            ".M.M.#...A#.M..A#",
            "AMMM....#........",
            ".A........A.A..#A",
            "....A.#..A..#.AM.",
            "#.A#.#........AM.",
            ".A......#..#A..AA",
        }},
    };
}
