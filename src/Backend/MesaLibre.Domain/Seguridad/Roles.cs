// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autora: Irene Jiménez Rubio - 2026
// // ------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Text;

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

        /// <summary>Consulta juegos y gestiona su colección.</summary>
        public const string Usuario = "Usuario";
    }
}
