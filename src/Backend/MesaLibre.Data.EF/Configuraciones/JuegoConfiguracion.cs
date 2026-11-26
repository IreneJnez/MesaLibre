// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

using MesaLibre.Domain.Entidades;
using Microsoft.EntityFrameworkCore;
using MySql.EntityFrameworkCore.Extensions;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MesaLibre.Data.EF.Configuraciones;

/// <summary>
/// Fluent API: cómo se convierte la clase Juego en la tabla Juegos.
/// Se hace aquí y no con atributos ([Required], [MaxLength]...) para que el dominio no dependa de EF.
/// </summary>
internal class JuegoConfiguracion : IEntityTypeConfiguration<Juego>
{
    public void Configure(EntityTypeBuilder<Juego> b)
    {
        b.ToTable("Juegos");
        b.HasKey(j => j.Id);                  // AUTO_INCREMENT por convención (int llamado Id)

        b.Property(j => j.Nombre).IsRequired().HasMaxLength(200).ForMySQLHasCollation(Colaciones.SinMayusculas);
        b.Property(j => j.Descripcion).HasColumnType("text");
        b.Property(j => j.Url).HasMaxLength(500);
        b.Property(j => j.ImagenUrl).HasMaxLength(500);
        b.Property(j => j.PrecioAmazon).HasPrecision(10, 2);   // DECIMAL(10,2)

        // Índices para los filtros y búsquedas más habituales
        b.HasIndex(j => j.Nombre);
        b.HasIndex(j => j.BggId);

        // Muchos a muchos. EF crea la tabla intermedia sin que haga falta una clase para ella.
        // Se le ponen los mismos nombres que en el DataSet: JuegosCategorias(JuegoId, CategoriaId)...
        MuchosAMuchos(b.HasMany(j => j.Categorias).WithMany(c => c.Juegos), "JuegosCategorias", typeof(Categoria), "CategoriaId");
        MuchosAMuchos(b.HasMany(j => j.Mecanicas).WithMany(m => m.Juegos), "JuegosMecanicas", typeof(Mecanica), "MecanicaId");
        MuchosAMuchos(b.HasMany(j => j.Disenadores).WithMany(d => d.Juegos), "JuegosDisenadores", typeof(Disenador), "DisenadorId");
    }

    private static void MuchosAMuchos<TCatalogo>(CollectionCollectionBuilder<TCatalogo, Juego> relacion,
        string tabla, Type tipoCatalogo, string columnaCatalogo) where TCatalogo : class
    {
        relacion.UsingEntity(
            tabla,
            // Lado del catálogo. Al borrar un juego o un catálogo se borran sus filas intermedias (ON DELETE CASCADE)
            r => r.HasOne(tipoCatalogo).WithMany().HasForeignKey(columnaCatalogo).OnDelete(DeleteBehavior.Cascade),
            // Lado del juego
            l => l.HasOne(typeof(Juego)).WithMany().HasForeignKey("JuegoId").OnDelete(DeleteBehavior.Cascade),
            j => j.HasKey("JuegoId", columnaCatalogo));   // clave primaria compuesta
    }
}
