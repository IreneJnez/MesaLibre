// ------------------------------------------------------------
// Proyecto: MesaLibre
// Autora: Irene Jiménez Rubio - 2026
// ------------------------------------------------------------

namespace MesaLibre.Console.Api;

// Copias de los DTOs de la API: la consola solo habla con la API por HTTP,
// no conoce sus clases ni la capa de datos. El JSON se convierte en estas clases.

/// <summary>Respuesta de POST api/auth/login y api/auth/registro.</summary>
public class TokenRespuesta
{
    public string Token { get; set; } = string.Empty;
    public DateTime Expira { get; set; }
    public string NombreUsuario { get; set; } = string.Empty;
    public string Rol { get; set; } = string.Empty;
}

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
}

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
