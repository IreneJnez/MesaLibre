// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

using System.ComponentModel;
using MesaLibre.Data.Interfaces;
using MesaLibre.Domain.Common;
using MesaLibre.Domain.Entidades;
using MesaLibre.Domain.Filtros;
using MesaLibre.Domain.Logging;
using ModelContextProtocol;
using ModelContextProtocol.Server;

namespace MesaLibre.MCPServer.Tools;

/// <summary>
/// Tools MCP sobre los juegos.
/// </summary>
[McpServerToolType]
public class JuegosTools(IJuegoRepository repositorio)
{
    #region Reglas
    private const int Top = 15;

    // Regla 0: "Listar los 10 juegos mejor posicionados en el ranking"
    [McpServerTool(Name = "listar_juegos")]
    [Description("Devuelve los 10 juegos de mesa mejor posicionados en el ranking de BoardGameGeek.")]
    public async Task<IReadOnlyList<JuegoResumen>> ListarJuegos()
    {
        Logger.Info("MCP tool listar_juegos");
        return await BuscarTopAsync(new FiltroJuegos(), 10);
    }

    // Regla 1: "Jugadores MÁXIMO X, tiempo MÁXIMO X → los 15 primeros del ranking"
    [McpServerTool(Name = "juegos_por_jugadores_y_duracion")]
    [Description("Devuelve los 15 juegos mejor posicionados en el ranking que son para COMO MÁXIMO " +
                 "el número de jugadores indicado (su máximo de jugadores no lo supera) y cuya partida " +
                 "dura como mucho los minutos indicados. Úsala solo si el usuario dice 'máximo', " +
                 "'como mucho' o 'hasta' N jugadores.")]
    public async Task<IReadOnlyList<JuegoResumen>> JuegosPorJugadoresYDuracion(
        [Description("Número máximo de jugadores.")] int jugadoresMaximo,
        [Description("Duración máxima de la partida en minutos.")] int minutosMaximo)
    {
        Logger.Info($"MCP tool juegos_por_jugadores_y_duracion: jugadoresMaximo={jugadoresMaximo}, minutosMaximo={minutosMaximo}");

        if (jugadoresMaximo < 1)
            throw Rechazar("El número máximo de jugadores debe ser 1 o más.");
        if (minutosMaximo < 1)
            throw Rechazar("La duración máxima debe ser de 1 minuto o más.");

        return await BuscarTopAsync(new FiltroJuegos
        {
            JugadoresMaximo = jugadoresMaximo,
            DuracionMaxima = minutosMaximo
        });
    }

    // Sin regla: la usa el LLM para "exactamente N jugadores" o "de N jugadores"
    [McpServerTool(Name = "juegos_para_jugadores_y_duracion")]
    [Description("Devuelve los 15 juegos mejor posicionados en el ranking que se pueden jugar con " +
                 "EXACTAMENTE el número de jugadores indicado (ese número está entre su mínimo y su máximo) " +
                 "y cuya partida dura como mucho los minutos indicados. Úsala cuando el usuario pide juegos " +
                 "'de', 'para' o 'exactamente' N jugadores, sin decir 'máximo'.")]
    public async Task<IReadOnlyList<JuegoResumen>> JuegosParaJugadoresYDuracion(
        [Description("Número exacto de jugadores que van a jugar.")] int jugadores,
        [Description("Duración máxima de la partida en minutos.")] int minutosMaximo)
    {
        Logger.Info($"MCP tool juegos_para_jugadores_y_duracion: jugadores={jugadores}, minutosMaximo={minutosMaximo}");

        if (jugadores < 1)
            throw Rechazar("El número de jugadores debe ser 1 o más.");
        if (minutosMaximo < 1)
            throw Rechazar("La duración máxima debe ser de 1 minuto o más.");

        return await BuscarTopAsync(new FiltroJuegos
        {
            Jugadores = jugadores,
            DuracionMaxima = minutosMaximo
        });
    }

    // Regla 2: "Precio en USD entre dos precios → los 15 primeros de ese ranking"
    [McpServerTool(Name = "juegos_por_precio")]
    [Description("Devuelve los 15 juegos mejor posicionados en el ranking cuyo precio en Amazon, " +
                 "en dólares (USD), está entre el precio mínimo y el máximo indicados. " +
                 "Los juegos sin precio no aparecen.")]
    public async Task<IReadOnlyList<JuegoResumen>> JuegosPorPrecio(
        [Description("Precio mínimo en dólares (USD).")] decimal precioMinimo,
        [Description("Precio máximo en dólares (USD).")] decimal precioMaximo)
    {
        Logger.Info($"MCP tool juegos_por_precio: precioMinimo={precioMinimo}, precioMaximo={precioMaximo}");

        if (precioMinimo < 0 || precioMaximo < 0)
            throw Rechazar("Los precios no pueden ser negativos.");

        // Si vienen al revés ("entre 50 y 20"), se intercambian en vez de dar error
        if (precioMinimo > precioMaximo)
            (precioMinimo, precioMaximo) = (precioMaximo, precioMinimo);

        return await BuscarTopAsync(new FiltroJuegos
        {
            PrecioMinimo = precioMinimo,
            PrecioMaximo = precioMaximo
        });
    }

