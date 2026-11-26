// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace MesaLibre.Data.EF.ProveedorSqlite;

/// <summary>
/// Solo la usan las herramientas de "dotnet ef". El fichero .db se busca en la carpeta de la API,
/// el mismo que usará la API al arrancar.
/// </summary>
public class SqliteDbContextFactory : IDesignTimeDbContextFactory<SqliteMesaLibreDbContext>
{
    public SqliteMesaLibreDbContext CreateDbContext(string[] args)
    {
        string cadena = PersistenciaEfExtensions.RutaAbsolutaSqlite(
            ConfiguracionDiseno.CadenaConexion("Sqlite"), ConfiguracionDiseno.CarpetaApi);

        DbContextOptions<SqliteMesaLibreDbContext> opciones = new DbContextOptionsBuilder<SqliteMesaLibreDbContext>()
            .UseSqlite(cadena)
            .Options;

        return new SqliteMesaLibreDbContext(opciones);
    }
}
