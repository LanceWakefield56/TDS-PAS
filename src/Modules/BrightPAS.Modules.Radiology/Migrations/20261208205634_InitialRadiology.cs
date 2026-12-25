using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BrightPAS.Modules.Radiology.Migrations
{
    /// <inheritdoc />
    public partial class InitialRadiology : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "ris");

            migrationBuilder.CreateTable(
                name: "Exams",
                schema: "ris",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Modality = table.Column<string>(type: "nvarchar(4)", maxLength: 4, nullable: false),
                    BodyPart = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    Minutes = table.Column<int>(type: "int", nullable: false),
                    UsesContrast = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Exams", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Rooms",
                schema: "ris",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Modality = table.Column<string>(type: "nvarchar(4)", maxLength: 4, nullable: false),
                    SiteId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Rooms", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Settings",
                schema: "ris",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    NextNumber = table.Column<int>(type: "int", nullable: false),
                    RequireVetting = table.Column<bool>(type: "bit", nullable: false),
                    RequirePregnancyCheck = table.Column<bool>(type: "bit", nullable: false),
                    RoutineReportHours = table.Column<int>(type: "int", nullable: false),
                    UrgentReportHours = table.Column<int>(type: "int", nullable: false),
                    StatReportHours = table.Column<int>(type: "int", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Settings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Orders",
                schema: "ris",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Number = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExamId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Priority = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Source = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ClinicalQuestion = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Referrer = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    RequestedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RequestedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    VettedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    VettedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Protocol = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RejectReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RoomId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    BookedFor = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Minutes = table.Column<int>(type: "int", nullable: true),
                    ArrivedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    PerformedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    PerformedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Dose = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: true),
                    DoseUnit = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    ContrastGiven = table.Column<bool>(type: "bit", nullable: false),
                    Pregnancy = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PerformNote = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Findings = table.Column<string>(type: "nvarchar(max)", maxLength: 8000, nullable: true),
                    Conclusion = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Critical = table.Column<bool>(type: "bit", nullable: false),
                    CriticalToldTo = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CriticalToldAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ReportedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ReportedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Addenda = table.Column<string>(type: "nvarchar(max)", maxLength: 8000, nullable: true),
                    AddendumAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CancelReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    ImagingAccession = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Orders", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Orders_Exams_ExamId",
                        column: x => x.ExamId,
                        principalSchema: "ris",
                        principalTable: "Exams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Orders_Rooms_RoomId",
                        column: x => x.RoomId,
                        principalSchema: "ris",
                        principalTable: "Rooms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                schema: "ris",
                table: "Settings",
                columns: new[] { "Id", "NextNumber", "RequirePregnancyCheck", "RequireVetting", "RoutineReportHours", "StatReportHours", "UpdatedAt", "UpdatedBy", "UrgentReportHours" },
                values: new object[] { 1, 1, true, true, 48, 1, null, null, 4 });

            migrationBuilder.CreateIndex(
                name: "IX_Exams_Code",
                schema: "ris",
                table: "Exams",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Orders_BookedFor",
                schema: "ris",
                table: "Orders",
                column: "BookedFor");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_ExamId",
                schema: "ris",
                table: "Orders",
                column: "ExamId");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_Number",
                schema: "ris",
                table: "Orders",
                column: "Number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Orders_PatientId",
                schema: "ris",
                table: "Orders",
                column: "PatientId");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_RoomId",
                schema: "ris",
                table: "Orders",
                column: "RoomId");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_Status_RequestedAt",
                schema: "ris",
                table: "Orders",
                columns: new[] { "Status", "RequestedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Rooms_Code",
                schema: "ris",
                table: "Rooms",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Rooms_SiteId",
                schema: "ris",
                table: "Rooms",
                column: "SiteId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Orders",
                schema: "ris");

            migrationBuilder.DropTable(
                name: "Settings",
                schema: "ris");

            migrationBuilder.DropTable(
                name: "Exams",
                schema: "ris");

            migrationBuilder.DropTable(
                name: "Rooms",
                schema: "ris");
        }
    }
}
