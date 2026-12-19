using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
#if PUZLE_ONLINE
using System.Threading.Tasks;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
#endif

// Modo multijugador online por puntos.
//  - Un jugador crea una sala y comparte su código; los demás se unen desde cualquier red.
//  - En cada ronda todos reciben el mismo puzle (lo genera el anfitrión) y tienen un tiempo límite.
//  - Se juegan siempre diez rondas y no hay vidas: resolver el puzle da puntos según el tiempo que
//    sobra (hasta PuntosMaximos; al límite, PuntosMinimos). No resolverlo a tiempo da 0 puntos.
//  - Gana quien tenga más puntos al final.
//  - Caben hasta MaxJugadores (20) por sala, contando al anfitrión.
//  - Quien entra con la partida empezada mira el tablero de los demás hasta la siguiente partida:
//    cada jugador manda sus cubos al anfitrión y este reenvía los tableros a los espectadores.
//
// La conexión usa Netcode for GameObjects y Unity Transport a través de Unity Relay, con una sesión
// de Lobby que da el código de la sala (paquete com.unity.services.multiplayer). Así nadie tiene que
// abrir puertos del router. También se puede elegir LAN: UDP directo en la red local, sin Internet
// (las pruebas automáticas -lan-test usan este modo).
// Los paquetes se declaran en Packages/manifest.json. El símbolo PUZLE_ONLINE se configura
// en ProjectSettings y el script Editor/ActivarOnline.cs lo mantiene sincronizado.

public class JugadorInfo
{
    public ulong id;
    public string nombre;
    public bool espectador;       // entró con la partida empezada: mira hasta la siguiente
    public int puntos;
    public int estado;            // 0 jugando, 1 resuelto, 2 no lo resolvió esta ronda
    public float segundos;        // tiempo que tardó en resolver la ronda
    public int rondaEliminado;    // ronda en la que se fue o empezó a mirar
    public bool desconectado;
    // Juega la ronda: no es espectador y sigue conectado.
    public bool Vivo { get { return !espectador && !desconectado; } }
}

public enum EstadoOnline { Inactivo, Conectando, Sala, Jugando, Fin }
public enum FaseRonda { Ninguna, CuentaAtras, Jugando, Esperando, Resultados }

public class Supervivencia : MonoBehaviour
{
    public static Supervivencia I;
    public GameManager gm;
    public Interfaz ui;

    public const int MaxJugadores = 20;
    public const int PuntosMaximos = 100;   // resolverlo al instante
    public const int PuntosMinimos = 10;    // resolverlo justo al final
    public const int TotalRondas = GeneradorPuzles.RondasOnline;
    public const float CuentaAtras = 3f;

    // ---------- Estado visible para la interfaz ----------
    public EstadoOnline Estado { get; private set; }
    public FaseRonda Fase { get; private set; }
    public string Codigo { get; private set; }
    public string Direccion { get; private set; }
    public bool TieneVariasDirecciones { get { return direcciones != null && direcciones.Length > 1; } }
    // true si la sala es por IP en la red local (modo LAN o pruebas -lan-test) en vez de Unity Relay.
    public bool EsLan { get; private set; }
    public bool EsAnfitrion { get; private set; }
    public string Error
    {
        get { return string.IsNullOrEmpty(errorCodigo) ? (errorLegacy ?? "") : Textos.T(errorCodigo, errorValores ?? new object[0]); }
    }
    public int Ronda { get; private set; }
    public float TiempoTotal { get; private set; }
    public string TextoResultados
    {
        get
        {
            if (resultadoCodigo == "OK") return Textos.T("online.allSolved");
            if (resultadoCodigo == "MISS") return Textos.T("online.missed", resultadoNombres);
            return resultadoLegacy ?? "";
        }
    }
    public string TextoFinal
    {
        get
        {
            if (finalCodigo == "WIN") return Textos.T("online.winner", finalNombre);
            if (finalCodigo == "TIEPTS") return Textos.T("online.tiePoints");
            if (finalCodigo == "TIE") return Textos.T("online.tie", finalRonda);
            if (finalCodigo == "SOLO") return Textos.T("online.soloResult", finalRonda);
            return finalLegacy ?? "";
        }
    }
    public ulong MiId { get; private set; }
    public readonly List<JugadorInfo> Jugadores = new List<JugadorInfo>();

    public float TiempoRestante
    {
        get
        {
            if (Fase == FaseRonda.CuentaAtras) return TiempoTotal;
            if (Fase == FaseRonda.Jugando || Fase == FaseRonda.Esperando)
                return Mathf.Max(0f, TiempoTotal - (Time.time - tInicioRonda));
            return 0f;
        }
    }
    public float SegundosCuentaAtras { get { return tInicioRonda - Time.time; } }
    public JugadorInfo Yo { get { return Buscar(MiId); } }
    public bool YoVivo { get { var y = Yo; return y != null && y.Vivo; } }
    public bool YoResolvi { get; private set; }
    public float MisSegundos { get; private set; }

    // ---------- Modo espectador (jugadores eliminados) ----------
    public const ulong SinEspectar = ulong.MaxValue;
    ulong espectando = SinEspectar;
    public ulong Espectando { get { return espectando; } }
    public bool EstaEspectando { get { return espectando != SinEspectar && Estado == EstadoOnline.Jugando && !YoVivo; } }
    public JugadorInfo Espectado { get { return EstaEspectando ? Buscar(espectando) : null; } }

#if PUZLE_ONLINE
    public bool Disponible { get { return true; } }
#else
    public bool Disponible { get { return false; } }
#endif

