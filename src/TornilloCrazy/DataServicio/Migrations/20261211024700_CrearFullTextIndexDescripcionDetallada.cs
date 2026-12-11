using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DataServicio.Migrations
{
    /// <inheritdoc />
    public partial class CrearFullTextIndexDescripcionDetallada : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
            CREATE FULLTEXT INDEX ON Producto
            (
                DescripcionDetallada LANGUAGE Spanish
            )
            KEY INDEX PK_Producto
            ON CatalogoDescripcionDetallada
            """,
            suppressTransaction: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
            DROP FULLTEXT INDEX ON Producto
            """);
        }
    }
}
