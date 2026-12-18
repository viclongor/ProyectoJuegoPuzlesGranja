using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum Cobertura { Nada, Agua, Cultivo }
public enum ModoJuego { Normal, Supervivencia }

// Puzle 2D de casillas:
//  - Coloca cubos de agua (limitados) sobre la tierra.
//  - Cada cubo moja la tierra que tiene alrededor (hasta RadioAgua casillas).
//  - Las rocas no se pueden mojar.
//  - Mundo 2 (verano): la tierra árida necesita dos cubos distintos que lleguen a ella.
//  - Mundo 3 (otoño): las piedras muro tampoco se mojan y cortan el agua en línea recta.
//  - Mundo 4 (invierno): los cubos se congelan al colocarlos y no se pueden recoger ni deshacer.
//  - Mundo 5 (extra): combina riego normal, tierra árida, muros y cubos congelados.
//  - Objetivo: mojar todo el terreno fértil. Entonces los cultivos crecen solos y se gana.
//
// No hace falta configurar nada: el GameManager se crea solo al pulsar Play.
// Funciona con ratón y con pantalla táctil (móvil), en vertical y en horizontal.
public class GameManager : MonoBehaviour
{
    // Cuántas casillas alrededor riega cada cubo de agua (2 = cuadrado de 5x5).
    public const int RadioAgua = ReglasRiego.Radio;
    const float TiempoPulsacionLarga = 0.5f;
    static readonly Vector2Int Ninguna = new Vector2Int(-99, -99);

    public const string ClaveNivel = "PuzleCultivos_Nivel";
    public const string ClaveMax = "PuzleCultivos_Max";
    public const string ClaveHecho = "PuzleCultivos_Hecho_";
    public const string ClaveDesbloqueo = "PuzleCultivos_Desbloqueo";
    const string ClaveOrdenMundos = "PuzleCultivos_OrdenMundos";
    const int VersionCampana = 2;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
#if UNITY_2022_2_OR_NEWER
        bool existe = FindFirstObjectByType<GameManager>() != null;
#else
        bool existe = FindObjectOfType<GameManager>() != null;
#endif
        if (!existe) new GameObject("GameManager").AddComponent<GameManager>();
    }

    // ---------- Estado público (lo usa la interfaz) ----------
    public int NivelActual { get; private set; }
    public int CubosRestantes { get; private set; }
    public int CubosTotales { get; private set; }
    public int TotalFertil { get; private set; }
    public int Mojadas { get; private set; }
    public bool Ganado { get; private set; }
    public bool Listo { get; private set; }
    public bool PuedeDeshacer { get { return !CubosCongelados && historial.Count > 0; } }
    public bool HayAguaColocada { get { return CubosRestantes < CubosTotales; } }
    public int MundoActual { get { return datos != null ? datos.mundo : Levels.Primavera; } }
    public bool CubosCongelados { get { return Levels.Mundos[MundoActual].invierno || Levels.Mundos[MundoActual].extra; } }
    public ModoJuego Modo { get; private set; }
    public bool Bloqueado { get; set; }          // la supervivencia bloquea el tablero fuera de tiempo
    public LevelData DatosActuales { get { return datos; } }
    LevelData datos;
    int semillaFondo;

    // ---------- Estado del nivel ----------
    int ancho, alto;
    TipoCasilla[,] tipos;
    Cobertura[,] coberturas;
    CasillaVista[,] vistas;

    struct Instantanea { public Cobertura[,] coberturas; public int cubos; }
    readonly Stack<Instantanea> historial = new Stack<Instantanea>();

    // ---------- Vista ----------
    bool girado;      // en pantallas verticales el tablero ancho se gira 90º
    int dw, dh;       // tamaño del tablero tal como se ve
    Transform raiz;
    SpriteRenderer marco, sombraMarco;
    Camera cam;
    Interfaz ui;
    Fondo fondo;
    bool camaraInstantanea = true;

    // ---------- Entrada ----------
    bool pulsando, largoHecho;
    Vector2Int celdaInicio, celdaActual, hover = Ninguna;
    float tInicio;

    void Start()
    {
        Application.targetFrameRate = 60;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        Screen.autorotateToPortrait = true;
        Screen.autorotateToPortraitUpsideDown = false;
        Screen.autorotateToLandscapeLeft = true;
        Screen.autorotateToLandscapeRight = true;
        Screen.orientation = ScreenOrientation.AutoRotation;

        Ajustes.MigrarGuardadoAnterior();
        Ajustes.Cargar();
        SpriteFactory.Init();
        gameObject.AddComponent<AudioJuego>();
        PrepararCamara();
        gameObject.AddComponent<Fx>();
        fondo = new GameObject("Fondo").AddComponent<Fondo>();
        ui = gameObject.AddComponent<Interfaz>();
        ui.gm = this;
        var sup = gameObject.AddComponent<Supervivencia>();
        sup.gm = this;
        sup.ui = ui;
        ui.sup = sup;
        ui.AbrirMenu();   // el juego empieza en el menú principal

        MigrarProgreso();
        CargarNivel(NivelParaContinuar());
        Listo = true;
        PruebaVerano.Iniciar(this);
    }

    void OnApplicationPause(bool pausado) { if (pausado) Ajustes.Guardar(); }
    void OnApplicationQuit() { Ajustes.Guardar(); }

    void PrepararCamara()
    {
        cam = Camera.main;
        if (cam == null)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            cam = go.AddComponent<Camera>();
        }
