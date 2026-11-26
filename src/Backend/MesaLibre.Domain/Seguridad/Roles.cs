// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

namespace MesaLibre.Domain.Seguridad
{
    /// <summary>
    /// Roles de la aplicación. Son constantes (y no un enum) porque viajan dentro del token
    /// como texto y se usan en [Authorize(Roles = Roles.Admin)], que necesita una constante.
    /// </summary>
    public class Roles
    {
        /// <summary>Puede hacer todo, incluida la importación del CSV.</summary>
        public const string Admin = "Admin";

        /// <summary>Consulta y gestiona juegos; no puede importar el CSV.</summary>
        public const string Usuario = "Usuario";
    }
}
