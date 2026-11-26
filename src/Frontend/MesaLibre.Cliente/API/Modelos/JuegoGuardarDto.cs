// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

namespace MesaLibre.Cliente.Api.Modelos;

// Copia del DTO de la API: los clientes (consola y WPF) solo hablan con la API por HTTP
// y no conocen sus clases. El JSON se convierte en esta clase.

/// <summary>Lo que se envía en POST y PUT api/juegos.</summary>
public class JuegoGuardarDto
{
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public int? AnioPublicacion { get; set; }
    public string? ImagenUrl { get; set; }

    public int MinJugadores { get; set; } = 1;
    public int MaxJugadores { get; set; } = 1;
    public int MinDuracion { get; set; }
    public int MaxDuracion { get; set; }
    public int EdadMinima { get; set; }
    public double Complejidad { get; set; }

    public List<string> Categorias { get; set; } = new();
    public List<string> Mecanicas { get; set; } = new();
    public List<string> Disenadores { get; set; } = new();

    /// <summary>Para editar: parte de los datos actuales del juego.</summary>
    public static JuegoGuardarDto DesdeJuego(JuegoDto j) => new()
    {
        Nombre = j.Nombre,
        Descripcion = j.Descripcion,
        AnioPublicacion = j.AnioPublicacion,
        ImagenUrl = j.ImagenUrl,
        MinJugadores = j.MinJugadores,
        MaxJugadores = j.MaxJugadores,
        MinDuracion = j.MinDuracion,
        MaxDuracion = j.MaxDuracion,
        EdadMinima = j.EdadMinima,
        Complejidad = j.Complejidad,
        Categorias = j.Categorias.ToList(),
        Mecanicas = j.Mecanicas.ToList(),
        Disenadores = j.Disenadores.ToList()
    };
}
