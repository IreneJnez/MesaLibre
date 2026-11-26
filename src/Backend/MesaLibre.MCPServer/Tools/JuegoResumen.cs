// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

using MesaLibre.Domain.Entidades;

namespace MesaLibre.MCPServer.Tools
{
    public class JuegoResumen
    {
        public string Nombre { get; set; } = string.Empty;
        public int? Anio { get; set; }

        /// <summary>Ejemplo: "2-4" o "2" si el mínimo y el máximo coinciden.</summary>
        public string Jugadores { get; set; } = string.Empty;

        /// <summary>Ejemplo: "60-120 min" o "30 min".</summary>
        public string Duracion { get; set; } = string.Empty;

        public int EdadMinima { get; set; }
        public double Complejidad { get; set; }
        public double Valoracion { get; set; }
        public int Ranking { get; set; }
        public decimal? PrecioUsd { get; set; }

        /// <summary>Convierte la entidad Juego (con todas sus columnas) en este resumen pequeño.</summary>
        public static JuegoResumen Desde(Juego j)
        {
            return new JuegoResumen
            {
                Nombre = j.Nombre,
                Anio = j.AnioPublicacion,
                Jugadores = j.MinJugadores == j.MaxJugadores ? $"{j.MinJugadores}" : $"{j.MinJugadores}-{j.MaxJugadores}",
                Duracion = j.MinDuracion == j.MaxDuracion ? $"{j.MinDuracion} min" : $"{j.MinDuracion}-{j.MaxDuracion} min",
                EdadMinima = j.EdadMinima,
                Complejidad = Math.Round(j.Complejidad, 2),
                Valoracion = Math.Round(j.ValoracionMedia, 2),
                Ranking = j.RankingGeneral,
                PrecioUsd = j.PrecioAmazon
            };
        }
    }

}
