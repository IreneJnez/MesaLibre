// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

using System.Text.Json.Serialization;
using DotNetEnv;
using MesaLibre.Api.Helpers;
using MesaLibre.Api.Middleware;
using MesaLibre.Api.Seguridad;
using MesaLibre.Data.Configuracion;
using MesaLibre.Data.DataSets;
using MesaLibre.Data.EF;
using MesaLibre.Data.Import;
using MesaLibre.Data.Interfaces;
using MesaLibre.Domain.Entidades;
using MesaLibre.Domain.Logging;
using MesaLibre.Domain.Seguridad;
using MesaLibre.MCPCliente;
using MesaLibre.MCPCliente.Configuracion;
using MesaLibre.MCPCliente.Enrutadores;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

// Carga el .env de la raíz de la solución como variables de entorno (sube carpetas hasta encontrarlo).
// Tienen prioridad sobre appsettings.json: ConnectionStrings__MySql, Jwt__Clave, UsuariosIniciales__0__Contrasena...
Env.TraversePath().Load();

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    // Los enums viajan como texto ("Valoracion") en vez de números
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ManejadorErrores>();

builder.Services.AddSingleton<CsvJuegoImporter>();

#region Persistencia
// Patrón Options: "Persistencia" (Persistencia__Modo... en el .env) → PersistenciaOpciones.
// Se lee aquí (Get) para decidir qué registrar, y se publica (Configure) para inyectar IOptions<PersistenciaOpciones>.
IConfigurationSection seccionPersistencia = builder.Configuration.GetSection(PersistenciaOpciones.Seccion);
if (!seccionPersistencia.Exists())
    throw new InvalidOperationException("Falta Persistencia__Modo en el archivo .env (Memoria, MySql o Sqlite)");
PersistenciaOpciones persistencia = seccionPersistencia.Get<PersistenciaOpciones>() ?? new PersistenciaOpciones();
builder.Services.Configure<PersistenciaOpciones>(seccionPersistencia);

// Único sitio de toda la aplicación que sabe qué persistencia hay.
// Controladores, importación y login solo piden IJuegoRepository / IUsuarioRepository (Open/Closed).
switch (persistencia.Modo)
{
    case ModoPersistencia.Memoria:
        builder.Services.AddPersistenciaMemoria();
        break;

    case ModoPersistencia.MySql:
        string cadena = builder.Configuration.GetConnectionString("MySql")
            ?? throw new InvalidOperationException("Falta ConnectionStrings__MySql en el archivo .env");
        builder.Services.AddPersistenciaMySql(cadena);
        break;

    case ModoPersistencia.Sqlite:
        string cadenaSqlite = builder.Configuration.GetConnectionString("Sqlite")
            ?? throw new InvalidOperationException("Falta ConnectionStrings__Sqlite en el archivo .env");
        builder.Services.AddPersistenciaSqlite(cadenaSqlite, builder.Environment.ContentRootPath);
        break;

    default:
        throw new InvalidOperationException($"Modo de persistencia no soportado: {persistencia.Modo}");
}

// Los juegos en memoria están siempre disponibles (para "Importar a memoria" desde el WPF),
// aunque la persistencia de appsettings.json sea MySQL o SQLite.
builder.Services.AddJuegosEnMemoria();

// Cada almacén de juegos está registrado con su clave (Memoria, MySql, Sqlite).
// El IJuegoRepository que reciben los controladores es el del origen activo,
// que cambia al importar en otro destino (ver OrigenJuegos e ImportacionController).
builder.Services.AddSingleton(new OrigenJuegos(persistencia.Modo));
builder.Services.AddScoped<IJuegoRepository>(sp =>
    sp.GetRequiredKeyedService<IJuegoRepository>(sp.GetRequiredService<OrigenJuegos>().Activo));
#endregion

#region JWT
JwtOpciones jwt = builder.Configuration.GetSection(JwtOpciones.Seccion).Get<JwtOpciones>()
    ?? throw new InvalidOperationException("Faltan los valores Jwt__... en el archivo .env");
if (string.IsNullOrWhiteSpace(jwt.Clave))
    throw new InvalidOperationException("Falta Jwt__Clave en el archivo .env");

builder.Services.Configure<JwtOpciones>(builder.Configuration.GetSection(JwtOpciones.Seccion));
builder.Services.AddSingleton<GeneradorTokens>();

// Hash de contraseñas de ASP.NET Core (PBKDF2 con sal aleatoria), sin paquetes extra
builder.Services.AddSingleton<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.MapInboundClaims = false;   // deja los claims como "sub", "name", "role"

        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Emisor,
            ValidateAudience = true,
            ValidAudience = jwt.Audiencia,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = GeneradorTokens.CrearClave(jwt.Clave),
            NameClaimType = JwtRegisteredClaimNames.Name,
            RoleClaimType = GeneradorTokens.RolClaim
        };
    });

// Todo exige token salvo lo marcado con [AllowAnonymous] (login y registro)
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
#endregion

#region MCP
// Patrón Options: "Mcp" (Mcp__Enrutador, Mcp__UrlServidor, Mcp__Groq__... en el .env) → McpOpciones.
IConfigurationSection seccionMcp = builder.Configuration.GetSection(McpOpciones.Seccion);
McpOpciones mcp = seccionMcp.Get<McpOpciones>() ?? new McpOpciones();
builder.Services.Configure<McpOpciones>(seccionMcp);

builder.Services.AddSingleton(new ClienteMcp(mcp));
builder.Services.AddSingleton<EnrutadorReglas>();

// Único sitio que sabe qué enrutador se usa. McpController solo conoce AsistenteMcp.
bool hayApiKeyGroq = !string.IsNullOrWhiteSpace(mcp.Groq.ApiKey);
if (hayApiKeyGroq)
    builder.Services.AddSingleton(sp => new EnrutadorLlm(sp.GetRequiredService<ClienteMcp>(), mcp));

