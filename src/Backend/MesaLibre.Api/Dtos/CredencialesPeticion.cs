// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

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
    [StringLength(50, ErrorMessage = "El nombre de usuario no puede superar los {1} caracteres")]
    public string NombreUsuario { get; set; } = string.Empty;

    [Required(ErrorMessage = "La contraseña es obligatoria")]
    [StringLength(100, ErrorMessage = "La contraseña no puede superar los {1} caracteres")]
    public string Contrasena { get; set; } = string.Empty;
}
