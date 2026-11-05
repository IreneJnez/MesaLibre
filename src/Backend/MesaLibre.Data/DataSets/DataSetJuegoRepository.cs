// ------------------------------------------------------------
// Proyecto: MesaLibre
// Autora: Irene Jiménez Rubio - 2026
// ------------------------------------------------------------

using MesaLibre.Data.Import;
using MesaLibre.Data.Interfaces;
using MesaLibre.Domain.Common;
using MesaLibre.Domain.Entidades;
using MesaLibre.Domain.Filtros;
using MesaLibre.Domain.Logging;
using System;
using System.Collections.Generic;
using System.Data;
using System.Text;

namespace MesaLibre.Data.DataSets
{
    /// <summary>
    /// Persistencia en memoria con un DataSet (modo desconectado) y consultas con LINQ to DataSet.
    /// Los datos se pierden al parar la API. Se registra como Singleton.
    /// </summary>
    public class DataSetJuegoRepository : IJuegoRepository
    {
        private const int TamanoPaginaMaximo = 100;
        private readonly MesaLibreDataSet _dsMesaLibre = new();
        private readonly object _bloqueo = new();

        // -------------- Consultas ------------------------------------------
        public Task<ResultadoPaginado<Juego>> BuscarAsync(FiltroJuegos filtro)
        {
            lock (_bloqueo)
            {
                int pagina = Math.Max(filtro.Pagina, 1);
                int tamano = Math.Clamp(filtro.TamanoPagina, 1, TamanoPaginaMaximo);

                IEnumerable<DataRow> consulta = _dsMesaLibre.Juegos.AsEnumerable();

                if (!string.IsNullOrWhiteSpace(filtro.Texto))
                {
                    string texto = filtro.Texto.Trim();
                    consulta = consulta.Where(r =>
                        r.Field<string>("Nombre")!.Contains(texto, StringComparison.OrdinalIgnoreCase) ||
                        (r.Field<string?>("Descripcion")?.Contains(texto, StringComparison.OrdinalIgnoreCase) ?? false));
                }

                if (filtro.Jugadores is int jugadores)
                    consulta = consulta.Where(r => r.Field<int>("MinJugadores") <= jugadores && r.Field<int>("MaxJugadores") >= jugadores);

                if (filtro.DuracionMaxima is int duracion)
                    consulta = consulta.Where(r => r.Field<int>("MaxDuracion") <= duracion);

                if (filtro.Edad is int edad)
                    consulta = consulta.Where(r => r.Field<int>("EdadMinima") <= edad);

                if (filtro.ComplejidadMinima is double cMin)
                    consulta = consulta.Where(r => r.Field<double>("Complejidad") >= cMin);

                if (filtro.ComplejidadMaxima is double cMax)
                    consulta = consulta.Where(r => r.Field<double>("Complejidad") <= cMax);

                if (filtro.ValoracionMinima is double vMin)
                    consulta = consulta.Where(r => r.Field<double>("ValoracionMedia") >= vMin);

                if (!string.IsNullOrWhiteSpace(filtro.Categoria))
                {
                    int? categoriaId = BuscarIdPorNombre(_dsMesaLibre.Categorias, filtro.Categoria);
                    if (categoriaId is null) return Task.FromResult(Vacio(pagina, tamano));

                    consulta = consulta.Where(r => r.GetChildRows(MesaLibreDataSet.RelJuegoCategorias).Any(j => j.Field<int>("CategoriaId") == categoriaId));
                }

                if (!string.IsNullOrWhiteSpace(filtro.Mecanica))
                {
                    int? mecanicaId = BuscarIdPorNombre(_dsMesaLibre.Mecanicas, filtro.Mecanica);
                    if (mecanicaId is null) return Task.FromResult(Vacio(pagina, tamano));

                    consulta = consulta.Where(r => r.GetChildRows(MesaLibreDataSet.RelJuegoMecanicas).Any(j => j.Field<int>("MecanicaId") == mecanicaId));
                }

                consulta = Ordenar(consulta, filtro.Orden);

                // Se materializa una vez para contar y paginar sobre lo mismo
                List<DataRow> filas = consulta.ToList();

                ResultadoPaginado<Juego> resultado = new ResultadoPaginado<Juego>
                {
                    Elementos = filas.Skip((pagina - 1) * tamano).Take(tamano).Select(Mapear).ToList(),
                    Total = filas.Count,
                    Pagina = pagina,
                    TamanoPagina = tamano
                };

                return Task.FromResult(resultado);
            }
        }

