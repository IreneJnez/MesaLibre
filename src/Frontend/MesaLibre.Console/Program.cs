// ------------------------------------------------------------
// Proyecto: MesaLibre
// Autora: Irene Jiménez Rubio - 2026
// ------------------------------------------------------------

using System.Net.Http.Headers;
using System.Net.Http.Json;

// Cambia el puerto por el del perfil https de la API
HttpClient cliente = new HttpClient { BaseAddress = new Uri("https://localhost:7177/") };

while (true)
{
    Console.WriteLine("\n1. Iniciar sesión");
    Console.WriteLine("2. Ver juegos");
    Console.WriteLine("3. ¿Quién soy?");
    Console.WriteLine("0. Salir");
    Console.Write("Opción: ");

    switch (Console.ReadLine())
    {
        case "1": await IniciarSesion(); break;
        case "2": await Mostrar("api/juegos"); break;
        case "3": await Mostrar("api/auth/yo"); break;
        case "0": return;
        default: Console.WriteLine("Opción no válida."); break;
    }
}

async Task IniciarSesion()
{
    Console.Write("Usuario: ");
    string usuario = Console.ReadLine() ?? "";
    Console.Write("Contraseña: ");
    string contrasena = Console.ReadLine() ?? "";

    HttpResponseMessage respuesta = await cliente.PostAsJsonAsync("api/auth/login",new { NombreUsuario = usuario, Contrasena = contrasena });

    if (!respuesta.IsSuccessStatusCode)
    {
        Console.WriteLine(await respuesta.Content.ReadAsStringAsync());
        Console.WriteLine($"Error {(int)respuesta.StatusCode}: usuario o contraseña incorrectos.");
        return;
    }

    TokenRespuesta token = (await respuesta.Content.ReadFromJsonAsync<TokenRespuesta>())!;

    // Desde aquí todas las peticiones llevan "Authorization: Bearer {token}"
    cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);

    Console.WriteLine($"Hola, {token.NombreUsuario} ({token.Rol}). El token caduca a las {token.Expira.ToLocalTime():HH:mm}.");
}

// Hace un GET y enseña el código y el principio de la respuesta
async Task Mostrar(string ruta)
{
    HttpResponseMessage respuesta = await cliente.GetAsync(ruta);
    string cuerpo = await respuesta.Content.ReadAsStringAsync();

    Console.WriteLine($"{(int)respuesta.StatusCode} {respuesta.StatusCode}");
    Console.WriteLine(cuerpo.Length > 500 ? cuerpo[..500] + "..." : cuerpo);
}

record TokenRespuesta(string Token, DateTime Expira, string NombreUsuario, string Rol);