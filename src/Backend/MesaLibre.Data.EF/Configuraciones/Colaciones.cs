// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

namespace MesaLibre.Data.EF.Configuraciones;

/// <summary>
/// Colación = cómo compara MySQL los textos.
/// "as_ci" = accent sensitive, case insensitive: "Economic" = "economic", pero "José" ≠ "Jose".
/// Es lo mismo que hace el DataSet (CaseSensitive = false) y el importador (OrdinalIgnoreCase),
/// así los índices UNIQUE no chocan con diseñadores que solo se diferencian en una tilde.
/// Necesita MySQL 8.0 o superior.
/// </summary>
internal static class Colaciones
{
    public const string SinMayusculas = "utf8mb4_0900_as_ci";
}
