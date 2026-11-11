using MesaLibre.Api.Dtos;
using MesaLibre.Api.Mapping;
using MesaLibre.Data.Interfaces;
using MesaLibre.Domain.Common;
using MesaLibre.Domain.Filtros;
using Microsoft.AspNetCore.Mvc;

namespace MesaLibre.Api.Controllers;

/// <summary>
/// CRUD de juegos. Solo conoce IJuegoRepository: no sabe si detrás hay DataSet o MySQL.
/// </summary>
[ApiController]
[Route("api/juegos")]
public class JuegosController(IJuegoRepository repositorio) : ControllerBase
{
    /// <summary>
    /// GET api/juegos?jugadores=4&amp;duracionMaxima=60&amp;orden=Valoracion&amp;pagina=1&amp;tamanoPagina=10
    /// Todos los filtros son opcionales.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<ResultadoPaginado<JuegoDto>>> Buscar([FromQuery] FiltroJuegos filtro)
    {
        var resultado = await repositorio.BuscarAsync(filtro);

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
        var juego = await repositorio.ObtenerPorIdAsync(id);
        return juego is null ? NotFound() : Ok(juego.ADto());
    }

    [HttpPost]
    public async Task<ActionResult<JuegoDto>> Crear(JuegoGuardarDto dto)
    {
        var id = await repositorio.CrearAsync(dto.AEntidad());
        var creado = await repositorio.ObtenerPorIdAsync(id);

        // 201 Created + cabecera Location: api/juegos/{id}
        return CreatedAtAction(nameof(ObtenerPorId), new { id }, creado!.ADto());
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Actualizar(int id, JuegoGuardarDto dto)
    {
        var existente = await repositorio.ObtenerPorIdAsync(id);
        if (existente is null) return NotFound();

        await repositorio.ActualizarAsync(dto.Aplicar(existente));
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Eliminar(int id) =>
        await repositorio.EliminarAsync(id) ? NoContent() : NotFound();

    /// <summary>Para rellenar desplegables de filtro en los clientes.</summary>
    [HttpGet("categorias")]
    public async Task<ActionResult<IEnumerable<string>>> Categorias() =>
        Ok((await repositorio.ObtenerCategoriasAsync()).Select(c => c.Nombre));

    [HttpGet("mecanicas")]
    public async Task<ActionResult<IEnumerable<string>>> Mecanicas() =>
        Ok((await repositorio.ObtenerMecanicasAsync()).Select(m => m.Nombre));
}
