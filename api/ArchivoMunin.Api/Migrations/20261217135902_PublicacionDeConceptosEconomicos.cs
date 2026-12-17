using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ArchivoMunin.Api.Migrations
{
    /// <inheritdoc />
    public partial class PublicacionDeConceptosEconomicos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_revisions_one_record",
                table: "revisions");

            migrationBuilder.AddColumn<int>(
                name: "EconomicConceptId",
                table: "revisions",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "economic_concepts",
                type: "varchar(16)",
                maxLength: 16,
                nullable: false,
                // Lo que ya había (la demo de T16) queda en borrador hasta que se publique.
                defaultValue: "Draft");

            migrationBuilder.AddColumn<int>(
                name: "Version",
                table: "economic_concepts",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_revisions_EconomicConceptId",
                table: "revisions",
                column: "EconomicConceptId");

            migrationBuilder.AddCheckConstraint(
                name: "ck_revisions_one_record",
                table: "revisions",
                sql: "(`StatementId` IS NOT NULL) + (`PersonId` IS NOT NULL) + (`PartyId` IS NOT NULL) + (`EconomicConceptId` IS NOT NULL) = 1");

            migrationBuilder.AddCheckConstraint(
                name: "ck_economic_concepts_status",
                table: "economic_concepts",
                sql: "`Status` IN ('Draft','Published','Retired')");

            migrationBuilder.AddForeignKey(
                name: "FK_revisions_economic_concepts_EconomicConceptId",
                table: "revisions",
                column: "EconomicConceptId",
                principalTable: "economic_concepts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Sin la columna, el historial de los conceptos no tiene a qué referirse y la
            // comprobación anterior lo rechazaría: se borra.
            migrationBuilder.Sql("DELETE FROM `revisions` WHERE `EconomicConceptId` IS NOT NULL;");

            migrationBuilder.DropForeignKey(
                name: "FK_revisions_economic_concepts_EconomicConceptId",
                table: "revisions");

            migrationBuilder.DropIndex(
                name: "IX_revisions_EconomicConceptId",
                table: "revisions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_revisions_one_record",
                table: "revisions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_economic_concepts_status",
                table: "economic_concepts");

            migrationBuilder.DropColumn(
                name: "EconomicConceptId",
                table: "revisions");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "economic_concepts");

            migrationBuilder.DropColumn(
                name: "Version",
                table: "economic_concepts");

            migrationBuilder.AddCheckConstraint(
                name: "ck_revisions_one_record",
                table: "revisions",
                sql: "(`StatementId` IS NOT NULL) + (`PersonId` IS NOT NULL) + (`PartyId` IS NOT NULL) = 1");
        }
    }
}
