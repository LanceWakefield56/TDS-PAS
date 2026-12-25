using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BrightPAS.Modules.Specialties.Migrations.Maternity
{
    /// <inheritdoc />
    public partial class InitialMaternity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "mat");

            migrationBuilder.CreateTable(
                name: "Pregnancies",
                schema: "mat",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LastPeriod = table.Column<DateOnly>(type: "date", nullable: true),
                    DueDate = table.Column<DateOnly>(type: "date", nullable: false),
                    DatedByScan = table.Column<bool>(type: "bit", nullable: false),
                    Gravida = table.Column<int>(type: "int", nullable: false),
                    Parity = table.Column<int>(type: "int", nullable: false),
                    Carer = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    RiskFactors = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    EndReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Pregnancies", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Births",
                schema: "mat",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PregnancyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BornAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    GestationDays = table.Column<int>(type: "int", nullable: false),
                    Mode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    BabySex = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    WeightGrams = table.Column<int>(type: "int", nullable: false),
                    Apgar1 = table.Column<int>(type: "int", nullable: false),
                    Apgar5 = table.Column<int>(type: "int", nullable: false),
                    BloodLossMl = table.Column<int>(type: "int", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    BabyPatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Warnings = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RecordedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RecordedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Births", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Births_Pregnancies_PregnancyId",
                        column: x => x.PregnancyId,
                        principalSchema: "mat",
                        principalTable: "Pregnancies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Visits",
                schema: "mat",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PregnancyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    GestationDays = table.Column<int>(type: "int", nullable: false),
                    Systolic = table.Column<int>(type: "int", nullable: true),
                    Diastolic = table.Column<int>(type: "int", nullable: true),
                    FundalHeightCm = table.Column<int>(type: "int", nullable: true),
                    FetalHeartRate = table.Column<int>(type: "int", nullable: true),
                    UrineProtein = table.Column<int>(type: "int", nullable: true),
                    ReducedMovements = table.Column<bool>(type: "bit", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Warnings = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    At = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    By = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Visits", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Visits_Pregnancies_PregnancyId",
                        column: x => x.PregnancyId,
                        principalSchema: "mat",
                        principalTable: "Pregnancies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Births_BabyPatientId",
                schema: "mat",
                table: "Births",
                column: "BabyPatientId");

            migrationBuilder.CreateIndex(
                name: "IX_Births_BornAt",
                schema: "mat",
                table: "Births",
                column: "BornAt");

            migrationBuilder.CreateIndex(
                name: "IX_Births_PregnancyId",
                schema: "mat",
                table: "Births",
                column: "PregnancyId");

            migrationBuilder.CreateIndex(
                name: "IX_Pregnancies_DueDate",
                schema: "mat",
                table: "Pregnancies",
                column: "DueDate");

            migrationBuilder.CreateIndex(
                name: "IX_Pregnancies_PatientId_Status",
                schema: "mat",
                table: "Pregnancies",
                columns: new[] { "PatientId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_Visits_Date",
                schema: "mat",
                table: "Visits",
                column: "Date");

            migrationBuilder.CreateIndex(
                name: "IX_Visits_PregnancyId",
                schema: "mat",
                table: "Visits",
                column: "PregnancyId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Births",
                schema: "mat");

            migrationBuilder.DropTable(
                name: "Visits",
                schema: "mat");

            migrationBuilder.DropTable(
                name: "Pregnancies",
                schema: "mat");
        }
    }
}
