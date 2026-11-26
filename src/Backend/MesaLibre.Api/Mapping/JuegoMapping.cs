// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

using MesaLibre.Api.Dtos;
using MesaLibre.Domain.Entidades;

namespace MesaLibre.Api.Mapping;

/// <summary>Conversión entre entidades del dominio y DTOs de la API.</summary>
public static class JuegoMapping
{
    public static JuegoDto ADto(this Juego j) => new()
    {
        Id = j.Id,
        BggId = j.BggId,
        Nombre = j.Nombre,
        Descripcion = j.Descripcion,
        AnioPublicacion = j.AnioPublicacion,
        Url = j.Url,
        ImagenUrl = j.ImagenUrl,
        MinJugadores = j.MinJugadores,
        MaxJugadores = j.MaxJugadores,
        MinDuracion = j.MinDuracion,
        MaxDuracion = j.MaxDuracion,
        EdadMinima = j.EdadMinima,
        Complejidad = j.Complejidad,
        ValoracionMedia = j.ValoracionMedia,
        NumValoraciones = j.NumValoraciones,
        RankingGeneral = j.RankingGeneral,
        PrecioAmazon = j.PrecioAmazon,
        Categorias = j.Categorias.Select(c => c.Nombre).ToList(),
        Mecanicas = j.Mecanicas.Select(m => m.Nombre).ToList(),
        Disenadores = j.Disenadores.Select(d => d.Nombre).ToList()
    };

    /// <summary>Para crear: un juego nuevo con los datos del cliente.</summary>
    public static Juego AEntidad(this JuegoGuardarDto dto) => Aplicar(dto, new Juego());

    /// <summary>
    /// Para editar: copia los datos del cliente sobre el juego existente,
    /// conservando lo que el cliente no puede cambiar (BggId, valoraciones, ranking...).
    /// </summary>
    public static Juego Aplicar(this JuegoGuardarDto dto, Juego juego)
    {
        juego.Nombre = dto.Nombre.Trim();
        juego.Descripcion = dto.Descripcion;
        juego.AnioPublicacion = dto.AnioPublicacion;
        juego.ImagenUrl = dto.ImagenUrl;
        juego.MinJugadores = dto.MinJugadores;
        juego.MaxJugadores = dto.MaxJugadores;
        juego.MinDuracion = dto.MinDuracion;
        juego.MaxDuracion = dto.MaxDuracion;
        juego.EdadMinima = dto.EdadMinima;
        juego.Complejidad = dto.Complejidad;

        juego.Categorias = dto.Categorias.Select(n => new Categoria { Nombre = n }).ToList();
        juego.Mecanicas = dto.Mecanicas.Select(n => new Mecanica { Nombre = n }).ToList();
        juego.Disenadores = dto.Disenadores.Select(n => new Disenador { Nombre = n }).ToList();

        return juego;
    }
}
