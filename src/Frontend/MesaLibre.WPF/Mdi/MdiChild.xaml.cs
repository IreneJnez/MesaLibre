// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace MesaLibre.WPF.Mdi;

/// <summary>
/// Ventana hija MDI. WPF no trae MDI de serie, así que cada hija es un control
/// colocado dentro de un Canvas (MdiContainer) que se puede mover, redimensionar,
/// minimizar, maximizar y cerrar sin salir nunca de la ventana principal.
/// </summary>
public partial class MdiChild : UserControl
{
    private Point _inicioArrastre;
    private bool _arrastrando;

    // Posición y tamaño antes de maximizar/minimizar, para poder restaurar
    private Rect _limitesNormales;

    public MdiChild(string titulo, UIElement contenido, double ancho = 600, double alto = 400)
    {
        InitializeComponent();
        MarcarActiva(false);   // colores iniciales; el contenedor la activa al abrirla
        Titulo = titulo;
        Contenido.Content = contenido;
        Width = ancho;
        Height = alto;

        // Al hacer clic en cualquier parte, la ventana pasa al frente
        PreviewMouseLeftButtonDown += (_, _) => Activar();
    }

    public string Titulo
    {
        get => TextoTitulo.Text;
        set => TextoTitulo.Text = value;
    }

    /// <summary>El contenido (la vista Master, Detail...).</summary>
    public UIElement? Vista => Contenido.Content as UIElement;

    public EstadoVentana Estado { get; private set; } = EstadoVentana.Normal;

    /// <summary>Lo rellena el contenedor al añadir la ventana.</summary>
    internal MdiContainer? Contenedor { get; set; }

    /// <summary>Se lanza al cerrar (para que el contenedor la quite y la vista libere recursos).</summary>
    public event EventHandler? Cerrada;

    public void Activar() => Contenedor?.Activar(this);

    /// <summary>Cierra la ventana, salvo que su vista lo impida (IConfirmarCierre).</summary>
    public bool Cerrar()
    {
        if (Vista is IConfirmarCierre vista && !vista.PuedeCerrar())
            return false;

        Cerrada?.Invoke(this, EventArgs.Empty);
        Contenedor?.Quitar(this);
        return true;
    }

    /// <summary>
    /// Activa: barra con el color de acento de Windows. Inactiva: barra discreta.
    /// SetResourceReference = {DynamicResource} desde código: el color se actualiza solo
    /// si cambia el tema (claro/oscuro) o el color de acento de Windows.
    /// </summary>
    internal void MarcarActiva(bool activa)
    {
        // Los colores están en la paleta de App.xaml
        BarraTitulo.SetResourceReference(Border.BackgroundProperty,
            activa ? "BarraTituloActiva" : "BarraTituloInactiva");
        TextoTitulo.SetResourceReference(TextBlock.ForegroundProperty,
            activa ? "TextoTituloActivo" : "TextoTituloInactivo");
        Marco.SetResourceReference(Border.BorderBrushProperty,
            activa ? "BordeVentanaActiva" : "BordeSuave");
    }

    #region Mover
    private void BarraTitulo_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
        {
            Maximizar_Click(sender, e);
            return;
        }
        if (Estado == EstadoVentana.Maximizada) return;

        _arrastrando = true;
        _inicioArrastre = e.GetPosition(this);
        BarraTitulo.CaptureMouse();
    }

    private void BarraTitulo_MouseMove(object sender, MouseEventArgs e)
    {
        if (!_arrastrando || Contenedor is null) return;

        Point p = e.GetPosition(Contenedor);
        // No dejar que la barra de título se salga del área MDI
        double x = Math.Clamp(p.X - _inicioArrastre.X, -ActualWidth + 60, Contenedor.ActualWidth - 60);
        double y = Math.Clamp(p.Y - _inicioArrastre.Y, 0, Math.Max(0, Contenedor.ActualHeight - 28));
        Canvas.SetLeft(this, x);
        Canvas.SetTop(this, y);
    }

    private void BarraTitulo_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        _arrastrando = false;
        BarraTitulo.ReleaseMouseCapture();
    }
    #endregion

    #region Redimensionar
    private void Redimensionar_DragDelta(object sender, DragDeltaEventArgs e)
    {
        if (Estado != EstadoVentana.Normal) return;
        Width = Math.Max(MinWidth, Width + e.HorizontalChange);
        Height = Math.Max(MinHeight, Height + e.VerticalChange);
    }
    #endregion

    #region Minimizar / Maximizar / Cerrar
    private void Minimizar_Click(object sender, RoutedEventArgs e)
    {
        if (Estado == EstadoVentana.Minimizada)
        {
            Restaurar();
            return;
        }
        GuardarLimites();
        Estado = EstadoVentana.Minimizada;
        Contenido.Visibility = Visibility.Collapsed;
        Redimensionar.Visibility = Visibility.Collapsed;
        Width = 220;
        Height = 30;
        Contenedor?.Organizar();
    }

    private void Maximizar_Click(object sender, RoutedEventArgs e)
    {
        if (Estado == EstadoVentana.Maximizada)
            Restaurar();
        else
            Maximizar();
    }

    private void Cerrar_Click(object sender, RoutedEventArgs e) => Cerrar();

    public void Maximizar()
    {
        if (Contenedor is null) return;
        if (Estado == EstadoVentana.Normal) GuardarLimites();

        Estado = EstadoVentana.Maximizada;
        Contenido.Visibility = Visibility.Visible;
        Redimensionar.Visibility = Visibility.Collapsed;
        AjustarAMaximo();
        Activar();
    }

    /// <summary>El contenedor la llama al cambiar de tamaño la ventana principal.</summary>
    internal void AjustarAMaximo()
    {
        if (Contenedor is null || Estado != EstadoVentana.Maximizada) return;
        Canvas.SetLeft(this, 0);
        Canvas.SetTop(this, 0);
        Width = Contenedor.ActualWidth;
        Height = Contenedor.ActualHeight;
    }

    public void Restaurar()
    {
        if (Estado == EstadoVentana.Normal) return;
        Estado = EstadoVentana.Normal;
        Contenido.Visibility = Visibility.Visible;
        Redimensionar.Visibility = Visibility.Visible;
        Canvas.SetLeft(this, _limitesNormales.X);
        Canvas.SetTop(this, _limitesNormales.Y);
        Width = _limitesNormales.Width;
        Height = _limitesNormales.Height;
        Activar();
        Contenedor?.Organizar();
    }

    /// <summary>Usado por Cascada/Mosaico: coloca la ventana en estado normal.</summary>
    internal void Colocar(double x, double y, double ancho, double alto)
    {
        Estado = EstadoVentana.Normal;
        Contenido.Visibility = Visibility.Visible;
        Redimensionar.Visibility = Visibility.Visible;
        Canvas.SetLeft(this, x);
        Canvas.SetTop(this, y);
        Width = Math.Max(MinWidth, ancho);
        Height = Math.Max(MinHeight, alto);
    }

    private void GuardarLimites()
    {
        double x = Canvas.GetLeft(this);
        double y = Canvas.GetTop(this);
        _limitesNormales = new Rect(double.IsNaN(x) ? 0 : x, double.IsNaN(y) ? 0 : y, Width, Height);
    }
    #endregion
}

public enum EstadoVentana
{
    Normal,
    Minimizada,
    Maximizada
}
