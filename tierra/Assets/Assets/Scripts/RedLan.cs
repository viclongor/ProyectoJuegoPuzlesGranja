using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

// Direcciones IPv4 y códigos de sala locales. No usa DNS, difusión ni servicios externos.
static class RedLan
{
    public const ushort Puerto = 7777;
    const string Digitos = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ";

    public static string[] DireccionesLocales()
    {
        var prioridades = new Dictionary<string, int>();
        try
        {
            foreach (var interfaz in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (interfaz.OperationalStatus != OperationalStatus.Up ||
                    interfaz.NetworkInterfaceType == NetworkInterfaceType.Loopback ||
                    interfaz.NetworkInterfaceType == NetworkInterfaceType.Tunnel)
                    continue;

                string nombre = (interfaz.Name + " " + interfaz.Description).ToLowerInvariant();
                bool esVirtual = nombre.Contains("docker") || nombre.Contains("veth") || nombre.Contains("virbr") ||
                                 nombre.Contains("vmnet") || nombre.Contains("vbox") || nombre.Contains("virtual") ||
                                 nombre.Contains("tailscale") || nombre.StartsWith("br-") || nombre.StartsWith("wg");
                foreach (var unicast in interfaz.GetIPProperties().UnicastAddresses)
                {
                    var ip = unicast.Address;
                    if (ip.AddressFamily != AddressFamily.InterNetwork || IPAddress.IsLoopback(ip)) continue;
                    string texto = ip.ToString();
                    if (!EsUnicast(texto)) continue;
                    int prioridad = Prioridad(texto) + (esVirtual ? 10 : 0);
                    if (!prioridades.TryGetValue(texto, out int anterior) || prioridad < anterior) prioridades[texto] = prioridad;
                }
            }
        }
        catch (Exception)
        {
            // Algunas plataformas no permiten enumerar interfaces; se puede escribir la IP manualmente.
        }

        var resultado = new List<string>(prioridades.Keys);
        resultado.Sort((a, b) => prioridades[a].CompareTo(prioridades[b]));
        if (resultado.Count == 0) resultado.Add("127.0.0.1");
        return resultado.ToArray();
    }

    static int Prioridad(string ip)
    {
        var partes = ip.Split('.');
        int a = int.Parse(partes[0], CultureInfo.InvariantCulture);
        int b = int.Parse(partes[1], CultureInfo.InvariantCulture);
        if (a == 192 && b == 168) return 0;
        if (a == 10) return 1;
        if (a == 172 && b >= 16 && b <= 31) return 2;
        if (a == 169 && b == 254) return 4;
        return 3;
    }

    public static bool EsLoopback(string ip)
    {
        return ip != null && ip.StartsWith("127.", StringComparison.Ordinal);
    }

    public static string Codigo(string ip)
    {
        if (!EsUnicast(ip)) return null;
        var partes = ip.Split('.');
        uint valor = 0;
        foreach (var parte in partes)
            valor = unchecked((valor << 8) | byte.Parse(parte, CultureInfo.InvariantCulture));

        var codigo = new char[7];
        for (int i = codigo.Length - 1; i >= 0; i--)
        {
            codigo[i] = Digitos[(int)(valor % 36)];
            valor /= 36;
        }
        return new string(codigo);
    }

    // Acepta una IPv4 (192.168.1.42) o el código de siete caracteres que muestra el anfitrión.
    public static bool IntentarDireccion(string entrada, out string ip)
    {
        ip = null;
        if (string.IsNullOrWhiteSpace(entrada)) return false;
        entrada = entrada.Trim().ToUpperInvariant();
        if (entrada.IndexOf('.') >= 0)
        {
            if (!EsUnicast(entrada)) return false;
            var partes = entrada.Split('.');
            ip = string.Join(".", Array.ConvertAll(partes, p => byte.Parse(p, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture)));
            return true;
        }

        if (entrada.Length != 7) return false;
        uint valor = 0;
        foreach (char c in entrada)
        {
            int digito = Digitos.IndexOf(c);
            if (digito < 0) return false;
            ulong siguiente = (ulong)valor * 36 + (uint)digito;
            if (siguiente > uint.MaxValue) return false;
            valor = (uint)siguiente;
        }
        ip = ((valor >> 24) & 255) + "." + ((valor >> 16) & 255) + "." + ((valor >> 8) & 255) + "." + (valor & 255);
        if (EsUnicast(ip)) return true;
        ip = null;
        return false;
    }

    static bool EsUnicast(string ip)
    {
        if (string.IsNullOrEmpty(ip)) return false;
        string[] partes = ip.Split('.');
        if (partes.Length != 4) return false;
        byte primero = 0;
        for (int i = 0; i < partes.Length; i++)
        {
            string parte = partes[i];
            if (parte.Length == 0 || parte.Length > 3) return false;
            foreach (char c in parte) if (c < '0' || c > '9') return false;
            if (!byte.TryParse(parte, NumberStyles.None, CultureInfo.InvariantCulture, out byte valor)) return false;
            if (i == 0) primero = valor;
        }
        return primero > 0 && primero < 224 && ip != "255.255.255.255";
    }
}
