// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

using Microsoft.EntityFrameworkCore;

namespace MesaLibre.Data.EF.ProveedorMySql;

/// <summary>
/// El modelo de MesaLibreDbContext sobre MySQL. Sus migraciones están en ProveedorMySql/Migraciones.
/// No añade nada: las colaciones de MySQL ya vienen en las configuraciones (ForMySQLHasCollation).
/// </summary>
public class MySqlMesaLibreDbContext(DbContextOptions<MySqlMesaLibreDbContext> opciones) : MesaLibreDbContext(opciones);
