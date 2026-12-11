using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DataServicio.Migrations
{
    /// <inheritdoc />
    public partial class indicesprod : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Producto_Codigo",
                table: "Producto",
                column: "Codigo",
                unique: true,
                filter: "[Codigo] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Producto_Nombre",
                table: "Producto",
                column: "Nombre");

            migrationBuilder.CreateIndex(
                name: "IX_Producto_Rubros",
                table: "Producto",
                column: "Rubros");

            migrationBuilder.CreateIndex(
                name: "IX_Producto_Sinonimos",
                table: "Producto",
                column: "Sinonimos");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Producto_Codigo",
                table: "Producto");

            migrationBuilder.DropIndex(
                name: "IX_Producto_Nombre",
                table: "Producto");

            migrationBuilder.DropIndex(
                name: "IX_Producto_Rubros",
                table: "Producto");

            migrationBuilder.DropIndex(
                name: "IX_Producto_Sinonimos",
                table: "Producto");
        }
    }
}
