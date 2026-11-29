// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

using MesaLibre.Api.Dtos;
using MesaLibre.Domain.Logging;
using MesaLibre.MCPCliente;
using Microsoft.AspNetCore.Mvc;
using ModelContextProtocol;

namespace MesaLibre.Api.Controllers
{
    /// <summary>
    /// Controlador MCP: recibe preguntas en lenguaje natural de los clientes (WPF, consola...)
    /// y las resuelve con el cliente MCP (enrutador + MesaLibre.MCPServer). Requiere token.
    /// </summary>
    [ApiController]
    [Route("api/mcp")]
    public class McpController(AsistenteMcp asistente) : ControllerBase
    {
        /// <summary>
        /// POST api/mcp/preguntar
        /// Devuelve el enrutador que decidió, la tool llamada, sus argumentos y la respuesta de la tool.
        /// </summary>
        [HttpPost("preguntar")]
        public async Task<IActionResult> Preguntar([FromBody] PreguntaMcpPeticion peticion)
        {
            Logger.Info($"Pregunta MCP de {User.Identity?.Name}: \"{peticion.Pregunta}\"");

            try
            {
                RespuestaAsistente respuesta = await asistente.PreguntarAsync(peticion.Pregunta.Trim());
                return Ok(respuesta);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or McpException)
            {
                // El servidor MCP o Groq no responden: el detalle ya está en el log
                Logger.Error("Pregunta MCP: no se pudo completar", ex);
                return Problem(
                    detail: "El asistente MCP no está disponible. Comprueba que MesaLibre.MCPServer está en marcha " +
                            "y que la API key de Groq es válida.",
                    statusCode: StatusCodes.Status503ServiceUnavailable);
            }
        }

        /// <summary>
        /// GET api/mcp/enrutador
        /// Qué enrutadores están activos, en orden (por ejemplo "Reglas → Llm").
        /// </summary>
        [HttpGet("enrutador")]
        public IActionResult Enrutador()
        {
            return Ok(new { enrutador = asistente.Descripcion });
        }
    }
}
