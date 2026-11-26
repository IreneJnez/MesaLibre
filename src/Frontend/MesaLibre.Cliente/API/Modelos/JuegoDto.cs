// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

namespace MesaLibre.Cliente.Api.Modelos;

// Copia del DTO de la API: los clientes (consola y WPF) solo hablan con la API por HTTP
// y no conocen sus clases. El JSON se convierte en esta clase.

/// <summary>Un juego tal y como lo devuelve GET api/juegos.</summary>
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

    // Propiedades calculadas para mostrar (consola y WPF). Son de solo lectura:
    // no vienen en el JSON y el deserializador las ignora.

    /// <summary>"2–4", o "2" si mínimo y máximo coinciden.</summary>
    public string Jugadores => Rango(MinJugadores, MaxJugadores);

    /// <summary>"60–120" (minutos), o "60" si mínimo y máximo coinciden.</summary>
    public string Duracion => Rango(MinDuracion, MaxDuracion);

    private static string Rango(int minimo, int maximo) =>
        minimo == maximo ? $"{minimo}" : $"{minimo}–{maximo}";
}
