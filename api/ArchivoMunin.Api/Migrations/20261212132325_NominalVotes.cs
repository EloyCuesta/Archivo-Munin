using System;
using Microsoft.EntityFrameworkCore.Migrations;
using MySql.EntityFrameworkCore.Metadata;

#nullable disable

namespace ArchivoMunin.Api.Migrations
{
    /// <inheritdoc />
    public partial class NominalVotes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "votings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    Slug = table.Column<string>(type: "varchar(120)", maxLength: 120, nullable: false),
                    File = table.Column<string>(type: "varchar(40)", maxLength: 40, nullable: false),
                    Proposal = table.Column<string>(type: "varchar(1000)", maxLength: 1000, nullable: false),
                    Reference = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false),
                    VotedOn = table.Column<DateTime>(type: "date", nullable: false),
                    Url = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: false),
                    MotionUrl = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: false),
                    AccessedOn = table.Column<DateTime>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_votings", x => x.Id);
                    table.CheckConstraint("ck_vote_date", "`VotedOn` <= `AccessedOn`");
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "individual_votes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    VotingId = table.Column<int>(type: "int", nullable: false),
                    PositionId = table.Column<int>(type: "int", nullable: false),
                    Seat = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false),
                    Result = table.Column<string>(type: "varchar(12)", maxLength: 12, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_individual_votes", x => x.Id);
                    table.CheckConstraint("ck_vote_result", "`Result` IN ('Yes','No','Abstain','Absent')");
                    table.ForeignKey(
                        name: "FK_individual_votes_positions_PositionId",
                        column: x => x.PositionId,
                        principalTable: "positions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_individual_votes_votings_VotingId",
                        column: x => x.VotingId,
                        principalTable: "votings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_individual_votes_PositionId",
                table: "individual_votes",
                column: "PositionId");

            migrationBuilder.CreateIndex(
                name: "IX_individual_votes_VotingId_PositionId",
                table: "individual_votes",
                columns: new[] { "VotingId", "PositionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_votings_Slug",
                table: "votings",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_votings_Url",
                table: "votings",
                column: "Url",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "individual_votes");

            migrationBuilder.DropTable(
                name: "votings");
        }
    }
}