    // ---------- Interno ----------
    float tInicioRonda;     // cuándo empieza a correr el tiempo (después de la cuenta atrás)
    bool yoTermine;
    string miNombre;
    string resultadoCodigo, resultadoNombres, resultadoLegacy, finalCodigo, finalNombre, finalLegacy, errorCodigo, errorLegacy;
    object[] errorValores;
    int finalRonda, ultimoConteo;
    string[] direcciones = new string[0];
    int indiceDireccion;

    // solo anfitrión
    bool rondaAbierta;
    float limiteRonda, tProximaRonda = -1f, tFin = -1f;
    int semillaBase;
    // Los puzles grandes tardan en generarse: se preparan en segundo plano al empezar la partida.
    GeneradorPuzles.Puzle[] puzlesPartida;
    readonly HashSet<ulong> tablerosCambiados = new HashSet<ulong>();
    float proximoReenvio;

    // tableros de la ronda actual (id del jugador -> "x:y,x:y" con sus cubos)
    readonly Dictionary<ulong, string> tableros = new Dictionary<ulong, string>();
    bool tableroPendiente;
    float proximoTablero;
    const float IntervaloTablero = 0.15f;

    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    void Awake()
    {
        I = this;
        Codigo = ""; Direccion = ""; LimpiarError(); miNombre = Textos.T("online.playerDefault"); LimpiarTextos();
    }

    void Start()
    {
        PruebaLan.Iniciar(this);
    }

    void LimpiarError() { errorCodigo = errorLegacy = ""; errorValores = null; }
    void FijarError(string clave, params object[] valores) { errorCodigo = clave; errorValores = valores; errorLegacy = ""; }

    void LimpiarTextos()
    {
        resultadoCodigo = resultadoNombres = resultadoLegacy = finalCodigo = finalNombre = finalLegacy = "";
        finalRonda = 0; ultimoConteo = 0;
    }

    public void SiguienteDireccion()
    {
        if (!EsAnfitrion || !TieneVariasDirecciones) return;
        indiceDireccion = (indiceDireccion + 1) % direcciones.Length;
        SeleccionarDireccion();
    }

    void SeleccionarDireccion()
    {
        if (direcciones.Length == 0) return;
        Direccion = direcciones[indiceDireccion];
        Codigo = RedLan.Codigo(Direccion);
    }

    JugadorInfo Buscar(ulong id)
    {
        foreach (var j in Jugadores) if (j.id == id) return j;
        return null;
    }

    static string Limpiar(string s)
    {
        if (string.IsNullOrEmpty(s)) return Textos.T("online.playerDefault");
        var sb = new System.Text.StringBuilder();
        foreach (char c in s.Trim())
            if (c != '|' && c != ';' && c != ',' && c != '/' && !char.IsControl(c)) sb.Append(c);
        string r = sb.ToString();
        if (r.Length == 0) r = Textos.T("online.playerDefault");
        return r.Length > 12 ? r.Substring(0, 12) : r;
    }

    // Puntos por resolver un puzle: cuanto más tiempo sobra, más puntos.
    public static int PuntosPorTiempo(float segundos, float total)
    {
        if (total <= 0f) return PuntosMinimos;
        float sobra = Mathf.Clamp01(1f - segundos / total);
        return Mathf.Max(PuntosMinimos, Mathf.RoundToInt(PuntosMaximos * sobra));
    }

    public int MisPuntosRonda { get { return YoResolvi ? PuntosPorTiempo(MisSegundos, TiempoTotal) : 0; } }

    // =====================================================================
    // Llamadas desde el juego
    // =====================================================================

    // El GameManager avisa cuando el jugador moja toda la tierra.
    public void AlResolver()
    {
        if (Fase != FaseRonda.Jugando || yoTermine) return;
        yoTermine = true;
        YoResolvi = true;
        MisSegundos = Time.time - tInicioRonda;
        Fase = FaseRonda.Esperando;
        EnviarAlAnfitrion("HECHO|" + Ronda + "|1|" + MisSegundos.ToString("0.0", Inv));
    }

    // El GameManager avisa cada vez que el jugador pone, quita o reinicia sus cubos.
    public void AlCambiarTablero()
    {
        if (Estado == EstadoOnline.Jugando && YoVivo) tableroPendiente = true;
    }

    // =====================================================================
    // Modo espectador
    // =====================================================================
    public bool PuedeEspectar(JugadorInfo j)
    {
        return j != null && Estado == EstadoOnline.Jugando && !YoVivo && j.Vivo && j.id != MiId;
    }

    // Al pulsar el nombre de un jugador vivo en el marcador.
    public void Espectar(ulong id)
    {
        if (!PuedeEspectar(Buscar(id)) || espectando == id) return;
        espectando = id;
        AplicarEspectado(true);
    }

    // Si estoy eliminado y no miro a nadie que siga vivo, paso al último en pie o,
    // si quedan varios, a uno al azar.
    void ComprobarEspectador()
    {
        if (Estado != EstadoOnline.Jugando || YoVivo) { espectando = SinEspectar; return; }
        var actual = Buscar(espectando);
        if (actual != null && actual.Vivo && actual.id != MiId) return;
        var vivos = Jugadores.FindAll(j => j.Vivo && j.id != MiId);
        if (vivos.Count == 0) return;   // nadie más vivo: se queda el último tablero visto
        espectando = vivos[Random.Range(0, vivos.Count)].id;
        AplicarEspectado(true);
    }

    void AplicarEspectado(bool instantaneo)
    {
        if (!EstaEspectando || gm == null || gm.Modo != ModoJuego.Supervivencia) return;
        string celdas;
        tableros.TryGetValue(espectando, out celdas);
        gm.MostrarTableroAjeno(LeerCeldas(celdas), instantaneo);
    }

