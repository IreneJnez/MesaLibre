// ------------------------------------------------------------
// Proyecto: MesaLibre
// Autora: Irene Jiménez Rubio - 2026
// ------------------------------------------------------------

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

/// <summary>
/// La colección de cada usuario. Aquí sí hay clase intermedia porque la relación tiene datos propios
/// (Estado, Notas, FechaAnadido).
/// </summary>
internal class JuegoUsuarioConfiguracion : IEntityTypeConfiguration<JuegoUsuario>
{
    public void Configure(EntityTypeBuilder<JuegoUsuario> b)
    {
        b.ToTable("JuegosUsuarios");
        b.HasKey(ju => new { ju.UsuarioId, ju.JuegoId });

        b.HasOne(ju => ju.Usuario).WithMany(u => u.Juegos).HasForeignKey(ju => ju.UsuarioId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(ju => ju.Juego).WithMany(j => j.Usuarios).HasForeignKey(ju => ju.JuegoId).OnDelete(DeleteBehavior.Cascade);

        // El enum se guarda como texto ("LoTengo") para que la tabla se entienda sin mirar el código
        b.Property(ju => ju.Estado).HasConversion<string>().HasMaxLength(20);
        b.Property(ju => ju.Notas).HasMaxLength(1000);
    }
}
