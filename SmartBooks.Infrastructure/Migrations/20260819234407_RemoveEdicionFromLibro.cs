using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartBooks.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RemoveEdicionFromLibro : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Libros_Nombre_Nivel_Tipo_Edicion",
                table: "Libros");

            migrationBuilder.DropColumn(
                name: "Edicion",
                table: "Libros");

            migrationBuilder.CreateIndex(
                name: "IX_Libros_Nombre_Nivel_Tipo",
                table: "Libros",
                columns: new[] { "Nombre", "Nivel", "Tipo" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Libros_Nombre_Nivel_Tipo",
                table: "Libros");

            migrationBuilder.AddColumn<string>(
                name: "Edicion",
                table: "Libros",
                type: "varchar(255)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_Libros_Nombre_Nivel_Tipo_Edicion",
                table: "Libros",
                columns: new[] { "Nombre", "Nivel", "Tipo", "Edicion" },
                unique: true);
        }
    }
}
