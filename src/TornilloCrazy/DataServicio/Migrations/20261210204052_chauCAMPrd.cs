using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DataServicio.Migrations
{
    /// <inheritdoc />
    public partial class chauCAMPrd : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AtributosJson",
                table: "Producto");

            migrationBuilder.DropColumn(
                name: "JsonRaw",
                table: "Producto");

            migrationBuilder.DropColumn(
                name: "RubrosJson",
                table: "Producto");

            migrationBuilder.DropColumn(
                name: "SinonimosJson",
                table: "Producto");

            migrationBuilder.DropColumn(
                name: "TextoVectorial",
                table: "Producto");

            migrationBuilder.DropColumn(
                name: "UsosJson",
                table: "Producto");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AtributosJson",
                table: "Producto",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "JsonRaw",
                table: "Producto",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RubrosJson",
                table: "Producto",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SinonimosJson",
                table: "Producto",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TextoVectorial",
                table: "Producto",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UsosJson",
                table: "Producto",
                type: "nvarchar(max)",
                nullable: true);
        }
    }
}
