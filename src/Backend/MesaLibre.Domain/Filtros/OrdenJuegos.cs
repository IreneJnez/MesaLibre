// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

namespace MesaLibre.Domain.Filtros;

public enum OrdenJuegos
{
    /// <summary>Ranking de BGG: el 1 primero.</summary>
    Ranking,
    /// <summary>Mejor valorados primero.</summary>
    Valoracion,
    Nombre,
    /// <summary>Más ligeros primero.</summary>
    Complejidad,
    /// <summary>Más recientes primero.</summary>
    AnioPublicacion
}
