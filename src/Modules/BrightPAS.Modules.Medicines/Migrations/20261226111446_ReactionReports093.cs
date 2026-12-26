using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BrightPAS.Modules.Medicines.Migrations
{
    /// <inheritdoc />
    public partial class ReactionReports093 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ReactionReportEmail",
                schema: "meds",
                table: "Settings",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "carmreport@health.govt.nz");

            migrationBuilder.CreateTable(
                name: "ReactionCounters",
                schema: "meds",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    Next = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReactionCounters", x => x.Id);
                    table.CheckConstraint("CK_ReactionCounters_SingleRow", "[Id] = 1");
                });

            migrationBuilder.CreateTable(
                name: "ReactionReports",
                schema: "meds",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Number = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Reaction = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    StartedOn = table.Column<DateOnly>(type: "date", nullable: false),
                    StoppedOn = table.Column<DateOnly>(type: "date", nullable: true),
                    Outcome = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    Seriousness = table.Column<int>(type: "int", nullable: false),
                    SeriousOther = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Pregnant = table.Column<bool>(type: "bit", nullable: true),
                    LastPeriodOn = table.Column<DateOnly>(type: "date", nullable: true),
                    WeightKg = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: true),
                    HeightCm = table.Column<int>(type: "int", nullable: true),
                    OtherInformation = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    IncludeNhi = table.Column<bool>(type: "bit", nullable: false),
                    ReporterName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    ReporterProfession = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    ReporterPhone = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    ReporterEmail = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    MedsafeReference = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    AlertId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ClosedReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    ChangedSinceSent = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReactionReports", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ReactionMedicines",
                schema: "meds",
                columns: table => new
                {
                    ReportId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Sequence = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    IsVaccine = table.Column<bool>(type: "bit", nullable: false),
                    Role = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false),
                    Batch = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    Dose = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Route = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    StartedOn = table.Column<DateOnly>(type: "date", nullable: true),
                    StoppedOn = table.Column<DateOnly>(type: "date", nullable: true),
                    Indication = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReactionMedicines", x => new { x.ReportId, x.Sequence });
                    table.ForeignKey(
                        name: "FK_ReactionMedicines_ReactionReports_ReportId",
                        column: x => x.ReportId,
                        principalSchema: "meds",
                        principalTable: "ReactionReports",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ReactionSends",
                schema: "meds",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReportId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SentAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    SentBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Method = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Recipient = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    FollowUp = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReactionSends", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ReactionSends_ReactionReports_ReportId",
                        column: x => x.ReportId,
                        principalSchema: "meds",
                        principalTable: "ReactionReports",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                schema: "meds",
                table: "ReactionCounters",
                columns: new[] { "Id", "Next" },
                values: new object[] { 1, 1 });

            migrationBuilder.UpdateData(
                schema: "meds",
                table: "Settings",
                keyColumn: "Id",
                keyValue: 1,
                column: "ReactionReportEmail",
                value: "carmreport@health.govt.nz");

            migrationBuilder.CreateIndex(
                name: "IX_ReactionReports_AlertId",
                schema: "meds",
                table: "ReactionReports",
                column: "AlertId");

            migrationBuilder.CreateIndex(
                name: "IX_ReactionReports_Number",
                schema: "meds",
                table: "ReactionReports",
                column: "Number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ReactionReports_PatientId_CreatedAt",
                schema: "meds",
                table: "ReactionReports",
                columns: new[] { "PatientId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ReactionReports_Status_ChangedSinceSent",
                schema: "meds",
                table: "ReactionReports",
                columns: new[] { "Status", "ChangedSinceSent" });

            migrationBuilder.CreateIndex(
                name: "IX_ReactionSends_ReportId_SentAt",
                schema: "meds",
                table: "ReactionSends",
                columns: new[] { "ReportId", "SentAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ReactionCounters",
                schema: "meds");

            migrationBuilder.DropTable(
                name: "ReactionMedicines",
                schema: "meds");

            migrationBuilder.DropTable(
                name: "ReactionSends",
                schema: "meds");

            migrationBuilder.DropTable(
                name: "ReactionReports",
                schema: "meds");

            migrationBuilder.DropColumn(
                name: "ReactionReportEmail",
                schema: "meds",
                table: "Settings");
        }
    }
}
