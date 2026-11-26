// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

using System.Globalization;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using MesaLibre.Cliente.Api;
using MesaLibre.Cliente.Api.Modelos;
using MesaLibre.Domain.Logging;
using MesaLibre.WPF.Mdi;

namespace MesaLibre.WPF.Vistas;

/// <summary>
/// Vista Detail: inserta un juego nuevo (JuegoId null) o edita uno existente.
///
/// Las comprobaciones son las mismas que hace la API (anotaciones y Validate de JuegoGuardarDto),
/// para avisar antes de enviar. Si aun así la API rechaza algo, se muestra su mensaje.
/// </summary>
public partial class DetailView : UserControl, IConfirmarCierre
{
    private readonly ApiCliente _api;

    /// <summary>Todos los campos de texto, para marcar cambios y validar al escribir.</summary>
    private readonly TextBox[] _campos;

    /// <summary>Foto del formulario al cargar o guardar: si cambia, hay cambios sin guardar.</summary>
    private string _estadoGuardado = string.Empty;

    private bool _cargado;    // ya se lanzó la carga
    private bool _listo;      // la carga terminó bien y el formulario es editable
    private bool _guardando;

    /// <summary>Tras el primer intento fallido de guardar, se revalida al escribir.</summary>
    private bool _validarAlEscribir;

    public DetailView(ApiCliente api, int? juegoId)
    {
        InitializeComponent();
        _api = api;
        JuegoId = juegoId;

        _campos = [tbNombre, tbDescripcion, tbAnio, tbImagenUrl, tbMinJugadores, tbMaxJugadores,
                   tbMinDuracion, tbMaxDuracion, tbEdad, tbComplejidad, tbDisenadores];
        foreach (TextBox campo in _campos)
            campo.TextChanged += (_, _) => AlCambiar();
        lsCategorias.SeleccionCambiada += (_, _) => AlCambiar();
        lsMecanicas.SeleccionCambiada += (_, _) => AlCambiar();

        Loaded += async (_, _) =>
        {
            if (_cargado) return;   // Loaded puede repetirse si la vista se recoloca
            _cargado = true;
            await CargarAsync();
        };
    }

    /// <summary>null = alta de un juego nuevo.</summary>
    public int? JuegoId { get; }

    public bool EsNuevo => JuegoId is null;

    private MainWindow Principal => (MainWindow)Window.GetWindow(this);

    /// <summary>Solo cuenta cuando los datos ya están cargados (si se cierra cargando, no pregunta).</summary>
    private bool HayCambios => _listo && Estado() != _estadoGuardado;

    #region Cargar
    private async Task CargarAsync()
    {
        spFormulario.IsEnabled = false;
        btnGuardar.IsEnabled = false;
        MostrarMensaje("Cargando...", error: false);
        try
        {
            // Las tres peticiones a la vez: no dependen unas de otras
            Task<List<string>> categorias = _api.CategoriasAsync();
            Task<List<string>> mecanicas = _api.MecanicasAsync();
            Task<JuegoDto>? juego = EsNuevo ? null : _api.ObtenerAsync(JuegoId!.Value);

            await Task.WhenAll(categorias, mecanicas, juego ?? Task.CompletedTask);

            JuegoGuardarDto datos = juego is null ? new JuegoGuardarDto() : JuegoGuardarDto.DesdeJuego(juego.Result);
            Rellenar(datos);
            lsCategorias.Cargar(categorias.Result, datos.Categorias);
            lsMecanicas.Cargar(mecanicas.Result, datos.Mecanicas);

            if (juego is not null)
            {
                MostrarInfoBgg(juego.Result);
                Principal.TitularVentanaDe(this, $"Editar: {juego.Result.Nombre}");
            }

            _estadoGuardado = Estado();
            _listo = true;
            spFormulario.IsEnabled = true;
            btnGuardar.IsEnabled = true;
            MostrarMensaje("Los campos con * son obligatorios.", error: false);
            tbNombre.Focus();
        }
        catch (HttpRequestException ex)
        {
            // Sin datos no se puede editar: el formulario se queda desactivado
            MostrarMensaje($"No se pudo cargar: {ex.Message}", error: true);
        }
    }

    private void Rellenar(JuegoGuardarDto j)
    {
        tbNombre.Text = j.Nombre;
        tbDescripcion.Text = j.Descripcion;
        tbAnio.Text = j.AnioPublicacion?.ToString();
        tbImagenUrl.Text = j.ImagenUrl;
        tbMinJugadores.Text = j.MinJugadores.ToString();
        tbMaxJugadores.Text = j.MaxJugadores.ToString();
        tbMinDuracion.Text = j.MinDuracion.ToString();
        tbMaxDuracion.Text = j.MaxDuracion.ToString();
        tbEdad.Text = j.EdadMinima.ToString();
        tbComplejidad.Text = j.Complejidad.ToString("0.##", CultureInfo.CurrentCulture);
        tbDisenadores.Text = string.Join(", ", j.Disenadores);
    }