        public Task<Juego?> ObtenerPorIdAsync(int id)
        {
            lock (_bloqueo)
            {
                DataRow? fila = _dsMesaLibre.Juegos.Rows.Find(id);
                return Task.FromResult(fila is null ? null : Mapear(fila));
            }
        }

        public Task<int> ContarAsync()
        {
            lock (_bloqueo)
            {
                return Task.FromResult(_dsMesaLibre.Juegos.Rows.Count);
            }
        }

        public Task<IReadOnlyList<Categoria>> ObtenerCategoriasAsync()
        {
            lock (_bloqueo)
            {
                IReadOnlyList<Categoria> lista = _dsMesaLibre.Categorias.AsEnumerable()
                    .Select(r => new Categoria { Id = r.Field<int>("Id"), Nombre = r.Field<string>("Nombre")! })
                    .OrderBy(c => c.Nombre)
                    .ToList();
                return Task.FromResult(lista);
            }
        }

        public Task<IReadOnlyList<Mecanica>> ObtenerMecanicasAsync()
        {
            lock (_bloqueo)
            {
                IReadOnlyList<Mecanica> lista = _dsMesaLibre.Mecanicas.AsEnumerable()
                    .Select(r => new Mecanica { Id = r.Field<int>("Id"), Nombre = r.Field<string>("Nombre")! })
                    .OrderBy(m => m.Nombre)
                    .ToList();
                return Task.FromResult(lista);
            }
        }

        // -------------- Escritura ------------------------------------------
        public Task<int> CrearAsync(Juego juego)
        {
            Validar(juego);

            lock (_bloqueo)
            {
                DataRow? fila = _dsMesaLibre.Juegos.NewRow();
                Rellenar(fila, juego);
                _dsMesaLibre.Juegos.Rows.Add(fila);

                juego.Id = fila.Field<int>("Id");
                VincularCatalogos(juego);

                _dsMesaLibre.AcceptChanges();
                Logger.Info($"Juego creado: {juego.Id} - {juego.Nombre}");
                return Task.FromResult(juego.Id);
            }
        }

        public Task<bool> ActualizarAsync(Juego juego)
        {
            Validar(juego);

            lock (_bloqueo)
            {
                DataRow? fila = _dsMesaLibre.Juegos.Rows.Find(juego.Id);
                if (fila is null) return Task.FromResult(false);

                Rellenar(fila, juego);

                // Se borran sus vínculos y se vuelven a crear con los nuevos
                foreach (string relacion in new[] { MesaLibreDataSet.RelJuegoCategorias,
                                             MesaLibreDataSet.RelJuegoMecanicas,
                                             MesaLibreDataSet.RelJuegoDisenadores })
                {
                    foreach (DataRow hija in fila.GetChildRows(relacion))
                        hija.Delete();
                }
                _dsMesaLibre.AcceptChanges();   // quita del todo las filas borradas antes de volver a añadirlas
                VincularCatalogos(juego);

                _dsMesaLibre.AcceptChanges();
                Logger.Info($"Juego actualizado: {juego.Id} - {juego.Nombre}");
                return Task.FromResult(true);
            }
        }

        public Task<bool> EliminarAsync(int id)
        {
            lock (_bloqueo)
            {
                DataRow? fila = _dsMesaLibre.Juegos.Rows.Find(id);
                if (fila is null) return Task.FromResult(false);

                string nombre = fila.Field<string>("Nombre");
                fila.Delete();          // las relaciones borran en cascada sus filas intermedias
                _dsMesaLibre.AcceptChanges();

                Logger.Info($"Juego eliminado: {id} - {nombre}");
                return Task.FromResult(true);
            }
        }

        public Task ImportarAsync(ResultadoImportacion datos)
        {
            lock (_bloqueo)
            {
                _dsMesaLibre.VaciarTodo();
                _dsMesaLibre.EnforceConstraints = false;   // más rápido durante la carga masiva

                try
                {
                    foreach (Categoria c in datos.Categorias) c.Id = InsertarCatalogo(_dsMesaLibre.Categorias, c.Nombre);
                    foreach (Mecanica m in datos.Mecanicas) m.Id = InsertarCatalogo(_dsMesaLibre.Mecanicas, m.Nombre);
                    foreach (Disenador d in datos.Disenadores) d.Id = InsertarCatalogo(_dsMesaLibre.Disenadores, d.Nombre);

                    foreach (Juego juego in datos.Juegos)
                    {
                        DataRow fila = _dsMesaLibre.Juegos.NewRow();
                        Rellenar(fila, juego);
                        _dsMesaLibre.Juegos.Rows.Add(fila);
                        juego.Id = fila.Field<int>("Id");

                        // Los catálogos ya tienen Id: el importador comparte los objetos entre juegos
                        foreach (Categoria c in juego.Categorias) _dsMesaLibre.JuegosCategorias.Rows.Add(juego.Id, c.Id);
                        foreach (Mecanica m in juego.Mecanicas) _dsMesaLibre.JuegosMecanicas.Rows.Add(juego.Id, m.Id);
                        foreach (Disenador d in juego.Disenadores) _dsMesaLibre.JuegosDisenadores.Rows.Add(juego.Id, d.Id);
                    }

                    _dsMesaLibre.EnforceConstraints = true;    // aquí se comprueban claves y relaciones de golpe
                    _dsMesaLibre.AcceptChanges();
                }
                catch (Exception ex)
                {
                    Logger.Error("Error cargando la importación en el DataSet", ex);
                    _dsMesaLibre.VaciarTodo();
                    _dsMesaLibre.EnforceConstraints = true;
                    throw;
                }

                Logger.Info($"DataSet cargado con {_dsMesaLibre.Juegos.Rows.Count} juegos");
                return Task.CompletedTask;
            }
        }

