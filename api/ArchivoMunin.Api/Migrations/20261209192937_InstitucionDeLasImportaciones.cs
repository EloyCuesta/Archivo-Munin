using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ArchivoMunin.Api.Migrations
{
    /// <inheritdoc />
    public partial class InstitucionDeLasImportaciones : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "InstitutionSlug",
                table: "import_runs",
                type: "varchar(120)",
                maxLength: 120,
                nullable: true);

            // Hasta CAN04 (D-34), el importador solo leía lotes del Congreso: cada ejecución que
            // llegó a saber su legislatura era de él.
            migrationBuilder.Sql(
                "UPDATE `import_runs` SET `InstitutionSlug` = 'congreso-de-los-diputados' WHERE `LegislatureNumber` IS NOT NULL;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "InstitutionSlug",
                table: "import_runs");
        }
    }
}
