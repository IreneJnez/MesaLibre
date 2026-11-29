// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using MesaLibre.Domain.Logging;

namespace MesaLibre.MCPCliente.Enrutadores;

/// <summary>
/// Enrutador basado en reglas escritas a mano (sin LLM).
/// Si ninguna regla encaja devuelve null: entonces la pregunta pasará al LLM.
/// </summary>
public class EnrutadorReglas : IEnrutador
{
    #region Expresiones regulares
    private static readonly Regex NumeroJugadores = new Regex(@"(\d+)\s*(personas|jugadores)");
    // "maximo 4 jugadores", "como mucho 4 personas", "hasta 4 jugadores", "4 jugadores como maximo"
    private static readonly Regex JugadoresMaximo = new Regex(
        @"(?:maximo|como mucho|hasta|no mas de)\s+(?:de\s+)?(\d+)\s*(?:personas|jugadores)|(\d+)\s*(?:personas|jugadores)\s+(?:como\s+)?maximo\b");
    private static readonly Regex NumeroMinutos = new Regex(@"(\d+)\s*(minutos|min)\b");
    private static readonly Regex NumeroHoras = new Regex(@"(\d+)\s*horas?\b");
    private static readonly Regex EntreDosPrecios = new Regex(@"entre\s*\$?\s*(\d+(?:[.,]\d+)?)\s*\$?\s*(?:dolares|usd)?\s*y\s*\$?\s*(\d+(?:[.,]\d+)?)");
    private static readonly Regex Edad = new Regex(@"(\d+)\s*anos");
    private static readonly Regex Dificultad = new Regex(@"\b(facil|media|medio|dificil)\b");
    #endregion

    #region Punto de entrada
    public Task<LlamadaTool?> EnrutarAsync(string pregunta)
    {
        string texto = Normalizar(pregunta);

        // El orden importa: las reglas más concretas van primero.
        // Por ejemplo, "uno al azar para 3 personas" también tiene "3 personas",
        // así que el azar se comprueba antes que jugadores + duración.
        LlamadaTool? llamada = ReglaJuegoAleatorio(texto);

        if (llamada == null)
            llamada = ReglaPrecio(texto);

        if (llamada == null)
            llamada = ReglaEdadYDificultad(texto);

        if (llamada == null)
            llamada = ReglaJugadoresYDuracion(texto);

        if (llamada == null)
            llamada = ReglaContarJuegos(texto);

        if (llamada == null)
            llamada = ReglaListarCategorias(texto);

        if (llamada == null)
            llamada = ReglaListarJuegos(texto);

        if (llamada == null)
            Logger.Info($"Enrutador reglas: ninguna regla para \"{pregunta}\"");
        else
            Logger.Info($"Enrutador reglas: \"{pregunta}\" → {llamada.Tool}");

        return Task.FromResult(llamada);
    }
    #endregion

    #region Reglas
    /// <summary>"Recomiéndame uno al azar para 3 personas" → juego_aleatorio</summary>
    private LlamadaTool? ReglaJuegoAleatorio(string texto)
    {
        bool pideAzar = texto.Contains("azar") || texto.Contains("aleatori") ||
                        texto.Contains("sorprendeme") || texto.Contains("recomiendame uno");
        if (!pideAzar)
            return null;

        Match jugadores = NumeroJugadores.Match(texto);
        if (!jugadores.Success)
            return null;

        LlamadaTool llamada = new LlamadaTool { Tool = "juego_aleatorio" };
        llamada.Argumentos["jugadores"] = int.Parse(jugadores.Groups[1].Value);
        return llamada;
    }

    /// <summary>"Juegos entre 20 y 50 dólares" → juegos_por_precio</summary>
    private LlamadaTool? ReglaPrecio(string texto)
    {
        bool hablaDePrecio = texto.Contains("precio") || texto.Contains("dolar") || texto.Contains("usd") ||
                              texto.Contains("USD") || texto.Contains("$") || 
                              texto.Contains("cuest");   // cuesta, cuestan, cuesten
        if (!hablaDePrecio)
            return null;

        Match precios = EntreDosPrecios.Match(texto);
        if (!precios.Success)
            return null;

        LlamadaTool llamada = new LlamadaTool { Tool = "juegos_por_precio" };
        llamada.Argumentos["precioMinimo"] = LeerDecimal(precios.Groups[1].Value);
        llamada.Argumentos["precioMaximo"] = LeerDecimal(precios.Groups[2].Value);
        return llamada;
    }

