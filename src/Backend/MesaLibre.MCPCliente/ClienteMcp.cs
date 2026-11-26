// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

using System.Text;
using System.Text.Json;
using MesaLibre.Domain.Logging;
using MesaLibre.MCPCliente.Configuracion;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

namespace MesaLibre.MCPCliente;

/// <summary>
/// Cliente MCP de MesaLibre: se conecta a MesaLibre.MCPServer por HTTP (Streamable HTTP).
/// </summary>
public class ClienteMcp : IAsyncDisposable
{
    private readonly McpOpciones _opciones;
    private readonly HttpClient _http;
    private McpClient? _cliente;
    private readonly SemaphoreSlim _bloqueo = new SemaphoreSlim(1, 1);

    public ClienteMcp(McpOpciones opciones)
    {
        _opciones = opciones;
        _http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
    }

    #region Tools
    /// <summary>Pregunta al servidor qué tools ofrece (nombre, descripción y parámetros).</summary>
    public async Task<IList<McpClientTool>> ListarToolsAsync()
    {
        McpClient cliente = await ObtenerClienteAsync();

        try
        {
            IList<McpClientTool> Tools = await cliente.ListToolsAsync();
            Logger.Info($"MCP cliente: el servidor ofrece {Tools.Count} Tools");
            return Tools;
        }
        catch (Exception ex)
        {
            await OlvidarConexionAsync(ex);
            throw;
        }
    }

    /// <summary>
    /// Ejecuta una tool en el servidor y devuelve su respuesta como texto.
    /// Ejemplo: LlamarToolAsync("juego_aleatorio", { ["jugadores"] = 3 })
    /// </summary>
    public async Task<ResultadoTool> LlamarToolAsync(string nombre, Dictionary<string, object?> argumentos)
    {
        McpClient cliente = await ObtenerClienteAsync();
        Logger.Info($"MCP cliente → {nombre} {JsonSerializer.Serialize(argumentos)}");

        CallToolResult resultado;
        try
        {
            resultado = await cliente.CallToolAsync(nombre, argumentos);
        }
        catch (Exception ex)
        {
            await OlvidarConexionAsync(ex);
            throw;
        }

        StringBuilder texto = new StringBuilder();

        foreach (ContentBlock bloque in resultado.Content)
        {
            if (bloque is TextContentBlock bloqueTexto)            
                texto.Append(bloqueTexto.Text);            
        }

        bool esError = resultado.IsError == true;
        if (esError)
            Logger.Aviso($"MCP cliente: {nombre} devolvió error: {texto}");

        return new ResultadoTool
        {
            Tool = nombre,
            IsError = esError,
            Text = texto.ToString()
        };
    }
    #endregion

    #region Conexión
    /// <summary>
    /// Devuelve la conexión con el servidor.
    /// </summary>
    private async Task<McpClient> ObtenerClienteAsync()
    {
        await _bloqueo.WaitAsync();
        try
        {
            if (_cliente != null)
                return _cliente;

            HttpClientTransport transporte = new HttpClientTransport(new HttpClientTransportOptions
            {
                Endpoint = new Uri(_opciones.UrlServidor),
                TransportMode = HttpTransportMode.StreamableHttp
            }, _http);

            try
            {
                // Aquí se hace el "initialize" del protocolo MCP (el saludo cliente-servidor)
                _cliente = await McpClient.CreateAsync(transporte);
            }
            catch (Exception ex)
            {
                Logger.Error($"MCP cliente: no se pudo conectar con {_opciones.UrlServidor}. " +
                             "Comprueba que MesaLibre.MCPServer está en marcha.", ex);
                throw;
            }

            Logger.Info($"MCP cliente conectado a {_opciones.UrlServidor}");
            return _cliente;
        }
        finally
        {
            _bloqueo.Release();
        }
    }

    /// <summary>
    /// Si una llamada falla (por ejemplo, se ha reiniciado el servidor), se descarta la conexión.
    /// Así la siguiente llamada vuelve a conectarse en lugar de seguir usando una rota.
    /// </summary>
    private async Task OlvidarConexionAsync(Exception ex)
    {
        Logger.Error("MCP cliente: falló la comunicación con el servidor", ex);

        await _bloqueo.WaitAsync();
        try
        {
            if (_cliente != null)
            {
                await _cliente.DisposeAsync();
                _cliente = null;
            }
        }
        finally
        {
            _bloqueo.Release();
        }
    }

    /// <summary>Cierra la conexión al terminar la aplicación.</summary>
    public async ValueTask DisposeAsync()
    {
        if (_cliente != null)
            await _cliente.DisposeAsync();

        _http.Dispose();
        _bloqueo.Dispose();
    }

    #endregion
}
