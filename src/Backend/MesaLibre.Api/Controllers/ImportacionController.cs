// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autora: Irene Jiménez Rubio - 2026
// // ------------------------------------------------------------

using MesaLibre.Api.Helpers;
using MesaLibre.Data.Import;
using MesaLibre.Data.Interfaces;
using MesaLibre.Domain.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MesaLibre.Api.Controllers
{
    [ApiController]
    [Authorize(Roles = Roles.Admin)]
    [Route("api/importacion")]
    public class ImportacionController(CsvJuegoImporter importador, IJuegoRepository repositorio, 
        IConfiguration configuracion, IWebHostEnvironment entorno) : ControllerBase
    {
        /// <summary>
        /// POST api/importacion
        /// Vuelve a leer el CSV configurado y sustituye todos los juegos.
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Importar()
        {
            string rutaCsv = RutaArchivos.Buscar(entorno.ContentRootPath, configuracion["Importacion:RutaCsv"]!);

            ResultadoImportacion datos = importador.Importar(rutaCsv);
            await repositorio.ImportarAsync(datos);

            return Ok(new
            {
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
