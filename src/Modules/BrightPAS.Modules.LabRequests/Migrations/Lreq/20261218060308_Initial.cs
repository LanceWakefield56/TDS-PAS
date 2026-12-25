using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BrightPAS.Modules.LabRequests.Migrations.Lreq
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "lreq");

            migrationBuilder.CreateTable(
                name: "Copies",
                schema: "lreq",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReportId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ToName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    ToHpi = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    ToEdi = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    SentAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    FileName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Copies", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Destinations",
                schema: "lreq",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Folder = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true),
                    ReceivingApp = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    ReceivingFacility = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Destinations", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Releases",
                schema: "lreq",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReportId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReleasedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ReleasedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Note = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Releases", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Requests",
                schema: "lreq",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Number = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DestinationId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SheetId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    TestsJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Priority = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Fasting = table.Column<bool>(type: "bit", nullable: false),
                    Funding = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    AccClaim = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    InsurerRef = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    ClinicalNotes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    RequesterName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    RequesterHpi = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    CopiesJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    SentAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    SentFile = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    StandingOrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CancelReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Requests", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Settings",
                schema: "lreq",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    NextNumber = table.Column<int>(type: "int", nullable: false),
                    Facility = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    DefaultDestinationId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    MakeDaysAhead = table.Column<int>(type: "int", nullable: false),
                    CopiesFolder = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Settings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Sheets",
                schema: "lreq",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    DestinationId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ItemsJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ImportedFrom = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Sheets", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "StandingOrders",
                schema: "lreq",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    TestsJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DestinationId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    EveryDays = table.Column<int>(type: "int", nullable: false),
                    Remaining = table.Column<int>(type: "int", nullable: false),
                    NextDue = table.Column<DateOnly>(type: "date", nullable: false),
                    EndsOn = table.Column<DateOnly>(type: "date", nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RequesterName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    RequesterHpi = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    Active = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    LastMade = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StandingOrders", x => x.Id);
                });

            migrationBuilder.InsertData(
                schema: "lreq",
                table: "Settings",
                columns: new[] { "Id", "CopiesFolder", "DefaultDestinationId", "Facility", "MakeDaysAhead", "NextNumber", "UpdatedAt", "UpdatedBy" },
                values: new object[] { 1, null, null, "BRIGHTPAS", 3, 1, null, null });

            migrationBuilder.CreateIndex(
                name: "IX_Copies_ReportId_ToName",
                schema: "lreq",
                table: "Copies",
                columns: new[] { "ReportId", "ToName" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Copies_Status",
                schema: "lreq",
                table: "Copies",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_Destinations_Code",
                schema: "lreq",
                table: "Destinations",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Releases_PatientId",
                schema: "lreq",
                table: "Releases",
                column: "PatientId");

            migrationBuilder.CreateIndex(
                name: "IX_Releases_ReportId",
                schema: "lreq",
                table: "Releases",
                column: "ReportId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Requests_Number",
                schema: "lreq",
                table: "Requests",
                column: "Number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Requests_PatientId",
                schema: "lreq",
                table: "Requests",
                column: "PatientId");

            migrationBuilder.CreateIndex(
                name: "IX_Requests_Status_CreatedAt",
                schema: "lreq",
                table: "Requests",
                columns: new[] { "Status", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_StandingOrders_Active_NextDue",
                schema: "lreq",
                table: "StandingOrders",
                columns: new[] { "Active", "NextDue" });

            migrationBuilder.CreateIndex(
                name: "IX_StandingOrders_PatientId",
                schema: "lreq",
                table: "StandingOrders",
                column: "PatientId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Copies",
                schema: "lreq");

            migrationBuilder.DropTable(
                name: "Destinations",
                schema: "lreq");

            migrationBuilder.DropTable(
                name: "Releases",
                schema: "lreq");

            migrationBuilder.DropTable(
                name: "Requests",
                schema: "lreq");

            migrationBuilder.DropTable(
                name: "Settings",
                schema: "lreq");

            migrationBuilder.DropTable(
                name: "Sheets",
                schema: "lreq");

            migrationBuilder.DropTable(
                name: "StandingOrders",
                schema: "lreq");
        }
    }
}
