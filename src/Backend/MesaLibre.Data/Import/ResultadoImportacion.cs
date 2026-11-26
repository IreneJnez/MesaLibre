// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

using MesaLibre.Domain.Entidades;

namespace MesaLibre.Data.Import
{
    /// <summary>
    /// Lo que devuelve el importador: los juegos leídos y sus catálogos ya sin duplicados.
    /// </summary>
    public class ResultadoImportacion
    {
        public List<Juego> Juegos { get; } = new();
        public List<Categoria> Categorias { get; } = new();
        public List<Mecanica> Mecanicas { get; } = new();
        public List<Disenador> Disenadores { get; } = new();

        /// <summary>Filas que no se pudieron leer (se apuntan en el log).</summary>
        public int FilasSaltadas { get; set; }

        public long TiempoMs { get; set; }

        public override string ToString() =>
            $"{Juegos.Count} juegos, " +
            $"{Categorias.Count} categorías, " +
            $"{Mecanicas.Count} mecánicas, " +
            $"{Disenadores.Count} diseñadores, " +
            $"{FilasSaltadas} filas saltadas, " +
            $"{TiempoMs} ms";
    }
}
