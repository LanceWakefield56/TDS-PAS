using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BrightPAS.Modules.Medicine.Migrations.Cardiology
{
    /// <inheritdoc />
    public partial class InitialCardiology : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "card");

            migrationBuilder.CreateTable(
                name: "Devices",
                schema: "card",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Maker = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    Model = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    Serial = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Implanted = table.Column<DateOnly>(type: "date", nullable: false),
                    MriConditional = table.Column<bool>(type: "bit", nullable: false),
                    CheckMonths = table.Column<int>(type: "int", nullable: false),
                    LastCheck = table.Column<DateOnly>(type: "date", nullable: true),
                    NextCheck = table.Column<DateOnly>(type: "date", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Devices", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Procedures",
                schema: "card",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    Rhythm = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    Lvef = table.Column<int>(type: "int", nullable: true),
                    Findings = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Operator = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Warnings = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    At = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    By = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Procedures", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Scores",
                schema: "card",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Answers = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Score = table.Column<int>(type: "int", nullable: false),
                    Advice = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    At = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    By = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Scores", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Devices_IsActive_NextCheck",
                schema: "card",
                table: "Devices",
                columns: new[] { "IsActive", "NextCheck" });

            migrationBuilder.CreateIndex(
                name: "IX_Devices_PatientId",
                schema: "card",
                table: "Devices",
                column: "PatientId");

            migrationBuilder.CreateIndex(
                name: "IX_Devices_Serial",
                schema: "card",
                table: "Devices",
                column: "Serial");

            migrationBuilder.CreateIndex(
                name: "IX_Procedures_Date",
                schema: "card",
                table: "Procedures",
                column: "Date");

            migrationBuilder.CreateIndex(
                name: "IX_Procedures_PatientId_Date",
                schema: "card",
                table: "Procedures",
                columns: new[] { "PatientId", "Date" });

            migrationBuilder.CreateIndex(
                name: "IX_Scores_PatientId_At",
                schema: "card",
                table: "Scores",
                columns: new[] { "PatientId", "At" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Devices",
                schema: "card");

            migrationBuilder.DropTable(
                name: "Procedures",
                schema: "card");

            migrationBuilder.DropTable(
                name: "Scores",
                schema: "card");
        }
    }
}
