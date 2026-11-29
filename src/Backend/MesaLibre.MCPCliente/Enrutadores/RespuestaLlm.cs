// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

using System.Text.Json.Serialization;

namespace MesaLibre.MCPCliente.Enrutadores;

// Clases para leer la respuesta de /chat/completions de Groq (formato OpenAI).
// Solo se declaran los campos que usamos:
// { "choices": [ { "message": { "content": "...", "tool_calls": [ { "function": { "name": "...", "arguments": "{...}" } } ] } } ] }

public class RespuestaLlm
{
    [JsonPropertyName("choices")]
    public List<OpcionLlm> Choices { get; set; } = new List<OpcionLlm>();
}

public class OpcionLlm
{
    [JsonPropertyName("message")]
    public MensajeLlm? Message { get; set; }
}

public class MensajeLlm
{
    [JsonPropertyName("content")]
    public string? Content { get; set; }

    [JsonPropertyName("tool_calls")]
    public List<ToolCallLlm>? ToolCalls { get; set; }
}

public class ToolCallLlm
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("function")]
    public FuncionLlm? Function { get; set; }
}

public class FuncionLlm
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    /// <summary>Los argumentos llegan como un texto JSON, por ejemplo "{\"jugadores\":3}".</summary>
    [JsonPropertyName("arguments")]
    public string Arguments { get; set; } = "{}";
}
