using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ArchivoMunin.Api.Migrations
{
    /// <inheritdoc />
    public partial class HistorialDeBienes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_revisions_one_record",
                table: "revisions");

            migrationBuilder.AddColumn<int>(
                name: "AssetDeclarationId",
                table: "revisions",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_revisions_AssetDeclarationId",
                table: "revisions",
                column: "AssetDeclarationId");

            migrationBuilder.AddCheckConstraint(
                name: "ck_revisions_one_record",
                table: "revisions",
                sql: "(`StatementId` IS NOT NULL) + (`PersonId` IS NOT NULL) + (`PartyId` IS NOT NULL) + (`EconomicConceptId` IS NOT NULL) + (`AssetDeclarationId` IS NOT NULL) = 1");

            migrationBuilder.AddForeignKey(
                name: "FK_revisions_asset_declarations_AssetDeclarationId",
                table: "revisions",
                column: "AssetDeclarationId",
                principalTable: "asset_declarations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Sin la columna, el historial de las declaraciones de bienes no tiene a qué referirse
            // y la comprobación anterior lo rechazaría: se borra.
            migrationBuilder.Sql("DELETE FROM `revisions` WHERE `AssetDeclarationId` IS NOT NULL;");

            migrationBuilder.DropForeignKey(
                name: "FK_revisions_asset_declarations_AssetDeclarationId",
                table: "revisions");

            migrationBuilder.DropIndex(
                name: "IX_revisions_AssetDeclarationId",
                table: "revisions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_revisions_one_record",
                table: "revisions");

            migrationBuilder.DropColumn(
                name: "AssetDeclarationId",
                table: "revisions");

            migrationBuilder.AddCheckConstraint(
                name: "ck_revisions_one_record",
                table: "revisions",
                sql: "(`StatementId` IS NOT NULL) + (`PersonId` IS NOT NULL) + (`PartyId` IS NOT NULL) + (`EconomicConceptId` IS NOT NULL) = 1");
        }
    }
}
