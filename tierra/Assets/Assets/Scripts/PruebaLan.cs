using System;
using System.Globalization;
using UnityEngine;

// Solo se activa con argumentos explícitos; permite comprobar el ejecutable con varios procesos.
sealed class PruebaLan : MonoBehaviour
{
    Supervivencia sup;
    string modo, nombre;
    int objetivo;
    bool listo, unidos, ronda, pruebaPuntos, enviadoPuntos, puntosComprobados;
    float tUnidos, inicioPuntos;
    string ultimoError;

    // Con -lan-test la sala usa UDP directo en la red local en lugar de Unity Relay.
    public static bool Activa
    {
        get
        {
            string modo = Argumento("-lan-test");
            return modo == "host" || modo == "client";
        }
    }

    public static void Iniciar(Supervivencia sup)
    {
        string modo = Argumento("-lan-test");
        if (modo != "host" && modo != "client") return;
        var prueba = sup.gameObject.AddComponent<PruebaLan>();
        prueba.sup = sup;
        prueba.modo = modo;
        prueba.pruebaPuntos = Array.IndexOf(Environment.GetCommandLineArgs(), "-lan-points") >= 0;
        prueba.nombre = Argumento("-lan-name") ?? (modo == "host" ? "PruebaHost" : "PruebaCliente");
        if (!int.TryParse(Argumento("-lan-players"), NumberStyles.None, CultureInfo.InvariantCulture, out prueba.objetivo))
            prueba.objetivo = 2;
    }

    static string Argumento(string nombre)
    {
        string[] args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
            if (args[i] == nombre) return args[i + 1];
        return null;
    }

    void Start()
    {
        if (modo == "host") sup.CrearSala(nombre);
        else sup.Unirse(Argumento("-lan-address") ?? "127.0.0.1", nombre);
    }

    void Update()
    {
        if (!string.IsNullOrEmpty(sup.Error) && sup.Error != ultimoError)
        {
            ultimoError = sup.Error;
            Debug.LogError("LAN_TEST_ERROR " + sup.Error);
        }

        if (modo == "host")
        {
            if (!listo && sup.Estado == EstadoOnline.Sala && !string.IsNullOrEmpty(sup.Codigo))
            {
                listo = true;
                Debug.Log("LAN_TEST_HOST_READY " + sup.Codigo + " " + sup.Direccion);
            }
            if (!unidos && sup.Estado == EstadoOnline.Sala && sup.Jugadores.Count >= objetivo)
            {
                if (tUnidos == 0f) tUnidos = Time.realtimeSinceStartup + 0.5f;
                if (Time.realtimeSinceStartup >= tUnidos)
                {
                    unidos = true;
                    Debug.Log("LAN_TEST_HOST_JOINED " + sup.Jugadores.Count);
                    sup.Empezar();
                }
            }
            if (!ronda && sup.Estado == EstadoOnline.Jugando && sup.Ronda == 1)
            {
                ronda = true;
                Debug.Log("LAN_TEST_HOST_ROUND " + Firma());
            }
        }
        else
        {
            if (!unidos && sup.Yo != null && (sup.Estado == EstadoOnline.Sala || sup.Estado == EstadoOnline.Jugando))
            {
                unidos = true;
                Debug.Log("LAN_TEST_CLIENT_JOINED " + nombre);
            }
            if (!ronda && sup.Estado == EstadoOnline.Jugando && sup.Ronda == 1)
            {
                ronda = true;
                Debug.Log("LAN_TEST_CLIENT_ROUND " + nombre + " " + Firma());
            }
        }
    }

    void LateUpdate()
    {
        if (!pruebaPuntos || puntosComprobados || sup.Ronda != 1) return;
        if (sup.Fase == FaseRonda.Jugando && !enviadoPuntos)
        {
            if (inicioPuntos == 0f) inicioPuntos = Time.realtimeSinceStartup;
            float espera = modo == "host" ? 0.5f : (nombre == "Codigo" ? 1.5f : 2.5f);
            if (Time.realtimeSinceStartup - inicioPuntos >= espera)
            {
                enviadoPuntos = true;
                if (nombre == "IP")
                {
                    var enviar = typeof(Supervivencia).GetMethod("EnviarAlAnfitrion", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                    enviar.Invoke(sup, new object[] { "HECHO|1|0|0" });
                }
                else sup.AlResolver();
            }
        }
        if (sup.Fase != FaseRonda.Resultados) return;
        var host = sup.Jugadores.Find(j => j.nombre == "PruebaHost");
        var codigo = sup.Jugadores.Find(j => j.nombre == "Codigo");
        var ip = sup.Jugadores.Find(j => j.nombre == "IP");
        puntosComprobados = true;
        // Puntos según el tiempo que sobra: quien resuelve antes suma más; quien no lo resuelve suma 0 y sigue jugando.
        if (host == null || codigo == null || ip == null || ip.puntos != 0 || !ip.Vivo || ip.estado != 2 ||
            host.puntos < Supervivencia.PuntosMinimos || codigo.puntos < Supervivencia.PuntosMinimos || host.puntos < codigo.puntos ||
            host.puntos > Supervivencia.PuntosMaximos)
            Debug.LogError("LAN_TEST_ERROR puntuación no sincronizada");
        else Debug.Log("LAN_TEST_POINTS_OK " + nombre);
    }

    string Firma()
    {
        var datos = sup.gm.DatosActuales;
        return datos.cubos + ":" + datos.mundo + ":" + string.Join("/", datos.filas);
    }
}
