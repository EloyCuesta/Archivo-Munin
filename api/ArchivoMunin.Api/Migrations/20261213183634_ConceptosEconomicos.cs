using System;
using Microsoft.EntityFrameworkCore.Migrations;
using MySql.EntityFrameworkCore.Metadata;

#nullable disable

namespace ArchivoMunin.Api.Migrations
{
    /// <inheritdoc />
    public partial class ConceptosEconomicos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "economic_concepts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    Name = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false),
                    Nature = table.Column<string>(type: "varchar(12)", maxLength: 12, nullable: false),
                    InstitutionId = table.Column<int>(type: "int", nullable: true),
                    Role = table.Column<string>(type: "varchar(120)", maxLength: 120, nullable: true),
                    PositionId = table.Column<int>(type: "int", nullable: true),
                    Amount = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: true),
                    Currency = table.Column<string>(type: "char(3)", fixedLength: true, maxLength: 3, nullable: true),
                    Unit = table.Column<string>(type: "varchar(16)", maxLength: 16, nullable: true),
                    StartsOn = table.Column<DateTime>(type: "date", nullable: true),
                    EndsOn = table.Column<DateTime>(type: "date", nullable: true),
                    SourceId = table.Column<int>(type: "int", nullable: false),
                    Reference = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: true),
                    IsDemo = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_economic_concepts", x => x.Id);
                    table.CheckConstraint("ck_economic_concepts_amount", "`Amount` IS NULL OR (`Amount` >= 0 AND `Unit` IS NOT NULL)");
                    table.CheckConstraint("ck_economic_concepts_currency", "(`Amount` IS NULL) = (`Currency` IS NULL) AND (`Currency` IS NULL OR REGEXP_LIKE(`Currency`, '^[A-Z]{3}$', 'c'))");
                    table.CheckConstraint("ck_economic_concepts_dates", "`EndsOn` IS NULL OR `StartsOn` IS NULL OR `EndsOn` >= `StartsOn`");
                    table.CheckConstraint("ck_economic_concepts_nature", "`Nature` IN ('Scale','Declared','Paid')");
                    table.CheckConstraint("ck_economic_concepts_scope", "(`Nature` = 'Scale' AND `InstitutionId` IS NOT NULL AND `Role` IS NOT NULL AND `PositionId` IS NULL)\nOR (`Nature` <> 'Scale' AND `PositionId` IS NOT NULL AND `InstitutionId` IS NULL AND `Role` IS NULL)");
                    table.CheckConstraint("ck_economic_concepts_unit", "`Unit` IS NULL OR `Unit` IN ('Monthly','Yearly','Daily','PerSession','PerKilometre','OneOff')");
                    table.ForeignKey(
                        name: "FK_economic_concepts_institutions_InstitutionId",
                        column: x => x.InstitutionId,
                        principalTable: "institutions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_economic_concepts_positions_PositionId",
                        column: x => x.PositionId,
                        principalTable: "positions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_economic_concepts_sources_SourceId",
                        column: x => x.SourceId,
                        principalTable: "sources",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_economic_concepts_InstitutionId",
                table: "economic_concepts",
                column: "InstitutionId");

            migrationBuilder.CreateIndex(
                name: "IX_economic_concepts_PositionId",
                table: "economic_concepts",
                column: "PositionId");

            migrationBuilder.CreateIndex(
                name: "IX_economic_concepts_SourceId",
                table: "economic_concepts",
                column: "SourceId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "economic_concepts");
        }
    }
}
