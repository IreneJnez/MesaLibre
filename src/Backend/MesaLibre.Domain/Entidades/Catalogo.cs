// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

namespace MesaLibre.Domain.Entidades;

/// <summary>
/// Base de las listas de valores que comparten los juegos: categorías, mecánicas y diseñadores.
/// Las tres son iguales (Id + Nombre único + sus juegos), así se escriben una sola vez.
/// Es abstracta y no tiene tabla propia: cada hija tiene la suya.
/// </summary>
public abstract class Catalogo
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public ICollection<Juego> Juegos { get; set; } = new List<Juego>();
}
