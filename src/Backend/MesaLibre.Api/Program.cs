// ------------------------------------------------------------
// Proyecto: MesaLibre
// Autora: Irene Jiménez Rubio - 2026
// ------------------------------------------------------------

using System.Text.Json.Serialization;
using MesaLibre.Api.Helpers;
using MesaLibre.Api.Middleware;
using MesaLibre.Api.Seguridad;
using MesaLibre.Data.DataSets;
using MesaLibre.Data.Import;
using MesaLibre.Data.Interfaces;
using MesaLibre.Domain.Entidades;
using MesaLibre.Domain.Logging;
using MesaLibre.Domain.Seguridad;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    // Los enums viajan como texto ("Valoracion") en vez de números
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ManejadorErrores>();

builder.Services.AddSingleton<IJuegoRepository, DataSetJuegoRepository>();
builder.Services.AddSingleton<IUsuarioRepository, DataSetUsuarioRepository>();
builder.Services.AddSingleton<CsvJuegoImporter>();

#region JWT
JwtOpciones jwt = builder.Configuration.GetSection(JwtOpciones.Seccion).Get<JwtOpciones>()
    ?? throw new InvalidOperationException("Falta la sección \"Jwt\" en appsettings.json");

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
if (app.Configuration.GetValue<bool>("Importacion:ImportarAlArrancar"))
{
    string rutaCsv = RutaArchivos.Buscar(app.Environment.ContentRootPath, app.Configuration["Importacion:RutaCsv"]!);
    CsvJuegoImporter importador = app.Services.GetRequiredService<CsvJuegoImporter>();
    IJuegoRepository repositorio = app.Services.GetRequiredService<IJuegoRepository>();

    await repositorio.ImportarAsync(importador.Importar(rutaCsv));
}

// Los usuarios están en memoria: se crea el admin en cada arranque
IUsuarioRepository usuarios = app.Services.GetRequiredService<IUsuarioRepository>();
IPasswordHasher<Usuario> hasher = app.Services.GetRequiredService<IPasswordHasher<Usuario>>();

Usuario admin = new()
{
    NombreUsuario = app.Configuration["UsuarioInicial:NombreUsuario"]!,
    Rol = Roles.Admin
};
admin.PasswordHash = hasher.HashPassword(admin, app.Configuration["UsuarioInicial:Contrasena"]!);
await usuarios.CrearAsync(admin);
#endregion

Logger.Info("MesaLibre.Api arrancada");
app.Run();
