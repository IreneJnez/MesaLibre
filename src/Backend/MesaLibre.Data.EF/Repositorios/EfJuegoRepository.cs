// ------------------------------------------------------------
// Proyecto: MesaLibre
// Autora: Irene Jiménez Rubio - 2026
// ------------------------------------------------------------

using MesaLibre.Data.Common;
using MesaLibre.Data.Import;
using MesaLibre.Data.Interfaces;
using MesaLibre.Domain.Common;
using MesaLibre.Domain.Entidades;
using MesaLibre.Domain.Filtros;
using MesaLibre.Domain.Logging;
using Microsoft.EntityFrameworkCore;
// "EF" a secas aquí sería el namespace MesaLibre.Data.EF; este alias apunta a la clase EF de Entity Framework
using EfCore = Microsoft.EntityFrameworkCore.EF;

namespace MesaLibre.Data.EF.Repositorios;

/// <summary>
/// Persistencia relacional con Entity Framework Core (modo conectado): MySQL o SQLite.
/// Implementa la MISMA interfaz que DataSetJuegoRepository, así que los controladores no cambian.
///
/// Diferencia clave con el DataSet: aquí las consultas LINQ se hacen sobre IQueryable,
/// y EF las traduce a SQL. El filtrado, la ordenación y la paginación los hace la base de datos,
/// no la memoria de la API. Nada viaja a la API hasta ToListAsync/CountAsync/FirstOrDefaultAsync.
/// </summary>
public class EfJuegoRepository(MesaLibreDbContext db) : IJuegoRepository
{
    private const int TamanoPaginaMaximo = 100;

    #region Consultas
    public async Task<ResultadoPaginado<Juego>> BuscarAsync(FiltroJuegos filtro)
    {
        int pagina = Math.Max(filtro.Pagina, 1);
        int tamano = Math.Clamp(filtro.TamanoPagina, 1, TamanoPaginaMaximo);

        // AsNoTracking: solo vamos a leer, así EF no guarda copia de cada entidad para detectar cambios
        IQueryable<Juego> consulta = db.Juegos.AsNoTracking();

        // Cada Where añade una condición al WHERE de la SQL; todavía no se ejecuta nada
        if (!string.IsNullOrWhiteSpace(filtro.Texto))
        {
            // LIKE '%texto%' no distingue mayúsculas ni en MySQL ni en SQLite.
            // (Contains se traduce en SQLite a instr(), que SÍ las distingue: "catan" no encontraría "CATAN")
            string patron = $"%{EscaparLike(filtro.Texto.Trim())}%";
            consulta = consulta.Where(j => EfCore.Functions.Like(j.Nombre, patron, CaracterEscape) ||
                                           (j.Descripcion != null && EfCore.Functions.Like(j.Descripcion, patron, CaracterEscape)));
        }

        if (filtro.Jugadores is int jugadores)
            consulta = consulta.Where(j => j.MinJugadores <= jugadores && j.MaxJugadores >= jugadores);

        if (filtro.DuracionMaxima is int duracion)
            consulta = consulta.Where(j => j.MaxDuracion <= duracion);

        if (filtro.Edad is int edad)
            consulta = consulta.Where(j => j.EdadMinima <= edad);

        if (filtro.ComplejidadMinima is double cMin)
            consulta = consulta.Where(j => j.Complejidad >= cMin);

        if (filtro.ComplejidadMaxima is double cMax)
            consulta = consulta.Where(j => j.Complejidad <= cMax);

        if (filtro.ValoracionMinima is double vMin)
            consulta = consulta.Where(j => j.ValoracionMedia >= vMin);

        // Navegar por la relación muchos a muchos → EXISTS (SELECT ... JOIN JuegosCategorias ...)
        if (!string.IsNullOrWhiteSpace(filtro.Categoria))
        {
            string categoria = filtro.Categoria.Trim();
            consulta = consulta.Where(j => j.Categorias.Any(c => c.Nombre == categoria));
        }

        if (!string.IsNullOrWhiteSpace(filtro.Mecanica))
        {
            string mecanica = filtro.Mecanica.Trim();
            consulta = consulta.Where(j => j.Mecanicas.Any(m => m.Nombre == mecanica));
        }

        // 1ª consulta: SELECT COUNT(*) ... con los mismos filtros
        int total = await consulta.CountAsync();

        // 2ª consulta: ORDER BY ... LIMIT tamano OFFSET salto, con sus catálogos
        List<Juego> elementos = await ConCatalogos(Ordenar(consulta, filtro.Orden))
            .Skip((pagina - 1) * tamano)
            .Take(tamano)
            .ToListAsync();

        return new ResultadoPaginado<Juego>
        {
            Elementos = elementos,
            Total = total,
            Pagina = pagina,
            TamanoPagina = tamano
        };
    }

    public Task<Juego?> ObtenerPorIdAsync(int id) =>
        ConCatalogos(db.Juegos.AsNoTracking()).FirstOrDefaultAsync(j => j.Id == id);

