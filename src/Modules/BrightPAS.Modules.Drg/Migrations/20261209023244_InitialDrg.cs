using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BrightPAS.Modules.Drg.Migrations
{
    /// <inheritdoc />
    public partial class InitialDrg : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "drg");

            migrationBuilder.CreateTable(
                name: "Episodes",
                schema: "drg",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Source = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    SourceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Reference = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    AdmissionDate = table.Column<DateOnly>(type: "date", nullable: false),
                    DischargeDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Sex = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: false),
                    AgeYears = table.Column<int>(type: "int", nullable: false),
                    Separation = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    PrincipalDiagnosis = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    OtherDiagnoses = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true),
                    Procedures = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true),
                    State = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false),
                    VersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DrgCode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    DrgTitle = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Mdc = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    Los = table.Column<int>(type: "int", nullable: false),
                    Band = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    Weight = table.Column<decimal>(type: "decimal(8,4)", precision: 8, scale: 4, nullable: true),
                    Funding = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: true),
                    Trace = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    GroupedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    GroupedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Episodes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Settings",
                schema: "drg",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    ActiveVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Settings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Versions",
                schema: "drg",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Country = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    Currency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    BasePrice = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    IsDemo = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Versions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Groups",
                schema: "drg",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Mdc = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    Weight = table.Column<decimal>(type: "decimal(8,4)", precision: 8, scale: 4, nullable: false),
                    SameDayWeight = table.Column<decimal>(type: "decimal(8,4)", precision: 8, scale: 4, nullable: true),
                    Alos = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    LowTrim = table.Column<int>(type: "int", nullable: false),
                    HighTrim = table.Column<int>(type: "int", nullable: false),
                    PerDiem = table.Column<decimal>(type: "decimal(8,4)", precision: 8, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Groups", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Groups_Versions_VersionId",
                        column: x => x.VersionId,
                        principalSchema: "drg",
                        principalTable: "Versions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Rules",
                schema: "drg",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Sequence = table.Column<int>(type: "int", nullable: false),
                    DrgCode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Diagnoses = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Procedures = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Complications = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    MinComplications = table.Column<int>(type: "int", nullable: false),
                    AgeFrom = table.Column<int>(type: "int", nullable: true),
                    AgeTo = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Rules", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Rules_Versions_VersionId",
                        column: x => x.VersionId,
                        principalSchema: "drg",
                        principalTable: "Versions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                schema: "drg",
                table: "Settings",
                columns: new[] { "Id", "ActiveVersionId", "UpdatedAt", "UpdatedBy" },
                values: new object[] { 1, null, null, null });

            migrationBuilder.CreateIndex(
                name: "IX_Episodes_PatientId",
                schema: "drg",
                table: "Episodes",
                column: "PatientId");

            migrationBuilder.CreateIndex(
                name: "IX_Episodes_SourceId",
                schema: "drg",
                table: "Episodes",
                column: "SourceId",
                unique: true,
                filter: "[SourceId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Episodes_State_DischargeDate",
                schema: "drg",
                table: "Episodes",
                columns: new[] { "State", "DischargeDate" });

            migrationBuilder.CreateIndex(
                name: "IX_Groups_VersionId_Code",
                schema: "drg",
                table: "Groups",
                columns: new[] { "VersionId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Rules_VersionId_Sequence",
                schema: "drg",
                table: "Rules",
                columns: new[] { "VersionId", "Sequence" });

            migrationBuilder.CreateIndex(
                name: "IX_Versions_Code",
                schema: "drg",
                table: "Versions",
                column: "Code",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Episodes",
                schema: "drg");

            migrationBuilder.DropTable(
                name: "Groups",
                schema: "drg");

            migrationBuilder.DropTable(
                name: "Rules",
                schema: "drg");

            migrationBuilder.DropTable(
                name: "Settings",
                schema: "drg");

            migrationBuilder.DropTable(
                name: "Versions",
                schema: "drg");
        }
    }
}
