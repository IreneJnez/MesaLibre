// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

namespace MesaLibre.Api.Seguridad;

/// <summary>
/// Sección "Jwt" del appsettings.json.
/// </summary>
public class JwtOpciones
{
    public const string Seccion = "Jwt";

    /// <summary>Quién emite el token (iss). La API comprueba que coincide.</summary>
    public string Emisor { get; set; } = "MesaLibre.Api";

    /// <summary>Para quién es el token (aud): los clientes consola, WPF y MAUI.</summary>
    public string Audiencia { get; set; } = "MesaLibre.Clientes";

    /// <summary>Clave secreta para firmar con HMAC-SHA256. Mínimo 32 caracteres.</summary>
    public string Clave { get; set; } = string.Empty;

    /// <summary>Minutos de validez del token desde el login.</summary>
    public int MinutosExpiracion { get; set; } = 60;
}
