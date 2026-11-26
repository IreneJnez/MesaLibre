// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;

namespace MesaLibre.WPF.Mdi;

/// <summary>
/// Área MDI de la ventana principal: un Canvas que contiene las ventanas hijas.
/// Se encarga de la ventana activa (la que está al frente) y de colocarlas:
/// siempre en mosaico vertical (una columna por ventana), automáticamente
/// al abrir, cerrar, minimizar o restaurar una ventana y al cambiar de tamaño.
/// </summary>
public class MdiContainer : Canvas
{
    private int _siguienteZ = 1;

    public MdiContainer()
    {
        // Fondo del área MDI (paleta de App.xaml): azul grisáceo claro, para que las ventanas blancas destaquen
        SetResourceReference(BackgroundProperty, "FondoAreaMdi");
        ClipToBounds = true;
        SizeChanged += (_, _) => Organizar();
    }

    /// <summary>Ventanas abiertas (el menú "Ventana" se enlaza a esta lista).</summary>
    public ObservableCollection<MdiChild> Hijas { get; } = new();

    public MdiChild? Activa { get; private set; }

    public event EventHandler? ActivaCambiada;

    /// <summary>Añade una ventana hija y recoloca todas en mosaico vertical.</summary>
    public MdiChild Abrir(MdiChild hija)
    {
        hija.Contenedor = this;
        Children.Add(hija);
        Hijas.Add(hija);
        Organizar(respetarMaximizada: false);   // si había una maximizada, se vuelve al mosaico
        Activar(hija);
        return hija;
    }

    /// <summary>Si ya hay una ventana con esa vista (p. ej. Configuración), la trae al frente.</summary>
    public T? Buscar<T>() where T : UIElement => Hijas.Select(h => h.Vista).OfType<T>().FirstOrDefault();

    public MdiChild? VentanaDe(UIElement vista) => Hijas.FirstOrDefault(h => h.Vista == vista);

    public void Activar(MdiChild hija)
    {
        SetZIndex(hija, _siguienteZ++);

        if (Activa == hija) return;
        Activa?.MarcarActiva(false);
        Activa = hija;
        Activa.MarcarActiva(true);
        ActivaCambiada?.Invoke(this, EventArgs.Empty);
    }

    internal void Quitar(MdiChild hija)
    {
        Children.Remove(hija);
        Hijas.Remove(hija);

        if (Activa == hija)
        {
            Activa = null;
            // Activar la que estaba justo debajo
            MdiChild? siguiente = Hijas.OrderByDescending(GetZIndex).FirstOrDefault();
            if (siguiente is not null) Activar(siguiente);
            else ActivaCambiada?.Invoke(this, EventArgs.Empty);
        }
        Organizar(respetarMaximizada: false);   // las que quedan ocupan el hueco
    }

    #region Organizar
    /// <summary>
    /// Coloca las ventanas: si hay una maximizada (y se respeta), ocupa todo;
    /// si no, mosaico vertical. Las minimizadas, en fila abajo.
    /// </summary>
    internal void Organizar(bool respetarMaximizada = true)
    {
        MdiChild? maximizada = Hijas.FirstOrDefault(h => h.Estado == EstadoVentana.Maximizada);
        if (respetarMaximizada && maximizada is not null)
            maximizada.AjustarAMaximo();
        else
            MosaicoVertical();

        ColocarMinimizadas();
    }

    /// <summary>Una columna por ventana (sin contar las minimizadas), todas del mismo ancho.</summary>
    public void MosaicoVertical()
    {
        List<MdiChild> normales = Hijas.Where(h => h.Estado != EstadoVentana.Minimizada).ToList();
        if (normales.Count == 0) return;

        double ancho = ActualWidth / normales.Count;
        double alto = AltoUtil();
        for (int i = 0; i < normales.Count; i++)
            normales[i].Colocar(i * ancho, 0, ancho, alto);
    }

    public void CerrarTodas()
    {
        foreach (MdiChild hija in Hijas.ToList()) hija.Cerrar();
    }

    /// <summary>Las minimizadas se alinean abajo, como en el MDI clásico.</summary>
    internal void ColocarMinimizadas()
    {
        double x = 0;
        foreach (MdiChild hija in Hijas.Where(h => h.Estado == EstadoVentana.Minimizada))
        {
            SetLeft(hija, x);
            SetTop(hija, Math.Max(0, ActualHeight - hija.Height));
            x += hija.Width + 2;
        }
    }

    /// <summary>Alto disponible dejando sitio a la fila de minimizadas.</summary>
    private double AltoUtil() =>
        Hijas.Any(h => h.Estado == EstadoVentana.Minimizada) ? ActualHeight - 32 : ActualHeight;
    #endregion
}