        // -------------- Ayudantes ------------------------------------------
        private static void Validar(Juego juego)
        {
            if (string.IsNullOrWhiteSpace(juego.Nombre))
                throw new ArgumentException("El juego debe tener nombre");
            if (juego.MinJugadores < 1 || juego.MaxJugadores < juego.MinJugadores)
                throw new ArgumentException("El número de jugadores no es válido");
            if (juego.MinDuracion < 0 || juego.MaxDuracion < juego.MinDuracion)
                throw new ArgumentException("La duración no es válida");
        }

        /// <summary>Copia los datos del Juego a la fila (todo menos el Id).</summary>
        private static void Rellenar(DataRow fila, Juego j)
        {
            fila["BggId"] = j.BggId;
            fila["Nombre"] = j.Nombre.Trim();
            fila["Descripcion"] = (object?)j.Descripcion ?? DBNull.Value;
            fila["AnioPublicacion"] = (object?)j.AnioPublicacion ?? DBNull.Value;
            fila["Url"] = (object?)j.Url ?? DBNull.Value;
            fila["ImagenUrl"] = (object?)j.ImagenUrl ?? DBNull.Value;
            fila["MinJugadores"] = j.MinJugadores;
            fila["MaxJugadores"] = j.MaxJugadores;
            fila["MinDuracion"] = j.MinDuracion;
            fila["MaxDuracion"] = j.MaxDuracion;
            fila["EdadMinima"] = j.EdadMinima;
            fila["Complejidad"] = j.Complejidad;
            fila["ValoracionMedia"] = j.ValoracionMedia;
            fila["NumValoraciones"] = j.NumValoraciones;
            fila["RankingGeneral"] = j.RankingGeneral;
            fila["Propietarios"] = j.Propietarios;
            fila["EnListaDeseos"] = j.EnListaDeseos;
            fila["PrecioAmazon"] = (object?)j.PrecioAmazon ?? DBNull.Value;
        }

        /// <summary>Convierte una fila en Juego, con sus categorías, mecánicas y diseñadores.</summary>
        private static Juego Mapear(DataRow r)
        {
            Juego juego = new Juego
            {
                Id              = r.Field<int>("Id"),
                BggId           = r.Field<int>("BggId"),
                Nombre          = r.Field<string>("Nombre")!,
                Descripcion     = r.Field<string?>("Descripcion"),
                AnioPublicacion = r.Field<int?>("AnioPublicacion"),
                Url             = r.Field<string?>("Url"),
                ImagenUrl       = r.Field<string?>("ImagenUrl"),
                MinJugadores    = r.Field<int>("MinJugadores"),
                MaxJugadores    = r.Field<int>("MaxJugadores"),
                MinDuracion     = r.Field<int>("MinDuracion"),
                MaxDuracion     = r.Field<int>("MaxDuracion"),
                EdadMinima      = r.Field<int>("EdadMinima"),
                Complejidad     = r.Field<double>("Complejidad"),
                ValoracionMedia = r.Field<double>("ValoracionMedia"),
                NumValoraciones = r.Field<int>("NumValoraciones"),
                RankingGeneral  = r.Field<int>("RankingGeneral"),
                Propietarios    = r.Field<int>("Propietarios"),
                EnListaDeseos   = r.Field<int>("EnListaDeseos"),
                PrecioAmazon    = r.Field<decimal?>("PrecioAmazon")
            };

            // Fila del juego → filas intermedias → fila del catálogo
            foreach (var c in Catalogo(r, MesaLibreDataSet.RelJuegoCategorias, MesaLibreDataSet.RelCategoriaJuegos))
                juego.Categorias.Add(new Categoria { Id = c.Id, Nombre = c.Nombre });

            foreach (var m in Catalogo(r, MesaLibreDataSet.RelJuegoMecanicas, MesaLibreDataSet.RelMecanicaJuegos))
                juego.Mecanicas.Add(new Mecanica { Id = m.Id, Nombre = m.Nombre });

            foreach (var d in Catalogo(r, MesaLibreDataSet.RelJuegoDisenadores, MesaLibreDataSet.RelDisenadorJuegos))
                juego.Disenadores.Add(new Disenador { Id = d.Id, Nombre = d.Nombre });

            return juego;
        }

