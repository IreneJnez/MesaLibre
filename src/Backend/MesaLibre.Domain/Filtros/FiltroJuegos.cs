// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

namespace MesaLibre.Domain.Filtros;

/// <summary>
/// Criterios para buscar juegos. Todos son opcionales: si un campo es null, no filtra.
/// Lo usarán la API, los clientes y las herramientas del MCP.
/// </summary>
public class FiltroJuegos
{
    /// <summary>Texto a buscar en el nombre o la descripción.</summary>
    public string? Texto { get; set; }

    /// <summary>Juegos que admiten exactamente este número de jugadores.</summary>
    public int? Jugadores { get; set; }

    /// <summary>Juegos pensados para como mucho este número de jugadores (MaxJugadores menor o igual).</summary>
    public int? JugadoresMaximo { get; set; }

    /// <summary>Duración máxima en minutos: la partida más larga debe caber en este tiempo.</summary>
    public int? DuracionMaxima { get; set; }

    /// <summary>Edad del jugador más joven: juegos con EdadMinima menor o igual.</summary>
    public int? Edad { get; set; }

    public double? ComplejidadMinima { get; set; }
    public double? ComplejidadMaxima { get; set; }

    public double? ValoracionMinima { get; set; }

    /// <summary>Precio en Amazon (USD). Si se usa, los juegos sin precio quedan fuera.</summary>
    public decimal? PrecioMinimo { get; set; }
    public decimal? PrecioMaximo { get; set; }

    /// <summary>Nombre exacto de la categoría (ej. "Economic").</summary>
    public string? Categoria { get; set; }

    /// <summary>Nombre exacto de la mecánica (ej. "Cooperative Game").</summary>
    public string? Mecanica { get; set; }

    public OrdenJuegos Orden { get; set; } = OrdenJuegos.Ranking;

    /// <summary>Empieza en 1.</summary>
    public int Pagina { get; set; } = 1;

    public int TamanoPagina { get; set; } = 20;
}
