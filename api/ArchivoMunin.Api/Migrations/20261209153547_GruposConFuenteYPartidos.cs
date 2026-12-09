using System;
using Microsoft.EntityFrameworkCore.Migrations;
using MySql.EntityFrameworkCore.Metadata;

#nullable disable

namespace ArchivoMunin.Api.Migrations
{
    /// <inheritdoc />
    public partial class GruposConFuenteYPartidos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "EndsOn",
                table: "parliamentary_groups",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Reference",
                table: "parliamentary_groups",
                type: "varchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SourceId",
                table: "parliamentary_groups",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "StartsOn",
                table: "parliamentary_groups",
                type: "date",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "parliamentary_group_parties",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    ParliamentaryGroupId = table.Column<int>(type: "int", nullable: false),
                    PartyId = table.Column<int>(type: "int", nullable: false),
                    SourceId = table.Column<int>(type: "int", nullable: false),
                    Reference = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: true),
                    IsDemo = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_parliamentary_group_parties", x => x.Id);
                    table.ForeignKey(
                        name: "FK_parliamentary_group_parties_parliamentary_groups_Parliamenta~",
                        column: x => x.ParliamentaryGroupId,
                        principalTable: "parliamentary_groups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_parliamentary_group_parties_parties_PartyId",
                        column: x => x.PartyId,
                        principalTable: "parties",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_parliamentary_group_parties_sources_SourceId",
                        column: x => x.SourceId,
                        principalTable: "sources",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_parliamentary_groups_SourceId",
                table: "parliamentary_groups",
                column: "SourceId");

            migrationBuilder.AddCheckConstraint(
                name: "ck_parliamentary_groups_dates",
                table: "parliamentary_groups",
                sql: "`EndsOn` IS NULL OR `StartsOn` IS NULL OR `EndsOn` >= `StartsOn`");

            migrationBuilder.CreateIndex(
                name: "IX_parliamentary_group_parties_ParliamentaryGroupId_PartyId",
                table: "parliamentary_group_parties",
                columns: new[] { "ParliamentaryGroupId", "PartyId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_parliamentary_group_parties_PartyId",
                table: "parliamentary_group_parties",
                column: "PartyId");

            migrationBuilder.CreateIndex(
                name: "IX_parliamentary_group_parties_SourceId",
                table: "parliamentary_group_parties",
                column: "SourceId");

            migrationBuilder.AddForeignKey(
                name: "FK_parliamentary_groups_sources_SourceId",
                table: "parliamentary_groups",
                column: "SourceId",
                principalTable: "sources",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_parliamentary_groups_sources_SourceId",
                table: "parliamentary_groups");

            migrationBuilder.DropTable(
                name: "parliamentary_group_parties");

            migrationBuilder.DropIndex(
                name: "IX_parliamentary_groups_SourceId",
                table: "parliamentary_groups");

            migrationBuilder.DropCheckConstraint(
                name: "ck_parliamentary_groups_dates",
                table: "parliamentary_groups");

            migrationBuilder.DropColumn(
                name: "EndsOn",
                table: "parliamentary_groups");

            migrationBuilder.DropColumn(
                name: "Reference",
                table: "parliamentary_groups");

            migrationBuilder.DropColumn(
                name: "SourceId",
                table: "parliamentary_groups");

            migrationBuilder.DropColumn(
                name: "StartsOn",
                table: "parliamentary_groups");
        }
    }
}
