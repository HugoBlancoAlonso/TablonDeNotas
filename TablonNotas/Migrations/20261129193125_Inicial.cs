using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TablonNotas.Migrations
{
    /// <inheritdoc />
    public partial class Inicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Tablones",
                columns: table => new
                {
                    Id = table.Column<string>(type: "TEXT", nullable: false),
                    Nombre = table.Column<string>(type: "TEXT", nullable: false),
                    Creado = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Tablones", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Notas",
                columns: table => new
                {
                    Id = table.Column<string>(type: "TEXT", nullable: false),
                    TablonId = table.Column<string>(type: "TEXT", nullable: false),
                    Col = table.Column<int>(type: "INTEGER", nullable: false),
                    Fila = table.Column<int>(type: "INTEGER", nullable: false),
                    Ancho = table.Column<int>(type: "INTEGER", nullable: false),
                    Alto = table.Column<int>(type: "INTEGER", nullable: false),
                    Color = table.Column<string>(type: "TEXT", nullable: false),
                    Titulo = table.Column<string>(type: "TEXT", nullable: false),
                    Html = table.Column<string>(type: "TEXT", nullable: false),
                    Modificada = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Notas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Notas_Tablones_TablonId",
                        column: x => x.TablonId,
                        principalTable: "Tablones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Tablones",
                columns: new[] { "Id", "Creado", "Nombre" },
                values: new object[] { "ideas-de-la-app", new DateTime(2026, 11, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Ideas de la app" });

            migrationBuilder.CreateIndex(
                name: "IX_Notas_TablonId",
                table: "Notas",
                column: "TablonId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Notas");

            migrationBuilder.DropTable(
                name: "Tablones");
        }
    }
}
