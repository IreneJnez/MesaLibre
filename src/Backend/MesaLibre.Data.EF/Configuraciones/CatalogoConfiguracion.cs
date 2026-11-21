// ------------------------------------------------------------
// Proyecto: MesaLibre
// Autora: Irene Jiménez Rubio - 2026
// ------------------------------------------------------------

using MesaLibre.Domain.Entidades;
using Microsoft.EntityFrameworkCore;
using MySql.EntityFrameworkCore.Extensions;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MesaLibre.Data.EF.Configuraciones;

/// <summary>
/// Categorías, mecánicas y diseñadores son iguales: Id + Nombre único.
/// </summary>
internal class CategoriaConfiguracion : IEntityTypeConfiguration<Categoria>
{
    public void Configure(EntityTypeBuilder<Categoria> b)
    {
        b.ToTable("Categorias");
        b.Property(c => c.Nombre).IsRequired().HasMaxLength(100).ForMySQLHasCollation(Colaciones.SinMayusculas);
        b.HasIndex(c => c.Nombre).IsUnique();
    }
}

internal class MecanicaConfiguracion : IEntityTypeConfiguration<Mecanica>
{
    public void Configure(EntityTypeBuilder<Mecanica> b)
    {
        b.ToTable("Mecanicas");
        b.Property(m => m.Nombre).IsRequired().HasMaxLength(100).ForMySQLHasCollation(Colaciones.SinMayusculas);
        b.HasIndex(m => m.Nombre).IsUnique();
    }
}

internal class DisenadorConfiguracion : IEntityTypeConfiguration<Disenador>
{
    public void Configure(EntityTypeBuilder<Disenador> b)
    {
        b.ToTable("Disenadores");
        b.Property(d => d.Nombre).IsRequired().HasMaxLength(100).ForMySQLHasCollation(Colaciones.SinMayusculas);
        b.HasIndex(d => d.Nombre).IsUnique();
    }
}
