using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BrightPAS.Modules.Ed.Migrations
{
    /// <inheritdoc />
    public partial class InitialEd : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "ed");

            migrationBuilder.CreateTable(
                name: "Attendances",
                schema: "ed",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Number = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SiteId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ArrivedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ArrivalMode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PresentingComplaint = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    TriageCategory = table.Column<int>(type: "int", nullable: true),
                    TriagedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    TriagedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    TriageNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Bay = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Clinician = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    SeenAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    SeenBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    DecisionAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ReferredTo = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Outcome = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    OutcomeNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    DepartedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DepartedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Attendances", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Settings",
                schema: "ed",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    NextNumber = table.Column<int>(type: "int", nullable: false),
                    ScaleName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    TargetMinutes = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    StayTargetHours = table.Column<int>(type: "int", nullable: false),
                    Bays = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Settings", x => x.Id);
                });

            migrationBuilder.InsertData(
                schema: "ed",
                table: "Settings",
                columns: new[] { "Id", "Bays", "NextNumber", "ScaleName", "StayTargetHours", "TargetMinutes", "UpdatedAt", "UpdatedBy" },
                values: new object[] { 1, null, 1, "Australasian Triage Scale", 6, "0,10,30,60,120", null, null });

            migrationBuilder.CreateIndex(
                name: "IX_Attendances_ArrivedAt",
                schema: "ed",
                table: "Attendances",
                column: "ArrivedAt");

            migrationBuilder.CreateIndex(
                name: "IX_Attendances_Number",
                schema: "ed",
                table: "Attendances",
                column: "Number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Attendances_PatientId",
                schema: "ed",
                table: "Attendances",
                column: "PatientId");

            migrationBuilder.CreateIndex(
                name: "IX_Attendances_SiteId",
                schema: "ed",
                table: "Attendances",
                column: "SiteId");

            migrationBuilder.CreateIndex(
                name: "IX_Attendances_Status_ArrivedAt",
                schema: "ed",
                table: "Attendances",
                columns: new[] { "Status", "ArrivedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Attendances",
                schema: "ed");

            migrationBuilder.DropTable(
                name: "Settings",
                schema: "ed");
        }
    }
}
