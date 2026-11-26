// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

using DotNetEnv;
using MesaLibre.Data.Configuracion;
using MesaLibre.Data.DataSets;
using MesaLibre.Data.EF;
using MesaLibre.Data.Interfaces;
using MesaLibre.Domain.Logging;

// Servidor MCP por HTTP (Streamable HTTP).
// Es una aplicación web aparte de MesaLibre.Api: expone "herramientas" (tools)
// que un cliente MCP puede descubrir (ListToolsAsync) y ejecutar (CallToolAsync).
// Carga el .env de la raíz de la solución como variables de entorno (sube carpetas hasta encontrarlo).
// Tienen prioridad sobre appsettings.json: ConnectionStrings__MySql, Jwt__Clave, UsuariosIniciales__0__Contrasena...
Env.TraversePath().Load();

var builder = WebApplication.CreateBuilder(args);

#region MCP
builder.Services
    .AddMcpServer()            // 1) Registra los servicios del servidor MCP
    .WithHttpTransport()       // 2) Transporte Streamable HTTP (el cliente se conecta por URL)
    .WithToolsFromAssembly();  // 3) Busca por reflexión las clases [McpServerToolType] de este proyecto
                               //    y registra como tools sus métodos [McpServerTool]
#endregion

#region Persistencia
// Mismo patrón que MesaLibre.Api: "Persistencia" del .env (compartido con la API) decide de dónde salen los juegos.
// Las tools solo piden IJuegoRepository: no saben si detrás hay MySQL, SQLite o memoria.
IConfigurationSection seccionPersistencia = builder.Configuration.GetSection(PersistenciaOpciones.Seccion);
if (!seccionPersistencia.Exists())
    throw new InvalidOperationException("Falta Persistencia__Modo en el archivo .env (Memoria, MySql o Sqlite)");
PersistenciaOpciones persistencia = seccionPersistencia.Get<PersistenciaOpciones>() ?? new PersistenciaOpciones();

switch (persistencia.Modo)
{
    case ModoPersistencia.Memoria:
        builder.Services.AddPersistenciaMemoria();
        break;

    case ModoPersistencia.MySql:
        builder.Services.AddPersistenciaMySql(builder.Configuration.GetConnectionString("MySql")
            ?? throw new InvalidOperationException("Falta ConnectionStrings__MySql en el archivo .env"));
        break;

    case ModoPersistencia.Sqlite:
        builder.Services.AddPersistenciaSqlite(builder.Configuration.GetConnectionString("Sqlite")
            ?? throw new InvalidOperationException("Falta ConnectionStrings__Sqlite en el archivo .env"),
            builder.Environment.ContentRootPath);
        break;

    default:
        throw new InvalidOperationException($"Modo de persistencia no soportado: {persistencia.Modo}");
}

// Los repositorios de juegos se registran con clave (keyed). Aquí elegimos el del modo configurado
// para que las tools puedan pedir un IJuegoRepository "normal".
builder.Services.AddScoped<IJuegoRepository>(sp => sp.GetRequiredKeyedService<IJuegoRepository>(persistencia.Modo));
#endregion

var app = builder.Build();

// El endpoint MCP: el cliente se conectará a http://localhost:5290/mcp
app.MapMcp("/mcp");

Logger.Info($"MesaLibre.MCPServer arrancado (persistencia: {persistencia.Modo})");
app.Run();