    public Task<int> ContarAsync() => db.Juegos.CountAsync();

    public async Task<IReadOnlyList<Categoria>> ObtenerCategoriasAsync() =>
        await db.Categorias.AsNoTracking().OrderBy(c => c.Nombre).ToListAsync();

    public async Task<IReadOnlyList<Mecanica>> ObtenerMecanicasAsync() =>
        await db.Mecanicas.AsNoTracking().OrderBy(m => m.Nombre).ToListAsync();
    #endregion

    #region Escritura
    public async Task<int> CrearAsync(Juego juego)
    {
        ReglasJuego.Validar(juego);

        juego.Id = 0;   // lo pone la base de datos (AUTO_INCREMENT)
        juego.Nombre = juego.Nombre.Trim();
        await AsignarCatalogosAsync(juego, juego);

        db.Juegos.Add(juego);          // estado Added: todavía no se ha escrito nada
        await db.SaveChangesAsync();   // INSERT del juego + INSERT en las tablas intermedias, en una transacción

        Logger.Info($"Juego creado en BD: {juego.Id} - {juego.Nombre}");
        return juego.Id;
    }

    public async Task<bool> ActualizarAsync(Juego juego)
    {
        ReglasJuego.Validar(juego);

        // Esta vez SÍ con seguimiento (tracking): EF compara al guardar y solo actualiza lo que cambió
        Juego? existente = await db.Juegos
            .Include(j => j.Categorias)
            .Include(j => j.Mecanicas)
            .Include(j => j.Disenadores)
            .FirstOrDefaultAsync(j => j.Id == juego.Id);

        if (existente is null) return false;

        // Copia todas las propiedades simples (Nombre, MinJugadores...) de una vez
        db.Entry(existente).CurrentValues.SetValues(juego);
        existente.Nombre = existente.Nombre.Trim();

        await AsignarCatalogosAsync(existente, juego);

        await db.SaveChangesAsync();   // UPDATE Juegos + DELETE/INSERT solo de los vínculos que cambiaron
        Logger.Info($"Juego actualizado en BD: {juego.Id} - {juego.Nombre}");
        return true;
    }

    public async Task<bool> EliminarAsync(int id)
    {
        // ExecuteDeleteAsync lanza un DELETE directo, sin cargar el juego antes.
        // Las filas de las tablas intermedias se borran solas por el ON DELETE CASCADE.
        int borrados = await db.Juegos.Where(j => j.Id == id).ExecuteDeleteAsync();

        if (borrados > 0) Logger.Info($"Juego eliminado en BD: {id}");
        return borrados > 0;
    }

    /// <summary>
    /// Sustituye todos los juegos y catálogos por los del CSV, dentro de una transacción:
    /// si algo falla, la base de datos deshace todo y los datos anteriores siguen ahí.
    /// </summary>
    public async Task ImportarAsync(ResultadoImportacion datos)
    {
        await using var transaccion = await db.Database.BeginTransactionAsync();

        try
        {
            // DELETE masivos. Borrar Juegos arrastra sus filas intermedias (y las colecciones de usuarios)
            await db.Juegos.ExecuteDeleteAsync();
            await db.Categorias.ExecuteDeleteAsync();
            await db.Mecanicas.ExecuteDeleteAsync();
            await db.Disenadores.ExecuteDeleteAsync();

            // Si el mismo ResultadoImportacion se cargó antes en el DataSet, los objetos ya traen Id.
            // Con Id 0, EF entiende que son nuevos y deja que la BD los numere.
            foreach (Categoria c in datos.Categorias) c.Id = 0;
            foreach (Mecanica m in datos.Mecanicas) m.Id = 0;
            foreach (Disenador d in datos.Disenadores) d.Id = 0;
            foreach (Juego j in datos.Juegos) j.Id = 0;

            // Carga masiva: sin DetectChanges en cada Add va mucho más rápido
            db.ChangeTracker.AutoDetectChangesEnabled = false;

            // El importador comparte los objetos de catálogo entre juegos ("Economic" es UN objeto),
            // así que EF inserta cada categoría una sola vez y la enlaza con todos sus juegos.
            db.Categorias.AddRange(datos.Categorias);
            db.Mecanicas.AddRange(datos.Mecanicas);
            db.Disenadores.AddRange(datos.Disenadores);
            db.Juegos.AddRange(datos.Juegos);

            await db.SaveChangesAsync();
            await transaccion.CommitAsync();

            Logger.Info($"Base de datos cargada con {datos.Juegos.Count} juegos");
        }
        catch (Exception ex)
        {
            Logger.Error("Error importando en la BD; se deshace la transacción", ex);
            await transaccion.RollbackAsync();
            throw;
        }
        finally
        {
            db.ChangeTracker.AutoDetectChangesEnabled = true;
            db.ChangeTracker.Clear();   // suelta los miles de entidades que quedaron en seguimiento
        }
    }
    #endregion

