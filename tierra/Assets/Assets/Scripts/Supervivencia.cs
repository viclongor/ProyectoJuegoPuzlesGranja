using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
#if PUZLE_ONLINE
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
#endif

// Modo Supervivencia en LAN.
//  - Un jugador crea una sala y comparte su código o IP; los demás se unen desde la misma red.
//  - En cada ronda todos reciben el mismo puzle (lo genera el anfitrión) y tienen un tiempo límite.
//  - Quien no lo resuelve a tiempo pierde una vida. Con 0 vidas queda eliminado.
//  - Se juegan hasta diez rondas: 2 puntos al primero, 1 a los demás que resuelvan.
//  - Gana quien tenga más puntos; si todos son eliminados, la partida termina antes.
//  - Caben hasta MaxJugadores (20) por sala, contando al anfitrión.
//  - Quien queda eliminado puede mirar el tablero de cualquier jugador vivo: cada jugador vivo
//    manda sus cubos al anfitrión y este reenvía los tableros solo a los eliminados.
//
// La conexión usa Netcode for GameObjects y Unity Transport directamente por UDP, sin servicios externos.
// Los paquetes se declaran en Packages/manifest.json. El símbolo PUZLE_ONLINE se configura
// en ProjectSettings y el script Editor/ActivarOnline.cs lo mantiene sincronizado.

public class JugadorInfo
{
    public ulong id;
    public string nombre;
    public int vidas = Supervivencia.VidasIniciales;
    public int puntos;
    public int estado;            // 0 jugando, 1 resuelto, 2 falló esta ronda
    public float segundos;        // tiempo que tardó en resolver la ronda
    public int rondaEliminado;
    public bool desconectado;
    public bool Vivo { get { return vidas > 0 && !desconectado; } }
}

public enum EstadoOnline { Inactivo, Conectando, Sala, Jugando, Fin }
public enum FaseRonda { Ninguna, CuentaAtras, Jugando, Esperando, Resultados }

public class Supervivencia : MonoBehaviour
{
    public static Supervivencia I;
    public GameManager gm;
    public Interfaz ui;

    public const int VidasIniciales = 3;
    public const int MaxJugadores = 20;
    public const int TotalRondas = 10;
    public const float CuentaAtras = 3f;

