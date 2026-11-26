// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

namespace MesaLibre.Cliente.Api.Modelos;

// Copia del DTO de la API: los clientes (consola y WPF) solo hablan con la API por HTTP
// y no conocen sus clases. El JSON se convierte en esta clase.

/// <summary>Respuesta de POST api/importacion.</summary>
public class ResultadoImportacionDto
{
    public string Persistencia { get; set; } = string.Empty;
    public int Juegos { get; set; }
    public int Categorias { get; set; }
    public int Mecanicas { get; set; }
    public int Disenadores { get; set; }
    public int FilasSaltadas { get; set; }
    public long TiempoMs { get; set; }
}
