using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OficiosApp.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RecuperacionClave : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "CodigoRecuperacionExpira",
                table: "USUARIOS",
                type: "datetime(6)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CodigoRecuperacionHash",
                table: "USUARIOS",
                type: "varchar(255)",
                maxLength: 255,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CodigoRecuperacionExpira",
                table: "USUARIOS");

            migrationBuilder.DropColumn(
                name: "CodigoRecuperacionHash",
                table: "USUARIOS");
        }
    }
}
