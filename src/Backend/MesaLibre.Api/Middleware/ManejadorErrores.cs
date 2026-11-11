// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autora: Irene Jiménez Rubio - 2026
// // ------------------------------------------------------------

using MesaLibre.Domain.Logging;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace MesaLibre.Api.Middleware;

/// <summary>
/// Captura cualquier excepción que llegue sin controlar, la escribe en el log del día
/// y devuelve al cliente un error limpio (sin stack trace).
/// Así no hace falta try/catch en cada controlador.
/// </summary>
public class ManejadorErrores(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception ex, CancellationToken ct)
    {
        var (estado, titulo) = ex switch
        {
            ArgumentException => (StatusCodes.Status400BadRequest, "Petición no válida"),
            KeyNotFoundException => (StatusCodes.Status404NotFound, "No encontrado"),
            FileNotFoundException => (StatusCodes.Status500InternalServerError, "Archivo no encontrado"),
            _ => (StatusCodes.Status500InternalServerError, "Error interno del servidor")
        };

        Logger.Error($"{http.Request.Method} {http.Request.Path} → {estado}", ex);

        http.Response.StatusCode = estado;

        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = http,
            Exception = ex,
            ProblemDetails = new ProblemDetails
            {
                Status = estado,
                Title = titulo,
                // Los errores 400 sí explican qué está mal; los 500 no enseñan detalles internos
                Detail = estado < 500 ? ex.Message : "Ha ocurrido un error. Revisa el log del servidor."
            }
        });
    }
}
