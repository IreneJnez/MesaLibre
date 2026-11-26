// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

using System;
using Microsoft.EntityFrameworkCore.Migrations;
using MySql.EntityFrameworkCore.Metadata;

#nullable disable

namespace MesaLibre.Data.EF.ProveedorMySql.Migraciones
{
    /// <inheritdoc />
    public partial class Inicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Categorias",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    Nombre = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Categorias", x => x.Id);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Disenadores",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    Nombre = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Disenadores", x => x.Id);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Juegos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    BggId = table.Column<int>(type: "int", nullable: false),
                    Nombre = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false),
                    Descripcion = table.Column<string>(type: "text", nullable: true),
                    AnioPublicacion = table.Column<int>(type: "int", nullable: true),
                    Url = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: true),
                    ImagenUrl = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: true),
                    MinJugadores = table.Column<int>(type: "int", nullable: false),
                    MaxJugadores = table.Column<int>(type: "int", nullable: false),
                    MinDuracion = table.Column<int>(type: "int", nullable: false),
                    MaxDuracion = table.Column<int>(type: "int", nullable: false),
                    EdadMinima = table.Column<int>(type: "int", nullable: false),
                    Complejidad = table.Column<double>(type: "double", nullable: false),
                    ValoracionMedia = table.Column<double>(type: "double", nullable: false),
                    NumValoraciones = table.Column<int>(type: "int", nullable: false),
                    RankingGeneral = table.Column<int>(type: "int", nullable: false),
                    Propietarios = table.Column<int>(type: "int", nullable: false),
                    EnListaDeseos = table.Column<int>(type: "int", nullable: false),
                    PrecioAmazon = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Juegos", x => x.Id);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Mecanicas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    Nombre = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Mecanicas", x => x.Id);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Usuarios",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    NombreUsuario = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false),
                    PasswordHash = table.Column<string>(type: "varchar(256)", maxLength: 256, nullable: false),
                    Rol = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false),
                    FechaAlta = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Usuarios", x => x.Id);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "JuegosCategorias",
                columns: table => new
                {
                    JuegoId = table.Column<int>(type: "int", nullable: false),
                    CategoriaId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JuegosCategorias", x => new { x.JuegoId, x.CategoriaId });
                    table.ForeignKey(
                        name: "FK_JuegosCategorias_Categorias_CategoriaId",
                        column: x => x.CategoriaId,
                        principalTable: "Categorias",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_JuegosCategorias_Juegos_JuegoId",
                        column: x => x.JuegoId,
                        principalTable: "Juegos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "JuegosDisenadores",
                columns: table => new
                {
                    JuegoId = table.Column<int>(type: "int", nullable: false),
                    DisenadorId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JuegosDisenadores", x => new { x.JuegoId, x.DisenadorId });
                    table.ForeignKey(
                        name: "FK_JuegosDisenadores_Disenadores_DisenadorId",
                        column: x => x.DisenadorId,
                        principalTable: "Disenadores",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_JuegosDisenadores_Juegos_JuegoId",
                        column: x => x.JuegoId,
                        principalTable: "Juegos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "JuegosMecanicas",
                columns: table => new
                {
                    JuegoId = table.Column<int>(type: "int", nullable: false),
                    MecanicaId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JuegosMecanicas", x => new { x.JuegoId, x.MecanicaId });
                    table.ForeignKey(
                        name: "FK_JuegosMecanicas_Juegos_JuegoId",
                        column: x => x.JuegoId,
                        principalTable: "Juegos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_JuegosMecanicas_Mecanicas_MecanicaId",
                        column: x => x.MecanicaId,
                        principalTable: "Mecanicas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "JuegosUsuarios",
                columns: table => new
                {
                    UsuarioId = table.Column<int>(type: "int", nullable: false),
                    JuegoId = table.Column<int>(type: "int", nullable: false),
                    Estado = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false),
                    Notas = table.Column<string>(type: "varchar(1000)", maxLength: 1000, nullable: true),
                    FechaAnadido = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JuegosUsuarios", x => new { x.UsuarioId, x.JuegoId });
                    table.ForeignKey(
                        name: "FK_JuegosUsuarios_Juegos_JuegoId",
                        column: x => x.JuegoId,
                        principalTable: "Juegos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_JuegosUsuarios_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_Categorias_Nombre",
                table: "Categorias",
                column: "Nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Disenadores_Nombre",
                table: "Disenadores",
                column: "Nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Juegos_BggId",
                table: "Juegos",
                column: "BggId");

            migrationBuilder.CreateIndex(
                name: "IX_Juegos_Nombre",
                table: "Juegos",
                column: "Nombre");

            migrationBuilder.CreateIndex(
                name: "IX_JuegosCategorias_CategoriaId",
                table: "JuegosCategorias",
                column: "CategoriaId");

            migrationBuilder.CreateIndex(
                name: "IX_JuegosDisenadores_DisenadorId",
                table: "JuegosDisenadores",
                column: "DisenadorId");

            migrationBuilder.CreateIndex(
                name: "IX_JuegosMecanicas_MecanicaId",
                table: "JuegosMecanicas",
                column: "MecanicaId");

            migrationBuilder.CreateIndex(
                name: "IX_JuegosUsuarios_JuegoId",
                table: "JuegosUsuarios",
                column: "JuegoId");

            migrationBuilder.CreateIndex(
                name: "IX_Mecanicas_Nombre",
                table: "Mecanicas",
                column: "Nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Usuarios_NombreUsuario",
                table: "Usuarios",
                column: "NombreUsuario",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "JuegosCategorias");

            migrationBuilder.DropTable(
                name: "JuegosDisenadores");

            migrationBuilder.DropTable(
                name: "JuegosMecanicas");

            migrationBuilder.DropTable(
                name: "JuegosUsuarios");

            migrationBuilder.DropTable(
                name: "Categorias");

            migrationBuilder.DropTable(
                name: "Disenadores");

            migrationBuilder.DropTable(
                name: "Mecanicas");

            migrationBuilder.DropTable(
                name: "Juegos");

            migrationBuilder.DropTable(
                name: "Usuarios");
        }
    }
}
