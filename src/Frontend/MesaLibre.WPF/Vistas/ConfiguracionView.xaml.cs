// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using MesaLibre.Cliente.Api;
using MesaLibre.Cliente.Api.Modelos;

namespace MesaLibre.WPF.Vistas;

/// <summary>
/// Pantalla de configuración: importa los datos de Kaggle a memoria o a MySQL (solo Admin).
/// La importación la hace la API: aquí solo se elige el destino y se muestra el resultado.
/// </summary>
public partial class ConfiguracionView : UserControl
{
    // Nombres que entiende la API (ModoPersistencia)
    private const string Memoria = "Memoria";
    private const string MySql = "MySql";

    private readonly ApiCliente _api;

    public ConfiguracionView(ApiCliente api)
    {
        InitializeComponent();
        _api = api;
        Loaded += async (_, _) => await CargarEstadoAsync();
    }

    private MainWindow Principal => (MainWindow)Window.GetWindow(this);

    /// <summary>Pregunta a la API de dónde salen los juegos y qué destinos admite.</summary>
    private async Task CargarEstadoAsync()
    {
        try
        {
            EstadoImportacionDto estado = await _api.EstadoImportacionAsync();
            tbEstado.Text = $"Origen actual de los juegos: {estado.Activo} ({estado.Juegos:N0} juegos).";

            // MySQL solo si la API está configurada con MySQL (se activará en el siguiente paso)
            bool hayMySql = estado.Disponibles.Contains(MySql);
            rbMySql.IsEnabled = hayMySql;
            rbMySql.ToolTip = hayMySql ? null : $"La API está configurada con {estado.BaseDatos}, no con MySQL.";
        }
        catch (HttpRequestException ex)
        {
            tbEstado.Text = $"No se pudo consultar el estado: {ex.Message}";
        }
    }

    private async void Importar_Click(object sender, RoutedEventArgs e)
    {
        string destino = rbMySql.IsChecked == true ? MySql : Memoria;

        MessageBoxResult respuesta = MessageBox.Show( $"Se van a sustituir todos los juegos de {destino} por los del CSV de Kaggle.\n¿Continuar?",
            "Importar datos", MessageBoxButton.YesNo, MessageBoxImage.Question);

        if (respuesta != MessageBoxResult.Yes) return;

        btnImportar.IsEnabled = false;
        pbProgreso.Visibility = Visibility.Visible;
        tbResultado.SetResourceReference(TextBlock.ForegroundProperty, "TextFillColorPrimaryBrush");
        tbResultado.Text = $"Importando en {destino}...";
        try
        {
            ResultadoImportacionDto r = await _api.ImportarAsync(destino);

            tbResultado.Text =
                $"Importación completada en {r.Persistencia} ({r.TiempoMs:N0} ms):\n" +
                $"  • {r.Juegos:N0} juegos\n" +
                $"  • {r.Categorias:N0} categorías, {r.Mecanicas:N0} mecánicas, {r.Disenadores:N0} diseñadores\n" +
                $"  • {r.FilasSaltadas:N0} filas saltadas (formato no válido)";

            await CargarEstadoAsync();
            Principal.RefrescarMaster();   // el listado ya lee del nuevo origen
        }
        catch (HttpRequestException ex)
        {
            // El detalle ya queda en el log (ApiCliente)
            tbResultado.SetResourceReference(TextBlock.ForegroundProperty, "SystemFillColorCriticalBrush");
            tbResultado.Text = ex.Message;
        }
        finally
        {
            btnImportar.IsEnabled = true;
            pbProgreso.Visibility = Visibility.Collapsed;
        }
    }
}
