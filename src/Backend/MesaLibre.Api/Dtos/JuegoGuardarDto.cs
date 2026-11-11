// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autora: Irene Jiménez Rubio - 2026
// // ------------------------------------------------------------

using System.ComponentModel.DataAnnotations;

namespace MesaLibre.Api.Dtos;

/// <summary>
/// Lo que el cliente envía para crear o editar un juego.
/// No lleva Id (va en la URL) ni datos de BGG como valoraciones o ranking.
/// [ApiController] valida estas anotaciones y devuelve 400 solo, sin escribir código.
/// </summary>
public class JuegoGuardarDto
{
    [Required(ErrorMessage = "El nombre es obligatorio")]
    [StringLength(200)]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Descripcion { get; set; }

    [Range(1, 2100)]
    public int? AnioPublicacion { get; set; }

    [Url] public string? ImagenUrl { get; set; }

    [Range(1, 100)] public int MinJugadores { get; set; } = 1;
    [Range(1, 100)] public int MaxJugadores { get; set; } = 1;
    [Range(0, 10000)] public int MinDuracion { get; set; }
    [Range(0, 10000)] public int MaxDuracion { get; set; }
    [Range(0, 99)] public int EdadMinima { get; set; }
    [Range(0, 5)] public double Complejidad { get; set; }

    /// <summary>Por nombre. Si alguna no existe, se crea.</summary>
    public List<string> Categorias { get; set; } = new();
    public List<string> Mecanicas { get; set; } = new();
    public List<string> Disenadores { get; set; } = new();
}

