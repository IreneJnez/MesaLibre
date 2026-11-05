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
    /// Juego de mesa importado del CSV de BoardGameGeek.
    /// </summary>
    public class Juego
    {
        public int Id { get; set; }

        /// <summary>Id del juego en BoardGameGeek, sacado de la URL (boardgame/224517/...).</summary>
        public int BggId { get; set; }

        // --- Datos básicos ---
        public string Nombre { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public int? AnioPublicacion { get; set; }
        public string? Url { get; set; }
        public string? ImagenUrl { get; set; }

        // --- Partida ---
        public int MinJugadores { get; set; }
        public int MaxJugadores { get; set; }
        public int MinDuracion { get; set; }
        public int MaxDuracion { get; set; }

        public int EdadMinima { get; set; }

        /// <summary>Peso del juego en BGG, de 1 (ligero) a 5 (muy complejo).</summary>
        public double Complejidad { get; set; }

        // --- Valoración y popularidad ---
        public double ValoracionMedia { get; set; }
        public int NumValoraciones { get; set; }
        public int RankingGeneral { get; set; }
        public int Propietarios { get; set; }
        public int EnListaDeseos { get; set; }

        /// <summary>Precio en Amazon (USD). Falta en casi la mitad de los juegos.</summary>
        public decimal? PrecioAmazon { get; set; }

        // --- Relaciones (muchos a muchos) ---
        public ICollection<Categoria> Categorias { get; set; } = new List<Categoria>();
        public ICollection<Mecanica> Mecanicas { get; set; } = new List<Mecanica>();
        public ICollection<Disenador> Disenadores { get; set; } = new List<Disenador>();

        /// <summary>Usuarios que tienen o quieren este juego.</summary>
        public ICollection<JuegoUsuario> Usuarios { get; set; } = new List<JuegoUsuario>();
    }
}
