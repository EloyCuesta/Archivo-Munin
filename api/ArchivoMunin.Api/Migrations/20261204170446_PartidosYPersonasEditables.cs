using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ArchivoMunin.Api.Migrations
{
    /// <inheritdoc />
    public partial class PartidosYPersonasEditables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Reference",
                table: "people",
                type: "varchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SourceId",
                table: "people",
                type: "int",
                nullable: true);

            // Escrito a mano: las filas que ya existen pasan a borrador, porque no tienen la
            // fuente que exige publicar (D-22). cargar-demo publica las de demostración.
            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "people",
                type: "varchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Draft");

            migrationBuilder.AddColumn<string>(
                name: "Reference",
                table: "parties",
                type: "varchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SourceId",
                table: "parties",
                type: "int",
                nullable: true);

            // Escrito a mano: las filas que ya existen pasan a borrador, porque no tienen la
            // fuente que exige publicar (D-22). cargar-demo publica las de demostración.
            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "parties",
                type: "varchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Draft");

            migrationBuilder.CreateIndex(
                name: "IX_people_SourceId",
                table: "people",
                column: "SourceId");

            migrationBuilder.AddCheckConstraint(
                name: "ck_people_published_has_source",
                table: "people",
                sql: "`Status` <> 'Published' OR `SourceId` IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_parties_Name",
                table: "parties",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_parties_ShortName",
                table: "parties",
                column: "ShortName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_parties_SourceId",
                table: "parties",
                column: "SourceId");

            migrationBuilder.AddCheckConstraint(
                name: "ck_parties_published_has_source",
                table: "parties",
                sql: "`Status` <> 'Published' OR `SourceId` IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_parties_sources_SourceId",
                table: "parties",
                column: "SourceId",
                principalTable: "sources",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_people_sources_SourceId",
                table: "people",
                column: "SourceId",
                principalTable: "sources",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_parties_sources_SourceId",
                table: "parties");

            migrationBuilder.DropForeignKey(
                name: "FK_people_sources_SourceId",
                table: "people");

            migrationBuilder.DropIndex(
                name: "IX_people_SourceId",
                table: "people");

            migrationBuilder.DropCheckConstraint(
                name: "ck_people_published_has_source",
                table: "people");

            migrationBuilder.DropIndex(
                name: "IX_parties_Name",
                table: "parties");

            migrationBuilder.DropIndex(
                name: "IX_parties_ShortName",
                table: "parties");

            migrationBuilder.DropIndex(
                name: "IX_parties_SourceId",
                table: "parties");

            migrationBuilder.DropCheckConstraint(
                name: "ck_parties_published_has_source",
                table: "parties");

            migrationBuilder.DropColumn(
                name: "Reference",
                table: "people");

            migrationBuilder.DropColumn(
                name: "SourceId",
                table: "people");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "people");

            migrationBuilder.DropColumn(
                name: "Reference",
                table: "parties");

            migrationBuilder.DropColumn(
                name: "SourceId",
                table: "parties");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "parties");
        }
    }
}
