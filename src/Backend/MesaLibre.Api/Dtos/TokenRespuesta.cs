// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

namespace MesaLibre.Api.Dtos;

/// <summary>
/// Lo que devuelve el login: el token y cuándo caduca.
/// El cliente lo guarda y lo envía en cada petición: Authorization: Bearer {Token}
/// </summary>
public class TokenRespuesta
{
    public string Token { get; set; } = string.Empty;
    public string TipoToken { get; set; } = "Bearer";

    /// <summary>Fecha de expiración en UTC. Pasada esta hora, la API responde 401.</summary>
    public DateTime Expira { get; set; }

    public int ExpiraEnSegundos { get; set; }

    public string NombreUsuario { get; set; } = string.Empty;
    public string Rol { get; set; } = string.Empty;
}
