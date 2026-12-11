using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BrightPAS.Modules.Beds.Migrations
{
    /// <inheritdoc />
    public partial class InitialBeds : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "beds");

            migrationBuilder.CreateTable(
                name: "Settings",
                schema: "beds",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    NextNumber = table.Column<int>(type: "int", nullable: false),
                    RequestWaitHours = table.Column<int>(type: "int", nullable: false),
                    OccupancyWarnPercent = table.Column<int>(type: "int", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Settings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Wards",
                schema: "beds",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    SiteId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Specialty = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Wards", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Beds",
                schema: "beds",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WardId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Features = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    State = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ClosedReason = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    StateSince = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Beds", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Beds_Wards_WardId",
                        column: x => x.WardId,
                        principalSchema: "beds",
                        principalTable: "Wards",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Admissions",
                schema: "beds",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Number = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Source = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    EdAttendanceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Specialty = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Consultant = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Needs = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    RequestedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RequestedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    WardId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    BedId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    AdmittedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    AdmittedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ExpectedDischarge = table.Column<DateOnly>(type: "date", nullable: true),
                    DischargedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DischargedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Destination = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    DischargeNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CancelReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Admissions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Admissions_Beds_BedId",
                        column: x => x.BedId,
                        principalSchema: "beds",
                        principalTable: "Beds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Admissions_Wards_WardId",
                        column: x => x.WardId,
                        principalSchema: "beds",
                        principalTable: "Wards",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Moves",
                schema: "beds",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AdmissionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FromBedId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ToBedId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    At = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    By = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Moves", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Moves_Admissions_AdmissionId",
                        column: x => x.AdmissionId,
                        principalSchema: "beds",
                        principalTable: "Admissions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Moves_Beds_FromBedId",
                        column: x => x.FromBedId,
                        principalSchema: "beds",
                        principalTable: "Beds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Moves_Beds_ToBedId",
                        column: x => x.ToBedId,
                        principalSchema: "beds",
                        principalTable: "Beds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                schema: "beds",
                table: "Settings",
                columns: new[] { "Id", "NextNumber", "OccupancyWarnPercent", "RequestWaitHours", "UpdatedAt", "UpdatedBy" },
                values: new object[] { 1, 1, 85, 4, null, null });

            migrationBuilder.CreateIndex(
                name: "IX_Admissions_AdmittedAt",
                schema: "beds",
                table: "Admissions",
                column: "AdmittedAt");

            migrationBuilder.CreateIndex(
                name: "IX_Admissions_BedId",
                schema: "beds",
                table: "Admissions",
                column: "BedId");

            migrationBuilder.CreateIndex(
                name: "IX_Admissions_DischargedAt",
                schema: "beds",
                table: "Admissions",
                column: "DischargedAt");

            migrationBuilder.CreateIndex(
                name: "IX_Admissions_EdAttendanceId",
                schema: "beds",
                table: "Admissions",
                column: "EdAttendanceId");

            migrationBuilder.CreateIndex(
                name: "IX_Admissions_Number",
                schema: "beds",
                table: "Admissions",
                column: "Number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Admissions_PatientId",
                schema: "beds",
                table: "Admissions",
                column: "PatientId");

            migrationBuilder.CreateIndex(
                name: "IX_Admissions_Status_RequestedAt",
                schema: "beds",
                table: "Admissions",
                columns: new[] { "Status", "RequestedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Admissions_WardId",
                schema: "beds",
                table: "Admissions",
                column: "WardId");

            migrationBuilder.CreateIndex(
                name: "IX_Beds_WardId_Code",
                schema: "beds",
                table: "Beds",
                columns: new[] { "WardId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Moves_AdmissionId",
                schema: "beds",
                table: "Moves",
                column: "AdmissionId");

            migrationBuilder.CreateIndex(
                name: "IX_Moves_FromBedId",
                schema: "beds",
                table: "Moves",
                column: "FromBedId");

            migrationBuilder.CreateIndex(
                name: "IX_Moves_ToBedId",
                schema: "beds",
                table: "Moves",
                column: "ToBedId");

            migrationBuilder.CreateIndex(
                name: "IX_Wards_Code",
                schema: "beds",
                table: "Wards",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Wards_SiteId",
                schema: "beds",
                table: "Wards",
                column: "SiteId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Moves",
                schema: "beds");

            migrationBuilder.DropTable(
                name: "Settings",
                schema: "beds");

            migrationBuilder.DropTable(
                name: "Admissions",
                schema: "beds");

            migrationBuilder.DropTable(
                name: "Beds",
                schema: "beds");

            migrationBuilder.DropTable(
                name: "Wards",
                schema: "beds");
        }
    }
}
