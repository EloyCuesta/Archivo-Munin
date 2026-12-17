using System;
using Microsoft.EntityFrameworkCore.Migrations;
using MySql.EntityFrameworkCore.Metadata;

#nullable disable

namespace ArchivoMunin.Api.Migrations
{
    /// <inheritdoc />
    public partial class SolicitudesDeRectificacion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "rectification_requests",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    StatementId = table.Column<int>(type: "int", nullable: true),
                    PolicyId = table.Column<int>(type: "int", nullable: true),
                    EconomicConceptId = table.Column<int>(type: "int", nullable: true),
                    AssetDeclarationId = table.Column<int>(type: "int", nullable: true),
                    PersonId = table.Column<int>(type: "int", nullable: true),
                    PartyId = table.Column<int>(type: "int", nullable: true),
                    Reason = table.Column<string>(type: "varchar(2000)", maxLength: 2000, nullable: false),
                    EvidenceUrl = table.Column<string>(type: "varchar(2048)", maxLength: 2048, nullable: true),
                    Contact = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: true),
                    Status = table.Column<string>(type: "varchar(12)", maxLength: 12, nullable: false),
                    EditorialNote = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: true),
                    AppliedRevisionId = table.Column<int>(type: "int", nullable: true),
                    AppliedPolicyRevisionId = table.Column<int>(type: "int", nullable: true),
                    Version = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_rectification_requests", x => x.Id);
                    table.CheckConstraint("ck_rectification_requests_one_record", "(`StatementId` IS NOT NULL) + (`PolicyId` IS NOT NULL) + (`EconomicConceptId` IS NOT NULL) + (`AssetDeclarationId` IS NOT NULL) + (`PersonId` IS NOT NULL) + (`PartyId` IS NOT NULL) = 1");
                    table.CheckConstraint("ck_rectification_requests_resolution", "(`Status` IN ('Received','InReview') AND `EditorialNote` IS NULL AND `AppliedRevisionId` IS NULL AND `AppliedPolicyRevisionId` IS NULL)\nOR (`Status` = 'Accepted' AND `EditorialNote` IS NOT NULL AND `Contact` IS NULL\n    AND (`AppliedRevisionId` IS NOT NULL) + (`AppliedPolicyRevisionId` IS NOT NULL) = 1)\nOR (`Status` = 'Rejected' AND `EditorialNote` IS NOT NULL AND `Contact` IS NULL\n    AND `AppliedRevisionId` IS NULL AND `AppliedPolicyRevisionId` IS NULL)");
                    table.CheckConstraint("ck_rectification_requests_status", "`Status` IN ('Received','InReview','Accepted','Rejected')");
                    table.ForeignKey(
                        name: "FK_rectification_requests_asset_declarations_AssetDeclarationId",
                        column: x => x.AssetDeclarationId,
                        principalTable: "asset_declarations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_rectification_requests_economic_concepts_EconomicConceptId",
                        column: x => x.EconomicConceptId,
                        principalTable: "economic_concepts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_rectification_requests_parties_PartyId",
                        column: x => x.PartyId,
                        principalTable: "parties",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_rectification_requests_people_PersonId",
                        column: x => x.PersonId,
                        principalTable: "people",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_rectification_requests_policies_PolicyId",
                        column: x => x.PolicyId,
                        principalTable: "policies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_rectification_requests_policy_revisions_AppliedPolicyRevisio~",
                        column: x => x.AppliedPolicyRevisionId,
                        principalTable: "policy_revisions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_rectification_requests_revisions_AppliedRevisionId",
                        column: x => x.AppliedRevisionId,
                        principalTable: "revisions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_rectification_requests_statements_StatementId",
                        column: x => x.StatementId,
                        principalTable: "statements",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "rectification_events",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    RectificationRequestId = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "varchar(12)", maxLength: 12, nullable: false),
                    AccountId = table.Column<int>(type: "int", nullable: true),
                    Note = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_rectification_events", x => x.Id);
                    table.CheckConstraint("ck_rectification_events_status", "`Status` IN ('Received','InReview','Accepted','Rejected')");
                    table.ForeignKey(
                        name: "FK_rectification_events_accounts_AccountId",
                        column: x => x.AccountId,
                        principalTable: "accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_rectification_events_rectification_requests_RectificationReq~",
                        column: x => x.RectificationRequestId,
                        principalTable: "rectification_requests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_rectification_events_AccountId",
                table: "rectification_events",
                column: "AccountId");

            migrationBuilder.CreateIndex(
                name: "IX_rectification_events_RectificationRequestId",
                table: "rectification_events",
                column: "RectificationRequestId");

            migrationBuilder.CreateIndex(
                name: "IX_rectification_requests_AppliedPolicyRevisionId",
                table: "rectification_requests",
                column: "AppliedPolicyRevisionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_rectification_requests_AppliedRevisionId",
                table: "rectification_requests",
                column: "AppliedRevisionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_rectification_requests_AssetDeclarationId",
                table: "rectification_requests",
                column: "AssetDeclarationId");

            migrationBuilder.CreateIndex(
                name: "IX_rectification_requests_EconomicConceptId",
                table: "rectification_requests",
                column: "EconomicConceptId");

            migrationBuilder.CreateIndex(
                name: "IX_rectification_requests_PartyId",
                table: "rectification_requests",
                column: "PartyId");

            migrationBuilder.CreateIndex(
                name: "IX_rectification_requests_PersonId",
                table: "rectification_requests",
                column: "PersonId");

            migrationBuilder.CreateIndex(
                name: "IX_rectification_requests_PolicyId",
                table: "rectification_requests",
                column: "PolicyId");

            migrationBuilder.CreateIndex(
                name: "IX_rectification_requests_StatementId",
                table: "rectification_requests",
                column: "StatementId");

            migrationBuilder.CreateIndex(
                name: "IX_rectification_requests_Status",
                table: "rectification_requests",
                column: "Status");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "rectification_events");

            migrationBuilder.DropTable(
                name: "rectification_requests");
        }
    }
}
