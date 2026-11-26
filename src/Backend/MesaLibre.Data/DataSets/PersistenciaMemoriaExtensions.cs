// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

using MesaLibre.Data.Configuracion;
using MesaLibre.Data.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace MesaLibre.Data.DataSets;

/// <summary>
/// Registra la persistencia en memoria (DataSet) en el contenedor de dependencias.
/// </summary>
public static class PersistenciaMemoriaExtensions
{
    /// <summary>Modo Memoria completo: juegos y usuarios en el DataSet.</summary>
    public static IServiceCollection AddPersistenciaMemoria(this IServiceCollection servicios)
    {
        servicios.AddJuegosEnMemoria();
        // Singleton: el DataSet ES la base de datos; si se creara uno por petición se perderían los datos
        servicios.AddSingleton<IUsuarioRepository, DataSetUsuarioRepository>();
        servicios.AddSingleton<IInicializadorPersistencia, InicializadorMemoria>();
        return servicios;
    }

    /// <summary>
    /// Solo el almacén de juegos en memoria, con clave "Memoria" (servicio keyed).
    /// La API lo registra siempre, aunque use MySQL/SQLite, para poder importar a memoria.
    /// </summary>
    public static IServiceCollection AddJuegosEnMemoria(this IServiceCollection servicios)
    {
        // TryAdd: si ya está registrado (modo Memoria) no se crea un segundo DataSet
        servicios.TryAddKeyedSingleton<IJuegoRepository, DataSetJuegoRepository>(ModoPersistencia.Memoria);
        return servicios;
    }

    /// <summary>En memoria no hay esquema que crear: las tablas las monta el propio DataSet.</summary>
    private sealed class InicializadorMemoria : IInicializadorPersistencia
    {
        public Task InicializarAsync() => Task.CompletedTask;
    }
}