    #region Ayudantes
    private const string CaracterEscape = "\\";

    /// <summary>% y _ son comodines en LIKE: si el usuario los escribe, se buscan como texto normal.</summary>
    private static string EscaparLike(string texto) =>
        texto.Replace(CaracterEscape, CaracterEscape + CaracterEscape)
             .Replace("%", CaracterEscape + "%")
             .Replace("_", CaracterEscape + "_");

    /// <summary>
    /// Include = traer también las relaciones (eager loading). Sin él, Categorias llegaría vacía.
    /// AsSplitQuery: una SQL por colección en vez de un único JOIN enorme que repite cada juego
    /// tantas veces como categorías × mecánicas × diseñadores tenga.
    /// </summary>
    private static IQueryable<Juego> ConCatalogos(IQueryable<Juego> consulta) =>
        consulta
            .Include(j => j.Categorias.OrderBy(c => c.Nombre))
            .Include(j => j.Mecanicas.OrderBy(m => m.Nombre))
            .Include(j => j.Disenadores.OrderBy(d => d.Nombre))
            .AsSplitQuery();

    private static IQueryable<Juego> Ordenar(IQueryable<Juego> consulta, OrdenJuegos orden)
    {
        IOrderedQueryable<Juego> ordenada = orden switch
        {
            // Ranking 0 = sin ranking → al final
            OrdenJuegos.Ranking => consulta.OrderBy(j => j.RankingGeneral == 0 ? int.MaxValue : j.RankingGeneral),
            OrdenJuegos.Valoracion => consulta.OrderByDescending(j => j.ValoracionMedia),
            OrdenJuegos.Nombre => consulta.OrderBy(j => j.Nombre),
            OrdenJuegos.Complejidad => consulta.OrderBy(j => j.Complejidad),
            // Sin año → al final
            OrdenJuegos.AnioPublicacion => consulta.OrderByDescending(j => j.AnioPublicacion ?? int.MinValue),
            _ => consulta.OrderBy(j => j.Id)
        };

        // Desempate por Id: sin un orden total, la BD puede repetir o saltarse juegos entre páginas
        return ordenada.ThenBy(j => j.Id);
    }

    /// <summary>
    /// Los catálogos que llegan del cliente solo traen el nombre. Para cada uno:
    /// si ya existe en la BD se usa ese; si no, se crea. Así no se duplica "Economic".
    /// </summary>
    private async Task AsignarCatalogosAsync(Juego destino, Juego origen)
    {
        List<Categoria> categorias = await ResolverAsync(origen.Categorias.Select(c => c.Nombre),
            nombres => db.Categorias.Where(c => nombres.Contains(c.Nombre)).ToListAsync(),
            c => c.Nombre, n => new Categoria { Nombre = n });

        List<Mecanica> mecanicas = await ResolverAsync(origen.Mecanicas.Select(m => m.Nombre),
            nombres => db.Mecanicas.Where(m => nombres.Contains(m.Nombre)).ToListAsync(),
            m => m.Nombre, n => new Mecanica { Nombre = n });

        List<Disenador> disenadores = await ResolverAsync(origen.Disenadores.Select(d => d.Nombre),
            nombres => db.Disenadores.Where(d => nombres.Contains(d.Nombre)).ToListAsync(),
            d => d.Nombre, n => new Disenador { Nombre = n });

        // Se vacían y se rellenan las mismas colecciones que EF está siguiendo;
        // al guardar, EF calcula qué filas de la tabla intermedia sobran y cuáles faltan.
        Reemplazar(destino.Categorias, categorias);
        Reemplazar(destino.Mecanicas, mecanicas);
        Reemplazar(destino.Disenadores, disenadores);
    }

    private static async Task<List<T>> ResolverAsync<T>(IEnumerable<string> nombres,
        Func<List<string>, Task<List<T>>> buscarExistentes, Func<T, string> nombreDe, Func<string, T> crear)
    {
        List<string> limpios = nombres
            .Where(n => !string.IsNullOrWhiteSpace(n))
            .Select(n => n.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (limpios.Count == 0) return [];

        // Una sola consulta: SELECT ... WHERE Nombre IN ('Economic', 'Trains', ...)
        Dictionary<string, T> existentes = (await buscarExistentes(limpios))
            .DistinctBy(nombreDe, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(nombreDe, StringComparer.OrdinalIgnoreCase);

        return limpios.Select(n => existentes.TryGetValue(n, out T? e) ? e : crear(n)).ToList();
    }

    private static void Reemplazar<T>(ICollection<T> coleccion, IEnumerable<T> nuevos)
    {
        List<T> lista = nuevos.ToList();   // por si "nuevos" se calcula a partir de la propia colección
        coleccion.Clear();
        foreach (T elemento in lista) coleccion.Add(elemento);
    }
    #endregion
}
