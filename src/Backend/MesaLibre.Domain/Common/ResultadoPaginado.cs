// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

namespace MesaLibre.Domain.Common;

/// <summary>
/// Una página de resultados más el total, para que los clientes sepan cuántas páginas hay.
/// </summary>
public class ResultadoPaginado<T>
{
    public IReadOnlyList<T> Elementos { get; init; } = new List<T>();
    public int Total { get; init; }
    public int Pagina { get; init; }
    public int TamanoPagina { get; init; }

    public int TotalPaginas => TamanoPagina <= 0 ? 0 : (int)Math.Ceiling(Total / (double)TamanoPagina);
}
