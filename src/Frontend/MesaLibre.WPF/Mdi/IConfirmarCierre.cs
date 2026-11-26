// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

namespace MesaLibre.WPF.Mdi;

/// <summary>
/// Una vista que lo implementa puede impedir que se cierre su ventana hija
/// (p. ej. el formulario Detail con cambios sin guardar).
/// MdiChild lo consulta antes de cerrarse, sea con la ✕, con "Cerrar todas" o desde código.
/// </summary>
public interface IConfirmarCierre
{
    /// <summary>True si se puede cerrar (no hay cambios o el usuario acepta descartarlos).</summary>
    bool PuedeCerrar();
}
