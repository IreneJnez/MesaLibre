// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

namespace MesaLibre.MCPCliente.Enrutadores;

/// <summary>
/// Lo que decide un enrutador: qué tool llamar y con qué argumentos.
/// </summary>
public class LlamadaTool
{
    public string Tool { get; set; } = string.Empty;
    public Dictionary<string, object?> Argumentos { get; set; } = new Dictionary<string, object?>();
}
