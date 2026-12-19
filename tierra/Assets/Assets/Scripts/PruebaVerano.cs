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
        bool correcto = false;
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
            AjustesYAudio();
            OrdenYMigracion();
            AtajoDesbloqueo();
            CandadosSelector();
            CampanaPrimavera();
            VeranoIntegracion();
            CampanaVerano();
            Debug.Log("VERANO_TEST_OK 20");
            CampanaOtono();
            InviernoIntegracion();
            CampanaInvierno();
            ExtraIntegracion();
            CampanaExtra();
            Supervivencia();
            TableroEspectador();
            PuntuacionMultijugador();
            Debug.Log("MUNDOS_TEST_OK 90");
            correcto = true;
        }
        catch (Exception e)
        {
            while (e.InnerException != null) e = e.InnerException;
            Debug.LogError("MUNDOS_TEST_FAIL " + e.GetType().Name + ": " + e.Message);
        }
        if (correcto) gm.GetComponent<Interfaz>().CerrarJuego();
        else Application.Quit();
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
        Comprobar(Levels.Mundos.Length == 5 && Levels.Mundos[Levels.Primavera].nombre == "Primavera" &&
            Levels.Mundos[Levels.Verano].nombre == "Verano" && Levels.Mundos[Levels.Verano].verano &&
            Levels.Mundos[Levels.Otono].nombre == "Otoño" && Levels.Mundos[Levels.Otono].otono &&
            Levels.Mundos[Levels.Invierno].nombre == "Invierno" && Levels.Mundos[Levels.Invierno].invierno &&
            Levels.Mundos[Levels.Extra].nombre == "Extra" && Levels.Mundos[Levels.Extra].extra && Levels.Mundos[Levels.Extra].invierno, "orden y mecánicas de los cinco mundos");
        Comprobar(Levels.Todos.Length == 90 && Levels.NivelesEnMundo(Levels.Primavera) == 20 && Levels.NivelesEnMundo(Levels.Verano) == 20 &&
            Levels.NivelesEnMundo(Levels.Otono) == 20 && Levels.NivelesEnMundo(Levels.Invierno) == 20 && Levels.NivelesEnMundo(Levels.Extra) == 10, "niveles de los cinco mundos");
        Comprobar(Levels.PrimerNivel(Levels.Verano) == 20 && Levels.PrimerNivel(Levels.Otono) == 40 && Levels.PrimerNivel(Levels.Invierno) == 60 && Levels.PrimerNivel(Levels.Extra) == 80 &&
            Levels.EsUltimoDeMundo(19) && Levels.EsUltimoDeMundo(39) && Levels.EsUltimoDeMundo(59) && Levels.EsUltimoDeMundo(79) && Levels.EsUltimoDeMundo(89) && !Levels.EsUltimoDeMundo(29), "progresión entre mundos");
        Comprobar(Levels.NumeroEnMundo(20) == 1 && Levels.NumeroEnMundo(39) == 20 && Levels.NumeroEnMundo(40) == 1 && Levels.NumeroEnMundo(59) == 20 &&
            Levels.NumeroEnMundo(60) == 1 && Levels.NumeroEnMundo(79) == 20 && Levels.NumeroEnMundo(80) == 1 && Levels.NumeroEnMundo(89) == 10, "numeración dentro de cada mundo");
        Comprobar(Levels.IndiceDesdeOrdenAnterior(0) == 0 && Levels.IndiceDesdeOrdenAnterior(19) == 19 && Levels.IndiceDesdeOrdenAnterior(20) == 40 &&
            Levels.IndiceDesdeOrdenAnterior(29) == 49 && Levels.IndiceDesdeOrdenAnterior(30) == 20 && Levels.IndiceDesdeOrdenAnterior(39) == 29, "mapeo del guardado de 40 niveles");
        Comprobar(Levels.IndiceDesdeCampanaAnterior(29) == 29 && Levels.IndiceDesdeCampanaAnterior(30) == 40 && Levels.IndiceDesdeCampanaAnterior(39) == 49 &&
            Levels.IndiceDesdeCampanaAnterior(40) == 60 && Levels.IndiceDesdeCampanaAnterior(49) == 69, "mapeo del guardado de 50 niveles");
        Comprobar(!gm.NivelDesbloqueado(-1) && !gm.NivelDesbloqueado(90), "índices fuera de campaña");
        foreach (var d in Levels.Todos)
            if (d.mundo == Levels.Otono) Comprobar(Tiene(d.filas, 'M'), "otoño conserva los muros: " + d.nombre);

        const string orden = "PuzleCultivos_OrdenMundos";
        int[] hechos = new int[Levels.Todos.Length];
        for (int i = 0; i < hechos.Length; i++) hechos[i] = PlayerPrefs.HasKey(GameManager.ClaveHecho + i) ? PlayerPrefs.GetInt(GameManager.ClaveHecho + i, 0) : -1;
        int anteriorMax = PlayerPrefs.GetInt(GameManager.ClaveMax, 0), anteriorNivel = PlayerPrefs.GetInt(GameManager.ClaveNivel, 0);
        bool teniaMax = PlayerPrefs.HasKey(GameManager.ClaveMax), teniaNivel = PlayerPrefs.HasKey(GameManager.ClaveNivel);
        int anteriorOrden = PlayerPrefs.GetInt(orden, 0); bool teniaOrden = PlayerPrefs.HasKey(orden);
        int anteriorDesbloqueo = PlayerPrefs.GetInt(GameManager.ClaveDesbloqueo, 0); bool teniaDesbloqueo = PlayerPrefs.HasKey(GameManager.ClaveDesbloqueo);
        var migrar = typeof(GameManager).GetMethod("MigrarProgreso", BindingFlags.Static | BindingFlags.NonPublic);
        Action limpiar = () => { for (int i = 0; i < hechos.Length; i++) PlayerPrefs.DeleteKey(GameManager.ClaveHecho + i); };
        try
        {
            limpiar();
            for (int i = 0; i < 20; i++) PlayerPrefs.SetInt(GameManager.ClaveHecho + i, 1);
            for (int i = 20; i <= 22; i++) PlayerPrefs.SetInt(GameManager.ClaveHecho + i, 1); // otoño antiguo
            PlayerPrefs.SetInt(GameManager.ClaveHecho + 30, 1); // primer verano antiguo
            PlayerPrefs.SetInt(GameManager.ClaveMax, 31);
            PlayerPrefs.SetInt(GameManager.ClaveNivel, 21);
            PlayerPrefs.DeleteKey(orden);
            migrar.Invoke(null, null);
            Comprobar(gm.NivelCompletado(20) && gm.NivelCompletado(40) && gm.NivelCompletado(41) && gm.NivelCompletado(42) && !gm.NivelCompletado(30), "se conservan los niveles de 40 por mundo sin dejar IDs fantasma");
            Comprobar(PlayerPrefs.GetInt(GameManager.ClaveMax, 0) == 21 && PlayerPrefs.GetInt(GameManager.ClaveNivel, 0) == 21, "el orden antiguo no salta verano al cargar el guardado");
            Comprobar(gm.NivelDesbloqueado(20) && gm.NivelDesbloqueado(21) && !gm.NivelDesbloqueado(22) && !gm.NivelDesbloqueado(40), "otoño no se desbloquea antes de completar verano");
            Comprobar(PlayerPrefs.GetInt(orden, 0) == 2, "la migración de 40 se marca como hecha");

            limpiar();
            for (int i = 0; i < 50; i++) PlayerPrefs.SetInt(GameManager.ClaveHecho + i, 1);
            PlayerPrefs.SetInt(GameManager.ClaveMax, 49);
            PlayerPrefs.SetInt(GameManager.ClaveNivel, 45);
            PlayerPrefs.SetInt(orden, 1);
            migrar.Invoke(null, null);
            for (int i = 0; i < 30; i++) Comprobar(gm.NivelCompletado(i), "se conserva primavera/verano de 50: " + i);
            for (int i = 40; i < 50; i++) Comprobar(gm.NivelCompletado(i), "se conserva otoño de 50: " + i);
            for (int i = 60; i < 70; i++) Comprobar(gm.NivelCompletado(i), "se conserva invierno de 50: " + i);
            for (int i = 30; i < 40; i++) Comprobar(!gm.NivelCompletado(i), "los nuevos de verano no aparecen completados: " + i);
            for (int i = 50; i < 60; i++) Comprobar(!gm.NivelCompletado(i), "los nuevos de otoño no aparecen completados: " + i);
            Comprobar(PlayerPrefs.GetInt(GameManager.ClaveMax, 0) == 30 && PlayerPrefs.GetInt(GameManager.ClaveNivel, 0) == 30, "se empieza por los nuevos niveles antes de avanzar al siguiente mundo");
            Comprobar(gm.NivelDesbloqueado(30) && !gm.NivelDesbloqueado(40) && !gm.NivelDesbloqueado(60) && !gm.NivelDesbloqueado(80), "los mundos nuevos no se saltan en el guardado de 50");
            Comprobar(PlayerPrefs.GetInt(orden, 0) == 2, "la migración de 50 se marca como hecha");

            limpiar();
            for (int i = 0; i < 23; i++) PlayerPrefs.SetInt(GameManager.ClaveHecho + i, 1);
            PlayerPrefs.SetInt(GameManager.ClaveMax, 23);
            PlayerPrefs.SetInt(GameManager.ClaveNivel, 22);
            PlayerPrefs.SetInt(orden, 1);
            migrar.Invoke(null, null);
            Comprobar(PlayerPrefs.GetInt(GameManager.ClaveMax, 0) == 23 && PlayerPrefs.GetInt(GameManager.ClaveNivel, 0) == 22 && !gm.NivelDesbloqueado(24), "se conserva un guardado parcial de 50");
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
            if (teniaDesbloqueo) PlayerPrefs.SetInt(GameManager.ClaveDesbloqueo, anteriorDesbloqueo); else PlayerPrefs.DeleteKey(GameManager.ClaveDesbloqueo);
            PlayerPrefs.Save();
        }
    }

    void AtajoDesbloqueo()
    {
        var ui = gm.GetComponent<Interfaz>();
        const BindingFlags privado = BindingFlags.Instance | BindingFlags.NonPublic;
        var teclado = typeof(Interfaz).GetMethod("Teclado", privado);
        var selector = typeof(Interfaz).GetField("selector", privado);
        var mundoSelector = typeof(Interfaz).GetField("mundoSelector", privado);
        var abrirSelector = typeof(Interfaz).GetMethod("AbrirSelector", privado);
        var desdeMenu = typeof(Interfaz).GetMethod("AbrirNivelesDesdeMenu", privado);
        var cerrarSelector = typeof(Interfaz).GetMethod("CerrarSelector", privado);
        var migrar = typeof(GameManager).GetMethod("MigrarProgreso", BindingFlags.Static | BindingFlags.NonPublic);
        Comprobar(ui != null && teclado != null && selector != null && mundoSelector != null && abrirSelector != null && desdeMenu != null && cerrarSelector != null && migrar != null, "selector y atajo disponibles");
        Comprobar(typeof(Interfaz).GetMethod("CerrarJuego") != null, "el menú tiene una salida real del juego");
        int max = PlayerPrefs.GetInt(GameManager.ClaveMax, 0), nivel = PlayerPrefs.GetInt(GameManager.ClaveNivel, 0);
        bool teniaMax = PlayerPrefs.HasKey(GameManager.ClaveMax), teniaNivel = PlayerPrefs.HasKey(GameManager.ClaveNivel);
        int desbloqueo = PlayerPrefs.GetInt(GameManager.ClaveDesbloqueo, 0); bool teniaDesbloqueo = PlayerPrefs.HasKey(GameManager.ClaveDesbloqueo);
        const string orden = "PuzleCultivos_OrdenMundos";
        int version = PlayerPrefs.GetInt(orden, 0); bool teniaVersion = PlayerPrefs.HasKey(orden);
        int nivelActual = gm.NivelActual;
        int[] hechos = new int[Levels.Todos.Length];
        for (int i = 0; i < hechos.Length; i++) hechos[i] = PlayerPrefs.HasKey(GameManager.ClaveHecho + i) ? PlayerPrefs.GetInt(GameManager.ClaveHecho + i, 0) : -1;
        int control = GUIUtility.keyboardControl;
        Action limpiar = () => { for (int i = 0; i < hechos.Length; i++) PlayerPrefs.DeleteKey(GameManager.ClaveHecho + i); };
        Action<KeyCode, char> tecla = (codigo, caracter) => teclado.Invoke(ui, new object[] { new Event { type = EventType.KeyDown, keyCode = codigo, character = caracter } });
        try
        {
            limpiar();
            PlayerPrefs.SetInt(GameManager.ClaveMax, 0);
            PlayerPrefs.SetInt(GameManager.ClaveNivel, 0);
            PlayerPrefs.SetInt(GameManager.ClaveDesbloqueo, 0);
            PlayerPrefs.SetInt(orden, 2);
            GUIUtility.keyboardControl = 0;
            ui.AbrirMenu();
            Comprobar(ui.Modal && !gm.NivelDesbloqueado(89), "el extra empieza bloqueado y el menú es modal");
            tecla(KeyCode.BackQuote, 'º');
            for (int i = 0; i < Levels.Todos.Length; i++) Comprobar(gm.NivelDesbloqueado(i) && !gm.NivelCompletado(i), "el atajo desbloquea sin completar: " + i);
            Comprobar(gm.DesbloqueoActivo && PlayerPrefs.GetInt(GameManager.ClaveMax, 0) == 0 && PlayerPrefs.GetInt(GameManager.ClaveDesbloqueo, 0) == 1, "el atajo guarda el modo sin tocar el progreso real");
            migrar.Invoke(null, null);
            Comprobar(gm.DesbloqueoActivo && PlayerPrefs.GetInt(GameManager.ClaveMax, 0) == 0, "la migración no revierte el modo ni cambia el progreso");
            desdeMenu.Invoke(ui, null);
            Comprobar((bool)selector.GetValue(ui) && (int)mundoSelector.GetValue(ui) == gm.MundoActual, "el botón Niveles abre el selector desde el menú");
            tecla(KeyCode.BackQuote, 'º');
            Comprobar(!gm.DesbloqueoActivo && !gm.NivelDesbloqueado(1) && !gm.NivelDesbloqueado(89), "el atajo vuelve a bloquear desde el selector");
            tecla(KeyCode.None, 'º');
            Comprobar(gm.NivelDesbloqueado(89), "el carácter º funciona en el selector aunque KeyCode sea None");
            GUIUtility.keyboardControl = 7;
            tecla(KeyCode.None, 'ª');
            Comprobar(!gm.NivelDesbloqueado(89), "la tecla con Shift vuelve a bloquear incluso con foco de texto");
            GUIUtility.keyboardControl = 0;
            tecla(KeyCode.Alpha1, '1');
            Comprobar(!gm.NivelDesbloqueado(89), "el 1 no activa el atajo");
            cerrarSelector.Invoke(ui, null);
            Comprobar(!(bool)selector.GetValue(ui) && ui.Modal, "cerrar el selector del menú vuelve al menú");

            for (int i = 0; i < 3; i++) PlayerPrefs.SetInt(GameManager.ClaveHecho + i, 1);
            PlayerPrefs.SetInt(GameManager.ClaveMax, 3);
            PlayerPrefs.SetInt(GameManager.ClaveNivel, 2);
            gm.DesbloquearTodos();
            PlayerPrefs.SetInt(GameManager.ClaveNivel, 89);
            Comprobar(gm.NivelParaContinuar() == 89, "el nivel guardado es accesible mientras el modo está activo");
            tecla(KeyCode.BackQuote, 'º');
            Comprobar(!gm.DesbloqueoActivo && PlayerPrefs.GetInt(GameManager.ClaveMax, 0) == 3 && gm.NivelDesbloqueado(3) && !gm.NivelDesbloqueado(4) && !gm.NivelDesbloqueado(89), "bloquear restaura exactamente el progreso previo");
            for (int i = 0; i < 3; i++) Comprobar(gm.NivelCompletado(i), "las victorias reales no se borran: " + i);
            Comprobar(PlayerPrefs.GetInt(GameManager.ClaveNivel, 0) == 3 && gm.NivelParaContinuar() == 3, "no se continúa en un nivel que volvió a bloquearse");

            limpiar();
            PlayerPrefs.SetInt(GameManager.ClaveHecho + 0, 1);
            PlayerPrefs.SetInt(GameManager.ClaveHecho + 1, 1);
            PlayerPrefs.SetInt(GameManager.ClaveHecho + 88, 1);
            PlayerPrefs.SetInt(GameManager.ClaveMax, 89);
            PlayerPrefs.SetInt(GameManager.ClaveNivel, 89);
            PlayerPrefs.DeleteKey(GameManager.ClaveDesbloqueo);
            migrar.Invoke(null, null);
            Comprobar(gm.DesbloqueoActivo && PlayerPrefs.GetInt(GameManager.ClaveMax, 0) == 2 && gm.NivelDesbloqueado(89), "el desbloqueo antiguo se convierte en modo reversible sin perder victorias");
            gm.AlternarDesbloqueo();
            Comprobar(!gm.DesbloqueoActivo && !gm.NivelDesbloqueado(89) && gm.NivelDesbloqueado(2) && !gm.NivelDesbloqueado(3), "el guardado antiguo también se puede volver a bloquear");
            for (int i = 0; i < 89; i++) PlayerPrefs.SetInt(GameManager.ClaveHecho + i, 1);
            PlayerPrefs.SetInt(GameManager.ClaveMax, 89);
            PlayerPrefs.DeleteKey(GameManager.ClaveDesbloqueo);
            migrar.Invoke(null, null);
            Comprobar(!gm.DesbloqueoActivo && gm.NivelDesbloqueado(89) && !gm.NivelCompletado(89), "un 89 alcanzado de verdad no se confunde con el atajo antiguo");

            limpiar();
            PlayerPrefs.SetInt(GameManager.ClaveMax, 0);
            PlayerPrefs.SetInt(GameManager.ClaveNivel, 0);
            PlayerPrefs.SetInt(GameManager.ClaveDesbloqueo, 0);
            gm.CargarNivel(0, true);
            gm.AlternarDesbloqueo();
            Accion(4, 3); Accion(2, 2);
            Comprobar(gm.Ganado && gm.NivelCompletado(0) && PlayerPrefs.GetInt(GameManager.ClaveMax, 0) == 1, "una victoria real durante el desbloqueo conserva el progreso");
            gm.CargarNivel(2, true);
            Accion(0, 3); Accion(5, 3); Accion(3, 2);
            Comprobar(gm.Ganado && gm.NivelCompletado(2) && PlayerPrefs.GetInt(GameManager.ClaveMax, 0) == 1, "saltar con el modo no abre el resto de la campaña");
            gm.AlternarDesbloqueo();
            Comprobar(gm.NivelDesbloqueado(1) && gm.NivelDesbloqueado(2) && !gm.NivelDesbloqueado(3), "una victoria aislada sigue disponible en su mundo sin abrir niveles posteriores");
            gm.CargarNivel(1, true);
            Accion(1, 3); Accion(5, 3); Accion(3, 2);
            Comprobar(gm.Ganado && gm.NivelCompletado(1) && PlayerPrefs.GetInt(GameManager.ClaveMax, 0) == 3, "las victorias reales conectadas avanzan el progreso al volver al orden");
        }
        finally
        {
            for (int i = 0; i < hechos.Length; i++)
            {
                if (hechos[i] < 0) PlayerPrefs.DeleteKey(GameManager.ClaveHecho + i);
                else PlayerPrefs.SetInt(GameManager.ClaveHecho + i, hechos[i]);
            }
            if (teniaMax) PlayerPrefs.SetInt(GameManager.ClaveMax, max); else PlayerPrefs.DeleteKey(GameManager.ClaveMax);
            if (teniaNivel) PlayerPrefs.SetInt(GameManager.ClaveNivel, nivel); else PlayerPrefs.DeleteKey(GameManager.ClaveNivel);
            if (teniaDesbloqueo) PlayerPrefs.SetInt(GameManager.ClaveDesbloqueo, desbloqueo); else PlayerPrefs.DeleteKey(GameManager.ClaveDesbloqueo);
            if (teniaVersion) PlayerPrefs.SetInt(orden, version); else PlayerPrefs.DeleteKey(orden);
            gm.CargarNivel(nivelActual, true);
            if (teniaNivel) PlayerPrefs.SetInt(GameManager.ClaveNivel, nivel); else PlayerPrefs.DeleteKey(GameManager.ClaveNivel);
            PlayerPrefs.Save();
            GUIUtility.keyboardControl = control;
            ui.AbrirMenu();
        }
    }

    void CandadosSelector()
    {
        const BindingFlags estatico = BindingFlags.Static | BindingFlags.NonPublic;
        var zonaMundo = typeof(Interfaz).GetMethod("ZonaCandadoMundo", estatico);
        var zonaNivel = typeof(Interfaz).GetMethod("ZonaCandadoNivel", estatico);
        Comprobar(zonaMundo != null && zonaNivel != null, "el selector calcula zonas visibles para los candados");
        Rect tab = new Rect(0f, 0f, 47f, 36f);
        Rect mundo = (Rect)zonaMundo.Invoke(null, new object[] { tab, 36f, 1f });
        Comprobar(mundo.width >= 24f && mundo.height >= 24f && mundo.xMin >= tab.xMin && mundo.xMax <= tab.xMax && mundo.yMin >= tab.yMin && mundo.yMax <= tab.yMax, "el candado del mundo es grande y cabe en su pestaña");
        Comprobar(tab.xMax - mundo.xMax - 36f * 0.07f >= 17f, "el candado del mundo no tapa la abreviatura");
        Rect tabAncha = new Rect(0f, 0f, 98f, 36f);
        Rect mundoEscalado = (Rect)zonaMundo.Invoke(null, new object[] { tabAncha, 36f, 0.89f });
        Comprobar(mundoEscalado.width * 0.89f >= 23.9f && tabAncha.xMax - mundoEscalado.xMax > 50f, "el candado conserva el tamaño en pantallas pequeñas sin tapar el nombre");
        Rect celda = new Rect(0f, 0f, 45f, 45f);
        Rect nivel = (Rect)zonaNivel.Invoke(null, new object[] { celda, 1f });
        Comprobar(nivel.width >= 24f && Mathf.Approximately(nivel.center.x, celda.center.x) && Mathf.Approximately(nivel.center.y, celda.center.y), "el candado del nivel es grande y está centrado");
        Rect nivelEscalado = (Rect)zonaNivel.Invoke(null, new object[] { celda, 0.75f });
        Comprobar(nivelEscalado.width * 0.75f >= 23.9f && nivelEscalado.width < celda.width, "el candado del nivel conserva el tamaño al reducir el panel");
        var ico = SpriteFactory.IcoCandado;
        Comprobar(ico != null && ico.width == 64 && ico.GetPixel(20, 22).a > 0.8f && ico.GetPixel(32, 50).a > 0.8f && ico.GetPixel(32, 24).a < 0.2f, "el candado tiene cuerpo, arco y una cerradura visibles");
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
        int calculado = GeneradorPuzles.CubosMinimos(d.filas);
        // El solver de supervivencia tiene un límite de nodos: en mapas grandes sin árida
        // puede devolver una cota superior. El mínimo exacto de todos se verifica en Python.
        Comprobar(calculado >= d.cubos && (!Tiene(d.filas, 'A') || calculado == d.cubos), "mínimo de " + d.nombre + ": " + calculado + " (esperado " + d.cubos + ")");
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
            new[] { V(2, 1), V(7, 1), V(10, 1), V(10, 2), V(2, 4), V(7, 4), V(10, 4), V(10, 5) },
            new[] { V(2, 0), V(7, 1), V(0, 2), V(11, 2), V(8, 3), V(2, 5), V(5, 5), V(10, 5) },
            new[] { V(2, 1), V(7, 2), V(9, 2), V(3, 3), V(12, 3), V(1, 5), V(4, 5), V(7, 5), V(11, 5) },
            new[] { V(6, 1), V(11, 1), V(1, 2), V(9, 3), V(4, 5), V(2, 6), V(6, 6), V(10, 6), V(11, 6) },
            new[] { V(12, 1), V(2, 2), V(6, 2), V(7, 2), V(3, 5), V(6, 6), V(12, 6), V(2, 7), V(8, 7), V(14, 7) },
            new[] { V(2, 1), V(9, 1), V(2, 2), V(7, 2), V(12, 2), V(11, 6), V(2, 7), V(5, 7), V(8, 7), V(12, 7) },
            new[] { V(11, 0), V(7, 1), V(2, 2), V(7, 2), V(2, 3), V(12, 3), V(7, 6), V(2, 7), V(3, 7), V(7, 7), V(12, 7) },
            new[] { V(2, 2), V(3, 2), V(8, 2), V(9, 2), V(13, 2), V(3, 5), V(2, 7), V(6, 7), V(8, 7), V(11, 7), V(13, 7) },
            new[] { V(3, 1), V(2, 2), V(8, 2), V(12, 2), V(14, 2), V(3, 4), V(8, 7), V(12, 7), V(2, 8), V(3, 8), V(7, 8), V(13, 8) },
            new[] { V(7, 1), V(2, 2), V(12, 2), V(2, 3), V(7, 3), V(13, 3), V(8, 4), V(13, 7), V(2, 8), V(3, 8), V(7, 8), V(12, 8) },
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
        Comprobar(Tema.Nieve && Tema.Cesped == SpriteFactory.CespedInvierno && Tema.CultivoFinal == SpriteFactory.CultivoInvierno && Tema.AguaCongelada == SpriteFactory.Hielo, "invierno conserva la nieve y sus gráficos");
        ComprobarParticulasFondo(SpriteFactory.Copo);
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
            new[] { V(13, 1), V(2, 2), V(5, 2), V(8, 2), V(5, 5), V(2, 6), V(8, 6), V(12, 6) },
            new[] { V(2, 2), V(6, 2), V(9, 2), V(13, 2), V(2, 6), V(5, 6), V(8, 6), V(13, 6) },
            new[] { V(1, 1), V(7, 2), V(10, 2), V(14, 2), V(2, 5), V(6, 7), V(8, 7), V(13, 7), V(1, 8) },
            new[] { V(2, 2), V(6, 2), V(9, 2), V(14, 2), V(14, 4), V(2, 7), V(7, 7), V(8, 7), V(13, 7) },
            new[] { V(12, 1), V(2, 2), V(7, 2), V(3, 3), V(13, 3), V(7, 4), V(9, 6), V(2, 8), V(13, 8), V(7, 9) },
            new[] { V(14, 1), V(2, 2), V(9, 2), V(7, 3), V(2, 4), V(11, 4), V(15, 5), V(2, 8), V(7, 8), V(12, 9) },
            new[] { V(1, 2), V(6, 2), V(9, 2), V(13, 2), V(8, 3), V(2, 5), V(13, 5), V(1, 6), V(3, 8), V(8, 8), V(13, 8) },
            new[] { V(2, 2), V(7, 2), V(9, 2), V(14, 2), V(8, 4), V(14, 4), V(2, 5), V(2, 8), V(7, 8), V(9, 8), V(14, 8) },
            new[] { V(2, 1), V(6, 2), V(8, 2), V(14, 2), V(4, 4), V(8, 4), V(13, 4), V(2, 5), V(2, 8), V(6, 8), V(8, 8), V(13, 8) },
            new[] { V(2, 2), V(4, 2), V(9, 2), V(14, 2), V(7, 4), V(3, 6), V(14, 6), V(9, 7), V(1, 9), V(6, 9), V(9, 9), V(14, 9) },
        };
        for (int i = 0; i < soluciones.Length; i++)
        {
            var d = Levels.Todos[Levels.PrimerNivel(Levels.Invierno) + i];
            Comprobar(!Tiene(d.filas, 'A') && !Tiene(d.filas, 'M'), "invierno sin tierra árida ni muros: " + d.nombre);
            Resolver(d, soluciones[i]);
            Comprobar(gm.CubosCongelados && !gm.PuedeDeshacer, "hielo permanente en " + d.nombre);
        }
    }

    void ExtraIntegracion()
    {
        var guion = typeof(Interfaz).GetMethod("GuionExtra", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
        var tipoGuion = guion.GetType();
        var cubos = (Vector2Int[])tipoGuion.GetField("cubos").GetValue(guion);
        var mapa = (string[])tipoGuion.GetField("mapa").GetValue(guion);
        var tiempoMojado = tipoGuion.GetMethod("TiempoMojado");
        var fuentes = tipoGuion.GetMethod("Fuentes");
        Comprobar(cubos.Length == 2 && cubos[0] == V(1, 0) && cubos[1] == V(4, 1), "el tutorial extra usa cubos a ambos lados del muro");
        for (int y = 0; y < mapa.Length; y++)
            for (int x = 0; x < mapa[y].Length; x++)
                if (mapa[y][x] == '.' || mapa[y][x] == 'A')
                    Comprobar((float)tiempoMojado.Invoke(guion, new object[] { x, mapa.Length - 1 - y }) < 8.3f, "el tutorial extra moja toda la tierra");
        Comprobar((int)fuentes.Invoke(guion, new object[] { 2, 0, 8.3f }) == 2, "el tutorial extra moja la tierra árida con dos fuentes");

        var d = new LevelData { mundo = Levels.Extra, cubos = 2, filas = new[] { ".......", "..M....", "..A...#" } };
        gm.CargarPuzle(d);
        Comprobar(gm.CubosCongelados && Tema.Extra && Tema.Invierno && !Tema.Nieve && !gm.PuedeDeshacer, "el extra activa el hielo sin la estética de nieve");
        Comprobar(Tema.Cesped == SpriteFactory.CespedExtra && Tema.Cesped != SpriteFactory.CespedInvierno && Tema.Hierba == SpriteFactory.HierbaExtra && Tema.Hierba != SpriteFactory.HierbaInvierno, "extra tiene césped e hierba propios");
        Comprobar(Tema.Rocas == SpriteFactory.RocaExtra && Tema.Rocas[0] != SpriteFactory.RocaInvierno[0] && Tema.Adornos == SpriteFactory.AdornosExtra && Array.IndexOf(Tema.Adornos, SpriteFactory.Copo) < 0, "las rocas y adornos de extra no son los de nieve");
        Comprobar(Tema.CultivoFinal == SpriteFactory.CultivoExtra && Tema.CultivoFinal != SpriteFactory.CultivoInvierno && Tema.AguaCongelada == SpriteFactory.HieloExtra && Tema.AguaCongelada != SpriteFactory.Hielo, "extra tiene cultivo y cubos congelados propios");
        ComprobarParticulasFondo(SpriteFactory.BrilloExtra);
        Accion(1, 0);
        Comprobar(!gm.Ganado && gm.CubosRestantes == 1 && gm.Mojadas == 7 && gm.CubosQueRiegan(2, 0) == 1 && gm.CubosQueRiegan(3, 2) == 0,
            "el extra combina tierra normal, árida y muro bloqueante");
        Quitar(1, 0); Accion(1, 0); Pulsar(1, 0, 0); Pulsar(1, 0, 1); Pulsar(1, 0, 0, true); gm.Deshacer();
        Comprobar(gm.CubosRestantes == 1 && gm.Mojadas == 7 && gm.CubosQueRiegan(2, 0) == 1 && !gm.PuedeDeshacer, "el extra tampoco permite recoger ni deshacer el hielo");
        gm.Reiniciar();
        Comprobar(gm.CubosRestantes == 2 && gm.Mojadas == 0 && gm.CubosQueRiegan(2, 0) == 0, "reiniciar limpia el hielo en extra");
        Accion(1, 0); Accion(4, 1);
        Comprobar(gm.Ganado && gm.Mojadas == 19 && gm.TotalFertil == 19 && gm.CubosQueRiegan(2, 0) == 2 && gm.CubosQueRiegan(3, 2) == 1,
            "dos cubos distintos rodean el muro y mojan la tierra árida en extra");
        gm.CargarNivel(Levels.PrimerNivel(Levels.Extra), true);
        Accion(2, Levels.Todos[80].filas.Length - 2);
        gm.Reiniciar();
        Comprobar(gm.Modo == ModoJuego.Normal && gm.MundoActual == Levels.Extra && gm.CubosRestantes == Levels.Todos[80].cubos && gm.Mojadas == 0,
            "reiniciar también funciona en un nivel normal del extra");
    }

    void ComprobarParticulasFondo(Sprite esperado)
    {
        var fondo = typeof(GameManager).GetField("fondo", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(gm);
        var hojas = (System.Collections.IList)typeof(Fondo).GetField("hojas", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(fondo);
        Comprobar(hojas.Count == 16, "el fondo mantiene sus partículas al cambiar de mundo");
        foreach (var h in hojas)
        {
            var sr = (SpriteRenderer)h.GetType().GetField("sr").GetValue(h);
            Comprobar(sr.gameObject.activeSelf && sr.sprite == esperado, "las partículas del fondo corresponden al mundo actual");
        }
    }

    void CampanaPrimavera()
    {
        Vector2Int[][] soluciones =
        {
            new[] { V(4, 2), V(2, 3) },
            new[] { V(1, 2), V(5, 2), V(3, 3) },
            new[] { V(0, 2), V(5, 2), V(3, 3) },
            new[] { V(7, 0), V(1, 2), V(1, 4), V(6, 4) },
            new[] { V(2, 1), V(7, 1), V(2, 5), V(7, 6) },
            new[] { V(7, 1), V(2, 2), V(2, 6), V(7, 6) },
            new[] { V(7, 0), V(2, 2), V(2, 5), V(7, 5) },
            new[] { V(3, 1), V(7, 1), V(9, 4), V(2, 5), V(7, 6) },
            new[] { V(2, 2), V(9, 2), V(7, 4), V(2, 6), V(9, 6) },
            new[] { V(2, 2), V(6, 2), V(11, 2), V(2, 7), V(7, 7), V(10, 7) },
            new[] { V(2, 2), V(7, 2), V(12, 2), V(1, 7), V(6, 7), V(10, 7) },
            new[] { V(2, 2), V(8, 2), V(13, 2), V(6, 4), V(2, 7), V(11, 7), V(6, 9) },
            new[] { V(1, 2), V(6, 2), V(11, 2), V(2, 7), V(7, 7), V(12, 7) },
            new[] { V(6, 2), V(11, 2), V(1, 3), V(2, 7), V(7, 7), V(11, 7) },
            new[] { V(3, 0), V(8, 2), V(13, 2), V(2, 4), V(8, 4), V(13, 7), V(2, 9), V(8, 9), V(13, 9) },
            new[] { V(2, 1), V(12, 1), V(7, 2), V(2, 6), V(7, 6), V(12, 6), V(2, 10), V(7, 10), V(12, 10) },
            new[] { V(2, 1), V(7, 2), V(11, 2), V(2, 6), V(7, 6), V(11, 6), V(6, 9), V(1, 10), V(11, 11) },
            new[] { V(2, 1), V(7, 2), V(12, 2), V(2, 6), V(7, 7), V(12, 7), V(2, 9), V(12, 10), V(7, 11) },
            new[] { V(2, 2), V(7, 2), V(12, 2), V(7, 5), V(12, 5), V(2, 6), V(7, 9), V(12, 10), V(2, 11) },
            new[] { V(2, 0), V(7, 1), V(12, 1), V(2, 5), V(7, 5), V(12, 6), V(2, 10), V(7, 10), V(12, 10) },
        };
        for (int i = 0; i < soluciones.Length; i++) Resolver(Levels.Todos[Levels.PrimerNivel(Levels.Primavera) + i], soluciones[i]);
    }

    void CampanaOtono()
    {
        Vector2Int[][] soluciones =
        {
            new[] { V(3, 2), V(1, 3), V(5, 4) },
            new[] { V(0, 2), V(3, 2), V(4, 3) },
            new[] { V(5, 1), V(2, 3), V(4, 3), V(7, 4) },
            new[] { V(0, 2), V(4, 2), V(8, 2), V(1, 6), V(6, 6) },
            new[] { V(7, 0), V(2, 1), V(7, 4), V(2, 6), V(7, 7) },
            new[] { V(0, 1), V(4, 2), V(7, 2), V(2, 5), V(7, 7) },
            new[] { V(2, 0), V(7, 1), V(8, 3), V(7, 4), V(2, 5), V(4, 7) },
            new[] { V(2, 2), V(4, 2), V(9, 2), V(2, 6), V(7, 6), V(11, 6), V(8, 8) },
            new[] { V(10, 1), V(2, 2), V(5, 2), V(10, 6), V(0, 7), V(4, 7), V(9, 7) },
            new[] { V(11, 0), V(1, 2), V(6, 2), V(11, 2), V(2, 7), V(6, 7), V(11, 7) },
            new[] { V(7, 0), V(2, 2), V(6, 2), V(12, 2), V(2, 5), V(10, 5), V(5, 6) },
            new[] { V(2, 2), V(7, 2), V(10, 2), V(2, 4), V(2, 5), V(7, 6), V(12, 6), V(3, 8) },
            new[] { V(6, 0), V(0, 1), V(11, 2), V(5, 3), V(5, 5), V(10, 5), V(11, 5), V(2, 6) },
            new[] { V(0, 1), V(4, 1), V(6, 2), V(11, 2), V(3, 4), V(2, 6), V(7, 6), V(13, 6), V(11, 7) },
            new[] { V(12, 1), V(2, 2), V(7, 2), V(5, 4), V(10, 4), V(14, 5), V(2, 6), V(12, 6), V(8, 8) },
            new[] { V(10, 1), V(14, 1), V(1, 2), V(6, 2), V(6, 5), V(8, 5), V(13, 6), V(1, 7), V(10, 8), V(5, 9) },
            new[] { V(7, 1), V(0, 2), V(3, 2), V(10, 2), V(14, 2), V(5, 6), V(1, 7), V(6, 7), V(9, 7), V(13, 7) },
            new[] { V(10, 0), V(1, 1), V(5, 2), V(14, 2), V(2, 5), V(9, 5), V(13, 6), V(2, 7), V(7, 7), V(11, 8), V(14, 9) },
            new[] { V(5, 1), V(8, 1), V(2, 2), V(13, 2), V(9, 3), V(6, 4), V(1, 5), V(13, 6), V(7, 8), V(12, 8), V(2, 9) },
            new[] { V(9, 0), V(13, 0), V(2, 1), V(5, 2), V(7, 3), V(9, 4), V(13, 4), V(2, 5), V(7, 8), V(15, 8), V(2, 9), V(11, 9) },
        };
        for (int i = 0; i < soluciones.Length; i++) Resolver(Levels.Todos[Levels.PrimerNivel(Levels.Otono) + i], soluciones[i]);
    }

    void CampanaExtra()
    {
        Vector2Int[][] soluciones =
        {
            new[] { V(1, 0), V(0, 2), V(7, 2), V(12, 2), V(12, 3), V(1, 4), V(6, 4), V(7, 6), V(12, 6), V(2, 7), V(12, 7), V(4, 9), V(7, 9) },
            new[] { V(7, 0), V(0, 2), V(2, 2), V(6, 2), V(12, 2), V(11, 3), V(4, 6), V(13, 6), V(1, 7), V(7, 7), V(12, 7), V(3, 8), V(10, 8) },
            new[] { V(7, 1), V(3, 2), V(12, 2), V(8, 3), V(12, 3), V(8, 4), V(2, 5), V(1, 6), V(1, 8), V(3, 8), V(5, 8), V(10, 8), V(12, 8), V(4, 9) },
            new[] { V(1, 0), V(3, 0), V(5, 2), V(8, 2), V(13, 2), V(14, 2), V(10, 3), V(2, 4), V(0, 7), V(8, 7), V(14, 7), V(6, 8), V(11, 8), V(2, 9) },
            new[] { V(5, 0), V(0, 1), V(1, 2), V(6, 2), V(10, 2), V(15, 2), V(7, 3), V(13, 3), V(2, 5), V(7, 6), V(12, 7), V(8, 8), V(13, 8), V(0, 9), V(4, 9) },
            new[] { V(2, 0), V(14, 0), V(6, 1), V(0, 2), V(11, 2), V(15, 2), V(8, 3), V(13, 3), V(3, 5), V(11, 7), V(2, 8), V(5, 8), V(9, 8), V(13, 8), V(3, 10) },
            new[] { V(9, 0), V(16, 1), V(2, 2), V(7, 2), V(12, 2), V(14, 2), V(2, 3), V(4, 4), V(7, 6), V(9, 7), V(14, 7), V(15, 7), V(2, 8), V(9, 8), V(7, 10), V(14, 10) },
            new[] { V(5, 1), V(14, 1), V(1, 2), V(3, 2), V(10, 2), V(14, 2), V(7, 3), V(7, 4), V(12, 4), V(2, 6), V(1, 7), V(6, 9), V(8, 9), V(12, 9), V(14, 9), V(2, 11) },
            new[] { V(5, 0), V(2, 1), V(10, 1), V(14, 2), V(4, 3), V(9, 3), V(0, 4), V(5, 4), V(14, 4), V(8, 8), V(12, 8), V(1, 9), V(3, 9), V(8, 9), V(13, 9), V(15, 9), V(2, 11) },
            new[] { V(9, 0), V(0, 1), V(4, 2), V(12, 2), V(16, 2), V(7, 3), V(2, 4), V(8, 4), V(0, 5), V(9, 6), V(14, 6), V(14, 7), V(2, 9), V(7, 9), V(11, 9), V(2, 10), V(14, 11), V(15, 11) },
        };
        for (int i = 0; i < soluciones.Length; i++)
        {
            var d = Levels.Todos[Levels.PrimerNivel(Levels.Extra) + i];
            Comprobar(Tiene(d.filas, '.') && Tiene(d.filas, 'A') && Tiene(d.filas, 'M') && Tiene(d.filas, '#'), "mecánicas combinadas en " + d.nombre);
            Resolver(d, soluciones[i]);
            Comprobar(gm.CubosCongelados && !gm.PuedeDeshacer && Tema.Extra && Tema.Invierno && !Tema.Nieve, "hielo y tema propio de extra en " + d.nombre);
        }
    }

    void AjustesYAudio()
    {
        var ui = gm.GetComponent<Interfaz>();
        Comprobar(Application.productName == "L'horta" && Textos.NombreJuego == "L'horta", "nombre exacto del juego");
        Comprobar(Textos.Completo(), "traducciones completas de los 90 niveles y de la interfaz");
        var idioma = Ajustes.Idioma;
        float general = Ajustes.VolumenGeneral, musica = Ajustes.VolumenMusica, efectos = Ajustes.VolumenEfectos, escala = Ajustes.Escala;
        bool pantalla = Ajustes.PantallaCompleta;
        int resolucion = Ajustes.IndiceResolucion;
        var pistaAnterior = AudioJuego.I.PistaActual;
        var campoPantalla = typeof(Interfaz).GetField("pantalla", BindingFlags.Instance | BindingFlags.NonPublic);
        try
        {
            // El valor guardado por la versión anterior debe seguir seleccionando este idioma.
            PlayerPrefs.SetInt(Ajustes.ClaveIdioma, 1);
            Ajustes.Cargar();
            Comprobar(Ajustes.Idioma == Idioma.Valenciano, "idioma anterior conservado como valenciano");
            Comprobar(Textos.T("menu.settings") == "Configuració" && Textos.Mundo(Levels.Verano) == "Estiu" && Textos.Nivel(0) == "Primer reg" && Textos.Numero(1.5f) == "1,5", "valenciano inmediato");
            Comprobar(Textos.T("hint.first").Contains("poal") && Textos.T("msg.frozen").Contains("este poal") && Textos.Nivel(20).Contains("poal") && Textos.DescripcionMundo(Levels.Verano).Contains("poals"), "vocabulario valenciano en pistas, mensajes y niveles");
            var sup = gm.GetComponent<Supervivencia>();
            var fijar = typeof(Supervivencia).GetMethod("FijarError", BindingFlags.Instance | BindingFlags.NonPublic);
            var limpiar = typeof(Supervivencia).GetMethod("LimpiarError", BindingFlags.Instance | BindingFlags.NonPublic);
            if (fijar != null && limpiar != null) { fijar.Invoke(sup, new object[] { "online.badCode", new object[0] }); Comprobar(sup.Error == Textos.T("online.badCode"), "error LAN en valenciano"); }
            Ajustes.CambiarIdioma(Idioma.Ingles);
            if (fijar != null && limpiar != null) { Comprobar(sup.Error == Textos.T("online.badCode"), "error LAN actualizado al inglés"); limpiar.Invoke(sup, null); }
            Comprobar(Textos.T("menu.settings") == "Settings" && Textos.Mundo(Levels.Verano) == "Summer" && Textos.Nivel(0) == "First watering" && Textos.Numero(1.5f) == "1.5", "inglés inmediato");
            Ajustes.CambiarIdioma(Idioma.Espanol);
            Comprobar(Textos.T("menu.settings") == "Ajustes" && Textos.Mundo(Levels.Verano) == "Verano" && Textos.Nivel(0) == "Primer riego", "español predeterminado");
            Ajustes.CambiarIdioma(Idioma.Valenciano);
            Ajustes.CambiarVolumenGeneral(-1f); Ajustes.CambiarVolumenMusica(2f); Ajustes.CambiarVolumenEfectos(0.53f);
            Comprobar(Ajustes.VolumenGeneral == 0f && Ajustes.VolumenMusica == 1f && Mathf.Approximately(Ajustes.VolumenEfectos, 0.53f), "volúmenes independientes y limitados");
            Ajustes.CambiarVolumenGeneral(0.31f); Ajustes.CambiarVolumenMusica(0.42f); Ajustes.CambiarEscala(0.75f);
            Ajustes.CambiarPantallaCompleta(!pantalla);
            if (Ajustes.CantidadResoluciones > 1) Ajustes.CambiarResolucion(resolucion == 0 ? 1 : -1);
            int nuevaResolucion = Ajustes.IndiceResolucion;
            Ajustes.Guardar(); Ajustes.Cargar();
            Comprobar(Ajustes.Idioma == Idioma.Valenciano && Mathf.Approximately(Ajustes.VolumenGeneral, 0.31f) && Mathf.Approximately(Ajustes.VolumenMusica, 0.42f) && Mathf.Approximately(Ajustes.VolumenEfectos, 0.53f), "persistencia de idioma y volúmenes");
            Comprobar(Mathf.Approximately(Ajustes.Escala, 0.75f) && Ajustes.PantallaCompleta != pantalla && Ajustes.IndiceResolucion == nuevaResolucion, "persistencia de pantalla y resolución");
            Ajustes.Restablecer();
            Comprobar(Ajustes.Idioma == Idioma.Espanol && Ajustes.VolumenGeneral == Ajustes.GeneralInicial && Ajustes.VolumenMusica == Ajustes.MusicaInicial && Ajustes.VolumenEfectos == Ajustes.EfectosInicial && Ajustes.Escala == 1f, "restablecer los ajustes");
            ui.AbrirAjustes();
            Comprobar(campoPantalla != null && campoPantalla.GetValue(ui).ToString() == "Ajustes", "abrir ajustes");
            ui.CerrarAjustes();
            Comprobar(campoPantalla.GetValue(ui).ToString() != "Ajustes", "volver de ajustes");
            Comprobar(AudioJuego.I != null && gm.GetComponents<AudioSource>().Length >= 3, "fuentes de música y efectos");
            Comprobar(AudioJuego.ParaMundo(Levels.Primavera) == PistaMusica.Primavera && AudioJuego.ParaMundo(Levels.Verano) == PistaMusica.Verano && AudioJuego.ParaMundo(Levels.Otono) == PistaMusica.Otono && AudioJuego.ParaMundo(Levels.Invierno) == PistaMusica.Invierno && AudioJuego.ParaMundo(Levels.Extra) == PistaMusica.Extra, "música asignada a los cinco mundos");
            var huellas = new System.Collections.Generic.HashSet<long>();
            foreach (PistaMusica pista in Enum.GetValues(typeof(PistaMusica)))
            {
                AudioJuego.Musica(pista);
                Comprobar(AudioJuego.I.PistaActual == pista, "selección de pista " + pista);
                var clip = AudioJuego.CrearMusica(pista);
                Comprobar(clip != null && clip.channels == 1 && clip.frequency == AudioJuego.Frecuencia && clip.length > 10f, "clip de música " + pista);
                long firma = FirmaAudio(clip);
                Comprobar(firma != 0 && huellas.Add(firma), "música distinta: " + pista);
                Destroy(clip);
            }
            foreach (Sonido sonido in Enum.GetValues(typeof(Sonido)))
            {
                var clip = AudioJuego.CrearEfecto(sonido);
                Comprobar(clip != null && clip.length > 0.1f && FirmaAudio(clip) != 0, "efecto audible: " + sonido);
                Destroy(clip);
            }
        }
        finally
        {
            Ajustes.CambiarIdioma(idioma); Ajustes.CambiarVolumenGeneral(general); Ajustes.CambiarVolumenMusica(musica); Ajustes.CambiarVolumenEfectos(efectos);
            Ajustes.CambiarEscala(escala); Ajustes.CambiarPantallaCompleta(pantalla);
            Ajustes.CambiarResolucion(resolucion - Ajustes.IndiceResolucion);
            Ajustes.Guardar(); AudioJuego.Musica(pistaAnterior);
        }
        Debug.Log("AJUSTES_TEST_OK 3 idiomas, 7 pistas y 10 efectos");
    }

    void TableroEspectador()
    {
        Comprobar(global::Supervivencia.MaxJugadores == 20, "límite de 20 jugadores");
        gm.CargarPuzle(new LevelData { mundo = Levels.Verano, cubos = 2, filas = new[] { ".A.#.", "....." } });
        var celdas = new System.Collections.Generic.List<Vector2Int> { V(0, 0), V(0, 0), V(3, 1), V(99, 99) };
        gm.MostrarTableroAjeno(celdas, true);
        Comprobar(gm.CeldasConAgua() == "0:0" && gm.CubosRestantes == 1 && !gm.Ganado, "espectador ignora duplicados, rocas y coordenadas inválidas");
        celdas.Clear();
        gm.MostrarTableroAjeno(celdas, false);
        Comprobar(gm.CeldasConAgua() == "" && gm.CubosRestantes == 2 && !gm.Ganado, "espectador actualiza la retirada de agua sin ganar");
        var limpiar = typeof(Supervivencia).GetMethod("LimpiarCeldas", BindingFlags.Static | BindingFlags.NonPublic);
        Comprobar(limpiar != null && (string)limpiar.Invoke(null, new object[] { "0:0|x,1:2" }) == "0:0,1:2", "el mensaje de espectador no altera el protocolo");
        Comprobar(((string)limpiar.Invoke(null, new object[] { new string('1', 600) })).Length == 512, "el mensaje de espectador está limitado");
        gm.VolverModoNormal();
        Debug.Log("ESPECTADOR_TEST_OK");
    }

    void PuntuacionMultijugador()
    {
        float[] tiempos = { 30f, 30f, 30f, 60f, 60f, 60f, 90f, 90f, 90f, 120f };
        foreach (int semilla in new[] { 17, 4242, 99991 })
            for (int ronda = 1; ronda <= global::Supervivencia.TotalRondas; ronda++)
            {
                var p = GeneradorPuzles.GenerarOnline(ronda, semilla + ronda * 7919);
                int tramo = GeneradorPuzles.Tramo(ronda);
                bool mundoOk = tramo == 0 ? p.mundo == Levels.Primavera
                    : tramo == 1 ? (p.mundo == Levels.Verano || p.mundo == Levels.Otono)
                    : tramo == 2 ? (p.mundo == Levels.Verano || p.mundo == Levels.Otono || p.mundo == Levels.Invierno)
                    : p.mundo == Levels.Extra;
                string todo = string.Join("", p.filas);
                bool mecanicasOk = tramo < 3 || (todo.IndexOf('A') >= 0 && todo.IndexOf('M') >= 0 && todo.IndexOf('#') >= 0);
                Comprobar(p.tiempo == tiempos[ronda - 1] && mundoOk && mecanicasOk && p.cubos >= 2 &&
                          GeneradorPuzles.CubosMinimos(p.filas) == p.cubos,
                    "puzle online aleatorio de la ronda " + ronda + " (semilla " + semilla + ", " + p.cubos + " cubos)");
            }
        Comprobar(string.Join("/", GeneradorPuzles.GenerarOnline(1, 1).filas) != string.Join("/", GeneradorPuzles.GenerarOnline(1, 2).filas) ||
                  string.Join("/", GeneradorPuzles.GenerarOnline(1, 3).filas) != string.Join("/", GeneradorPuzles.GenerarOnline(1, 4).filas),
            "los puzles online cambian con la semilla");
        var sup = gm.GetComponent<global::Supervivencia>();
        var tipo = typeof(global::Supervivencia);
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        tipo.GetProperty("EsAnfitrion").SetValue(sup, true, null);
        tipo.GetProperty("Estado").SetValue(sup, EstadoOnline.Jugando, null);
        tipo.GetProperty("Ronda").SetValue(sup, 1, null);
        tipo.GetProperty("TiempoTotal").SetValue(sup, 20f, null);
        tipo.GetField("rondaAbierta", flags).SetValue(sup, true);
        sup.Jugadores.Clear();
        sup.Jugadores.Add(new JugadorInfo { id = 0, nombre = "Ana" });
        sup.Jugadores.Add(new JugadorInfo { id = 1, nombre = "Pau" });
        sup.Jugadores.Add(new JugadorInfo { id = 2, nombre = "Mar" });
        var procesar = tipo.GetMethod("Procesar", flags);
        procesar.Invoke(sup, new object[] { 1UL, "HECHO|1|1|8.0" });
        procesar.Invoke(sup, new object[] { 0UL, "HECHO|1|1|9.0" });
        procesar.Invoke(sup, new object[] { 1UL, "HECHO|1|1|8.0" });
        Comprobar(sup.Jugadores.Find(j => j.id == 1).puntos == 60 && sup.Jugadores.Find(j => j.id == 0).puntos == 55,
            "los puntos dependen del tiempo que sobra y los mensajes duplicados no puntúan");
        Comprobar(global::Supervivencia.PuntosPorTiempo(0f, 20f) == global::Supervivencia.PuntosMaximos &&
                  global::Supervivencia.PuntosPorTiempo(20f, 20f) == global::Supervivencia.PuntosMinimos &&
                  global::Supervivencia.PuntosPorTiempo(25f, 20f) == global::Supervivencia.PuntosMinimos,
            "resolver al instante da el máximo y al límite el mínimo");
        tipo.GetMethod("CerrarRonda", flags).Invoke(sup, null);
        Comprobar(sup.Jugadores.Find(j => j.id == 2).Vivo && sup.Jugadores.Find(j => j.id == 2).puntos == 0 &&
                  sup.Jugadores.Find(j => j.id == 2).estado == 2,
            "no resolver no da puntos y el jugador sigue en la partida");
        Comprobar((float)tipo.GetField("tProximaRonda", flags).GetValue(sup) > 0f, "continúa la partida antes del décimo puzle");
        tipo.GetProperty("Ronda").SetValue(sup, 10, null);
        tipo.GetMethod("CerrarRonda", flags).Invoke(sup, null);
        Comprobar((float)tipo.GetField("tFin", flags).GetValue(sup) > 0f, "termina después del décimo puzle");
        tipo.GetMethod("TerminarPartida", flags).Invoke(sup, null);
        Comprobar(sup.TextoFinal == Textos.T("online.winner", "Pau"), "el mayor puntaje determina el ganador");
        sup.Salir();
        gm.VolverModoNormal();
        Debug.Log("PUNTOS_TEST_OK");
    }

    static long FirmaAudio(AudioClip clip)
    {
        var datos = new float[Mathf.Min(2048, clip.samples)];
        if (!clip.GetData(datos, 0)) return 0;
        long firma = 0; float energia = 0f;
        unchecked
        {
            for (int i = 0; i < datos.Length; i++)
            {
                firma = firma * 31 + Mathf.RoundToInt(datos[i] * 1000000f);
                energia += Mathf.Abs(datos[i]);
            }
        }
        return energia > 0.1f ? firma : 0;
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
