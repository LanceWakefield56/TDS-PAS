using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BrightPAS.Modules.Equity.Migrations.Visitors
{
    /// <inheritdoc />
    public partial class InitialVisitors : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "vis");

            migrationBuilder.CreateTable(
                name: "Rules",
                schema: "vis",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Ward = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    OpenFrom = table.Column<TimeOnly>(type: "time", nullable: false),
                    OpenTo = table.Column<TimeOnly>(type: "time", nullable: false),
                    MaxPerPatient = table.Column<int>(type: "int", nullable: false),
                    MaxOnWard = table.Column<int>(type: "int", nullable: false),
                    OutbreakMaxPerPatient = table.Column<int>(type: "int", nullable: false),
                    OutbreakOn = table.Column<bool>(type: "bit", nullable: false),
                    Screening = table.Column<bool>(type: "bit", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Rules", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Visits",
                schema: "vis",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Ward = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    VisitorName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Phone = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Relationship = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    In = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Out = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Screened = table.Column<bool>(type: "bit", nullable: false),
                    Allowed = table.Column<bool>(type: "bit", nullable: false),
                    RefusedReason = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    OutsideHours = table.Column<bool>(type: "bit", nullable: false),
                    By = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Visits", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Rules_Ward",
                schema: "vis",
                table: "Rules",
                column: "Ward",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Visits_PatientId",
                schema: "vis",
                table: "Visits",
                column: "PatientId");

            migrationBuilder.CreateIndex(
                name: "IX_Visits_Ward_In",
                schema: "vis",
                table: "Visits",
                columns: new[] { "Ward", "In" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Rules",
                schema: "vis");

            migrationBuilder.DropTable(
                name: "Visits",
                schema: "vis");
        }
    }
}
