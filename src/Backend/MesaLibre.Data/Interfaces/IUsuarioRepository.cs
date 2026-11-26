// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

using MesaLibre.Domain.Entidades;

namespace MesaLibre.Data.Interfaces;

/// <summary>
/// Repositorio de usuarios. Permite registrar, autenticar y consultar usuarios.
/// </summary>
public interface IUsuarioRepository
{
    /// <summary>Sin distinguir mayúsculas. Devuelve null si no existe.</summary>
    Task<Usuario?> ObtenerPorNombreAsync(string nombreUsuario);

    Task<Usuario> CrearAsync(Usuario usuario);

    /// <summary>Guarda la contraseña (hash) y el rol de un usuario que ya existe (se busca por Id).</summary>
    Task ActualizarAsync(Usuario usuario);
}