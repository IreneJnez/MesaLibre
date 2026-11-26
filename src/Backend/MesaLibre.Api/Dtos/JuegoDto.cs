// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

namespace MesaLibre.Api.Dtos;

/// <summary>
/// Lo que la API devuelve de un juego. Categorías, mecánicas y diseñadores van como
/// listas de nombres: al cliente no le hacen falta los Id ni las tablas intermedias.
/// </summary>
public class JuegoDto
{
    public int Id { get; set; }
    public int BggId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public int? AnioPublicacion { get; set; }
    public string? Url { get; set; }
    public string? ImagenUrl { get; set; }

    public int MinJugadores { get; set; }
    public int MaxJugadores { get; set; }
    public int MinDuracion { get; set; }
    public int MaxDuracion { get; set; }
    public int EdadMinima { get; set; }
    public double Complejidad { get; set; }

    public double ValoracionMedia { get; set; }
    public int NumValoraciones { get; set; }
    public int RankingGeneral { get; set; }
    public decimal? PrecioAmazon { get; set; }

    public List<string> Categorias { get; set; } = new();
    public List<string> Mecanicas { get; set; } = new();
    public List<string> Disenadores { get; set; } = new();
}

