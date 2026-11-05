// ------------------------------------------------------------
// Proyecto: MesaLibre
// Autora: Irene Jiménez Rubio - 2026
// ------------------------------------------------------------
// ------------------------------------------------------------
// Proyecto: MesaLibre
// Autora: Irene Jiménez Rubio - 2026
// ------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Text;

namespace MesaLibre.Domain.Entidades
{
    /// <summary>
    /// Mecánica de juego: Hand Management, Tile Placement, Cooperative Game... (columna "mechanics", 190 distintas).
    /// </summary>
    public class Mecanica
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;

        public ICollection<Juego> Juegos { get; set; } = new List<Juego>();
    }
}
