using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BrightPAS.Modules.Lis.Migrations
{
    /// <inheritdoc />
    public partial class RangesDeltaPanels : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "DeltaPercent",
                schema: "lis",
                table: "Tests",
                type: "decimal(7,2)",
                precision: 7,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Delta",
                schema: "lis",
                table: "Results",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Panels",
                schema: "lis",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    TestCodes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Panels", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Ranges",
                schema: "lis",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TestId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Sex = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: true),
                    AgeFromYears = table.Column<int>(type: "int", nullable: false),
                    AgeToYears = table.Column<int>(type: "int", nullable: false),
                    Low = table.Column<decimal>(type: "decimal(14,4)", precision: 14, scale: 4, nullable: true),
                    High = table.Column<decimal>(type: "decimal(14,4)", precision: 14, scale: 4, nullable: true),
                    CriticalLow = table.Column<decimal>(type: "decimal(14,4)", precision: 14, scale: 4, nullable: true),
                    CriticalHigh = table.Column<decimal>(type: "decimal(14,4)", precision: 14, scale: 4, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Ranges", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Ranges_Tests_TestId",
                        column: x => x.TestId,
                        principalSchema: "lis",
                        principalTable: "Tests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Panels_Code",
                schema: "lis",
                table: "Panels",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Ranges_TestId",
                schema: "lis",
                table: "Ranges",
                column: "TestId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Panels",
                schema: "lis");

            migrationBuilder.DropTable(
                name: "Ranges",
                schema: "lis");

            migrationBuilder.DropColumn(
                name: "DeltaPercent",
                schema: "lis",
                table: "Tests");

            migrationBuilder.DropColumn(
                name: "Delta",
                schema: "lis",
                table: "Results");
        }
    }
}
