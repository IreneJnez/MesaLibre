// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

namespace MesaLibre.MCPCliente.Enrutadores;

/// <summary>
/// Un enrutador traduce una pregunta en lenguaje natural a una llamada a una tool del servidor MCP.
/// Hay dos: EnrutadorReglas (reglas escritas a mano) y EnrutadorLlm (lo decide el modelo de Groq).
/// </summary>
public interface IEnrutador
{
    Task<LlamadaTool?> EnrutarAsync(string pregunta);
}
