using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BrightPAS.Modules.AgedCare.Migrations.Rehab
{
    /// <inheritdoc />
    public partial class InitialRehab : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "reh");

            migrationBuilder.CreateTable(
                name: "Counter",
                schema: "reh",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    Next = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Counter", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Episodes",
                schema: "reh",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Number = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Setting = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Condition = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Diagnosis = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    OnsetOn = table.Column<DateOnly>(type: "date", nullable: true),
                    ReferredOn = table.Column<DateOnly>(type: "date", nullable: true),
                    StartedOn = table.Column<DateOnly>(type: "date", nullable: false),
                    PlannedEnd = table.Column<DateOnly>(type: "date", nullable: true),
                    LeadClinician = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Funder = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    FunderReference = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    LivedBefore = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    WeeklyMinutes = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    EndedOn = table.Column<DateOnly>(type: "date", nullable: true),
                    WentTo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    EndSummary = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Episodes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Settings",
                schema: "reh",
                columns: table => new
                {
                    Key = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    Value = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Settings", x => x.Key);
                });

            migrationBuilder.CreateTable(
                name: "Goals",
                schema: "reh",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EpisodeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Area = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    OwnWords = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Goal = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    TargetOn = table.Column<DateOnly>(type: "date", nullable: false),
                    Lead = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Importance = table.Column<int>(type: "int", nullable: false),
                    Difficulty = table.Column<int>(type: "int", nullable: false),
                    Baseline = table.Column<int>(type: "int", nullable: false),
                    Current = table.Column<int>(type: "int", nullable: true),
                    ScoredOn = table.Column<DateOnly>(type: "date", nullable: true),
                    Stopped = table.Column<bool>(type: "bit", nullable: false),
                    StopReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Goals", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Goals_Episodes_EpisodeId",
                        column: x => x.EpisodeId,
                        principalSchema: "reh",
                        principalTable: "Episodes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Measures",
                schema: "reh",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EpisodeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Point = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    On = table.Column<DateOnly>(type: "date", nullable: false),
                    Value = table.Column<decimal>(type: "decimal(8,2)", precision: 8, scale: 2, nullable: false),
                    Assessor = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    RecordedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RecordedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Measures", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Measures_Episodes_EpisodeId",
                        column: x => x.EpisodeId,
                        principalSchema: "reh",
                        principalTable: "Episodes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Meetings",
                schema: "reh",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EpisodeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    On = table.Column<DateOnly>(type: "date", nullable: false),
                    WithFamily = table.Column<bool>(type: "bit", nullable: false),
                    Present = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    NextOn = table.Column<DateOnly>(type: "date", nullable: true),
                    RecordedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RecordedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Meetings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Meetings_Episodes_EpisodeId",
                        column: x => x.EpisodeId,
                        principalSchema: "reh",
                        principalTable: "Episodes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Sessions",
                schema: "reh",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EpisodeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    On = table.Column<DateOnly>(type: "date", nullable: false),
                    Discipline = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Minutes = table.Column<int>(type: "int", nullable: false),
                    Outcome = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Note = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    RecordedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RecordedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Sessions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Sessions_Episodes_EpisodeId",
                        column: x => x.EpisodeId,
                        principalSchema: "reh",
                        principalTable: "Episodes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "GoalScores",
                schema: "reh",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    GoalId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    On = table.Column<DateOnly>(type: "date", nullable: false),
                    Score = table.Column<int>(type: "int", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ScoredBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GoalScores", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GoalScores_Goals_GoalId",
                        column: x => x.GoalId,
                        principalSchema: "reh",
                        principalTable: "Goals",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                schema: "reh",
                table: "Counter",
                columns: new[] { "Id", "Next" },
                values: new object[] { 1, 1 });

            migrationBuilder.CreateIndex(
                name: "IX_Episodes_Number",
                schema: "reh",
                table: "Episodes",
                column: "Number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Episodes_PatientId",
                schema: "reh",
                table: "Episodes",
                column: "PatientId");

            migrationBuilder.CreateIndex(
                name: "IX_Episodes_Status_EndedOn",
                schema: "reh",
                table: "Episodes",
                columns: new[] { "Status", "EndedOn" });

            migrationBuilder.CreateIndex(
                name: "IX_Goals_EpisodeId",
                schema: "reh",
                table: "Goals",
                column: "EpisodeId");

            migrationBuilder.CreateIndex(
                name: "IX_GoalScores_GoalId_On",
                schema: "reh",
                table: "GoalScores",
                columns: new[] { "GoalId", "On" });

            migrationBuilder.CreateIndex(
                name: "IX_Measures_EpisodeId_Kind_On",
                schema: "reh",
                table: "Measures",
                columns: new[] { "EpisodeId", "Kind", "On" });

            migrationBuilder.CreateIndex(
                name: "IX_Meetings_EpisodeId_On",
                schema: "reh",
                table: "Meetings",
                columns: new[] { "EpisodeId", "On" });

            migrationBuilder.CreateIndex(
                name: "IX_Sessions_EpisodeId_On",
                schema: "reh",
                table: "Sessions",
                columns: new[] { "EpisodeId", "On" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Counter",
                schema: "reh");

            migrationBuilder.DropTable(
                name: "GoalScores",
                schema: "reh");

            migrationBuilder.DropTable(
                name: "Measures",
                schema: "reh");

            migrationBuilder.DropTable(
                name: "Meetings",
                schema: "reh");

            migrationBuilder.DropTable(
                name: "Sessions",
                schema: "reh");

            migrationBuilder.DropTable(
                name: "Settings",
                schema: "reh");

            migrationBuilder.DropTable(
                name: "Goals",
                schema: "reh");

            migrationBuilder.DropTable(
                name: "Episodes",
                schema: "reh");
        }
    }
}
