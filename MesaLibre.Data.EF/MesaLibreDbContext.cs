// ------------------------------------------------------------
// Proyecto: MesaLibre
// Autora: Irene Jiménez Rubio - 2026
// ------------------------------------------------------------

using MesaLibre.Domain.Entidades;
using Microsoft.EntityFrameworkCore;
using System.Reflection.Emit;

namespace MesaLibre.Data.EF;

/// <summary>
/// Code First: la base de datos se genera a partir de estas clases (las entidades del dominio)
/// y de las configuraciones de la carpeta Configuraciones.
///
/// Es abstracta porque el modelo es común, pero cada base de datos tiene su propia clase hija
/// (MySqlMesaLibreDbContext, SqliteMesaLibreDbContext) con SUS migraciones: MySQL y SQLite
/// no generan el mismo SQL. Los repositorios solo conocen esta clase base.
/// </summary>
public abstract class MesaLibreDbContext(DbContextOptions opciones) : DbContext(opciones)
{
    // Cada DbSet es una tabla. Sobre ellos se escriben las consultas LINQ.
    public DbSet<Juego> Juegos => Set<Juego>();
    public DbSet<Categoria> Categorias => Set<Categoria>();
    public DbSet<Mecanica> Mecanicas => Set<Mecanica>();
    public DbSet<Disenador> Disenadores => Set<Disenador>();
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<JuegoUsuario> JuegosUsuarios => Set<JuegoUsuario>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Carga todas las clases IEntityTypeConfiguration<T> de este proyecto
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(MesaLibreDbContext).Assembly);
    }
}
