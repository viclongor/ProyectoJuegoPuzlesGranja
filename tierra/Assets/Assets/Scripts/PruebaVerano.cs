using System;
using System.Collections;
using System.Reflection;
using UnityEngine;

// Solo se activa con -mundos-test (o -verano-test). Comprueba los mundos y el tablero en Unity.
sealed class PruebaVerano : MonoBehaviour
{
    GameManager gm;
    MethodInfo accion, quitar, posMundo, celdaEn, lateUpdate, update;
    FieldInfo inicio;

    public static void Iniciar(GameManager gm)
    {
        var args = Environment.GetCommandLineArgs();
        if (Array.IndexOf(args, "-mundos-test") < 0 && Array.IndexOf(args, "-verano-test") < 0) return;
        var prueba = gm.gameObject.AddComponent<PruebaVerano>();
        prueba.gm = gm;
    }

    IEnumerator Start()
    {
        yield return null;
        try
        {
            const BindingFlags privado = BindingFlags.Instance | BindingFlags.NonPublic;
            accion = typeof(GameManager).GetMethod("Accion", privado);
            quitar = typeof(GameManager).GetMethod("Quitar", privado);
            posMundo = typeof(GameManager).GetMethod("PosMundo", privado);
            celdaEn = typeof(GameManager).GetMethod("CeldaEn", privado);
            lateUpdate = typeof(GameManager).GetMethod("LateUpdate", privado);
            update = typeof(GameManager).GetMethod("Update", privado);
            inicio = typeof(GameManager).GetField("tInicio", privado);
            Comprobar(accion != null && quitar != null && posMundo != null && celdaEn != null && lateUpdate != null && update != null && inicio != null,
                "no se encuentran las acciones o la entrada del tablero");
            Reglas();
            OrdenYMigracion();
            VeranoIntegracion();
            CampanaVerano();
            Debug.Log("VERANO_TEST_OK 10");
            InviernoIntegracion();
            CampanaInvierno();
            Supervivencia();
            Debug.Log("MUNDOS_TEST_OK 50");
        }
        catch (Exception e)
        {
            Debug.LogError("MUNDOS_TEST_FAIL " + e.Message);
        }
        Application.Quit();
    }

    static void Comprobar(bool condicion, string mensaje)
    {
        if (!condicion) throw new InvalidOperationException(mensaje);
    }

    static Vector2Int V(int x, int y) { return new Vector2Int(x, y); }

    void Accion(int x, int y) { accion.Invoke(gm, new object[] { x, y }); }
    void Quitar(int x, int y) { quitar.Invoke(gm, new object[] { x, y }); }

    Vector2 Pantalla(int x, int y)
    {
        lateUpdate.Invoke(gm, null);
        var mundo = (Vector3)posMundo.Invoke(gm, new object[] { x, y });
        var p = Camera.main.WorldToScreenPoint(mundo);
        return new Vector2(p.x, p.y);
    }

    void Pulsar(int x, int y, int boton, bool larga = false)
    {
        gm.CancelarPulsacion();
        Vector2 p = Pantalla(x, y);
        Comprobar((Vector2Int)celdaEn.Invoke(gm, new object[] { p }) == V(x, y), "la entrada apunta a la celda correcta");
        gm.PulsarInicio(p, boton);
        if (larga)
        {
            inicio.SetValue(gm, Time.time - 1f);
            update.Invoke(gm, null);
        }
        gm.PulsarFin(p);
    }

