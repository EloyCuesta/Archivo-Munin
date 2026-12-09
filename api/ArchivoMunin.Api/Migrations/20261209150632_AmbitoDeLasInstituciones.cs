using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ArchivoMunin.Api.Migrations
{
    /// <inheritdoc />
    public partial class AmbitoDeLasInstituciones : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Reference",
                table: "legislatures",
                type: "varchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SourceId",
                table: "legislatures",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Reference",
                table: "institutions",
                type: "varchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Scope",
                table: "institutions",
                type: "varchar(20)",
                maxLength: 20,
                nullable: false,
                // Cambiado a mano: las instituciones que ya están (el Congreso y la Asamblea Demo)
                // son estatales. EF pondría una cadena vacía, que no es ningún ámbito.
                defaultValue: "State");

            // El valor por defecto solo sirve para rellenar las filas que ya había: se quita para que
            // la base no tenga uno que el modelo de EF no conoce.
            migrationBuilder.Sql("ALTER TABLE `institutions` ALTER COLUMN `Scope` DROP DEFAULT;");

            migrationBuilder.AddColumn<int>(
                name: "SourceId",
                table: "institutions",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Territory",
                table: "institutions",
                type: "varchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_legislatures_SourceId",
                table: "legislatures",
                column: "SourceId");

            migrationBuilder.CreateIndex(
                name: "IX_institutions_SourceId",
                table: "institutions",
                column: "SourceId");

            migrationBuilder.AddCheckConstraint(
                name: "ck_institutions_regional_has_territory",
                table: "institutions",
                sql: "`Scope` <> 'Regional' OR `Territory` IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_institutions_sources_SourceId",
                table: "institutions",
                column: "SourceId",
                principalTable: "sources",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_legislatures_sources_SourceId",
                table: "legislatures",
                column: "SourceId",
                principalTable: "sources",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_institutions_sources_SourceId",
                table: "institutions");

            migrationBuilder.DropForeignKey(
                name: "FK_legislatures_sources_SourceId",
                table: "legislatures");

            migrationBuilder.DropIndex(
                name: "IX_legislatures_SourceId",
                table: "legislatures");

            migrationBuilder.DropIndex(
                name: "IX_institutions_SourceId",
                table: "institutions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_institutions_regional_has_territory",
                table: "institutions");

            migrationBuilder.DropColumn(
                name: "Reference",
                table: "legislatures");

            migrationBuilder.DropColumn(
                name: "SourceId",
                table: "legislatures");

            migrationBuilder.DropColumn(
                name: "Reference",
                table: "institutions");

            migrationBuilder.DropColumn(
                name: "Scope",
                table: "institutions");

            migrationBuilder.DropColumn(
                name: "SourceId",
                table: "institutions");

            migrationBuilder.DropColumn(
                name: "Territory",
                table: "institutions");
        }
    }
}
