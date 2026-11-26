// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using MesaLibre.Cliente.Api;
using MesaLibre.Cliente.Api.Modelos;
using MesaLibre.Domain.Common;
using MesaLibre.Domain.Entidades;
using MesaLibre.Domain.Filtros;
using MesaLibre.Domain.Logging;

namespace MesaLibre.WPF.Vistas;

/// <summary>
/// Vista Master: muestra el conjunto de juegos y permite eliminarlos.
/// Los juegos se piden a la API página a página (máximo 100 por petición).
/// </summary>
public partial class MasterView : UserControl
{
    private const int TamanoPagina = 50;

    private readonly ApiCliente _api;
    private int _pagina = 1;
    private int _totalPaginas = 1;
    private bool _cargando;
    private bool _recargarAlTerminar;

    public MasterView(ApiCliente api)
    {
        InitializeComponent();
        _api = api;

        // Opciones de orden: texto que se ve → valor del enum que se envía a la API.
        // (El enum no admite espacios ni tildes, y su nombre es el que entiende la API.)
        cbOrden.ItemsSource = new[]
        {
            new { Texto = "Ranking",            Valor = OrdenJuegos.Ranking },
            new { Texto = "Valoración",         Valor = OrdenJuegos.Valoracion },
            new { Texto = "Nombre",             Valor = OrdenJuegos.Nombre },
            new { Texto = "Complejidad",        Valor = OrdenJuegos.Complejidad },
            new { Texto = "Año de publicación", Valor = OrdenJuegos.AnioPublicacion }
        };
        cbOrden.DisplayMemberPath = "Texto";   // lo que se ve   (como DataTextField en ASPX)
        cbOrden.SelectedValuePath = "Valor";   // lo que se usa  (como DataValueField en ASPX)
        cbOrden.SelectedValue = OrdenJuegos.Ranking;   // lanza Orden_SelectionChanged → primera carga

        Loaded += async (_, _) => await CargarAsync();
    }

    private MainWindow Principal => (MainWindow)Window.GetWindow(this);

    private JuegoDto? Seleccionado => Tabla.SelectedItem as JuegoDto;

    /// <summary>Vuelve a pedir los juegos a la API (desde la primera página).</summary>
    public async void Refrescar()
    {
        _pagina = 1;
        await CargarAsync();
    }

    /// <summary>Pide a la API la página actual con la búsqueda y el orden elegidos.</summary>
    private async Task CargarAsync()
    {
        if (!IsLoaded) return;   // aún no se ve: ya cargará en Loaded
        if (_cargando)
        {
            // Ya hay una petición en marcha: se repite al terminar (p. ej. refresco tras importar)
            _recargarAlTerminar = true;
            return;
        }
        _cargando = true;
        tbEstado.Text = "Cargando...";
        Cursor = Cursors.Wait;
        try
        {
            FiltroJuegos filtro = new()
            {
                Texto = string.IsNullOrWhiteSpace(tbBuscar.Text) ? null : tbBuscar.Text.Trim(),
                Orden = cbOrden.SelectedValue is OrdenJuegos orden ? orden : OrdenJuegos.Ranking,
                Pagina = _pagina,
                TamanoPagina = TamanoPagina
            };

            ResultadoPaginado<JuegoDto> resultado = await _api.BuscarAsync(filtro);

            Tabla.ItemsSource = resultado.Elementos;
            _totalPaginas = Math.Max(1, resultado.TotalPaginas);

            tbEstado.Text = resultado.Total == 0 ? "No hay juegos. Impórtalos desde Herramientas → Configuración."
                : resultado.Total == 1 ? "1 juego" : $"{resultado.Total:N0} juegos";
        }
        catch (HttpRequestException ex)
        {
            Tabla.ItemsSource = null;
            _totalPaginas = 1;
            tbEstado.Text = ex.Message;
        }
        finally
        {
            ActualizarPaginacion();
            Cursor = null;
            _cargando = false;
        }

        if (_recargarAlTerminar)
        {
            _recargarAlTerminar = false;
            await CargarAsync();
        }
    }

    private void ActualizarPaginacion()
    {
        tbPagina.Text = $"Página {_pagina} de {_totalPaginas}";
        btnAnterior.IsEnabled = _pagina > 1;
        btnSiguiente.IsEnabled = _pagina < _totalPaginas;
    }

    #region Eventos
    private async void Anterior_Click(object sender, RoutedEventArgs e)
    {
        if (_pagina <= 1) return;
        _pagina--;
        await CargarAsync();
    }

    private async void Siguiente_Click(object sender, RoutedEventArgs e)
    {
        if (_pagina >= _totalPaginas) return;
        _pagina++;
        await CargarAsync();
    }

    private void Buscar_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) Refrescar();
    }

    private void Orden_SelectionChanged(object sender, SelectionChangedEventArgs e) => Refrescar();

    private void Refrescar_Click(object sender, RoutedEventArgs e) => Refrescar();

    private void Nuevo_Click(object sender, RoutedEventArgs e) => Principal.AbrirDetalle(null);

    private void Editar_Click(object sender, RoutedEventArgs e)
    {
        if (Seleccionado is not null)
            Principal.AbrirDetalle(Seleccionado.Id);
    }

    private async void Eliminar_Click(object sender, RoutedEventArgs e)
    {
        // Se guarda en una variable: al recargar la tabla la selección se pierde,
        // y así el catch sigue sabiendo qué juego era.
        JuegoDto? juego = Seleccionado;
        if (juego is null)
        {
            MessageBox.Show("Selecciona primero un juego de la tabla.", "Eliminar juego",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        MessageBoxResult respuesta = MessageBox.Show($"¿Seguro que quieres eliminar \"{juego.Nombre}\"?",
            "Eliminar juego", MessageBoxButton.YesNo, MessageBoxImage.Warning);

        if (respuesta != MessageBoxResult.Yes)
            return;

        try
        {
            await _api.EliminarAsync(juego.Id);
            Logger.Info($"Juego eliminado: {juego.Nombre} (Id {juego.Id})");

            await CargarAsync();   // recarga la página actual: el juego desaparece de la tabla
        }
        catch (HttpRequestException ex)
        {
            // Error esperable (API parada, sesión caducada, juego ya borrado...): se avisa y se sigue
            Logger.Error($"Ha habido un error al eliminar el juego {juego.Nombre}", ex);
            MessageBox.Show(ex.Message, "No se pudo eliminar", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        // Cualquier otro error inesperado lo recoge el manejador global de App.xaml.cs
    }
    #endregion
}
