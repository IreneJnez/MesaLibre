// ------------------------------------------------------------
// Proyecto: MesaLibre
// Autora: Irene Jiménez Rubio - 2026
// ------------------------------------------------------------

using System.ComponentModel.DataAnnotations;

namespace MesaLibre.Api.Dtos;

/// <summary>
/// Cuerpo de POST api/auth/login y POST api/auth/registro:
/// { "nombreUsuario": "...", "contrasena": "..." }
/// La longitud mínima solo se exige al registrarse (se comprueba en AuthController).
/// </summary>
public class CredencialesPeticion
{
    [Required(ErrorMessage = "El nombre de usuario es obligatorio")]
    [StringLength(50)]
    public string NombreUsuario { get; set; } = string.Empty;

    [Required(ErrorMessage = "La contraseña es obligatoria")]
    [StringLength(100)]
    public string Contrasena { get; set; } = string.Empty;
}
