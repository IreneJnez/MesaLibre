// // ------------------------------------------------------------
// Proyecto: MesaLibre
// Autora: Irene Jiménez Rubio - 2026
// ------------------------------------------------------------

using System.Net;

namespace MesaLibre.Console.Api;

/// <summary>
/// Error devuelto por la API (4xx/5xx) o falta de conexión, con un mensaje listo para enseñar.
/// </summary>
public class ApiException(string mensaje, HttpStatusCode? estado = null) : Exception(mensaje)
{
    /// <summary>Null si ni siquiera se pudo conectar con la API.</summary>
    public HttpStatusCode? Estado { get; } = estado;

    public bool SinAutorizacion => Estado == HttpStatusCode.Unauthorized;
}
