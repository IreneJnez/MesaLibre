// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

using MesaLibre.Data.Configuracion;
using MesaLibre.Data.EF.ProveedorMySql;
using MesaLibre.Data.EF.ProveedorSqlite;
using MesaLibre.Data.EF.Repositorios;
using MesaLibre.Data.Interfaces;
using MesaLibre.Domain.Logging;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MesaLibre.Data.EF;

/// <summary>
/// Registra la persistencia con Entity Framework Core en el contenedor de dependencias.
/// MySQL y SQLite comparten repositorios: lo único que cambia es el DbContext (y con él, el proveedor).
/// </summary>
public static class PersistenciaEfExtensions
{
    /// <summary>MySQL: necesita un servidor MySQL 8+ en marcha.</summary>
    public static IServiceCollection AddPersistenciaMySql(this IServiceCollection servicios, string cadenaConexion)
    {
        servicios.AddDbContext<MySqlMesaLibreDbContext>(o => o.UseMySQL(cadenaConexion));
        return servicios.AddRepositoriosEf<MySqlMesaLibreDbContext>(ModoPersistencia.MySql);
    }

    /// <summary>
    /// SQLite: la base de datos es un fichero. Si la ruta es relativa ("Data Source=mesalibre.db"),
    /// se toma desde carpetaBase (la carpeta de la API) y no desde donde se lance el programa.
    /// </summary>
    public static IServiceCollection AddPersistenciaSqlite(this IServiceCollection servicios, string cadenaConexion, string carpetaBase)
    {
        string cadena = RutaAbsolutaSqlite(cadenaConexion, carpetaBase);
        servicios.AddDbContext<SqliteMesaLibreDbContext>(o => o.UseSqlite(cadena));
        return servicios.AddRepositoriosEf<SqliteMesaLibreDbContext>(ModoPersistencia.Sqlite);
    }

    internal static string RutaAbsolutaSqlite(string cadenaConexion, string carpetaBase)
    {
        SqliteConnectionStringBuilder sb = new(cadenaConexion);
        if (!Path.IsPathRooted(sb.DataSource) && sb.DataSource != ":memory:")
            sb.DataSource = Path.Combine(carpetaBase, sb.DataSource);
        return sb.ToString();
    }

    private static IServiceCollection AddRepositoriosEf<TContexto>(this IServiceCollection servicios, ModoPersistencia modo)
        where TContexto : MesaLibreDbContext
    {
        // Los repositorios piden MesaLibreDbContext (la base) y reciben el del proveedor elegido.
        // AddDbContext lo registra Scoped: un DbContext nuevo por petición HTTP,
        // porque NO es seguro entre hilos (al contrario que el DataSet, que es Singleton con lock).
        servicios.AddScoped<MesaLibreDbContext>(sp => sp.GetRequiredService<TContexto>());

        // Keyed: los juegos se registran con la clave de su modo (MySql / Sqlite) porque
        // conviven con los de memoria. El IJuegoRepository "normal" lo elige Program.cs según OrigenJuegos.
        servicios.AddKeyedScoped<IJuegoRepository, EfJuegoRepository>(modo);
        servicios.AddScoped<IUsuarioRepository, EfUsuarioRepository>();
        servicios.AddScoped<IInicializadorPersistencia, InicializadorEf>();
        return servicios;
    }
}

/// <summary>
/// Al arrancar: crea la base de datos si no existe y aplica las migraciones pendientes
/// (equivale a ejecutar "dotnet ef database update"). Cada DbContext aplica las suyas.
/// </summary>
internal class InicializadorEf(MesaLibreDbContext db) : IInicializadorPersistencia
{
    public async Task InicializarAsync()
    {
        string proveedor = db.Database.ProviderName ?? db.GetType().Name;
        List<string> pendientes = (await db.Database.GetPendingMigrationsAsync()).ToList();

        if (pendientes.Count == 0)
        {
            Logger.Info($"Base de datos al día ({proveedor}): no hay migraciones pendientes");
            return;
        }

        Logger.Info($"Aplicando migraciones en {proveedor}: {string.Join(", ", pendientes)}");
        await db.Database.MigrateAsync();
    }
}
