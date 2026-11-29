// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

using System.Net.Http;
using System.Windows;
using MesaLibre.Cliente.Api;
using MesaLibre.Cliente.Api.Modelos;
using MesaLibre.Domain.Logging;

namespace MesaLibre.WPF.Vistas;

/// <summary>
/// Pide usuario y contraseña, llama a POST api/auth/login y guarda el JWT
/// en el ApiCliente (que lo añade como "Authorization: Bearer ..." en cada petición).
/// </summary>
public partial class LoginWindow : Window
{
    /// <summary>Cada cuánto se vuelve a comprobar si la API ya está arrancada.</summary>
    private static readonly TimeSpan IntervaloEspera = TimeSpan.FromSeconds(2);

    // Para dejar de comprobar la API al cerrar la ventana
    private readonly CancellationTokenSource _cancelarEspera = new();
    private bool _apiDisponible;

    public LoginWindow(string urlApi)
    {
        InitializeComponent();
        tbUrl.Text = urlApi;

        Loaded += async (_, _) => await EsperarApiAsync();
        Closed += (_, _) => _cancelarEspera.Cancel();
    }

    /// <summary>Cliente ya autenticado (con el token) si el login fue bien.</summary>
    public ApiCliente? Api { get; private set; }

    /// <summary>
    /// Al arrancar todo a la vez desde Visual Studio, el WPF suele abrirse antes de que la API termine
    /// de arrancar (migraciones, importación del CSV...). Aquí se comprueba cada 2 segundos si la API
    /// responde y no se deja entrar hasta que lo haga. Si se cambia la URL, se usa la nueva.
    /// </summary>
    private async Task EsperarApiAsync()
    {
        CancellationToken cancelar = _cancelarEspera.Token;
        btnEntrar.IsEnabled = false;
        bool avisado = false;
        int intentos = 0;

        while (!cancelar.IsCancellationRequested)
        {
            string url = tbUrl.Text.Trim();
            intentos++;

            if (Uri.TryCreate(url, UriKind.Absolute, out _) && await new ApiCliente(url).ApiDisponibleAsync())
            {
                _apiDisponible = true;
                btnEntrar.IsEnabled = true;
                tbEstadoApi.Text = $"✔ API conectada: {url}";
                tbEstadoApi.Foreground = TryFindResource("SystemFillColorSuccessBrush") as System.Windows.Media.Brush
                                         ?? System.Windows.Media.Brushes.Green;
                Logger.Info($"WPF: API disponible en {url} (intento {intentos})");
                return;
            }

            tbEstadoApi.Text = $"⏳ Esperando a que arranque la API en {url}... (intento {intentos})";
            if (!avisado)
            {
                Logger.Aviso($"WPF: la API no responde todavía en {url}; se espera a que arranque");
                avisado = true;
            }

            try
            {
                await Task.Delay(IntervaloEspera, cancelar);
            }
            catch (TaskCanceledException)
            {
                return;   // se cerró la ventana
            }
        }
    }

    private async void Entrar_Click(object sender, RoutedEventArgs e)
    {
        string usuario = tbUsuario.Text.Trim();
        string contrasena = tbContrasena.Password;

        if (usuario.Length == 0 || contrasena.Length == 0)
        {
            MostrarError("Escribe el usuario y la contraseña.");
            return;
        }
        if (!Uri.TryCreate(tbUrl.Text.Trim(), UriKind.Absolute, out _))
        {
            MostrarError("La URL de la API no es válida.");
            return;
        }

        btnEntrar.IsEnabled = false;
        Cursor = System.Windows.Input.Cursors.Wait;
        tbError.Visibility = Visibility.Collapsed;
        try
        {
            ApiCliente api = new(tbUrl.Text.Trim());
            TokenRespuesta sesion = await api.LoginAsync(usuario, contrasena);
            // Nunca se apunta la contraseña ni el token en el log
            Logger.Info($"Sesión iniciada: {sesion.NombreUsuario} ({sesion.Rol}) en {api.UrlBase}");
            Api = api;
            DialogResult = true;   // cierra la ventana
        }
        catch (HttpRequestException ex)
        {
            MostrarError(ex.Message);
            tbContrasena.Clear();
            tbContrasena.Focus();
        }
        finally
        {
            btnEntrar.IsEnabled = _apiDisponible;
            Cursor = null;
        }
    }

    private void MostrarError(string mensaje)
    {
        tbError.Text = mensaje;
        tbError.Visibility = Visibility.Visible;
    }
}
