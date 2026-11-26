// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

namespace MesaLibre.Data.Configuracion;

/// <summary>
/// De dónde salen los juegos en este momento.
///
/// La API tiene siempre dos almacenes de juegos:
///   - Memoria (DataSet): vacío hasta que se importa en él.
///   - La base de datos de appsettings.json (MySQL o SQLite).
/// Al importar se elige el destino, y ese destino pasa a ser el origen activo:
/// a partir de ahí el CRUD (api/juegos) lee y escribe en él.
///
/// Es Singleton: todas las peticiones ven el mismo origen activo.
/// </summary>
public class OrigenJuegos(ModoPersistencia baseDatos)
{
    /// <summary>La persistencia de appsettings.json (con la que arranca la API).</summary>
    public ModoPersistencia BaseDatos { get; } = baseDatos;

    /// <summary>Almacén del que se leen los juegos ahora mismo.</summary>
    public ModoPersistencia Activo { get; set; } = baseDatos;

    /// <summary>Destinos a los que se puede importar: memoria y la base de datos configurada.</summary>
    public IReadOnlyList<ModoPersistencia> Disponibles { get; } =
        new[] { ModoPersistencia.Memoria, baseDatos }.Distinct().ToList();
}
