// ------------------------------------------------------------
// Proyecto: MesaLibre
// Autora: Irene Jiménez Rubio - 2026
// ------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Data;
using System.Text;

namespace MesaLibre.Data.DataSets
{

    /// <summary>
    /// Modelo desconectado en memoria: las mismas tablas y relaciones que tendrá MySQL.
    /// Se construye por código (sin .xsd) para que se vea claro qué hay.
    /// </summary>
    public class MesaLibreDataSet : DataSet
    {
        // Nombres de las tablas
        public const string TablaJuegos = "Juegos";
        public const string TablaCategorias = "Categorias";
        public const string TablaMecanicas = "Mecanicas";
        public const string TablaDisenadores = "Disenadores";
        public const string TablaJuegosCategorias = "JuegosCategorias";
        public const string TablaJuegosMecanicas = "JuegosMecanicas";
        public const string TablaJuegosDisenadores = "JuegosDisenadores";

        // Relaciones Juego → tabla intermedia
        public const string RelJuegoCategorias = "Juego_Categorias";
        public const string RelJuegoMecanicas = "Juego_Mecanicas";
        public const string RelJuegoDisenadores = "Juego_Disenadores";

        // Relaciones Catálogo → tabla intermedia
        public const string RelCategoriaJuegos = "Categoria_Juegos";
        public const string RelMecanicaJuegos = "Mecanica_Juegos";
        public const string RelDisenadorJuegos = "Disenador_Juegos";

        public DataTable Juegos => Tables[TablaJuegos]!;
        public DataTable Categorias => Tables[TablaCategorias]!;
        public DataTable Mecanicas => Tables[TablaMecanicas]!;
        public DataTable Disenadores => Tables[TablaDisenadores]!;
        public DataTable JuegosCategorias => Tables[TablaJuegosCategorias]!;
        public DataTable JuegosMecanicas => Tables[TablaJuegosMecanicas]!;
        public DataTable JuegosDisenadores => Tables[TablaJuegosDisenadores]!;

        public MesaLibreDataSet() : base("MesaLibre")
        {
            // "Economic" y "economic" cuentan como el mismo nombre
            CaseSensitive = false;

            CrearTablaJuegos();
            CrearTablaCatalogo(TablaCategorias);
            CrearTablaCatalogo(TablaMecanicas);
            CrearTablaCatalogo(TablaDisenadores);

            CrearTablaIntermedia(TablaJuegosCategorias, "CategoriaId", Categorias, RelJuegoCategorias, RelCategoriaJuegos);
            CrearTablaIntermedia(TablaJuegosMecanicas, "MecanicaId", Mecanicas, RelJuegoMecanicas, RelMecanicaJuegos);
            CrearTablaIntermedia(TablaJuegosDisenadores, "DisenadorId", Disenadores, RelJuegoDisenadores, RelDisenadorJuegos);
        }

        /// <summary>
        /// Vacía todo y hace que los Id vuelvan a empezar en 1 (Clear() no reinicia el autoincremento).
        /// </summary>
        public void VaciarTodo()
        {
            Clear();

            foreach (DataTable tabla in Tables)
            {
                DataColumn id = tabla.Columns["Id"];
                if (id is null || !id.AutoIncrement) continue;

                id.AutoIncrementStep = -1;
                id.AutoIncrementSeed = -1;
                id.AutoIncrementStep = 1;
                id.AutoIncrementSeed = 1;
            }
        }

        private void CrearTablaJuegos()
        {
            DataTable t = Tables.Add(TablaJuegos);

            DataColumn id = t.Columns.Add("Id", typeof(int));
            id.AutoIncrement = true;
            id.AutoIncrementSeed = 1;
            id.AutoIncrementStep = 1;
            t.PrimaryKey = [id];

            t.Columns.Add("BggId", typeof(int));
            t.Columns.Add("Nombre", typeof(string)).AllowDBNull = false;
            t.Columns.Add("Descripcion", typeof(string));
            t.Columns.Add("AnioPublicacion", typeof(int));   // admite null
            t.Columns.Add("Url", typeof(string));
            t.Columns.Add("ImagenUrl", typeof(string));

            t.Columns.Add("MinJugadores", typeof(int));
            t.Columns.Add("MaxJugadores", typeof(int));
            t.Columns.Add("MinDuracion", typeof(int));
            t.Columns.Add("MaxDuracion", typeof(int));
            t.Columns.Add("EdadMinima", typeof(int));
            t.Columns.Add("Complejidad", typeof(double));

            t.Columns.Add("ValoracionMedia", typeof(double));
            t.Columns.Add("NumValoraciones", typeof(int));
            t.Columns.Add("RankingGeneral", typeof(int));
            t.Columns.Add("Propietarios", typeof(int));
            t.Columns.Add("EnListaDeseos", typeof(int));
            t.Columns.Add("PrecioAmazon", typeof(decimal));  // admite null
        }

        private void CrearTablaCatalogo(string nombreTabla)
        {
            DataTable t = Tables.Add(nombreTabla);

            DataColumn id = t.Columns.Add("Id", typeof(int));
            id.AutoIncrement = true;
            id.AutoIncrementSeed = 1;
            id.AutoIncrementStep = 1;
            t.PrimaryKey = [id];

            DataColumn nombre = t.Columns.Add("Nombre", typeof(string));
            nombre.AllowDBNull = false;
            nombre.Unique = true;
        }

        private void CrearTablaIntermedia(string nombreTabla, string columnaCatalogo, DataTable catalogo, string relacionJuego, string relacionCatalogo)
        {
            DataTable t = Tables.Add(nombreTabla);
            DataColumn juegoId = t.Columns.Add("JuegoId", typeof(int));
            DataColumn catalogoId = t.Columns.Add(columnaCatalogo, typeof(int));
            t.PrimaryKey = [juegoId, catalogoId];

            Relations.Add(relacionJuego, Juegos.Columns["Id"]!, juegoId);
            Relations.Add(relacionCatalogo, catalogo.Columns["Id"]!, catalogoId);
        }
    }
}
