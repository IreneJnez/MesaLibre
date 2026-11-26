// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

namespace MesaLibre.Domain.Entidades
{
    /// <summary>
    /// Usuario de la aplicación (login con JWT).
    /// </summary>
    public class Usuario
    {
        public int Id { get; set; }
        public string NombreUsuario { get; set; } = string.Empty;

        /// <summary>Contraseña hasheada. Nunca se guarda en texto plano.</summary>
        public string PasswordHash { get; set; } = string.Empty;

        /// <summary>Roles.Admin o Roles.Usuario. Viaja dentro del token en el claim "role".</summary>
        public string Rol { get; set; } = Seguridad.Roles.Usuario;

        public DateTime FechaAlta { get; set; } = DateTime.UtcNow;
    }

}
