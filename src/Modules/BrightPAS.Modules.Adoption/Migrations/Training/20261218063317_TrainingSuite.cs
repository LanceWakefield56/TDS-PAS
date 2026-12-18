using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BrightPAS.Modules.Adoption.Migrations.Training
{
    /// <inheritdoc />
    public partial class TrainingSuite : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AbilityAttempts",
                schema: "lms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    TestKey = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    TestTitle = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    StartedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    FinishedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    QuizScore = table.Column<int>(type: "int", nullable: false),
                    QuizTotal = table.Column<int>(type: "int", nullable: false),
                    TasksDone = table.Column<int>(type: "int", nullable: false),
                    TasksTotal = table.Column<int>(type: "int", nullable: false),
                    Percent = table.Column<int>(type: "int", nullable: false),
                    Passed = table.Column<bool>(type: "bit", nullable: false),
                    CertificateNo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    ValidUntil = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AbilityAttempts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Settings",
                schema: "lms",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    RetakeWaitHours = table.Column<int>(type: "int", nullable: false),
                    CertificateMonths = table.Column<int>(type: "int", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Settings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TutorialRuns",
                schema: "lms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    TutorialKey = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Mode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    StepsDone = table.Column<int>(type: "int", nullable: false),
                    StepsTotal = table.Column<int>(type: "int", nullable: false),
                    Completed = table.Column<bool>(type: "bit", nullable: false),
                    AttemptId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    At = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TutorialRuns", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AbilityAttempts_CertificateNo",
                schema: "lms",
                table: "AbilityAttempts",
                column: "CertificateNo",
                unique: true,
                filter: "[CertificateNo] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AbilityAttempts_UserName_TestKey",
                schema: "lms",
                table: "AbilityAttempts",
                columns: new[] { "UserName", "TestKey" });

            migrationBuilder.CreateIndex(
                name: "IX_TutorialRuns_AttemptId",
                schema: "lms",
                table: "TutorialRuns",
                column: "AttemptId");

            migrationBuilder.CreateIndex(
                name: "IX_TutorialRuns_UserName_TutorialKey",
                schema: "lms",
                table: "TutorialRuns",
                columns: new[] { "UserName", "TutorialKey" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AbilityAttempts",
                schema: "lms");

            migrationBuilder.DropTable(
                name: "Settings",
                schema: "lms");

            migrationBuilder.DropTable(
                name: "TutorialRuns",
                schema: "lms");
        }
    }
}
