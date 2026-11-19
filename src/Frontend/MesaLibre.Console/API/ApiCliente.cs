//// ------------------------------------------------------------
// Proyecto: MesaLibre
// Autora: Irene Jiménez Rubio - 2026
// ------------------------------------------------------------

using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using MesaLibre.Domain.Common;
using MesaLibre.Domain.Filtros;

namespace MesaLibre.Console.Api;

/// <summary>
/// Todas las llamadas HTTP a la API están aquí, para que el menú no sepa nada de URLs ni JSON.
///
/// Flujo JWT:
///   1. LoginAsync envía usuario y contraseña → la API devuelve el token y su fecha de expiración.
///   2. El token se guarda en memoria (es la "caché" del cliente) y se añade a la cabecera
///      Authorization: Bearer {token} de todas las peticiones siguientes.
///   3. Si caduca, la API responde 401 y hay que volver a iniciar sesión.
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

    public Task ActualizarAsync(int id, JuegoGuardarDto juego) =>
        EnviarAsync(HttpMethod.Put, $"api/juegos/{id}", juego);

    public Task EliminarAsync(int id) =>
        EnviarAsync(HttpMethod.Delete, $"api/juegos/{id}");

    public Task<List<string>> CategoriasAsync() =>
        EnviarAsync<List<string>>(HttpMethod.Get, "api/juegos/categorias");

    public Task<List<string>> MecanicasAsync() =>
        EnviarAsync<List<string>>(HttpMethod.Get, "api/juegos/mecanicas");
    #endregion

    #region Importación
    /// <summary>Solo Admin. Vuelve a cargar el CSV de Kaggle en la persistencia activa de la API.</summary>
    public Task<ResultadoImportacionDto> ImportarAsync() =>
        EnviarAsync<ResultadoImportacionDto>(HttpMethod.Post, "api/importacion");
    #endregion

    #region Ayudantes HTTP
    private async Task<T> EnviarAsync<T>(HttpMethod metodo, string ruta, object? cuerpo = null, bool necesitaToken = true)
    {
        using HttpResponseMessage respuesta = await EnviarCrudoAsync(metodo, ruta, cuerpo, necesitaToken);
        return (await respuesta.Content.ReadFromJsonAsync<T>(Json))
               ?? throw new ApiException("La API devolvió una respuesta vacía.", respuesta.StatusCode);
    }

    private async Task EnviarAsync(HttpMethod metodo, string ruta, object? cuerpo = null)
    {
        using HttpResponseMessage _ = await EnviarCrudoAsync(metodo, ruta, cuerpo, necesitaToken: true);
    }

    private async Task<HttpResponseMessage> EnviarCrudoAsync(HttpMethod metodo, string ruta, object? cuerpo, bool necesitaToken)
    {
        if (necesitaToken && !Autenticado)
        {
            CerrarSesion();
            throw new ApiException("La sesión ha caducado. Vuelve a iniciar sesión.", HttpStatusCode.Unauthorized);
        }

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
            throw new ApiException($"No se puede conectar con la API en {UrlBase}. ¿Está arrancada? ({ex.Message})");
        }
        catch (TaskCanceledException)
        {
            throw new ApiException("La API ha tardado demasiado en responder.");
        }

        if (respuesta.IsSuccessStatusCode)
            return respuesta;

        string mensaje = await LeerErrorAsync(respuesta);
        HttpStatusCode estado = respuesta.StatusCode;
        respuesta.Dispose();

        if (estado == HttpStatusCode.Unauthorized && necesitaToken)
            CerrarSesion();

        throw new ApiException(mensaje, estado);
    }

    /// <summary>
    /// La API devuelve los errores de dos formas: { "mensaje": "..." } (login/registro)
    /// o ProblemDetails { "title", "detail", "errors" } (validación y ManejadorErrores).
    /// </summary>
    private static async Task<string> LeerErrorAsync(HttpResponseMessage respuesta)
    {
        string porDefecto = respuesta.StatusCode switch
        {
            HttpStatusCode.Unauthorized => "No autorizado: inicia sesión de nuevo.",
            HttpStatusCode.Forbidden => "No tienes permiso para esta operación (hace falta rol Admin).",
            HttpStatusCode.NotFound => "No encontrado.",
            _ => $"Error {(int)respuesta.StatusCode} ({respuesta.StatusCode})."
        };

        try
        {
            using JsonDocument doc = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
            JsonElement raiz = doc.RootElement;

            if (raiz.TryGetProperty("mensaje", out JsonElement m))
                return m.GetString() ?? porDefecto;

            // Errores de validación: { "errors": { "Nombre": ["El nombre es obligatorio"] } }
            if (raiz.TryGetProperty("errors", out JsonElement errores) && errores.ValueKind == JsonValueKind.Object)
            {
                IEnumerable<string> lista = errores.EnumerateObject()
                    .SelectMany(e => e.Value.EnumerateArray().Select(v => $"{e.Name}: {v.GetString()}"));
                return "Datos no válidos:\n  " + string.Join("\n  ", lista);
            }

            if (raiz.TryGetProperty("detail", out JsonElement d) && d.GetString() is { Length: > 0 } detalle)
                return detalle;
            // El "title" genérico de ASP.NET ("Not Found", "Unauthorized") viene en inglés: mejor el nuestro
            if (respuesta.StatusCode is not (HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden or HttpStatusCode.NotFound) &&
                raiz.TryGetProperty("title", out JsonElement t) && t.GetString() is { Length: > 0 } titulo)
                return titulo;
        }
        catch (JsonException)
        {
            // Cuerpo vacío o no JSON (p. ej. 401/403/404 sin cuerpo)
        }

        return porDefecto;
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
