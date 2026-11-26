// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

using System.Globalization;
using System.Net.Http;
using System.Windows;
using System.Windows.Markup;
using MesaLibre.Cliente.Api;
using MesaLibre.Domain.Logging;
using MesaLibre.WPF.Vistas;

namespace MesaLibre.WPF;

/// <summary>
/// Arranque: login (obtiene el JWT) → ventana MDI. Si se cierra sesión, vuelve al login.
/// </summary>
public partial class App : Application
{
    /// <summary>URL por defecto de la API (perfil "http" de launchSettings.json).</summary>
    public const string UrlApiPorDefecto = "https://localhost:7177";

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // WPF formatea los Binding (StringFormat=N2, fechas...) en inglés por defecto, aunque Windows
        // esté en español. Así usa el idioma del sistema: 3,87 en vez de 3.87.
        FrameworkElement.LanguageProperty.OverrideMetadata(typeof(FrameworkElement),
            new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(CultureInfo.CurrentCulture.IetfLanguageTag)));

        RegistrarErroresNoControlados();
        Logger.Info("MesaLibre.WPF arrancada.");

        string url = UrlApiPorDefecto;
        while (true)
        {
            LoginWindow login = new(url);
            if (login.ShowDialog() != true || login.Api is null)
                break;   // canceló el login → salir

            url = login.Api.UrlBase;
            MainWindow principal = new(login.Api);
            MainWindow = principal;
            principal.ShowDialog();   // hasta que se cierre la ventana MDI

            if (!principal.SesionCerrada)
                break;   // cerró la aplicación (no "Cerrar sesión")
        }

        Logger.Info("MesaLibre.WPF cerrada.");
        Shutdown();
    }

    /// <summary>
    /// Cualquier excepción que no se capture en las vistas acaba aquí: se apunta en el log
    /// y se avisa al usuario en vez de que la aplicación se cierre de golpe.
    /// </summary>
    private void RegistrarErroresNoControlados()
    {
        // Excepciones en el hilo de la interfaz (eventos Click, Loaded...)
        DispatcherUnhandledException += (_, e) =>
        {
            Logger.Error("Error no controlado en la interfaz", e.Exception);
            string mensaje = e.Exception is HttpRequestException
                ? e.Exception.Message
                : $"Se ha producido un error inesperado:\n{e.Exception.Message}\n\nEl detalle está en el log.";
            MessageBox.Show(mensaje, "MesaLibre", MessageBoxButton.OK, MessageBoxImage.Error);
            e.Handled = true;   // la aplicación sigue funcionando
        };

        // Tareas async que fallan sin que nadie haga await de ellas
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            Logger.Error("Error no controlado en una tarea en segundo plano", e.Exception);
            e.SetObserved();
        };

        // Último recurso (otros hilos): aquí ya no se puede evitar el cierre, pero queda en el log
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            Logger.Error("Error fatal, la aplicación se cierra", e.ExceptionObject as Exception);
    }
}