    /// <summary>Datos de BoardGameGeek que no se editan aquí (ranking, valoraciones...).</summary>
    private void MostrarInfoBgg(JuegoDto j)
    {
        tbInfoBgg.Text =
            $"Ranking BGG: {(j.RankingGeneral > 0 ? $"#{j.RankingGeneral}" : "sin ranking")}   ·   " +
            $"Valoración: {j.ValoracionMedia:N2} ({j.NumValoraciones:N0} votos)" +
            (j.BggId > 0 ? $"\nId BGG: {j.BggId}" : string.Empty);
        bdInfoBgg.Visibility = Visibility.Visible;

        // La portada se descarga en segundo plano; si la URL falla, simplemente no se ve
        if (Uri.TryCreate(j.ImagenUrl, UriKind.Absolute, out Uri? uri))
        {
            try
            {
                imgPortada.Source = new BitmapImage(uri);
            }
            catch (Exception ex) when (ex is NotSupportedException or System.IO.IOException)
            {
                imgPortada.Source = null;
            }
        }
    }
    #endregion

    #region Validar
    /// <summary>
    /// Comprueba todos los campos y marca en rojo los incorrectos.
    /// Devuelve el DTO listo para enviar, o null si hay errores.
    /// </summary>
    private JuegoGuardarDto? Validar(bool enfocarPrimerError)
    {
        LimpiarErrores();
        List<Control> conError = new();

        void Error(TextBlock mensaje, string texto, params Control[] campos)
        {
            mensaje.Text = texto;
            mensaje.Visibility = Visibility.Visible;
            foreach (Control c in campos)
            {
                c.SetResourceReference(BorderBrushProperty, "SystemFillColorCriticalBrush");
                conError.Add(c);
            }
        }

        // Nombre: obligatorio (el máximo de 200 ya lo impone MaxLength)
        string nombre = tbNombre.Text.Trim();
        if (nombre.Length == 0)
            Error(errNombre, "El nombre es obligatorio.", tbNombre);

        // Año: opcional, entre 1 y 2100
        int? anio = null;
        if (!string.IsNullOrWhiteSpace(tbAnio.Text))
        {
            if (LeerEntero(tbAnio) is int a && a is >= 1 and <= 2100) anio = a;
            else Error(errAnio, "El año debe ser un número entre 1 y 2100 (o dejarlo vacío).", tbAnio);
        }

        // URL: opcional, completa y http/https (la API usa [Url])
        string? url = NuloSiVacio(tbImagenUrl.Text);
        if (url is not null &&
            !(Uri.TryCreate(url, UriKind.Absolute, out Uri? uri) && uri.Scheme is "http" or "https"))
            Error(errImagenUrl, "Escribe una URL completa (http://... o https://...).", tbImagenUrl);

        // Jugadores: 1-100 y máximo >= mínimo
        int? minJ = LeerEntero(tbMinJugadores), maxJ = LeerEntero(tbMaxJugadores);
        if (minJ is null or < 1 or > 100 || maxJ is null or < 1 or > 100)
            Error(errJugadores, "Mínimo y máximo deben ser números entre 1 y 100.", tbMinJugadores, tbMaxJugadores);
        else if (maxJ < minJ)
            Error(errJugadores, "El máximo de jugadores no puede ser menor que el mínimo.", tbMaxJugadores);

        // Duración: 0-10000 minutos y máxima >= mínima
        int? minD = LeerEntero(tbMinDuracion), maxD = LeerEntero(tbMaxDuracion);
        if (minD is null or < 0 or > 10000 || maxD is null or < 0 or > 10000)
            Error(errDuracion, "La duración debe estar entre 0 y 10.000 minutos.", tbMinDuracion, tbMaxDuracion);
        else if (maxD < minD)
            Error(errDuracion, "La duración máxima no puede ser menor que la mínima.", tbMaxDuracion);

        // Edad: 0-99
        int? edad = LeerEntero(tbEdad);
        if (edad is null or < 0 or > 99)
            Error(errEdad, "La edad mínima debe ser un número entre 0 y 99.", tbEdad);

        // Complejidad: 0-5, con decimales (admite 2,5 y 2.5)
        double? complejidad = LeerDecimal(tbComplejidad);
        if (complejidad is null or < 0 or > 5)
            Error(errComplejidad, "La complejidad debe ser un número entre 0 y 5 (p. ej. 2,5).", tbComplejidad);

        if (conError.Count > 0)
        {
            if (enfocarPrimerError) conError[0].Focus();
            return null;
        }

        return new JuegoGuardarDto
        {
            Nombre = nombre,
            Descripcion = NuloSiVacio(tbDescripcion.Text),
            AnioPublicacion = anio,
            ImagenUrl = url,
            MinJugadores = minJ!.Value,
            MaxJugadores = maxJ!.Value,
            MinDuracion = minD!.Value,
            MaxDuracion = maxD!.Value,
            EdadMinima = edad!.Value,
            Complejidad = Math.Round(complejidad!.Value, 2),
            Categorias = lsCategorias.Seleccionadas,
            Mecanicas = lsMecanicas.Seleccionadas,
            Disenadores = LeerLista(tbDisenadores.Text)
        };
    }

