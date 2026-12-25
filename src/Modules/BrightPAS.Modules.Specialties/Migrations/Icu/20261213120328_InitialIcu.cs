using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BrightPAS.Modules.Specialties.Migrations.Icu
{
    /// <inheritdoc />
    public partial class InitialIcu : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "icu");

            migrationBuilder.CreateTable(
                name: "Stays",
                schema: "icu",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Bed = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    AdmittedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    AdmittedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false),
                    EndedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    EndedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Destination = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Stays", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Fluids",
                schema: "icu",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StayId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    At = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Ml = table.Column<int>(type: "int", nullable: false),
                    What = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    By = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Fluids", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Fluids_Stays_StayId",
                        column: x => x.StayId,
                        principalSchema: "icu",
                        principalTable: "Stays",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Scores",
                schema: "icu",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StayId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Day = table.Column<DateOnly>(type: "date", nullable: false),
                    PaO2FiO2 = table.Column<int>(type: "int", nullable: true),
                    Ventilated = table.Column<bool>(type: "bit", nullable: false),
                    Platelets = table.Column<int>(type: "int", nullable: true),
                    Bilirubin = table.Column<int>(type: "int", nullable: true),
                    MeanArterialPressure = table.Column<int>(type: "int", nullable: true),
                    Vasopressors = table.Column<int>(type: "int", nullable: false),
                    Gcs = table.Column<int>(type: "int", nullable: true),
                    Creatinine = table.Column<int>(type: "int", nullable: true),
                    UrineMlPerDay = table.Column<int>(type: "int", nullable: true),
                    Respiration = table.Column<int>(type: "int", nullable: false),
                    Coagulation = table.Column<int>(type: "int", nullable: false),
                    Liver = table.Column<int>(type: "int", nullable: false),
                    Cardiovascular = table.Column<int>(type: "int", nullable: false),
                    Neurological = table.Column<int>(type: "int", nullable: false),
                    Renal = table.Column<int>(type: "int", nullable: false),
                    Total = table.Column<int>(type: "int", nullable: false),
                    At = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    By = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Scores", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Scores_Stays_StayId",
                        column: x => x.StayId,
                        principalSchema: "icu",
                        principalTable: "Stays",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Fluids_StayId_At",
                schema: "icu",
                table: "Fluids",
                columns: new[] { "StayId", "At" });

            migrationBuilder.CreateIndex(
                name: "IX_Scores_StayId_Day",
                schema: "icu",
                table: "Scores",
                columns: new[] { "StayId", "Day" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Stays_PatientId_Status",
                schema: "icu",
                table: "Stays",
                columns: new[] { "PatientId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_Stays_Status",
                schema: "icu",
                table: "Stays",
                column: "Status");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Fluids",
                schema: "icu");

            migrationBuilder.DropTable(
                name: "Scores",
                schema: "icu");

            migrationBuilder.DropTable(
                name: "Stays",
                schema: "icu");
        }
    }
}
