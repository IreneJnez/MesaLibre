// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

using System.Collections.ObjectModel;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using MesaLibre.Cliente.Api;
using MesaLibre.Cliente.Api.Modelos;
using MesaLibre.Domain.Logging;

namespace MesaLibre.WPF.Vistas;

/// <summary>
/// Pantalla MCP: el usuario escribe consultas en lenguaje natural sobre los juegos.
/// </summary>
public partial class McpView : UserControl
{
    private readonly ApiCliente _api;
    private readonly ObservableCollection<string> _mensajes = new();

    public McpView(ApiCliente api)
    {
        InitializeComponent();
        _api = api;
        Conversacion.ItemsSource = _mensajes;
        Loaded += (_, _) => tbPregunta.Focus();
    }

    private async void Enviar_Click(object sender, RoutedEventArgs e)
    {
        string pregunta = tbPregunta.Text.Trim();
        if (pregunta.Length == 0) return;

        Anadir($"Tú: {pregunta}");
        tbPregunta.Clear();

        // Mientras se espera (el LLM puede tardar unos segundos) no se puede enviar otra pregunta
        btnEnviar.IsEnabled = false;
        tbPregunta.IsEnabled = false;
        Anadir("Asistente: pensando...");

        try
        {
            RespuestaMcpDto respuesta = await _api.PreguntarMcpAsync(pregunta);
            _mensajes.RemoveAt(_mensajes.Count - 1);   // quita el "pensando..."

            Anadir($"Asistente [{respuesta.Origen}]:{Environment.NewLine}{respuesta.RespuestaLegible()}");

            if (respuesta.EsError)
                Logger.Aviso($"Pregunta MCP sin respuesta válida: \"{pregunta}\" → {respuesta.Respuesta}");
            else
                Logger.Info($"Pregunta MCP: \"{pregunta}\" → {respuesta.Origen}");
        }
        catch (HttpRequestException ex)
        {
            _mensajes.RemoveAt(_mensajes.Count - 1);
            Logger.Error($"Ha habido un error con la pregunta MCP \"{pregunta}\"", ex);
            Anadir($"Asistente (error): {ex.Message}");
        }
        finally
        {
            btnEnviar.IsEnabled = true;
            tbPregunta.IsEnabled = true;
            tbPregunta.Focus();
        }
    }

    private void Anadir(string mensaje)
    {
        _mensajes.Add(mensaje);
        Conversacion.ScrollIntoView(mensaje);
    }
}