    private void LimpiarErrores()
    {
        foreach (TextBlock err in new[] { errNombre, errDescripcion, errAnio, errImagenUrl,
                                          errJugadores, errDuracion, errEdad, errComplejidad })
        {
            err.Text = string.Empty;
            err.Visibility = Visibility.Collapsed;
        }
        foreach (TextBox campo in _campos)
            campo.ClearValue(BorderBrushProperty);   // vuelve al borde normal
    }

    private static int? LeerEntero(TextBox campo) =>
        int.TryParse(campo.Text.Trim(), NumberStyles.Integer, CultureInfo.CurrentCulture, out int n) ? n : null;

    /// <summary>Acepta coma o punto como separador decimal, sea cual sea el idioma de Windows.</summary>
    private static double? LeerDecimal(TextBox campo)
    {
        string separador = CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator;
        string texto = campo.Text.Trim().Replace(",", separador).Replace(".", separador);
        return double.TryParse(texto, NumberStyles.Float, CultureInfo.CurrentCulture, out double n) ? n : null;
    }

    /// <summary>"Uwe Rosenberg, , Reiner Knizia" → ["Uwe Rosenberg", "Reiner Knizia"].</summary>
    private static List<string> LeerLista(string texto) =>
        texto.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
             .Distinct(StringComparer.CurrentCultureIgnoreCase)
             .ToList();

    private static string? NuloSiVacio(string? texto) =>
        string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();
    #endregion

    #region Guardar / Cancelar
    private async void Guardar_Click(object sender, RoutedEventArgs e)
    {
        if (_guardando) return;

        JuegoGuardarDto? dto = Validar(enfocarPrimerError: true);
        if (dto is null)
        {
            _validarAlEscribir = true;
            MostrarMensaje("Revisa los campos marcados en rojo.", error: true);
            return;
        }

        _guardando = true;
        btnGuardar.IsEnabled = false;
        MostrarMensaje("Guardando...", error: false);
        try
        {
            if (EsNuevo)
            {
                JuegoDto creado = await _api.CrearAsync(dto);
                Logger.Info($"Juego creado desde el WPF: {creado.Nombre} (Id {creado.Id})");
            }
            else
            {
                await _api.ActualizarAsync(JuegoId!.Value, dto);
                Logger.Info($"Juego actualizado desde el WPF: {dto.Nombre} (Id {JuegoId})");
            }

            _estadoGuardado = Estado();   // ya no hay cambios pendientes: se cierra sin preguntar
            Principal.RefrescarMaster();
            Principal.CerrarVentanaDe(this);
        }
        catch (HttpRequestException ex)
        {
            // Errores de validación de la API, juego borrado mientras tanto, sesión caducada...
            MostrarMensaje(ex.Message, error: true);
        }
        finally
        {
            _guardando = false;
            btnGuardar.IsEnabled = true;
        }
    }

    private void Cancelar_Click(object sender, RoutedEventArgs e) => Principal.CerrarVentanaDe(this);

    /// <summary>Lo llama MdiChild antes de cerrar (✕, Cancelar, Cerrar todas, salir).</summary>
    public bool PuedeCerrar()
    {
        if (!HayCambios) return true;

        MessageBoxResult respuesta = MessageBox.Show(
            "Hay cambios sin guardar. ¿Quieres descartarlos?",
            EsNuevo ? "Nuevo juego" : "Editar juego",
            MessageBoxButton.YesNo, MessageBoxImage.Warning);
        return respuesta == MessageBoxResult.Yes;
    }
    #endregion

    /// <summary>Cada vez que cambia un campo: revalida si ya se intentó guardar.</summary>
    private void AlCambiar()
    {
        if (_validarAlEscribir && Validar(enfocarPrimerError: false) is not null)
        {
            _validarAlEscribir = false;
            MostrarMensaje("Todo correcto. Pulsa Guardar.", error: false);
        }
    }

    /// <summary>Todos los valores del formulario en un texto, para detectar cambios.</summary>
    private string Estado() =>
        string.Join("|", _campos.Select(c => c.Text.Trim())) + "|" +
        string.Join(",", lsCategorias.Seleccionadas) + "|" +
        string.Join(",", lsMecanicas.Seleccionadas);

    private void MostrarMensaje(string texto, bool error)
    {
        tbMensaje.Text = texto;
        tbMensaje.SetResourceReference(TextBlock.ForegroundProperty,
            error ? "SystemFillColorCriticalBrush" : "TextFillColorSecondaryBrush");
    }
}
