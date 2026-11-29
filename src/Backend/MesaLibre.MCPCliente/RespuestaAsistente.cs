// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

namespace MesaLibre.MCPCliente;

/// <summary>
/// Resultado completo de una pregunta: quién la enrutó, qué tool se llamó y qué devolvió.
/// </summary>
public class RespuestaAsistente
{
    public string Pregunta { get; set; } = string.Empty;

    /// <summary>"Reglas" o "Llm". Null si ningún enrutador supo qué tool usar.</summary>
    public string? Enrutador { get; set; }

    /// <summary>Tool llamada. Null si no se llamó a ninguna.</summary>
    public string? Tool { get; set; }

    public Dictionary<string, object?> Argumentos { get; set; } = new Dictionary<string, object?>();

    /// <summary>Texto que devolvió la tool (normalmente JSON) o un mensaje explicando el problema.</summary>
    public string Respuesta { get; set; } = string.Empty;

    public bool EsError { get; set; }
}
