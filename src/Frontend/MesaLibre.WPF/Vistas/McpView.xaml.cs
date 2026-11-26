// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using MesaLibre.Cliente.Api;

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

    private void Enviar_Click(object sender, RoutedEventArgs e)
    {
        string pregunta = tbPregunta.Text.Trim();
        if (pregunta.Length == 0) return;

        _mensajes.Add($"Tú: {pregunta}");
        tbPregunta.Clear();

        // TODO: enviar la pregunta al servidor MCP / LLM y añadir la respuesta
        _mensajes.Add("Asistente: (pendiente de conectar con el MCP)");
        Conversacion.ScrollIntoView(_mensajes[^1]);
    }
}
