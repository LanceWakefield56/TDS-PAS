using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BrightPAS.Modules.Smart.Migrations.Cabinets
{
    /// <inheritdoc />
    public partial class InitialCabinets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "adc");

            migrationBuilder.CreateTable(
                name: "Cabinets",
                schema: "adc",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Ward = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Vendor = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    IsRobot = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    LastFileAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Cabinets", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Pockets",
                schema: "adc",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CabinetId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Pocket = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Medicine = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Controlled = table.Column<bool>(type: "bit", nullable: false),
                    Par = table.Column<int>(type: "int", nullable: false),
                    Stock = table.Column<int>(type: "int", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Pockets", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Transactions",
                schema: "adc",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CabinetId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PocketId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Action = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Override = table.Column<bool>(type: "bit", nullable: false),
                    OverrideReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Witness = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Counted = table.Column<int>(type: "int", nullable: true),
                    Expected = table.Column<int>(type: "int", nullable: true),
                    ExternalRef = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    At = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    By = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Reviewed = table.Column<bool>(type: "bit", nullable: false),
                    ReviewedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ReviewNote = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Transactions", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Cabinets_Name",
                schema: "adc",
                table: "Cabinets",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Pockets_CabinetId_Pocket",
                schema: "adc",
                table: "Pockets",
                columns: new[] { "CabinetId", "Pocket" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_CabinetId_At",
                schema: "adc",
                table: "Transactions",
                columns: new[] { "CabinetId", "At" });

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_ExternalRef",
                schema: "adc",
                table: "Transactions",
                column: "ExternalRef");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Cabinets",
                schema: "adc");

            migrationBuilder.DropTable(
                name: "Pockets",
                schema: "adc");

            migrationBuilder.DropTable(
                name: "Transactions",
                schema: "adc");
        }
    }
}
