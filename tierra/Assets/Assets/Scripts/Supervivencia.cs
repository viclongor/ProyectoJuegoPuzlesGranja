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
//  - Gana el último que sigue vivo (si juegas solo, se cuenta hasta qué ronda llegas).
//
// La conexión usa Netcode for GameObjects y Unity Transport directamente por UDP, sin servicios externos.
// Los paquetes se declaran en Packages/manifest.json. El símbolo PUZLE_ONLINE se configura
// en ProjectSettings y el script Editor/ActivarOnline.cs lo mantiene sincronizado.

public class JugadorInfo
{
    public ulong id;
    public string nombre;
    public int vidas = Supervivencia.VidasIniciales;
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
    public const int MaxJugadores = 4;
    public const float CuentaAtras = 3f;

    // ---------- Estado visible para la interfaz ----------
    public EstadoOnline Estado { get; private set; }
    public FaseRonda Fase { get; private set; }
    public string Codigo { get; private set; }
    public string Direccion { get; private set; }
    public bool TieneVariasDirecciones { get { return direcciones != null && direcciones.Length > 1; } }
    public bool EsAnfitrion { get; private set; }
    public string Error { get; private set; }
    public int Ronda { get; private set; }
    public float TiempoTotal { get; private set; }
    public string TextoResultados { get; private set; }
    public string TextoFinal { get; private set; }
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

#if PUZLE_ONLINE
    public bool Disponible { get { return true; } }
#else
    public bool Disponible { get { return false; } }
#endif

    // ---------- Interno ----------
    float tInicioRonda;     // cuándo empieza a correr el tiempo (después de la cuenta atrás)
    bool yoTermine;
    string miNombre = "Jugador";
    string[] direcciones = new string[0];
    int indiceDireccion;

    // solo anfitrión
    bool rondaAbierta;
    float limiteRonda, tProximaRonda = -1f, tFin = -1f;
    int jugadoresAlEmpezar, semillaBase;

    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    void Awake()
    {
        I = this;
        Codigo = ""; Direccion = ""; Error = ""; TextoResultados = ""; TextoFinal = "";
    }

    void Start()
    {
        PruebaLan.Iniciar(this);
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
        if (string.IsNullOrEmpty(s)) return "Jugador";
        var sb = new System.Text.StringBuilder();
        foreach (char c in s.Trim())
            if (c != '|' && c != ';' && c != ',' && c != '/' && !char.IsControl(c)) sb.Append(c);
        string r = sb.ToString();
        if (r.Length == 0) r = "Jugador";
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

    void Update()
    {
        // --- lado de cada jugador ---
        if (Estado == EstadoOnline.Jugando)
        {
            if (Fase == FaseRonda.CuentaAtras && Time.time >= tInicioRonda)
            {
                Fase = YoVivo ? FaseRonda.Jugando : FaseRonda.Esperando;
                gm.Bloqueado = !YoVivo;
            }
            if (Fase == FaseRonda.Jugando && !yoTermine && TiempoRestante <= 0f)
            {
                yoTermine = true;
                gm.Bloqueado = true;
                Fase = FaseRonda.Esperando;
                EnviarAlAnfitrion("HECHO|" + Ronda + "|0|0");
            }
        }

        // --- lado del anfitrión ---
        if (EsAnfitrion)
        {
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
        foreach (var j in Jugadores) { j.vidas = VidasIniciales; j.estado = 0; j.segundos = 0f; j.rondaEliminado = 0; }
        jugadoresAlEmpezar = Jugadores.Count;
        semillaBase = Random.Range(1, int.MaxValue / 2);
        Ronda = 0;
        tFin = -1f;
        NuevaRonda();
    }

    void NuevaRonda()
    {
        int ronda = Ronda + 1;
        var p = GeneradorPuzles.Generar(ronda, semillaBase + ronda * 7919);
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
        string texto = pierden.Count == 0 ? "¡Todos lo han resuelto a tiempo!" : "Pierden una vida: " + string.Join(", ", pierden.ToArray());
        EnviarATodos("RESUL|" + Ronda + "|" + texto);

        int vivos = 0;
        foreach (var j in Jugadores) if (j.Vivo) vivos++;
        bool fin = jugadoresAlEmpezar > 1 ? vivos <= 1 : vivos == 0;
        if (fin) tFin = Time.time + 3f;
        else tProximaRonda = Time.time + 3.5f;
    }

    void TerminarPartida()
    {
        var vivos = Jugadores.FindAll(j => j.Vivo);
        string texto;
        if (jugadoresAlEmpezar > 1)
            texto = vivos.Count == 1 ? "¡" + vivos[0].nombre + " gana!" : "¡Empate! Nadie sobrevive a la ronda " + Ronda;
        else
            texto = "Has llegado a la ronda " + Ronda;
        EnviarATodos("GANA|" + texto);
    }

    void EmitirJugadores()
    {
        var partes = new List<string>();
        foreach (var j in Jugadores)
            partes.Add(j.id + "," + j.nombre + "," + j.vidas + "," + j.estado + "," + j.segundos.ToString("0.0", Inv) + "," +
                       j.rondaEliminado + "," + (j.desconectado ? 1 : 0));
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
                jug.estado = p[2] == "1" ? 1 : 2;
                jug.segundos = float.Parse(p[3], Inv);
                EmitirJugadores();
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
                        });
                    }
                if (!EsAnfitrion && Estado == EstadoOnline.Conectando && Buscar(MiId) != null)
                {
#if PUZLE_ONLINE
                    holaEnviado = true;
#endif
                    Estado = EstadoOnline.Sala;
                }
                break;