    static List<Vector2Int> LeerCeldas(string texto)
    {
        var lista = new List<Vector2Int>();
        if (string.IsNullOrEmpty(texto)) return lista;
        foreach (var parte in texto.Split(','))
        {
            int dos = parte.IndexOf(':');
            if (dos <= 0) continue;
            if (int.TryParse(parte.Substring(0, dos), NumberStyles.None, Inv, out int x) &&
                int.TryParse(parte.Substring(dos + 1), NumberStyles.None, Inv, out int y))
                lista.Add(new Vector2Int(x, y));
        }
        return lista;
    }

    // Solo deja pasar cifras, ':' y ',' para que un mensaje no pueda romper el protocolo.
    static string LimpiarCeldas(string texto)
    {
        if (string.IsNullOrEmpty(texto)) return "";
        var sb = new System.Text.StringBuilder();
        foreach (char c in texto)
            if ((c >= '0' && c <= '9') || c == ':' || c == ',') sb.Append(c);
        // Solo viajan las casillas con cubo (como mucho unas 15, con coordenadas de hasta 17 × 11).
        // 512 caracteres bastan de sobra y acotan cada mensaje.
        return sb.Length > 512 ? sb.ToString(0, 512) : sb.ToString();
    }

    void EnviarTablero()
    {
        tableroPendiente = false;
        proximoTablero = Time.time + IntervaloTablero;
        if (Estado != EstadoOnline.Jugando || !YoVivo || gm == null || gm.Modo != ModoJuego.Supervivencia) return;
        EnviarAlAnfitrion("TAB|" + Ronda + "|" + gm.CeldasConAgua());
    }

    // Anfitrión: agrupa los tableros que han cambiado y los manda a los eliminados.
    void ReenviarTableros()
    {
        proximoReenvio = Time.time + IntervaloTablero;
        var partes = new List<string>();
        foreach (var id in tablerosCambiados)
        {
            string celdas;
            if (tableros.TryGetValue(id, out celdas)) partes.Add(id.ToString(Inv) + "=" + celdas);
        }
        bool miroCambio = EstaEspectando && tablerosCambiados.Contains(espectando);
        tablerosCambiados.Clear();
        if (miroCambio) AplicarEspectado(false);
        // Un mensaje por tablero evita exceder el límite de transporte al acumular
        // cambios de muchos jugadores en una sala llena.
        foreach (string parte in partes)
            EnviarAEspectadores("TABS|" + Ronda + "|" + parte);
    }

    void Update()
    {
        // --- lado de cada jugador ---
        if (Estado == EstadoOnline.Jugando)
        {
            if (Fase == FaseRonda.CuentaAtras)
            {
                int cuenta = Mathf.CeilToInt(SegundosCuentaAtras);
                if (cuenta > 0 && cuenta != ultimoConteo) { ultimoConteo = cuenta; AudioJuego.Reproducir(Sonido.Cuenta); }
            }
            if (Fase == FaseRonda.CuentaAtras && Time.time >= tInicioRonda)
            {
                Fase = YoVivo ? FaseRonda.Jugando : FaseRonda.Esperando;
                gm.Bloqueado = !YoVivo;
                AudioJuego.Reproducir(Sonido.InicioRonda);
            }
            if (Fase == FaseRonda.Jugando && !yoTermine && TiempoRestante <= 0f)
            {
                yoTermine = true;
                gm.Bloqueado = true;
                Fase = FaseRonda.Esperando;
                EnviarAlAnfitrion("HECHO|" + Ronda + "|0|0");
            }
        }

        if (tableroPendiente && Time.time >= proximoTablero) EnviarTablero();

        // --- lado del anfitrión ---
        if (EsAnfitrion)
        {
            if (tablerosCambiados.Count > 0 && Time.time >= proximoReenvio) ReenviarTableros();
            if (rondaAbierta && (TodosTerminaron() || Time.time > limiteRonda)) CerrarRonda();
            if (tProximaRonda > 0f && Time.time >= tProximaRonda) { tProximaRonda = -1f; NuevaRonda(); }
            if (tFin > 0f && Time.time >= tFin) { tFin = -1f; TerminarPartida(); }
        }

#if PUZLE_ONLINE
        ActualizarRed();
#endif
    }

    // =====================================================================
    // Reglas (anfitrión)
    // =====================================================================
    public bool PuedeEmpezar { get { return EsAnfitrion && (Estado == EstadoOnline.Sala || Estado == EstadoOnline.Fin) && Jugadores.Count > 0; } }

    public void Empezar()
    {
        if (!PuedeEmpezar) return;
        Jugadores.RemoveAll(j => j.desconectado);
        foreach (var j in Jugadores) { j.espectador = false; j.puntos = 0; j.estado = 0; j.segundos = 0f; j.rondaEliminado = 0; }
        semillaBase = Random.Range(1, int.MaxValue / 2);
        PrepararPuzles(semillaBase);
        Ronda = 0;
        tFin = -1f;
        NuevaRonda();
    }

    void NuevaRonda()
    {
        int ronda = Ronda + 1;
        GeneradorPuzles.Puzle p = null;
        if (puzlesPartida != null && ronda - 1 < puzlesPartida.Length)
            p = System.Threading.Volatile.Read(ref puzlesPartida[ronda - 1]);
        if (p == null) p = GeneradorPuzles.GenerarOnline(ronda, semillaBase + ronda * 7919);   // aún no estaba listo
        foreach (var j in Jugadores) { j.estado = 0; j.segundos = 0f; }
        EmitirJugadores();
        EnviarATodos("RONDA|" + ronda + "|" + p.cubos + "|" + p.tiempo.ToString("0.0", Inv) + "|" + p.mundo + "|" +
                     string.Join("/", p.filas));
        limiteRonda = Time.time + CuentaAtras + p.tiempo + 2f;   // margen para los mensajes lentos
        rondaAbierta = true;
    }