    // ---------- Estado visible para la interfaz ----------
    public EstadoOnline Estado { get; private set; }
    public FaseRonda Fase { get; private set; }
    public string Codigo { get; private set; }
    public string Direccion { get; private set; }
    public bool TieneVariasDirecciones { get { return direcciones != null && direcciones.Length > 1; } }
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
            if (resultadoCodigo == "LOSE") return Textos.T("online.loseLife", resultadoNombres);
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
    bool primerResuelto;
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
        // Los mapas de supervivencia tienen como máximo 11 × 9 casillas.
        // 512 caracteres bastan para todas sus coordenadas y acotan cada mensaje.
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
        foreach (var j in Jugadores) { j.vidas = VidasIniciales; j.puntos = 0; j.estado = 0; j.segundos = 0f; j.rondaEliminado = 0; }
        semillaBase = Random.Range(1, int.MaxValue / 2);
        Ronda = 0;
        tFin = -1f;
        NuevaRonda();
    }

    void NuevaRonda()
    {
        int ronda = Ronda + 1;
        var p = GeneradorPuzles.GenerarCompeticion(ronda, semillaBase + ronda * 7919);
        primerResuelto = false;
        foreach (var j in Jugadores) { j.estado = 0; j.segundos = 0f; }
        EmitirJugadores();
        EnviarATodos("RONDA|" + ronda + "|" + p.cubos + "|" + p.tiempo.ToString("0.0", Inv) + "|" + p.mundo + "|" +
                     string.Join("/", p.filas));
        limiteRonda = Time.time + CuentaAtras + p.tiempo + 2f;   // margen para los mensajes lentos
        rondaAbierta = true;
    }

    bool TodosTerminaron()
    {
        foreach (var j in Jugadores) if (j.Vivo && j.estado == 0) return false;
        return true;
    }

    void CerrarRonda()
    {
        rondaAbierta = false;
        var pierden = new List<string>();
        foreach (var j in Jugadores)
        {
            if (!j.Vivo || j.estado == 1) continue;
            j.estado = 2;
            j.vidas--;
            pierden.Add(j.nombre);
            if (j.vidas <= 0) j.rondaEliminado = Ronda;
        }
        EmitirJugadores();
        // quien acaba de caer recibe enseguida todos los tableros para poder mirar
        tablerosCambiados.UnionWith(tableros.Keys);
        string nombres = string.Join(", ", pierden.ToArray());
        string texto = pierden.Count == 0 ? Textos.En(Idioma.Espanol, "online.allSolved") : Textos.En(Idioma.Espanol, "online.loseLife", nombres);
        EnviarATodos("RESUL|" + Ronda + "|" + texto + "|" + (pierden.Count == 0 ? "OK" : "LOSE") + "|" + string.Join(",", pierden.ToArray()));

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
            partes.Add(j.id + "," + j.nombre + "," + j.vidas + "," + j.estado + "," + j.segundos.ToString("0.0", Inv) + "," +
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
                if (Estado == EstadoOnline.Jugando) { nuevo.vidas = 0; nuevo.rondaEliminado = Ronda; }  // llega tarde: mira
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
                if (jug.estado == 1)
                {
                    jug.puntos += primerResuelto ? 1 : 2;
                    primerResuelto = true;
                }
                jug.segundos = segundos;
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
                            id = ulong.Parse(c[0], Inv), nombre = c[1], vidas = int.Parse(c[2], Inv), estado = int.Parse(c[3], Inv),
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
                if (resultadoCodigo.Length == 0 && p[2].StartsWith("Pierden una vida: ", System.StringComparison.Ordinal))
                { resultadoCodigo = "LOSE"; resultadoNombres = p[2].Substring("Pierden una vida: ".Length); }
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
    // Red LAN: Netcode for GameObjects + Unity Transport (UDP directo, sin servicios externos)
    // =====================================================================
    const string Canal = "PuzleCultivos";
    const string SalaLlena = "La sala está llena (máximo 20 jugadores).";
    const float TiempoConexion = 10f;
    NetworkManager nm;
    UnityTransport transporte;
    readonly HashSet<ulong> aprobados = new HashSet<ulong>();
    bool registrado, holaEnviado, conectadoAntes, eventosRegistrados, aprobadoCliente;
    float inicioConexion, proximoHola;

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

    public void CrearSala(string nombre)
    {
        if (Estado != EstadoOnline.Inactivo) return;
        LimpiarError();
        miNombre = Limpiar(nombre);
        try
        {
            AsegurarNetworkManager();
            transporte.SetConnectionData("0.0.0.0", RedLan.Puerto, "0.0.0.0");
            EsAnfitrion = true;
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

    public void Unirse(string codigo, string nombre)
    {
        if (Estado != EstadoOnline.Inactivo) return;
        LimpiarError();
        if (!RedLan.IntentarDireccion(codigo, out string ip))
        {
            FijarError("online.badCode");
            return;
        }
        miNombre = Limpiar(nombre);
        try
        {
            AsegurarNetworkManager();
            transporte.SetConnectionData(ip, RedLan.Puerto, "0.0.0.0");
            EsAnfitrion = false;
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
    }

    void FallarConexion(string clave, params object[] valores)
    {
        bool estabaJugando = Estado == EstadoOnline.Jugando || Estado == EstadoOnline.Fin;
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
                FallarConexion("online.timeoutConnect", RedLan.Puerto);
            }
        }
    }

    void AlConectarCliente(ulong id)
    {
        if (EsAnfitrion || id != nm.LocalClientId) return;
        MiId = id;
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
        if (EsAnfitrion) FallarConexion("online.transportHost", RedLan.Puerto);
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
    public void CrearSala(string nombre) { FijarError("online.missing"); }
    public void Unirse(string codigo, string nombre) { FijarError("online.missing"); }
    public void Salir() { Reiniciar(); }
    void EnviarATodos(string msg) { Procesar(MiId, msg); }
    void EnviarAlAnfitrion(string msg) { Procesar(MiId, msg); }
    void EnviarAEspectadores(string msg) { }
#endif
}
