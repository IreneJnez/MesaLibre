// ------------------------------------------------------------
// Proyecto: MesaLibre
// Autora: Irene Jiménez Rubio - 2026
// ------------------------------------------------------------

using System.Data;
using MesaLibre.Data.Interfaces;
using MesaLibre.Domain.Entidades;

namespace MesaLibre.Data.DataSets;

/// <summary>
/// Usuarios en memoria con una DataTable (modo desconectado).
/// Igual que los juegos, se pierden al parar la API: los usuarios iniciales se vuelven
/// a crear al arrancar desde appsettings.json. Se registra como Singleton.
/// </summary>
public class DataSetUsuarioRepository : IUsuarioRepository
{
    private readonly DataTable _usuarios = CrearTabla();

    // La API atiende peticiones en paralelo y una DataTable no es segura con varios hilos
    private readonly object _bloqueo = new();

    private static DataTable CrearTabla()
    {
        var tabla = new DataTable("Usuarios") { CaseSensitive = false };

        DataColumn id = tabla.Columns.Add("Id", typeof(int));
        id.AutoIncrement = true;
        id.AutoIncrementSeed = 1;
        id.AutoIncrementStep = 1;

        DataColumn nombre = tabla.Columns.Add("NombreUsuario", typeof(string));
        nombre.AllowDBNull = false;
        nombre.Unique = true;           // como un índice UNIQUE en MySQL

        tabla.Columns.Add("PasswordHash", typeof(string)).AllowDBNull = false;
        tabla.Columns.Add("Rol", typeof(string)).AllowDBNull = false;
        tabla.Columns.Add("FechaAlta", typeof(DateTime)).AllowDBNull = false;

        tabla.PrimaryKey = new[] { id };
        return tabla;
    }

    public Task<Usuario?> ObtenerPorIdAsync(int id)
    {
        lock (_bloqueo)
        {
            DataRow? fila = _usuarios.Rows.Find(id);
            return Task.FromResult(fila is null ? null : AUsuario(fila));
        }
    }

    public Task<Usuario?> ObtenerPorNombreAsync(string nombreUsuario)
    {
        lock (_bloqueo)
        {
            DataRow? fila = BuscarFila(nombreUsuario);
            return Task.FromResult(fila is null ? null : AUsuario(fila));
        }
    }

    public Task<bool> ExisteAsync(string nombreUsuario)
    {
        lock (_bloqueo)
        {
            return Task.FromResult(BuscarFila(nombreUsuario) is not null);
        }
    }

    public Task<Usuario> CrearAsync(Usuario usuario)
    {
        lock (_bloqueo)
        {
            DataRow fila = _usuarios.NewRow();
            fila["NombreUsuario"] = usuario.NombreUsuario.Trim();
            fila["PasswordHash"] = usuario.PasswordHash;
            fila["Rol"] = usuario.Rol;
            fila["FechaAlta"] = usuario.FechaAlta;

            try
            {
                _usuarios.Rows.Add(fila);
            }
            catch (ConstraintException)
            {
                // El ManejadorErrores convierte ArgumentException en un 400
                throw new ArgumentException($"El usuario '{usuario.NombreUsuario}' ya existe.");
            }

            _usuarios.AcceptChanges();
            return Task.FromResult(AUsuario(fila));
        }
    }

    public Task ActualizarAsync(Usuario usuario)
    {
        lock (_bloqueo)
        {
            DataRow fila = _usuarios.Rows.Find(usuario.Id)
                ?? throw new KeyNotFoundException($"No existe el usuario con Id {usuario.Id}.");

            fila["PasswordHash"] = usuario.PasswordHash;
            fila["Rol"] = usuario.Rol;
            _usuarios.AcceptChanges();
            return Task.CompletedTask;
        }
    }

    private DataRow? BuscarFila(string nombreUsuario)
    {
        string nombre = nombreUsuario.Trim();

        return _usuarios.AsEnumerable()
            .FirstOrDefault(r => string.Equals(r.Field<string>("NombreUsuario"), nombre,
                                               StringComparison.OrdinalIgnoreCase));
    }

    private static Usuario AUsuario(DataRow fila) => new()
    {
        Id = fila.Field<int>("Id"),
        NombreUsuario = fila.Field<string>("NombreUsuario")!,
        PasswordHash = fila.Field<string>("PasswordHash")!,
        Rol = fila.Field<string>("Rol")!,
        FechaAlta = fila.Field<DateTime>("FechaAlta")
    };
}