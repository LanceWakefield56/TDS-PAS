using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BrightPAS.Modules.Revenue.Migrations
{
    /// <inheritdoc />
    public partial class InitialRevenue : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "rcm");

            migrationBuilder.CreateTable(
                name: "Fees",
                schema: "rcm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Country = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    CodeSystem = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    Currency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Fees", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Payers",
                schema: "rcm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Country = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Format = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PayerNumber = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    TimelyFilingDays = table.Column<int>(type: "int", nullable: false),
                    MemberIsNationalId = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Payers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Settings",
                schema: "rcm",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    NextClaim = table.Column<int>(type: "int", nullable: false),
                    NextBatch = table.Column<int>(type: "int", nullable: false),
                    BillingNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    BillingName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    TaxId = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    FilingWarnDays = table.Column<int>(type: "int", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Settings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Batches",
                schema: "rcm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Number = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PayerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Format = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Claims = table.Column<int>(type: "int", nullable: false),
                    Total = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Content = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Batches", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Batches_Payers_PayerId",
                        column: x => x.PayerId,
                        principalSchema: "rcm",
                        principalTable: "Payers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Charges",
                schema: "rcm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PayerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ServiceDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Units = table.Column<int>(type: "int", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    Diagnoses = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    Clinician = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ProviderNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    MemberNumber = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ClaimId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Charges", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Charges_Fees_FeeId",
                        column: x => x.FeeId,
                        principalSchema: "rcm",
                        principalTable: "Fees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Charges_Payers_PayerId",
                        column: x => x.PayerId,
                        principalSchema: "rcm",
                        principalTable: "Payers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Claims",
                schema: "rcm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Number = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PayerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Total = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    Paid = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    Adjusted = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    MemberNumber = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    BatchId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    SubmittedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    SettledAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DenialCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    DenialText = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    Submissions = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Claims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Claims_Payers_PayerId",
                        column: x => x.PayerId,
                        principalSchema: "rcm",
                        principalTable: "Payers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                schema: "rcm",
                table: "Settings",
                columns: new[] { "Id", "BillingName", "BillingNumber", "FilingWarnDays", "NextBatch", "NextClaim", "TaxId", "UpdatedAt", "UpdatedBy" },
                values: new object[] { 1, null, null, 14, 1, 1, null, null, null });

            migrationBuilder.CreateIndex(
                name: "IX_Batches_Number",
                schema: "rcm",
                table: "Batches",
                column: "Number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Batches_PayerId",
                schema: "rcm",
                table: "Batches",
                column: "PayerId");

            migrationBuilder.CreateIndex(
                name: "IX_Charges_ClaimId",
                schema: "rcm",
                table: "Charges",
                column: "ClaimId");

            migrationBuilder.CreateIndex(
                name: "IX_Charges_FeeId",
                schema: "rcm",
                table: "Charges",
                column: "FeeId");

            migrationBuilder.CreateIndex(
                name: "IX_Charges_PatientId",
                schema: "rcm",
                table: "Charges",
                column: "PatientId");

            migrationBuilder.CreateIndex(
                name: "IX_Charges_PayerId",
                schema: "rcm",
                table: "Charges",
                column: "PayerId");

            migrationBuilder.CreateIndex(
                name: "IX_Charges_Status_ServiceDate",
                schema: "rcm",
                table: "Charges",
                columns: new[] { "Status", "ServiceDate" });

            migrationBuilder.CreateIndex(
                name: "IX_Claims_Number",
                schema: "rcm",
                table: "Claims",
                column: "Number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Claims_PatientId",
                schema: "rcm",
                table: "Claims",
                column: "PatientId");

            migrationBuilder.CreateIndex(
                name: "IX_Claims_PayerId",
                schema: "rcm",
                table: "Claims",
                column: "PayerId");

            migrationBuilder.CreateIndex(
                name: "IX_Claims_Status_SubmittedAt",
                schema: "rcm",
                table: "Claims",
                columns: new[] { "Status", "SubmittedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Fees_Country_CodeSystem_Code",
                schema: "rcm",
                table: "Fees",
                columns: new[] { "Country", "CodeSystem", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Payers_Code",
                schema: "rcm",
                table: "Payers",
                column: "Code",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Batches",
                schema: "rcm");

            migrationBuilder.DropTable(
                name: "Charges",
                schema: "rcm");

            migrationBuilder.DropTable(
                name: "Claims",
                schema: "rcm");

            migrationBuilder.DropTable(
                name: "Settings",
                schema: "rcm");

            migrationBuilder.DropTable(
                name: "Fees",
                schema: "rcm");

            migrationBuilder.DropTable(
                name: "Payers",
                schema: "rcm");
        }
    }
}
