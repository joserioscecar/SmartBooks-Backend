using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartBooks.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SoftDeleteLibro : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "Eliminado",
                table: "Libros",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: false);

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Eliminado",
                table: "Libros");

        }
    }
}
