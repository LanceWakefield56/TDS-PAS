using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BrightPAS.Modules.Equity.Migrations.StaffHealth
{
    /// <inheritdoc />
    public partial class InitialStaffHealth : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "sh");

            migrationBuilder.CreateTable(
                name: "Counter",
                schema: "sh",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    Next = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Counter", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Exposures",
                schema: "sh",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Number = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    StaffKey = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    StaffName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    HappenedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Location = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    SourcePatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SourceKnown = table.Column<bool>(type: "bit", nullable: false),
                    FirstAidDone = table.Column<bool>(type: "bit", nullable: false),
                    AccClaim = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Closed = table.Column<bool>(type: "bit", nullable: false),
                    At = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    By = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Exposures", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "FitTests",
                schema: "sh",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StaffKey = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    StaffName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Mask = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Size = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Method = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Result = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    FitFactor = table.Column<int>(type: "int", nullable: true),
                    TestedOn = table.Column<DateOnly>(type: "date", nullable: false),
                    DueOn = table.Column<DateOnly>(type: "date", nullable: false),
                    Tester = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FitTests", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Vaccinations",
                schema: "sh",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StaffKey = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    StaffName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Vaccine = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Dose = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    GivenOn = table.Column<DateOnly>(type: "date", nullable: true),
                    Immune = table.Column<bool>(type: "bit", nullable: false),
                    Declined = table.Column<bool>(type: "bit", nullable: false),
                    DeclineReason = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Evidence = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    NextDueOn = table.Column<DateOnly>(type: "date", nullable: true),
                    At = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    By = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Vaccinations", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ExposureFollowUps",
                schema: "sh",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExposureId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Step = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    DueOn = table.Column<DateOnly>(type: "date", nullable: false),
                    DoneOn = table.Column<DateOnly>(type: "date", nullable: true),
                    Result = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExposureFollowUps", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ExposureFollowUps_Exposures_ExposureId",
                        column: x => x.ExposureId,
                        principalSchema: "sh",
                        principalTable: "Exposures",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                schema: "sh",
                table: "Counter",
                columns: new[] { "Id", "Next" },
                values: new object[] { 1, 1 });

            migrationBuilder.CreateIndex(
                name: "IX_ExposureFollowUps_DueOn",
                schema: "sh",
                table: "ExposureFollowUps",
                column: "DueOn");

            migrationBuilder.CreateIndex(
                name: "IX_ExposureFollowUps_ExposureId",
                schema: "sh",
                table: "ExposureFollowUps",
                column: "ExposureId");

            migrationBuilder.CreateIndex(
                name: "IX_Exposures_Number",
                schema: "sh",
                table: "Exposures",
                column: "Number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Exposures_StaffKey",
                schema: "sh",
                table: "Exposures",
                column: "StaffKey");

            migrationBuilder.CreateIndex(
                name: "IX_FitTests_DueOn",
                schema: "sh",
                table: "FitTests",
                column: "DueOn");

            migrationBuilder.CreateIndex(
                name: "IX_FitTests_StaffKey",
                schema: "sh",
                table: "FitTests",
                column: "StaffKey");

            migrationBuilder.CreateIndex(
                name: "IX_Vaccinations_NextDueOn",
                schema: "sh",
                table: "Vaccinations",
                column: "NextDueOn");

            migrationBuilder.CreateIndex(
                name: "IX_Vaccinations_StaffKey_Vaccine",
                schema: "sh",
                table: "Vaccinations",
                columns: new[] { "StaffKey", "Vaccine" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Counter",
                schema: "sh");

            migrationBuilder.DropTable(
                name: "ExposureFollowUps",
                schema: "sh");

            migrationBuilder.DropTable(
                name: "FitTests",
                schema: "sh");

            migrationBuilder.DropTable(
                name: "Vaccinations",
                schema: "sh");

            migrationBuilder.DropTable(
                name: "Exposures",
                schema: "sh");
        }
    }
}
