using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BrightHMS.Modules.Nursing.Migrations
{
    /// <inheritdoc />
    public partial class CareTeamAndCampuses : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "SiteId",
                schema: "nursing",
                table: "Settings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SiteId",
                schema: "nursing",
                table: "LoanItems",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SiteId",
                schema: "nursing",
                table: "Handover",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "CareServices",
                schema: "nursing",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Discipline = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Activities = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    SiteId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CareServices", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CareReferrals",
                schema: "nursing",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ServiceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BookingId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Priority = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    ReferredAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ReferredBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    AssignedTo = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ClosedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ClosedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Outcome = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CareReferrals", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CareReferrals_CareServices_ServiceId",
                        column: x => x.ServiceId,
                        principalSchema: "nursing",
                        principalTable: "CareServices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CareInterventions",
                schema: "nursing",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ServiceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReferralId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    BookingId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SiteId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    Activity = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Minutes = table.Column<int>(type: "int", nullable: false),
                    GroupSize = table.Column<int>(type: "int", nullable: false),
                    Completed = table.Column<bool>(type: "bit", nullable: false),
                    NotDoneReason = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Consumables = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    ConsumablesCost = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Clinician = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    RecordedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CareInterventions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CareInterventions_CareReferrals_ReferralId",
                        column: x => x.ReferralId,
                        principalSchema: "nursing",
                        principalTable: "CareReferrals",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CareInterventions_CareServices_ServiceId",
                        column: x => x.ServiceId,
                        principalSchema: "nursing",
                        principalTable: "CareServices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Settings_SiteId",
                schema: "nursing",
                table: "Settings",
                column: "SiteId",
                unique: true,
                filter: "[SiteId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_LoanItems_SiteId",
                schema: "nursing",
                table: "LoanItems",
                column: "SiteId");

            migrationBuilder.CreateIndex(
                name: "IX_Handover_SiteId",
                schema: "nursing",
                table: "Handover",
                column: "SiteId");

            migrationBuilder.CreateIndex(
                name: "IX_CareInterventions_BookingId",
                schema: "nursing",
                table: "CareInterventions",
                column: "BookingId");

            migrationBuilder.CreateIndex(
                name: "IX_CareInterventions_Date",
                schema: "nursing",
                table: "CareInterventions",
                column: "Date");

            migrationBuilder.CreateIndex(
                name: "IX_CareInterventions_PatientId",
                schema: "nursing",
                table: "CareInterventions",
                column: "PatientId");

            migrationBuilder.CreateIndex(
                name: "IX_CareInterventions_ReferralId",
                schema: "nursing",
                table: "CareInterventions",
                column: "ReferralId");

            migrationBuilder.CreateIndex(
                name: "IX_CareInterventions_ServiceId_Date",
                schema: "nursing",
                table: "CareInterventions",
                columns: new[] { "ServiceId", "Date" });

            migrationBuilder.CreateIndex(
                name: "IX_CareInterventions_SiteId",
                schema: "nursing",
                table: "CareInterventions",
                column: "SiteId");

            migrationBuilder.CreateIndex(
                name: "IX_CareReferrals_BookingId",
                schema: "nursing",
                table: "CareReferrals",
                column: "BookingId");

            migrationBuilder.CreateIndex(
                name: "IX_CareReferrals_PatientId",
                schema: "nursing",
                table: "CareReferrals",
                column: "PatientId");

            migrationBuilder.CreateIndex(
                name: "IX_CareReferrals_ServiceId_Status",
                schema: "nursing",
                table: "CareReferrals",
                columns: new[] { "ServiceId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_CareServices_Name",
                schema: "nursing",
                table: "CareServices",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CareServices_SiteId",
                schema: "nursing",
                table: "CareServices",
                column: "SiteId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CareInterventions",
                schema: "nursing");

            migrationBuilder.DropTable(
                name: "CareReferrals",
                schema: "nursing");

            migrationBuilder.DropTable(
                name: "CareServices",
                schema: "nursing");

            migrationBuilder.DropIndex(
                name: "IX_Settings_SiteId",
                schema: "nursing",
                table: "Settings");

            migrationBuilder.DropIndex(
                name: "IX_LoanItems_SiteId",
                schema: "nursing",
                table: "LoanItems");

            migrationBuilder.DropIndex(
                name: "IX_Handover_SiteId",
                schema: "nursing",
                table: "Handover");

            migrationBuilder.DropColumn(
                name: "SiteId",
                schema: "nursing",
                table: "Settings");

            migrationBuilder.DropColumn(
                name: "SiteId",
                schema: "nursing",
                table: "LoanItems");

            migrationBuilder.DropColumn(
                name: "SiteId",
                schema: "nursing",
                table: "Handover");
        }
    }
}
