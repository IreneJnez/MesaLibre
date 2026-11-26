// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

using MesaLibre.Data.Configuracion;
using MesaLibre.Data.DataSets;
using MesaLibre.Data.EF;
using MesaLibre.Data.Interfaces;
using MesaLibre.Domain.Logging;

// Servidor MCP por HTTP (Streamable HTTP).
// Es una aplicación web aparte de MesaLibre.Api: expone "herramientas" (tools)
// que un cliente MCP puede descubrir (ListToolsAsync) y ejecutar (CallToolAsync).
var builder = WebApplication.CreateBuilder(args);

#region MCP
builder.Services
    .AddMcpServer()            // 1) Registra los servicios del servidor MCP
    .WithHttpTransport()       // 2) Transporte Streamable HTTP (el cliente se conecta por URL)
    .WithToolsFromAssembly();  // 3) Busca por reflexión las clases [McpServerToolType] de este proyecto
                               //    y registra como tools sus métodos [McpServerTool]
#endregion

#region Persistencia
// Mismo patrón que MesaLibre.Api: "Persistencia" de appsettings.json decide de dónde salen los juegos.
// Las tools solo piden IJuegoRepository: no saben si detrás hay MySQL, SQLite o memoria.
PersistenciaOpciones persistencia = builder.Configuration.GetSection(PersistenciaOpciones.Seccion)
    .Get<PersistenciaOpciones>() ?? new PersistenciaOpciones();

switch (persistencia.Modo)
{
    case ModoPersistencia.Memoria:
        builder.Services.AddPersistenciaMemoria();
        break;

    case ModoPersistencia.MySql:
        builder.Services.AddPersistenciaMySql(builder.Configuration.GetConnectionString("MySql")
            ?? throw new InvalidOperationException("Falta ConnectionStrings:MySql en appsettings.json"));
        break;

    case ModoPersistencia.Sqlite:
        builder.Services.AddPersistenciaSqlite(builder.Configuration.GetConnectionString("Sqlite")
            ?? throw new InvalidOperationException("Falta ConnectionStrings:Sqlite en appsettings.json"),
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
