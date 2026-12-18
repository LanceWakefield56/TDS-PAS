using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BrightPAS.Modules.LabRequests.Migrations.Sbk
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "sbk");

            migrationBuilder.CreateTable(
                name: "Bookings",
                schema: "sbk",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AppointmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Via = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    By = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    At = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Bookings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Offers",
                schema: "sbk",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EntryId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Slot = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    SessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Time = table.Column<TimeOnly>(type: "time", nullable: true),
                    At = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    By = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Outcome = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    AppointmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Offers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "OnlineClinics",
                schema: "sbk",
                columns: table => new
                {
                    ClinicId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ForPatients = table.Column<bool>(type: "bit", nullable: false),
                    ForRooms = table.Column<bool>(type: "bit", nullable: false),
                    NewPatients = table.Column<bool>(type: "bit", nullable: false),
                    DaysAhead = table.Column<int>(type: "int", nullable: false),
                    MinNoticeHours = table.Column<int>(type: "int", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OnlineClinics", x => x.ClinicId);
                });

            migrationBuilder.CreateTable(
                name: "Settings",
                schema: "sbk",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    PatientsOn = table.Column<bool>(type: "bit", nullable: false),
                    RoomsOn = table.Column<bool>(type: "bit", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Settings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ShortNotice",
                schema: "sbk",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    ClinicId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Surgeon = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Procedure = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Minutes = table.Column<int>(type: "int", nullable: false),
                    NoticeHours = table.Column<int>(type: "int", nullable: false),
                    Days = table.Column<string>(type: "nvarchar(7)", maxLength: 7, nullable: false),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    AddedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    AddedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    LastOfferAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ShortNotice", x => x.Id);
                });

            migrationBuilder.InsertData(
                schema: "sbk",
                table: "Settings",
                columns: new[] { "Id", "PatientsOn", "RoomsOn", "UpdatedAt", "UpdatedBy" },
                values: new object[] { 1, false, false, null, null });

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_At",
                schema: "sbk",
                table: "Bookings",
                column: "At");

            migrationBuilder.CreateIndex(
                name: "IX_Offers_EntryId",
                schema: "sbk",
                table: "Offers",
                column: "EntryId");

            migrationBuilder.CreateIndex(
                name: "IX_ShortNotice_PatientId",
                schema: "sbk",
                table: "ShortNotice",
                column: "PatientId");

            migrationBuilder.CreateIndex(
                name: "IX_ShortNotice_Status_Kind",
                schema: "sbk",
                table: "ShortNotice",
                columns: new[] { "Status", "Kind" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Bookings",
                schema: "sbk");

            migrationBuilder.DropTable(
                name: "Offers",
                schema: "sbk");

            migrationBuilder.DropTable(
                name: "OnlineClinics",
                schema: "sbk");

            migrationBuilder.DropTable(
                name: "Settings",
                schema: "sbk");

            migrationBuilder.DropTable(
                name: "ShortNotice",
                schema: "sbk");
        }
    }
}
