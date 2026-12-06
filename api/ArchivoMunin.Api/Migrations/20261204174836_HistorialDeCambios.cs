using System;
using Microsoft.EntityFrameworkCore.Migrations;
using MySql.EntityFrameworkCore.Metadata;

#nullable disable

namespace ArchivoMunin.Api.Migrations
{
    /// <inheritdoc />
    public partial class HistorialDeCambios : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "revisions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    StatementId = table.Column<int>(type: "int", nullable: true),
                    PersonId = table.Column<int>(type: "int", nullable: true),
                    PartyId = table.Column<int>(type: "int", nullable: true),
                    AccountId = table.Column<int>(type: "int", nullable: false),
                    Action = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false),
                    Reason = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: true),
                    Changes = table.Column<string>(type: "json", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_revisions", x => x.Id);
                    table.CheckConstraint("ck_revisions_one_record", "(`StatementId` IS NOT NULL) + (`PersonId` IS NOT NULL) + (`PartyId` IS NOT NULL) = 1");
                    table.CheckConstraint("ck_revisions_reason", "`Action` NOT IN ('Corrected', 'Retired') OR `Reason` IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_revisions_accounts_AccountId",
                        column: x => x.AccountId,
                        principalTable: "accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_revisions_parties_PartyId",
                        column: x => x.PartyId,
                        principalTable: "parties",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_revisions_people_PersonId",
                        column: x => x.PersonId,
                        principalTable: "people",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_revisions_statements_StatementId",
                        column: x => x.StatementId,
                        principalTable: "statements",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_revisions_AccountId",
                table: "revisions",
                column: "AccountId");

            migrationBuilder.CreateIndex(
                name: "IX_revisions_PartyId",
                table: "revisions",
                column: "PartyId");

            migrationBuilder.CreateIndex(
                name: "IX_revisions_PersonId",
                table: "revisions",
                column: "PersonId");

            migrationBuilder.CreateIndex(
                name: "IX_revisions_StatementId",
                table: "revisions",
                column: "StatementId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // El modelo anterior no conoce «Retired»: una cita retirada vuelve a ser un borrador,
            // que tampoco se ve en la web.
            migrationBuilder.Sql("UPDATE `statements` SET `Status` = 'Draft' WHERE `Status` = 'Retired';");

            migrationBuilder.DropTable(
                name: "revisions");
        }
    }
}
