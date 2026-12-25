using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BrightPAS.Modules.PublicHealth.Migrations
{
    /// <inheritdoc />
    public partial class InitialPublicHealth : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "ph");

            migrationBuilder.CreateTable(
                name: "Conditions",
                schema: "ph",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Urgency = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    Precaution = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Conditions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Outbreaks",
                schema: "ph",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Organism = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Wards = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    DeclaredAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    DeclaredBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Actions = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ClosedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ClosedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Outbreaks", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Settings",
                schema: "ph",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    Authority = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    AuthorityPhone = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    AuthorityEmail = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Register = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    IsolationAlerts = table.Column<bool>(type: "bit", nullable: false),
                    LastNumber = table.Column<int>(type: "int", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Settings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Vaccines",
                schema: "ph",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Protects = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Doses = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Vaccines", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Notifications",
                schema: "ph",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Number = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ConditionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Certainty = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false),
                    OnsetDate = table.Column<DateOnly>(type: "date", nullable: true),
                    DiagnosedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    DueBy = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(14)", maxLength: 14, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    SentAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    SentBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    SentHow = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    AuthorityReference = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    AcknowledgedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    WithdrawnReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Notifications", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Notifications_Conditions_ConditionId",
                        column: x => x.ConditionId,
                        principalSchema: "ph",
                        principalTable: "Conditions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Infections",
                schema: "ph",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Organism = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false),
                    HospitalAcquired = table.Column<bool>(type: "bit", nullable: false),
                    Site = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Ward = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    DetectedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Precaution = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false),
                    IsolationFrom = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    IsolationTo = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    AlertId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ClearedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ClearedReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    OutbreakId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Infections", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Infections_Outbreaks_OutbreakId",
                        column: x => x.OutbreakId,
                        principalSchema: "ph",
                        principalTable: "Outbreaks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "Immunisations",
                schema: "ph",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VaccineId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Dose = table.Column<int>(type: "int", nullable: false),
                    GivenOn = table.Column<DateOnly>(type: "date", nullable: false),
                    Batch = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    Expiry = table.Column<DateOnly>(type: "date", nullable: true),
                    Site = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    GivenHere = table.Column<bool>(type: "bit", nullable: false),
                    GivenBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Register = table.Column<string>(type: "nvarchar(14)", maxLength: 14, nullable: false),
                    RegisterReference = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    RegisterMessage = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    SentAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Immunisations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Immunisations_Vaccines_VaccineId",
                        column: x => x.VaccineId,
                        principalSchema: "ph",
                        principalTable: "Vaccines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Contacts",
                schema: "ph",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InfectionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Where = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    From = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    To = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Contacts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Contacts_Infections_InfectionId",
                        column: x => x.InfectionId,
                        principalSchema: "ph",
                        principalTable: "Infections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                schema: "ph",
                table: "Settings",
                columns: new[] { "Id", "Authority", "AuthorityEmail", "AuthorityPhone", "IsolationAlerts", "LastNumber", "Register", "UpdatedAt", "UpdatedBy" },
                values: new object[] { 1, null, null, null, true, 0, "NIR", null, null });

            migrationBuilder.CreateIndex(
                name: "IX_Conditions_Code",
                schema: "ph",
                table: "Conditions",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Contacts_InfectionId_PatientId",
                schema: "ph",
                table: "Contacts",
                columns: new[] { "InfectionId", "PatientId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Contacts_PatientId",
                schema: "ph",
                table: "Contacts",
                column: "PatientId");

            migrationBuilder.CreateIndex(
                name: "IX_Immunisations_PatientId",
                schema: "ph",
                table: "Immunisations",
                column: "PatientId");

            migrationBuilder.CreateIndex(
                name: "IX_Immunisations_Register",
                schema: "ph",
                table: "Immunisations",
                column: "Register");

            migrationBuilder.CreateIndex(
                name: "IX_Immunisations_VaccineId",
                schema: "ph",
                table: "Immunisations",
                column: "VaccineId");

            migrationBuilder.CreateIndex(
                name: "IX_Infections_OutbreakId",
                schema: "ph",
                table: "Infections",
                column: "OutbreakId");

            migrationBuilder.CreateIndex(
                name: "IX_Infections_PatientId",
                schema: "ph",
                table: "Infections",
                column: "PatientId");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_ConditionId",
                schema: "ph",
                table: "Notifications",
                column: "ConditionId");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_Number",
                schema: "ph",
                table: "Notifications",
                column: "Number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_PatientId",
                schema: "ph",
                table: "Notifications",
                column: "PatientId");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_Status",
                schema: "ph",
                table: "Notifications",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_Vaccines_Code",
                schema: "ph",
                table: "Vaccines",
                column: "Code",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Contacts",
                schema: "ph");

            migrationBuilder.DropTable(
                name: "Immunisations",
                schema: "ph");

            migrationBuilder.DropTable(
                name: "Notifications",
                schema: "ph");

            migrationBuilder.DropTable(
                name: "Settings",
                schema: "ph");

            migrationBuilder.DropTable(
                name: "Infections",
                schema: "ph");

            migrationBuilder.DropTable(
                name: "Vaccines",
                schema: "ph");

            migrationBuilder.DropTable(
                name: "Conditions",
                schema: "ph");

            migrationBuilder.DropTable(
                name: "Outbreaks",
                schema: "ph");
        }
    }
}