    /// <summary>"Juegos fáciles para niños de 8 años" → juegos_por_edad_y_dificultad</summary>
    private LlamadaTool? ReglaEdadYDificultad(string texto)
    {
        Match edad = Edad.Match(texto);
        Match dificultad = Dificultad.Match(texto);

        if (!edad.Success || !dificultad.Success)
            return null;

        string nivel = dificultad.Groups[1].Value;
        if (nivel == "medio")
            nivel = "media";

        LlamadaTool llamada = new LlamadaTool { Tool = "juegos_por_edad_y_dificultad" };
        llamada.Argumentos["edad"] = int.Parse(edad.Groups[1].Value);
        llamada.Argumentos["dificultad"] = nivel;
        return llamada;
    }

    /// <summary>
    /// "Máximo 4 jugadores y 60 minutos" → juegos_por_jugadores_y_duracion
    /// Solo si se dice "máximo" (o "como mucho", "hasta"...). "De 4 jugadores" o "exactamente 4 jugadores"
    /// no encajan aquí: pasan al LLM, que usará juegos_para_jugadores_y_duracion.
    /// </summary>
    private LlamadaTool? ReglaJugadoresYDuracion(string texto)
    {
        Match jugadores = JugadoresMaximo.Match(texto);
        if (!jugadores.Success)
            return null;

        // El número está en el grupo 1 ("maximo 4 jugadores") o en el 2 ("4 jugadores como maximo")
        string numero = jugadores.Groups[1].Success ? jugadores.Groups[1].Value : jugadores.Groups[2].Value;

        // La duración puede venir en minutos o en horas
        int minutos;
        Match enMinutos = NumeroMinutos.Match(texto);
        Match enHoras = NumeroHoras.Match(texto);

        if (enMinutos.Success)
            minutos = int.Parse(enMinutos.Groups[1].Value);
        else if (enHoras.Success)
            minutos = int.Parse(enHoras.Groups[1].Value) * 60;
        else
            return null;

        LlamadaTool llamada = new LlamadaTool { Tool = "juegos_por_jugadores_y_duracion" };
        llamada.Argumentos["jugadoresMaximo"] = int.Parse(numero);
        llamada.Argumentos["minutosMaximo"] = minutos;
        return llamada;
    }

    /// <summary>"¿Cuántos juegos hay?" → contar_juegos</summary>
    private LlamadaTool? ReglaContarJuegos(string texto)
    {
        if (texto.Contains("cuantos juegos"))
            return new LlamadaTool { Tool = "contar_juegos" };

        return null;
    }

    /// <summary>"¿Qué categorías hay?" → listar_categorias</summary>
    private LlamadaTool? ReglaListarCategorias(string texto)
    {
        if (texto.Contains("categoria"))
            return new LlamadaTool { Tool = "listar_categorias" };

        return null;
    }

    /// <summary>"Los mejores juegos", "top juegos", "ranking" → listar_juegos</summary>
    private LlamadaTool? ReglaListarJuegos(string texto)
    {
        if (texto.Contains("mejores juegos") || texto.Contains("top") || texto.Contains("ranking"))
            return new LlamadaTool { Tool = "listar_juegos" };

        return null;
    }
    #endregion

    #region Utilidades
    /// <summary>
    /// Dado un texto, lo normaliza para que sea más fácil de analizar.
    /// </summary>
    private static string Normalizar(string texto)
    {
        string separado = texto.ToLowerInvariant().Normalize(NormalizationForm.FormD);

        StringBuilder sinTildes = new StringBuilder();
        foreach (char letra in separado)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(letra) != UnicodeCategory.NonSpacingMark)
                sinTildes.Append(letra);
        }

        return sinTildes.ToString().Normalize(NormalizationForm.FormC);
    }

    /// <summary>"19,99" o "19.99" → 19.99 (acepta coma o punto decimal).</summary>
    private static decimal LeerDecimal(string numero)
    {
        return decimal.Parse(numero.Replace(',', '.'), CultureInfo.InvariantCulture);
    }
    #endregion
}
