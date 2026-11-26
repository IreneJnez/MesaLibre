// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

namespace MesaLibre.Data.Interfaces;

/// <summary>
/// Lo que hay que preparar al arrancar, según la persistencia.
/// En memoria no hay nada que hacer; en MySQL se aplican las migraciones.
/// Así Program.cs no necesita saber qué persistencia hay detrás.
/// </summary>
public interface IInicializadorPersistencia
{
    Task InicializarAsync();
}
