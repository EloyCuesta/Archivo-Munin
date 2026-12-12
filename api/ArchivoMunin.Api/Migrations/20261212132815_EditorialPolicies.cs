using System;
using Microsoft.EntityFrameworkCore.Migrations;
using MySql.EntityFrameworkCore.Metadata;

#nullable disable

namespace ArchivoMunin.Api.Migrations
{
    /// <inheritdoc />
    public partial class EditorialPolicies : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "policies",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    TopicId = table.Column<int>(type: "int", nullable: false),
                    StartsOn = table.Column<DateTime>(type: "date", nullable: false),
                    EndsOn = table.Column<DateTime>(type: "date", nullable: false),
                    Summary = table.Column<string>(type: "varchar(1200)", maxLength: 1200, nullable: false),
                    Status = table.Column<string>(type: "varchar(16)", maxLength: 16, nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    PartyId = table.Column<int>(type: "int", nullable: true),
                    ProgrammeId = table.Column<int>(type: "int", nullable: true),
                    Reference = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: true),
                    ElectionOn = table.Column<DateTime>(type: "date", nullable: true),
                    StatementId = table.Column<int>(type: "int", nullable: true),
                    StatementVersion = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    VoteId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_policies", x => x.Id);
                    table.CheckConstraint("ck_policy_dates", "`StartsOn` <= `EndsOn`");
                    table.CheckConstraint("ck_policy_evidence", "((ProgrammeId IS NOT NULL) + (StatementId IS NOT NULL) + (VoteId IS NOT NULL)) = 1\nAND (PartyId IS NULL) = (ProgrammeId IS NULL)\nAND (StatementId IS NULL) = (StatementVersion IS NULL)\nAND (ProgrammeId IS NULL OR (ElectionOn IS NOT NULL AND ElectionOn BETWEEN StartsOn AND EndsOn AND `Reference` IS NOT NULL))");
                    table.ForeignKey(
                        name: "FK_policies_individual_votes_VoteId",
                        column: x => x.VoteId,
                        principalTable: "individual_votes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_policies_parties_PartyId",
                        column: x => x.PartyId,
                        principalTable: "parties",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_policies_sources_ProgrammeId",
                        column: x => x.ProgrammeId,
                        principalTable: "sources",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_policies_statements_StatementId",
                        column: x => x.StatementId,
                        principalTable: "statements",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_policies_topics_TopicId",
                        column: x => x.TopicId,
                        principalTable: "topics",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "policy_revisions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    PolicyId = table.Column<int>(type: "int", nullable: false),
                    AccountId = table.Column<int>(type: "int", nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    Summary = table.Column<string>(type: "varchar(1200)", maxLength: 1200, nullable: false),
                    Reason = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: false),
                    Status = table.Column<string>(type: "varchar(16)", maxLength: 16, nullable: false),
                    ChangedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_policy_revisions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_policy_revisions_accounts_AccountId",
                        column: x => x.AccountId,
                        principalTable: "accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_policy_revisions_policies_PolicyId",
                        column: x => x.PolicyId,
                        principalTable: "policies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_policies_PartyId",
                table: "policies",
                column: "PartyId");

            migrationBuilder.CreateIndex(
                name: "IX_policies_ProgrammeId",
                table: "policies",
                column: "ProgrammeId");

            migrationBuilder.CreateIndex(
                name: "IX_policies_StatementId",
                table: "policies",
                column: "StatementId");

            migrationBuilder.CreateIndex(
                name: "IX_policies_TopicId",
                table: "policies",
                column: "TopicId");

            migrationBuilder.CreateIndex(
                name: "IX_policies_VoteId",
                table: "policies",
                column: "VoteId");

            migrationBuilder.CreateIndex(
                name: "IX_policy_revisions_AccountId",
                table: "policy_revisions",
                column: "AccountId");

            migrationBuilder.CreateIndex(
                name: "IX_policy_revisions_PolicyId_Version",
                table: "policy_revisions",
                columns: new[] { "PolicyId", "Version" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "policy_revisions");

            migrationBuilder.DropTable(
                name: "policies");
        }
    }
}
