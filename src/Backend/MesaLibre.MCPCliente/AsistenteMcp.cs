// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

using MesaLibre.Domain.Logging;
using MesaLibre.MCPCliente.Enrutadores;

namespace MesaLibre.MCPCliente;

/// <summary>
/// Une los enrutadores con el cliente MCP: pregunta → enrutador → tool del servidor → respuesta.
/// Recibe los enrutadores en el orden en que se prueban; el primero que devuelve una tool gana.
///   Modo Reglas: [EnrutadorReglas, EnrutadorLlm] → reglas y, si ninguna encaja, el LLM.
///   Modo Llm:    [EnrutadorLlm]                  → siempre el modelo.
/// Qué lista se usa lo decide Program.cs de la API según Mcp__Enrutador.
/// </summary>
public class AsistenteMcp
{
    private readonly ClienteMcp _cliente;
    private readonly IReadOnlyList<IEnrutador> _enrutadores;

    public AsistenteMcp(ClienteMcp cliente, IReadOnlyList<IEnrutador> enrutadores)
    {
        if (enrutadores.Count == 0)
            throw new ArgumentException("El asistente MCP necesita al menos un enrutador", nameof(enrutadores));

        _cliente = cliente;
        _enrutadores = enrutadores;
    }

    /// <summary>Nombres de los enrutadores en orden, por ejemplo "Reglas → Llm".</summary>
    public string Descripcion => string.Join(" → ", _enrutadores.Select(Nombre));

    public async Task<RespuestaAsistente> PreguntarAsync(string pregunta)
    {
        RespuestaAsistente respuesta = new RespuestaAsistente { Pregunta = pregunta };

        // 1. Buscar la tool: cada enrutador por turno hasta que uno la encuentre
        LlamadaTool? llamada = null;
        foreach (IEnrutador enrutador in _enrutadores)
        {
            llamada = await enrutador.EnrutarAsync(pregunta);
            if (llamada != null)
            {
                respuesta.Enrutador = Nombre(enrutador);
                break;
            }
        }

        if (llamada == null)
        {
            Logger.Aviso($"Asistente MCP: ningún enrutador ({Descripcion}) encontró una tool para \"{pregunta}\"");
            respuesta.EsError = true;
            respuesta.Respuesta = "No he entendido la pregunta. Prueba, por ejemplo: " +
                                  "\"juegos para 4 jugadores de menos de 60 minutos\" o \"¿qué categorías hay?\".";
            return respuesta;
        }

        // 2. Ejecutar la tool en el servidor MCP
        respuesta.Tool = llamada.Tool;
        respuesta.Argumentos = llamada.Argumentos;

        ResultadoTool resultado = await _cliente.LlamarToolAsync(llamada.Tool, llamada.Argumentos);
        respuesta.Respuesta = resultado.Text;
        respuesta.EsError = resultado.IsError;

        Logger.Info($"Asistente MCP: \"{pregunta}\" resuelta por {respuesta.Enrutador} con {llamada.Tool}" +
                    (resultado.IsError ? " (la tool devolvió error)" : ""));
        return respuesta;
    }

    /// <summary>EnrutadorReglas → "Reglas", EnrutadorLlm → "Llm".</summary>
    private static string Nombre(IEnrutador enrutador) => enrutador.GetType().Name.Replace("Enrutador", "");
}