        private static IEnumerable<(int Id, string Nombre)> Catalogo(DataRow juego, string relHijas, string relPadre) =>
            juego.GetChildRows(relHijas)
                 .Select(h => h.GetParentRow(relPadre)!)
                 .Select(p => (p.Field<int>("Id"), p.Field<string>("Nombre")!))
                 .OrderBy(x => x.Item2);

        /// <summary>Enlaza el juego con sus catálogos; los que no existen se crean.</summary>
        private void VincularCatalogos(Juego juego)
        {
            foreach (int id in IdsCatalogo(_dsMesaLibre.Categorias, juego.Categorias.Select(c => (c.Id, c.Nombre))))
                _dsMesaLibre.JuegosCategorias.Rows.Add(juego.Id, id);

            foreach (int id in IdsCatalogo(_dsMesaLibre.Mecanicas, juego.Mecanicas.Select(m => (m.Id, m.Nombre))))
                _dsMesaLibre.JuegosMecanicas.Rows.Add(juego.Id, id);

            foreach (int id in IdsCatalogo(_dsMesaLibre.Disenadores, juego.Disenadores.Select(d => (d.Id, d.Nombre))))
                _dsMesaLibre.JuegosDisenadores.Rows.Add(juego.Id, id);
        }

        /// <summary>
        /// Resuelve cada elemento a su Id: primero por Id, si no por nombre, y si no existe lo crea.
        /// Devuelve Ids sin repetir.
        /// </summary>
        private static HashSet<int> IdsCatalogo(DataTable tabla, IEnumerable<(int Id, string Nombre)> elementos)
        {
            HashSet<int> ids = new HashSet<int>();

            foreach (var (id, nombre) in elementos)
            {
                if (id > 0 && tabla.Rows.Find(id) is not null)
                {
                    ids.Add(id);
                }
                else if (!string.IsNullOrWhiteSpace(nombre))
                {
                    ids.Add(BuscarIdPorNombre(tabla, nombre) ?? InsertarCatalogo(tabla, nombre));
                }
                else
                {
                    throw new ArgumentException($"Elemento de {tabla.TableName} sin Id válido ni nombre");
                }
            }

            return ids;
        }

        private static int? BuscarIdPorNombre(DataTable tabla, string nombre) =>
            tabla.AsEnumerable()
                 .Where(r => string.Equals(r.Field<string>("Nombre"), nombre.Trim(), StringComparison.OrdinalIgnoreCase))
                 .Select(r => (int?)r.Field<int>("Id"))
                 .FirstOrDefault();

        private static int InsertarCatalogo(DataTable tabla, string nombre)
        {
            DataRow fila = tabla.NewRow();
            fila["Nombre"] = nombre.Trim();
            tabla.Rows.Add(fila);
            return fila.Field<int>("Id");
        }

        private static IEnumerable<DataRow> Ordenar(IEnumerable<DataRow> filas, OrdenJuegos orden) => orden switch
        {
            // Ranking 0 = sin ranking → al final
            OrdenJuegos.Ranking => filas.OrderBy(r => r.Field<int>("RankingGeneral") == 0 ? int.MaxValue : r.Field<int>("RankingGeneral")),
            OrdenJuegos.Valoracion => filas.OrderByDescending(r => r.Field<double>("ValoracionMedia")),
            OrdenJuegos.Nombre => filas.OrderBy(r => r.Field<string>("Nombre"), StringComparer.CurrentCultureIgnoreCase),
            OrdenJuegos.Complejidad => filas.OrderBy(r => r.Field<double>("Complejidad")),
            // Sin año → al final
            OrdenJuegos.AnioPublicacion => filas.OrderByDescending(r => r.Field<int?>("AnioPublicacion") ?? int.MinValue),
            _ => filas
        };

        private static ResultadoPaginado<Juego> Vacio(int pagina, int tamano) =>
            new() { Elementos = new List<Juego>(), Total = 0, Pagina = pagina, TamanoPagina = tamano };
    }
}