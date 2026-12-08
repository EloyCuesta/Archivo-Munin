using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ArchivoMunin.Api.Migrations
{
    /// <inheritdoc />
    public partial class ImportacionDelCongreso : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ElectoralList",
                table: "positions",
                type: "varchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ExternalId",
                table: "positions",
                type: "varchar(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_positions_LegislatureId_ExternalId",
                table: "positions",
                columns: new[] { "LegislatureId", "ExternalId" },
                unique: true);

            // Reordenado a mano: EF lo quitaba lo primero, y MySQL no deja quitar el índice que
            // usa la clave foránea de LegislatureId hasta que otro empieza por esa columna (error 1553).
            migrationBuilder.DropIndex(
                name: "IX_positions_LegislatureId",
                table: "positions");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Reordenado a mano, por lo mismo que en Up: primero vuelve el índice de LegislatureId.
            migrationBuilder.CreateIndex(
                name: "IX_positions_LegislatureId",
                table: "positions",
                column: "LegislatureId");

            migrationBuilder.DropIndex(
                name: "IX_positions_LegislatureId_ExternalId",
                table: "positions");

            migrationBuilder.DropColumn(
                name: "ElectoralList",
                table: "positions");

            migrationBuilder.DropColumn(
                name: "ExternalId",
                table: "positions");
        }
    }
}
