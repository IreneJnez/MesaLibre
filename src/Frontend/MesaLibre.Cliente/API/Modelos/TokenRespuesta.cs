// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

namespace MesaLibre.Cliente.Api.Modelos;

// Copia del DTO de la API: los clientes (consola y WPF) solo hablan con la API por HTTP
// y no conocen sus clases. El JSON se convierte en esta clase.

/// <summary>Respuesta de POST api/auth/login y api/auth/registro.</summary>
public class TokenRespuesta
{
    public string Token { get; set; } = string.Empty;
    public DateTime Expira { get; set; }
    public string NombreUsuario { get; set; } = string.Empty;
    public string Rol { get; set; } = string.Empty;
}
