// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace MesaLibre.Data.EF.ProveedorMySql;

/// <summary>
/// Solo la usan las herramientas de "dotnet ef". Hace falta porque la API solo registra este DbContext
/// cuando Persistencia:Modo es MySql; así las migraciones se pueden crear con la API en cualquier modo.
/// "migrations add" no se conecta a MySQL; "database update" sí (usa ConnectionStrings:MySql).
/// </summary>
public class MySqlDbContextFactory : IDesignTimeDbContextFactory<MySqlMesaLibreDbContext>
{
    public MySqlMesaLibreDbContext CreateDbContext(string[] args)
    {
        DbContextOptions<MySqlMesaLibreDbContext> opciones = new DbContextOptionsBuilder<MySqlMesaLibreDbContext>()
            .UseMySQL(ConfiguracionDiseno.CadenaConexion("MySql"))
            .Options;

        return new MySqlMesaLibreDbContext(opciones);
    }
}
