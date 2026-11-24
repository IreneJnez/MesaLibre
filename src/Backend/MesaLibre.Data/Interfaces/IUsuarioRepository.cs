// ------------------------------------------------------------
// Proyecto: MesaLibre
// Autora: Irene Jiménez Rubio - 2026
// ------------------------------------------------------------

using MesaLibre.Domain.Entidades;

namespace MesaLibre.Data.Interfaces;

/// <summary>
/// Repositorio de usuarios. Permite registrar, autenticar y consultar usuarios.
/// </summary>
public interface IUsuarioRepository
{
    Task<Usuario?> ObtenerPorIdAsync(int id);

    Task<Usuario?> ObtenerPorNombreAsync(string nombreUsuario);

    Task<bool> ExisteAsync(string nombreUsuario);

    Task<Usuario> CrearAsync(Usuario usuario);

    /// <summary>Guarda la contraseña (hash) y el rol de un usuario que ya existe (se busca por Id).</summary>
    Task ActualizarAsync(Usuario usuario);
}