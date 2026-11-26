// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

using MesaLibre.Cliente.Api;
using MesaLibre.Console.menu;

// Dirección de la API, por orden de preferencia:
//   1. Primer argumento:      dotnet run -- https://localhost:7177
//   2. Variable de entorno:   MESALIBRE_API=https://localhost:7177
//   3. Por defecto:           el perfil https de MesaLibre.Api (launchSettings.json)
string urlApi = args.FirstOrDefault()
    ?? Environment.GetEnvironmentVariable("MESALIBRE_API")
    ?? "https://localhost:7177/";

Pantalla.Iniciar();
await new MenuPrincipal(new ApiCliente(urlApi)).EjecutarAsync();
