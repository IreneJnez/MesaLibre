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
    /// Autor del juego (columna "designers").
    /// </summary>
    public class Disenador
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;

        public ICollection<Juego> Juegos { get; set; } = new List<Juego>();
    }
}
