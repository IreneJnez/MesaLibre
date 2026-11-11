// ------------------------------------------------------------
// Proyecto: MesaLibre
// Autora: Irene Jiménez Rubio - 2026
// ------------------------------------------------------------

using System.Text.Json.Serialization;
using MesaLibre.Api.Helpers;
using MesaLibre.Api.Middleware;
using MesaLibre.Data.DataSets;
using MesaLibre.Data.Import;
using MesaLibre.Data.Interfaces;
using MesaLibre.Domain.Logging;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    // Los enums viajan como texto ("Valoracion") en vez de números
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ManejadorErrores>();
builder.Services.AddSingleton<IJuegoRepository, DataSetJuegoRepository>();
builder.Services.AddSingleton<CsvJuegoImporter>();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();   // documento en /openapi/v1.json

    // Página de Swagger en /swagger, leyendo el documento que genera .NET
    app.UseSwaggerUI(o => o.SwaggerEndpoint("/openapi/v1.json", "MesaLibre API v1"));
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

// El DataSet empieza vacío en cada arranque: se carga el CSV si así lo dice la configuración
if (app.Configuration.GetValue<bool>("Importacion:ImportarAlArrancar"))
{
    string rutaCsv = RutaArchivos.Buscar(app.Environment.ContentRootPath, app.Configuration["Importacion:RutaCsv"]!);
    CsvJuegoImporter importador = app.Services.GetRequiredService<CsvJuegoImporter>();
    IJuegoRepository repositorio = app.Services.GetRequiredService<IJuegoRepository>();

    await repositorio.ImportarAsync(importador.Importar(rutaCsv));
}

Logger.Info("MesaLibre.Api arrancada");
app.Run();