    // El generador no usa estado compartido, así que puede trabajar en otro hilo.
    void PrepararPuzles(int semilla)
    {
        var lista = new GeneradorPuzles.Puzle[TotalRondas];
        puzlesPartida = lista;
        System.Threading.Tasks.Task.Run(() =>
        {
            try
            {
                for (int ronda = 2; ronda <= lista.Length; ronda++)
                    System.Threading.Volatile.Write(ref lista[ronda - 1], GeneradorPuzles.GenerarOnline(ronda, semilla + ronda * 7919));
            }
            catch (System.Exception e) { Debug.LogWarning("No se pudieron preparar los puzles: " + e.Message); }
        });
    }

    bool TodosTerminaron()
    {
        foreach (var j in Jugadores) if (j.Vivo && j.estado == 0) return false;
        return true;
    }

    void CerrarRonda()
    {
        rondaAbierta = false;
        // Sin vidas: quien no lo resuelve a tiempo solo se queda sin puntos esta ronda.
        var sinPuntos = new List<string>();
        foreach (var j in Jugadores)
        {
            if (!j.Vivo || j.estado == 1) continue;
            j.estado = 2;
            sinPuntos.Add(j.nombre);
        }
        EmitirJugadores();
        string nombres = string.Join(", ", sinPuntos.ToArray());
        string texto = sinPuntos.Count == 0 ? Textos.En(Idioma.Espanol, "online.allSolved") : Textos.En(Idioma.Espanol, "online.missed", nombres);
        EnviarATodos("RESUL|" + Ronda + "|" + texto + "|" + (sinPuntos.Count == 0 ? "OK" : "MISS") + "|" + string.Join(",", sinPuntos.ToArray()));

        int vivos = 0;
        foreach (var j in Jugadores) if (j.Vivo) vivos++;
        bool fin = Ronda >= TotalRondas || vivos == 0;
        if (fin) tFin = Time.time + 3f;
        else tProximaRonda = Time.time + 3.5f;
    }

    void TerminarPartida()
    {
        // Los puntos deciden la clasificación, también para quienes fueron eliminados.
        var participantes = new List<JugadorInfo>(Jugadores);
        int maximo = -1;
        foreach (var j in participantes) maximo = Mathf.Max(maximo, j.puntos);
        var ganadores = participantes.FindAll(j => j.puntos == maximo);
        string codigo = ganadores.Count == 1 ? "WIN" : "TIEPTS";
        string dato = ganadores.Count == 1 ? ganadores[0].nombre : "";
        string texto = Textos.En(Idioma.Espanol, ganadores.Count == 1 ? "online.winner" : "online.tiePoints", dato);
        EnviarATodos("GANA|" + texto + "|" + codigo + "|" + dato);
    }

    void EmitirJugadores()
    {
        var partes = new List<string>();
        foreach (var j in Jugadores)
            partes.Add(j.id + "," + j.nombre + "," + (j.espectador ? 1 : 0) + "," + j.estado + "," + j.segundos.ToString("0.0", Inv) + "," +
                       j.rondaEliminado + "," + (j.desconectado ? 1 : 0) + "," + j.puntos);
        EnviarATodos("JUG|" + string.Join(";", partes.ToArray()));
    }