    static bool Tiene(string[] filas, char c) { return Array.Exists(filas, fila => fila.IndexOf(c) >= 0); }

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
        var roca = new[] { ".#." };
        Comprobar(ReglasRiego.Alcanza(0, 0, 2, 0, (x, y) => roca[y][x] == 'M'), "el agua atraviesa rocas normales");
    }

    void OrdenYMigracion()
    {
        Comprobar(Levels.Mundos.Length == 4 && Levels.Mundos[Levels.Primavera].nombre == "Primavera" &&
            Levels.Mundos[Levels.Verano].nombre == "Verano" && Levels.Mundos[Levels.Verano].verano &&
            Levels.Mundos[Levels.Otono].nombre == "Otoño" && Levels.Mundos[Levels.Otono].otono &&
            Levels.Mundos[Levels.Invierno].nombre == "Invierno" && Levels.Mundos[Levels.Invierno].invierno, "orden de los cuatro mundos");
        Comprobar(Levels.Todos.Length == 50 && Levels.NivelesEnMundo(Levels.Primavera) == 20 && Levels.NivelesEnMundo(Levels.Verano) == 10 &&
            Levels.NivelesEnMundo(Levels.Otono) == 10 && Levels.NivelesEnMundo(Levels.Invierno) == 10, "niveles de los cuatro mundos");
        Comprobar(Levels.PrimerNivel(Levels.Verano) == 20 && Levels.PrimerNivel(Levels.Otono) == 30 && Levels.PrimerNivel(Levels.Invierno) == 40 &&
            Levels.EsUltimoDeMundo(19) && Levels.EsUltimoDeMundo(29) && Levels.EsUltimoDeMundo(39) && Levels.EsUltimoDeMundo(49), "progresión entre mundos");
        Comprobar(Levels.NumeroEnMundo(20) == 1 && Levels.NumeroEnMundo(29) == 10 && Levels.NumeroEnMundo(40) == 1 && Levels.NumeroEnMundo(49) == 10, "numeración dentro de cada mundo");
        Comprobar(Levels.IndiceDesdeOrdenAnterior(0) == 0 && Levels.IndiceDesdeOrdenAnterior(19) == 19 && Levels.IndiceDesdeOrdenAnterior(20) == 30 &&
            Levels.IndiceDesdeOrdenAnterior(29) == 39 && Levels.IndiceDesdeOrdenAnterior(30) == 20 && Levels.IndiceDesdeOrdenAnterior(39) == 29 &&
            Levels.IndiceDesdeOrdenAnterior(40) == 40, "mapeo del progreso anterior");
        foreach (var d in Levels.Todos)
            if (d.mundo == Levels.Otono) Comprobar(Tiene(d.filas, 'M'), "otoño conserva los muros: " + d.nombre);

        const string orden = "PuzleCultivos_OrdenMundos";
        int[] hechos = new int[50];
        for (int i = 0; i < hechos.Length; i++) hechos[i] = PlayerPrefs.HasKey(GameManager.ClaveHecho + i) ? PlayerPrefs.GetInt(GameManager.ClaveHecho + i, 0) : -1;
        int anteriorMax = PlayerPrefs.GetInt(GameManager.ClaveMax, 0), anteriorNivel = PlayerPrefs.GetInt(GameManager.ClaveNivel, 0);
        bool teniaMax = PlayerPrefs.HasKey(GameManager.ClaveMax), teniaNivel = PlayerPrefs.HasKey(GameManager.ClaveNivel);
        int anteriorOrden = PlayerPrefs.GetInt(orden, 0); bool teniaOrden = PlayerPrefs.HasKey(orden);
        try
        {
            for (int i = 0; i < hechos.Length; i++) PlayerPrefs.DeleteKey(GameManager.ClaveHecho + i);
            for (int i = 0; i < 20; i++) PlayerPrefs.SetInt(GameManager.ClaveHecho + i, 1);
            for (int i = 20; i <= 22; i++) PlayerPrefs.SetInt(GameManager.ClaveHecho + i, 1); // otoño antiguo
            PlayerPrefs.SetInt(GameManager.ClaveHecho + 30, 1); // primer verano antiguo
            PlayerPrefs.SetInt(GameManager.ClaveMax, 31);
            PlayerPrefs.SetInt(GameManager.ClaveNivel, 21);
            PlayerPrefs.DeleteKey(orden);
            typeof(GameManager).GetMethod("MigrarProgreso", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
            Comprobar(gm.NivelCompletado(20) && gm.NivelCompletado(30) && gm.NivelCompletado(31) && gm.NivelCompletado(32), "se conservan los niveles completados por mundo");
            Comprobar(PlayerPrefs.GetInt(GameManager.ClaveMax, 0) == 21 && PlayerPrefs.GetInt(GameManager.ClaveNivel, 0) == 21, "el nuevo orden no salta verano al cargar el guardado");
            Comprobar(gm.NivelDesbloqueado(20) && gm.NivelDesbloqueado(21) && !gm.NivelDesbloqueado(22) && !gm.NivelDesbloqueado(30), "otoño no se desbloquea antes de completar verano");
            Comprobar(PlayerPrefs.GetInt(orden, 0) == 1, "la migración se marca como hecha");
        }
        finally
        {
            for (int i = 0; i < hechos.Length; i++)
            {
                if (hechos[i] < 0) PlayerPrefs.DeleteKey(GameManager.ClaveHecho + i);
                else PlayerPrefs.SetInt(GameManager.ClaveHecho + i, hechos[i]);
            }
            if (teniaMax) PlayerPrefs.SetInt(GameManager.ClaveMax, anteriorMax); else PlayerPrefs.DeleteKey(GameManager.ClaveMax);
            if (teniaNivel) PlayerPrefs.SetInt(GameManager.ClaveNivel, anteriorNivel); else PlayerPrefs.DeleteKey(GameManager.ClaveNivel);
            if (teniaOrden) PlayerPrefs.SetInt(orden, anteriorOrden); else PlayerPrefs.DeleteKey(orden);
            PlayerPrefs.Save();
        }
    }

    void VeranoIntegracion()
    {
        gm.CargarPuzle(new LevelData { mundo = Levels.Verano, cubos = 2, filas = new[] { ".....#.", "..A..#.", ".....#." } });
        Accion(2, 1);
        Comprobar(gm.PuedeDeshacer && gm.CubosQueRiegan(2, 1) == 1 && gm.Mojadas == 14 && !gm.Ganado, "un cubo propio no moja la árida ni gana");
        Accion(1, 1);
        Comprobar(gm.CubosQueRiegan(2, 1) == 2 && gm.Mojadas == 15 && !gm.Ganado, "el segundo cubo moja la árida y se cuenta una vez");
        Accion(1, 1);
        Comprobar(gm.CubosQueRiegan(2, 1) == 1 && gm.Mojadas == 14 && gm.CubosRestantes == 1, "recoger el segundo cubo seca la árida");
        gm.Deshacer();
        Comprobar(gm.CubosQueRiegan(2, 1) == 2 && gm.Mojadas == 15 && gm.CubosRestantes == 0, "deshacer restaura el segundo cubo y la humedad");

        gm.CargarPuzle(new LevelData { mundo = Levels.Verano, cubos = 2, filas = new[] { "...", ".A.", "..." } });
        Accion(1, 1);
        Comprobar(!gm.Ganado && gm.Mojadas == 8, "no se gana con un cubo aunque esté en la árida");
        Accion(0, 1);
        Comprobar(gm.Ganado && gm.Mojadas == 9 && gm.TotalFertil == 9, "se gana solo cuando también está mojada la árida");
    }

    void Resolver(LevelData d, Vector2Int[] soluciones)
    {
        Comprobar(soluciones.Length == d.cubos && GeneradorPuzles.EsSolucion(d.filas, soluciones), "solución de " + d.nombre);
        Comprobar(GeneradorPuzles.CubosMinimos(d.filas) == d.cubos, "mínimo de " + d.nombre);
        gm.CargarPuzle(d);
        foreach (var c in soluciones) Accion(c.x, d.filas.Length - 1 - c.y);
        Comprobar(gm.Ganado && gm.Mojadas == gm.TotalFertil && gm.CubosRestantes == 0, "victoria de " + d.nombre);
    }

    void CampanaVerano()
    {
        Vector2Int[][] soluciones =
        {
            new[] { V(1, 1), V(3, 1) },
            new[] { V(4, 1), V(2, 2) },
            new[] { V(2, 2), V(4, 2), V(8, 2) },
            new[] { V(1, 2), V(4, 2), V(8, 2), V(12, 2) },
            new[] { V(1, 1), V(1, 2), V(5, 2), V(6, 2) },
            new[] { V(1, 1), V(7, 1), V(2, 2), V(6, 2) },
            new[] { V(2, 0), V(7, 1), V(4, 3), V(1, 4), V(6, 4) },
            new[] { V(1, 1), V(7, 1), V(2, 2), V(4, 3), V(2, 4), V(6, 4) },
            new[] { V(1, 1), V(11, 1), V(5, 2), V(7, 2), V(2, 4), V(10, 4) },
            new[] { V(3, 1), V(8, 1), V(10, 2), V(2, 3), V(6, 3), V(3, 5), V(8, 5), V(10, 5) },
        };
        for (int i = 0; i < soluciones.Length; i++)
        {
            var d = Levels.Todos[Levels.PrimerNivel(Levels.Verano) + i];
            Comprobar(Tiene(d.filas, 'A') && Tiene(d.filas, '.') && !Tiene(d.filas, 'M'), "verano sin muros: " + d.nombre);
            Resolver(d, soluciones[i]);
        }
    }

    void InviernoIntegracion()
    {
        gm.CargarPuzle(new LevelData { mundo = Levels.Invierno, cubos = 2, filas = new[] { ".........", ".........", "........." } });
        Comprobar(gm.CubosCongelados && !gm.PuedeDeshacer && gm.CubosRestantes == 2, "invierno empieza sin deshacer");
        Accion(0, 1);
        Comprobar(!gm.PuedeDeshacer && gm.CubosRestantes == 1 && gm.Mojadas == 9, "el primer cubo se congela y sigue regando");
        Accion(1, 1);
        Comprobar(!gm.Ganado && gm.CubosRestantes == 0 && gm.Mojadas == 12 && gm.CubosQueRiegan(0, 1) == 2, "dos cubos congelados siguen siendo fuentes distintas");
        Quitar(0, 1);
        Accion(0, 1); // tocar un cubo colocado
        Pulsar(0, 1, 0); // clic normal
        Pulsar(1, 1, 1); // clic derecho
        Pulsar(0, 1, 0, true); // pulsación larga
        gm.Deshacer();
        gm.Deshacer();
        Comprobar(!gm.Ganado && !gm.PuedeDeshacer && gm.CubosRestantes == 0 && gm.Mojadas == 12 && gm.CubosQueRiegan(0, 1) == 2,
            "ni clic, clic derecho, pulsación larga ni deshacer retiran un cubo congelado");
        Accion(8, 1); // sin cubos restantes tampoco se mueve ninguno
        Comprobar(gm.CubosRestantes == 0 && gm.Mojadas == 12, "sin cubos no se recoloca uno congelado");
        gm.Reiniciar();
        Comprobar(!gm.Ganado && gm.CubosRestantes == 2 && gm.Mojadas == 0 && gm.CubosQueRiegan(0, 1) == 0, "el reinicio completo sí limpia el hielo");
        Accion(2, 1); Accion(6, 1);
        Comprobar(gm.Ganado && gm.Mojadas == 27 && gm.TotalFertil == 27 && gm.CubosRestantes == 0, "se gana con dos cubos congelados bien colocados");
    }

    void CampanaInvierno()
    {
        Vector2Int[][] soluciones =
        {
            new[] { V(1, 1), V(5, 1) },
            new[] { V(1, 2), V(5, 2) },
            new[] { V(1, 1), V(6, 2), V(2, 3) },
            new[] { V(1, 2), V(4, 2), V(7, 2) },
            new[] { V(2, 2), V(6, 2), V(2, 4), V(6, 4) },
            new[] { V(3, 2), V(9, 2), V(2, 3), V(7, 3) },
            new[] { V(2, 1), V(3, 2), V(8, 2), V(2, 4), V(7, 5) },
            new[] { V(2, 1), V(5, 2), V(10, 2), V(5, 4), V(10, 4), V(2, 5) },
            new[] { V(2, 1), V(6, 2), V(10, 2), V(2, 4), V(5, 5), V(9, 5), V(11, 5) },
            new[] { V(1, 1), V(12, 1), V(4, 2), V(8, 2), V(2, 4), V(3, 5), V(12, 5), V(7, 6) },
        };
        for (int i = 0; i < soluciones.Length; i++)
        {
            var d = Levels.Todos[Levels.PrimerNivel(Levels.Invierno) + i];
            Comprobar(!Tiene(d.filas, 'A') && !Tiene(d.filas, 'M'), "invierno sin tierra árida ni muros: " + d.nombre);
            Resolver(d, soluciones[i]);
            Comprobar(gm.CubosCongelados && !gm.PuedeDeshacer, "hielo permanente en " + d.nombre);
        }
    }

    static void Supervivencia()
    {
        int[] primaveras = { 1, 2, 3, 5, 6, 9, 13 };
        int[] veranos = { 4, 8, 12, 16 };
        int[] otonos = { 7, 11, 15, 19 };
        int[] inviernos = { 10, 14, 18, 22 };
        foreach (int semilla in new[] { 17, 42, 99 })
        {
            foreach (int ronda in primaveras)
            {
                var p = GeneradorPuzles.Generar(ronda, semilla);
                Comprobar(p.mundo == Levels.Primavera && !Tiene(p.filas, 'A') && !Tiene(p.filas, 'M'), "primavera en supervivencia: " + ronda);
            }
            foreach (int ronda in veranos)
            {
                var p = GeneradorPuzles.Generar(ronda, semilla);
                Comprobar(p.mundo == Levels.Verano && p.cubos >= 2 && p.tiempo > 0 && Tiene(p.filas, 'A') && !Tiene(p.filas, 'M'), "verano sin muros en supervivencia: " + ronda);
            }
            foreach (int ronda in otonos)
            {
                var p = GeneradorPuzles.Generar(ronda, semilla);
                Comprobar(p.mundo == Levels.Otono && Tiene(p.filas, 'M') && !Tiene(p.filas, 'A'), "otoño conserva muros en supervivencia: " + ronda);
            }
            foreach (int ronda in inviernos)
            {
                var p = GeneradorPuzles.Generar(ronda, semilla);
                Comprobar(p.mundo == Levels.Invierno && p.cubos >= 2 && p.tiempo > 0 && !Tiene(p.filas, 'A') && !Tiene(p.filas, 'M'), "invierno sin árida ni muros en supervivencia: " + ronda);
            }
        }
    }
}
