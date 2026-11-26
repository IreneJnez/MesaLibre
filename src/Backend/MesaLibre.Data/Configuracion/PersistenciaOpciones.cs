// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

namespace MesaLibre.Data.Configuracion;

/// <summary>Dónde se guardan los datos.</summary>
public enum ModoPersistencia
{
    /// <summary>DataSet en memoria (modo desconectado). Se pierde al parar la API.</summary>
    Memoria,

    /// <summary>MySQL con Entity Framework Core (Code First + migraciones). Necesita un servidor MySQL 8+.</summary>
    MySql,

    /// <summary>SQLite con Entity Framework Core. La base de datos es un fichero: no hace falta instalar nada.</summary>
    Sqlite
}

/// <summary>
/// Patrón Options: la sección "Persistencia" de appsettings.json se vuelca en esta clase.
/// <code>
/// "Persistencia": { "Modo": "MySql", "AplicarMigracionesAlArrancar": true }
/// </code>
/// Las cadenas de conexión van aparte, en "ConnectionStrings:MySql" y "ConnectionStrings:Sqlite" (lo habitual en .NET).
/// </summary>
public class PersistenciaOpciones
{
    public const string Seccion = "Persistencia";

    public ModoPersistencia Modo { get; set; } = ModoPersistencia.Memoria;

    /// <summary>Solo MySQL y SQLite: al arrancar crea la base de datos o la pone al día con las migraciones pendientes.</summary>
    public bool AplicarMigracionesAlArrancar { get; set; } = true;
}
