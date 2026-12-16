using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TablonNotas.Migrations
{
    /// <inheritdoc />
    public partial class Recordatorios : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "Recordatorio",
                table: "Notas",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "RecordatorioAvisado",
                table: "Notas",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Recordatorio",
                table: "Notas");

            migrationBuilder.DropColumn(
                name: "RecordatorioAvisado",
                table: "Notas");
        }
    }
}
