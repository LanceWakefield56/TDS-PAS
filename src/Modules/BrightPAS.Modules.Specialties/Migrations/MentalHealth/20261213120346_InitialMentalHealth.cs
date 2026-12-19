using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BrightPAS.Modules.Specialties.Migrations.MentalHealth
{
    /// <inheritdoc />
    public partial class InitialMentalHealth : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "mh");

            migrationBuilder.CreateTable(
                name: "Episodes",
                schema: "mh",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StartedOn = table.Column<DateOnly>(type: "date", nullable: false),
                    Team = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    LegalStatus = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    LegalReviewDue = table.Column<DateOnly>(type: "date", nullable: true),
                    Observation = table.Column<string>(type: "nvarchar(14)", maxLength: 14, nullable: false),
                    KeyWorker = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    ClosedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CloseReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Episodes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Honos",
                schema: "mh",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EpisodeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Items = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Total = table.Column<int>(type: "int", nullable: false),
                    Stage = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    At = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    By = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Honos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Honos_Episodes_EpisodeId",
                        column: x => x.EpisodeId,
                        principalSchema: "mh",
                        principalTable: "Episodes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Leave",
                schema: "mh",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EpisodeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    From = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Until = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Conditions = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ApprovedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ReturnedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ReturnNote = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Leave", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Leave_Episodes_EpisodeId",
                        column: x => x.EpisodeId,
                        principalSchema: "mh",
                        principalTable: "Episodes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Risks",
                schema: "mh",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EpisodeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SelfHarm = table.Column<string>(type: "nvarchar(6)", maxLength: 6, nullable: false),
                    Others = table.Column<string>(type: "nvarchar(6)", maxLength: 6, nullable: false),
                    Vulnerability = table.Column<string>(type: "nvarchar(6)", maxLength: 6, nullable: false),
                    Plan = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ReviewBy = table.Column<DateOnly>(type: "date", nullable: false),
                    At = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    By = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Risks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Risks_Episodes_EpisodeId",
                        column: x => x.EpisodeId,
                        principalSchema: "mh",
                        principalTable: "Episodes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Episodes_LegalReviewDue",
                schema: "mh",
                table: "Episodes",
                column: "LegalReviewDue");

            migrationBuilder.CreateIndex(
                name: "IX_Episodes_PatientId_Status",
                schema: "mh",
                table: "Episodes",
                columns: new[] { "PatientId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_Honos_EpisodeId",
                schema: "mh",
                table: "Honos",
                column: "EpisodeId");

            migrationBuilder.CreateIndex(
                name: "IX_Leave_EpisodeId",
                schema: "mh",
                table: "Leave",
                column: "EpisodeId");

            migrationBuilder.CreateIndex(
                name: "IX_Risks_EpisodeId",
                schema: "mh",
                table: "Risks",
                column: "EpisodeId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Honos",
                schema: "mh");

            migrationBuilder.DropTable(
                name: "Leave",
                schema: "mh");

            migrationBuilder.DropTable(
                name: "Risks",
                schema: "mh");

            migrationBuilder.DropTable(
                name: "Episodes",
                schema: "mh");
        }
    }
}
