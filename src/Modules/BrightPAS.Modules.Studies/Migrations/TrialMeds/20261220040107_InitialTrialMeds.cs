using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BrightPAS.Modules.Studies.Migrations.TrialMeds
{
    /// <inheritdoc />
    public partial class InitialTrialMeds : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "tmed");

            migrationBuilder.CreateTable(
                name: "Excursions",
                schema: "tmed",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Location = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    From = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    To = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    MaxTemp = table.Column<decimal>(type: "decimal(5,1)", precision: 5, scale: 1, nullable: false),
                    KitsQuarantined = table.Column<int>(type: "int", nullable: false),
                    SponsorDecision = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RecordedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Excursions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Kits",
                schema: "tmed",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    KitNumber = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    BlindedLabel = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Treatment = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Lot = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    Expiry = table.Column<DateOnly>(type: "date", nullable: true),
                    Units = table.Column<int>(type: "int", nullable: false),
                    Location = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ParticipantId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DispensedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DispensedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    UnitsReturned = table.Column<int>(type: "int", nullable: true),
                    ReturnedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ReceivedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ReceivedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Kits", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Unblindings",
                schema: "tmed",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    KitId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ParticipantId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    At = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    By = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Unblindings", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Excursions_StudyId",
                schema: "tmed",
                table: "Excursions",
                column: "StudyId");

            migrationBuilder.CreateIndex(
                name: "IX_Kits_ParticipantId",
                schema: "tmed",
                table: "Kits",
                column: "ParticipantId");

            migrationBuilder.CreateIndex(
                name: "IX_Kits_StudyId_KitNumber",
                schema: "tmed",
                table: "Kits",
                columns: new[] { "StudyId", "KitNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Unblindings_KitId",
                schema: "tmed",
                table: "Unblindings",
                column: "KitId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Excursions",
                schema: "tmed");

            migrationBuilder.DropTable(
                name: "Kits",
                schema: "tmed");

            migrationBuilder.DropTable(
                name: "Unblindings",
                schema: "tmed");
        }
    }
}
