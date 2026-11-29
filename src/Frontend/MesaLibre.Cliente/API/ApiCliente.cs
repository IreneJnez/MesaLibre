// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

using MesaLibre.Domain.Common;
using MesaLibre.Domain.Filtros;
using MesaLibre.Cliente.Api.Modelos;
using MesaLibre.Domain.Logging;
using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MesaLibre.Cliente.Api;

/// <summary>
/// Todas las llamadas HTTP a la API están aquí, para que el menú no sepa nada de URLs ni JSON.
///
/// Flujo JWT:
///   1. LoginAsync envía usuario y contraseña → la API devuelve el token y su fecha de expiración.
///   2. El token se guarda en memoria (es la "caché" del cliente) y se añade a la cabecera
///      Authorization: Bearer {token} de todas las peticiones siguientes.
///   3. Si caduca, la API responde 401 y hay que volver a iniciar sesión.
///
/// Errores: cualquier fallo (API parada, tiempo agotado, respuesta 4xx/5xx) se lanza como
/// HttpRequestException con un mensaje en español listo para enseñar, y su StatusCode
/// (401, 404...; null si ni siquiera se pudo conectar). Quien llama solo necesita:
///   catch (HttpRequestException ex) { mostrar ex.Message }
/// </summary>
public class ApiCliente
{
    // Igual que la API: camelCase y enums como texto ("Valoracion")
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly HttpClient _http;

    public ApiCliente(string urlBase)
    {
        _http = new HttpClient
        {
            BaseAddress = new Uri(urlBase.EndsWith('/') ? urlBase : urlBase + "/"),
            Timeout = TimeSpan.FromMinutes(2)   // la importación puede tardar
        };
    }

    public string UrlBase => _http.BaseAddress!.ToString();

    /// <summary>Sesión actual (null si no se ha iniciado).</summary>
    public TokenRespuesta? Sesion { get; private set; }

    /// <summary>Hay token y aún no ha caducado.</summary>
    public bool Autenticado => Sesion is not null && Sesion.Expira > DateTime.UtcNow;

    public bool EsAdmin => Autenticado && Sesion!.Rol == "Admin";

    #region Autenticación
    public Task<TokenRespuesta> LoginAsync(string usuario, string contrasena) =>
        AutenticarAsync("api/auth/login", usuario, contrasena);

    public Task<TokenRespuesta> RegistroAsync(string usuario, string contrasena) =>
        AutenticarAsync("api/auth/registro", usuario, contrasena);

