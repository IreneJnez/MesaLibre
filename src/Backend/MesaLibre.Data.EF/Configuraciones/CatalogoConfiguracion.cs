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
/// Categorías, mecánicas y diseñadores son iguales (heredan de Catalogo): Id + Nombre único.
/// La configuración se escribe una vez; cada hija solo dice el nombre de su tabla.
/// Es abstracta para que ApplyConfigurationsFromAssembly use solo las tres de abajo.
/// </summary>
internal abstract class CatalogoConfiguracion<T>(string tabla) : IEntityTypeConfiguration<T> where T : Catalogo
{
    public void Configure(EntityTypeBuilder<T> b)
    {
        b.ToTable(tabla);
        b.Property(c => c.Nombre).IsRequired().HasMaxLength(100).ForMySQLHasCollation(Colaciones.SinMayusculas);
        b.HasIndex(c => c.Nombre).IsUnique();
    }
}

internal class CategoriaConfiguracion() : CatalogoConfiguracion<Categoria>("Categorias");
internal class MecanicaConfiguracion() : CatalogoConfiguracion<Mecanica>("Mecanicas");
internal class DisenadorConfiguracion() : CatalogoConfiguracion<Disenador>("Disenadores");