    // =====================================================================
    // Mensajes (todos pasan por aquí, también los que el anfitrión se manda a sí mismo)
    // =====================================================================
    void Procesar(ulong emisor, string msg)
    {
        string[] p = msg.Split('|');
        switch (p[0])
        {
            case "HOLA":    // jugador nuevo (anfitrión)
                if (!EsAnfitrion || p.Length < 2) break;
                var nuevo = Buscar(emisor);
                if (nuevo == null)
                {
                    if (Jugadores.Count >= MaxJugadores) break;
                    nuevo = new JugadorInfo { id = emisor };
                    Jugadores.Add(nuevo);
                }
                nuevo.nombre = Limpiar(p[1]);
                if (Estado == EstadoOnline.Jugando) { nuevo.espectador = true; nuevo.rondaEliminado = Ronda; }  // llega tarde: mira
                EmitirJugadores();
                break;

            case "HECHO":   // un jugador termina la ronda (anfitrión)
                if (!EsAnfitrion || !rondaAbierta || p.Length < 4) break;
                if (int.Parse(p[1], Inv) != Ronda) break;
                var jug = Buscar(emisor);
                if (jug == null || !jug.Vivo || jug.estado != 0) break;
                float segundos;
                if ((p[2] != "0" && p[2] != "1") || !float.TryParse(p[3], NumberStyles.Float, Inv, out segundos) ||
                    float.IsNaN(segundos) || float.IsInfinity(segundos) || segundos < 0f) break;
                jug.estado = p[2] == "1" ? 1 : 2;
                jug.segundos = segundos;
                // cuanto antes lo resuelva, más puntos (según el tiempo que le sobra)
                if (jug.estado == 1) jug.puntos += PuntosPorTiempo(segundos, TiempoTotal);
                EmitirJugadores();
                break;

            case "TAB":     // un jugador vivo manda sus cubos (anfitrión)
                if (!EsAnfitrion || p.Length < 3) break;
                if (int.Parse(p[1], Inv) != Ronda) break;
                var dueno = Buscar(emisor);
                if (dueno == null || !dueno.Vivo) break;
                tableros[emisor] = LimpiarCeldas(p[2]);
                tablerosCambiados.Add(emisor);
                break;

            case "TABS":    // tableros de los jugadores vivos (solo llegan a los eliminados)
                if (EsAnfitrion || p.Length < 3) break;
                if (int.Parse(p[1], Inv) != Ronda) break;
                bool cambioMirado = false;
                foreach (var parte in p[2].Split('/'))
                {
                    int igual = parte.IndexOf('=');
                    if (igual <= 0) continue;
                    if (!ulong.TryParse(parte.Substring(0, igual), NumberStyles.None, Inv, out ulong idTablero)) continue;
                    tableros[idTablero] = LimpiarCeldas(parte.Substring(igual + 1));
                    if (idTablero == espectando) cambioMirado = true;
                }
                if (cambioMirado) AplicarEspectado(false);
                break;

            case "JUG":     // lista de jugadores
                Jugadores.Clear();
                if (p.Length > 1 && p[1].Length > 0)
                    foreach (var parte in p[1].Split(';'))
                    {
                        var c = parte.Split(',');
                        if (c.Length < 7) continue;
                        Jugadores.Add(new JugadorInfo
                        {
                            id = ulong.Parse(c[0], Inv), nombre = c[1], espectador = c[2] == "1", estado = int.Parse(c[3], Inv),
                            segundos = float.Parse(c[4], Inv), rondaEliminado = int.Parse(c[5], Inv), desconectado = c[6] == "1",
                            puntos = c.Length > 7 ? int.Parse(c[7], Inv) : 0,
                        });
                    }
                if (!EsAnfitrion && Estado == EstadoOnline.Conectando && Buscar(MiId) != null)
                {
#if PUZLE_ONLINE
                    holaEnviado = true;
#endif
                    Estado = EstadoOnline.Sala;
                }
                ComprobarEspectador();
                break;

            case "RONDA":   // empieza una ronda
                if (p.Length < 6) break;
                Ronda = int.Parse(p[1], Inv);
                TiempoTotal = float.Parse(p[3], Inv);
                var puzle = new LevelData
                {
                    nombre = Textos.T("common.round", Ronda),
                    cubos = int.Parse(p[2], Inv),
                    mundo = int.Parse(p[4], Inv),
                    filas = p[5].Split('/'),
                };
                Estado = EstadoOnline.Jugando;
                Fase = FaseRonda.CuentaAtras;
                tInicioRonda = Time.time + CuentaAtras;
                yoTermine = !YoVivo;
                YoResolvi = false;
                MisSegundos = 0f;
                resultadoCodigo = resultadoNombres = resultadoLegacy = finalCodigo = finalNombre = finalLegacy = "";
                finalRonda = 0; ultimoConteo = 0;
                ui.CerrarMenus();
                gm.CargarPuzle(puzle);
                gm.Bloqueado = true;
                tableros.Clear();
                tablerosCambiados.Clear();
                tableroPendiente = false;
                ComprobarEspectador();
                break;

            case "RESUL":   // fin de ronda
                if (p.Length < 3) break;
                Fase = FaseRonda.Resultados;
                resultadoLegacy = p[2]; resultadoCodigo = p.Length > 3 ? p[3] : "";
                resultadoNombres = p.Length > 4 ? p[4].Replace(",", ", ") : "";
                if (resultadoCodigo.Length == 0 && p[2] == Textos.En(Idioma.Espanol, "online.allSolved")) resultadoCodigo = "OK";
                AudioJuego.Reproducir(Sonido.FinRonda);
                gm.Bloqueado = true;
                break;

            case "GANA":    // fin de la partida
                if (p.Length < 2) break;
                Estado = EstadoOnline.Fin;
                Fase = FaseRonda.Ninguna;
                espectando = SinEspectar;
                finalLegacy = p[1]; finalCodigo = p.Length > 2 ? p[2] : ""; finalNombre = p.Length > 3 ? p[3] : "";
                if (finalCodigo == "TIE" || finalCodigo == "SOLO") int.TryParse(finalNombre, NumberStyles.Integer, Inv, out finalRonda);
                if (finalCodigo.Length == 0 && p[1].StartsWith("¡Empate! Nadie sobrevive a la ronda ", System.StringComparison.Ordinal))
                { finalCodigo = "TIE"; int.TryParse(p[1].Substring("¡Empate! Nadie sobrevive a la ronda ".Length), NumberStyles.Integer, Inv, out finalRonda); }
                if (finalCodigo.Length == 0 && p[1].StartsWith("Has llegado a la ronda ", System.StringComparison.Ordinal))
                { finalCodigo = "SOLO"; int.TryParse(p[1].Substring("Has llegado a la ronda ".Length), NumberStyles.Integer, Inv, out finalRonda); }
                if (finalCodigo.Length == 0 && p[1].Length > 7 && p[1].StartsWith("¡", System.StringComparison.Ordinal) && p[1].EndsWith(" gana!", System.StringComparison.Ordinal))
                { finalCodigo = "WIN"; finalNombre = p[1].Substring(1, p[1].Length - 7); }
                gm.Bloqueado = true;
                break;
        }
    }

    // ---------- Reiniciar el estado al salir ----------
    void Reiniciar()
    {
        Estado = EstadoOnline.Inactivo;
        Fase = FaseRonda.Ninguna;
        Codigo = "";
        Direccion = "";
        direcciones = new string[0];
        indiceDireccion = 0;
        EsAnfitrion = false;
        EsLan = false;
        Ronda = 0;
        MiId = 0;
        YoResolvi = false;
        MisSegundos = 0f;
        yoTermine = false;
        LimpiarTextos();
        LimpiarError();
        Jugadores.Clear();
        rondaAbierta = false;
        tProximaRonda = -1f;
        tFin = -1f;
        espectando = SinEspectar;
        tableros.Clear();
        tablerosCambiados.Clear();
        tableroPendiente = false;
        if (gm != null) gm.Bloqueado = false;
    }

#if PUZLE_ONLINE
    // =====================================================================
    // Red: Netcode for GameObjects + Unity Transport.
    //  - Partidas normales: sesión de Unity (Lobby + Relay). El código de la sala es el de la sesión
    //    y el tráfico pasa por los servidores de Relay, así que funciona por Internet sin abrir puertos.
    //  - Pruebas automáticas (-lan-test): UDP directo en la red local, sin servicios externos.
    // =====================================================================
    const string Canal = "PuzleCultivos";
    const string SalaLlena = "La sala está llena (máximo 20 jugadores).";
    const float TiempoConexion = 10f;
    const float TiempoServicios = 25f;   // margen para iniciar sesión en Unity y entrar en la sala
    NetworkManager nm;
    UnityTransport transporte;
    readonly HashSet<ulong> aprobados = new HashSet<ulong>();
    bool registrado, holaEnviado, conectadoAntes, eventosRegistrados, aprobadoCliente;
    float inicioConexion, proximoHola;
    ISession sesion;
    int intento;            // invalida las operaciones asíncronas que el jugador ha cancelado
    static Task inicioServicios;

