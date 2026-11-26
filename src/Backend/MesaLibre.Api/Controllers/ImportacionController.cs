// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

using MesaLibre.Api.Helpers;
using MesaLibre.Data.Configuracion;
using MesaLibre.Data.Import;
using MesaLibre.Data.Interfaces;
using MesaLibre.Domain.Logging;
using MesaLibre.Domain.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MesaLibre.Api.Controllers
{
    /// <summary>
    /// Importación del CSV de Kaggle. Solo Admin.
    /// </summary>
    [ApiController]
    [Authorize(Roles = Roles.Admin)]
    [Route("api/importacion")]
    public class ImportacionController(CsvJuegoImporter importador, IServiceProvider servicios,
        OrigenJuegos origen, IConfiguration configuracion, IWebHostEnvironment entorno) : ControllerBase
    {
        /// <summary>
        /// GET api/importacion/estado
        /// De dónde salen ahora los juegos y a qué destinos se puede importar.
        /// </summary>
        [HttpGet("estado")]
        public async Task<IActionResult> Estado()
        {
            IJuegoRepository activo = servicios.GetRequiredKeyedService<IJuegoRepository>(origen.Activo);

            return Ok(new
            {
                activo = origen.Activo.ToString(),
                baseDatos = origen.BaseDatos.ToString(),
                disponibles = origen.Disponibles.Select(d => d.ToString()),
                juegos = await activo.ContarAsync()
            });
        }

        /// <summary>
        /// POST api/importacion?destino=Memoria
        /// Lee el CSV y sustituye todos los juegos del destino (Memoria, MySql o Sqlite).
        /// Ese destino pasa a ser el origen activo de api/juegos.
        /// Sin destino: importa en el origen activo.
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Importar([FromQuery] ModoPersistencia? destino)
        {
            ModoPersistencia elegido = destino ?? origen.Activo;

            // Solo existen Memoria y la base de datos de appsettings.json
            IJuegoRepository? repositorio = servicios.GetKeyedService<IJuegoRepository>(elegido);
            if (repositorio is null)
            {
                return Problem(
                    detail: $"La API no tiene configurado {elegido}. " +
                            $"Destinos disponibles: {string.Join(", ", origen.Disponibles)}.",
                    statusCode: StatusCodes.Status400BadRequest);
            }

            string rutaCsv = RutaArchivos.Buscar(entorno.ContentRootPath, configuracion["Importacion:RutaCsv"]!);

            ResultadoImportacion datos = importador.Importar(rutaCsv);
            await repositorio.ImportarAsync(datos);

            origen.Activo = elegido;
            // El detalle (juegos, catálogos, tiempo) ya lo escribe el importador
            Logger.Info($"Importación guardada en {elegido}. Origen activo de los juegos: {elegido}.");

            return Ok(new
            {
                persistencia = elegido.ToString(),
                juegos = datos.Juegos.Count,
                categorias = datos.Categorias.Count,
                mecanicas = datos.Mecanicas.Count,
                disenadores = datos.Disenadores.Count,
                filasSaltadas = datos.FilasSaltadas,
                tiempoMs = datos.TiempoMs
            });
        }
    }
}
