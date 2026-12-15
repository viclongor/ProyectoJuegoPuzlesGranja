// Definición de mundos y niveles.
//   '.' = tierra fértil (hay que mojarla)
//   'A' = tierra árida (necesita dos cubos distintos que la alcancen)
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
    public bool verano;
    public bool invierno;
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
    public const int Primavera = 0, Verano = 1, Otono = 2, Invierno = 3;

    public static readonly MundoData[] Mundos =
    {
        new MundoData { nombre = "Primavera", descripcion = "Moja la tierra y haz crecer el trigo" },
        new MundoData { nombre = "Verano", descripcion = "Tierra árida: necesita agua de dos cubos distintos", verano = true },
        new MundoData { nombre = "Otoño", descripcion = "Piedras muro: cortan el paso del agua", otono = true },
        new MundoData { nombre = "Invierno", descripcion = "El agua se congela: los cubos no se pueden recoger", invierno = true },
    };

    // El guardado anterior tenía Otoño en 20–29 y Verano en 30–39.
    public static int IndiceDesdeOrdenAnterior(int indice)
    {
        if (indice >= 20 && indice < 30) return indice + 10;
        if (indice >= 30 && indice < 40) return indice - 10;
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
        // 15x8 · el último desafío del invierno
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
    };
}
