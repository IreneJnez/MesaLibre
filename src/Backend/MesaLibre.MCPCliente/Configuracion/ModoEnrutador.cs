// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

namespace MesaLibre.MCPCliente.Configuracion;

/// <summary>
/// Qué enrutador se usa (Mcp__Enrutador en el .env).
/// </summary>
public enum ModoEnrutador
{
    /// <summary>Primero las reglas; si ninguna encaja, la pregunta pasa al LLM.</summary>
    Reglas,

    /// <summary>Todas las preguntas van directamente al LLM.</summary>
    Llm
}
