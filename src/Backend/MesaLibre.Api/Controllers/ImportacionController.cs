// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autora: Irene Jiménez Rubio - 2026
// // ------------------------------------------------------------

using MesaLibre.Api.Helpers;
using MesaLibre.Data.Configuracion;
using MesaLibre.Data.Import;
using MesaLibre.Data.Interfaces;
using MesaLibre.Domain.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace MesaLibre.Api.Controllers
{
    [ApiController]
    [Authorize(Roles = Roles.Admin)]
    [Route("api/importacion")]
    public class ImportacionController(CsvJuegoImporter importador, IJuegoRepository repositorio, 
        IConfiguration configuracion, IWebHostEnvironment entorno,
        IOptions<PersistenciaOpciones> persistencia) : ControllerBase
    {
        /// <summary>
        /// POST api/importacion
        /// Vuelve a leer el CSV configurado y sustituye todos los juegos
        /// en la persistencia activa (memoria o MySQL, según appsettings.json).
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Importar()
        {
            string rutaCsv = RutaArchivos.Buscar(entorno.ContentRootPath, configuracion["Importacion:RutaCsv"]!);

            ResultadoImportacion datos = importador.Importar(rutaCsv);
            await repositorio.ImportarAsync(datos);

            return Ok(new
            {
                persistencia = persistencia.Value.Modo.ToString(),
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
