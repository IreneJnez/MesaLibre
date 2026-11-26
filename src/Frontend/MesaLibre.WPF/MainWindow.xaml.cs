// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

using System.Windows;
using MesaLibre.Cliente.Api;
using MesaLibre.Cliente.Api.Modelos;
using MesaLibre.Domain.Logging;
using System.Windows.Controls;
using System.Windows.Input;
using MesaLibre.WPF.Mdi;
using MesaLibre.WPF.Vistas;

namespace MesaLibre.WPF;

/// <summary>
/// Ventana padre MDI. Todas las pantallas (Master, Detail, Configuración, MCP)
/// se abren como ventanas hijas dentro de AreaMdi.
/// </summary>
public partial class MainWindow : Window
{
    private readonly ApiCliente _api;

    public MainWindow(ApiCliente api)
    {
        InitializeComponent();
        _api = api;

        TokenRespuesta sesion = api.Sesion!;
        TextoUsuario.Text = $"Usuario: {sesion.NombreUsuario} ({sesion.Rol})";
        TextoApi.Text = $"API: {api.UrlBase}";
        Title = $"MesaLibre — {sesion.NombreUsuario}";

        // Importar datos es solo para Admin (la API devuelve 403 al resto)
        MenuConfiguracion.IsEnabled = api.EsAdmin;

        AreaMdi.ActivaCambiada += (_, _) =>
            TextoVentanaActiva.Text = AreaMdi.Activa?.Titulo ?? string.Empty;

        // Atajos de teclado
        Atajo(Key.L, () => AbrirMaster());
        Atajo(Key.N, () => AbrirDetalle(null));
        Atajo(Key.M, () => AbrirUnica(() => new McpView(_api), "Asistente MCP", 600, 450));

        Loaded += (_, _) => AbrirMaster();
        Closing += MainWindow_Closing;
    }

    /// <summary>True si el usuario eligió "Cerrar sesión" (App vuelve a mostrar el login).</summary>
    public bool SesionCerrada { get; private set; }

    #region Abrir ventanas hijas (las vistas también las usan, p. ej. Master → Detail)
    public void AbrirMaster() =>
        AbrirUnica(() => new MasterView(_api), "Juegos", 900, 500);

    /// <summary>id null = nuevo juego; con id = editar ese juego.</summary>
    public void AbrirDetalle(int? id)
    {
        // Si ese juego ya se está editando, traer su ventana al frente
        if (id is not null)
        {
            MdiChild? abierta = AreaMdi.Hijas.FirstOrDefault(h => h.Vista is DetailView d && d.JuegoId == id);
            if (abierta is not null)
            {
                abierta.Restaurar();
                abierta.Activar();
                return;
            }
        }

        DetailView vista = new(_api, id);
        AreaMdi.Abrir(new MdiChild(id is null ? "Nuevo juego" : $"Editar juego #{id}", vista, 640, 680));
    }

    /// <summary>Cerrar la ventana hija que contiene esa vista (p. ej. Detail tras guardar).</summary>
    public void CerrarVentanaDe(UIElement vista) => AreaMdi.VentanaDe(vista)?.Cerrar();

    /// <summary>Avisar al Master de que hay cambios (tras guardar en Detail).</summary>
    public void RefrescarMaster() => AreaMdi.Buscar<MasterView>()?.Refrescar();

    /// <summary>Para pantallas de las que solo tiene sentido una (Master, Configuración, MCP).</summary>
    private void AbrirUnica<T>(Func<T> crear, string titulo, double ancho, double alto) where T : UIElement
    {
        T? existente = AreaMdi.Buscar<T>();
        if (existente is not null)
        {
            MdiChild ventana = AreaMdi.VentanaDe(existente)!;
            ventana.Restaurar();
            ventana.Activar();
            return;
        }
        AreaMdi.Abrir(new MdiChild(titulo, crear(), ancho, alto));
    }
    #endregion

    #region Menú
    private void AbrirMaster_Click(object sender, RoutedEventArgs e) => AbrirMaster();

    private void NuevoJuego_Click(object sender, RoutedEventArgs e) => AbrirDetalle(null);

    private void AbrirConfiguracion_Click(object sender, RoutedEventArgs e) =>
        AbrirUnica(() => new ConfiguracionView(_api), "Configuración", 520, 360);

    private void AbrirMcp_Click(object sender, RoutedEventArgs e) =>
        AbrirUnica(() => new McpView(_api), "Asistente MCP", 600, 450);

    private void MosaicoVertical_Click(object sender, RoutedEventArgs e) => AreaMdi.MosaicoVertical();

    private void CerrarTodas_Click(object sender, RoutedEventArgs e) => AreaMdi.CerrarTodas();

    /// <summary>Lista de ventanas abiertas al final del menú Ventana (la activa marcada).</summary>
    private void MenuVentana_SubmenuOpened(object sender, RoutedEventArgs e)
    {
        int inicio = MenuVentana.Items.IndexOf(SeparadorVentanas) + 1;
        while (MenuVentana.Items.Count > inicio)
            MenuVentana.Items.RemoveAt(inicio);

        SeparadorVentanas.Visibility = AreaMdi.Hijas.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

        int n = 1;
        foreach (MdiChild hija in AreaMdi.Hijas)
        {
            MenuItem item = new()
            {
                Header = $"_{n++} {hija.Titulo}",
                IsCheckable = false,
                IsChecked = hija == AreaMdi.Activa
            };
            item.Click += (_, _) => { hija.Restaurar(); hija.Activar(); };
            MenuVentana.Items.Add(item);
        }
    }

    private void CerrarSesion_Click(object sender, RoutedEventArgs e)
    {
        SesionCerrada = true;
        Close();
        if (IsVisible)
        {
            SesionCerrada = false;   // el cierre se canceló (cambios sin guardar)
            return;
        }

        Logger.Info($"Sesión cerrada: {_api.Sesion?.NombreUsuario}");
        _api.CerrarSesion();
    }

    /// <summary>Al cerrar la ventana principal, cada formulario con cambios pregunta antes.</summary>
    private void MainWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        foreach (MdiChild hija in AreaMdi.Hijas.ToList())
        {
            if (!hija.Cerrar())
            {
                e.Cancel = true;   // el usuario quiere volver a ese formulario
                hija.Restaurar();
                hija.Activar();
                return;
            }
        }
    }

    /// <summary>Cambia el título de la ventana hija de una vista (p. ej. "Editar: Catan").</summary>
    public void TitularVentanaDe(UIElement vista, string titulo)
    {
        MdiChild? ventana = AreaMdi.VentanaDe(vista);
        if (ventana is null) return;
        ventana.Titulo = titulo;
        if (AreaMdi.Activa == ventana) TextoVentanaActiva.Text = titulo;
    }

    private void Salir_Click(object sender, RoutedEventArgs e) => Close();
    #endregion

    private void Atajo(Key tecla, Action accion)
    {
        RoutedCommand comando = new();
        CommandBindings.Add(new CommandBinding(comando, (_, _) => accion()));
        InputBindings.Add(new KeyBinding(comando, tecla, ModifierKeys.Control));
    }
}
