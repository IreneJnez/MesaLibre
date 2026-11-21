// ------------------------------------------------------------
// Proyecto: MesaLibre
// Autora: Irene Jiménez Rubio - 2026
// ------------------------------------------------------------

using MesaLibre.Domain.Entidades;

namespace MesaLibre.Data.Common;

/// <summary>
/// Reglas que debe cumplir un juego antes de guardarse, sea cual sea la persistencia.
/// Lanza ArgumentException, que el ManejadorErrores convierte en un 400.
/// </summary>
public static class ReglasJuego
{
    public static void Validar(Juego juego)
    {
        if (string.IsNullOrWhiteSpace(juego.Nombre))
            throw new ArgumentException("El juego debe tener nombre");
        if (juego.MinJugadores < 1 || juego.MaxJugadores < juego.MinJugadores)
            throw new ArgumentException("El número de jugadores no es válido");
        if (juego.MinDuracion < 0 || juego.MaxDuracion < juego.MinDuracion)
            throw new ArgumentException("La duración no es válida");
    }
}
