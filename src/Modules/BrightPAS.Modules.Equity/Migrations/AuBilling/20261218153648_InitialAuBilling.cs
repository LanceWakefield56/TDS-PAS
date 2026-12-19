using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BrightPAS.Modules.Equity.Migrations.AuBilling
{
    /// <inheritdoc />
    public partial class InitialAuBilling : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "aub");

            migrationBuilder.CreateTable(
                name: "Counter",
                schema: "aub",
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
                name: "PbsDispenses",
                schema: "aub",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PbsCode = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Medicine = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    Repeats = table.Column<int>(type: "int", nullable: false),
                    Concessional = table.Column<bool>(type: "bit", nullable: false),
                    SafetyNet = table.Column<bool>(type: "bit", nullable: false),
                    Dpmq = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    PatientCharge = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    Government = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    DispensedOn = table.Column<DateOnly>(type: "date", nullable: false),
                    By = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PbsDispenses", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PlItems",
                schema: "aub",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BillingCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Sponsor = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Group = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Benefit = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    IsDemo = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlItems", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Settings",
                schema: "aub",
                columns: table => new
                {
                    Key = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    Value = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Settings", x => x.Key);
                });

            migrationBuilder.CreateTable(
                name: "TerminalClaims",
                schema: "aub",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Number = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Terminal = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Fund = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    MemberNumber = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    MemberRef = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Items = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Fee = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    Benefit = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    Gap = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ResponseCode = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ResponseText = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    TerminalRef = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    At = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    By = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    AnsweredAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TerminalClaims", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PlUses",
                schema: "aub",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ItemId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BillingCode = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    UsedOn = table.Column<DateOnly>(type: "date", nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    Serial = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Surgeon = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Benefit = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    ClaimRef = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    At = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    By = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlUses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PlUses_PlItems_ItemId",
                        column: x => x.ItemId,
                        principalSchema: "aub",
                        principalTable: "PlItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                schema: "aub",
                table: "Counter",
                columns: new[] { "Id", "Next" },
                values: new object[] { 1, 1 });

            migrationBuilder.CreateIndex(
                name: "IX_PbsDispenses_PatientId_DispensedOn",
                schema: "aub",
                table: "PbsDispenses",
                columns: new[] { "PatientId", "DispensedOn" });

            migrationBuilder.CreateIndex(
                name: "IX_PlItems_BillingCode",
                schema: "aub",
                table: "PlItems",
                column: "BillingCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PlUses_ItemId",
                schema: "aub",
                table: "PlUses",
                column: "ItemId");

            migrationBuilder.CreateIndex(
                name: "IX_PlUses_PatientId",
                schema: "aub",
                table: "PlUses",
                column: "PatientId");

            migrationBuilder.CreateIndex(
                name: "IX_TerminalClaims_Number",
                schema: "aub",
                table: "TerminalClaims",
                column: "Number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TerminalClaims_PatientId",
                schema: "aub",
                table: "TerminalClaims",
                column: "PatientId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Counter",
                schema: "aub");

            migrationBuilder.DropTable(
                name: "PbsDispenses",
                schema: "aub");

            migrationBuilder.DropTable(
                name: "PlUses",
                schema: "aub");

            migrationBuilder.DropTable(
                name: "Settings",
                schema: "aub");

            migrationBuilder.DropTable(
                name: "TerminalClaims",
                schema: "aub");

            migrationBuilder.DropTable(
                name: "PlItems",
                schema: "aub");
        }
    }
}
