using System;
using Microsoft.EntityFrameworkCore.Migrations;
using MySql.EntityFrameworkCore.Metadata;

#nullable disable

namespace ArchivoMunin.Api.Migrations
{
    /// <inheritdoc />
    public partial class Cargos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "institutions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    Slug = table.Column<string>(type: "varchar(120)", maxLength: 120, nullable: false),
                    Name = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false),
                    ShortName = table.Column<string>(type: "varchar(40)", maxLength: 40, nullable: true),
                    IsDemo = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_institutions", x => x.Id);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "legislatures",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    InstitutionId = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    StartsOn = table.Column<DateTime>(type: "date", nullable: false),
                    EndsOn = table.Column<DateTime>(type: "date", nullable: true),
                    IsDemo = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_legislatures", x => x.Id);
                    table.CheckConstraint("ck_legislatures_dates", "`EndsOn` IS NULL OR `StartsOn` IS NULL OR `EndsOn` >= `StartsOn`");
                    table.ForeignKey(
                        name: "FK_legislatures_institutions_InstitutionId",
                        column: x => x.InstitutionId,
                        principalTable: "institutions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "parliamentary_groups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    LegislatureId = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false),
                    ShortName = table.Column<string>(type: "varchar(40)", maxLength: 40, nullable: true),
                    IsDemo = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_parliamentary_groups", x => x.Id);
                    table.ForeignKey(
                        name: "FK_parliamentary_groups_legislatures_LegislatureId",
                        column: x => x.LegislatureId,
                        principalTable: "legislatures",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "positions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    PersonId = table.Column<int>(type: "int", nullable: false),
                    LegislatureId = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "varchar(120)", maxLength: 120, nullable: false),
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
                    table.PrimaryKey("PK_positions", x => x.Id);
                    table.CheckConstraint("ck_positions_dates", "`EndsOn` IS NULL OR `StartsOn` IS NULL OR `EndsOn` >= `StartsOn`");
                    table.ForeignKey(
                        name: "FK_positions_legislatures_LegislatureId",
                        column: x => x.LegislatureId,
                        principalTable: "legislatures",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_positions_people_PersonId",
                        column: x => x.PersonId,
                        principalTable: "people",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_positions_sources_SourceId",
                        column: x => x.SourceId,
                        principalTable: "sources",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "memberships",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    PersonId = table.Column<int>(type: "int", nullable: false),
                    PartyId = table.Column<int>(type: "int", nullable: true),
                    ParliamentaryGroupId = table.Column<int>(type: "int", nullable: true),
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
                    table.PrimaryKey("PK_memberships", x => x.Id);
                    table.CheckConstraint("ck_memberships_dates", "`EndsOn` IS NULL OR `StartsOn` IS NULL OR `EndsOn` >= `StartsOn`");
                    table.CheckConstraint("ck_memberships_party_or_group", "(`PartyId` IS NULL) <> (`ParliamentaryGroupId` IS NULL)");
                    table.ForeignKey(
                        name: "FK_memberships_parliamentary_groups_ParliamentaryGroupId",
                        column: x => x.ParliamentaryGroupId,
                        principalTable: "parliamentary_groups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_memberships_parties_PartyId",
                        column: x => x.PartyId,
                        principalTable: "parties",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_memberships_people_PersonId",
                        column: x => x.PersonId,
                        principalTable: "people",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_memberships_sources_SourceId",
                        column: x => x.SourceId,
                        principalTable: "sources",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_institutions_Slug",
                table: "institutions",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_legislatures_InstitutionId_Name",
                table: "legislatures",
                columns: new[] { "InstitutionId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_memberships_ParliamentaryGroupId",
                table: "memberships",
                column: "ParliamentaryGroupId");

            migrationBuilder.CreateIndex(
                name: "IX_memberships_PartyId",
                table: "memberships",
                column: "PartyId");

            migrationBuilder.CreateIndex(
                name: "IX_memberships_PersonId_StartsOn",
                table: "memberships",
                columns: new[] { "PersonId", "StartsOn" });

            migrationBuilder.CreateIndex(
                name: "IX_memberships_SourceId",
                table: "memberships",
                column: "SourceId");

            migrationBuilder.CreateIndex(
                name: "IX_parliamentary_groups_LegislatureId_Name",
                table: "parliamentary_groups",
                columns: new[] { "LegislatureId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_positions_LegislatureId",
                table: "positions",
                column: "LegislatureId");

            migrationBuilder.CreateIndex(
                name: "IX_positions_PersonId_StartsOn",
                table: "positions",
                columns: new[] { "PersonId", "StartsOn" });

            migrationBuilder.CreateIndex(
                name: "IX_positions_SourceId",
                table: "positions",
                column: "SourceId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "memberships");

            migrationBuilder.DropTable(
                name: "positions");

            migrationBuilder.DropTable(
                name: "parliamentary_groups");

            migrationBuilder.DropTable(
                name: "legislatures");

            migrationBuilder.DropTable(
                name: "institutions");
        }
    }
}
