// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

namespace MesaLibre.MCPCliente.Configuracion;

/// <summary>
/// Patrón Options: la sección "Mcp" de la configuración se vuelca en esta clase.
/// </summary>
public class McpOpciones
{
    public const string Seccion = "Mcp";
    public string UrlServidor { get; set; } = "http://localhost:5290/mcp";

    /// <summary>Reglas (reglas y, si no encaja ninguna, LLM) o Llm (siempre el modelo).</summary>
    public ModoEnrutador Enrutador { get; set; } = ModoEnrutador.Reglas;

    /// <summary>Datos de Groq para el enrutador LLM (Mcp__Groq__... en el .env).</summary>
    public GroqOpciones Groq { get; set; } = new GroqOpciones();
}
