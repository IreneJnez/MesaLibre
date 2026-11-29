// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

namespace MesaLibre.MCPCliente.Configuracion;

/// <summary>
/// Subsección "Mcp:Groq". En el .env: Mcp__Groq__ApiKey, Mcp__Groq__Modelo y Mcp__Groq__UrlBase.
/// </summary>
public class GroqOpciones
{
    /// <summary>API key de Groq (empieza por "gsk_"). Solo en el .env, nunca en appsettings.json.</summary>
    public string ApiKey { get; set; } = string.Empty;

    public string Modelo { get; set; } = "openai/gpt-oss-20b";

    /// <summary>Endpoint compatible con OpenAI. Debe terminar en "/".</summary>
    public string UrlBase { get; set; } = "https://api.groq.com/openai/v1/";
}
