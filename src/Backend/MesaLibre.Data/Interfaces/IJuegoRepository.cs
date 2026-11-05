// ------------------------------------------------------------
// Proyecto: MesaLibre
// Autora: Irene Jiménez Rubio - 2026
// ------------------------------------------------------------

using MesaLibre.Data.Import;
using MesaLibre.Domain.Common;
using MesaLibre.Domain.Entidades;
using MesaLibre.Domain.Filtros;
using System;
using System.Collections.Generic;
using System.Text;

namespace MesaLibre.Data.Interfaces
{
    public interface IJuegoRepository
    {
        Task<ResultadoPaginado<Juego>> BuscarAsync(FiltroJuegos filtro);
        Task<Juego?> ObtenerPorIdAsync(int id);
        Task<int> CrearAsync(Juego juego);
        Task<bool> ActualizarAsync(Juego juego);
        Task<bool> EliminarAsync(int id);
        Task ImportarAsync(ResultadoImportacion datos);
        Task<int> ContarAsync();
        Task<IReadOnlyList<Categoria>> ObtenerCategoriasAsync();
        Task<IReadOnlyList<Mecanica>> ObtenerMecanicasAsync();
    }
}