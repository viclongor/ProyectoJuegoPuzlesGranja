using System;
using System.Collections;
using System.Reflection;
using UnityEngine;

// Solo se activa con -verano-test. Comprueba la mecánica y todos los niveles en el ejecutable.
sealed class PruebaVerano : MonoBehaviour
{
    GameManager gm;
    MethodInfo accion;

    public static void Iniciar(GameManager gm)
    {
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-verano-test") < 0) return;
        var prueba = gm.gameObject.AddComponent<PruebaVerano>();
        prueba.gm = gm;
    }

    IEnumerator Start()
    {
        yield return null;
        try
        {
            accion = typeof(GameManager).GetMethod("Accion", BindingFlags.Instance | BindingFlags.NonPublic);
            Comprobar(accion != null, "no se encuentra la acción del tablero");
            Reglas();
            Integracion();
            Campana();
            Supervivencia();
            Debug.Log("VERANO_TEST_OK 10");
        }
        catch (Exception e)
        {
            Debug.LogError("VERANO_TEST_FAIL " + e.Message);
        }
        Application.Quit();
    }

    static void Comprobar(bool condicion, string mensaje)
    {
        if (!condicion) throw new InvalidOperationException(mensaje);
    }

    static Vector2Int V(int x, int y) { return new Vector2Int(x, y); }

    void Accion(int x, int y) { accion.Invoke(gm, new object[] { x, y }); }

    static void Reglas()
    {
        Comprobar(ReglasRiego.DesdeCaracter('A') == TipoCasilla.Arida, "símbolo de tierra árida");
        Comprobar(ReglasRiego.Requiere(TipoCasilla.Tierra) == 1 && ReglasRiego.Requiere(TipoCasilla.Arida) == 2, "requisitos de riego");
        Comprobar(!ReglasRiego.Humeda(TipoCasilla.Arida, 0) && !ReglasRiego.Humeda(TipoCasilla.Arida, 1) && ReglasRiego.Humeda(TipoCasilla.Arida, 2), "uno no moja; dos sí");
        Comprobar(ReglasRiego.Humeda(TipoCasilla.Tierra, 1) && !ReglasRiego.Humeda(TipoCasilla.Roca, 3) && !ReglasRiego.Humeda(TipoCasilla.Muro, 3), "tierra normal y obstáculos");
        Comprobar(GeneradorPuzles.CubosMinimos(new[] { "A" }) == -1, "una tierra árida aislada no tiene solución");
        Comprobar(GeneradorPuzles.CubosMinimos(new[] { ".A." }) == 2, "dos cubos distintos en una fila");
        Comprobar(!GeneradorPuzles.EsSolucion(new[] { ".A." }, new[] { V(0, 0), V(0, 0) }), "el mismo cubo no cuenta dos veces");
        Comprobar(GeneradorPuzles.EsSolucion(new[] { ".A." }, new[] { V(0, 0), V(2, 0) }), "dos posiciones distintas sí cuentan");
        var muro = new[] { ".M.A." };
        Comprobar(!ReglasRiego.Alcanza(0, 0, 2, 0, (x, y) => muro[y][x] == 'M'), "el muro corta el agua a distancia dos");
        Comprobar(ReglasRiego.Alcanza(3, 0, 2, 0, (x, y) => muro[y][x] == 'M'), "el agua sí llega desde el otro lado del muro");
        Comprobar(GeneradorPuzles.CubosMinimos(muro) == 3, "el muro también afecta al segundo cubo");
        Comprobar(!GeneradorPuzles.EsSolucion(muro, new[] { V(0, 0), V(2, 0) }), "el cubo al otro lado del muro no cuenta");
        Comprobar(GeneradorPuzles.EsSolucion(muro, new[] { V(0, 0), V(2, 0), V(3, 0) }), "solución con muro y tierra árida");
        var diagonal = new[] { "...", ".M.", "..." };
        Comprobar(!ReglasRiego.Alcanza(0, 0, 2, 1, (x, y) => diagonal[y][x] == 'M'), "el muro corta la diagonal torcida");
    }

