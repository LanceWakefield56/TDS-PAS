using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BrightPAS.Modules.Equity.Migrations.Equity
{
    /// <inheritdoc />
    public partial class InitialEquity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "eq");

            migrationBuilder.CreateTable(
                name: "EthnicityReviews",
                schema: "eq",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SelfIdentified = table.Column<bool>(type: "bit", nullable: false),
                    Method = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ReviewedOn = table.Column<DateOnly>(type: "date", nullable: false),
                    By = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EthnicityReviews", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Iwi",
                schema: "eq",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Iwi = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Hapu = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Marae = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Order = table.Column<int>(type: "int", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Iwi", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Whanau",
                schema: "eq",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Relationship = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Role = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Phone = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Iwi = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    IsPrimary = table.Column<bool>(type: "bit", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Whanau", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EthnicityReviews_PatientId_ReviewedOn",
                schema: "eq",
                table: "EthnicityReviews",
                columns: new[] { "PatientId", "ReviewedOn" });

            migrationBuilder.CreateIndex(
                name: "IX_Iwi_PatientId",
                schema: "eq",
                table: "Iwi",
                column: "PatientId");

            migrationBuilder.CreateIndex(
                name: "IX_Whanau_PatientId",
                schema: "eq",
                table: "Whanau",
                column: "PatientId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EthnicityReviews",
                schema: "eq");

            migrationBuilder.DropTable(
                name: "Iwi",
                schema: "eq");

            migrationBuilder.DropTable(
                name: "Whanau",
                schema: "eq");
        }
    }
}