    void AsegurarNetworkManager()
    {
        if (nm != null && nm.ShutdownInProgress)
            throw new System.Exception("online.closing");
        if (NetworkManager.Singleton != null)
        {
            nm = NetworkManager.Singleton;
            transporte = nm.GetComponent<UnityTransport>();
            if (transporte == null) transporte = nm.gameObject.AddComponent<UnityTransport>();
        }
        else
        {
            var go = new GameObject("NetworkManager");
            DontDestroyOnLoad(go);
            transporte = go.AddComponent<UnityTransport>();
            nm = go.AddComponent<NetworkManager>();
        }

        nm.NetworkConfig = new NetworkConfig
        {
            NetworkTransport = transporte,
            EnableSceneManagement = false,   // todos están ya en la misma escena
            ConnectionApproval = true,       // limita la sala a MaxJugadores, incluido el anfitrión
        };
        nm.ConnectionApprovalCallback = AprobarConexion;
        if (!eventosRegistrados)
        {
            nm.OnClientConnectedCallback += AlConectarCliente;
            nm.OnClientDisconnectCallback += AlDesconectarCliente;
            nm.OnTransportFailure += AlFallarTransporte;
            eventosRegistrados = true;
        }
    }

    // Inicia Unity Services y una sesión anónima (sin cuentas). Se hace una sola vez por ejecución.
    static Task IniciarServicios()
    {
        if (inicioServicios == null || inicioServicios.IsFaulted || inicioServicios.IsCanceled)
            inicioServicios = IniciarServiciosAsync();
        return inicioServicios;
    }

    static async Task IniciarServiciosAsync()
    {
        if (UnityServices.State != ServicesInitializationState.Initialized)
        {
            var opciones = new InitializationOptions();
            // Un perfil distinto en cada ejecución permite abrir dos copias del juego en el mismo equipo.
            opciones.SetProfile("p" + System.Guid.NewGuid().ToString("N").Substring(0, 16));
            await UnityServices.InitializeAsync(opciones);
        }
        if (!AuthenticationService.Instance.IsSignedIn)
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
    }

    static string Explicar(System.Exception e)
    {
        while (e.InnerException != null) e = e.InnerException;
        string texto = string.IsNullOrEmpty(e.Message) ? e.GetType().Name : e.Message.Replace('\n', ' ').Trim();
        return texto.Length > 160 ? texto.Substring(0, 160) + "..." : texto;
    }

