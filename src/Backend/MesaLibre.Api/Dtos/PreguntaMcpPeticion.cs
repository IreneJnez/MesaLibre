// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

using System.ComponentModel.DataAnnotations;

namespace MesaLibre.Api.Dtos;

/// <summary>
/// Cuerpo de POST api/mcp/preguntar: { "pregunta": "juegos para 4 jugadores de menos de 60 minutos" }
/// </summary>
public class PreguntaMcpPeticion
{
    [Required(ErrorMessage = "La pregunta es obligatoria")]
    [StringLength(500, ErrorMessage = "La pregunta no puede superar los {1} caracteres")]
    public string Pregunta { get; set; } = string.Empty;
}
