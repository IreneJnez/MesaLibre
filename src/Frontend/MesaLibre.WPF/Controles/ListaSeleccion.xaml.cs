// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;

namespace MesaLibre.WPF.Controles;

/// <summary>
/// Lista de opciones con casillas (p. ej. categorías). Permite filtrar por texto
/// y añadir opciones que no existen: la API las crea al guardar el juego.
/// </summary>
public partial class ListaSeleccion : UserControl
{
    private readonly ObservableCollection<Opcion> _opciones = new();

    public ListaSeleccion()
    {
        InitializeComponent();
        lbOpciones.ItemsSource = _opciones;

        // Vista sobre la colección: filtra sin tocar la lista original
        CollectionViewSource.GetDefaultView(_opciones).Filter = o =>
            string.IsNullOrWhiteSpace(tbFiltro.Text) ||
            ((Opcion)o).Nombre.Contains(tbFiltro.Text.Trim(), StringComparison.CurrentCultureIgnoreCase);

        ActualizarResumen();
    }

    /// <summary>Se lanza al marcar, desmarcar o añadir (para saber si hay cambios sin guardar).</summary>
    public event EventHandler? SeleccionCambiada;

    /// <summary>Nombres marcados, en orden alfabético.</summary>
    public List<string> Seleccionadas =>
        _opciones.Where(o => o.Marcada).Select(o => o.Nombre).OrderBy(n => n).ToList();

    /// <summary>
    /// Rellena la lista con todas las opciones disponibles y marca las indicadas.
    /// Las marcadas que no estén entre las disponibles también se añaden.
    /// </summary>
    public void Cargar(IEnumerable<string> disponibles, IEnumerable<string> marcadas)
    {
        HashSet<string> marcar = new(marcadas, StringComparer.CurrentCultureIgnoreCase);

        _opciones.Clear();
        foreach (string nombre in disponibles.Concat(marcar).Distinct(StringComparer.CurrentCultureIgnoreCase)
                                             .OrderBy(n => n))
        {
            _opciones.Add(new Opcion(nombre) { Marcada = marcar.Contains(nombre) });
        }
        ActualizarResumen();
    }

    private void Anadir_Click(object sender, RoutedEventArgs e) => AnadirDesdeFiltro();

    private void Filtro_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        AnadirDesdeFiltro();
        e.Handled = true;   // que el Enter no active otro botón del formulario
    }

    /// <summary>Si ya existe, la marca; si no, la crea marcada.</summary>
    private void AnadirDesdeFiltro()
    {
        string nombre = tbFiltro.Text.Trim();
        if (nombre.Length == 0) return;

        Opcion? existente = _opciones.FirstOrDefault(o =>
            string.Equals(o.Nombre, nombre, StringComparison.CurrentCultureIgnoreCase));

        if (existente is null)
        {
            existente = new Opcion(nombre);
            _opciones.Add(existente);
        }
        existente.Marcada = true;

        tbFiltro.Clear();   // al limpiar el filtro se ve la lista entera
        CollectionViewSource.GetDefaultView(_opciones).Refresh();
        lbOpciones.ScrollIntoView(existente);
        Notificar();
    }

    private void Filtro_TextChanged(object sender, TextChangedEventArgs e) =>
        CollectionViewSource.GetDefaultView(_opciones).Refresh();

    private void Opcion_Cambiada(object sender, RoutedEventArgs e) => Notificar();

    private void Notificar()
    {
        ActualizarResumen();
        SeleccionCambiada?.Invoke(this, EventArgs.Empty);
    }

    private void ActualizarResumen()
    {
        List<string> marcadas = Seleccionadas;
        tbResumen.Text = marcadas.Count == 0
            ? "Ninguna seleccionada"
            : $"{marcadas.Count} seleccionada(s): {string.Join(", ", marcadas)}";
        tbResumen.ToolTip = tbResumen.Text;
        tbResumen.TextTrimming = TextTrimming.CharacterEllipsis;
    }

    /// <summary>
    /// Una opción de la lista. Avisa de sus cambios (INotifyPropertyChanged)
    /// para que la casilla se marque sola al cambiar Marcada desde el código.
    /// </summary>
    private sealed class Opcion(string nombre) : INotifyPropertyChanged
    {
        private bool _marcada;

        public string Nombre { get; } = nombre;

        public bool Marcada
        {
            get => _marcada;
            set
            {
                if (_marcada == value) return;
                _marcada = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Marcada)));
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
    }
}
