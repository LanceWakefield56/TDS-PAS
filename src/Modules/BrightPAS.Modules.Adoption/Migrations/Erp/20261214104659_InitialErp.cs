using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BrightPAS.Modules.Adoption.Migrations.Erp
{
    /// <inheritdoc />
    public partial class InitialErp : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "erp");

            migrationBuilder.CreateTable(
                name: "Exports",
                schema: "erp",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    System = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    FromDay = table.Column<DateOnly>(type: "date", nullable: false),
                    ToDay = table.Column<DateOnly>(type: "date", nullable: false),
                    Lines = table.Column<int>(type: "int", nullable: false),
                    Total = table.Column<decimal>(type: "decimal(14,2)", precision: 14, scale: 2, nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Exports", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Settings",
                schema: "erp",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    System = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Company = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    Currency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    ReceivablesAccount = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    SalesAccount = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    TaxAccount = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    BankAccount = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    CostCentre = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    JournalSource = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    TimeCode = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Settings", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Exports_CreatedAt",
                schema: "erp",
                table: "Exports",
                column: "CreatedAt");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Exports",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "Settings",
                schema: "erp");
        }
    }
}