    private async Task<TokenRespuesta> AutenticarAsync(string ruta, string usuario, string contrasena)
    {
        TokenRespuesta token = await EnviarAsync<TokenRespuesta>(HttpMethod.Post, ruta,
            new { NombreUsuario = usuario, Contrasena = contrasena }, necesitaToken: false);

        Sesion = token;
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);
        return token;
    }

    public void CerrarSesion()
    {
        Sesion = null;
        _http.DefaultRequestHeaders.Authorization = null;
    }

    /// <summary>Comprueba que la API responde (sin token). True si está en marcha.</summary>
    public async Task<bool> ApiDisponibleAsync()
    {
        try
        {
            using HttpResponseMessage r = await _http.GetAsync("api/auth/yo");
            return true;   // 401 también vale: significa que la API está viva
        }
        catch (HttpRequestException)
        {
            return false;
        }
        catch (TaskCanceledException)
        {
            return false;
        }
    }
    #endregion

    #region Juegos (CRUD)
    public Task<ResultadoPaginado<JuegoDto>> BuscarAsync(FiltroJuegos filtro) =>
        EnviarAsync<ResultadoPaginado<JuegoDto>>(HttpMethod.Get, "api/juegos" + QueryString(filtro));

    public Task<JuegoDto> ObtenerAsync(int id) =>
        EnviarAsync<JuegoDto>(HttpMethod.Get, $"api/juegos/{id}");

    public Task<JuegoDto> CrearAsync(JuegoGuardarDto juego) =>
        EnviarAsync<JuegoDto>(HttpMethod.Post, "api/juegos", juego);

    // PUT y DELETE no devuelven datos: solo importa que no fallen (el using libera la respuesta)
    public async Task ActualizarAsync(int id, JuegoGuardarDto juego)
    {
        using HttpResponseMessage _ = await EnviarCrudoAsync(HttpMethod.Put, $"api/juegos/{id}", juego);
    }

    public async Task EliminarAsync(int id)
    {
        using HttpResponseMessage _ = await EnviarCrudoAsync(HttpMethod.Delete, $"api/juegos/{id}");
    }

    public Task<List<string>> CategoriasAsync() =>
        EnviarAsync<List<string>>(HttpMethod.Get, "api/juegos/categorias");

    public Task<List<string>> MecanicasAsync() =>
        EnviarAsync<List<string>>(HttpMethod.Get, "api/juegos/mecanicas");
    #endregion

    #region Importación
    /// <summary>Solo Admin. Vuelve a cargar el CSV de Kaggle en la persistencia activa de la API.</summary>
    /// <param name="destino">"Memoria", "MySql" o "Sqlite". Null = el origen activo de la API.
    /// El destino pasa a ser el origen de los juegos (api/juegos).</param>
    public Task<ResultadoImportacionDto> ImportarAsync(string? destino = null) =>
        EnviarAsync<ResultadoImportacionDto>(HttpMethod.Post,
            destino is null ? "api/importacion" : $"api/importacion?destino={Uri.EscapeDataString(destino)}");

    /// <summary>Solo Admin. De dónde salen ahora los juegos y a qué destinos se puede importar.</summary>
    public Task<EstadoImportacionDto> EstadoImportacionAsync() =>
        EnviarAsync<EstadoImportacionDto>(HttpMethod.Get, "api/importacion/estado");
    #endregion

    #region MCP
    /// <summary>Pregunta en lenguaje natural. La API la enruta (reglas / LLM) y llama a la tool del servidor MCP.</summary>
    public Task<RespuestaMcpDto> PreguntarMcpAsync(string pregunta) =>
        EnviarAsync<RespuestaMcpDto>(HttpMethod.Post, "api/mcp/preguntar", new { Pregunta = pregunta });
    #endregion

    #region Ayudantes HTTP
    private async Task<T> EnviarAsync<T>(HttpMethod metodo, string ruta, object? cuerpo = null, bool necesitaToken = true)
    {
        using HttpResponseMessage respuesta = await EnviarCrudoAsync(metodo, ruta, cuerpo, necesitaToken);
        return (await respuesta.Content.ReadFromJsonAsync<T>(Json))
               ?? throw new HttpRequestException("La API devolvió una respuesta vacía.", null, respuesta.StatusCode);
    }

    /// <summary>
    /// Envía la petición y devuelve la respuesta si fue bien (2xx); si no, lanza HttpRequestException.
    /// No se comprueba aquí si el token ha caducado: lo comprueba la API, que responde 401.
    /// </summary>
    private async Task<HttpResponseMessage> EnviarCrudoAsync(HttpMethod metodo, string ruta, object? cuerpo = null, bool necesitaToken = true)
    {
        using HttpRequestMessage peticion = new(metodo, ruta);
        if (cuerpo is not null)
            peticion.Content = JsonContent.Create(cuerpo, options: Json);

        HttpResponseMessage respuesta;
        try
        {
            respuesta = await _http.SendAsync(peticion);
        }
        catch (HttpRequestException ex)
        {
            Logger.Error($"{metodo} {ruta}: no se puede conectar con la API en {UrlBase}", ex);
            // Se cambia el mensaje técnico (en inglés) por uno legible; el original queda como InnerException
            throw new HttpRequestException($"No se puede conectar con la API en {UrlBase}. ¿Está arrancada?", ex);
        }
        catch (TaskCanceledException ex)
        {
            Logger.Error($"{metodo} {ruta}: la API no ha respondido a tiempo ({_http.Timeout.TotalSeconds} s)");
            // También como HttpRequestException, para que quien llama solo tenga que capturar un tipo
            throw new HttpRequestException("La API ha tardado demasiado en responder.", ex);
        }

        if (respuesta.IsSuccessStatusCode)
            return respuesta;

        string mensaje = await LeerErrorAsync(respuesta);
        HttpStatusCode estado = respuesta.StatusCode;
        respuesta.Dispose();

        // 4xx = algo que el usuario puede corregir (aviso); 5xx = fallo de la API (error)
        string linea = $"{metodo} {ruta} → {(int)estado} {estado}: {mensaje}";
        if ((int)estado >= 500) Logger.Error(linea);
        else Logger.Aviso(linea);

        if (estado == HttpStatusCode.Unauthorized && necesitaToken)
            CerrarSesion();

        throw new HttpRequestException(mensaje, null, estado);
    }

    /// <summary>
    /// La API devuelve todos los errores como ProblemDetails:
    ///   { "detail": "Usuario o contraseña incorrectos." }          → mensaje para el usuario
    ///   { "errors": { "Nombre": ["El nombre es obligatorio"] } }   → validación automática de [ApiController]
    /// Si no hay cuerpo (p. ej. un 401 porque el token ha caducado), el mensaje depende del código.
    /// </summary>
    private static async Task<string> LeerErrorAsync(HttpResponseMessage respuesta)
    {
        try
        {
            ProblemaApi? problema = await respuesta.Content.ReadFromJsonAsync<ProblemaApi>(Json);

            // Solo los mensajes: ya dicen de qué campo se trata ("El año debe estar entre 1 y 2100")
            if (problema?.Errors is { Count: > 0 } errores)
                return "Datos no válidos:\n  " + string.Join("\n  ", errores.Values.SelectMany(m => m));

            if (!string.IsNullOrWhiteSpace(problema?.Detail))
                return problema.Detail;
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException)
        {
            // Cuerpo vacío o que no es JSON
        }

        return respuesta.StatusCode switch
        {
            HttpStatusCode.Unauthorized => "La sesión ha caducado o no es válida. Vuelve a iniciar sesión.",
            HttpStatusCode.Forbidden => "No tienes permiso para esta operación (hace falta rol Admin).",
            HttpStatusCode.NotFound => "No encontrado.",
            _ => $"Error {(int)respuesta.StatusCode} ({respuesta.StatusCode})."
        };
    }

    /// <summary>Los dos campos de ProblemDetails que interesan al cliente.</summary>
    private sealed class ProblemaApi
    {
        public string? Detail { get; set; }
        public Dictionary<string, string[]>? Errors { get; set; }
    }

    /// <summary>FiltroJuegos → ?texto=...&amp;jugadores=4&amp;orden=Valoracion... (solo lo que tiene valor).</summary>
    private static string QueryString(FiltroJuegos f)
    {
        List<string> partes = new();

        void Anadir(string nombre, object? valor)
        {
            if (valor is null || valor is string { Length: 0 }) return;
            string texto = Convert.ToString(valor, CultureInfo.InvariantCulture)!;   // 2.5 y no 2,5
            partes.Add($"{nombre}={Uri.EscapeDataString(texto)}");
        }

        Anadir("texto", f.Texto);
        Anadir("jugadores", f.Jugadores);
        Anadir("duracionMaxima", f.DuracionMaxima);
        Anadir("edad", f.Edad);
        Anadir("complejidadMinima", f.ComplejidadMinima);
        Anadir("complejidadMaxima", f.ComplejidadMaxima);
        Anadir("valoracionMinima", f.ValoracionMinima);
        Anadir("categoria", f.Categoria);
        Anadir("mecanica", f.Mecanica);
        Anadir("orden", f.Orden.ToString());
        Anadir("pagina", f.Pagina);
        Anadir("tamanoPagina", f.TamanoPagina);

        return partes.Count == 0 ? string.Empty : "?" + string.Join("&", partes);
    }
    #endregion
}