switch (mcp.Enrutador)
{
    case ModoEnrutador.Reglas:
        // Reglas primero; lo que no encaje va al LLM (si hay API key de Groq)
        if (!hayApiKeyGroq)
            Logger.Aviso("Enrutador MCP en modo Reglas sin Mcp__Groq__ApiKey: las preguntas sin regla no pasarán al LLM");

        builder.Services.AddSingleton(sp =>
        {
            List<IEnrutador> enrutadores = new() { sp.GetRequiredService<EnrutadorReglas>() };
            if (hayApiKeyGroq)
                enrutadores.Add(sp.GetRequiredService<EnrutadorLlm>());
            return new AsistenteMcp(sp.GetRequiredService<ClienteMcp>(), enrutadores);
        });
        break;

    case ModoEnrutador.Llm:
        if (!hayApiKeyGroq)
            throw new InvalidOperationException("Mcp__Enrutador=Llm necesita Mcp__Groq__ApiKey en el archivo .env");

        builder.Services.AddSingleton(sp => new AsistenteMcp(sp.GetRequiredService<ClienteMcp>(),
            new List<IEnrutador> { sp.GetRequiredService<EnrutadorLlm>() }));
        break;

    default:
        throw new InvalidOperationException($"Modo de enrutador no soportado: {mcp.Enrutador} (usa Reglas o Llm)");
}
#endregion

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();   // sin token, si no Swagger no carga
    app.UseSwaggerUI(o => o.SwaggerEndpoint("/openapi/v1.json", "MesaLibre API v1"));
}

app.UseHttpsRedirection();
app.UseAuthentication();   // 1º quién eres
app.UseAuthorization();    // 2º qué puedes hacer
app.MapControllers();

#region Datos iniciales
// Con EF los repositorios son Scoped (uno por petición). Fuera de una petición hay que crear un ámbito a mano.
await using (AsyncServiceScope ambito = app.Services.CreateAsyncScope())
{
    IServiceProvider sp = ambito.ServiceProvider;

    // MySQL / SQLite: aplica migraciones pendientes. Memoria: no hace nada.
    if (persistencia.Modo == ModoPersistencia.Memoria || persistencia.AplicarMigracionesAlArrancar)
        await sp.GetRequiredService<IInicializadorPersistencia>().InicializarAsync();

    // Solo si está vacía: en memoria lo está siempre al arrancar; en MySQL/SQLite solo la primera vez
    IJuegoRepository repositorio = sp.GetRequiredService<IJuegoRepository>();
    if (app.Configuration.GetValue<bool>("Importacion:ImportarAlArrancar") && await repositorio.ContarAsync() == 0)
    {
        string rutaRelativa = app.Configuration["Importacion:RutaCsv"]
            ?? throw new InvalidOperationException("Falta Importacion__RutaCsv en el archivo .env");
        string rutaCsv = RutaArchivos.Buscar(app.Environment.ContentRootPath, rutaRelativa);
        CsvJuegoImporter importador = sp.GetRequiredService<CsvJuegoImporter>();

        await repositorio.ImportarAsync(importador.Importar(rutaCsv));
    }

    // Usuarios de "UsuariosIniciales" (appsettings.json), en cada arranque:
    //   - si no existe → se crea;
    //   - si existe pero su contraseña o su rol no coinciden con appsettings.json → se actualizan.
    // Así cambiar una contraseña en appsettings.json funciona también con MySQL/SQLite,
    // donde los usuarios se quedan guardados entre arranques.
    IUsuarioRepository usuarios = sp.GetRequiredService<IUsuarioRepository>();
    IPasswordHasher<Usuario> hasher = sp.GetRequiredService<IPasswordHasher<Usuario>>();

    foreach (IConfigurationSection datos in app.Configuration.GetSection("UsuariosIniciales").GetChildren())
    {
        string nombre = datos["NombreUsuario"]
            ?? throw new InvalidOperationException("Falta NombreUsuario en UsuariosIniciales (appsettings.json)");
        string contrasena = datos["Contrasena"]
            ?? throw new InvalidOperationException($"Falta la contraseña de '{nombre}' en el .env (UsuariosIniciales__N__Contrasena)");
        string rol = datos["Rol"] ?? Roles.Usuario;
        if (rol is not (Roles.Admin or Roles.Usuario))
            throw new InvalidOperationException($"Rol no válido para '{nombre}': {rol} (usa {Roles.Admin} o {Roles.Usuario})");

        Usuario? existente = await usuarios.ObtenerPorNombreAsync(nombre);
        if (existente is null)
        {
            Usuario nuevo = new() { NombreUsuario = nombre, Rol = rol };
            nuevo.PasswordHash = hasher.HashPassword(nuevo, contrasena);
            await usuarios.CrearAsync(nuevo);
            Logger.Info($"Usuario inicial creado: {nombre} ({rol}).");
        }
        else if (existente.Rol != rol ||
                 hasher.VerifyHashedPassword(existente, existente.PasswordHash, contrasena) == PasswordVerificationResult.Failed)
        {
            existente.Rol = rol;
            existente.PasswordHash = hasher.HashPassword(existente, contrasena);
            await usuarios.ActualizarAsync(existente);
            Logger.Info($"Usuario inicial actualizado con los datos de appsettings.json: {nombre} ({rol}).");
        }
    }
}
#endregion

Logger.Info($"MesaLibre.Api arrancada (persistencia: {persistencia.Modo}, " +
            $"enrutador MCP: {app.Services.GetRequiredService<AsistenteMcp>().Descripcion})");
app.Run();
