// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using MesaLibre.Domain.Logging;
using MesaLibre.MCPCliente.Configuracion;
using ModelContextProtocol.Client;

namespace MesaLibre.MCPCliente.Enrutadores;

/// <summary>
/// Enrutador que deja la decisión al LLM de Groq.
/// Le manda la pregunta junto con las tools que ofrece el servidor MCP y lee el "tool_calls" de la respuesta.
/// Si el modelo no elige ninguna tool devuelve null.
/// </summary>
public class EnrutadorLlm : IEnrutador, IDisposable
{
    private const string InstruccionesSistema =
        "Eres el asistente de MesaLibre, un catálogo de juegos de mesa. " +
        "Tu única tarea es elegir la tool que responde a la pregunta del usuario y rellenar sus argumentos. " +
        "Usa solo las tools disponibles. Si ninguna encaja, no llames a ninguna.";

    private readonly ClienteMcp _clienteMcp;
    private readonly GroqOpciones _groq;
    private readonly HttpClient _http;

    public EnrutadorLlm(ClienteMcp clienteMcp, McpOpciones opciones)
    {
        _clienteMcp = clienteMcp;
        _groq = opciones.Groq;

        if (string.IsNullOrWhiteSpace(_groq.ApiKey))
        {
            Logger.Error("Enrutador LLM: falta la API key de Groq (Mcp__Groq__ApiKey en el .env)");
            throw new InvalidOperationException("Falta la API key de Groq: añade Mcp__Groq__ApiKey al .env");
        }

        _http = new HttpClient
        {
            BaseAddress = new Uri(_groq.UrlBase),
            Timeout = TimeSpan.FromSeconds(30)
        };
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _groq.ApiKey);

        // Nunca se escribe la API key en el log
        Logger.Info($"Enrutador LLM preparado: modelo {_groq.Modelo} en {_groq.UrlBase}");
    }

    #region Punto de entrada
    public async Task<LlamadaTool?> EnrutarAsync(string pregunta)
    {
        // 1. Las tools se piden al servidor en cada pregunta: si se añade una nueva, el LLM la ve sin tocar el cliente
        IList<McpClientTool> tools = await _clienteMcp.ListarToolsAsync();

        // 2. Petición a Groq (sin streaming, para recibir el tool_calls de una vez)
        object peticion = new
        {
            model = _groq.Modelo,
            stream = false,
            temperature = 0,
            tool_choice = "auto",
            messages = new object[]
            {
                new { role = "system", content = InstruccionesSistema },
                new { role = "user", content = pregunta }
            },
            tools = tools.Select(ConvertirTool).ToList()
        };

        Logger.Info($"Enrutador LLM: \"{pregunta}\" enviada a {_groq.Modelo} con {tools.Count} tools");
        RespuestaLlm respuesta = await EnviarAsync(peticion);

        // 3. Leer la primera tool que haya elegido el modelo
        MensajeLlm? mensaje = respuesta.Choices.FirstOrDefault()?.Message;
        if (mensaje == null)
        {
            Logger.Aviso("Enrutador LLM: Groq devolvió una respuesta sin mensaje");
            return null;
        }

        ToolCallLlm? toolCall = mensaje.ToolCalls?.FirstOrDefault();
        if (toolCall?.Function == null)
        {
            Logger.Aviso($"Enrutador LLM: el modelo no eligió ninguna tool para \"{pregunta}\". Respuesta: {mensaje.Content}");
            return null;
        }

        if (mensaje.ToolCalls!.Count > 1)
            Logger.Aviso($"Enrutador LLM: el modelo pidió {mensaje.ToolCalls.Count} tools; solo se usa la primera ({toolCall.Function.Name})");

        Dictionary<string, object?> argumentos;
        try
        {
            argumentos = LeerArgumentos(toolCall.Function.Arguments);
        }
        catch (JsonException ex)
        {
            Logger.Error($"Enrutador LLM: argumentos no válidos para {toolCall.Function.Name}: {toolCall.Function.Arguments}", ex);
            return null;
        }

        LlamadaTool llamada = new LlamadaTool
        {
            Tool = toolCall.Function.Name,
            Argumentos = argumentos
        };

        Logger.Info($"Enrutador LLM: \"{pregunta}\" → {llamada.Tool} {toolCall.Function.Arguments}");
        return llamada;
    }
    #endregion

    #region Groq
    private async Task<RespuestaLlm> EnviarAsync(object peticion)
    {
        HttpResponseMessage http;
        try
        {
            http = await _http.PostAsJsonAsync("chat/completions", peticion);
        }
        catch (Exception ex)
        {
            Logger.Error($"Enrutador LLM: no se pudo conectar con Groq ({_groq.UrlBase})", ex);
            throw;
        }

        using (http)
        {
            if (!http.IsSuccessStatusCode)
            {
                string error = await http.Content.ReadAsStringAsync();
                Logger.Error($"Enrutador LLM: Groq respondió {(int)http.StatusCode}: {error}");
                throw new HttpRequestException($"Groq respondió {(int)http.StatusCode} {http.StatusCode}", null, http.StatusCode);
            }

            RespuestaLlm? respuesta;
            try
            {
                respuesta = await http.Content.ReadFromJsonAsync<RespuestaLlm>();
            }
            catch (JsonException ex)
            {
                Logger.Error("Enrutador LLM: la respuesta de Groq no tiene el formato esperado", ex);
                throw;
            }

            return respuesta ?? new RespuestaLlm();
        }
    }

    /// <summary>
    /// Tool del servidor MCP → formato "function" de OpenAI/Groq.
    /// El inputSchema de MCP ya es un JSON Schema, así que se pasa tal cual como "parameters".
    /// </summary>
    private static object ConvertirTool(McpClientTool tool)
    {
        return new
        {
            type = "function",
            function = new
            {
                name = tool.Name,
                description = tool.Description,
                parameters = tool.ProtocolTool.InputSchema
            }
        };
    }
    #endregion

    #region Utilidades
    /// <summary>
    /// "{\"jugadores\":3,\"dificultad\":\"facil\"}" → { ["jugadores"] = 3, ["dificultad"] = "facil" }
    /// Se pasa a tipos simples para que coincida con lo que genera EnrutadorReglas.
    /// </summary>
    private static Dictionary<string, object?> LeerArgumentos(string json)
    {
        Dictionary<string, object?> argumentos = new Dictionary<string, object?>();
        if (string.IsNullOrWhiteSpace(json))
            return argumentos;

        using JsonDocument documento = JsonDocument.Parse(json);
        if (documento.RootElement.ValueKind != JsonValueKind.Object)
            return argumentos;

        foreach (JsonProperty propiedad in documento.RootElement.EnumerateObject())
        {
            // A veces el modelo manda {"": ""} para tools sin parámetros: se ignora
            if (string.IsNullOrWhiteSpace(propiedad.Name))
                continue;

            argumentos[propiedad.Name] = ConvertirValor(propiedad.Value);
        }

        return argumentos;
    }

    private static object? ConvertirValor(JsonElement valor)
    {
        switch (valor.ValueKind)
        {
            case JsonValueKind.String:
                return valor.GetString();
            case JsonValueKind.Number:
                if (valor.TryGetInt32(out int entero))
                    return entero;
                return valor.GetDecimal();
            case JsonValueKind.True:
                return true;
            case JsonValueKind.False:
                return false;
            case JsonValueKind.Null:
                return null;
            default:
                return valor.Clone();   // arrays u objetos: se mandan como JSON
        }
    }

    public void Dispose()
    {
        _http.Dispose();
    }
    #endregion
}
