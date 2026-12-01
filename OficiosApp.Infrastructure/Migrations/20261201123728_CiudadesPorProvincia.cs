using Microsoft.EntityFrameworkCore.Migrations;
using MySql.EntityFrameworkCore.Metadata;

#nullable disable

namespace OficiosApp.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class CiudadesPorProvincia : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "IdProvincia",
                table: "ZONAS",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "PROVINCIAS",
                columns: table => new
                {
                    IdProvincia = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    Nombre = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    Activa = table.Column<bool>(type: "tinyint(1)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PROVINCIAS", x => x.IdProvincia);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_ZONAS_IdProvincia_Nombre",
                table: "ZONAS",
                columns: new[] { "IdProvincia", "Nombre" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PROVINCIAS_Nombre",
                table: "PROVINCIAS",
                column: "Nombre",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_ZONAS_PROVINCIAS_IdProvincia",
                table: "ZONAS",
                column: "IdProvincia",
                principalTable: "PROVINCIAS",
                principalColumn: "IdProvincia",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ZONAS_PROVINCIAS_IdProvincia",
                table: "ZONAS");

            migrationBuilder.DropTable(
                name: "PROVINCIAS");

            migrationBuilder.DropIndex(
                name: "IX_ZONAS_IdProvincia_Nombre",
                table: "ZONAS");

            migrationBuilder.DropColumn(
                name: "IdProvincia",
                table: "ZONAS");
        }
    }
}
