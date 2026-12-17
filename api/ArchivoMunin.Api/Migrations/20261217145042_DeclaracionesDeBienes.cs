using System;
using Microsoft.EntityFrameworkCore.Migrations;
using MySql.EntityFrameworkCore.Metadata;

#nullable disable

namespace ArchivoMunin.Api.Migrations
{
    /// <inheritdoc />
    public partial class DeclaracionesDeBienes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "asset_declarations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    PersonId = table.Column<int>(type: "int", nullable: false),
                    DeclaredOn = table.Column<DateTime>(type: "date", nullable: false),
                    Reason = table.Column<string>(type: "varchar(8)", maxLength: 8, nullable: true),
                    SourceId = table.Column<int>(type: "int", nullable: false),
                    Reference = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: true),
                    IsDemo = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    Status = table.Column<string>(type: "varchar(16)", maxLength: 16, nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_asset_declarations", x => x.Id);
                    table.CheckConstraint("ck_asset_declarations_reason", "`Reason` IS NULL OR `Reason` IN ('Start','Change','End')");
                    table.CheckConstraint("ck_asset_declarations_status", "`Status` IN ('Draft','Published','Retired')");
                    table.ForeignKey(
                        name: "FK_asset_declarations_people_PersonId",
                        column: x => x.PersonId,
                        principalTable: "people",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_asset_declarations_sources_SourceId",
                        column: x => x.SourceId,
                        principalTable: "sources",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "asset_declaration_items",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    AssetDeclarationId = table.Column<int>(type: "int", nullable: false),
                    Position = table.Column<int>(type: "int", nullable: false),
                    Category = table.Column<string>(type: "varchar(16)", maxLength: 16, nullable: false),
                    OwnershipRight = table.Column<string>(type: "varchar(16)", maxLength: 16, nullable: true),
                    SharePercent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: true),
                    ValueStatus = table.Column<string>(type: "varchar(12)", maxLength: 12, nullable: false),
                    Value = table.Column<decimal>(type: "decimal(14,2)", precision: 14, scale: 2, nullable: true),
                    Currency = table.Column<string>(type: "char(3)", fixedLength: true, maxLength: 3, nullable: true),
                    Reference = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_asset_declaration_items", x => x.Id);
                    table.CheckConstraint("ck_asset_declaration_items_category", "`Category` IN ('RealEstate','Deposits','Securities','Vehicles','Debts','Other')");
                    table.CheckConstraint("ck_asset_declaration_items_currency", "(`Value` IS NULL) = (`Currency` IS NULL) AND (`Currency` IS NULL OR REGEXP_LIKE(`Currency`, '^[A-Z]{3}$', 'c'))");
                    table.CheckConstraint("ck_asset_declaration_items_right", "`OwnershipRight` IS NULL OR `OwnershipRight` IN ('FullOwnership','BareOwnership','Usufruct','Other')");
                    table.CheckConstraint("ck_asset_declaration_items_share", "`SharePercent` IS NULL OR (`SharePercent` > 0 AND `SharePercent` <= 100)");
                    table.CheckConstraint("ck_asset_declaration_items_value", "`ValueStatus` IN ('Reported','NotStated') AND (`ValueStatus` = 'Reported') = (`Value` IS NOT NULL) AND (`Value` IS NULL OR `Value` >= 0)");
                    table.ForeignKey(
                        name: "FK_asset_declaration_items_asset_declarations_AssetDeclarationId",
                        column: x => x.AssetDeclarationId,
                        principalTable: "asset_declarations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_asset_declaration_items_AssetDeclarationId_Position",
                table: "asset_declaration_items",
                columns: new[] { "AssetDeclarationId", "Position" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_asset_declarations_PersonId_DeclaredOn",
                table: "asset_declarations",
                columns: new[] { "PersonId", "DeclaredOn" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_asset_declarations_SourceId",
                table: "asset_declarations",
                column: "SourceId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "asset_declaration_items");

            migrationBuilder.DropTable(
                name: "asset_declarations");
        }
    }
}
