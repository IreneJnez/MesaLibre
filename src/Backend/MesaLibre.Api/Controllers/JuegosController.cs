// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

using MesaLibre.Api.Dtos;
using MesaLibre.Api.Mapping;
using MesaLibre.Data.Interfaces;
using MesaLibre.Domain.Common;
using MesaLibre.Domain.Entidades;
using MesaLibre.Domain.Filtros;
using MesaLibre.Domain.Logging;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MesaLibre.Api.Controllers;

/// <summary>
/// CRUD de juegos. Solo conoce IJuegoRepository: no sabe si detrás hay DataSet o MySQL.
/// Exige token (cualquier rol).
/// </summary>
[ApiController]
[Authorize]
[Route("api/juegos")]
public class JuegosController(IJuegoRepository repositorio) : ControllerBase
{
    /// <summary>
    /// GET api/juegos
    /// Todos los filtros son opcionales.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<ResultadoPaginado<JuegoDto>>> Buscar([FromQuery] FiltroJuegos filtro)
    {
        ResultadoPaginado<Juego> resultado = await repositorio.BuscarAsync(filtro);
        Logger.Info($"Búsqueda de juegos: {resultado.Total} resultados, página {resultado.Pagina}.");

        return Ok(new ResultadoPaginado<JuegoDto>
        {
            Elementos = resultado.Elementos.Select(j => j.ADto()).ToList(),
            Total = resultado.Total,
            Pagina = resultado.Pagina,
            TamanoPagina = resultado.TamanoPagina
        });
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<JuegoDto>> ObtenerPorId(int id)
    {
        Juego? juego = await repositorio.ObtenerPorIdAsync(id);
        if (juego is null)
        {
            Logger.Aviso($"Juego no encontrado: {id}.");
            return Problem(detail: $"No existe ningún juego con Id {id}.", statusCode: StatusCodes.Status404NotFound);
        }

        Logger.Info($"Juego consultado: {id}.");
        return Ok(juego.ADto());
    }

    [HttpPost]
    public async Task<ActionResult<JuegoDto>> Crear(JuegoGuardarDto dto)
    {
        int id = await repositorio.CrearAsync(dto.AEntidad());
        Juego? creado = await repositorio.ObtenerPorIdAsync(id);
        Logger.Info($"Juego creado: {id}.");

        // 201 Created + cabecera Location: api/juegos/{id}
        return CreatedAtAction(nameof(ObtenerPorId), new { id }, creado!.ADto());
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Actualizar(int id, JuegoGuardarDto dto)
    {
        Juego? existente = await repositorio.ObtenerPorIdAsync(id);
        if (existente is null)
        {
            Logger.Aviso($"No se puede actualizar. Juego no encontrado: {id}.");
            return Problem(detail: $"No existe ningún juego con Id {id}.", statusCode: StatusCodes.Status404NotFound);
        }

        await repositorio.ActualizarAsync(dto.Aplicar(existente));
        Logger.Info($"Juego actualizado: {id}.");
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Eliminar(int id)
    {
        bool eliminado = await repositorio.EliminarAsync(id);

        if (!eliminado)
        {
            Logger.Aviso($"No se puede eliminar. Juego no encontrado: {id}.");
            return Problem(detail: $"No existe ningún juego con Id {id}.", statusCode: StatusCodes.Status404NotFound);
        }

        Logger.Info($"Juego eliminado: {id}.");
        return NoContent();
    }

    /// <summary>Para rellenar desplegables de filtro en los clientes.</summary>
    [HttpGet("categorias")]
    public async Task<ActionResult<IEnumerable<string>>> Categorias()
    {
        List<string> categorias = (await repositorio.ObtenerCategoriasAsync()).Select(c => c.Nombre).ToList();
        Logger.Info($"Categorías consultadas: {categorias.Count}.");
        return Ok(categorias);
    }

    [HttpGet("mecanicas")]
    public async Task<ActionResult<IEnumerable<string>>> Mecanicas()
    {
        List<string> mecanicas = (await repositorio.ObtenerMecanicasAsync()).Select(m => m.Nombre).ToList();
        Logger.Info($"Mecánicas consultadas: {mecanicas.Count}.");
        return Ok(mecanicas);
    }
}
