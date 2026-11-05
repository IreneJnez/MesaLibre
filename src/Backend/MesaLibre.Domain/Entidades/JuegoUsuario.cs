// ------------------------------------------------------------
// Proyecto: MesaLibre
// Autora: Irene Jiménez Rubio - 2026
// ------------------------------------------------------------

using MesaLibre.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace MesaLibre.Domain.Entidades
{
    /// <summary>
    /// Relación entre un usuario y un juego: si lo tiene o lo quiere, y sus notas.
    /// Clave compuesta: UsuarioId + JuegoId.
    /// </summary>
    public class JuegoUsuario
    {
        public int UsuarioId { get; set; }
        public Usuario Usuario { get; set; } = null!;
        public int JuegoId { get; set; }
        public Juego Juego { get; set; } = null!;
        public EstadoJuego Estado { get; set; }
        public string? Notas { get; set; }
        public DateTime FechaAnadido { get; set; } = DateTime.UtcNow;
    }
}
