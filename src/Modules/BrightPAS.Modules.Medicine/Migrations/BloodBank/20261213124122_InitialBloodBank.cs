using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BrightPAS.Modules.Medicine.Migrations.BloodBank
{
    /// <inheritdoc />
    public partial class InitialBloodBank : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "bb");

            migrationBuilder.CreateTable(
                name: "Groups",
                schema: "bb",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BloodGroup = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    AntibodiesFound = table.Column<bool>(type: "bit", nullable: false),
                    Antibodies = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    SampleAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ValidUntil = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    SpecialRequirements = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    At = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    By = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Groups", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Transfusions",
                schema: "bb",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UnitId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UnitNumber = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Product = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    Indication = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    IssuedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    IssuedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CheckedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    SecondCheckBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    StartedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    EndedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    VolumeMl = table.Column<int>(type: "int", nullable: true),
                    Reaction = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Transfusions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Units",
                schema: "bb",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UnitNumber = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Product = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    BloodGroup = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    Expires = table.Column<DateOnly>(type: "date", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Note = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    ReceivedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ReceivedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Units", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Observations",
                schema: "bb",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TransfusionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    At = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Stage = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false),
                    Temperature = table.Column<decimal>(type: "decimal(4,1)", precision: 4, scale: 1, nullable: true),
                    Pulse = table.Column<int>(type: "int", nullable: true),
                    Systolic = table.Column<int>(type: "int", nullable: true),
                    RespRate = table.Column<int>(type: "int", nullable: true),
                    Warnings = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    By = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Observations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Observations_Transfusions_TransfusionId",
                        column: x => x.TransfusionId,
                        principalSchema: "bb",
                        principalTable: "Transfusions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Groups_PatientId_SampleAt",
                schema: "bb",
                table: "Groups",
                columns: new[] { "PatientId", "SampleAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Observations_TransfusionId",
                schema: "bb",
                table: "Observations",
                column: "TransfusionId");

            migrationBuilder.CreateIndex(
                name: "IX_Transfusions_PatientId_IssuedAt",
                schema: "bb",
                table: "Transfusions",
                columns: new[] { "PatientId", "IssuedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Transfusions_Status",
                schema: "bb",
                table: "Transfusions",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_Transfusions_UnitId",
                schema: "bb",
                table: "Transfusions",
                column: "UnitId");

            migrationBuilder.CreateIndex(
                name: "IX_Units_PatientId",
                schema: "bb",
                table: "Units",
                column: "PatientId");

            migrationBuilder.CreateIndex(
                name: "IX_Units_Status_Product",
                schema: "bb",
                table: "Units",
                columns: new[] { "Status", "Product" });

            migrationBuilder.CreateIndex(
                name: "IX_Units_UnitNumber",
                schema: "bb",
                table: "Units",
                column: "UnitNumber",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Groups",
                schema: "bb");

            migrationBuilder.DropTable(
                name: "Observations",
                schema: "bb");

            migrationBuilder.DropTable(
                name: "Units",
                schema: "bb");

            migrationBuilder.DropTable(
                name: "Transfusions",
                schema: "bb");
        }
    }
}
