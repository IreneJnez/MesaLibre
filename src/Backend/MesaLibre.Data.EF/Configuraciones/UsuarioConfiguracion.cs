// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

using MesaLibre.Domain.Entidades;
using Microsoft.EntityFrameworkCore;
using MySql.EntityFrameworkCore.Extensions;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MesaLibre.Data.EF.Configuraciones;

internal class UsuarioConfiguracion : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> b)
    {
        b.ToTable("Usuarios");
        b.Property(u => u.NombreUsuario).IsRequired().HasMaxLength(50).ForMySQLHasCollation(Colaciones.SinMayusculas);
        b.HasIndex(u => u.NombreUsuario).IsUnique();
        b.Property(u => u.PasswordHash).IsRequired().HasMaxLength(256);
        b.Property(u => u.Rol).IsRequired().HasMaxLength(20);
    }
}
