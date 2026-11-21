// ------------------------------------------------------------
// Proyecto: MesaLibre
// Autora: Irene Jiménez Rubio - 2026
// ------------------------------------------------------------

using MesaLibre.Data.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace MesaLibre.Data.DataSets;

/// <summary>
/// Registra la persistencia en memoria (DataSet) en el contenedor de dependencias.
/// </summary>
public static class PersistenciaMemoriaExtensions
{
    public static IServiceCollection AddPersistenciaMemoria(this IServiceCollection servicios)
    {
        // Singleton: el DataSet ES la base de datos; si se creara uno por petición se perderían los datos
        servicios.AddSingleton<IJuegoRepository, DataSetJuegoRepository>();
        servicios.AddSingleton<IUsuarioRepository, DataSetUsuarioRepository>();
        servicios.AddSingleton<IInicializadorPersistencia, InicializadorMemoria>();
        return servicios;
    }

    /// <summary>En memoria no hay esquema que crear: las tablas las monta el propio DataSet.</summary>
    private sealed class InicializadorMemoria : IInicializadorPersistencia
    {
        public Task InicializarAsync() => Task.CompletedTask;
    }
}
