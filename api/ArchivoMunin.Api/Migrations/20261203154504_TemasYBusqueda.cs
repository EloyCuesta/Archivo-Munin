using System;
using Microsoft.EntityFrameworkCore.Migrations;
using MySql.EntityFrameworkCore.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace ArchivoMunin.Api.Migrations
{
    /// <inheritdoc />
    public partial class TemasYBusqueda : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // La intercalación española distingue la ñ («año» no es «ano») y la hereda el índice de
            // texto completo. El proveedor no escribe el COLLATE al cambiar una columna: va a mano.
            migrationBuilder.Sql(
                "ALTER TABLE `statements` MODIFY `Text` text CHARACTER SET utf8mb4 COLLATE utf8mb4_es_0900_ai_ci NOT NULL;");

            migrationBuilder.CreateTable(
                name: "topics",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    Slug = table.Column<string>(type: "varchar(120)", maxLength: 120, nullable: false),
                    Name = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_topics", x => x.Id);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "statement_topics",
                columns: table => new
                {
                    StatementId = table.Column<int>(type: "int", nullable: false),
                    TopicId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_statement_topics", x => new { x.StatementId, x.TopicId });
                    table.ForeignKey(
                        name: "FK_statement_topics_statements_StatementId",
                        column: x => x.StatementId,
                        principalTable: "statements",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_statement_topics_topics_TopicId",
                        column: x => x.TopicId,
                        principalTable: "topics",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.InsertData(
                table: "topics",
                columns: new[] { "Id", "CreatedAt", "Name", "Slug", "UpdatedAt" },
                values: new object[,]
                {
                    { 1, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Utc), "Vivienda", "vivienda", new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 2, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Utc), "Sanidad", "sanidad", new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 3, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Utc), "Impuestos", "impuestos", new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Utc) }
                });

            // MySql.EntityFrameworkCore genera un CREATE INDEX normal aunque el índice sea de
            // texto completo, y MySQL no lo acepta sobre una columna text: se escribe a mano.
            migrationBuilder.Sql("CREATE FULLTEXT INDEX `IX_statements_Text` ON `statements` (`Text`);");

            migrationBuilder.CreateIndex(
                name: "IX_statement_topics_TopicId",
                table: "statement_topics",
                column: "TopicId");

            migrationBuilder.CreateIndex(
                name: "IX_topics_Name",
                table: "topics",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_topics_Slug",
                table: "topics",
                column: "Slug",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "statement_topics");

            migrationBuilder.DropTable(
                name: "topics");

            migrationBuilder.DropIndex(
                name: "IX_statements_Text",
                table: "statements");

            migrationBuilder.Sql(
                "ALTER TABLE `statements` MODIFY `Text` text CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci NOT NULL;");
        }
    }
}
