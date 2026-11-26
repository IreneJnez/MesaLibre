// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MesaLibre.Data.EF.ProveedorSqlite.Migraciones
{
    /// <inheritdoc />
    public partial class QuitarColumnasSinUso : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EnListaDeseos",
                table: "Juegos");

            migrationBuilder.DropColumn(
                name: "Propietarios",
                table: "Juegos");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "EnListaDeseos",
                table: "Juegos",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Propietarios",
                table: "Juegos",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);
        }
    }
}
