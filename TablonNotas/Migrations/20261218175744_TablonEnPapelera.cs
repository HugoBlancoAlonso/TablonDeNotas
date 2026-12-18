using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TablonNotas.Migrations
{
    /// <inheritdoc />
    public partial class TablonEnPapelera : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "Eliminado",
                table: "Tablones",
                type: "TEXT",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "Tablones",
                keyColumn: "Id",
                keyValue: "ideas-de-la-app",
                column: "Eliminado",
                value: null);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Eliminado",
                table: "Tablones");
        }
    }
}
