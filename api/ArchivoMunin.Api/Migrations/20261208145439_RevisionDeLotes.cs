using System;
using Microsoft.EntityFrameworkCore.Migrations;
using MySql.EntityFrameworkCore.Metadata;

#nullable disable

namespace ArchivoMunin.Api.Migrations
{
    /// <inheritdoc />
    public partial class RevisionDeLotes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "CheckedOn",
                table: "positions",
                type: "date",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "import_runs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    Action = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false),
                    Folder = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: true),
                    LegislatureNumber = table.Column<int>(type: "int", nullable: true),
                    AccessedOn = table.Column<DateTime>(type: "date", nullable: true),
                    BatchHash = table.Column<string>(type: "char(64)", nullable: true),
                    PreviewRunId = table.Column<int>(type: "int", nullable: true),
                    ExitCode = table.Column<int>(type: "int", nullable: false),
                    Error = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_import_runs", x => x.Id);
                    table.CheckConstraint("ck_import_runs_exit_code", "`ExitCode` IN (0, 1, 2)");
                    table.ForeignKey(
                        name: "FK_import_runs_import_runs_PreviewRunId",
                        column: x => x.PreviewRunId,
                        principalTable: "import_runs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "import_run_items",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    RunId = table.Column<int>(type: "int", nullable: false),
                    Origin = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false),
                    ExternalId = table.Column<string>(type: "varchar(40)", maxLength: 40, nullable: true),
                    Name = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: true),
                    Outcome = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false),
                    Detail = table.Column<string>(type: "text", nullable: true),
                    PersonId = table.Column<int>(type: "int", nullable: true),
                    Decision = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: true),
                    DecisionPersonId = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_import_run_items", x => x.Id);
                    table.CheckConstraint("ck_import_run_items_decision", "`Decision` IS NULL OR `Outcome` = 'Held'");
                    table.CheckConstraint("ck_import_run_items_decision_person", "(COALESCE(`Decision`, '') = 'SamePerson') = (`DecisionPersonId` IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_import_run_items_import_runs_RunId",
                        column: x => x.RunId,
                        principalTable: "import_runs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_import_run_items_people_DecisionPersonId",
                        column: x => x.DecisionPersonId,
                        principalTable: "people",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_import_run_items_people_PersonId",
                        column: x => x.PersonId,
                        principalTable: "people",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.AddCheckConstraint(
                name: "ck_positions_checked_imported",
                table: "positions",
                sql: "`CheckedOn` IS NULL OR `ExternalId` IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_import_run_items_DecisionPersonId",
                table: "import_run_items",
                column: "DecisionPersonId");

            migrationBuilder.CreateIndex(
                name: "IX_import_run_items_PersonId",
                table: "import_run_items",
                column: "PersonId");

            migrationBuilder.CreateIndex(
                name: "IX_import_run_items_RunId_ExternalId",
                table: "import_run_items",
                columns: new[] { "RunId", "ExternalId" });

            migrationBuilder.CreateIndex(
                name: "IX_import_runs_PreviewRunId",
                table: "import_runs",
                column: "PreviewRunId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "import_run_items");

            migrationBuilder.DropTable(
                name: "import_runs");

            migrationBuilder.DropCheckConstraint(
                name: "ck_positions_checked_imported",
                table: "positions");

            migrationBuilder.DropColumn(
                name: "CheckedOn",
                table: "positions");
        }
    }
}
