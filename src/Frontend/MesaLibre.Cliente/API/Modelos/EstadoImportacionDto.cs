// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

namespace MesaLibre.Cliente.Api.Modelos;

// Copia del DTO de la API: los clientes (consola y WPF) solo hablan con la API por HTTP
// y no conocen sus clases. El JSON se convierte en esta clase.

/// <summary>Respuesta de GET api/importacion/estado.</summary>
public class EstadoImportacionDto
{
    /// <summary>Almacén del que salen ahora los juegos: "Memoria", "MySql" o "Sqlite".</summary>
    public string Activo { get; set; } = string.Empty;

    /// <summary>La base de datos configurada en appsettings.json de la API.</summary>
    public string BaseDatos { get; set; } = string.Empty;

    /// <summary>Destinos a los que se puede importar.</summary>
    public List<string> Disponibles { get; set; } = new();

    /// <summary>Juegos que hay ahora en el origen activo.</summary>
    public int Juegos { get; set; }
}
