// ------------------------------------------------------------
// Proyecto: MesaLibre
// Autora: Irene Jiménez Rubio - 2026
// ------------------------------------------------------------

using CsvHelper.Configuration.Attributes;

namespace MesaLibre.Data.Import
{
    /// <summary>
    /// Una fila del CSV tal cual viene, solo con las columnas que usamos.
    /// CsvHelper ignora el resto de columnas.
    /// Los números son nullable para que una celda vacía no rompa la lectura.
    /// </summary>
    public class FilaCsv
    {
        [Name("row_id")] public int RowId { get; set; }
        [Name("boardgame")] public string? Nombre { get; set; }
        [Name("release_year")] public int? AnioPublicacion { get; set; }
        [Name("min_players")] public int? MinJugadores { get; set; }
        [Name("max_players")] public int? MaxJugadores { get; set; }
        [Name("min_playtime")] public int? MinDuracion { get; set; }
        [Name("max_playtime")] public int? MaxDuracion { get; set; }
        [Name("minimum_age")] public int? EdadMinima { get; set; }
        [Name("avg_rating")] public double? ValoracionMedia { get; set; }
        [Name("num_ratings")] public int? NumValoraciones { get; set; }
        [Name("complexity")] public double? Complejidad { get; set; }
        [Name("rank_overall")] public int? RankingGeneral { get; set; }
        [Name("owned")] public int? Propietarios { get; set; }
        [Name("wishlisted")] public int? EnListaDeseos { get; set; }
        [Name("amazon_price")] public decimal? PrecioAmazon { get; set; }
        [Name("categories")] public string? Categorias { get; set; }
        [Name("mechanics")] public string? Mecanicas { get; set; }
        [Name("designers")] public string? Disenadores { get; set; }
        [Name("url")] public string? Url { get; set; }
        [Name("description")] public string? Descripcion { get; set; }
    }
}
