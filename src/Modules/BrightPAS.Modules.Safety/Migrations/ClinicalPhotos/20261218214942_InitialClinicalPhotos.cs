using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BrightPAS.Modules.Safety.Migrations.ClinicalPhotos
{
    /// <inheritdoc />
    public partial class InitialClinicalPhotos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "cph");

            migrationBuilder.CreateTable(
                name: "Photos",
                schema: "cph",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WoundId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Kind = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    BodySite = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Cipher = table.Column<byte[]>(type: "varbinary(max)", maxLength: -1, nullable: false),
                    Sha256 = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Bytes = table.Column<int>(type: "int", nullable: false),
                    Consent = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    LengthMm = table.Column<decimal>(type: "decimal(7,1)", precision: 7, scale: 1, nullable: true),
                    WidthMm = table.Column<decimal>(type: "decimal(7,1)", precision: 7, scale: 1, nullable: true),
                    DepthMm = table.Column<decimal>(type: "decimal(7,1)", precision: 7, scale: 1, nullable: true),
                    Note = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    TakenAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    TakenBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Withdrawn = table.Column<bool>(type: "bit", nullable: false),
                    WithdrawnReason = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    WithdrawnBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Photos", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Wounds",
                schema: "cph",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Site = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Stage = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    FoundOn = table.Column<DateOnly>(type: "date", nullable: false),
                    HealedOn = table.Column<DateOnly>(type: "date", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Wounds", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Photos_PatientId_TakenAt",
                schema: "cph",
                table: "Photos",
                columns: new[] { "PatientId", "TakenAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Photos_WoundId",
                schema: "cph",
                table: "Photos",
                column: "WoundId");

            migrationBuilder.CreateIndex(
                name: "IX_Wounds_PatientId",
                schema: "cph",
                table: "Wounds",
                column: "PatientId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Photos",
                schema: "cph");

            migrationBuilder.DropTable(
                name: "Wounds",
                schema: "cph");
        }
    }
}
