using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TablonNotas.Migrations
{
    /// <inheritdoc />
    public partial class Papelera : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "CambioEstado",
                table: "Notas",
                type: "TEXT",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<int>(
                name: "Estado",
                table: "Notas",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CambioEstado",
                table: "Notas");

            migrationBuilder.DropColumn(
                name: "Estado",
                table: "Notas");
        }
    }
}
