// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

using System.ComponentModel.DataAnnotations;

namespace MesaLibre.Api.Dtos;

/// <summary>
/// Lo que el cliente envía para crear o editar un juego.
/// No lleva Id (va en la URL) ni datos de BGG como valoraciones o ranking.
/// [ApiController] valida estas anotaciones y Validate() y devuelve 400 solo, sin escribir código.
/// </summary>
public class JuegoGuardarDto : IValidatableObject
{
    // Mensajes en español: sin ErrorMessage, .NET los da en inglés ("The field X must be between...").
    // En los mensajes, {1} y {2} son el mínimo y el máximo del Range; {1} en StringLength es la longitud máxima.

    [Required(ErrorMessage = "El nombre es obligatorio")]
    [StringLength(200, ErrorMessage = "El nombre no puede superar los {1} caracteres")]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(2000, ErrorMessage = "La descripción no puede superar los {1} caracteres")]
    public string? Descripcion { get; set; }

    [Range(1, 2100, ErrorMessage = "El año debe estar entre {1} y {2}")]
    public int? AnioPublicacion { get; set; }

    [Url(ErrorMessage = "La URL de la imagen no es válida (debe empezar por http:// o https://)")]
    public string? ImagenUrl { get; set; }

    [Range(1, 100, ErrorMessage = "El mínimo de jugadores debe estar entre {1} y {2}")]
    public int MinJugadores { get; set; } = 1;

    [Range(1, 100, ErrorMessage = "El máximo de jugadores debe estar entre {1} y {2}")]
    public int MaxJugadores { get; set; } = 1;

    [Range(0, 10000, ErrorMessage = "La duración mínima debe estar entre {1} y {2} minutos")]
    public int MinDuracion { get; set; }

    [Range(0, 10000, ErrorMessage = "La duración máxima debe estar entre {1} y {2} minutos")]
    public int MaxDuracion { get; set; }

    [Range(0, 99, ErrorMessage = "La edad mínima debe estar entre {1} y {2}")]
    public int EdadMinima { get; set; }

    [Range(0, 5, ErrorMessage = "La complejidad debe estar entre {1} y {2}")]
    public double Complejidad { get; set; }

    /// <summary>Por nombre. Si alguna no existe, se crea.</summary>
    public List<string> Categorias { get; set; } = new();
    public List<string> Mecanicas { get; set; } = new();
    public List<string> Disenadores { get; set; } = new();

    /// <summary>
    /// Reglas que comparan dos campos (las anotaciones solo miran cada campo por separado).
    /// Se ejecuta después de las anotaciones: si alguna falla, esto no llega a comprobarse.
    /// El error se asocia al campo, igual que el de una anotación.
    /// </summary>
    public IEnumerable<ValidationResult> Validate(ValidationContext contexto)
    {
        if (MaxJugadores < MinJugadores)
            yield return new ValidationResult("El máximo de jugadores no puede ser menor que el mínimo", [nameof(MaxJugadores)]);

        if (MaxDuracion < MinDuracion)
            yield return new ValidationResult("La duración máxima no puede ser menor que la mínima", [nameof(MaxDuracion)]);
    }
}

