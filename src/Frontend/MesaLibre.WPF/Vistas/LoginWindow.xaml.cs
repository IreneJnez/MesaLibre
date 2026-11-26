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
    public LoginWindow(string urlApi)
    {
        InitializeComponent();
        tbUrl.Text = urlApi;
    }

    /// <summary>Cliente ya autenticado (con el token) si el login fue bien.</summary>
    public ApiCliente? Api { get; private set; }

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
            btnEntrar.IsEnabled = true;
            Cursor = null;
        }
    }

    private void MostrarError(string mensaje)
    {
        tbError.Text = mensaje;
        tbError.Visibility = Visibility.Visible;
    }
}