    // Regla 3: "Por edad y dificultad"
    [McpServerTool(Name = "juegos_por_edad_y_dificultad")]
    [Description("Devuelve los 15 juegos mejor posicionados en el ranking que puede jugar una persona " +
                 "de la edad indicada y que tienen la dificultad indicada.")]
    public async Task<IReadOnlyList<JuegoResumen>> JuegosPorEdadYDificultad(
        [Description("Edad del jugador más joven, en años.")] int edad,
        [Description("Dificultad del juego: \"facil\", \"media\" o \"dificil\".")] string dificultad)
    {
        Logger.Info($"MCP tool juegos_por_edad_y_dificultad: edad={edad}, dificultad={dificultad}");

        if (edad < 1)
            throw Rechazar("La edad debe ser 1 o más.");

        RangoComplejidad(dificultad, out double minima, out double maxima);

        return await BuscarTopAsync(new FiltroJuegos
        {
            Edad = edad,
            ComplejidadMinima = minima,
            ComplejidadMaxima = maxima
        });
    }

    // Regla 4: "Recomiéndame uno al azar de X personas"
    [McpServerTool(Name = "juego_aleatorio")]
    [Description("Recomienda un único juego elegido al azar que se puede jugar con el número de personas indicado.")]
    public async Task<JuegoResumen> JuegoAleatorio(
        [Description("Número de personas que van a jugar.")] int jugadores)
    {
        Logger.Info($"MCP tool juego_aleatorio: jugadores={jugadores}");

        if (jugadores < 1)
            throw Rechazar("El número de jugadores debe ser 1 o más.");

        FiltroJuegos filtro = new() { Jugadores = jugadores, TamanoPagina = 1 };

        // 1ª consulta: solo para saber cuántos juegos cumplen el filtro (Total)
        ResultadoPaginado<Juego> cuantos = await repositorio.BuscarAsync(filtro);
        if (cuantos.Total == 0)
            throw Rechazar($"No hay ningún juego para {jugadores} jugadores.");

        // 2ª consulta: con páginas de 1 elemento, la página N es el juego N → elegimos una al azar
        filtro.Pagina = Random.Shared.Next(1, cuantos.Total + 1);
        ResultadoPaginado<Juego> elegido = await repositorio.BuscarAsync(filtro);

        Logger.Info($"MCP juego_aleatorio → {elegido.Elementos[0].Nombre} (entre {cuantos.Total} posibles)");
        return JuegoResumen.Desde(elegido.Elementos[0]);
    }

    // Regla 5: "Cuántos juegos hay en total"
    [McpServerTool(Name = "contar_juegos")]
    [Description("Devuelve cuántos juegos de mesa hay en total en el catálogo.")]
    public async Task<int> ContarJuegos()
    {
        Logger.Info("MCP tool contar_juegos");
        return await repositorio.ContarAsync();
    }

    // Regla 6: "Listar categorías"
    [McpServerTool(Name = "listar_categorias")]
    [Description("Devuelve los nombres de todas las categorías de juegos que hay en el catálogo " +
                 "(por ejemplo: Economic, Fantasy, Card Game), ordenados alfabéticamente.")]
    public async Task<List<string>> ListarCategorias()
    {
        Logger.Info("MCP tool listar_categorias");
        IReadOnlyList<Categoria> categorias = await repositorio.ObtenerCategoriasAsync();

        List<string> nombres = new List<string>();
        foreach (Categoria categoria in categorias)
        {
            nombres.Add(categoria.Nombre);
        }

        nombres.Sort();
        return nombres;
    }
    #endregion

    #region Auxiliares
    /// <summary>Primera página del filtro, ordenada por ranking, convertida a JuegoResumen.</summary>
    private async Task<IReadOnlyList<JuegoResumen>> BuscarTopAsync(FiltroJuegos filtro, int cantidad = Top)
    {
        filtro.Orden = OrdenJuegos.Ranking;
        filtro.Pagina = 1;
        filtro.TamanoPagina = cantidad;

        ResultadoPaginado<Juego> resultado = await repositorio.BuscarAsync(filtro);

        Logger.Info($"MCP resultado: {resultado.Elementos.Count} juegos devueltos (de {resultado.Total} que cumplen el filtro)");
        return resultado.Elementos.Select(JuegoResumen.Desde).ToList();
    }

    /// <summary>
    /// Deja un AVISO en el log y crea la McpException que se devuelve al cliente.
    /// Se usa así: throw Rechazar("mensaje");
    /// </summary>
    private static McpException Rechazar(string mensaje)
    {
        Logger.Aviso($"MCP petición rechazada: {mensaje}");
        return new McpException(mensaje);
    }

    /// <summary>
    /// La complejidad de BGG va de 1 (ligero) a 5 (muy complejo).
    /// La traducimos a tres niveles fáciles de pedir en lenguaje natural.
    /// </summary>
    private void RangoComplejidad(string dificultad, out double minima, out double maxima)
    {
        string nivel = dificultad.Trim().ToLowerInvariant();

        switch (nivel)
        {
            case "facil":
            case "fácil":
                minima = 1.0;
                maxima = 2.0;
                break;

            case "media":
            case "medio":
                minima = 2.0;
                maxima = 3.5;
                break;

            case "dificil":
            case "difícil":
                minima = 3.5;
                maxima = 5.0;
                break;

            default:
                throw Rechazar($"Dificultad no válida: \"{dificultad}\". Usa facil, media o dificil.");
        }
    }
    #endregion
}