#if UNITY_2022_2_OR_NEWER
        if (cam.GetComponent<AudioListener>() == null && FindFirstObjectByType<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
#else
        if (cam.GetComponent<AudioListener>() == null && FindObjectOfType<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
#endif
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.33f, 0.55f, 0.26f);
    }

    // =====================================================================
    // Carga de nivel
    // =====================================================================
    public void CargarNivel(int indice, bool reinicio = false)
    {
        Modo = ModoJuego.Normal;
        Bloqueado = false;
        NivelActual = indice;
        PlayerPrefs.SetInt(ClaveNivel, indice);
        Montar(Levels.Todos[indice], indice * 31 + 7);
        ui.AlCargarNivel(reinicio);
        if (!ui.EnMenuPrincipal) AudioJuego.Musica(AudioJuego.ParaMundo(datos.mundo));
    }

    // Supervivencia: carga un puzle que no está en la lista de niveles.
    public void CargarPuzle(LevelData puzle)
    {
        Modo = ModoJuego.Supervivencia;
        Montar(puzle, puzle.filas.Length * 131 + puzle.cubos * 17);
        ui.AlCargarPuzle();
        AudioJuego.Musica(PistaMusica.Online);
    }

    // Vuelve al nivel guardado del modo normal (por ejemplo, al salir de la supervivencia).
    public void VolverModoNormal()
    {
        CargarNivel(NivelParaContinuar(), true);
    }

    void Montar(LevelData d, int semilla)
    {
        StopAllCoroutines();
        if (Fx.I != null) Fx.I.Limpiar();
        datos = d;
        semillaFondo = semilla;
        Tema.Otono = Levels.Mundos[datos.mundo].otono;
        Tema.Verano = Levels.Mundos[datos.mundo].verano;
        Tema.Invierno = Levels.Mundos[datos.mundo].invierno;
        Tema.Extra = Levels.Mundos[datos.mundo].extra;
        if (cam != null) cam.backgroundColor = Tema.FondoCamara;
        alto = datos.filas.Length;
        ancho = 0;
        foreach (var f in datos.filas) ancho = Mathf.Max(ancho, f.Length);
        tipos = new TipoCasilla[ancho, alto];
        coberturas = new Cobertura[ancho, alto];
        TotalFertil = 0;
        for (int fila = 0; fila < alto; fila++)
        {
            int y = alto - 1 - fila; // la primera fila del texto va arriba
            for (int x = 0; x < ancho; x++)
            {
                char c = x < datos.filas[fila].Length ? datos.filas[fila][x] : '#';
                tipos[x, y] = ReglasRiego.DesdeCaracter(c);
                if (ReglasRiego.EsFertil(tipos[x, y])) TotalFertil++;
            }
        }

        CubosTotales = CubosRestantes = datos.cubos;
        Mojadas = 0;
        Ganado = false;
        pulsando = false;
        historial.Clear();

        if (raiz != null) Destroy(raiz.gameObject);
        raiz = new GameObject("Tablero").transform;
        vistas = new CasillaVista[ancho, alto];
        for (int x = 0; x < ancho; x++)
            for (int y = 0; y < alto; y++)
                vistas[x, y] = CasillaVista.Crear(raiz, tipos[x, y], (x * 7 + y * 13) % 2);
        sombraMarco = CrearSliced("SombraTablero", SpriteFactory.SombraTablero, -20);
        marco = CrearSliced("MarcoTablero", SpriteFactory.MarcoTablero, -10);

        girado = DebeGirar();
        Reposicionar();

        for (int x = 0; x < ancho; x++)
            for (int y = 0; y < alto; y++)
            {
                var v = AVista(x, y);
                vistas[x, y].Aparecer(0.05f + (v.x + (dh - 1 - v.y)) * 0.03f);
            }

    }

    SpriteRenderer CrearSliced(string nombre, Sprite s, int orden)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(raiz, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = s;
        sr.drawMode = SpriteDrawMode.Sliced;
        sr.sortingOrder = orden;
        return sr;
    }

    bool DebeGirar()
    {
        if (ancho == alto) return false;
        bool pantallaVertical = Screen.height > Screen.width;
        return pantallaVertical ? ancho > alto : alto > ancho;
    }

    // Coordenadas de la casilla (x,y) tal como se ve en pantalla, y al revés.
    Vector2Int AVista(int x, int y) { return girado ? new Vector2Int(alto - 1 - y, x) : new Vector2Int(x, y); }
    Vector2Int DeVista(int vx, int vy) { return girado ? new Vector2Int(vy, alto - 1 - vx) : new Vector2Int(vx, vy); }

    Vector3 PosMundo(int x, int y)
    {
        var v = AVista(x, y);
        return new Vector3(v.x + 0.5f, v.y + 0.5f, 0f);
    }

    void Reposicionar()
    {
        dw = girado ? alto : ancho;
        dh = girado ? ancho : alto;
        for (int x = 0; x < ancho; x++)
            for (int y = 0; y < alto; y++)
            {
                var v = AVista(x, y);
                vistas[x, y].SetCasa(new Vector3(v.x + 0.5f, v.y + 0.5f, 0f), dh - v.y);
            }
        Vector3 centro = new Vector3(dw / 2f, dh / 2f, 0f);
        marco.transform.localPosition = centro;
        marco.size = new Vector2(dw + 0.7f, dh + 0.7f);
        sombraMarco.transform.localPosition = centro + new Vector3(0.15f, -0.25f, 0f);
        sombraMarco.size = new Vector2(dw + 1.4f, dh + 1.4f);
        fondo.Construir(dw, dh, semillaFondo);
        camaraInstantanea = true;
    }

    // =====================================================================
    // Bucle
    // =====================================================================
    void Update()
    {
        if (!Listo) return;

        if (DebeGirar() != girado)
        {
            girado = !girado;
            pulsando = false;
            Reposicionar();
        }

        // pulsación larga = quitar (en invierno se informa de que el cubo está congelado)
        if (pulsando && !largoHecho && celdaActual == celdaInicio && Dentro(celdaInicio)
            && coberturas[celdaInicio.x, celdaInicio.y] == Cobertura.Agua
            && Time.time - tInicio > TiempoPulsacionLarga)
        {
            largoHecho = true;
            if (!CubosCongelados) Vibrar();
            Quitar(celdaInicio.x, celdaInicio.y);
        }

        ActualizarResaltado();
    }

    void LateUpdate()
    {
        if (!Listo || cam == null) return;
        Rect zona = ui.ZonaTablero();
        const float margen = 1.1f;
        float ppu = Mathf.Max(1f, Mathf.Min(zona.width / (dw + margen), zona.height / (dh + margen)));
        float tam = Screen.height / (2f * ppu);
        Vector2 despl = (zona.center - new Vector2(Screen.width / 2f, Screen.height / 2f)) / ppu;
        Vector3 pos = new Vector3(dw / 2f - despl.x, dh / 2f - despl.y, -10f);
        if (Ganado) tam *= 0.97f;

        if (camaraInstantanea)
        {
            cam.orthographicSize = tam;
            cam.transform.position = pos;
            camaraInstantanea = false;
        }
        else
        {
            float k = 1f - Mathf.Exp(-8f * Time.deltaTime);
            cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, tam, k);
            cam.transform.position = Vector3.Lerp(cam.transform.position, pos, k);
        }
    }

    void ActualizarResaltado()
    {
        Vector2Int foco = pulsando ? celdaActual : (Application.isMobilePlatform ? Ninguna : hover);
        bool hayFoco = Dentro(foco) && !Ganado && !ui.Modal && !Bloqueado;
        bool previewAgua = hayFoco && ReglasRiego.EsFertil(tipos[foco.x, foco.y])
                           && coberturas[foco.x, foco.y] == Cobertura.Nada && CubosRestantes > 0;
        float pulso = 0.75f + 0.25f * Mathf.Sin(Time.time * 6f);

        float progresoLargo = 0f;
        if (pulsando && !largoHecho && celdaActual == celdaInicio && Dentro(celdaInicio)
            && coberturas[celdaInicio.x, celdaInicio.y] == Cobertura.Agua && !CubosCongelados)
            progresoLargo = Mathf.Clamp01((Time.time - tInicio - 0.12f) / (TiempoPulsacionLarga - 0.12f));

        for (int x = 0; x < ancho; x++)
            for (int y = 0; y < alto; y++)
            {
                Color c = Color.clear;
                if (previewAgua && Cheb(x, y, foco.x, foco.y) <= RadioAgua && ReglasRiego.EsFertil(tipos[x, y]))
                {
                    if (!Alcanza(foco.x, foco.y, x, y)) c = new Color(0.25f, 0.08f, 0.02f, 0.4f); // tapada por una piedra muro
                    else if (tipos[x, y] == TipoCasilla.Arida && CubosQueRiegan(x, y) == 0)
                        c = new Color(1f, 0.64f, 0.25f, 0.36f * pulso); // solo un cubo: aún no moja
                    else c = new Color(0.4f, 0.8f, 1f, 0.3f * pulso);
                }

                bool esFoco = hayFoco && x == foco.x && y == foco.y;
                if (esFoco)
                {
                    bool invalido = !ReglasRiego.EsFertil(tipos[x, y]) ||
                        (coberturas[x, y] == Cobertura.Nada && CubosRestantes <= 0);
                    if (invalido) c = new Color(1f, 0.25f, 0.2f, 0.35f);
                    else c = previewAgua ? new Color(0.65f, 0.92f, 1f, 0.5f) : new Color(1f, 1f, 1f, 0.25f);
                    if (progresoLargo > 0f) c = Color.Lerp(c, new Color(1f, 0.3f, 0.2f, 0.6f), progresoLargo);
                }
                vistas[x, y].SetOverlay(c);
                vistas[x, y].SetPresion(pulsando && x == celdaActual.x && y == celdaActual.y);
            }
    }

    // =====================================================================
    // Entrada (la interfaz nos pasa posiciones de pantalla en píxeles)
    // =====================================================================
    Vector2Int CeldaEn(Vector2 pantalla)
    {
        Vector3 w = cam.ScreenToWorldPoint(new Vector3(pantalla.x, pantalla.y, 10f));
        int vx = Mathf.FloorToInt(w.x), vy = Mathf.FloorToInt(w.y);
        if (vx < 0 || vy < 0 || vx >= dw || vy >= dh) return Ninguna;
        return DeVista(vx, vy);
    }

    public void PulsarInicio(Vector2 pantalla, int boton)
    {
        if (Ganado || Bloqueado) return;
        var celda = CeldaEn(pantalla);
        if (boton == 1) { if (Dentro(celda)) Quitar(celda.x, celda.y); return; }
        pulsando = true;
        largoHecho = false;
        celdaInicio = celdaActual = celda;
        tInicio = Time.time;
    }

    public void PulsarMover(Vector2 pantalla)
    {
        if (pulsando) celdaActual = CeldaEn(pantalla);
    }

    // Se actúa al soltar: así en el móvil se puede arrastrar el dedo para apuntar.
    public void PulsarFin(Vector2 pantalla)
    {
        if (!pulsando) return;
        pulsando = false;
        celdaActual = CeldaEn(pantalla);
        if (!largoHecho) Accion(celdaActual.x, celdaActual.y);
    }

    public void CancelarPulsacion() { pulsando = false; }

    public void SetHover(Vector2 pantalla) { hover = CeldaEn(pantalla); }

    // =====================================================================
    // Lógica del juego
    // =====================================================================
    bool Dentro(int x, int y) { return x >= 0 && y >= 0 && x < ancho && y < alto; }
    bool Dentro(Vector2Int c) { return Dentro(c.x, c.y); }
    static int Cheb(int ax, int ay, int bx, int by) { return Mathf.Max(Mathf.Abs(ax - bx), Mathf.Abs(ay - by)); }

    public int CubosQueRiegan(int x, int y)
    {
        return ReglasRiego.Fuentes(x, y, ancho, alto, (tx, ty) => tipos[tx, ty],
            (tx, ty) => coberturas[tx, ty] == Cobertura.Agua);
    }

    // ¿El agua puesta en (wx,wy) llega a (tx,ty)? Las piedras muro cortan la línea intermedia.
    public bool Alcanza(int wx, int wy, int tx, int ty)
    {
        return ReglasRiego.Alcanza(wx, wy, tx, ty, (mx, my) => Dentro(mx, my) && tipos[mx, my] == TipoCasilla.Muro);
    }

    bool Humeda(int x, int y) { return ReglasRiego.Humeda(tipos[x, y], CubosQueRiegan(x, y)); }

    int ContarMojadas()
    {
        int n = 0;
        for (int x = 0; x < ancho; x++)
            for (int y = 0; y < alto; y++)
                if (Humeda(x, y)) n++;
        return n;
    }

    // Actualiza el suelo seco/húmedo con una ola que sale de (ox,oy).
    void Sincronizar(int ox, int oy, float retardoBase)
    {
        for (int x = 0; x < ancho; x++)
            for (int y = 0; y < alto; y++)
                if (ReglasRiego.EsFertil(tipos[x, y]))
                    vistas[x, y].SetRiego(CubosQueRiegan(x, y), retardoBase + Cheb(x, y, ox, oy) * 0.07f);
    }

    void Guardar()
    {
        historial.Push(new Instantanea { coberturas = (Cobertura[,])coberturas.Clone(), cubos = CubosRestantes });
    }

    void Error(int x, int y, string texto)
    {
        vistas[x, y].Sacudir();
        ui.Mostrar(texto, true);
        AudioJuego.Reproducir(Sonido.Error);
    }

    void Accion(int x, int y)
    {
        if (!Dentro(x, y) || Ganado || Bloqueado) return;

        if (tipos[x, y] == TipoCasilla.Roca) { Error(x, y, Textos.T("msg.rock")); return; }
        if (tipos[x, y] == TipoCasilla.Muro) { Error(x, y, Textos.T("msg.wall")); return; }
        if (coberturas[x, y] == Cobertura.Agua) { Quitar(x, y); return; }   // tocar un cubo puesto = recogerlo (salvo con hielo)
        if (CubosRestantes <= 0)
        {
            Error(x, y, CubosCongelados ? Textos.T("msg.noCubesIce") : Textos.T("msg.noCubes"));
            ui.PulsoCubos(true);
            return;
        }

        if (!CubosCongelados) Guardar();
        coberturas[x, y] = Cobertura.Agua;
        CubosRestantes--;
        vistas[x, y].PonerAgua();
        AudioJuego.Reproducir(Sonido.Cubo);
        ui.PulsoCubos(false);
        Vector3 pos = PosMundo(x, y);
        StartCoroutine(Retrasar(0.34f, () => { if (Fx.I != null) Fx.I.Onda(pos, 2 * RadioAgua + 1); }));
        Sincronizar(x, y, 0.34f);
        if (tipos[x, y] == TipoCasilla.Arida && CubosQueRiegan(x, y) == 1)
            ui.Mostrar(Textos.T("msg.arid"));
        DespuesDeAccion(x, y);
    }

    void Quitar(int x, int y)
    {
        if (!Dentro(x, y) || Ganado || Bloqueado || coberturas[x, y] != Cobertura.Agua) return;
        if (CubosCongelados) { Error(x, y, Textos.T("msg.frozen")); return; }
        Guardar();
        coberturas[x, y] = Cobertura.Nada;
        CubosRestantes++;
        vistas[x, y].QuitarAgua();
        AudioJuego.Reproducir(Sonido.Recoger);
        ui.PulsoCubos(false);
        Sincronizar(x, y, 0.1f);
        DespuesDeAccion(x, y);
    }

    void DespuesDeAccion(int ox, int oy)
    {
        AvisarCambioTablero();
        Mojadas = ContarMojadas();
        if (Mojadas < TotalFertil || Ganado) return;

        // ¡Toda la tierra mojada! Los cultivos crecen solos, en ola desde el último cubo.
        Ganado = true;
        pulsando = false;
        AudioJuego.Reproducir(Sonido.Victoria);
        float maxRetardo = 0f;
        for (int x = 0; x < ancho; x++)
            for (int y = 0; y < alto; y++)
                if (ReglasRiego.EsFertil(tipos[x, y]) && coberturas[x, y] == Cobertura.Nada)
                {
                    float r = 0.75f + Cheb(x, y, ox, oy) * 0.09f;
                    maxRetardo = Mathf.Max(maxRetardo, r);
                    coberturas[x, y] = Cobertura.Cultivo;
                    vistas[x, y].Plantar(r);
                }
        ui.Mostrar(Textos.T("msg.wet"));

        if (Modo == ModoJuego.Supervivencia)
        {
            if (Supervivencia.I != null) Supervivencia.I.AlResolver();
            StartCoroutine(SecuenciaVictoria(ox, oy, maxRetardo + 0.4f, false));
            return;
        }

        PlayerPrefs.SetInt(ClaveHecho + NivelActual, 1);
        AvanzarProgreso();
        PlayerPrefs.Save();
        StartCoroutine(SecuenciaVictoria(ox, oy, maxRetardo + 0.4f, true));
    }

    IEnumerator SecuenciaVictoria(int ox, int oy, float retardoExtra, bool mostrarPanel)
    {
        yield return new WaitForSeconds(retardoExtra);
        Vector3 origen = PosMundo(ox, oy);
        float maxD = 0f;
        for (int x = 0; x < ancho; x++)
            for (int y = 0; y < alto; y++)
                if (ReglasRiego.EsFertil(tipos[x, y]))
                {
                    float d = Vector3.Distance(PosMundo(x, y), origen);
                    maxD = Mathf.Max(maxD, d);
                    vistas[x, y].Celebrar(d * 0.06f);
                }
        yield return new WaitForSeconds(Mathf.Min(maxD * 0.03f, 0.6f));
        if (Fx.I != null) Fx.I.Confeti(new Vector3(dw / 2f, dh / 2f, 0f), dw, dh, 110);
        yield return new WaitForSeconds(0.7f);
        if (mostrarPanel) ui.MostrarVictoria();
    }

    IEnumerator Retrasar(float t, System.Action accion)
    {
        yield return new WaitForSeconds(t);
        accion();
    }

    static void Vibrar()
    {
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
        Handheld.Vibrate();
#endif
    }

    // =====================================================================
    // Acciones de la interfaz
    // =====================================================================
    public void Deshacer()
    {
        if (Bloqueado || (Modo == ModoJuego.Supervivencia && Ganado)) return;
        if (CubosCongelados) { ui.Mostrar(Textos.T("msg.undoIce")); return; }
        if (historial.Count == 0) { ui.Mostrar(Textos.T("msg.undoNone")); return; }
        StopAllCoroutines();
        AudioJuego.Reproducir(Sonido.Deshacer);
        var s = historial.Pop();
        coberturas = s.coberturas;
        CubosRestantes = s.cubos;
        Ganado = false;
        ui.OcultarVictoria();
        for (int x = 0; x < ancho; x++)
            for (int y = 0; y < alto; y++)
                if (ReglasRiego.EsFertil(tipos[x, y]))
                    vistas[x, y].Restaurar(coberturas[x, y], CubosQueRiegan(x, y));
        Mojadas = ContarMojadas();
        AvisarCambioTablero();
    }

    public void Reiniciar()
    {
        AudioJuego.Reproducir(Sonido.Reiniciar);
        if (Modo == ModoJuego.Normal) { CargarNivel(NivelActual, true); return; }
        // supervivencia: vuelve a empezar el mismo puzle (el reloj sigue corriendo)
        if (!Ganado && !Bloqueado && datos != null) { CargarPuzle(datos); AvisarCambioTablero(); }
    }

    // =====================================================================
    // Supervivencia: compartir el tablero con los jugadores eliminados
    // =====================================================================
    void AvisarCambioTablero()
    {
        if (Modo == ModoJuego.Supervivencia && Supervivencia.I != null) Supervivencia.I.AlCambiarTablero();
    }

    // Cubos puestos como "x:y,x:y" (coordenadas del puzle, iguales para todos los jugadores).
    public string CeldasConAgua()
    {
        if (coberturas == null) return "";
        var sb = new System.Text.StringBuilder();
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        for (int x = 0; x < ancho; x++)
            for (int y = 0; y < alto; y++)
                if (coberturas[x, y] == Cobertura.Agua)
                {
                    if (sb.Length > 0) sb.Append(',');
                    sb.Append(x.ToString(inv)).Append(':').Append(y.ToString(inv));
                }
        return sb.ToString();
    }

    // Muestra en el tablero local los cubos de otro jugador (modo espectador). No cuenta como
    // jugada propia: no toca el historial, no avisa al anfitrión y no resuelve la ronda.
    // Con instantaneo = true (al cambiar de jugador) el tablero se pone de golpe; si no,
    // los cubos nuevos caen y los quitados se recogen con su animación normal.
    public void MostrarTableroAjeno(List<Vector2Int> aguas, bool instantaneo)
    {
        if (Modo != ModoJuego.Supervivencia || coberturas == null || vistas == null) return;
        var agua = new bool[ancho, alto];
        int puestos = 0;
        foreach (var c in aguas)
            if (Dentro(c) && ReglasRiego.EsFertil(tipos[c.x, c.y]) && !agua[c.x, c.y]) { agua[c.x, c.y] = true; puestos++; }

        pulsando = false;
        historial.Clear();
        for (int x = 0; x < ancho; x++)
            for (int y = 0; y < alto; y++)
                coberturas[x, y] = agua[x, y] ? Cobertura.Agua : Cobertura.Nada;
        CubosRestantes = Mathf.Max(0, CubosTotales - puestos);
        Mojadas = ContarMojadas();
        bool completo = TotalFertil > 0 && Mojadas >= TotalFertil;

        for (int x = 0; x < ancho; x++)
            for (int y = 0; y < alto; y++)
            {
                if (!ReglasRiego.EsFertil(tipos[x, y])) continue;
                if (completo && coberturas[x, y] == Cobertura.Nada) coberturas[x, y] = Cobertura.Cultivo;
                var vista = vistas[x, y];
                Cobertura nueva = coberturas[x, y], vieja = vista.Mostrada;
                int n = CubosQueRiegan(x, y);
                if (instantaneo) { vista.Restaurar(nueva, n); continue; }
                if (nueva != vieja)
                {
                    if (nueva == Cobertura.Agua && vieja == Cobertura.Nada) vista.PonerAgua();
                    else if (nueva == Cobertura.Nada && vieja == Cobertura.Agua) vista.QuitarAgua();
                    else if (nueva == Cobertura.Cultivo && vieja == Cobertura.Nada) vista.Plantar(0.6f + ((x * 7 + y * 3) % 5) * 0.06f);
                    else if (nueva == Cobertura.Nada && vieja == Cobertura.Cultivo) vista.Arrancar();
                    else { vista.Restaurar(nueva, n); continue; }
                }
                vista.SetRiego(n, nueva == Cobertura.Agua && vieja != Cobertura.Agua ? 0.34f : 0.08f);
            }
    }

    public void SiguienteNivel()
    {
        int sig = NivelActual + 1;
        if (sig >= Levels.Todos.Length) sig = 0;
        if (!NivelDesbloqueado(sig)) { ui.AbrirMenu(); return; }
        int mundoNuevo = Levels.Todos[sig].mundo;
        if (mundoNuevo != MundoActual) ui.TransicionMundo(mundoNuevo, () => CargarNivel(sig));
        else CargarNivel(sig);
    }

    // Conserva las victorias de los guardados de 40 y 50 niveles. Los nuevos niveles se
    // insertan al final de cada mundo: no se salta ninguno al desbloquear el siguiente.
    static void MigrarProgreso()
    {
        int version = PlayerPrefs.GetInt(ClaveOrdenMundos, 0);
        if (version < VersionCampana)
        {
            int anteriores = version == 1 ? 50 : 40;
            int maxAnterior = Mathf.Clamp(PlayerPrefs.GetInt(ClaveMax, 0), 0, anteriores - 1);
            int actualAnterior = Mathf.Clamp(PlayerPrefs.GetInt(ClaveNivel, 0), 0, anteriores - 1);
            var hechos = new bool[Levels.Todos.Length];
            for (int i = 0; i < anteriores; i++)
            {
                int destino = version == 1 ? Levels.IndiceDesdeCampanaAnterior(i) : Levels.IndiceDesdeOrdenAnterior(i);
                hechos[destino] = Hecho(i);
            }
            // Limpia primero los IDs antiguos para no dejar victorias en el mundo equivocado.
            for (int i = 0; i < Levels.Todos.Length; i++) PlayerPrefs.DeleteKey(ClaveHecho + i);
            for (int i = 0; i < hechos.Length; i++) if (hechos[i]) PlayerPrefs.SetInt(ClaveHecho + i, 1);

            int max = 0;
            for (int i = 0; i < hechos.Length - 1 && hechos[i]; i++) max = i + 1;
            int maxMapeado = version == 1 ? Levels.IndiceDesdeCampanaAnterior(maxAnterior) : Levels.IndiceDesdeOrdenAnterior(maxAnterior);
            if (maxAnterior < Levels.PrimerNivel(Levels.Verano) || maxMapeado <= max) max = Mathf.Max(max, maxMapeado);
            int actual = version == 1 ? Levels.IndiceDesdeCampanaAnterior(actualAnterior) : Levels.IndiceDesdeOrdenAnterior(actualAnterior);
            actual = Mathf.Min(actual, max);
            PlayerPrefs.SetInt(ClaveMax, max);
            PlayerPrefs.SetInt(ClaveNivel, actual);
            PlayerPrefs.SetInt(ClaveOrdenMundos, VersionCampana);
        }
        // La versión anterior guardaba el atajo directamente en ClaveMax. Solo una
        // cadena de victorias hasta el penúltimo nivel puede abrir 89 de forma normal.
        if (!PlayerPrefs.HasKey(ClaveDesbloqueo))
        {
            int ultimo = Levels.Todos.Length - 1;
            int progreso = ProgresoContiguo();
            bool antiguo = PlayerPrefs.GetInt(ClaveMax, 0) == ultimo && progreso < ultimo;
            if (antiguo) PlayerPrefs.SetInt(ClaveMax, progreso);
            PlayerPrefs.SetInt(ClaveDesbloqueo, antiguo ? 1 : 0);
        }
        PlayerPrefs.Save();
    }

    static bool Hecho(int i) { return i >= 0 && i < Levels.Todos.Length && PlayerPrefs.GetInt(ClaveHecho + i, 0) == 1; }

    static int ProgresoContiguo()
    {
        int max = 0;
        while (max < Levels.Todos.Length - 1 && Hecho(max)) max++;
        return max;
    }

    static void AvanzarProgreso()
    {
        int max = Mathf.Clamp(PlayerPrefs.GetInt(ClaveMax, 0), 0, Levels.Todos.Length - 1);
        while (max < Levels.Todos.Length - 1 && Hecho(max)) max++;
        PlayerPrefs.SetInt(ClaveMax, max);
    }

    public bool DesbloqueoActivo { get { return PlayerPrefs.GetInt(ClaveDesbloqueo, 0) == 1; } }

    // El modo es reversible y no sustituye ni marca el progreso real de la campaña.
    public bool AlternarDesbloqueo()
    {
        bool activo = !DesbloqueoActivo;
        PlayerPrefs.SetInt(ClaveDesbloqueo, activo ? 1 : 0);
        if (!activo)
        {
            AvanzarProgreso();
            int guardado = Mathf.Clamp(PlayerPrefs.GetInt(ClaveNivel, 0), 0, Levels.Todos.Length - 1);
            if (!NivelDesbloqueado(guardado)) PlayerPrefs.SetInt(ClaveNivel, NivelParaContinuar());
        }
        PlayerPrefs.Save();
        return activo;
    }

    // Compatibilidad con la llamada original del atajo.
    public void DesbloquearTodos() { AlternarDesbloqueo(); }

    public int NivelParaContinuar()
    {
        int ultimo = Levels.Todos.Length - 1;
        int guardado = Mathf.Clamp(PlayerPrefs.GetInt(ClaveNivel, 0), 0, ultimo);
        return NivelDesbloqueado(guardado) ? guardado : Mathf.Clamp(PlayerPrefs.GetInt(ClaveMax, 0), 0, ultimo);
    }

    public bool NivelDesbloqueado(int i)
    {
        if (i < 0 || i >= Levels.Todos.Length) return false;
        if (DesbloqueoActivo) return true;
        int max = Mathf.Clamp(PlayerPrefs.GetInt(ClaveMax, 0), 0, Levels.Todos.Length - 1);
        return i <= max || (NivelCompletado(i) && Levels.PrimerNivel(Levels.Todos[i].mundo) <= max);
    }
    public bool NivelCompletado(int i) { return Hecho(i); }
}
