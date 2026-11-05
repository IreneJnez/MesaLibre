// ------------------------------------------------------------
// Proyecto: MesaLibre
// Autora: Irene Jiménez Rubio - 2026
// ------------------------------------------------------------

using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;
using CsvHelper;
using CsvHelper.Configuration;
using MesaLibre.Data.Import;
using MesaLibre.Domain.Entidades;
using MesaLibre.Domain.Logging;

namespace MesaLibre.Data.Import
{
    /// <summary>
    /// Lee el CSV de BoardGameGeek y lo convierte en entidades del dominio.
    /// </summary>
    public partial class CsvJuegoImporter
    {
        [GeneratedRegex(@"/boardgame/(\d+)")]
        private static partial Regex RegexBggId();

        public ResultadoImportacion Importar(string rutaCsv)
        {
            ResultadoImportacion resultado = new ResultadoImportacion();
            Stopwatch cronometro = Stopwatch.StartNew();

            Logger.Info($"Inicio de importación desde {rutaCsv}");

            if (!File.Exists(rutaCsv))
            {
                Logger.Error($"No existe el archivo {rutaCsv}");
                throw new FileNotFoundException("No se encontró el CSV de juegos", rutaCsv);
            }

            // Diccionarios para no repetir categorías, mecánicas ni diseñadores.
            // Así dos juegos con "Economic" comparten el mismo objeto Categoria.
            Dictionary<string, Categoria> categorias = new Dictionary<string, Categoria>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, Mecanica> mecanicas = new Dictionary<string, Mecanica>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, Disenador> disenadores = new Dictionary<string, Disenador>(StringComparer.OrdinalIgnoreCase);

            // El CSV usa "," como separador y "." como decimal → InvariantCulture
            CsvConfiguration config = new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                HeaderValidated = null,     // no falla si falta alguna columna que no usamos
                MissingFieldFound = null,   // una fila con menos columnas no rompe la lectura
                TrimOptions = TrimOptions.Trim
            };

            using StreamReader lector = new StreamReader(rutaCsv);
            using CsvReader csv = new CsvReader(lector, config);

            csv.Read();
            csv.ReadHeader();

            while (csv.Read())
            {
                int fila = csv.Parser.Row;

                try
                {
                    FilaCsv datos = csv.GetRecord<FilaCsv>();

                    if (string.IsNullOrWhiteSpace(datos.Nombre))
                    {
                        resultado.FilasSaltadas++;
                        Logger.Aviso($"Fila {fila} sin nombre de juego, se salta");
                        continue;
                    }

                    Juego juego = CrearJuego(datos);

                    foreach (string nombre in Separar(datos.Categorias))
                        juego.Categorias.Add(ObtenerOCrear(categorias, nombre, n => new Categoria { Nombre = n }));

                    foreach (string nombre in Separar(datos.Mecanicas))
                        juego.Mecanicas.Add(ObtenerOCrear(mecanicas, nombre, n => new Mecanica { Nombre = n }));

                    foreach (string nombre in Separar(datos.Disenadores))
                        juego.Disenadores.Add(ObtenerOCrear(disenadores, nombre, n => new Disenador { Nombre = n }));

                    resultado.Juegos.Add(juego);
                }
                catch (CsvHelperException ex)
                {
                    // Dato con formato no válido (p. ej. texto en una columna numérica)
                    resultado.FilasSaltadas++;
                    Logger.Error($"Fila {fila} con formato no válido, se salta", ex);
                }
            }

            resultado.Categorias.AddRange(categorias.Values);
            resultado.Mecanicas.AddRange(mecanicas.Values);
            resultado.Disenadores.AddRange(disenadores.Values);
            resultado.TiempoMs = cronometro.ElapsedMilliseconds;

            Logger.Info($"Importación terminada: {resultado}");
            return resultado;
        }

        private static Juego CrearJuego(FilaCsv d)
        {
            int minJugadores = d.MinJugadores ?? 1;
            int minDuracion = d.MinDuracion ?? 0;

            return new Juego
            {
                BggId = ExtraerBggId(d.Url),
                Nombre = d.Nombre!.Trim(),
                Descripcion = d.Descripcion,
                Url = d.Url,
                AnioPublicacion = d.AnioPublicacion is > 0 ? d.AnioPublicacion : null,
                MinJugadores = minJugadores,
                MaxJugadores = Math.Max(d.MaxJugadores ?? minJugadores, minJugadores),
                MinDuracion = minDuracion,
                MaxDuracion = Math.Max(d.MaxDuracion ?? minDuracion, minDuracion),
                EdadMinima = d.EdadMinima ?? 0,
                Complejidad = d.Complejidad ?? 0,
                ValoracionMedia = d.ValoracionMedia ?? 0,
                NumValoraciones = d.NumValoraciones ?? 0,
                RankingGeneral = d.RankingGeneral ?? 0,
                Propietarios = d.Propietarios ?? 0,
                EnListaDeseos = d.EnListaDeseos ?? 0,
                PrecioAmazon = d.PrecioAmazon
            };
        }

        /// <summary>"Economic; Trains; Transportation" → ["Economic", "Trains", "Transportation"]</summary>
        private static IEnumerable<string> Separar(string? valor) =>
            string.IsNullOrWhiteSpace(valor) ? [] : valor.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                       .Distinct(StringComparer.OrdinalIgnoreCase);

        private static T ObtenerOCrear<T>(Dictionary<string, T> catalogo, string nombre, Func<string, T> crear)
        {
            if (!catalogo.TryGetValue(nombre, out T elemento))
            {
                elemento = crear(nombre);
                catalogo[nombre] = elemento;
            }
            return elemento;
        }

        private static int ExtraerBggId(string? url)
        {
            if (url is null) return 0;
            Match coincidencia = RegexBggId().Match(url);
            return coincidencia.Success ? int.Parse(coincidencia.Groups[1].Value) : 0;
        }
    }
}