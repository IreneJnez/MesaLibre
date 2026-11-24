// ------------------------------------------------------------
// Proyecto: MesaLibre
// Autora: Irene Jiménez Rubio - 2026
// ------------------------------------------------------------

using MesaLibre.Data.Interfaces;
using MesaLibre.Domain.Entidades;
using Microsoft.EntityFrameworkCore;

namespace MesaLibre.Data.EF.Repositorios;

/// <summary>
/// Usuarios en MySQL o SQLite. A diferencia del DataSet, sobreviven a un reinicio de la API.
/// </summary>
public class EfUsuarioRepository(MesaLibreDbContext db) : IUsuarioRepository
{
    public Task<Usuario?> ObtenerPorIdAsync(int id) =>
        db.Usuarios.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id);

    public Task<Usuario?> ObtenerPorNombreAsync(string nombreUsuario)
    {
        string nombre = nombreUsuario.Trim();
        // La comparación no distingue mayúsculas gracias a la colación de la columna
        return db.Usuarios.AsNoTracking().FirstOrDefaultAsync(u => u.NombreUsuario == nombre);
    }

    public Task<bool> ExisteAsync(string nombreUsuario)
    {
        string nombre = nombreUsuario.Trim();
        return db.Usuarios.AnyAsync(u => u.NombreUsuario == nombre);   // SELECT EXISTS(...)
    }

    public async Task<Usuario> CrearAsync(Usuario usuario)
    {
        usuario.Id = 0;
        usuario.NombreUsuario = usuario.NombreUsuario.Trim();
        db.Usuarios.Add(usuario);

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Lo más probable: el índice UNIQUE de NombreUsuario (otra petición lo creó a la vez)
            db.Entry(usuario).State = EntityState.Detached;
            throw new ArgumentException($"El usuario '{usuario.NombreUsuario}' ya existe.");
        }

        return usuario;   // EF ya le ha puesto el Id generado por la BD
    }

    public async Task ActualizarAsync(Usuario usuario)
    {
        // Se carga con seguimiento (sin AsNoTracking) para que SaveChanges sepa qué ha cambiado
        Usuario actual = await db.Usuarios.FirstOrDefaultAsync(u => u.Id == usuario.Id)
            ?? throw new KeyNotFoundException($"No existe el usuario con Id {usuario.Id}.");

        actual.PasswordHash = usuario.PasswordHash;
        actual.Rol = usuario.Rol;
        await db.SaveChangesAsync();   // UPDATE Usuarios SET PasswordHash = ..., Rol = ... WHERE Id = ...
    }
}
