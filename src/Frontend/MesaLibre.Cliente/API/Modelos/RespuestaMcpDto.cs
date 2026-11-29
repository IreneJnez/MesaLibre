// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

using System.Globalization;
using System.Text;
using System.Text.Json;

namespace MesaLibre.Cliente.Api.Modelos;

// Copia de RespuestaAsistente de MesaLibre.MCPCliente: los clientes solo hablan con la API por HTTP.

/// <summary>Respuesta de POST api/mcp/preguntar.</summary>
public class RespuestaMcpDto
{
    public string Pregunta { get; set; } = string.Empty;

    /// <summary>"Reglas" o "Llm". Null si ningún enrutador encontró una tool.</summary>
    public string? Enrutador { get; set; }

    public string? Tool { get; set; }

    public Dictionary<string, JsonElement> Argumentos { get; set; } = new();

    /// <summary>Lo que devolvió la tool: normalmente JSON (lista de juegos, de categorías o un número).</summary>
    public string Respuesta { get; set; } = string.Empty;

    public bool EsError { get; set; }

    /// <summary>"Reglas → juegos_por_precio (precioMinimo=20, precioMaximo=50)"</summary>
    public string Origen
    {
        get
        {
            if (Tool is null)
                return "sin tool";

            string argumentos = string.Join(", ", Argumentos.Select(a => $"{a.Key}={a.Value}"));
            return $"{Enrutador} → {Tool}" + (argumentos.Length > 0 ? $" ({argumentos})" : "");
        }
    }

    /// <summary>
    /// Convierte el JSON de la tool en texto legible:
    ///   lista de juegos    → una línea por juego
    ///   lista de textos    → separados por comas
    ///   número / texto     → tal cual
    /// </summary>
    public string RespuestaLegible()
    {
        if (EsError || string.IsNullOrWhiteSpace(Respuesta))
            return Respuesta;

        try
        {
            using JsonDocument documento = JsonDocument.Parse(Respuesta);
            JsonElement raiz = documento.RootElement;

            if (raiz.ValueKind != JsonValueKind.Array)
                return raiz.ValueKind == JsonValueKind.String ? raiz.GetString()! : raiz.ToString();

            if (raiz.GetArrayLength() == 0)
                return "No hay ningún juego que cumpla esas condiciones.";

            // Lista de textos (por ejemplo, categorías)
            if (raiz[0].ValueKind == JsonValueKind.String)
                return string.Join(", ", raiz.EnumerateArray().Select(e => e.GetString()));

            // Lista de juegos (JuegoResumen del servidor MCP)
            StringBuilder texto = new StringBuilder();
            foreach (JsonElement juego in raiz.EnumerateArray())
                texto.AppendLine(LineaJuego(juego));

            return texto.ToString().TrimEnd();
        }
        catch (JsonException)
        {
            return Respuesta;   // no era JSON: se enseña tal cual
        }
    }

    /// <summary>"#12 Catan (1995) · 3-4 jugadores · 60-120 min · 10+ años · 7,1 ★ · 45,00 $"</summary>
    private static string LineaJuego(JsonElement j)
    {
        string Leer(string nombre) =>
            j.TryGetProperty(nombre, out JsonElement valor) && valor.ValueKind != JsonValueKind.Null
                ? valor.ToString() : string.Empty;

        List<string> partes = new();
        string anio = Leer("anio");
        partes.Add($"#{Leer("ranking")} {Leer("nombre")}" + (anio.Length > 0 ? $" ({anio})" : ""));
        partes.Add($"{Leer("jugadores")} jugadores");
        partes.Add(Leer("duracion"));
        partes.Add($"{Leer("edadMinima")}+ años");

        if (j.TryGetProperty("valoracion", out JsonElement valoracion) && valoracion.TryGetDouble(out double nota))
            partes.Add($"{nota.ToString("0.0", CultureInfo.CurrentCulture)} ★");

        if (j.TryGetProperty("precioUsd", out JsonElement precio) && precio.TryGetDecimal(out decimal usd))
            partes.Add($"{usd.ToString("0.00", CultureInfo.CurrentCulture)} $");

        return string.Join(" · ", partes);
    }
}
