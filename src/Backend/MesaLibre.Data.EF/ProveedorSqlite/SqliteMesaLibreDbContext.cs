// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace MesaLibre.Data.EF.ProveedorSqlite;

/// <summary>
/// El modelo de MesaLibreDbContext sobre SQLite. Sus migraciones están en ProveedorSqlite/Migraciones.
/// </summary>
public class SqliteMesaLibreDbContext(DbContextOptions<SqliteMesaLibreDbContext> opciones) : MesaLibreDbContext(opciones)
{
    private const string ColacionMySql = "MySQL:Collation";

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Las columnas que en MySQL usan utf8mb4_0900_as_ci (Nombre, NombreUsuario...) aquí usan NOCASE:
        // así "Economic" = "economic" en las comparaciones y en los índices UNIQUE, igual que en MySQL.
        foreach (IMutableProperty propiedad in modelBuilder.Model.GetEntityTypes().SelectMany(e => e.GetProperties()))
        {
            if (propiedad.FindAnnotation(ColacionMySql) is null) continue;

            propiedad.RemoveAnnotation(ColacionMySql);
            propiedad.SetCollation("NOCASE");
        }
    }
}