    void Integracion()
    {
        gm.CargarPuzle(new LevelData { mundo = 2, cubos = 2, filas = new[] { ".....#.", "..A..#.", ".....#." } });
        Accion(2, 1); // un cubo encima de la tierra árida cuenta una sola vez
        Comprobar(gm.CubosQueRiegan(2, 1) == 1 && gm.Mojadas == 14 && !gm.Ganado, "un cubo propio no moja la árida ni gana");
        Accion(1, 1);
        Comprobar(gm.CubosQueRiegan(2, 1) == 2 && gm.Mojadas == 15 && !gm.Ganado, "el segundo cubo moja la árida y se cuenta una vez");
        Accion(1, 1); // recogerlo vuelve a dejar la árida seca
        Comprobar(gm.CubosQueRiegan(2, 1) == 1 && gm.Mojadas == 14 && gm.CubosRestantes == 1, "recoger el segundo cubo seca la árida");
        gm.Deshacer();
        Comprobar(gm.CubosQueRiegan(2, 1) == 2 && gm.Mojadas == 15 && gm.CubosRestantes == 0, "deshacer restaura el segundo cubo y la humedad");

        gm.CargarPuzle(new LevelData { mundo = 2, cubos = 2, filas = new[] { "...", ".A.", "..." } });
        Accion(1, 1);
        Comprobar(!gm.Ganado && gm.Mojadas == 8, "no se gana con un cubo aunque esté en la árida");
        Accion(0, 1);
        Comprobar(gm.Ganado && gm.Mojadas == 9 && gm.TotalFertil == 9, "se gana solo cuando también está mojada la árida");
    }

    void Campana()
    {
        Comprobar(Levels.Mundos.Length == 3 && Levels.Mundos[2].nombre == "Verano" && Levels.Mundos[2].verano, "mundo de verano registrado");
        Comprobar(Levels.NivelesEnMundo(0) == 20 && Levels.NivelesEnMundo(1) == 10 && Levels.NivelesEnMundo(2) == 10, "niveles de los tres mundos");
        Comprobar(Levels.PrimerNivel(2) == 30 && Levels.EsUltimoDeMundo(29) && Levels.EsUltimoDeMundo(39), "progresión entre mundos");
        Vector2Int[][] soluciones =
        {
            new[] { V(1, 1), V(3, 1) },
            new[] { V(4, 1), V(2, 2) },
            new[] { V(2, 2), V(4, 2), V(8, 2) },
            new[] { V(1, 2), V(4, 2), V(8, 2), V(12, 2) },
            new[] { V(1, 1), V(1, 2), V(5, 2), V(6, 2) },
            new[] { V(4, 1), V(2, 2), V(8, 2), V(4, 3) },
            new[] { V(2, 0), V(7, 1), V(4, 3), V(1, 4), V(6, 4) },
            new[] { V(2, 0), V(7, 2), V(2, 3), V(6, 3), V(1, 4), V(6, 6) },
            new[] { V(1, 1), V(11, 1), V(5, 2), V(7, 2), V(2, 4), V(10, 4) },
            new[] { V(3, 1), V(8, 1), V(10, 2), V(2, 3), V(6, 3), V(3, 5), V(8, 5), V(10, 5) },
        };
        for (int i = 0; i < soluciones.Length; i++)
        {
            var d = Levels.Todos[Levels.PrimerNivel(2) + i];
            Comprobar(soluciones[i].Length == d.cubos && GeneradorPuzles.EsSolucion(d.filas, soluciones[i]), "solución de " + d.nombre);
            Comprobar(GeneradorPuzles.CubosMinimos(d.filas) == d.cubos, "mínimo de " + d.nombre);
            gm.CargarPuzle(d);
            foreach (var c in soluciones[i]) Accion(c.x, d.filas.Length - 1 - c.y);
            Comprobar(gm.Ganado && gm.Mojadas == gm.TotalFertil && gm.CubosRestantes == 0, "victoria de " + d.nombre);
        }
    }

    static void Supervivencia()
    {
        Comprobar(GeneradorPuzles.Generar(1, 17).mundo == 0 && GeneradorPuzles.Generar(4, 17).mundo == 1, "primavera y otoño siguen en supervivencia");
        foreach (int semilla in new[] { 17, 42, 99 })
        {
            var p = GeneradorPuzles.Generar(7, semilla);
            Comprobar(p.mundo == 2 && p.cubos >= 2 && p.tiempo > 0 && Array.Exists(p.filas, fila => fila.IndexOf('A') >= 0), "verano en supervivencia");
        }
    }
}
