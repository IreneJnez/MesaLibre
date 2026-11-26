// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

using Microsoft.Extensions.Configuration;

namespace MesaLibre.Data.EF;

/// <summary>
/// Solo para las herramientas de "dotnet ef" (migrations add, database update...).
/// Lee las cadenas de conexión del appsettings.json de MesaLibre.Api, para usar la misma base de datos que la API.
/// </summary>
internal static class ConfiguracionDiseno
{
    public static string CarpetaApi { get; } = BuscarCarpetaApi();

    public static string CadenaConexion(string nombre)
    {
        // El .env de la raíz de la solución (ConnectionStrings__MySql=...) como variables de entorno
        DotNetEnv.Env.TraversePath().Load();

        IConfiguration config = new ConfigurationBuilder()
            .SetBasePath(CarpetaApi)
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .AddEnvironmentVariables()   // p. ej. ConnectionStrings__MySql=...
            .Build();

        return config.GetConnectionString(nombre)
            ?? throw new InvalidOperationException($"Falta ConnectionStrings:{nombre} en {CarpetaApi}");
    }

    /// <summary>dotnet ef se ejecuta desde la carpeta del proyecto; se sube hasta encontrar la API.</summary>
    private static string BuscarCarpetaApi()
    {
        DirectoryInfo? carpeta = new(Directory.GetCurrentDirectory());

        while (carpeta is not null)
        {
            foreach (string candidata in new[] { carpeta.FullName,
                                                Path.Combine(carpeta.FullName, "MesaLibre.Api"),
                                                Path.Combine(carpeta.FullName, "src", "Backend", "MesaLibre.Api") })
            {
                if (File.Exists(Path.Combine(candidata, "MesaLibre.Api.csproj")))
                    return candidata;
            }
            carpeta = carpeta.Parent;
        }

        return Directory.GetCurrentDirectory();
    }
}