            case "RONDA":   // empieza una ronda
                if (p.Length < 6) break;
                Ronda = int.Parse(p[1], Inv);
                TiempoTotal = float.Parse(p[3], Inv);
                var puzle = new LevelData
                {
                    nombre = "Ronda " + Ronda,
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
                TextoResultados = "";
                ui.CerrarMenus();
                gm.CargarPuzle(puzle);
                gm.Bloqueado = true;
                break;

            case "RESUL":   // fin de ronda
                if (p.Length < 3) break;
                Fase = FaseRonda.Resultados;
                TextoResultados = p[2];
                gm.Bloqueado = true;
                break;

            case "GANA":    // fin de la partida
                if (p.Length < 2) break;
                Estado = EstadoOnline.Fin;
                Fase = FaseRonda.Ninguna;
                TextoFinal = p[1];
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
        TextoResultados = "";
        TextoFinal = "";
        Jugadores.Clear();
        rondaAbierta = false;
        tProximaRonda = -1f;
        tFin = -1f;
        if (gm != null) gm.Bloqueado = false;
    }

#if PUZLE_ONLINE
    // =====================================================================
    // Red LAN: Netcode for GameObjects + Unity Transport (UDP directo, sin servicios externos)
    // =====================================================================
    const string Canal = "PuzleCultivos";
    const string SalaLlena = "La sala está llena (máximo 4 jugadores).";
    const float TiempoConexion = 10f;
    NetworkManager nm;
    UnityTransport transporte;
    readonly HashSet<ulong> aprobados = new HashSet<ulong>();
    bool registrado, holaEnviado, conectadoAntes, eventosRegistrados, aprobadoCliente;
    float inicioConexion, proximoHola;

    void AsegurarNetworkManager()
    {
        if (nm != null && nm.ShutdownInProgress)
            throw new System.Exception("La sala anterior aún se está cerrando. Espera unos segundos y vuelve a intentarlo.");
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
            ConnectionApproval = true,       // limita la sala a cuatro jugadores, incluido el anfitrión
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
        Error = "";
        miNombre = Limpiar(nombre);
        try
        {
            AsegurarNetworkManager();
            transporte.SetConnectionData("0.0.0.0", RedLan.Puerto, "0.0.0.0");
            EsAnfitrion = true;
            aprobados.Clear();
            if (!nm.StartHost()) throw new System.Exception("No se pudo abrir el puerto UDP " + RedLan.Puerto + ". Comprueba que no haya otra sala abierta en este equipo y que el cortafuegos lo permita.");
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
            FallarConexion("No se pudo crear la sala LAN: " + e.Message);
        }
    }

    public void Unirse(string codigo, string nombre)
    {
        if (Estado != EstadoOnline.Inactivo) return;
        Error = "";
        if (!RedLan.IntentarDireccion(codigo, out string ip))
        {
            Error = "Escribe el código de 7 caracteres o la IP del anfitrión (ej. 192.168.1.42).";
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
            if (!nm.StartClient()) throw new System.Exception("No se pudo iniciar la conexión LAN.");
            RegistrarMensajes();
            Direccion = ip;
            Codigo = RedLan.Codigo(ip);
            Jugadores.Clear();
            Estado = EstadoOnline.Conectando;
        }
        catch (System.Exception e)
        {
            FallarConexion("No se pudo entrar en la sala: " + e.Message);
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
        Error = "";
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

    void FallarConexion(string mensaje)
    {
        bool estabaJugando = Estado == EstadoOnline.Jugando || Estado == EstadoOnline.Fin;
        CerrarRed(true);
        Reiniciar();
        Error = mensaje;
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
                FallarConexion("No se pudo conectar. Comprueba el código o IP, que el anfitrión haya creado la sala y que ambos estén en la misma red. Permite UDP " + RedLan.Puerto + " en el cortafuegos.");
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
        if (EsAnfitrion) FallarConexion("No se pudo abrir la sala LAN. Comprueba que el puerto UDP " + RedLan.Puerto + " esté libre y permitido en el cortafuegos.");
        else FallarConexion("No se pudo conectar con el anfitrión. Comprueba la IP y el puerto UDP " + RedLan.Puerto + ".");
    }

    void AlDesconectarCliente(ulong id)
    {
        if (EsAnfitrion)
        {
            aprobados.Remove(id);
            if (id == MiId)
            {
                if (Estado != EstadoOnline.Inactivo) FallarConexion("Se cerró la conexión del anfitrión.");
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
            FallarConexion(SalaLlena);
        else if (aprobadoCliente)
            FallarConexion("Se perdió la conexión con el anfitrión.");
        else
            FallarConexion("No se pudo entrar en la sala. Comprueba el código o IP y que el anfitrión tenga la sala abierta en la misma red.");
    }

    void AlRecibir(ulong emisor, FastBufferReader lector)
    {
        string msg;
        lector.ReadValueSafe(out msg);
        if (string.IsNullOrEmpty(msg)) return;
        if (EsAnfitrion ? !(msg.StartsWith("HOLA|", System.StringComparison.Ordinal) || msg.StartsWith("HECHO|", System.StringComparison.Ordinal))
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

    void OnDestroy()
    {
        CerrarRed(true);
    }
#else
    // Sin los paquetes de red: el menú lo explica y no hace nada más.
    const string FaltanPaquetes = "Esta compilación no incluye el modo online. Usa una versión actualizada del juego (ver README.md).";
    public void CrearSala(string nombre) { Error = FaltanPaquetes; }
    public void Unirse(string codigo, string nombre) { Error = FaltanPaquetes; }
    public void Salir() { Reiniciar(); }
    void EnviarATodos(string msg) { Procesar(MiId, msg); }
    void EnviarAlAnfitrion(string msg) { Procesar(MiId, msg); }
#endif
}