    // Los códigos de sesión solo tienen letras y cifras; se ignoran espacios y guiones.
    static string NormalizarCodigo(string entrada)
    {
        if (string.IsNullOrEmpty(entrada)) return null;
        var sb = new System.Text.StringBuilder();
        foreach (char c in entrada.Trim().ToUpperInvariant())
        {
            if (c == ' ' || c == '-') continue;
            if (!((c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9'))) return null;
            sb.Append(c);
        }
        return sb.Length >= 4 && sb.Length <= 16 ? sb.ToString() : null;
    }

    // lan = true: sala en la red local por IP (sin Internet). lan = false: sala online por Unity Relay.
    public void CrearSala(string nombre, bool lan = false)
    {
        if (Estado != EstadoOnline.Inactivo) return;
        LimpiarError();
        miNombre = Limpiar(nombre);
        if (lan || PruebaLan.Activa) CrearSalaLan();
        else CrearSalaOnline();
    }

    public void Unirse(string codigo, string nombre, bool lan = false)
    {
        if (Estado != EstadoOnline.Inactivo) return;
        LimpiarError();
        if (lan || PruebaLan.Activa) { miNombre = Limpiar(nombre); UnirseLan(codigo); return; }
        string limpio = NormalizarCodigo(codigo);
        if (limpio == null)
        {
            FijarError("online.badCode");
            return;
        }
        miNombre = Limpiar(nombre);
        UnirseOnline(limpio);
    }

    async void CrearSalaOnline()
    {
        int mio = ++intento;
        EsAnfitrion = true;
        EsLan = false;
        Estado = EstadoOnline.Conectando;
        try
        {
            AsegurarNetworkManager();
            aprobados.Clear();
            await IniciarServicios();
            if (mio != intento) return;
            var opciones = new SessionOptions { MaxPlayers = MaxJugadores, IsPrivate = true }.WithRelayNetwork();
            var nueva = await MultiplayerService.Instance.CreateSessionAsync(opciones);
            if (mio != intento) { CerrarSesion(nueva); return; }
            sesion = nueva;
            // La sesión arranca el anfitrión a través de Relay; se espera a que escuche.
            float limite = Time.realtimeSinceStartup + TiempoConexion;
            while (!nm.IsHost && Time.realtimeSinceStartup < limite) await Task.Delay(100);
            if (mio != intento) return;
            if (!nm.IsHost) throw new System.Exception(Textos.T("online.relayNoHost"));
            RegistrarMensajes();
            MiId = nm.LocalClientId;
            Codigo = sesion.Code;
            Direccion = "";
            Jugadores.Clear();
            Jugadores.Add(new JugadorInfo { id = MiId, nombre = miNombre });
            Estado = EstadoOnline.Sala;
            EmitirJugadores();
        }
        catch (System.Exception e)
        {
            if (mio != intento) return;
            Debug.LogWarning("No se pudo crear la sala online: " + e);
            if (e.Message == "online.closing") FallarConexion("online.closing");
            else FallarConexion("online.relayCreateFail", Explicar(e));
        }
    }

    async void UnirseOnline(string codigo)
    {
        int mio = ++intento;
        EsAnfitrion = false;
        EsLan = false;
        aprobadoCliente = false;
        holaEnviado = false;
        conectadoAntes = false;
        proximoHola = 0f;
        // mientras se inicia sesión y se busca la sala, la cuenta atrás de conexión espera
        inicioConexion = Time.realtimeSinceStartup + TiempoServicios;
        Codigo = codigo;
        Direccion = "";
        Jugadores.Clear();
        Estado = EstadoOnline.Conectando;
        try
        {
            AsegurarNetworkManager();
            await IniciarServicios();
            if (mio != intento) return;
            var nueva = await MultiplayerService.Instance.JoinSessionByCodeAsync(codigo);
            if (mio != intento) { CerrarSesion(nueva); return; }
            sesion = nueva;
            if (!string.IsNullOrEmpty(sesion.Code)) Codigo = sesion.Code;
            RegistrarMensajes();
            inicioConexion = Time.realtimeSinceStartup;
        }
        catch (System.Exception e)
        {
            if (mio != intento) return;
            Debug.LogWarning("No se pudo entrar en la sala online: " + e);
            if (e.Message == "online.closing") FallarConexion("online.closing");
            else FallarConexion("online.relayJoinFail", Explicar(e));
        }
    }

    async void CerrarSesion(ISession s)
    {
        if (s == null) return;
        try
        {
            if (s.IsHost) await s.AsHost().DeleteAsync();
            else await s.LeaveAsync();
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("No se pudo cerrar la sesión online: " + Explicar(e));
        }
    }

    // ---------- LAN directa (misma red, sin Internet; también la usan las pruebas automáticas) ----------
    void CrearSalaLan()
    {
        try
        {
            AsegurarNetworkManager();
            transporte.SetConnectionData("0.0.0.0", RedLan.Puerto, "0.0.0.0");
            EsAnfitrion = true;
            EsLan = true;
            aprobados.Clear();
            if (!nm.StartHost()) throw new System.Exception("online.portBusy");
            RegistrarMensajes();
            MiId = nm.LocalClientId;
            direcciones = RedLan.DireccionesLocales();
            indiceDireccion = 0;
            SeleccionarDireccion();
            Jugadores.Clear();
            Jugadores.Add(new JugadorInfo { id = MiId, nombre = miNombre });
            Estado = EstadoOnline.Sala;
            EmitirJugadores();
        }
        catch (System.Exception e)
        {
            if (e.Message == "online.closing") FallarConexion("online.closing");
            else if (e.Message == "online.portBusy") FallarConexion("online.portBusy", RedLan.Puerto);
            else FallarConexion("online.createFail", e.Message);
        }
    }

    void UnirseLan(string codigo)
    {
        if (!RedLan.IntentarDireccion(codigo, out string ip))
        {
            FijarError("online.badCodeLan");
            return;
        }
        try
        {
            AsegurarNetworkManager();
            transporte.SetConnectionData(ip, RedLan.Puerto, "0.0.0.0");
            EsAnfitrion = false;
            EsLan = true;
            aprobadoCliente = false;
            holaEnviado = false;
            conectadoAntes = false;
            inicioConexion = Time.realtimeSinceStartup;
            proximoHola = 0f;
            if (!nm.StartClient()) throw new System.Exception("online.startFail");
            RegistrarMensajes();
            Direccion = ip;
            Codigo = RedLan.Codigo(ip);
            Jugadores.Clear();
            Estado = EstadoOnline.Conectando;
        }
        catch (System.Exception e)
        {
            if (e.Message == "online.closing") FallarConexion("online.closing");
            else if (e.Message == "online.startFail") FallarConexion("online.startFail");
            else FallarConexion("online.joinFail", e.Message);
        }
    }

    void AprobarConexion(NetworkManager.ConnectionApprovalRequest solicitud, NetworkManager.ConnectionApprovalResponse respuesta)
    {
        respuesta.CreatePlayerObject = false;
        respuesta.Pending = false;
        if (solicitud.ClientNetworkId == NetworkManager.ServerClientId || aprobados.Contains(solicitud.ClientNetworkId) || aprobados.Count < MaxJugadores)
        {
            aprobados.Add(solicitud.ClientNetworkId);
            respuesta.Approved = true;
        }
        else
        {
            respuesta.Approved = false;
            respuesta.Reason = SalaLlena;
        }
    }

    public void Salir()
    {
        intento++;
        CerrarRed(true);
        Reiniciar();
        LimpiarError();
    }

    void CerrarRed(bool apagar)
    {
        Desregistrar();
        aprobados.Clear();
        holaEnviado = false;
        conectadoAntes = false;
        aprobadoCliente = false;
        if (apagar && nm != null && nm.IsListening && !nm.ShutdownInProgress) nm.Shutdown();
        if (sesion != null)
        {
            var anterior = sesion;
            sesion = null;
            CerrarSesion(anterior);
        }
    }

    void FallarConexion(string clave, params object[] valores)
    {
        bool estabaJugando = Estado == EstadoOnline.Jugando || Estado == EstadoOnline.Fin;
        intento++;
        CerrarRed(true);
        Reiniciar();
        FijarError(clave, valores);
        if (estabaJugando && gm != null) gm.VolverModoNormal();
        if (ui != null) ui.AbrirOnline();
    }

    void RegistrarMensajes()
    {
        if (registrado || nm.CustomMessagingManager == null) return;
        nm.CustomMessagingManager.RegisterNamedMessageHandler(Canal, AlRecibir);
        registrado = true;
    }

    void ActualizarRed()
    {
        if (Estado == EstadoOnline.Inactivo || nm == null) return;
        if (Estado == EstadoOnline.Conectando && !EsAnfitrion)
        {
            if (conectadoAntes && !holaEnviado && Time.realtimeSinceStartup >= proximoHola)
            {
                EnviarAlAnfitrion("HOLA|" + miNombre);
                proximoHola = Time.realtimeSinceStartup + 1f;
            }
            if (Time.realtimeSinceStartup - inicioConexion >= TiempoConexion)
            {
                if (EsLan) FallarConexion("online.timeoutConnect", RedLan.Puerto);
                else FallarConexion("online.relayTimeout");
            }
        }
    }

    void AlConectarCliente(ulong id)
    {
        if (EsAnfitrion || id != nm.LocalClientId) return;
        MiId = id;
        RegistrarMensajes();
        conectadoAntes = true;
        aprobadoCliente = true;
        proximoHola = 0f;
    }

    void Desregistrar()
    {
        if (nm == null) return;
        if (registrado && nm.CustomMessagingManager != null) nm.CustomMessagingManager.UnregisterNamedMessageHandler(Canal);
        if (eventosRegistrados)
        {
            nm.OnClientConnectedCallback -= AlConectarCliente;
            nm.OnClientDisconnectCallback -= AlDesconectarCliente;
            nm.OnTransportFailure -= AlFallarTransporte;
            eventosRegistrados = false;
        }
        nm.ConnectionApprovalCallback = null;
        registrado = false;
    }

    void AlFallarTransporte()
    {
        if (Estado == EstadoOnline.Inactivo) return;
        if (!EsLan) FallarConexion(EsAnfitrion ? "online.hostClosed" : "online.lost");
        else if (EsAnfitrion) FallarConexion("online.transportHost", RedLan.Puerto);
        else FallarConexion("online.transportClient", RedLan.Puerto);
    }

    void AlDesconectarCliente(ulong id)
    {
        if (EsAnfitrion)
        {
            aprobados.Remove(id);
            if (id == MiId)
            {
                if (Estado != EstadoOnline.Inactivo) FallarConexion("online.hostClosed");
                return;
            }
            var j = Buscar(id);
            if (j == null) return;
            if (Estado == EstadoOnline.Sala) Jugadores.Remove(j);
            else { j.desconectado = true; if (j.rondaEliminado == 0) j.rondaEliminado = Ronda; }
            EmitirJugadores();
            return;
        }

        if (Estado == EstadoOnline.Inactivo) return;
        string razon = nm.DisconnectReason;
        if (!string.IsNullOrEmpty(razon) && razon.IndexOf("La sala está llena", System.StringComparison.OrdinalIgnoreCase) >= 0)
            FallarConexion("online.full");
        else if (aprobadoCliente)
            FallarConexion("online.lost");
        else if (!EsLan)
            FallarConexion("online.relayTimeout");
        else
            FallarConexion("online.joinCheck");
    }

    void AlRecibir(ulong emisor, FastBufferReader lector)
    {
        string msg;
        lector.ReadValueSafe(out msg);
        if (string.IsNullOrEmpty(msg)) return;
        if (EsAnfitrion ? !(msg.StartsWith("HOLA|", System.StringComparison.Ordinal) || msg.StartsWith("HECHO|", System.StringComparison.Ordinal) ||
                            msg.StartsWith("TAB|", System.StringComparison.Ordinal))
                         : emisor != NetworkManager.ServerClientId) return;
        try { Procesar(emisor, msg); }
        catch (System.Exception e) { Debug.LogWarning("Mensaje no válido (" + msg + "): " + e.Message); }
    }

    void EnviarA(ulong cliente, string msg)
    {
        if (nm == null || !nm.IsConnectedClient || nm.CustomMessagingManager == null) return;
        using (var w = new FastBufferWriter(1024, Allocator.Temp, 65536))
        {
            w.WriteValueSafe(msg);
            nm.CustomMessagingManager.SendNamedMessage(Canal, cliente, w, NetworkDelivery.ReliableFragmentedSequenced);
        }
    }

    // Solo el anfitrión: se lo aplica a sí mismo y lo manda a los demás.
    void EnviarATodos(string msg)
    {
        Procesar(MiId, msg);
        if (nm == null || !nm.IsServer) return;
        foreach (var id in nm.ConnectedClientsIds)
            if (id != MiId) EnviarA(id, msg);
    }

    void EnviarAlAnfitrion(string msg)
    {
        if (EsAnfitrion) Procesar(MiId, msg);
        else EnviarA(NetworkManager.ServerClientId, msg);
    }

    // Solo el anfitrión: manda un mensaje a los jugadores eliminados que siguen conectados.
    void EnviarAEspectadores(string msg)
    {
        if (nm == null || !nm.IsServer) return;
        var conectados = new HashSet<ulong>(nm.ConnectedClientsIds);
        foreach (var j in Jugadores)
            if (!j.Vivo && !j.desconectado && j.id != MiId && conectados.Contains(j.id)) EnviarA(j.id, msg);
    }

    void OnDestroy()
    {
        CerrarRed(true);
    }
#else
    // Sin los paquetes de red: el menú lo explica y no hace nada más.
    public void CrearSala(string nombre, bool lan = false) { FijarError("online.missing"); }
    public void Unirse(string codigo, string nombre, bool lan = false) { FijarError("online.missing"); }
    public void Salir() { Reiniciar(); }
    void EnviarATodos(string msg) { Procesar(MiId, msg); }
    void EnviarAlAnfitrion(string msg) { Procesar(MiId, msg); }
    void EnviarAEspectadores(string msg) { }
#endif
}
